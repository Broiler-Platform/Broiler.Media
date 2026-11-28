// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   18
// Annotated:        18/18
// Exempt:           6
// Human-reviewed:   0/18
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       18
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed;

// Layer III hybrid filterbank from ISO/IEC 11172-3 §2.4.3.4.
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=E91EB0
// Hairs-Human:        PENDING
internal sealed class Mp3HybridSynthesis
{
    public const int SubbandCount = 32;
    public const int SamplesPerSubband = 18;

    private const int WindowLength = 2 * SamplesPerSubband;
    private const int ShortLines = 6;
    private const int MaxQuantizedMagnitude = 15 + ((1 << 13) - 1);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=B0C59C
    // Hairs-Human:        PENDING
    private static readonly double[] Magnitudes = CreateMagnitudeTable();
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=A1886D
    // Hairs-Human:        PENDING
    private static readonly double[] LongImdct = CreateWindowedImdct(SamplesPerSubband, Mp3BlockType.Long);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=AD783F
    // Hairs-Human:        PENDING
    private static readonly double[] StartImdct = CreateWindowedImdct(SamplesPerSubband, Mp3BlockType.Start);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=5D7970
    // Hairs-Human:        PENDING
    private static readonly double[] StopImdct = CreateWindowedImdct(SamplesPerSubband, Mp3BlockType.Stop);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=E90747
    // Hairs-Human:        PENDING
    private static readonly double[] ShortImdct = CreateWindowedImdct(ShortLines, Mp3BlockType.Short);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=D4EAEC
    // Hairs-Human:        PENDING
    private static readonly (double Cosine, double Sine)[] AliasCoefficients = CreateAliasCoefficients();

