// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   5
// Annotated:        5/5
// Exempt:           1
// Human-reviewed:   0/5
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  3/10 max
// Unverified:       5
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=AFD067
// Hairs-Human:        PENDING
internal static class Mp3Stereo
{
    private const double InverseSqrt2 = 0.7071067811865475244;

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=8; CL=4; Fingerprint=E7593D
    // Hairs-Falsified-If: malformed or truncated input to Reconstruct(Mp3FrameHeader, Mp3SpectralGranule, Span<double>, Span<double>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public static void Reconstruct(Mp3FrameHeader header, Mp3SpectralGranule rightGranule,
        Span<double> left, Span<double> right)
    {
        if (header.ChannelMode != Mp3ChannelMode.JointStereo)
            return;

        bool midSide = (header.ModeExtension & 2) != 0;
        if (rightGranule.Scalefactors.IntensityPositions is not { } positions)
        {
            if (midSide)
                ApplyMidSide(left, right);

            return;
        }

        int longBands = rightGranule.Scalefactors.LongBandCount;
        ReadOnlySpan<byte> longWidths = Mp3ScalefactorBands.GetLongWidths(header)[..longBands];
        bool mpeg1 = header.Version == Mp3Version.Mpeg1;
        double intensityStep = rightGranule.Scalefactors.IntensityScale ? 0.5 : 0.25;
        bool rightHasHigherValues = false;
        int offset = left.Length;
        if (rightGranule.Info.BlockType == Mp3BlockType.Short)
        {
            ReadOnlySpan<byte> shortWidths = Mp3ScalefactorBands.GetShortWidths(header);
            int firstShortBand = rightGranule.Info.IsMixedShort ? 3 : 0;
            Span<bool> windowHasHigherValues = stackalloc bool[3];
            windowHasHigherValues.Clear();
            for (int band = shortWidths.Length - 1; band >= firstShortBand; band--)
            {
                int width = shortWidths[band];
                for (int window = 2; window >= 0; window--)
                {
                    offset -= width;
                    int index = longBands + 3 * (band - firstShortBand) + window;
                    byte position = positions.Span[index];
                    if (band == shortWidths.Length - 1)
                    {
                        int previousWidth = shortWidths[band - 1];
                        int previousOffset = offset - (3 - window) * previousWidth - window * width;
                        position = TopPosition(positions.Span[index - 3],
                            right.Slice(previousOffset, previousWidth), mpeg1);
                    }

                    ReconstructBand(left.Slice(offset, width), right.Slice(offset, width), position,
                        mpeg1, intensityStep, midSide, ref windowHasHigherValues[window]);
                }
            }

            rightHasHigherValues = windowHasHigherValues[0] || windowHasHigherValues[1] || windowHasHigherValues[2];
        }

        for (int band = longWidths.Length - 1; band >= 0; band--)
        {
            int width = longWidths[band];
            offset -= width;
            byte position = positions.Span[band];
            if (band == 21)
            {
                int previousWidth = longWidths[band - 1];
                position = TopPosition(positions.Span[band - 1],
                    right.Slice(offset - previousWidth, previousWidth), mpeg1);
            }

            ReconstructBand(left.Slice(offset, width), right.Slice(offset, width), position,
                mpeg1, intensityStep, midSide, ref rightHasHigherValues);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=518090
    // Hairs-Human:        PENDING
    private static byte TopPosition(byte previous, ReadOnlySpan<double> previousRight, bool mpeg1) =>
        previousRight.IndexOfAnyExcept(0d) < 0 ? previous : (byte)(mpeg1 ? 3 : 0);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=8D0A58
    // Hairs-Human:        PENDING
    private static void ReconstructBand(Span<double> left, Span<double> right, byte position,
        bool mpeg1, double intensityStep, bool midSide, ref bool rightHasHigherValues)
    {
        rightHasHigherValues |= right.IndexOfAnyExcept(0d) >= 0;
        if (rightHasHigherValues || position == Mp3ScalefactorDecoder.NoIntensityPosition)
        {
            if (midSide)
                ApplyMidSide(left, right);

            return;
        }

        double leftGain, rightGain;
        if (mpeg1)
        {
            if (position == 6)
            {
                leftGain = 1;
                rightGain = 0;
            }
            else
            {
                double ratio = Math.Tan(position * Math.PI / 12);
                rightGain = 1 / (1 + ratio);
                leftGain = 1 - rightGain;
            }
        }
        else
        {
            double attenuation = Math.Pow(2, -intensityStep * ((position + 1) / 2));
            (leftGain, rightGain) = (position & 1) != 0 ? (attenuation, 1d) : (1d, attenuation);
        }

        for (int i = 0; i < left.Length; i++)
        {
            right[i] = left[i] * rightGain;
            left[i] *= leftGain;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=C6C5EB
    // Hairs-Human:        PENDING
    private static void ApplyMidSide(Span<double> left, Span<double> right)
    {
        for (int i = 0; i < left.Length; i++)
        {
            double mid = left[i];
            double side = right[i];
            left[i] = (mid + side) * InverseSqrt2;
            right[i] = (mid - side) * InverseSqrt2;
        }
    }
}
