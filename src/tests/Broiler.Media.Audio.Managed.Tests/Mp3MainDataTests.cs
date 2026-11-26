using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading.Tasks;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed.Tests;

internal static class Mp3MainDataTests
{
    public static async ValueTask DecodesReferenceGranules()
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Mp3", "mpeg1-mono-long.mp3");
        using FileStream stream = File.OpenRead(path);
        var reader = new Mp3FrameReader(stream, MediaLimits.Default);
        var decoder = new Mp3MainDataDecoder();

        // FNV-1a of each value serialized as a 16-bit little-endian integer.
        // Expected values were derived from FFmpeg's code lengths and symbols
        // using a separate bit-by-bit reference decoder.
        uint[] coefficientHashes =
        [
            0xe43b2fb5,
            0x6bc858c5,
            0x48c3d97a,
            0xc9b941ad,
            0x5242f625,
            0x55025f6f,
            0x4d0ea941,
            0x03827e32,
            0x089c19bc,
            0x9c687657,
        ];
        uint[] scalefactorHashes =
        [
            0x9bcfe135,
            0x1dc46031,
            0x9bcfe135,
            0x9bcfe135,
            0x9bcfe135,
            0x3b6732de,
            0x9bcfe135,
            0x4e0a945d,
            0xe3cae7b1,
            0x444f9216,
        ];
        int index = 0;
        while (await reader.ReadFrameAsync().ConfigureAwait(false) is Mp3Frame frame)
        {
            Mp3SpectralFrame decoded = DecodeRequired(decoder, frame);
            Assert.Equal(2, decoded.GranuleCount);
            for (int granule = 0; granule < decoded.GranuleCount; granule++, index++)
            {
                Mp3SpectralGranule decodedGranule = decoded.GetGranule(granule, 0);
                Assert.Equal(576, decodedGranule.Coefficients.Length);
                Assert.Equal(22, decodedGranule.Scalefactors.Values.Length);
                uint hash = 2166136261;
                foreach (short value in decodedGranule.Coefficients.Span)
                    hash = AppendHash(hash, value);

                Assert.Equal(coefficientHashes[index], hash, $"Coefficient hash differed for granule {index}.");
                hash = 2166136261;
                foreach (byte value in decodedGranule.Scalefactors.Values.Span)
                    hash = AppendHash(hash, value);

                Assert.Equal(scalefactorHashes[index], hash, $"Scalefactor hash differed for granule {index}.");
            }
        }