    private readonly double[] _overlap = new double[Mp3GranuleInfo.SpectralLines];

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=4DF0E9
    // Hairs-Human:        PENDING
    public void Reset() => Array.Clear(_overlap);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=18AACB
    // Hairs-Human:        PENDING
    public static void Requantize(Mp3FrameHeader header, Mp3SpectralGranule granule, Span<double> spectrum)
    {
        ReadOnlySpan<byte> widths = Mp3ScalefactorBands.GetLongWidths(header);
        ReadOnlySpan<byte> scalefactors = granule.Scalefactors.Values.Span;
        ReadOnlySpan<short> quantized = granule.Coefficients.Span;
        ReadOnlySpan<byte> pretab = [0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 1, 1, 1, 1, 2, 2, 3, 3, 3, 2, 0];
        double gainExponent = (granule.Info.GlobalGain - 210) * 0.25;
        double scalefactorStep = granule.Info.ScalefactorScale ? 1.0 : 0.5;
        int line = 0, factor = 0;
        for (; factor < granule.Scalefactors.LongBandCount; factor++)
        {
            int emphasis = granule.Scalefactors.Preflag ? pretab[factor] : 0;
            double gain = Math.Pow(2, gainExponent - scalefactorStep * (scalefactors[factor] + emphasis));
            RequantizeBand(quantized, spectrum, line, widths[factor], gain);
            line += widths[factor];
        }

        if (granule.Info.BlockType != Mp3BlockType.Short)
            return;

        ReadOnlySpan<byte> shortWidths = Mp3ScalefactorBands.GetShortWidths(header);
        ReadOnlySpan<int> subblockGains = [granule.Info.SubblockGain0, granule.Info.SubblockGain1, granule.Info.SubblockGain2];
        for (int band = granule.Info.IsMixedShort ? 3 : 0; band < shortWidths.Length; band++)
        {
            int width = shortWidths[band];
            for (int window = 0; window < 3; window++, factor++)
            {
                double gain = Math.Pow(2, gainExponent - 2 * subblockGains[window] - scalefactorStep * scalefactors[factor]);
                RequantizeBand(quantized, spectrum, line, width, gain);
                line += width;
            }
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=FAF780
    // Hairs-Human:        PENDING
    private static void RequantizeBand(ReadOnlySpan<short> quantized, Span<double> spectrum, int start, int width, double gain)
    {
        int end = start + width;
        for (int line = start; line < end; line++)
        {
            int value = quantized[line];
            spectrum[line] = value < 0 ? -Magnitudes[-value] * gain : Magnitudes[value] * gain;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=ED2F11
    // Hairs-Human:        PENDING
    public static int ReorderShort(Mp3FrameHeader header, Mp3SpectralGranule granule, Span<double> spectrum)
    {
        if (granule.Info.BlockType != Mp3BlockType.Short)
            return SubbandCount;

        int longLines = Mp3ScalefactorBands.Sum(Mp3ScalefactorBands.GetLongWidths(header), granule.Scalefactors.LongBandCount);
        ReadOnlySpan<byte> widths = Mp3ScalefactorBands.GetShortWidths(header);
        Span<double> reordered = stackalloc double[Mp3GranuleInfo.SpectralLines];
        int offset = longLines;
        for (int band = granule.Info.IsMixedShort ? 3 : 0; band < widths.Length; band++)
        {
            int width = widths[band];
            for (int line = 0; line < width; line++)
            {
                for (int window = 0; window < 3; window++)
                    reordered[offset + line * 3 + window] = spectrum[offset + window * width + line];
            }

            offset += width * 3;
        }

        reordered[longLines..].CopyTo(spectrum[longLines..]);
        return longLines / SamplesPerSubband;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=A305EF
    // Hairs-Human:        PENDING
    public static void ReduceAliases(Span<double> spectrum, int longSubbands = SubbandCount)
    {
        for (int boundary = SamplesPerSubband; boundary < longSubbands * SamplesPerSubband; boundary += SamplesPerSubband)
        {
            for (int i = 0; i < AliasCoefficients.Length; i++)
            {
                (double cosine, double sine) = AliasCoefficients[i];
                int lowerLine = boundary - 1 - i;
                int upperLine = boundary + i;
                double lower = spectrum[lowerLine];
                double upper = spectrum[upperLine];
                spectrum[lowerLine] = lower * cosine - upper * sine;
                spectrum[upperLine] = upper * cosine + lower * sine;
            }
        }
    }

    // Replaces the spectrum with time samples in subband-major order.
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=CF7AA4
    // Hairs-Human:        PENDING
    public void Transform(Span<double> spectrum, Mp3BlockType block = Mp3BlockType.Long, int longSubbands = 0)
    {
        double[] matrix = block switch
        {
            Mp3BlockType.Start => StartImdct,
            Mp3BlockType.Stop => StopImdct,
            _ => LongImdct,
        };
        Span<double> windowed = stackalloc double[WindowLength];
        for (int band = 0; band < SubbandCount; band++)
        {
            int start = band * SamplesPerSubband;
            Span<double> input = spectrum.Slice(start, SamplesPerSubband);
            if (block == Mp3BlockType.Short && band >= longSubbands)
                TransformShort(input, windowed);
            else
                TransformLong(input, windowed, band < longSubbands ? LongImdct : matrix);

            for (int sample = 0; sample < SamplesPerSubband; sample++)
            {
                double value = windowed[sample] + _overlap[start + sample];
                _overlap[start + sample] = windowed[sample + SamplesPerSubband];
                input[sample] = (band & sample & 1) != 0 ? -value : value;
            }
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=73ADCC
    // Hairs-Human:        PENDING
    private static void TransformLong(ReadOnlySpan<double> input, Span<double> output, ReadOnlySpan<double> matrix)
    {
        for (int sample = 0; sample < output.Length; sample++)
        {
            double sum = 0;
            int row = sample * SamplesPerSubband;
            for (int line = 0; line < SamplesPerSubband; line++)
                sum += input[line] * matrix[row + line];

            output[sample] = sum;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=287527
    // Hairs-Human:        PENDING
    private static void TransformShort(ReadOnlySpan<double> input, Span<double> output)
    {
        output.Clear();
        for (int window = 0; window < 3; window++)
        {
            int start = (window + 1) * ShortLines;
            for (int sample = 0; sample < 2 * ShortLines; sample++)
            {
                double sum = 0;
                int row = sample * ShortLines;
                for (int line = 0; line < ShortLines; line++)
                    sum += input[3 * line + window] * ShortImdct[row + line];

                output[start + sample] += sum;
            }
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=19256F
    // Hairs-Human:        PENDING
    private static double[] CreateMagnitudeTable()
    {
        var magnitudes = new double[MaxQuantizedMagnitude + 1];
        for (int i = 1; i < magnitudes.Length; i++)
            magnitudes[i] = Math.Pow(i, 4.0 / 3);

        return magnitudes;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=5BB7CC
    // Hairs-Human:        PENDING
    private static double[] CreateWindowedImdct(int lines, Mp3BlockType block)
    {
        int length = 2 * lines;
        var matrix = new double[length * lines];
        for (int sample = 0; sample < length; sample++)
        {
            double window = block switch
            {
                Mp3BlockType.Start when sample >= 30 => 0,
                Mp3BlockType.Start when sample >= 24 => Math.Sin(Math.PI * (sample - 18 + 0.5) / 12),
                Mp3BlockType.Start when sample >= 18 => 1,
                Mp3BlockType.Stop when sample < 6 => 0,
                Mp3BlockType.Stop when sample < 12 => Math.Sin(Math.PI * (sample - 6 + 0.5) / 12),
                Mp3BlockType.Stop when sample < 18 => 1,
                _ => Math.Sin(Math.PI * (sample + 0.5) / length),
            };
            double angle = Math.PI * (2 * sample + lines + 1) / (4 * lines);
            for (int line = 0; line < lines; line++)
                matrix[sample * lines + line] = window * Math.Cos(angle * (2 * line + 1));
        }

        return matrix;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=91FE54
    // Hairs-Human:        PENDING
    private static (double Cosine, double Sine)[] CreateAliasCoefficients()
    {
        ReadOnlySpan<double> ci = [-0.6, -0.535, -0.33, -0.185, -0.095, -0.041, -0.0142, -0.0037];
        var coefficients = new (double, double)[ci.Length];
        for (int i = 0; i < ci.Length; i++)
        {
            double cosine = 1 / Math.Sqrt(1 + ci[i] * ci[i]);
            coefficients[i] = (cosine, ci[i] * cosine);
        }

        return coefficients;
    }
}
