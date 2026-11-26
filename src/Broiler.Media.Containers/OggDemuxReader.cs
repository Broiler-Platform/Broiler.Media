using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

internal sealed class OggDemuxReader(OggPageReader pages, DemuxLimits limits) : IDemuxReader
{
    private readonly Dictionary<uint, LogicalStream> _streams = new();
    private readonly List<DemuxTrack> _tracks = [];
    private readonly Queue<DemuxPacket> _ready = new();
    private int _link;
    private int _streamsSeen;
    private int _active;
    private bool _bosPhase = true;
    private bool _atEnd;
    private int _pendingBytes;
    private int _metadataBytes;

    public IReadOnlyList<DemuxTrack> Tracks => _tracks.ToArray();

    public static async ValueTask<OggDemuxReader> OpenAsync(Stream stream, MediaLimits? mediaLimits = null,
        DemuxLimits? demuxLimits = null, CancellationToken cancellationToken = default)
    {
        var reader = new OggDemuxReader(new OggPageReader(stream, mediaLimits), demuxLimits ?? DemuxLimits.Default);
        await reader.FillAsync(cancellationToken).ConfigureAwait(false);
        if (reader._tracks.Count == 0)
            throw new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat, "Ogg contains no supported logical streams."));
        return reader;
    }

    public async ValueTask<DemuxPacket?> ReadPacketAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await FillAsync(cancellationToken).ConfigureAwait(false);
        if (!_ready.TryDequeue(out DemuxPacket? packet))
            return null;

        _pendingBytes -= packet.Payload.Length;
        return packet;
    }

    private async ValueTask FillAsync(CancellationToken cancellationToken)
    {
        while (_ready.Count == 0 && !_atEnd)
        {
            OggPage? page = await pages.ReadPageAsync(cancellationToken).ConfigureAwait(false);
            if (page is null)
            {
                if (_active != 0)
                    throw ContainerStream.Invalid("Ogg ended before all logical streams finished.", pages.Offset);
                _atEnd = true;
                return;
            }

            ProcessPage(page, cancellationToken);
        }
    }

    private void ProcessPage(OggPage page, CancellationToken cancellationToken)
    {
        bool bos = page.Flags.HasFlag(OggPageFlags.BeginningOfStream);
        bool eos = page.Flags.HasFlag(OggPageFlags.EndOfStream);
        bool continued = page.Flags.HasFlag(OggPageFlags.ContinuedPacket);
        LogicalStream stream = bos ? StartStream(page) : FindStream(page);
        if (page.SequenceNumber != stream.NextSequence || continued != (stream.Partial is not null))
            throw Invalid(page, "Ogg page sequence gap or inconsistent packet continuation.");
        stream.NextSequence++;

        var completed = new List<(byte[] Bytes, int Duration)>();
        int start = 0, end = 0;
        bool hasCompletePacket = false;
        bool flacHeaders = stream.Flac is not null && stream.HeaderStage < stream.HeaderCount;
        foreach (byte lace in page.SegmentTable.Span)
        {
            end += lace;
            if (lace == 255)
                continue;

            hasCompletePacket = true;
            ReadOnlySpan<byte> fragment = page.Payload.Span[start..end];
            ChargeBytes(stream, fragment.Length, page);
            byte[] packet = Complete(stream, fragment);
            if (stream.HeaderStage < stream.HeaderCount)
            {
                _pendingBytes -= packet.Length;
                ReadHeader(stream, packet, page, cancellationToken);
                flacHeaders |= stream.Flac is not null;
            }
            else
            {
                if (stream.Flac is not null && eos && packet.Length == 0)
                {
                    start = end;
                    continue;
                }
                int duration = PacketDuration(stream, packet, page, cancellationToken);
                completed.Add((packet, duration));
            }
            start = end;
        }

        if (end > start)
        {
            int length = end - start;
            ChargeBytes(stream, length, page);
            (stream.Partial ??= new MemoryStream()).Write(page.Payload.Span[start..end]);
        }

        if (flacHeaders && (completed.Count != 0 || (hasCompletePacket && page.GranulePosition != 0)))
            throw Invalid(page, "Ogg FLAC headers must use separate zero-granule pages.");
        if (page.GranulePosition < -1 || (!hasCompletePacket && page.GranulePosition != -1 &&
                                         !(flacHeaders && page.GranulePosition == 0) &&
                                         !(eos && page.SegmentTable.IsEmpty)))
            throw Invalid(page, "Invalid Ogg page granule position.");
        if (bos && (stream.HeaderStage != 1 || stream.Partial is not null || page.GranulePosition != 0))
            throw Invalid(page, "An Ogg identification page must contain one complete header.");
        if (completed.Count != 0)
            QueuePackets(stream, completed, page, eos);
        if (eos)
        {
            if (stream.Partial is not null || stream.HeaderStage != stream.HeaderCount)
                throw Invalid(page, "Ogg logical stream ended with an incomplete packet or headers.");
            stream.Flac?.ValidateEnd(page.Offset);
            stream.Ended = true;
            _active--;
        }
    }

    private static int PacketDuration(LogicalStream stream, ReadOnlySpan<byte> packet, OggPage page, CancellationToken ct)
    {
        if (stream.Flac is { } flac)
        {
            FlacFrameLayout frame = FlacFrameParser.ParsePacket(packet, stream.FlacInfo, page.Offset, ct);
            flac.Accept(frame, page.Offset);
            return frame.Samples;
        }
        return stream.Vorbis is { } vorbis ? vorbis.Duration(packet, page.Offset) :
            OpusPacketTiming.DurationAt48Khz(packet, page.Offset);
    }

    private LogicalStream StartStream(OggPage page)
    {
        if (_active == 0 && _streams.Count != 0)
        {
            _streams.Clear();
            _link++;
            _bosPhase = true;
        }
        if (!_bosPhase || _streams.ContainsKey(page.StreamSerialNumber))
            throw Invalid(page, "Unexpected or duplicate Ogg beginning-of-stream page.");
        if (_streamsSeen == limits.MaxLogicalStreams)
            throw Limit(page, "Ogg logical stream limit exceeded.");
        _streamsSeen++;

        var stream = new LogicalStream(new DemuxTrackId(page.StreamSerialNumber, _link));
        _streams.Add(page.StreamSerialNumber, stream);
        _active++;
        return stream;
    }

    private LogicalStream FindStream(OggPage page)
    {
        _bosPhase = false;
        if (!_streams.TryGetValue(page.StreamSerialNumber, out LogicalStream? stream) || stream.Ended)
            throw Invalid(page, "Ogg page has no active logical stream.");
        return stream;
    }

    private static byte[] Complete(LogicalStream stream, ReadOnlySpan<byte> tail)
    {
        if (stream.Partial is not { } partial)
            return tail.ToArray();

        var result = new byte[checked((int)partial.Length + tail.Length)];
        partial.GetBuffer().AsSpan(0, (int)partial.Length).CopyTo(result);
        tail.CopyTo(result.AsSpan((int)partial.Length));
        partial.Dispose();
        stream.Partial = null;
        return result;
    }

    private void ReadHeader(LogicalStream stream, byte[] packet, OggPage page, CancellationToken cancellationToken)
    {
        if (stream.HeaderStage == 0)
        {
            Identify(stream, packet, page);
        }
        else if (stream.Flac is not null)
        {
            ReadFlacMetadata(stream, packet, page, cancellationToken);
        }
        else if (stream.Codec == "opus")
        {
            ReadComments(packet, "OpusTags"u8, framingBit: false, page, cancellationToken);
            Publish(stream, stream.Identification);
        }
        else if (stream.HeaderStage == 1)
        {
            ReadComments(packet, "\x03vorbis"u8, framingBit: true, page, cancellationToken);
            stream.Comment = packet;
        }
        else
        {
            if (!packet.AsSpan().StartsWith("\x05vorbis"u8))
                throw Invalid(page, "Missing Vorbis setup header.");
            stream.Vorbis = VorbisPacketTiming.Parse(packet.AsSpan(7), stream.Channels, stream.ShortBlock,
                stream.LongBlock, page.Offset, cancellationToken);
            Publish(stream, PackVorbisHeaders(stream.Identification, stream.Comment, packet, page));
        }
        stream.HeaderStage++;
    }

    private void ReadFlacMetadata(LogicalStream stream, ReadOnlySpan<byte> block, OggPage page, CancellationToken ct)
    {
        if (block.Length < 4 || (block[0] & 127) is 0 or 127 ||
            ((block[1] << 16) | (block[2] << 8) | block[3]) != block.Length - 4)
            throw Invalid(page, "Invalid Ogg FLAC metadata packet.");
        if (stream.HeaderStage >= limits.MaxIndexEntries)
            throw Limit(page, "Ogg FLAC header packet limit exceeded.");
        if ((block[0] & 127) == 4)
            FlacStreamMetadata.ParseComments(block[4..], limits.MaxIndexEntries, page.Offset, ct);
        bool last = (block[0] & 128) != 0;
        if (stream.HeaderCount == int.MaxValue && last)
            stream.HeaderCount = stream.HeaderStage + 1;
        if (last != (stream.HeaderStage + 1 == stream.HeaderCount))
            throw Invalid(page, "Ogg FLAC header count disagrees with the final metadata flag.");
        if (last)
            Publish(stream, stream.Identification.AsSpan(17).ToArray());
    }

    private static void ReadComments(ReadOnlySpan<byte> packet, ReadOnlySpan<byte> signature, bool framingBit,
        OggPage page, CancellationToken cancellationToken)
    {
        if (!packet.StartsWith(signature))
            throw Invalid(page, "Invalid Ogg codec comment header.");
        ReadOnlySpan<byte> remaining = SkipCommentString(packet[signature.Length..], page);
        if (remaining.Length < 4)
            throw Invalid(page, "Truncated Ogg codec comment count.");

        uint count = BinaryPrimitives.ReadUInt32LittleEndian(remaining);
        remaining = remaining[4..];
        if (count > remaining.Length / 4)
            throw Invalid(page, "Ogg codec comment count exceeds the packet size.");
        for (uint i = 0; i < count; i++)
        {
            if ((i & 4095) == 0)
                cancellationToken.ThrowIfCancellationRequested();
            remaining = SkipCommentString(remaining, page);
        }
        if (framingBit && (remaining.IsEmpty || (remaining[0] & 1) == 0))
            throw Invalid(page, "Missing Vorbis comment framing bit.");
    }

    private static ReadOnlySpan<byte> SkipCommentString(ReadOnlySpan<byte> bytes, OggPage page)
    {
        if (bytes.Length < 4)
            throw Invalid(page, "Truncated Ogg codec comment length.");
        uint length = BinaryPrimitives.ReadUInt32LittleEndian(bytes);
        if (length > bytes.Length - 4)
            throw Invalid(page, "Ogg codec comment exceeds the packet size.");
        return bytes[(4 + (int)length)..];
    }

    private static void Identify(LogicalStream stream, byte[] packet, OggPage page)
    {
        ReadOnlySpan<byte> header = packet;
        if (header.StartsWith("\u007fFLAC"u8))
        {
            if (header.Length != 51 || !header[9..].StartsWith("fLaC"u8) ||
                BinaryPrimitives.ReadUInt32BigEndian(header[13..]) != 34)
                throw Invalid(page, "Invalid Ogg FLAC identification header.");
            if (header[5] != 1 || header[6] != 0)
                throw new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat, "Unsupported Ogg FLAC mapping version."));
            int headerCount = BinaryPrimitives.ReadUInt16BigEndian(header[7..]);
            stream.HeaderCount = headerCount == 0 ? int.MaxValue : headerCount + 1;
            stream.FlacInfo = FlacStreamMetadata.ParseStreamInfo(header[17..], page.Offset);
            stream.Flac = new FlacFrameTimeline(stream.FlacInfo, allowNonzeroStart: true);
            stream.Codec = "flac";
            stream.SampleRate = stream.FlacInfo.SampleRate;
        }
        else if (header.StartsWith("OpusHead"u8))
        {
            if (header.Length < 19 || header[9] == 0)
                throw Invalid(page, "Invalid Opus identification header.");
            if (header[8] >= 16)
                throw new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat, "Unsupported Opus header version."));
            int mapping = header[18];
            int channels = header[9];
            if ((mapping == 0 && channels > 2) || (mapping != 0 && header.Length < 21 + channels))
                throw Invalid(page, "Invalid Opus channel mapping.");
            stream.Codec = "opus";
            stream.SampleRate = 48_000;
            stream.PreSkip = BinaryPrimitives.ReadUInt16LittleEndian(header[10..]);
        }
        else if (header.StartsWith("\x01vorbis"u8))
        {
            if (header.Length != 30 || header[11] == 0 || (header[29] & 1) == 0)
                throw Invalid(page, "Invalid Vorbis identification header.");
            if (BinaryPrimitives.ReadUInt32LittleEndian(header[7..]) != 0)
                throw new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat, "Unsupported Vorbis version."));
            int small = header[28] & 15;
            int large = header[28] >> 4;
            uint rate = BinaryPrimitives.ReadUInt32LittleEndian(header[12..]);
            if (small < 6 || large > 13 || large < small || rate == 0)
                throw Invalid(page, "Invalid Vorbis sample rate or block sizes.");
            stream.Codec = "vorbis";
            stream.HeaderCount = 3;
            stream.SampleRate = rate;
            stream.Channels = header[11];
            stream.ShortBlock = 1 << small;
            stream.LongBlock = 1 << large;
        }
        else
        {
            throw new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat, "Unsupported Ogg logical stream codec."));
        }

        stream.Identification = packet;
    }

    private void Publish(LogicalStream stream, byte[] config)
    {
        _tracks.Add(new DemuxTrack(stream.Id, MediaKind.Audio, stream.Codec, new DemuxTimeBase(1, stream.SampleRate), config));
        stream.Identification = [];
        stream.Comment = [];
    }

    private byte[] PackVorbisHeaders(byte[] identification, byte[] comment, byte[] setup, OggPage page)
    {
        int prefixSize = 3 + identification.Length / 255 + comment.Length / 255;
        if (prefixSize > limits.MaxMetadataBytes - _metadataBytes)
            throw Limit(page, "Ogg metadata byte limit exceeded.");
        _metadataBytes += prefixSize;

        var config = new byte[prefixSize + identification.Length + comment.Length + setup.Length];
        config[0] = 2;
        int offset = WriteLacing(config, 1, identification.Length);
        offset = WriteLacing(config, offset, comment.Length);
        identification.CopyTo(config, offset);
        comment.CopyTo(config, offset + identification.Length);
        setup.CopyTo(config, offset + identification.Length + comment.Length);
        return config;
    }

    private static int WriteLacing(byte[] bytes, int offset, int size)
    {
        while (size >= 255)
        {
            bytes[offset++] = 255;
            size -= 255;
        }
        bytes[offset++] = (byte)size;
        return offset;
    }

    private void QueuePackets(LogicalStream stream, List<(byte[] Bytes, int Duration)> packets, OggPage page, bool eos)
    {
        if (page.GranulePosition < 0)
            throw Invalid(page, "A completed Ogg audio packet requires a page granule position.");

        int total = 0;
        foreach (var packet in packets)
            total += packet.Duration;

        long granule = page.GranulePosition;
        if (stream.Flac is { } flac && granule != flac.NextSample)
            throw Invalid(page, "Ogg FLAC granule position disagrees with the frame sample position.");
        if (eos && granule < stream.PreSkip)
            throw Invalid(page, "Ogg final granule position precedes Opus pre-skip.");

        long firstMinimum = stream.Vorbis is null ? 0 : -packets[0].Duration;
        long start = stream.NextGranule ?? (eos ? Math.Max(firstMinimum, granule - total) : granule - total);
        if (start < (stream.NextGranule ?? firstMinimum) || granule < start ||
            (!eos && granule - start != total) || (eos && granule - start > total))
            throw Invalid(page, "Ogg granule position disagrees with the packet durations.");

        foreach ((byte[] bytes, int nominalDuration) in packets)
        {
            long duration = Math.Min(nominalDuration, granule - start);
            long timestamp = start - stream.PreSkip;
            _ready.Enqueue(new DemuxPacket(stream.Id, timestamp, timestamp, duration, true, bytes));
            start += duration;
        }
        stream.NextGranule = granule;
    }

    private void ChargeBytes(LogicalStream stream, int bytes, OggPage page)
    {
        if (bytes > limits.MaxPendingPacketBytes - _pendingBytes)
            throw Limit(page, "Ogg pending packet byte limit exceeded.");
        if (stream.HeaderStage < stream.HeaderCount)
        {
            if (bytes > limits.MaxMetadataBytes - _metadataBytes)
                throw Limit(page, "Ogg metadata byte limit exceeded.");
            _metadataBytes += bytes;
        }
        _pendingBytes += bytes;
    }

    private static MediaException Invalid(OggPage page, string message) => ContainerStream.Invalid(message, page.Offset);

    private static MediaException Limit(OggPage page, string message) =>
        new(new MediaError(MediaErrorCode.LimitExceeded, message, byteOffset: page.Offset));

    private sealed class LogicalStream(DemuxTrackId id)
    {
        public DemuxTrackId Id { get; } = id;
        public uint NextSequence;
        public bool Ended;
        public MemoryStream? Partial;
        public int HeaderStage;
        public int HeaderCount = 2;
        public string Codec = string.Empty;
        public byte[] Identification = [];
        public byte[] Comment = [];
        public long SampleRate;
        public int Channels;
        public int ShortBlock;
        public int LongBlock;
        public int PreSkip;
        public VorbisPacketTiming? Vorbis;
        public FlacStreamInfo FlacInfo;
        public FlacFrameTimeline? Flac;
        public long? NextGranule;
    }
}
