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
// Security risk:    High
// Criteria:         2/2
// Resource impact:  6/10 max
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=06ECC5
// Hairs-Human:        PENDING
internal sealed class Mp3Scalefactors(byte[] values, byte[]? intensityPositions, int longBandCount, bool preflag, bool intensityScale)
{
    // Long bands come first. Short bands then run in band, window order.
    // Mixed blocks start the short bands at band three.
    public ReadOnlyMemory<byte> Values { get; } = values;
    public ReadOnlyMemory<byte>? IntensityPositions { get; } = intensityPositions is null
        ? (ReadOnlyMemory<byte>?)null
        : intensityPositions;
    public int LongBandCount { get; } = longBandCount;
    public bool Preflag { get; } = preflag;
    public bool IntensityScale { get; } = intensityScale;
}

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=3184FE
// Hairs-Human:        PENDING
internal static class Mp3ScalefactorDecoder
{
    public const byte NoIntensityPosition = byte.MaxValue;

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=4122C0
    // Hairs-Falsified-If: malformed or truncated input to Read(ref Mp3BitReader, Mp3FrameHeader, Mp3GranuleInfo, int, int, Mp3Scalefactors?, long) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public static Mp3Scalefactors Read(ref Mp3BitReader bits, Mp3FrameHeader header, Mp3GranuleInfo info,
        int channel, int scfsi, Mp3Scalefactors? previous, long offset)
    {
        bool mpeg1 = header.Version == Mp3Version.Mpeg1;
        bool intensity = channel == 1 && header.ChannelMode == Mp3ChannelMode.JointStereo && (header.ModeExtension & 1) != 0;
        bool isShort = info.BlockType == Mp3BlockType.Short;
        int longBands = isShort ? (info.IsMixedShort ? (mpeg1 ? 8 : 6) : 0) : 22;
        int shortValues = isShort ? (info.IsMixedShort ? 30 : 39) : 0;
        var values = new byte[longBands + shortValues];
        byte[]? positions = null;
        if (intensity)
        {
            positions = new byte[values.Length];
            positions.AsSpan().Fill(NoIntensityPosition);
        }

        if (mpeg1)
        {
            ReadMpeg1(ref bits, info, scfsi, previous, values, offset);
            if (positions is not null)
            {
                int transmitted = values.Length - (isShort ? 3 : 1);
                for (int i = 0; i < transmitted; i++)
                    positions[i] = values[i] < 7 ? values[i] : NoIntensityPosition;
            }

            return new(values, positions, longBands, info.Preflag, intensityScale: false);
        }

        bool preflag = ReadLsf(ref bits, info, values, positions);
        return new(values, positions, longBands, preflag,
            intensityScale: intensity && (info.ScalefactorCompress & 1) != 0);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=87C369
    // Hairs-Human:        PENDING
    private static void ReadMpeg1(ref Mp3BitReader bits, Mp3GranuleInfo info, int scfsi,
        Mp3Scalefactors? previous, byte[] values, long offset)
    {
        ReadOnlySpan<byte> slen1 = [0, 0, 0, 0, 3, 1, 1, 1, 2, 2, 2, 3, 3, 3, 4, 4];
        ReadOnlySpan<byte> slen2 = [0, 1, 2, 3, 0, 1, 2, 3, 1, 2, 3, 1, 2, 3, 2, 3];
        int low = slen1[info.ScalefactorCompress];
        int high = slen2[info.ScalefactorCompress];
        if (info.BlockType == Mp3BlockType.Short)
        {
            int split = info.IsMixedShort ? 17 : 18;
            for (int i = 0; i < values.Length - 3; i++)
                values[i] = (byte)bits.Read(i < split ? low : high);

            return;
        }

        ReadOnlySpan<byte> boundaries = [0, 6, 11, 16, 21];
        for (int group = 0; group < 4; group++)
        {
            int start = boundaries[group], end = boundaries[group + 1];
            if ((scfsi & (8 >> group)) != 0)
            {
                if (previous is null || previous.LongBandCount != 22)
                    throw new MediaException(new MediaError(MediaErrorCode.InvalidData,
                        "MP3 scalefactor reuse requires an earlier long granule.", byteOffset: offset));

                previous.Values.Span[start..end].CopyTo(values.AsSpan(start));
                continue;
            }

            int width = group < 2 ? low : high;
            for (int i = start; i < end; i++)
                values[i] = (byte)bits.Read(width);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=8; CL=4; Fingerprint=50A7F4
    // Hairs-Falsified-If: malformed or truncated input to ReadLsf(ref Mp3BitReader, Mp3GranuleInfo, byte[], byte[]?) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    private static bool ReadLsf(ref Mp3BitReader bits, Mp3GranuleInfo info, byte[] values, byte[]? positions)
    {
        Span<int> widths = stackalloc int[4];
        bool intensity = positions is not null;
        int partition = GetLsfWidths(info.ScalefactorCompress, intensity, widths);
        int shape = info.BlockType == Mp3BlockType.Short ? (info.IsMixedShort ? 2 : 1) : 0;

        // ISO/IEC 13818-3, scalefactor partitions for long, short and mixed
        // blocks, in that order for each compression range.
        ReadOnlySpan<byte> counts =
        [
            6, 5, 5, 5,    9, 9, 9, 9,     6, 9, 9, 9,
            6, 5, 7, 3,    9, 9, 12, 6,    6, 9, 12, 6,
            11, 10, 0, 0,  18, 18, 0, 0,   15, 18, 0, 0,
            7, 7, 7, 0,    12, 12, 12, 0,  6, 15, 12, 0,
            6, 6, 6, 3,    12, 9, 9, 6,    6, 12, 9, 6,
            8, 8, 5, 0,    15, 12, 9, 0,   6, 18, 9, 0,
        ];
        int start = (partition * 3 + shape) * 4;
        int index = 0;
        for (int group = 0; group < 4; group++)
        {
            int width = widths[group];
            int allOnes = (1 << width) - 1;
            int end = index + counts[start + group];
            while (index < end)
            {
                byte value = (byte)bits.Read(width);
                values[index] = value;
                if (positions is not null)
                    positions[index] = width != 0 && value == allOnes ? NoIntensityPosition : value;

                index++;
            }
        }

        return partition == 2;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=43877B
    // Hairs-Human:        PENDING
    private static int GetLsfWidths(int compress, bool intensity, Span<int> widths)
    {
        if (!intensity)
        {
            if (compress < 400)
            {
                widths[0] = (compress >> 4) / 5;
                widths[1] = (compress >> 4) % 5;
                widths[2] = (compress >> 2) & 3;
                widths[3] = compress & 3;
                return 0;
            }

            if (compress < 500)
            {
                int value = compress - 400;
                widths[0] = (value >> 2) / 5;
                widths[1] = (value >> 2) % 5;
                widths[2] = value & 3;
                widths[3] = 0;
                return 1;
            }

            SetLastRangeWidths(compress - 500, widths);
            return 2;
        }

        int shifted = compress >> 1;
        if (shifted < 180)
        {
            widths[0] = shifted / 36;
            widths[1] = shifted / 6 % 6;
            widths[2] = shifted % 6;
            widths[3] = 0;
            return 3;
        }

        if (shifted < 244)
        {
            int value = shifted - 180;
            widths[0] = value >> 4;
            widths[1] = (value >> 2) & 3;
            widths[2] = value & 3;
            widths[3] = 0;
            return 4;
        }

        SetLastRangeWidths(shifted - 244, widths);
        return 5;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=36A577
    // Hairs-Human:        PENDING
    private static void SetLastRangeWidths(int value, Span<int> widths)
    {
        widths[0] = value / 3;
        widths[1] = value % 3;
        widths[2] = 0;
        widths[3] = 0;
    }
}
