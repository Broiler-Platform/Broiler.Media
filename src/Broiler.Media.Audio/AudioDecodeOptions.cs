// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           4
// Human-reviewed:   0/2
// IP risk:          Low
// Security risk:    High
// Criteria:         2/2
// Resource impact:  0/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Audio;

// Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=Low; Security=High; Resources=0; CS=8; CL=2; Fingerprint=F05F0C
// Hairs-Falsified-If: options built with limits left null decode under no MediaLimits instead of MediaLimits.Default
// Hairs-Human:        PENDING
public sealed class AudioDecodeOptions
{
    public const int DefaultMaxFramesPerBuffer = 4096;

    // Hairs-AI:           Origin=AI; Spec=ADR-0002; IP=Low; Security=High; Resources=0; CS=8; CL=2; Fingerprint=D0D6C3
    // Hairs-Falsified-If: a maxFramesPerBuffer of 0 or less is accepted, or limits left null leave Limits null instead of MediaLimits.Default
    // Hairs-Human:        PENDING
    public AudioDecodeOptions(AudioSampleFormat outputSampleFormat = AudioSampleFormat.PcmS16Interleaved, 
        int maxFramesPerBuffer = DefaultMaxFramesPerBuffer, MediaLimits? limits = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxFramesPerBuffer);

        OutputSampleFormat = outputSampleFormat;
        MaxFramesPerBuffer = maxFramesPerBuffer;
        Limits = limits ?? MediaLimits.Default;
    }

    public AudioSampleFormat OutputSampleFormat { get; }

    public int MaxFramesPerBuffer { get; }

    public MediaLimits Limits { get; }
}

