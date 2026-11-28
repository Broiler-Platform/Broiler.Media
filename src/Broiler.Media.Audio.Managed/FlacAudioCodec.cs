// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   20
// Annotated:        20/20
// Exempt:           6
// Human-reviewed:   0/20
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  6/10 max
// Unverified:       20
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Audio.Managed;

/// <summary>Streams native FLAC audio as interleaved PCM with frame CRC validation.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=431605
// Hairs-Human:        PENDING
public sealed class FlacAudioCodec : AudioCodec
{
    public static MediaCodecDescriptor CodecDescriptor { get; } = new(new MediaCodecId("broiler.audio.flac.managed"),
        "Broiler managed native FLAC", MediaKind.Audio, MediaCodecCapabilities.Decode | MediaCodecCapabilities.Streaming,
        [new MediaFormatDescriptor("FLAC", ["audio/flac", "audio/x-flac"], [".flac"], ["flac"])]);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=DD89FF
    // Hairs-Human:        PENDING
    public FlacAudioCodec() : base(CodecDescriptor) { }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=CD4B1A
    // Hairs-Human:        PENDING
    public override ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(FlacMetadataReader.HasInitialHeader(request.Prefix.Span)
            ? MediaProbeResult.Match(MediaKind.Audio, MediaProbeConfidence.Certain, "FLAC", "audio/flac", 8)
            : MediaProbeResult.NoMatch(MediaKind.Audio));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=DBB3F4
    // Hairs-Human:        PENDING
    public override MediaTrackSupportResult ProbeTrack(MediaKind kind, string codecId,
        ReadOnlyMemory<byte> codecConfiguration = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        if (kind != MediaKind.Audio || !string.Equals(codecId, "flac", StringComparison.OrdinalIgnoreCase))
            return MediaTrackSupportResult.UnsupportedCodec();

        if (codecConfiguration.Length != 34)
            return MediaTrackSupportResult.UnsupportedConfiguration("FLAC tracks require a 34-byte STREAMINFO configuration.");

        try
        {
            FlacStreamMetadata.ParseStreamInfo(codecConfiguration.Span, 0);
            return MediaTrackSupportResult.Supported();
        }
        catch (MediaException ex)
        {
            return MediaTrackSupportResult.UnsupportedConfiguration(ex.Error.Message);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=9B905B
    // Hairs-Human:        PENDING
    public override IAudioPacketDecoder CreatePacketDecoder(string codecId, ReadOnlyMemory<byte> codecConfiguration = default,
        AudioDecodeOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        if (!string.Equals(codecId, "flac", StringComparison.OrdinalIgnoreCase))
            throw new MediaException(Error(MediaErrorCode.UnsupportedFormat, $"FLAC codec cannot decode track codec '{codecId}'."));

        AudioDecodeOptions effective = options ?? new AudioDecodeOptions();
        ValidateFormat(effective);
        try
        {
            FlacStreamInfo info = FlacStreamMetadata.ParseStreamInfo(codecConfiguration.Span, 0);
            ValidateLimit(info.TotalSamples, info.Channels, effective);
            return new FlacPacketDecoder(info, effective);
        }
        catch (MediaException ex) when (ex.Error.CodecId is null)
        {
            throw new MediaException(WithCodec(ex.Error), ex);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=63F013
    // Hairs-Human:        PENDING
    public override async ValueTask<AudioStreamInfo> GetInfoAsync(MediaInput input, AudioDecodeOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        AudioDecodeOptions effective = options ?? new AudioDecodeOptions();
        ValidateFormat(effective);
        Stream stream = input.Stream;
        long? position = stream.CanSeek ? stream.Position : null;
        try
        {
            FlacStreamInfo info = (await FlacStreamMetadata.ReadAsync(stream, effective.Limits, cancellationToken)
                .ConfigureAwait(false)).StreamInfo;
            ValidateLimit(info.TotalSamples, info.Channels, effective);
            return new AudioStreamInfo(info.SampleRate, info.Channels, effective.OutputSampleFormat,
                info.TotalSamples == 0 ? null : TimeAt(info.TotalSamples, info.SampleRate),
                info.TotalSamples == 0 ? null : info.TotalSamples, info.BitsPerSample);
        }
        catch (MediaException ex) when (ex.Error.CodecId is null)
        {
            throw new MediaException(WithCodec(ex.Error), ex);
        }
        finally
        {
            if (position is long origin)
                stream.Position = origin;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=929BE6
    // Hairs-Human:        PENDING
    public override async ValueTask DecodeAsync(MediaInput input, IAudioOutput output, AudioDecodeOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        AudioDecodeOptions effective = options ?? new AudioDecodeOptions();
        ValidateFormat(effective);
        try
        {
            FlacDemuxReader reader = await FlacDemuxReader.OpenAsync(input.Stream, effective.Limits,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            FlacStreamInfo info = reader.Metadata.StreamInfo;
            ValidateLimit(info.TotalSamples, info.Channels, effective);
            using var decoder = new FlacPacketDecoder(info, effective);
            while (await reader.ReadPacketAsync(cancellationToken).ConfigureAwait(false) is { } packet)
            {
                await decoder.DecodeFrameAsync(packet.Payload, packet.PresentationTimestamp!.Value, output,
                    cancellationToken).ConfigureAwait(false);
            }
            await decoder.CompleteAsync(output, cancellationToken).ConfigureAwait(false);
        }
        catch (MediaException ex)
        {
            MediaError error = WithCodec(ex.Error);
            await SignalFailureAsync(output, error).ConfigureAwait(false);
            if (ex.Error.CodecId is not null)
                throw;
            throw new MediaException(error, ex);
        }
        catch (IOException ex)
        {
            MediaError error = Error(MediaErrorCode.InvalidData, "Could not read FLAC input.");
            await SignalFailureAsync(output, error).ConfigureAwait(false);
            throw new MediaException(error, ex);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=A3575D
    // Hairs-Human:        PENDING
    private static byte[] OutputBytes(long[][] samples, FlacStreamInfo info, AudioSampleFormat format, int offset, int count)
    {
        int size = AudioBuffer.BytesPerSample(format);
        byte[] bytes = new byte[count * info.Channels * size];
        long divisor = 1L << (info.BitsPerSample - 1);
        int shift = info.BitsPerSample - 16;
        int position = 0;
        for (int i = offset; i < offset + count; i++)
        {
            foreach (long[] channel in samples)
            {
                long sample = channel[i];
                if (format == AudioSampleFormat.PcmS16Interleaved)
                    BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(position), (short)(shift >= 0 ? sample >> shift : sample << -shift));
                else
                    BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(position), (float)((double)sample / divisor));
                position += size;
            }
        }
        return bytes;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=DCC491
    // Hairs-Human:        PENDING
    private static void ValidateFormat(AudioDecodeOptions options)
    {
        if (options.OutputSampleFormat is not (AudioSampleFormat.PcmS16Interleaved or AudioSampleFormat.Float32Interleaved))
            throw new MediaException(Error(MediaErrorCode.UnsupportedFormat, "FLAC output requires signed 16-bit or float32 PCM."));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=D792F4
    // Hairs-Human:        PENDING
    private static void ValidateLimit(long frames, int channels, AudioDecodeOptions options)
    {
        if (frames > options.Limits.MaxDecodedSamples / channels ||
            frames > options.Limits.MaxDecodedBytes / (channels * AudioBuffer.BytesPerSample(options.OutputSampleFormat)))
            throw new MediaException(Error(MediaErrorCode.LimitExceeded, "FLAC decoded audio exceeds the configured limit."));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=628F45
    // Hairs-Human:        PENDING
    private static TimeSpan TimeAt(long sample, int rate)
    {
        Int128 ticks = (Int128)sample * TimeSpan.TicksPerSecond / rate;
        if (ticks > long.MaxValue)
            throw new MediaException(Error(MediaErrorCode.LimitExceeded, "FLAC duration exceeds TimeSpan."));
        return TimeSpan.FromTicks((long)ticks);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=9255C9
    // Hairs-Human:        PENDING
    private static MediaError Error(MediaErrorCode code, string message) => new(code, message, CodecDescriptor.Id);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=1ECB36
    // Hairs-Human:        PENDING
    private static MediaError WithCodec(MediaError error) => error.CodecId is not null ? error :
        new MediaError(error.Code, error.Message, CodecDescriptor.Id, error.ByteOffset);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=DB55B4
    // Hairs-Human:        PENDING
    private static async ValueTask SignalFailureAsync(IAudioOutput output, MediaError error)
    {
        try { await output.FailAsync(error).ConfigureAwait(false); }
        catch { }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=35CAB1
    // Hairs-Human:        PENDING
    private sealed class FlacPacketDecoder : IAudioPacketDecoder
    {
        private readonly FlacStreamInfo _info;
        private readonly AudioDecodeOptions _options;
        private long _decodedSamples;
        private bool _disposed;

        // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=9EBC1B
        // Hairs-Human:        PENDING
        public FlacPacketDecoder(FlacStreamInfo info, AudioDecodeOptions options)
        {
            _info = info;
            _options = options;
            StreamInfo = new AudioStreamInfo(info.SampleRate, info.Channels, options.OutputSampleFormat,
                info.TotalSamples == 0 ? null : TimeAt(info.TotalSamples, info.SampleRate),
                info.TotalSamples == 0 ? null : info.TotalSamples, info.BitsPerSample);
        }

        public AudioStreamInfo StreamInfo { get; }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=F55549
        // Hairs-Human:        PENDING
        public ValueTask DecodePacketAsync(ReadOnlyMemory<byte> payload, TimeSpan? timestamp, IAudioOutput output,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(output);
            cancellationToken.ThrowIfCancellationRequested();

            try
            {
                FlacFrameLayout header = FlacFrameParser.Parse(payload.Span, _info, 0, cancellationToken);
                long samplePosition = timestamp is TimeSpan ts
                    ? (long)Math.Round(ts.TotalSeconds * _info.SampleRate)
                    : _decodedSamples;
                return DecodeFrameAsync(payload, samplePosition, output, cancellationToken, header.Samples);
            }
            catch (FlacIncompleteException ex)
            {
                throw new MediaException(Error(MediaErrorCode.InvalidData, "Truncated FLAC packet."), ex);
            }
            catch (MediaException ex) when (ex.Error.CodecId is null)
            {
                throw new MediaException(WithCodec(ex.Error), ex);
            }
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=D876C2
        // Hairs-Falsified-If: malformed or truncated input to DecodeFrameAsync(ReadOnlyMemory<byte>, long, IAudioOutput, CancellationToken, int?) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
        // Hairs-Human:        PENDING
        internal async ValueTask DecodeFrameAsync(ReadOnlyMemory<byte> payload, long startSample, IAudioOutput output,
            CancellationToken cancellationToken, int? knownFrames = null)
        {
            int frames = knownFrames ?? FlacFrameParser.Parse(payload.Span, _info, 0, cancellationToken).Samples;
            ValidateLimit(checked(_decodedSamples + frames), _info.Channels, _options);
            ValidateLimit(checked(startSample + frames), _info.Channels, _options);
            long[][] samples = new long[_info.Channels][];
            for (int channel = 0; channel < samples.Length; channel++)
                samples[channel] = new long[frames];
            FlacFrameParser.ParsePacket(payload.Span, _info, 0, cancellationToken, samples);
            _decodedSamples += frames;

            for (int offset = 0; offset < frames;)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int count = Math.Min(_options.MaxFramesPerBuffer, frames - offset);
                byte[] bytes = OutputBytes(samples, _info, _options.OutputSampleFormat, offset, count);
                TimeSpan time = TimeAt(startSample + offset, _info.SampleRate);
                var buffer = new AudioBuffer(bytes, _options.OutputSampleFormat, _info.SampleRate, _info.Channels, count,
                    time, TimeAt(startSample + offset + count, _info.SampleRate) - time);
                try
                {
                    await output.WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    throw new MediaException(Error(MediaErrorCode.OutputFailed, "FLAC output write failed."), ex);
                }
                offset += count;
            }
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=8FE777
        // Hairs-Human:        PENDING
        public async ValueTask CompleteAsync(IAudioOutput output, CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(output);
            try
            {
                await output.CompleteAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new MediaException(Error(MediaErrorCode.OutputFailed, "FLAC output completion failed."), ex);
            }
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=3A8E0A
        // Hairs-Human:        PENDING
        public void Dispose() => _disposed = true;
    }
}
