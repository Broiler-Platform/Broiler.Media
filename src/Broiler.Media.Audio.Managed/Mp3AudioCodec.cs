// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   24
// Annotated:        24/24
// Exempt:           6
// Human-reviewed:   0/24
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       24
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed;

/// <summary>Streams MPEG Layer III audio as interleaved signed 16-bit or float32 PCM.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=FBE1BB
// Hairs-Human:        PENDING
public sealed class Mp3AudioCodec : AudioCodec
{
    public static MediaCodecDescriptor CodecDescriptor { get; } = new(
        new MediaCodecId("broiler.audio.mp3.managed"), "Broiler managed MPEG Layer III", MediaKind.Audio,
        MediaCodecCapabilities.Decode | MediaCodecCapabilities.Streaming,
        [new MediaFormatDescriptor("MP3", ["audio/mpeg", "audio/mp3", "audio/x-mp3"], [".mp3"], ["mp3"])]);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=7FD9C8
    // Hairs-Human:        PENDING
    public Mp3AudioCodec() : base(CodecDescriptor) { }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=36D33E
    // Hairs-Human:        PENDING
    public override ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(Mp3FrameReader.Probe(request.Prefix.Span, request.Hints));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=F61102
    // Hairs-Human:        PENDING
    public override MediaTrackSupportResult ProbeTrack(MediaKind kind, string codecId,
        ReadOnlyMemory<byte> codecConfiguration = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        if (kind != MediaKind.Audio || !string.Equals(codecId, "mp3", StringComparison.OrdinalIgnoreCase))
            return MediaTrackSupportResult.UnsupportedCodec();

        if (!codecConfiguration.IsEmpty)
            return MediaTrackSupportResult.UnsupportedConfiguration("MP3 tracks use self-describing frames and do not accept out-of-band configuration.");

        return MediaTrackSupportResult.Supported();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=7E0345
    // Hairs-Human:        PENDING
    public override IAudioPacketDecoder CreatePacketDecoder(string codecId, ReadOnlyMemory<byte> codecConfiguration = default,
        AudioDecodeOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        if (!string.Equals(codecId, "mp3", StringComparison.OrdinalIgnoreCase))
            throw new MediaException(Error(MediaErrorCode.UnsupportedFormat, $"MP3 codec cannot decode track codec '{codecId}'."));
        if (!codecConfiguration.IsEmpty)
            throw new MediaException(Error(MediaErrorCode.UnsupportedFormat, "MP3 tracks do not support out-of-band configuration."));

        AudioDecodeOptions effective = options ?? new AudioDecodeOptions();
        ValidateFormat(effective.OutputSampleFormat);
        return new Mp3PacketDecoder(effective);
    }

    /// <summary>
    /// Reports the requested decoded PCM representation. Seekable inputs are
    /// rewound after inspection. Forward-only inspection consumes its initial
    /// lookahead and may leave duration and frame count unknown.
    /// </summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=E70C04
    // Hairs-Human:        PENDING
    public override async ValueTask<AudioStreamInfo> GetInfoAsync(MediaInput input,
        AudioDecodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();
        AudioDecodeOptions effectiveOptions = options ?? new AudioDecodeOptions();
        ValidateFormat(effectiveOptions.OutputSampleFormat);
        Stream stream = input.Stream;
        long? originalPosition = stream.CanSeek ? stream.Position : null;
        try
        {
            ValidateEncodedLength(stream, originalPosition, effectiveOptions.Limits);
            var reader = new Mp3FrameReader(stream, effectiveOptions.Limits);
            AudioStart start = await ReadStartAsync(reader, cancellationToken).ConfigureAwait(false);
            Mp3FrameHeader header = start.FirstAudio.Header;
            long? frames;
            if (originalPosition.HasValue)
            {
                frames = await CountDecodedFramesAsync(reader, start, effectiveOptions, cancellationToken).ConfigureAwait(false);
            }
            else
            {
                Mp3SideInformation side = Mp3SideInformation.Parse(start.FirstAudio);
                frames = start.MetadataFrame is { } tag && side.MainDataBegin == 0
                    ? start.Metadata.GetDeclaredSampleFrames(tag, header, effectiveOptions.Limits)
                    : null;
                if (frames is long declared)
                    Mp3PcmOutput.ValidateLimit(declared, header, effectiveOptions);
            }

            TimeSpan? duration = frames is long known ? Mp3PcmOutput.TimeAt(known, header.SampleRate) : null;
            return new AudioStreamInfo(header.SampleRate, header.Channels, effectiveOptions.OutputSampleFormat, duration, frames);
        }
        catch (MediaException ex) when (ex.Error.CodecId is null)
        {
            throw new MediaException(WithCodecId(ex.Error), ex);
        }
        catch (IOException ex)
        {
            throw new MediaException(Error(MediaErrorCode.InvalidData, "Could not read MP3 input."), ex);
        }
        finally
        {
            if (originalPosition is long position)
                stream.Position = position;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=480E69
    // Hairs-Human:        PENDING
    public override async ValueTask DecodeAsync(MediaInput input, IAudioOutput output,
        AudioDecodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        AudioDecodeOptions effectiveOptions = options ?? new AudioDecodeOptions();
        ValidateFormat(effectiveOptions.OutputSampleFormat);

        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            Stream stream = input.Stream;
            ValidateEncodedLength(stream, stream.CanSeek ? stream.Position : null, effectiveOptions.Limits);
            var reader = new Mp3FrameReader(stream, effectiveOptions.Limits);
            AudioStart start = await ReadStartAsync(reader, cancellationToken).ConfigureAwait(false);
            var decoder = new Mp3PcmDecoder();
            var destination = new Mp3PcmOutput(output, start.FirstAudio.Header, start.Metadata, effectiveOptions);
            long audioFrameCount = 0;
            bool decoded = false;
            for (Mp3Frame? frame = start.FirstAudio; frame is not null;
                frame = await reader.ReadFrameAsync(cancellationToken).ConfigureAwait(false))
            {
                cancellationToken.ThrowIfCancellationRequested();
                ValidateChannels(frame, start.FirstAudio.Header);
                float[]? pcm = decoder.Decode(frame);
                audioFrameCount++;
                if (pcm is not null)
                    decoded = true;

                await destination.AppendAsync(pcm, cancellationToken).ConfigureAwait(false);
            }

            ValidateCompletion(start, audioFrameCount, decoded);
            await CompleteOutputAsync(output, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (MediaException ex)
        {
            MediaError error = WithCodecId(ex.Error);
            await SignalFailureAsync(output, error).ConfigureAwait(false);
            if (ex.Error.CodecId is not null)
                throw;

            throw new MediaException(error, ex);
        }
        catch (IOException ex)
        {
            MediaError error = Error(MediaErrorCode.InvalidData, "Could not read MP3 input.");
            await SignalFailureAsync(output, error).ConfigureAwait(false);
            throw new MediaException(error, ex);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=446ECB
    // Hairs-Human:        PENDING
    private static async ValueTask<AudioStart> ReadStartAsync(Mp3FrameReader reader, CancellationToken cancellationToken)
    {
        Mp3Frame first = await reader.ReadFrameAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new MediaException(Error(MediaErrorCode.InvalidData, "No MP3 audio frame found."));
        Mp3Metadata metadata = Mp3Metadata.Read(first);
        if (!metadata.IsTagFrame)
            return new(first, null, metadata);

        Mp3Frame audio = await reader.ReadFrameAsync(cancellationToken).ConfigureAwait(false)
            ?? throw new MediaException(Error(MediaErrorCode.InvalidData, "MP3 metadata is missing its audio frames.", first.Offset));
        return new(audio, first, metadata);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=F7FD06
    // Hairs-Human:        PENDING
    private static async ValueTask<long> CountDecodedFramesAsync(Mp3FrameReader reader, AudioStart start,
        AudioDecodeOptions options, CancellationToken cancellationToken)
    {
        var decoder = new Mp3MainDataDecoder();
        Mp3FrameHeader header = start.FirstAudio.Header;
        long frames = 0, skipped = 0;
        for (Mp3Frame? frame = start.FirstAudio; frame is not null;
            frame = await reader.ReadFrameAsync(cancellationToken).ConfigureAwait(false))
        {
            ValidateChannels(frame, header);
            if (decoder.Decode(frame) is null)
                skipped++;

            frames++;
            Mp3PcmOutput.ValidateLimit(CountTrimmedFrames(start.Metadata, header, frames, skipped), header, options);
        }

        ValidateCompletion(start, frames, frames > skipped);
        return CountTrimmedFrames(start.Metadata, header, frames, skipped);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=8A476D
    // Hairs-Human:        PENDING
    private static long CountTrimmedFrames(Mp3Metadata metadata, Mp3FrameHeader header, long frames, long skipped)
    {
        long skippedSamples = skipped * header.SamplesPerFrame;
        long firstSample = Math.Max(skippedSamples, metadata.StartTrim);
        return Math.Max(0, frames * header.SamplesPerFrame - firstSample - metadata.EndTrim);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=E2626E
    // Hairs-Human:        PENDING
    private static void ValidateCompletion(AudioStart start, long frames, bool decoded)
    {
        if (!decoded)
            throw new MediaException(Error(MediaErrorCode.InvalidData, "No MP3 frame had enough reservoir data to decode.", start.FirstAudio.Offset));

        if (start.Metadata.StartTrim != 0 && frames != start.Metadata.AudioFrames)
            throw new MediaException(Error(MediaErrorCode.InvalidData, "MP3 audio frame count differs from its gapless tag.", start.MetadataFrame?.Offset));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=0DD999
    // Hairs-Human:        PENDING
    private static void ValidateChannels(Mp3Frame frame, Mp3FrameHeader first)
    {
        if (frame.Header.Channels != first.Channels)
            throw new MediaException(Error(MediaErrorCode.UnsupportedFormat,
                "The MP3 output channel count changed within the stream.", frame.Offset));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=ADB664
    // Hairs-Human:        PENDING
    private static void ValidateEncodedLength(Stream stream, long? position, MediaLimits limits)
    {
        if (position is long start && stream.Length - start > limits.MaxEncodedBytes)
            throw new MediaException(Error(MediaErrorCode.LimitExceeded, "MP3 encoded byte limit exceeded.", limits.MaxEncodedBytes));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=B57A79
    // Hairs-Human:        PENDING
    private static void ValidateFormat(AudioSampleFormat format)
    {
        if (format is not (AudioSampleFormat.PcmS16Interleaved or AudioSampleFormat.Float32Interleaved))
            throw new MediaException(Error(MediaErrorCode.UnsupportedFormat, $"MP3 decode cannot output {format}."));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=77584E
    // Hairs-Human:        PENDING
    private static async ValueTask CompleteOutputAsync(IAudioOutput output, CancellationToken cancellationToken)
    {
        try
        {
            await output.CompleteAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            throw new MediaException(Error(MediaErrorCode.OutputFailed, "MP3 output completion failed."), ex);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=DB55B4
    // Hairs-Human:        PENDING
    private static async ValueTask SignalFailureAsync(IAudioOutput output, MediaError error)
    {
        try
        {
            await output.FailAsync(error).ConfigureAwait(false);
        }
        catch
        {
            // Preserve the original decode or output exception.
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=9B64C4
    // Hairs-Human:        PENDING
    internal static MediaError Error(MediaErrorCode code, string message, long? offset = null) =>
        new(code, message, CodecDescriptor.Id, offset);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=B3E09C
    // Hairs-Human:        PENDING
    private static MediaError WithCodecId(MediaError error) =>
        error.CodecId is not null ? error : Error(error.Code, error.Message, error.ByteOffset);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=2EAFD8
    // Hairs-Human:        PENDING
    private readonly record struct AudioStart(Mp3Frame FirstAudio, Mp3Frame? MetadataFrame, Mp3Metadata Metadata);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=6D84B8
    // Hairs-Human:        PENDING
    private sealed class Mp3PacketDecoder(AudioDecodeOptions options) : IAudioPacketDecoder
    {
        private readonly Mp3PcmDecoder _decoder = new();
        private Mp3FrameHeader? _firstHeader;
        private Mp3PcmOutput? _pcmOutput;
        private long _offset;
        private bool _disposed;

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=C7DCE8
        // Hairs-Human:        PENDING
        public AudioStreamInfo StreamInfo => _firstHeader is { } header
            ? new AudioStreamInfo(header.SampleRate, header.Channels, options.OutputSampleFormat)
            : new AudioStreamInfo(44_100, 2, options.OutputSampleFormat);

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=953D6B
        // Hairs-Human:        PENDING
        public async ValueTask DecodePacketAsync(ReadOnlyMemory<byte> payload, TimeSpan? timestamp, IAudioOutput output,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(output);
            cancellationToken.ThrowIfCancellationRequested();

            if (!Mp3FrameHeader.TryParse(payload.Span, out Mp3FrameHeader header))
                throw new MediaException(Error(MediaErrorCode.InvalidData, "Invalid MP3 packet frame header."));

            int expectedLength = header.FrameLength ?? payload.Length;
            if (payload.Length != expectedLength || payload.Length < header.MainDataOffset)
                throw new MediaException(Error(MediaErrorCode.InvalidData, "Invalid MP3 packet frame length."));

            if (_firstHeader is null)
            {
                _firstHeader = header;
                _pcmOutput = new Mp3PcmOutput(output, header, default, options);
            }
            else if (header.Channels != _firstHeader.Value.Channels)
            {
                throw new MediaException(Error(MediaErrorCode.UnsupportedFormat, "The MP3 output channel count changed within the stream."));
            }

            var frame = new Mp3Frame(_offset, header, payload.ToArray());
            _offset += payload.Length;
            try
            {
                float[]? pcm = _decoder.Decode(frame);
                await _pcmOutput!.AppendAsync(pcm, cancellationToken).ConfigureAwait(false);
            }
            catch (MediaException ex) when (ex.Error.CodecId is null)
            {
                throw new MediaException(WithCodecId(ex.Error), ex);
            }
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=2EE612
        // Hairs-Human:        PENDING
        public ValueTask CompleteAsync(IAudioOutput output, CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(output);
            return CompleteOutputAsync(output, cancellationToken);
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=27815C
        // Hairs-Human:        PENDING
        public void Dispose()
        {
            _disposed = true;
            _decoder.Reset();
        }
    }
}