        Assert.Equal(coefficientHashes.Length, index);
    }

    public static ValueTask ValidatesSideInformationAndCrc()
    {
        Mp3Frame frame = MakeFrame([new(), new()], crc: 0xf29d);
        Mp3SideInformation side = Mp3SideInformation.Parse(frame);
        Assert.Equal(0, side.MainDataBits);
        var damaged = frame.Bytes.ToArray();
        damaged[7] ^= 1;
        AssertInvalid(() => Mp3SideInformation.Parse(new(frame.Offset, frame.Header, damaged)), "CRC");
        damaged[7] ^= 1;
        damaged[^1] ^= 1;
        Assert.Equal(0, Mp3SideInformation.Parse(new(frame.Offset, frame.Header, damaged)).MainDataBits);

        AssertInvalid(() => Mp3SideInformation.Parse(MakeFrame([new(Big: 289), new()])), "big_values");
        AssertInvalid(() => Mp3SideInformation.Parse(MakeFrame([new(Table0: 4), new()])), "Huffman table");
        AssertInvalid(() => Mp3SideInformation.Parse(MakeFrame([new(Table1: 14), new()])), "Huffman table");
        AssertInvalid(() => Mp3SideInformation.Parse(MakeFrame([new(Switched: true), new()])), "block type");
        side = Mp3SideInformation.Parse(MakeFrame([new(Region0: 15, Region1: 7), new()]));
        Assert.Equal(576, side.GetGranule(0, 0).Region2Start);

        side = Mp3SideInformation.Parse(MakeFrame([new(Gain: 171), new(Gain: 172), new(Gain: 173), new(Gain: 174)],
            mode: Mp3ChannelMode.Stereo, scfsi: 0xa5));
        Assert.Equal(2, side.GranuleCount);
        Assert.Equal(10, side.GetScfsi(0));
        Assert.Equal(5, side.GetScfsi(1));
        Assert.Equal(172, side.GetGranule(0, 1).GlobalGain);
        Assert.Equal(173, side.GetGranule(1, 0).GlobalGain);

        foreach (var (version, sampleRate, block, mixed, boundary) in new[]
        {
            (Mp3Version.Mpeg1, 0, Mp3BlockType.Start, false, 36),
            (Mp3Version.Mpeg2, 0, Mp3BlockType.Stop, false, 54),
            (Mp3Version.Mpeg2, 1, Mp3BlockType.Short, true, 36),
            (Mp3Version.Mpeg25, 1, Mp3BlockType.Short, false, 36),
            (Mp3Version.Mpeg25, 2, Mp3BlockType.Short, false, 72),
            (Mp3Version.Mpeg25, 2, Mp3BlockType.Short, true, 108),
        })
        {
            Granule granule = new(Switched: true, Block: block, Mixed: mixed, Table0: 1, Table1: 3, Gain: 201, Scale: true);
            Granule[] granules = version == Mp3Version.Mpeg1 ? [granule, new()] : [granule];
            side = Mp3SideInformation.Parse(MakeFrame(granules, version, sampleRate));
            Mp3GranuleInfo info = side.GetGranule(0, 0);
            Assert.Equal(boundary, info.Region1Start);
            Assert.Equal(576, info.Region2Start);
            Assert.Equal(block, info.BlockType);
            Assert.Equal(mixed, info.MixedBlock);
            Assert.Equal(201, info.GlobalGain);
            Assert.Equal(1, info.SubblockGain0);
            Assert.Equal(2, info.SubblockGain1);
            Assert.Equal(3, info.SubblockGain2);
            Assert.True(info.ScalefactorScale);
            Assert.Equal(1, info.GetTable(boundary - 2));
            Assert.Equal(3, info.GetTable(boundary));
        }

        return ValueTask.CompletedTask;
    }

    public static ValueTask DecodesReservoirAcrossFrames()
    {
        Mp3Frame first = MakeFrame([new(), new()]);
        byte[] firstBytes = first.Bytes.ToArray();
        firstBytes[^1] = 0x08;
        first = new(first.Offset, first.Header, firstBytes);

        Mp3Frame second = MakeFrame([new(Part: 10, Big: 2, Table0: 1), new()], offset: first.Bytes.Length,
            back: 1, main: [0x80]);
        var decoder = new Mp3MainDataDecoder();
        DecodeRequired(decoder, first);
        Mp3SpectralFrame decoded = DecodeRequired(decoder, second);
        ReadOnlySpan<short> values = decoded.GetGranule(0, 0).Coefficients.Span;
        Assert.True(values[..4].SequenceEqual(new short[] { 1, -1, -1, 1 }));
        Assert.True(values[4..].IndexOfAnyExcept((short)0) < 0);

        Assert.True(decoder.Decode(new(second.Offset + second.Bytes.Length + 1, second.Header, second.Bytes.ToArray())) is null);
        decoder.Reset();
        Assert.True(decoder.Decode(second) is null);
        DecodeRequired(decoder, MakeFrame([new(), new()], offset: second.Offset + second.Bytes.Length));

        decoder.Reset();
        Mp3Frame exhausted = MakeFrame([new(Part: first.MainData.Length * 8, Big: 288), new()]);
        DecodeRequired(decoder, exhausted);
        AssertInvalid(() => decoder.Decode(second), "reservoir bytes");
        decoder.Reset();
        AssertInvalid(() => decoder.Decode(MakeFrame([new(Part: 4095), new()], back: 1)), "bit budget");
        return ValueTask.CompletedTask;
    }

    public static ValueTask IsolatesGranuleBitBudgets()
    {
        var decoder = new Mp3MainDataDecoder();
        AssertInvalid(() => decoder.Decode(MakeFrame(
            [new(Part: 1, Big: 1, Table0: 1), new(Part: 4)], main: [0x08])), "bit budget");
        AssertInvalid(() => decoder.Decode(MakeFrame(
            [new(Part: 20, Compress: 5), new(Part: 1)], main: [0, 0, 0])), "bit budget");

        // A count1 quad is optional at the tail, but its missing sign may
        // not borrow the next granule's first bit.
        Mp3SpectralFrame decoded = DecodeRequired(decoder, MakeFrame(
            [new(Part: 4, Count1B: true), new(Part: 1, Big: 1, Table0: 1)], main: [0xe8]));
        Assert.True(decoded.GetGranule(0, 0).Coefficients.Span.IndexOfAnyExcept((short)0) < 0);
        Assert.True(decoded.GetGranule(1, 0).Coefficients.Span.IndexOfAnyExcept((short)0) < 0);
        return ValueTask.CompletedTask;
    }

    public static ValueTask DecodesMpeg1ScalefactorsAndReuse()
    {
        var main = new TestBits();
        byte[] firstValues = new byte[22];
        byte[] secondValues = new byte[22];
        for (int i = 0; i < 21; i++)
        {
            firstValues[i] = (byte)(i & 1);
            main.Write(firstValues[i], 1);
        }

        for (int i = 0; i < 21; i++)
        {
            bool reused = i < 6 || (i >= 11 && i < 16);
            secondValues[i] = reused ? firstValues[i] : (byte)(1 - firstValues[i]);
            if (!reused)
                main.Write(secondValues[i], 1);
        }

        var decoder = new Mp3MainDataDecoder();
        Mp3SpectralFrame frame = DecodeRequired(decoder, MakeFrame(
            [new(Part: 21, Compress: 5, Preflag: true), new(Part: 10, Compress: 5)], scfsi: 10, main: main.Bytes));
        Mp3Scalefactors first = frame.GetGranule(0, 0).Scalefactors;
        Assert.True(first.Preflag);
        Assert.Equal(22, first.LongBandCount);
        Assert.BytesEqual(firstValues, first.Values.Span);
        Assert.BytesEqual(secondValues, frame.GetGranule(1, 0).Scalefactors.Values.Span);

        main = new TestBits();
        var mixedValues = new byte[38];
        for (int i = 0; i < 35; i++)
        {
            int width = i < 17 ? 1 : 2;
            mixedValues[i] = (byte)((1 << width) - 1);
            main.Write(mixedValues[i], width);
        }

        frame = DecodeRequired(decoder, MakeFrame(
            [new(Part: main.Length, Compress: 6, Switched: true, Block: Mp3BlockType.Short, Mixed: true), new()],
            main: main.Bytes));
        Mp3Scalefactors mixed = frame.GetGranule(0, 0).Scalefactors;
        Assert.Equal(8, mixed.LongBandCount);
        Assert.BytesEqual(mixedValues, mixed.Values.Span);
        return ValueTask.CompletedTask;
    }

    public static ValueTask DecodesAllLsfScalefactorPartitions()
    {
        (int Compress, int[] Widths, int[][] Counts, bool Intensity, bool Preflag)[] partitions =
        [
            (399, [4, 4, 3, 3], [[6, 5, 5, 5], [9, 9, 9, 9], [6, 9, 9, 9]], false, false),
            (499, [4, 4, 3, 0], [[6, 5, 7, 3], [9, 9, 12, 6], [6, 9, 12, 6]], false, false),
            (511, [3, 2, 0, 0], [[11, 10, 0, 0], [18, 18, 0, 0], [15, 18, 0, 0]], false, true),
            (359, [4, 5, 5, 0], [[7, 7, 7, 0], [12, 12, 12, 0], [6, 15, 12, 0]], true, false),
            (487, [3, 3, 3, 0], [[6, 6, 6, 3], [12, 9, 9, 6], [6, 12, 9, 6]], true, false),
            (511, [3, 2, 0, 0], [[8, 8, 5, 0], [15, 12, 9, 0], [6, 18, 9, 0]], true, false),
        ];
        var decoder = new Mp3MainDataDecoder();
        foreach (var (compress, widths, counts, intensity, preflag) in partitions)
        {
            for (int shape = 0; shape < counts.Length; shape++)
            {
                int factorCount = shape switch { 0 => 22, 1 => 39, _ => 36 };
                var expected = new byte[factorCount];
                var expectedPositions = new byte[factorCount];
                expectedPositions.AsSpan().Fill(255);
                var packed = new TestBits();
                int index = 0;
                for (int group = 0; group < 4; group++)
                {
                    for (int element = 0; element < counts[shape][group]; element++, index++)
                    {
                        int width = widths[group];
                        int maximum = (1 << width) - 1;
                        byte value = (byte)(element % 2 == 0 ? maximum : 0);
                        expected[index] = value;
                        expectedPositions[index] = width > 0 && element % 2 == 0 ? (byte)255 : value;
                        packed.Write(value, width);
                    }
                }

                var granule = new Granule(Part: packed.Length, Compress: compress, Switched: shape != 0,
                    Block: shape == 0 ? Mp3BlockType.Long : Mp3BlockType.Short, Mixed: shape == 2);
                Mp3Frame input = MakeFrame([new(), granule], shape == 0 ? Mp3Version.Mpeg2 : Mp3Version.Mpeg25, rate: shape,
                    mode: Mp3ChannelMode.JointStereo, extension: intensity ? 3 : 2, main: packed.Bytes);
                Mp3SpectralFrame frame = DecodeRequired(decoder, input);
                Assert.Equal(1, frame.GranuleCount);
                Assert.False(frame.GetGranule(0, 0).Scalefactors.IntensityPositions.HasValue);

                Mp3Scalefactors result = frame.GetGranule(0, 1).Scalefactors;
                Assert.Equal(shape switch { 0 => 22, 1 => 0, _ => 6 }, result.LongBandCount);
                Assert.Equal(preflag, result.Preflag);
                Assert.Equal(intensity, result.IntensityScale);
                Assert.Equal(intensity, result.IntensityPositions.HasValue);
                Assert.BytesEqual(expected, result.Values.Span);
                if (result.IntensityPositions is { } positions)
                    Assert.BytesEqual(expectedPositions, positions.Span);
            }
        }

        return ValueTask.CompletedTask;
    }

    public static ValueTask DecodesHuffmanSelectorsAndEscapes()
    {
        // ISO pair (1, 1), one representative codeword per tree.
        int[] books = [1, 2, 3, 5, 6, 7, 8, 9, 10, 11, 12, 13, 15, 16, 24];
        int[] codes = [0, 1, 1, 1, 2, 3, 1, 4, 3, 3, 5, 4, 5, 4, 12];
        int[] lengths = [3, 3, 2, 3, 2, 4, 2, 3, 4, 3, 3, 4, 3, 4, 4];
        for (int table = 0; table < 32; table++)
        {
            Assert.Equal(table is not (4 or 14), Mp3Huffman.IsPairTable(table));
            if (table is 4 or 14)
                continue;

            var packed = new TestBits();
            packed.Write(0xf, 4);
            if (table != 0)
            {
                int index = Array.IndexOf(books, table >= 24 ? 24 : table >= 16 ? 16 : table);
                packed.Write(codes[index], lengths[index]);
                packed.Write(1, 2);
            }

            var reader = new Mp3BitReader(packed.Bytes, 4, packed.Length - 4, 0);
            Mp3Huffman.ReadPair(ref reader, table, out short x, out short y);
            Assert.Equal((short)(table == 0 ? 0 : 1), x);
            Assert.Equal((short)(table == 0 ? 0 : -1), y);
            Assert.Equal(0, reader.Remaining);
        }

        foreach (int table in new[] { 23, 31 })
        {
            var packed = new TestBits();
            packed.Write(3, table == 23 ? 8 : 4); // (15, 15) in both escape trees.
            packed.Write(8191, 13);
            packed.Write(1, 1);
            packed.Write(2, 13);
            packed.Write(0, 1);
            var reader = new Mp3BitReader(packed.Bytes, 0, packed.Length, 0);
            Mp3Huffman.ReadPair(ref reader, table, out short x, out short y);
            Assert.Equal((short)-8206, x);
            Assert.Equal((short)17, y);
            Assert.Equal(0, reader.Remaining);
        }

        int[] quadCodes = [1, 5, 4, 5, 6, 5, 4, 4, 7, 3, 6, 0, 7, 2, 3, 1];
        int[] quadLengths = [1, 4, 4, 5, 4, 6, 5, 6, 4, 5, 5, 6, 5, 6, 6, 6];
        Span<short> quad = stackalloc short[4];
        foreach (bool tableB in new[] { false, true })
        {
            for (int mask = 0; mask < 16; mask++)
            {
                var packed = new TestBits();
                packed.Write(tableB ? 15 - mask : quadCodes[mask], tableB ? 4 : quadLengths[mask]);
                for (int i = 0; i < quad.Length; i++)
                {
                    if ((mask & (8 >> i)) != 0)
                        packed.Write(i & 1, 1);
                }

                var reader = new Mp3BitReader(packed.Bytes, 0, packed.Length, 0);
                Assert.True(Mp3Huffman.TryReadQuad(ref reader, tableB, quad));
                for (int i = 0; i < quad.Length; i++)
                    Assert.Equal((short)((mask & (8 >> i)) == 0 ? 0 : 1 - 2 * (i & 1)), quad[i]);
                Assert.Equal(0, reader.Remaining);
            }
        }

        return ValueTask.CompletedTask;
    }

    private static uint AppendHash(uint hash, int value)
    {
        hash = unchecked((hash ^ (uint)(value & 255)) * 16777619);
        return unchecked((hash ^ (uint)((value >> 8) & 255)) * 16777619);
    }

    private static Mp3SpectralFrame DecodeRequired(Mp3MainDataDecoder decoder, Mp3Frame frame) =>
        decoder.Decode(frame) ?? throw new AssertException("Expected complete MP3 main data.");

    private static void AssertInvalid(Action action, string expectedMessage)
    {
        try
        {
            action();
        }
        catch (MediaException ex)
        {
            Assert.Equal(MediaErrorCode.InvalidData, ex.Error.Code);
            Assert.True(ex.Message.Contains(expectedMessage, StringComparison.Ordinal), ex.Message);
            return;
        }

        throw new AssertException($"Expected InvalidData containing '{expectedMessage}'.");
    }

    private static Mp3Frame MakeFrame(Granule[] granules, Mp3Version version = Mp3Version.Mpeg1, int rate = 0,
        Mp3ChannelMode mode = Mp3ChannelMode.Mono, int extension = 0, long offset = 0, int back = 0,
        int scfsi = 0, ushort? crc = null, byte[]? main = null)
    {
        bool mpeg1 = version == Mp3Version.Mpeg1;
        byte[] headerBytes = [0xff, (byte)(0xe2 | ((int)version << 3) | (crc.HasValue ? 0 : 1)),
            (byte)((mpeg1 ? 0x50 : 0x80) | (rate << 2)), (byte)(((int)mode << 6) | (extension << 4))];
        Assert.True(Mp3FrameHeader.TryParse(headerBytes, out Mp3FrameHeader header));
        Assert.Equal((mpeg1 ? 2 : 1) * header.Channels, granules.Length);
        var side = new TestBits();
        side.Write(back, mpeg1 ? 9 : 8);
        side.Write(0, mpeg1 ? (header.Channels == 1 ? 5 : 3) : header.Channels);
        if (mpeg1)
            side.Write(scfsi, 4 * header.Channels);

        foreach (Granule granule in granules)
        {
            side.Write(granule.Part, 12);
            side.Write(granule.Big, 9);
            side.Write(granule.Gain, 8);
            side.Write(granule.Compress, mpeg1 ? 4 : 9);
            side.Write(granule.Switched ? 1 : 0, 1);
            if (granule.Switched)
            {
                side.Write((int)granule.Block, 2);
                side.Write(granule.Mixed ? 1 : 0, 1);
                side.Write(granule.Table0, 5);
                side.Write(granule.Table1, 5);
                side.Write(1, 3);
                side.Write(2, 3);
                side.Write(3, 3);
            }
            else
            {
                side.Write(granule.Table0, 5);
                side.Write(granule.Table1, 5);
                side.Write(granule.Table2, 5);
                side.Write(granule.Region0, 4);
                side.Write(granule.Region1, 3);
            }

            if (mpeg1)
                side.Write(granule.Preflag ? 1 : 0, 1);
            side.Write(granule.Scale ? 1 : 0, 1);
            side.Write(granule.Count1B ? 1 : 0, 1);
        }

        Assert.Equal(header.SideInformationLength * 8, side.Length);
        var bytes = new byte[header.FrameLength!.Value];
        headerBytes.CopyTo(bytes, 0);
        if (crc is ushort check)
            BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(4), check);
        side.Bytes.CopyTo(bytes, header.SideInformationOffset);
        main?.CopyTo(bytes, header.MainDataOffset);
        return new(offset, header, bytes);
    }

    private sealed record Granule(int Part = 0, int Big = 0, int Gain = 0, int Compress = 0, bool Switched = false,
        Mp3BlockType Block = Mp3BlockType.Long, bool Mixed = false, int Table0 = 0, int Table1 = 0, int Table2 = 0,
        int Region0 = 0, int Region1 = 0, bool Preflag = false, bool Scale = false, bool Count1B = false);

    private sealed class TestBits
    {
        private readonly byte[] _bytes = new byte[1024];
        public int Length { get; private set; }
        public byte[] Bytes => _bytes.AsSpan(0, (Length + 7) / 8).ToArray();

        public void Write(int value, int count)
        {
            for (int shift = count - 1; shift >= 0; shift--, Length++)
                _bytes[Length >> 3] |= (byte)(((value >> shift) & 1) << (7 - (Length & 7)));
        }
    }
}
