// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   4
// Annotated:        4/4
// Exempt:           0
// Human-reviewed:   0/4
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       4
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=453EC4
// Hairs-Human:        PENDING
internal static class Mp3ScalefactorBands
{
    // Long-block widths from the MPEG Layer III scalefactor-band boundaries.
    // The MPEG-2.5 extension reuses the 16 kHz layout at 11.025 and 12 kHz.
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=80877B
    // Hairs-Human:        PENDING
    public static ReadOnlySpan<byte> GetLongWidths(Mp3FrameHeader header) => header.SampleRate switch
    {
        44_100 => [4, 4, 4, 4, 4, 4, 6, 6, 8, 8, 10, 12, 16, 20, 24, 28, 34, 42, 50, 54, 76, 158],
        48_000 => [4, 4, 4, 4, 4, 4, 6, 6, 6, 8, 10, 12, 16, 18, 22, 28, 34, 40, 46, 54, 54, 192],
        32_000 => [4, 4, 4, 4, 4, 4, 6, 6, 8, 10, 12, 16, 20, 24, 30, 38, 46, 56, 68, 84, 102, 26],
        24_000 => [6, 6, 6, 6, 6, 6, 8, 10, 12, 14, 16, 18, 22, 26, 32, 38, 46, 54, 62, 70, 76, 36],
        8_000 => [12, 12, 12, 12, 12, 12, 16, 20, 24, 28, 32, 40, 48, 56, 64, 76, 90, 2, 2, 2, 2, 2],
        _ => [6, 6, 6, 6, 6, 6, 8, 10, 12, 14, 16, 20, 24, 28, 32, 38, 46, 52, 60, 68, 58, 54],
    };

    // Short-block widths count lines in a single window.
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=CADFB4
    // Hairs-Human:        PENDING
    public static ReadOnlySpan<byte> GetShortWidths(Mp3FrameHeader header) => header.SampleRate switch
    {
        44_100 => [4, 4, 4, 4, 6, 8, 10, 12, 14, 18, 22, 30, 56],
        48_000 => [4, 4, 4, 4, 6, 6, 10, 12, 14, 16, 20, 26, 66],
        32_000 => [4, 4, 4, 4, 6, 8, 12, 16, 20, 26, 34, 42, 12],
        22_050 => [4, 4, 4, 6, 6, 8, 10, 14, 18, 26, 32, 42, 18],
        24_000 => [4, 4, 4, 6, 8, 10, 12, 14, 18, 24, 32, 44, 12],
        8_000 => [8, 8, 8, 12, 16, 20, 24, 28, 36, 2, 2, 2, 26],
        _ => [4, 4, 4, 6, 8, 10, 12, 14, 18, 24, 30, 40, 18],
    };

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=8AC26E
    // Hairs-Human:        PENDING
    public static int Sum(ReadOnlySpan<byte> widths, int bands)
    {
        int lines = 0;
        foreach (byte width in widths[..bands])
            lines += width;

        return lines;
    }
}
