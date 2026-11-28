// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   31
// Annotated:        31/31
// Exempt:           12
// Human-reviewed:   0/31
// IP risk:          Low
// Security risk:    High
// Criteria:         6/6
// Resource impact:  7/10 max
// Unverified:       31
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Audio.Managed;

// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; CS=8; CL=4; Fingerprint=441847
// Hairs-Falsified-If: a RIFF/WAVE stream whose data chunk holds more samples than MaxDecodedSamples is decoded into audio buffers instead of failing with LimitExceeded
// Hairs-Human:        PENDING
public sealed class WaveAudioCodec : AudioCodec
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=8058F2
    // Hairs-Human:        PENDING
    private static readonly FourCc Wave = FourCc.FromBytes("WAVE"u8);

    public static MediaCodecDescriptor CodecDescriptor { get; } = new(new MediaCodecId("broiler.audio.wave.managed"),
        "Broiler managed RIFF/WAVE PCM", MediaKind.Audio, MediaCodecCapabilities.Decode | MediaCodecCapabilities.Streaming,
        [
            new MediaFormatDescriptor("WAVE",
                ["audio/wav", "audio/wave", "audio/x-wav"],
                [".wav", ".wave"],
                ["pcm"]),
        ]);

    // Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=A3C25B
    // Hairs-Human:        PENDING
    public WaveAudioCodec() : base(CodecDescriptor) { }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; CS=8; CL=4; Fingerprint=2C2420
    // Hairs-Falsified-If: a prefix shorter than 12 bytes, or one with RIFF at offset 0 but not WAVE at offset 8, is reported as a certain WAVE match
    // Hairs-Human:        PENDING
    public override ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        ReadOnlySpan<byte> prefix = request.Prefix.Span;
        MediaProbeResult result = RiffReader.TryProbeFormType(prefix, out FourCc formType) && formType == Wave
                ? MediaProbeResult.Match(MediaKind.Audio, MediaProbeConfidence.Certain, "WAVE", "audio/wav", 12)
                : MediaProbeResult.NoMatch(MediaKind.Audio);

        return ValueTask.FromResult(result);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=A06B9D
    // Hairs-Human:        PENDING
    public override MediaTrackSupportResult ProbeTrack(MediaKind kind, string codecId,
        ReadOnlyMemory<byte> codecConfiguration = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        if (kind != MediaKind.Audio || !string.Equals(codecId, "pcm", StringComparison.OrdinalIgnoreCase))
            return MediaTrackSupportResult.UnsupportedCodec();

        if (!TryParseTrackConfiguration(codecConfiguration.Span, out _, out string? error, out _))
            return MediaTrackSupportResult.UnsupportedConfiguration(error);

        return MediaTrackSupportResult.Supported();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=65CBE1
    // Hairs-Human:        PENDING
    public override IAudioPacketDecoder CreatePacketDecoder(string codecId, ReadOnlyMemory<byte> codecConfiguration = default,
        AudioDecodeOptions? options = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        if (!string.Equals(codecId, "pcm", StringComparison.OrdinalIgnoreCase))
            throw Unsupported($"WAVE codec cannot decode track codec '{codecId}'.");

        AudioDecodeOptions effective = options ?? new AudioDecodeOptions();
        ValidateOutputFormat(effective.OutputSampleFormat);
        if (!TryParseTrackConfiguration(codecConfiguration.Span, out WaveFormat format, out string? error, out bool unsupported))
            throw unsupported ? Unsupported(error!) : Invalid(error!);

        return new WavePacketDecoder(format, effective);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=4; CS=8; CL=4; Fingerprint=31D0A4
    // Hairs-Falsified-If: a stream with no data chunk, or with a data chunk ahead of its fmt chunk, returns an AudioStreamInfo instead of throwing MediaException with InvalidData
    // Hairs-Human:        PENDING
    public override async ValueTask<AudioStreamInfo> GetInfoAsync(MediaInput input,
        AudioDecodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);

        AudioDecodeOptions effectiveOptions = options ?? new AudioDecodeOptions();
        try
        {
            WaveDemuxReader reader = await WaveDemuxReader.OpenAsync(input.Stream, effectiveOptions.Limits,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            WaveStreamMetadata metadata = reader.Metadata;
            ValidateInputLimits(metadata, effectiveOptions.Limits);
            return ToStreamInfo(metadata);
        }
        catch (MediaException ex) when (ex.Error.CodecId is null)
        {
            throw new MediaException(WithCodecId(ex.Error), ex);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; CS=8; CL=4; Fingerprint=FFA33F
    // Hairs-Falsified-If: a malformed or truncated WAVE stream makes this throw something other than MediaException, or return, without FailAsync having been called on the output
    // Hairs-Human:        PENDING
    public override async ValueTask DecodeAsync(MediaInput input, IAudioOutput output,
        AudioDecodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);

        AudioDecodeOptions effectiveOptions = options ?? new AudioDecodeOptions();
        ValidateOutputFormat(effectiveOptions.OutputSampleFormat);

        try
        {
            WaveDemuxReader reader = await WaveDemuxReader.OpenAsync(input.Stream, effectiveOptions.Limits,
                maxFramesPerPacket: effectiveOptions.MaxFramesPerBuffer, cancellationToken: cancellationToken).ConfigureAwait(false);
            WaveStreamMetadata metadata = reader.Metadata;
            ValidateInputLimits(metadata, effectiveOptions.Limits);

            int outputBytesPerSample = AudioBuffer.BytesPerSample(effectiveOptions.OutputSampleFormat);
            int outputBytesPerFrame = checked(metadata.Channels * outputBytesPerSample);
            if (metadata.TotalFrames > effectiveOptions.Limits.MaxDecodedBytes / outputBytesPerFrame)
                throw Limit("WAVE output exceeds the configured decoded-byte limit.");
            int maxFrames = Math.Min(effectiveOptions.MaxFramesPerBuffer, int.MaxValue / Math.Max(metadata.BlockAlign, outputBytesPerFrame));
            if (maxFrames <= 0)
                throw new MediaException(new MediaError(MediaErrorCode.LimitExceeded, "Audio buffer size would exceed the supported allocation limit."));

            var format = new WaveFormat(metadata.SampleRate, metadata.Channels, metadata.BitsPerSample, metadata.BlockAlign, metadata.ByteRate);
            while (await reader.ReadPacketAsync(cancellationToken).ConfigureAwait(false) is { } packet)
            {
                await WriteConvertedAsync(packet.Payload.Span, format, effectiveOptions, packet.PresentationTimestamp!.Value,
                    (int)packet.Duration!.Value, output, cancellationToken).ConfigureAwait(false);
            }

            await output.CompleteAsync(cancellationToken).ConfigureAwait(false);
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
        catch (Exception ex)
        {
            var error = new MediaError(MediaErrorCode.InvalidData, "WAVE decode failed.", Id);
            await SignalFailureAsync(output, error).ConfigureAwait(false);
            throw new MediaException(error, ex);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=183F6D
    // Hairs-Human:        PENDING
    private static ValueTask WriteConvertedAsync(ReadOnlySpan<byte> payload, WaveFormat format,
        AudioDecodeOptions options, long frameIndex, int frameCount, IAudioOutput output, CancellationToken cancellationToken)
    {
        byte[] converted = ConvertSamples(payload, format, options.OutputSampleFormat, frameCount);
        var buffer = new AudioBuffer(converted, options.OutputSampleFormat, format.SampleRate, format.Channels, frameCount,
            FramesToTime(frameIndex, format.SampleRate), FramesToTime(frameCount, format.SampleRate));
        return output.WriteAsync(buffer, cancellationToken);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=0E337F
    // Hairs-Human:        PENDING
    private static void ValidateInputLimits(WaveStreamMetadata metadata, MediaLimits limits)
    {
        if (metadata.DataByteLength > limits.MaxDecodedBytes)
            throw Limit("WAVE data exceeds the configured decoded-byte limit.");
        if (metadata.TotalFrames > limits.MaxDecodedSamples / metadata.Channels)
            throw Limit("WAVE data exceeds the configured decoded-sample limit.");
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=72B174
    // Hairs-Human:        PENDING
    private static bool TryParseTrackConfiguration(ReadOnlySpan<byte> configuration, out WaveFormat format,
        out string? error, out bool unsupported)
    {
        format = default;
        if (!WaveDemuxReader.TryParseFormat(configuration, out int sampleRate, out int channels,
                out int bitsPerSample, out int blockAlign, out int byteRate, out error, out unsupported))
            return false;

        format = new WaveFormat(sampleRate, channels, bitsPerSample, blockAlign, byteRate);
        return true;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=8; CL=4; Fingerprint=723405
    // Hairs-Falsified-If: a converted sample is written at an offset other than its sample index times the output sample size, so channels come out of interleave order
    // Hairs-Human:        PENDING
    private static byte[] ConvertSamples(ReadOnlySpan<byte> source, WaveFormat format, AudioSampleFormat outputFormat, int frameCount)
    {
        int sampleCount = checked(frameCount * format.Channels);
        int outputBytesPerSample = AudioBuffer.BytesPerSample(outputFormat);
        byte[] output = new byte[checked(sampleCount * outputBytesPerSample)];

        for (int sampleIndex = 0; sampleIndex < sampleCount; sampleIndex++)
        {
            int sourceOffset = sampleIndex * format.SourceBytesPerSample;
            int sample = ReadPcmSample(source.Slice(sourceOffset, format.SourceBytesPerSample), format.BitsPerSample);
            int outputOffset = sampleIndex * outputBytesPerSample;

            if (outputFormat == AudioSampleFormat.PcmS16Interleaved)
            {
                short value = ConvertToInt16(sample, format.BitsPerSample);
                BinaryPrimitives.WriteInt16LittleEndian(output.AsSpan(outputOffset, 2), value);
            }
            else
            {
                float value = ConvertToFloat(sample, format.BitsPerSample);
                BinaryPrimitives.WriteSingleLittleEndian(output.AsSpan(outputOffset, 4), value);
            }
        }

        return output;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=0; CS=8; CL=4; Fingerprint=37185D
    // Hairs-Falsified-If: the unsigned 8-bit byte 0x00 is read as anything other than -128, or a 16, 24 or 32-bit sample is read in big-endian byte order
    // Hairs-Human:        PENDING
    private static int ReadPcmSample(ReadOnlySpan<byte> source, int bitsPerSample) => bitsPerSample switch
    {
        8 => source[0] - 128,
        16 => BinaryPrimitives.ReadInt16LittleEndian(source),
        24 => SignExtend24(source[0] | (source[1] << 8) | (source[2] << 16)),
        32 => BinaryPrimitives.ReadInt32LittleEndian(source),
        _ => throw Unsupported($"Unsupported PCM bit depth {bitsPerSample}."),
    };

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=0; CS=8; CL=4; Fingerprint=379C82
    // Hairs-Human:        PENDING
    private static int SignExtend24(int value) => (value & 0x800000) != 0 ? value | unchecked((int)0xFF000000) : value;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=0; CS=8; CL=4; Fingerprint=B50310
    // Hairs-Human:        PENDING
    private static short ConvertToInt16(int sample, int bitsPerSample) => bitsPerSample switch
    {
        8 => checked((short)(sample << 8)),
        16 => checked((short)sample),
        24 => checked((short)(sample >> 8)),
        32 => checked((short)(sample >> 16)),
        _ => throw Unsupported($"Unsupported PCM bit depth {bitsPerSample}."),
    };

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=0; CS=8; CL=4; Fingerprint=57B1DF
    // Hairs-Human:        PENDING
    private static float ConvertToFloat(int sample, int bitsPerSample) => bitsPerSample switch
    {
        8 => sample / 128f,
        16 => sample / 32768f,
        24 => sample / 8388608f,
        32 => sample / 2147483648f,
        _ => throw Unsupported($"Unsupported PCM bit depth {bitsPerSample}."),
    };

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=0; CS=8; CL=4; Fingerprint=C5C474
    // Hairs-Human:        PENDING
    private static TimeSpan FramesToTime(long frames, int sampleRate)
    {
        Int128 ticks = (Int128)frames * TimeSpan.TicksPerSecond / sampleRate;
        if (ticks > long.MaxValue)
            throw Limit("WAVE duration exceeds TimeSpan.");
        return TimeSpan.FromTicks((long)ticks);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=0040E2
    // Hairs-Human:        PENDING
    private static void ValidateOutputFormat(AudioSampleFormat format)
    {
        if (format is not (AudioSampleFormat.PcmS16Interleaved or AudioSampleFormat.Float32Interleaved))
            throw Unsupported($"WAVE decode cannot output {format}.");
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
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=EF9B44
    // Hairs-Human:        PENDING
    private static AudioStreamInfo ToStreamInfo(WaveStreamMetadata metadata)
    {
        AudioSampleFormat sourceFormat = metadata.BitsPerSample switch
        {
            8 => AudioSampleFormat.PcmU8Interleaved,
            16 => AudioSampleFormat.PcmS16Interleaved,
            24 => AudioSampleFormat.PcmS24Interleaved,
            32 => AudioSampleFormat.PcmS32Interleaved,
            _ => throw Unsupported($"Unsupported PCM bit depth {metadata.BitsPerSample}."),
        };
        return new AudioStreamInfo(metadata.SampleRate, metadata.Channels, sourceFormat,
            FramesToTime(metadata.TotalFrames, metadata.SampleRate), metadata.TotalFrames,
            metadata.BitsPerSample, metadata.BlockAlign, metadata.ByteRate);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=CD5A22
    // Hairs-Human:        PENDING
    private static MediaException Invalid(string message, long? byteOffset = null) =>
        new(new MediaError(MediaErrorCode.InvalidData, message, CodecDescriptor.Id, byteOffset));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=98899A
    // Hairs-Human:        PENDING
    private static MediaException Unsupported(string message, long? byteOffset = null) =>
        new(new MediaError(MediaErrorCode.UnsupportedFormat, message, CodecDescriptor.Id, byteOffset));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=9767F7
    // Hairs-Human:        PENDING
    private static MediaException Limit(string message, long? byteOffset = null) =>
        new(new MediaError(MediaErrorCode.LimitExceeded, message, CodecDescriptor.Id, byteOffset));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=5F0B7D
    // Hairs-Human:        PENDING
    private static MediaError WithCodecId(MediaError error) =>
        error.CodecId is null ? new MediaError(error.Code, error.Message, CodecDescriptor.Id, error.ByteOffset) : error;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=76521B
    // Hairs-Human:        PENDING
    private readonly struct WaveFormat(int sampleRate, int channels, int bitsPerSample, int blockAlign, int byteRate)
    {
        public int SampleRate { get; } = sampleRate;
        public int Channels { get; } = channels;
        public int BitsPerSample { get; } = bitsPerSample;
        public int BlockAlign { get; } = blockAlign;
        public int ByteRate { get; } = byteRate;
        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=BFADF0
        // Hairs-Human:        PENDING
        public int SourceBytesPerSample => (BitsPerSample + 7) / 8;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=CB58D4
    // Hairs-Human:        PENDING
    private sealed class WavePacketDecoder : IAudioPacketDecoder
    {
        private readonly WaveFormat _format;
        private readonly AudioDecodeOptions _options;
        private readonly int _outputBytesPerFrame;
        private long _decodedFrames;
        private bool _disposed;

        // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=AB04A3
        // Hairs-Human:        PENDING
        public WavePacketDecoder(WaveFormat format, AudioDecodeOptions options)
        {
            _format = format;
            _options = options;
            _outputBytesPerFrame = checked(format.Channels * AudioBuffer.BytesPerSample(options.OutputSampleFormat));
            StreamInfo = new AudioStreamInfo(format.SampleRate, format.Channels, options.OutputSampleFormat,
                bitsPerSample: format.BitsPerSample, blockAlign: format.BlockAlign, byteRate: format.ByteRate);
        }

        public AudioStreamInfo StreamInfo { get; }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=1D4E2F
        // Hairs-Human:        PENDING
        public async ValueTask DecodePacketAsync(ReadOnlyMemory<byte> payload, TimeSpan? timestamp, IAudioOutput output,
            CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(output);
            cancellationToken.ThrowIfCancellationRequested();

            if (payload.Length % _format.BlockAlign != 0)
                throw Invalid("WAVE packet payload is not aligned to a sample frame.");

            int totalFrames = payload.Length / _format.BlockAlign;
            if (totalFrames > _options.Limits.MaxDecodedSamples / _format.Channels - _decodedFrames ||
                totalFrames > _options.Limits.MaxDecodedBytes / _outputBytesPerFrame - _decodedFrames)
            {
                throw Limit("WAVE output exceeds the configured decoded limits.");
            }

            TimeSpan baseTime = timestamp ?? FramesToTime(_decodedFrames, _format.SampleRate);
            int maxChunk = Math.Max(1, Math.Min(_options.MaxFramesPerBuffer, int.MaxValue / Math.Max(_format.BlockAlign, _outputBytesPerFrame)));
            for (int offset = 0; offset < totalFrames;)
            {
                cancellationToken.ThrowIfCancellationRequested();
                int count = Math.Min(maxChunk, totalFrames - offset);
                ReadOnlySpan<byte> slice = payload.Span.Slice(offset * _format.BlockAlign, count * _format.BlockAlign);
                byte[] converted = ConvertSamples(slice, _format, _options.OutputSampleFormat, count);
                TimeSpan start = baseTime + FramesToTime(offset, _format.SampleRate);
                var buffer = new AudioBuffer(converted, _options.OutputSampleFormat, _format.SampleRate, _format.Channels, count,
                    start, FramesToTime(count, _format.SampleRate));
                try
                {
                    await output.WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    throw new MediaException(new MediaError(MediaErrorCode.OutputFailed, "WAVE output write failed.", CodecDescriptor.Id), ex);
                }

                offset += count;
            }

            _decodedFrames += totalFrames;
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=4A03A3
        // Hairs-Human:        PENDING
        public ValueTask CompleteAsync(IAudioOutput output, CancellationToken cancellationToken = default)
        {
            ObjectDisposedException.ThrowIf(_disposed, this);
            ArgumentNullException.ThrowIfNull(output);
            return output.CompleteAsync(cancellationToken);
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=3A8E0A
        // Hairs-Human:        PENDING
        public void Dispose() => _disposed = true;
    }
}
