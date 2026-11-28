// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           8
// Human-reviewed:   0/2
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Audio;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=0; CS=8; CL=2; Fingerprint=86A54E
// Hairs-Human:        PENDING
public sealed class AudioStreamInfo
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=0; CS=8; CL=2; Fingerprint=E6A7C0
    // Hairs-Human:        PENDING
    public AudioStreamInfo(int sampleRate, int channels, AudioSampleFormat sourceFormat, TimeSpan? duration = null, 
        long? totalFrames = null, int bitsPerSample = 0, int blockAlign = 0, int byteRate = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(sampleRate);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(channels);
        ArgumentOutOfRangeException.ThrowIfNegative(bitsPerSample);

        if (duration < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration));

        if (totalFrames < 0)
            throw new ArgumentOutOfRangeException(nameof(totalFrames));

        SampleRate = sampleRate;
        Channels = channels;
        SourceFormat = sourceFormat;
        Duration = duration;
        TotalFrames = totalFrames;
        BitsPerSample = bitsPerSample > 0 ? bitsPerSample : checked(AudioBuffer.BytesPerSample(sourceFormat) * 8);
        BlockAlign = blockAlign > 0 ? blockAlign : checked(channels * AudioBuffer.BytesPerSample(sourceFormat));
        ByteRate = byteRate > 0 ? byteRate : checked(sampleRate * BlockAlign);
    }

    public int SampleRate { get; }

    public int Channels { get; }

    public AudioSampleFormat SourceFormat { get; }

    public TimeSpan? Duration { get; }

    public long? TotalFrames { get; }

    public int BitsPerSample { get; }

    public int BlockAlign { get; }

    public int ByteRate { get; }
}
