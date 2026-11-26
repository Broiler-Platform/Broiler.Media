using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

/// <summary>Writes Matroska and WebM streams from elementary packets on seekable or forward-only outputs.</summary>
public sealed class MatroskaMuxWriter : IMuxWriter
{
    private const long NanosecondsPerSecond = 1_000_000_000L;
    private static readonly byte[] UnknownLength = [0x01, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff];

    private readonly Stream _stream;
    private readonly MuxOptions _options;
    private readonly Dictionary<uint, TrackState> _tracks;
    private readonly List<CueEntry> _cues = [];
    private readonly bool _audioOnly;
    private readonly long _segmentPayloadOffset;
    private readonly long _segmentSizeOffset;
    private readonly MemoryStream _scratch = new(256);

    private long _bytesWritten;
    private bool _hasCluster;
    private long _clusterHeaderOffset;
    private long _clusterPayloadOffset;
    private long _clusterTimeTicks;
    private long _clusterBytes;
    private ulong _blockNumber;
    private long _maxAnchorTicks;
    private bool _completed;
    private bool _faulted;
    private bool _disposed;

    private MatroskaMuxWriter(Stream stream, MuxOptions options, IReadOnlyList<MuxTrackDefinition> tracks,
        Dictionary<uint, TrackState> trackMap, long segmentSizeOffset, long segmentPayloadOffset, long bytesWritten)
    {
        _stream = stream;
        _options = options;
        Tracks = tracks;
        _tracks = trackMap;
        _audioOnly = AllAudio(tracks);
        _segmentSizeOffset = segmentSizeOffset;
        _segmentPayloadOffset = segmentPayloadOffset;
        _bytesWritten = bytesWritten;
    }

    public IReadOnlyList<MuxTrackDefinition> Tracks { get; }

