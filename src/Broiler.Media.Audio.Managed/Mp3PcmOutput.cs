// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   6
// Annotated:        6/6
// Exempt:           4
// Human-reviewed:   0/6
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  6/10 max
// Unverified:       6
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=A1363C
// Hairs-Human:        PENDING
internal sealed class Mp3PcmOutput(IAudioOutput output, Mp3FrameHeader header, Mp3Metadata metadata, AudioDecodeOptions options)
{
    private readonly float[]? _tail = metadata.EndTrim == 0
        ? null
        : new float[(metadata.EndTrim + header.SamplesPerFrame) * header.Channels];
    private int _startTrim = metadata.StartTrim;
    private int _retained;
    private long _written;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=DDCEC4
    // Hairs-Human:        PENDING
    public async ValueTask AppendAsync(float[]? samples, CancellationToken cancellationToken)
    {
        int skip = Math.Min(_startTrim, header.SamplesPerFrame);
        _startTrim -= skip;
        if (samples is null || skip == header.SamplesPerFrame)
            return;

        int channels = header.Channels;
        int available = samples.Length / channels - skip;
        if (_tail is null)
        {
            await WriteAsync(samples.AsMemory(skip * channels), cancellationToken).ConfigureAwait(false);
            return;
        }

        samples.AsSpan(skip * channels).CopyTo(_tail.AsSpan(_retained * channels));
        int buffered = _retained + available;
        int release = Math.Max(0, buffered - metadata.EndTrim);
        await WriteAsync(_tail.AsMemory(0, release * channels), cancellationToken).ConfigureAwait(false);
        _retained = buffered - release;
        _tail.AsSpan(release * channels, _retained * channels).CopyTo(_tail);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=E4B0E1
    // Hairs-Human:        PENDING
    private async ValueTask WriteAsync(ReadOnlyMemory<float> samples, CancellationToken cancellationToken)
    {
        int channels = header.Channels;
        int frameCount = samples.Length / channels;
        ValidateLimit(checked(_written + frameCount), header, options);
        for (int offset = 0; offset < frameCount;)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int count = Math.Min(frameCount - offset, options.MaxFramesPerBuffer);
            byte[] bytes = ConvertSamples(samples.Span.Slice(offset * channels, count * channels), options.OutputSampleFormat);
            TimeSpan start = TimeAt(_written, header.SampleRate);
            TimeSpan end = TimeAt(_written + count, header.SampleRate);
            var buffer = new AudioBuffer(bytes, options.OutputSampleFormat, header.SampleRate, channels, count, start, end - start);
            try
            {
                await output.WriteAsync(buffer, cancellationToken).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                throw new MediaException(Mp3AudioCodec.Error(MediaErrorCode.OutputFailed, "MP3 output write failed."), ex);
            }

            offset += count;
            _written += count;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; Fingerprint=928B36
    // Hairs-Falsified-If: malformed or truncated input to ConvertSamples(ReadOnlySpan<float>, AudioSampleFormat) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    internal static byte[] ConvertSamples(ReadOnlySpan<float> samples, AudioSampleFormat format)
    {
        int size = AudioBuffer.BytesPerSample(format);
        var bytes = new byte[samples.Length * size];
        if (format == AudioSampleFormat.PcmS16Interleaved)
        {
            for (int index = 0; index < samples.Length; index++)
            {
                float rounded = MathF.Round(samples[index] * 32768);
                short sample = (short)Math.Clamp(rounded, short.MinValue, short.MaxValue);
                BinaryPrimitives.WriteInt16LittleEndian(bytes.AsSpan(index * size), sample);
            }
        }
        else
        {
            for (int index = 0; index < samples.Length; index++)
                BinaryPrimitives.WriteSingleLittleEndian(bytes.AsSpan(index * size), samples[index]);
        }

        return bytes;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=E18B80
    // Hairs-Human:        PENDING
    internal static void ValidateLimit(long frames, Mp3FrameHeader header, AudioDecodeOptions options)
    {
        int channels = header.Channels;
        if (frames > options.Limits.MaxDecodedSamples / channels)
            throw new MediaException(Mp3AudioCodec.Error(MediaErrorCode.LimitExceeded, "MP3 decoded sample limit exceeded."));

        int bytesPerFrame = channels * AudioBuffer.BytesPerSample(options.OutputSampleFormat);
        if (frames > options.Limits.MaxDecodedBytes / bytesPerFrame)
            throw new MediaException(Mp3AudioCodec.Error(MediaErrorCode.LimitExceeded, "MP3 decoded byte limit exceeded."));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=04D70D
    // Hairs-Human:        PENDING
    internal static TimeSpan TimeAt(long sampleFrame, int sampleRate) =>
        TimeSpan.FromTicks(checked(sampleFrame / sampleRate * TimeSpan.TicksPerSecond +
            sampleFrame % sampleRate * TimeSpan.TicksPerSecond / sampleRate));
}
