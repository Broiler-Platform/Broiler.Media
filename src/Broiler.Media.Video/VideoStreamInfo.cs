// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           7
// Human-reviewed:   0/2
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Video;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=51EE75
// Hairs-Human:        PENDING
public sealed class VideoStreamInfo
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=2; Fingerprint=21D614
    // Hairs-Human:        PENDING
    public VideoStreamInfo(int codedWidth, int codedHeight, int displayWidth, int displayHeight, 
        TimeSpan? duration = null, double? frameRateHint = null, int rotationDegrees = 0)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(codedWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(codedHeight);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(displayWidth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(displayHeight);

        if (duration < TimeSpan.Zero)
            throw new ArgumentOutOfRangeException(nameof(duration));

        if (frameRateHint <= 0)
            throw new ArgumentOutOfRangeException(nameof(frameRateHint));

        CodedWidth = codedWidth;
        CodedHeight = codedHeight;
        DisplayWidth = displayWidth;
        DisplayHeight = displayHeight;
        Duration = duration;
        FrameRateHint = frameRateHint;
        RotationDegrees = rotationDegrees;
    }

    public int CodedWidth { get; }

    public int CodedHeight { get; }

    public int DisplayWidth { get; }

    public int DisplayHeight { get; }

    public TimeSpan? Duration { get; }

    public double? FrameRateHint { get; }

    public int RotationDegrees { get; }
}