    /// <summary>Creates a Matroska or WebM writer and writes the EBML header, Segment Info, and Tracks.</summary>
    public static async ValueTask<MatroskaMuxWriter> CreateAsync(Stream output, IReadOnlyList<MuxTrackDefinition> tracks,
        MuxOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(output);
        ArgumentNullException.ThrowIfNull(tracks);
        if (!output.CanWrite)
            throw new ArgumentException("Mux output streams must be writable.", nameof(output));
        cancellationToken.ThrowIfCancellationRequested();

        MuxOptions effective = options ?? MuxOptions.Default;
        if (tracks.Count == 0)
            throw new ArgumentException("At least one track is required.", nameof(tracks));
        if (tracks.Count > effective.Limits.MaxLogicalStreams)
            throw new MediaException(new MediaError(MediaErrorCode.LimitExceeded, "Mux track count exceeds MaxLogicalStreams."));

        bool webm = effective.Format == MediaContainerFormat.WebM;
        var trackMap = new Dictionary<uint, TrackState>(tracks.Count);
        var normalized = new MuxTrackDefinition[tracks.Count];
        for (int i = 0; i < tracks.Count; i++)
        {
            MuxTrackDefinition track = tracks[i] ?? throw new ArgumentNullException(nameof(tracks));
            if (track.Id.LinkIndex != 0)
                throw new ArgumentException("Matroska track definitions must use LinkIndex 0.", nameof(tracks));
            string matroskaCodec = MapCodecId(track, webm);
            if (!trackMap.TryAdd(track.Id.NativeId, new TrackState(track, matroskaCodec)))
                throw new ArgumentException($"Duplicate track native ID {track.Id.NativeId}.", nameof(tracks));
            normalized[i] = track;
        }

        byte[] preamble = BuildPreamble(effective, normalized, trackMap, out long segmentSizeRelative, out long segmentPayloadRelative);
        if (preamble.Length > effective.Limits.MaxMetadataBytes)
            throw new MediaException(new MediaError(MediaErrorCode.LimitExceeded, "Matroska mux metadata exceeds MaxMetadataBytes."));

        long baseOffset = output.CanSeek ? output.Position : 0;
        try
        {
            await output.WriteAsync(preamble, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or ObjectDisposedException)
        {
            throw new MediaException(new MediaError(MediaErrorCode.OutputFailed, "Failed to write Matroska header."), ex);
        }

        return new MatroskaMuxWriter(output, effective, Array.AsReadOnly(normalized), trackMap,
            baseOffset + segmentSizeRelative, baseOffset + segmentPayloadRelative, preamble.Length);
    }

    public async ValueTask WritePacketAsync(DemuxPacket packet, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(packet);
        EnsureWritable();
        cancellationToken.ThrowIfCancellationRequested();

        if (packet.TrackId.LinkIndex != 0 || !_tracks.TryGetValue(packet.TrackId.NativeId, out TrackState? state))
            throw new ArgumentException($"Unknown mux track ID {packet.TrackId.NativeId}.", nameof(packet));
        if (packet.PresentationTimestamp is not long rawPts)
            throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "Muxed packets require a presentation timestamp."));
        if (packet.Duration < 0)
            throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "Packet duration cannot be negative."));
        if (packet.Payload.Length > _options.Limits.MaxPendingPacketBytes)
            throw new MediaException(new MediaError(MediaErrorCode.LimitExceeded, "Packet payload exceeds MaxPendingPacketBytes."));

        long ptsNs = ToNanoseconds(rawPts, state.Definition.TimeBase);
        long anchorNs = CheckedAdd(ptsNs, state.Definition.CodecDelayNanoseconds, "Packet timestamp overflows.");
        if (anchorNs < 0)
            throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "Packet presentation time precedes track codec delay."));

        long? dtsNs = packet.DecodeTimestamp is long rawDts ? ToNanoseconds(rawDts, state.Definition.TimeBase) : null;
        if (dtsNs is long decodeNs)
        {
            if (state.LastDecodeNs is long prevDts && decodeNs < prevDts)
                throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "Packet decode timestamps must be non-decreasing within a track."));
            state.LastDecodeNs = decodeNs;
        }
        else if (state.LastAnchorNs is long prevAnchor && anchorNs < prevAnchor)
        {
            throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "Packet presentation timestamps must be non-decreasing when DTS is absent."));
        }
        state.LastAnchorNs = anchorNs;

        long anchorTicks = ScaleToTicks(anchorNs, _options.TimestampScaleNanoseconds);
        long? durationNs = packet.Duration is long rawDur ? ToNanoseconds(rawDur, state.Definition.TimeBase) : null;

        bool startNewCluster = !_hasCluster ||
                               anchorTicks - _clusterTimeTicks > short.MaxValue ||
                               (anchorTicks >= _maxAnchorTicks &&
                                (CheckedSubtract(anchorTicks, _clusterTimeTicks) * _options.TimestampScaleNanoseconds >= _options.MaxClusterDurationNanoseconds ||
                                 _clusterBytes >= _options.MaxClusterBytes));

        if (_hasCluster && anchorTicks - _clusterTimeTicks < short.MinValue)
            throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "Packet timestamp precedes the active cluster window."));

        try
        {
            if (startNewCluster)
            {
                if (_hasCluster)
                    await CloseClusterAsync(cancellationToken).ConfigureAwait(false);

                long clusterTicks = Math.Max(anchorTicks, _maxAnchorTicks);
                await OpenClusterAsync(clusterTicks, cancellationToken).ConfigureAwait(false);
            }

            long relative = anchorTicks - _clusterTimeTicks;
            if (relative is < short.MinValue or > short.MaxValue)
                throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "Packet relative timestamp does not fit in a Matroska block."));

            _blockNumber++;
            _maxAnchorTicks = Math.Max(_maxAnchorTicks, anchorTicks);

            byte[] blockElement = BuildBlockElement(state, (short)relative, packet.IsSync, durationNs, packet.Payload.Span,
                out long blockPayloadRelativeToCluster);
            await WriteBytesAsync(blockElement, cancellationToken).ConfigureAwait(false);
            _clusterBytes += blockElement.Length;

            if (_stream.CanSeek && _options.WriteCuesOnSeekableStream && ShouldRecordCue(state, packet.IsSync))
            {
                if (_cues.Count >= _options.Limits.MaxIndexEntries)
                    throw new MediaException(new MediaError(MediaErrorCode.LimitExceeded, "Matroska cue index limit exceeded."));
                _cues.Add(new CueEntry(state.Definition.Id.NativeId, anchorTicks,
                    _clusterHeaderOffset - _segmentPayloadOffset, blockPayloadRelativeToCluster, _blockNumber));
            }
        }
        catch (OperationCanceledException)
        {
            _faulted = true;
            throw;
        }
        catch (MediaException)
        {
            _faulted = true;
            throw;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or ObjectDisposedException)
        {
            _faulted = true;
            throw new MediaException(new MediaError(MediaErrorCode.OutputFailed, "Failed while writing Matroska packet."), ex);
        }
    }

    public async ValueTask CompleteAsync(CancellationToken cancellationToken = default)
    {
        EnsureWritable();
        cancellationToken.ThrowIfCancellationRequested();

        try
        {
            if (_hasCluster)
                await CloseClusterAsync(cancellationToken).ConfigureAwait(false);

            if (_stream.CanSeek && _options.WriteCuesOnSeekableStream && _cues.Count > 0)
            {
                byte[] cuesElement = BuildCues(_cues);
                await WriteBytesAsync(cuesElement, cancellationToken).ConfigureAwait(false);
            }

            if (_stream.CanSeek)
            {
                long endPosition = _stream.Position;
                long segmentPayloadLength = endPosition - _segmentPayloadOffset;
                _stream.Position = _segmentSizeOffset;
                Span<byte> sizeBytes = stackalloc byte[8];
                WriteSize8(sizeBytes, segmentPayloadLength);
                await _stream.WriteAsync(sizeBytes.ToArray(), cancellationToken).ConfigureAwait(false);
                _stream.Position = endPosition;
            }

            await _stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            _completed = true;
        }
        catch (OperationCanceledException)
        {
            _faulted = true;
            throw;
        }
        catch (MediaException)
        {
            _faulted = true;
            throw;
        }
        catch (Exception ex) when (ex is IOException or NotSupportedException or ObjectDisposedException)
        {
            _faulted = true;
            throw new MediaException(new MediaError(MediaErrorCode.OutputFailed, "Failed while finalizing Matroska output."), ex);
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
            return;
        _disposed = true;
        _scratch.Dispose();
        if (!_options.LeaveOpen)
            await _stream.DisposeAsync().ConfigureAwait(false);
    }

    private void EnsureWritable()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (_faulted)
            throw new InvalidOperationException("Cannot continue writing after a mux write failure or cancellation.");
        if (_completed)
            throw new InvalidOperationException("The mux writer has already been completed.");
    }

    private bool ShouldRecordCue(TrackState state, bool? isSync)
    {
        if (state.Definition.Kind == MediaKind.Video)
            return isSync == true;
        return _audioOnly && _blockNumber == 1 && isSync != false;
    }

    private async ValueTask OpenClusterAsync(long clusterTimeTicks, CancellationToken cancellationToken)
    {
        _clusterHeaderOffset = _stream.CanSeek ? _stream.Position : _bytesWritten;
        _clusterTimeTicks = clusterTimeTicks;
        _blockNumber = 0;

        _scratch.SetLength(0);
        WriteId(_scratch, MatroskaMetadata.Cluster);
        _scratch.Write(UnknownLength);
        long payloadOffset = _clusterHeaderOffset + _scratch.Length;
        WriteUnsignedElement(_scratch, MatroskaMetadata.Timestamp, (ulong)clusterTimeTicks);

        byte[] header = _scratch.ToArray();
        await WriteBytesAsync(header, cancellationToken).ConfigureAwait(false);
        _clusterPayloadOffset = payloadOffset;
        _clusterBytes = header.Length - (payloadOffset - _clusterHeaderOffset);
        _hasCluster = true;
    }

    private async ValueTask CloseClusterAsync(CancellationToken cancellationToken)
    {
        if (_stream.CanSeek)
        {
            long end = _stream.Position;
            long payloadSize = end - _clusterPayloadOffset;
            _stream.Position = _clusterHeaderOffset + 4; // Cluster ID is 4 bytes (0x1f43b675).
            Span<byte> sizeBytes = stackalloc byte[8];
            WriteSize8(sizeBytes, payloadSize);
            await _stream.WriteAsync(sizeBytes.ToArray(), cancellationToken).ConfigureAwait(false);
            _stream.Position = end;
        }
        _hasCluster = false;
    }

    private async ValueTask WriteBytesAsync(byte[] bytes, CancellationToken cancellationToken)
    {
        await _stream.WriteAsync(bytes, cancellationToken).ConfigureAwait(false);
        _bytesWritten += bytes.Length;
    }

    private byte[] BuildBlockElement(TrackState state, short relativeTicks, bool? isSync, long? durationNs,
        ReadOnlySpan<byte> payload, out long elementOffsetInCluster)
    {
        _scratch.SetLength(0);
        long? discardPadding = null;
        long? blockDurationTicks = null;

        if (durationNs is long duration)
        {
            if (state.Definition.CodecId == "opus")
            {
                long encodedNs = OpusPacketTiming.DurationAt48Khz(payload, 0) * NanosecondsPerSecond / 48_000;
                if (duration < encodedNs)
                {
                    discardPadding = encodedNs - duration;
                    blockDurationTicks = Math.Max(0, ScaleToTicks(duration, _options.TimestampScaleNanoseconds));
                }
            }
            else if (state.Definition.DefaultDurationNanoseconds == 0 || duration != state.Definition.DefaultDurationNanoseconds)
            {
                blockDurationTicks = Math.Max(0, ScaleToTicks(duration, _options.TimestampScaleNanoseconds));
            }
        }

        bool useBlockGroup = discardPadding.HasValue || blockDurationTicks.HasValue;
        byte trackVintLength = VintWidth(state.Definition.Id.NativeId);
        int blockPayloadLength = checked(trackVintLength + 3 + payload.Length);

        if (!useBlockGroup)
        {
            elementOffsetInCluster = _clusterBytes;
            WriteId(_scratch, MatroskaMetadata.SimpleBlock);
            WriteSize(_scratch, (ulong)blockPayloadLength);
            WriteVintValue(_scratch, state.Definition.Id.NativeId, trackVintLength);
            WriteInt16BigEndian(_scratch, relativeTicks);
            _scratch.WriteByte((isSync ?? true) ? (byte)0x80 : (byte)0x00);
            _scratch.Write(payload);
            return _scratch.ToArray();
        }

        elementOffsetInCluster = _clusterBytes;
        using var groupBody = new MemoryStream(blockPayloadLength + 32);
        WriteId(groupBody, 0xa1); // Block
        WriteSize(groupBody, (ulong)blockPayloadLength);
        WriteVintValue(groupBody, state.Definition.Id.NativeId, trackVintLength);
        WriteInt16BigEndian(groupBody, relativeTicks);
        groupBody.WriteByte(0x00);
        groupBody.Write(payload);

        if (blockDurationTicks is long durTicks)
            WriteUnsignedElement(groupBody, 0x9b, (ulong)durTicks);
        if (isSync == false)
            WriteSignedElement(groupBody, 0xfb, -1);
        if (discardPadding is long pad)
            WriteSignedElement(groupBody, 0x75a2, pad);

        WriteId(_scratch, MatroskaMetadata.BlockGroup);
        WriteSize(_scratch, (ulong)groupBody.Length);
        _scratch.Write(groupBody.GetBuffer(), 0, (int)groupBody.Length);
        return _scratch.ToArray();
    }

    private static byte[] BuildPreamble(MuxOptions options, MuxTrackDefinition[] tracks, Dictionary<uint, TrackState> map,
        out long segmentSizeRelative, out long segmentPayloadRelative)
    {
        using var output = new MemoryStream(512);
        using var ebml = new MemoryStream(64);
        WriteUnsignedElement(ebml, 0x4286, 1);
        WriteUnsignedElement(ebml, 0x42f7, 1);
        WriteUnsignedElement(ebml, 0x42f2, 4);
        WriteUnsignedElement(ebml, 0x42f3, 8);
        WriteAsciiElement(ebml, 0x4282, options.Format == MediaContainerFormat.WebM ? "webm" : "matroska");
        WriteUnsignedElement(ebml, 0x4287, options.Format == MediaContainerFormat.WebM ? 2UL : 4UL);
        WriteUnsignedElement(ebml, 0x4285, 2);

        WriteId(output, MatroskaMetadata.Header);
        WriteSize(output, (ulong)ebml.Length);
        output.Write(ebml.GetBuffer(), 0, (int)ebml.Length);

        WriteId(output, MatroskaMetadata.Segment);
        segmentSizeRelative = output.Length;
        output.Write(UnknownLength);
        segmentPayloadRelative = output.Length;

        using var info = new MemoryStream(64);
        WriteUnsignedElement(info, 0x2ad7b1, (ulong)options.TimestampScaleNanoseconds);
        WriteAsciiElement(info, 0x4d80, "Broiler.Media");
        WriteAsciiElement(info, 0x5741, "Broiler.Media");
        WriteId(output, MatroskaMetadata.Info);
        WriteSize(output, (ulong)info.Length);
        output.Write(info.GetBuffer(), 0, (int)info.Length);

        using var tracksElement = new MemoryStream(256);
        foreach (MuxTrackDefinition track in tracks)
        {
            TrackState state = map[track.Id.NativeId];
            using var entry = new MemoryStream(128);
            WriteUnsignedElement(entry, 0xd7, track.Id.NativeId);
            WriteUnsignedElement(entry, 0x73c5, track.Id.NativeId);
            WriteUnsignedElement(entry, 0x83, track.Kind == MediaKind.Video ? 1UL : 2UL);
            WriteUnsignedElement(entry, 0x9c, 1);
            WriteAsciiElement(entry, 0x86, state.MatroskaCodecId);
            if (track.DefaultDurationNanoseconds > 0)
                WriteUnsignedElement(entry, 0x23e383, (ulong)track.DefaultDurationNanoseconds);
            if (track.CodecDelayNanoseconds > 0)
                WriteUnsignedElement(entry, 0x56aa, (ulong)track.CodecDelayNanoseconds);
            if (track.SeekPreRollNanoseconds > 0)
                WriteUnsignedElement(entry, 0x56bb, (ulong)track.SeekPreRollNanoseconds);
            if (!track.CodecConfiguration.IsEmpty)
                WriteBytesElement(entry, 0x63a2, track.CodecConfiguration.Span);

            if (track.Kind == MediaKind.Video && (track.PixelWidth.HasValue || track.PixelHeight.HasValue))
            {
                using var video = new MemoryStream(32);
                if (track.PixelWidth is int w)
                    WriteUnsignedElement(video, 0xb0, (ulong)w);
                if (track.PixelHeight is int h)
                    WriteUnsignedElement(video, 0xba, (ulong)h);
                WriteId(entry, 0xe0);
                WriteSize(entry, (ulong)video.Length);
                entry.Write(video.GetBuffer(), 0, (int)video.Length);
            }
            else if (track.Kind == MediaKind.Audio && (track.SampleRate.HasValue || track.Channels.HasValue))
            {
                using var audio = new MemoryStream(32);
                if (track.SampleRate is int rate)
                    WriteFloat64Element(audio, 0xb5, rate);
                if (track.Channels is int ch)
                    WriteUnsignedElement(audio, 0x9f, (ulong)ch);
                WriteId(entry, 0xe1);
                WriteSize(entry, (ulong)audio.Length);
                entry.Write(audio.GetBuffer(), 0, (int)audio.Length);
            }

            WriteId(tracksElement, 0xae);
            WriteSize(tracksElement, (ulong)entry.Length);
            tracksElement.Write(entry.GetBuffer(), 0, (int)entry.Length);
        }

        WriteId(output, MatroskaMetadata.Tracks);
        WriteSize(output, (ulong)tracksElement.Length);
        output.Write(tracksElement.GetBuffer(), 0, (int)tracksElement.Length);
        return output.ToArray();
    }

    private static byte[] BuildCues(List<CueEntry> cues)
    {
        using var body = new MemoryStream(cues.Count * 32);
        foreach (CueEntry cue in cues)
        {
            using var point = new MemoryStream(32);
            WriteUnsignedElement(point, 0xb3, (ulong)cue.TimeTicks);
            using var pos = new MemoryStream(24);
            WriteUnsignedElement(pos, 0xf7, cue.Track);
            WriteUnsignedElement(pos, 0xf1, (ulong)cue.ClusterPosition);
            WriteUnsignedElement(pos, 0xf0, (ulong)cue.RelativePosition);
            WriteUnsignedElement(pos, 0x5378, cue.BlockNumber);

            WriteId(point, 0xb7);
            WriteSize(point, (ulong)pos.Length);
            point.Write(pos.GetBuffer(), 0, (int)pos.Length);

            WriteId(body, 0xbb);
            WriteSize(body, (ulong)point.Length);
            body.Write(point.GetBuffer(), 0, (int)point.Length);
        }

        using var element = new MemoryStream((int)body.Length + 12);
        WriteId(element, MatroskaMetadata.Cues);
        WriteSize(element, (ulong)body.Length);
        element.Write(body.GetBuffer(), 0, (int)body.Length);
        return element.ToArray();
    }

    private static string MapCodecId(MuxTrackDefinition track, bool webm)
    {
        string id = track.CodecId.ToLowerInvariant();
        string mapped = (track.Kind, id) switch
        {
            (MediaKind.Video, "vp8") => "V_VP8",
            (MediaKind.Video, "vp9") => "V_VP9",
            (MediaKind.Video, "av1") => "V_AV1",
            (MediaKind.Audio, "opus") => "A_OPUS",
            (MediaKind.Audio, "vorbis") => "A_VORBIS",
            (MediaKind.Video, "h264") when !webm => "V_MPEG4/ISO/AVC",
            (MediaKind.Audio, "aac") when !webm => "A_AAC",
            _ => throw new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat,
                $"Codec '{track.CodecId}' ({track.Kind}) is not supported for {(webm ? "WebM" : "Matroska")} muxing.")),
        };

        if (id is "opus" or "vorbis" or "h264" or "aac" && track.CodecConfiguration.IsEmpty)
            throw new MediaException(new MediaError(MediaErrorCode.InvalidData,
                $"Track {track.Id.NativeId} ({track.CodecId}) requires codec private configuration."));

        return mapped;
    }

    private static bool AllAudio(IReadOnlyList<MuxTrackDefinition> tracks)
    {
        foreach (MuxTrackDefinition track in tracks)
        {
            if (track.Kind != MediaKind.Audio)
                return false;
        }
        return true;
    }

    private static long ToNanoseconds(long ticks, DemuxTimeBase timeBase)
    {
        if (timeBase.Numerator == 1 && timeBase.Denominator == NanosecondsPerSecond)
            return ticks;
        Int128 ns = (Int128)ticks * timeBase.Numerator * NanosecondsPerSecond / timeBase.Denominator;
        if (ns < long.MinValue || ns > long.MaxValue)
            throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "Packet timestamp overflows nanoseconds."));
        return (long)ns;
    }

    private static long ScaleToTicks(long nanoseconds, long timestampScale)
    {
        long ticks = nanoseconds / timestampScale;
        if (nanoseconds % timestampScale >= timestampScale / 2)
            ticks++;
        return ticks;
    }

    private static long CheckedAdd(long a, long b, string message)
    {
        Int128 sum = (Int128)a + b;
        if (sum < long.MinValue || sum > long.MaxValue)
            throw new MediaException(new MediaError(MediaErrorCode.InvalidData, message));
        return (long)sum;
    }

    private static long CheckedSubtract(long a, long b)
    {
        Int128 diff = (Int128)a - b;
        return diff < long.MinValue ? long.MinValue : diff > long.MaxValue ? long.MaxValue : (long)diff;
    }

    private static void WriteId(Stream output, uint id)
    {
        int bytes = id <= 0xff ? 1 : id <= 0xffff ? 2 : id <= 0xffffff ? 3 : 4;
        for (int i = bytes - 1; i >= 0; i--)
            output.WriteByte((byte)(id >> (i * 8)));
    }

    private static byte VintWidth(ulong value)
    {
        for (int width = 1; width <= 8; width++)
        {
            ulong max = width == 8 ? (1UL << 56) - 2 : (1UL << (width * 7)) - 2;
            if (value <= max)
                return (byte)width;
        }
        throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "EBML integer exceeds 56 bits."));
    }

    private static void WriteSize(Stream output, ulong size)
    {
        byte width = VintWidth(size);
        WriteVintValue(output, size, width);
    }

    private static void WriteVintValue(Stream output, ulong value, byte width)
    {
        ulong encoded = value | (1UL << (width * 7));
        for (int i = width - 1; i >= 0; i--)
            output.WriteByte((byte)(encoded >> (i * 8)));
    }

    private static void WriteSize8(Span<byte> destination, long size)
    {
        ulong encoded = (ulong)size | (1UL << 56);
        BinaryPrimitives.WriteUInt64BigEndian(destination, encoded);
    }

    private static void WriteInt16BigEndian(Stream output, short value)
    {
        Span<byte> bytes = stackalloc byte[2];
        BinaryPrimitives.WriteInt16BigEndian(bytes, value);
        output.Write(bytes);
    }

    private static void WriteUnsignedElement(Stream output, uint id, ulong value)
    {
        WriteId(output, id);
        int width = value == 0 ? 1 : 0;
        if (width == 0)
        {
            ulong temp = value;
            while (temp != 0)
            {
                width++;
                temp >>= 8;
            }
        }
        WriteSize(output, (ulong)width);
        for (int i = width - 1; i >= 0; i--)
            output.WriteByte((byte)(value >> (i * 8)));
    }

    private static void WriteSignedElement(Stream output, uint id, long value)
    {
        WriteId(output, id);
        int width = 1;
        while (width < 8)
        {
            long min = -(1L << (width * 8 - 1));
            long max = (1L << (width * 8 - 1)) - 1;
            if (value >= min && value <= max)
                break;
            width++;
        }
        WriteSize(output, (ulong)width);
        for (int i = width - 1; i >= 0; i--)
            output.WriteByte((byte)(value >> (i * 8)));
    }

    private static void WriteFloat64Element(Stream output, uint id, double value)
    {
        WriteId(output, id);
        WriteSize(output, 8);
        Span<byte> bytes = stackalloc byte[8];
        BinaryPrimitives.WriteDoubleBigEndian(bytes, value);
        output.Write(bytes);
    }

    private static void WriteAsciiElement(Stream output, uint id, string value) =>
        WriteBytesElement(output, id, Encoding.ASCII.GetBytes(value));

    private static void WriteBytesElement(Stream output, uint id, ReadOnlySpan<byte> value)
    {
        WriteId(output, id);
        WriteSize(output, (ulong)value.Length);
        output.Write(value);
    }

    private sealed class TrackState(MuxTrackDefinition definition, string matroskaCodecId)
    {
        public MuxTrackDefinition Definition { get; } = definition;
        public string MatroskaCodecId { get; } = matroskaCodecId;
        public long? LastDecodeNs { get; set; }
        public long? LastAnchorNs { get; set; }
    }

    private readonly record struct CueEntry(uint Track, long TimeTicks, long ClusterPosition,
        long RelativePosition, ulong BlockNumber);
}
