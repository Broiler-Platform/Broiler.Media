using System;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed;

internal static class Mp3ScalefactorBands
{
    // Long-block widths from the MPEG Layer III scalefactor-band boundaries.
    // The MPEG-2.5 extension reuses the 16 kHz layout at 11.025 and 12 kHz.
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

    public static int Sum(ReadOnlySpan<byte> widths, int bands)
    {
        int lines = 0;
        foreach (byte width in widths[..bands])
            lines += width;

        return lines;
    }
}
