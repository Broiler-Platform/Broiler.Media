// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        8/8
// Exempt:           6
// Human-reviewed:   0/8
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  3/10 max
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Audio.Managed;

// ISO/IEC 11172-3 Annex A.2 synthesis uses one 64-value row per time slot.
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=EA7466
// Hairs-Human:        PENDING
internal sealed class Mp3PolyphaseSynthesis
{
    private const int Bands = Mp3HybridSynthesis.SubbandCount;
    private const int MatrixRows = 2 * Bands;
    private const int WindowLength = 512;
    private const int HistoryLength = 1024;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=897FCD
    // Hairs-Human:        PENDING
    private static readonly double[] Matrix = CreateMatrix();
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=BE3539
    // Hairs-Human:        PENDING
    private static readonly double[] Window = CreateWindow();

    private readonly double[] _history = new double[HistoryLength];
    private int _head;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=A23EDE
    // Hairs-Human:        PENDING
    public void Reset()
    {
        Array.Clear(_history);
        _head = 0;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=8; CL=4; Fingerprint=416808
    // Hairs-Falsified-If: malformed or truncated input to Synthesize(ReadOnlySpan<double>, Span<float>, int) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public void Synthesize(ReadOnlySpan<double> subbandSamples, Span<float> pcm, int stride = 1)
    {
        Span<double> slot = stackalloc double[Bands];
        for (int time = 0; time < Mp3HybridSynthesis.SamplesPerSubband; time++)
        {
            for (int band = 0; band < Bands; band++)
                slot[band] = subbandSamples[band * Mp3HybridSynthesis.SamplesPerSubband + time];

            SynthesizeSlot(slot, pcm[(time * Bands * stride)..], stride);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=FC1204
    // Hairs-Human:        PENDING
    private void SynthesizeSlot(ReadOnlySpan<double> slot, Span<float> pcm, int stride)
    {
        _head = (_head - MatrixRows) & (HistoryLength - 1);
        for (int row = 0; row < MatrixRows; row++)
        {
            double sum = 0;
            int matrixOffset = row * Bands;
            for (int band = 0; band < Bands; band++)
                sum += slot[band] * Matrix[matrixOffset + band];

            _history[_head + row] = sum;
        }

        for (int sample = 0; sample < Bands; sample++)
        {
            double sum = 0;
            for (int block = 0; block < WindowLength / Bands; block++)
            {
                // The window vector alternates the first half of each even
                // history row with the second half of each odd history row.
                int offset = block * MatrixRows + (block & 1) * Bands;
                int historyIndex = (_head + offset + sample) & (HistoryLength - 1);
                sum += _history[historyIndex] * Window[block * Bands + sample];
            }

            pcm[sample * stride] = (float)sum;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=BD4C3C
    // Hairs-Human:        PENDING
    private static double[] CreateMatrix()
    {
        var matrix = new double[MatrixRows * Bands];
        for (int row = 0; row < MatrixRows; row++)
        {
            double angle = Math.PI * (16 + row) / 64;
            for (int band = 0; band < Bands; band++)
                matrix[row * Bands + band] = Math.Cos(angle * (2 * band + 1));
        }

        return matrix;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=06D9BC
    // Hairs-Human:        PENDING
    private static double[] CreateWindow()
    {
        // ISO/IEC 11172-3 Table B.3, first half in units of 1/65536.
        // The integer representation is also published as ff_mpa_enwindow.
        ReadOnlySpan<int> halfWindow =
        [
                 0,     -1,     -1,     -1,     -1,     -1,     -1,     -2,
                -2,     -2,     -2,     -3,     -3,     -4,     -4,     -5,
                -5,     -6,     -7,     -7,     -8,     -9,    -10,    -11,
               -13,    -14,    -16,    -17,    -19,    -21,    -24,    -26,
               -29,    -31,    -35,    -38,    -41,    -45,    -49,    -53,
               -58,    -63,    -68,    -73,    -79,    -85,    -91,    -97,
              -104,   -111,   -117,   -125,   -132,   -139,   -147,   -154,
              -161,   -169,   -176,   -183,   -190,   -196,   -202,   -208,
               213,    218,    222,    225,    227,    228,    228,    227,
               224,    221,    215,    208,    200,    189,    177,    163,
               146,    127,    106,     83,     57,     29,     -2,    -36,
               -72,   -111,   -153,   -197,   -244,   -294,   -347,   -401,
              -459,   -519,   -581,   -645,   -711,   -779,   -848,   -919,
              -991,  -1064,  -1137,  -1210,  -1283,  -1356,  -1428,  -1498,
             -1567,  -1634,  -1698,  -1759,  -1817,  -1870,  -1919,  -1962,
             -2001,  -2032,  -2057,  -2075,  -2085,  -2087,  -2080,  -2063,
              2037,   2000,   1952,   1893,   1822,   1739,   1644,   1535,
              1414,   1280,   1131,    970,    794,    605,    402,    185,
               -45,   -288,   -545,   -814,  -1095,  -1388,  -1692,  -2006,
             -2330,  -2663,  -3004,  -3351,  -3705,  -4063,  -4425,  -4788,
             -5153,  -5517,  -5879,  -6237,  -6589,  -6935,  -7271,  -7597,
             -7910,  -8209,  -8491,  -8755,  -8998,  -9219,  -9416,  -9585,
             -9727,  -9838,  -9916,  -9959,  -9966,  -9935,  -9863,  -9750,
             -9592,  -9389,  -9139,  -8840,  -8492,  -8092,  -7640,  -7134,
              6574,   5959,   5288,   4561,   3776,   2935,   2037,   1082,
                70,   -998,  -2122,  -3300,  -4533,  -5818,  -7154,  -8540,
             -9975, -11455, -12980, -14548, -16155, -17799, -19478, -21189,
            -22929, -24694, -26482, -28289, -30112, -31947, -33791, -35640,
            -37489, -39336, -41176, -43006, -44821, -46617, -48390, -50137,
            -51853, -53534, -55178, -56778, -58333, -59838, -61289, -62684,
            -64019, -65290, -66494, -67629, -68692, -69679, -70590, -71420,
            -72169, -72835, -73415, -73908, -74313, -74630, -74856, -74992,
             75038,
        ];

        var window = new double[WindowLength];
        for (int i = 0; i < halfWindow.Length; i++)
        {
            double value = halfWindow[i] / 65536.0;
            window[i] = value;
            if (i != 0)
                window[WindowLength - i] = (i & 63) == 0 ? value : -value;
        }

        return window;
    }
}
