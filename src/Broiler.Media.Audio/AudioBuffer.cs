// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   5
// Annotated:        5/5
// Exempt:           7
// Human-reviewed:   0/5
// IP risk:          Low
// Security risk:    High
// Criteria:         3/3
// Resource impact:  3/10 max
// Unverified:       5
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Audio;

// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=8; CL=2; Fingerprint=8E8B42
// Hairs-Falsified-If: a samples buffer shorter than frameCount times channels times the bytes per sample of its format is accepted
// Hairs-Human:        PENDING
public sealed class AudioBuffer
{
    // Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=Low; Security=High; Resources=3; CS=8; CL=2; Fingerprint=DAD9B4
    // Hairs-Falsified-If: a samples buffer shorter than frameCount times channels times the bytes per sample of its format is accepted
    // Hairs-Human:        PENDING
    public AudioBuffer(ReadOnlyMemory<byte> samples, AudioSampleFormat sampleFormat, int sampleRate, 
        int channels, int frameCount, TimeSpan timestamp, TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channels);
        ArgumentOutOfRangeException.ThrowIfNegative(frameCount);
        ArgumentOutOfRangeException.ThrowIfLessThan(timestamp, TimeSpan.Zero);
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, TimeSpan.Zero);

        int minimumLength = checked(frameCount * channels * BytesPerSample(sampleFormat));
        if (samples.Length < minimumLength)
            throw new ArgumentException("The audio sample buffer is smaller than the described frame count.", nameof(samples));

        Samples = samples.ToArray();
        SampleFormat = sampleFormat;
        SampleRate = sampleRate;
        Channels = channels;
        FrameCount = frameCount;
        Timestamp = timestamp;
        Duration = duration;
    }

    public ReadOnlyMemory<byte> Samples { get; }

    public AudioSampleFormat SampleFormat { get; }

    public int SampleRate { get; }

    public int Channels { get; }

    public int FrameCount { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=0; CS=8; CL=2; Fingerprint=28E98A
    // Hairs-Human:        PENDING
    public int BytesPerFrame => checked(Channels * BytesPerSample(SampleFormat));

    public TimeSpan Timestamp { get; }

    public TimeSpan Duration { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=0; CS=8; CL=2; Fingerprint=4DA2B8
    // Hairs-Human:        PENDING
    public TimeSpan EndTimestamp => Timestamp + Duration;

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=0; CS=8; CL=2; Fingerprint=B01F9E
    // Hairs-Falsified-If: Float32Interleaved or PcmS32Interleaved maps to a size other than 4, so decode output and the AudioBuffer length check are sized too small
    // Hairs-Human:        PENDING
    public static int BytesPerSample(AudioSampleFormat format) => format switch
    {
        AudioSampleFormat.PcmU8Interleaved => 1,
        AudioSampleFormat.PcmS16Interleaved => 2,
        AudioSampleFormat.PcmS24Interleaved => 3,
        AudioSampleFormat.PcmS32Interleaved => 4,
        AudioSampleFormat.Float32Interleaved => 4,
        _ => throw new MediaException(new MediaError(MediaErrorCode.InvalidData, $"Unknown audio sample format '{format}'.")),
    };
}
