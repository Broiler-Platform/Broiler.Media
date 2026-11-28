// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   7
// Annotated:        7/7
// Exempt:           6
// Human-reviewed:   0/7
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Image;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=59BABC
// Hairs-Human:        PENDING
public sealed class ImageFrame
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=39AD98
    // Hairs-Human:        PENDING
    public ImageFrame(ImageBuffer pixels, int delayNumerator, int delayDenominator)
        : this(pixels, delayNumerator, delayDenominator, DelayFromParts(delayNumerator, delayDenominator))
    {
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=7CB803
    // Hairs-Human:        PENDING
    public ImageFrame(ImageBuffer pixels, TimeSpan duration)
        : this(pixels, 0, 100, duration)
    {
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=4B3E49
    // Hairs-Human:        PENDING
    private ImageFrame(ImageBuffer pixels, int delayNumerator, int delayDenominator, TimeSpan duration)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(delayNumerator);
        ArgumentOutOfRangeException.ThrowIfNegative(delayDenominator);
        ArgumentOutOfRangeException.ThrowIfLessThan(duration, TimeSpan.Zero);

        Pixels = pixels ?? throw new ArgumentNullException(nameof(pixels));
        DelayNumerator = delayNumerator;
        DelayDenominator = delayDenominator;
        Duration = duration;
    }

    public ImageBuffer Pixels { get; }

    public int DelayNumerator { get; }

    public int DelayDenominator { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=F9CC39
    // Hairs-Human:        PENDING
    public TimeSpan Delay => Duration;

    public TimeSpan Duration { get; }

    /// <summary>
    /// The duration this frame occupies on an animation timeline, with the very short
    /// delays browsers refuse to honour replaced by <see cref="DefaultAnimationDuration"/>.
    /// GIFs in the wild carry 0 or 10 ms delays meaning "as fast as possible"; every engine
    /// substitutes a tenth of a second rather than spin, so a timeline built from the raw
    /// <see cref="Duration"/> would run far ahead of the browser reference it is compared
    /// against. Used by <see cref="ImageSequence.FrameIndexAt"/>; the raw
    /// <see cref="Duration"/> is left untouched for callers that re-encode.
    /// </summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=4D061A
    // Hairs-Human:        PENDING
    public TimeSpan EffectiveDuration => Duration < AnimationDurationThreshold ? DefaultAnimationDuration : Duration;

    /// <summary>Delays below this are treated as "unspecified" — Blink's threshold, which is
    /// what the Chromium screenshots the renderer is compared against use.</summary>
    public static TimeSpan AnimationDurationThreshold { get; } = TimeSpan.FromMilliseconds(11);

    /// <summary>The duration substituted for a delay below <see cref="AnimationDurationThreshold"/>.</summary>
    public static TimeSpan DefaultAnimationDuration { get; } = TimeSpan.FromMilliseconds(100);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=DAE39E
    // Hairs-Human:        PENDING
    private static TimeSpan DelayFromParts(int numerator, int denominator)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(numerator);
        ArgumentOutOfRangeException.ThrowIfNegative(denominator);

        return TimeSpan.FromSeconds(numerator / (double)(denominator == 0 ? 100 : denominator));
    }
}
