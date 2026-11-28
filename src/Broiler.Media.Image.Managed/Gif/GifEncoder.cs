// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   23
// Annotated:        23/23
// Exempt:           10
// Human-reviewed:   0/23
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  6/10 max
// Unverified:       23
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;

namespace Broiler.Media.Image.Managed.Gif;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=6; CS=8; CL=4; Fingerprint=A0125C
// Hairs-Human:        PENDING
internal static class GifEncoder
{
    private const int TransparentIndex = 0;

    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=6; CS=8; CL=4; Fingerprint=CB71F8
    // Hairs-Human:        PENDING
    public static byte[] Encode(ImageBuffer buffer)
    {
        ArgumentNullException.ThrowIfNull(buffer);
        return EncodeAnimation(ImageSequence.Static(buffer));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=6; CS=8; CL=4; Fingerprint=E956A2
    // Hairs-Human:        PENDING
    public static byte[] EncodeAnimation(ImageSequence sequence)
    {
        ArgumentNullException.ThrowIfNull(sequence);
        GifPalette palette = GifPalette.Build(sequence);
        int colorTableSize = palette.ColorTable.Length / 3;
        int tableSizeCode = Log2(colorTableSize) - 1;
        int lzwMinimumCodeSize = Math.Max(2, Log2(colorTableSize));

        using var output = new MemoryStream();
        WriteAscii(output, "GIF89a");
        WriteUInt16(output, sequence.Width);
        WriteUInt16(output, sequence.Height);
        output.WriteByte((byte)(0x80 | ((Math.Max(1, lzwMinimumCodeSize) - 1) << 4) | tableSizeCode));
        output.WriteByte(0);
        output.WriteByte(0);
        output.Write(palette.ColorTable);

        if (sequence.IsAnimated)
            WriteLoopExtension(output, sequence.LoopCount);

        for (int i = 0; i < sequence.Frames.Count; i++)
        {
            ImageFrame frame = sequence.Frames[i];
            if (frame.Pixels.Width != sequence.Width || frame.Pixels.Height != sequence.Height)
            {
                throw new ArgumentException(
                    $"GIF frame {i} is {frame.Pixels.Width}x{frame.Pixels.Height}, expected the canvas size {sequence.Width}x{sequence.Height}.",
                    nameof(sequence));
            }

            WriteGraphicControl(output, DelayHundredths(frame), palette.HasTransparency);
            WriteImageDescriptor(output, sequence.Width, sequence.Height);
            output.WriteByte((byte)lzwMinimumCodeSize);
            byte[] indices = palette.Map(frame.Pixels);
            byte[] lzw = EncodeLiteralLzw(indices, lzwMinimumCodeSize);
            WriteSubBlocks(output, lzw);
        }

        output.WriteByte(0x3B);
        return output.ToArray();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=6; CS=8; CL=4; Fingerprint=EA5B5D
    // Hairs-Human:        PENDING
    private sealed class GifPalette
    {
        private readonly Dictionary<int, byte>? _exactMap;
        private readonly bool _useCube;
        private readonly int _cubeOffset;

        private GifPalette(byte[] colorTable, bool hasTransparency, Dictionary<int, byte>? exactMap, bool useCube, int cubeOffset)
        {
            ColorTable = colorTable;
            HasTransparency = hasTransparency;
            _exactMap = exactMap;
            _useCube = useCube;
            _cubeOffset = cubeOffset;
        }

        public byte[] ColorTable { get; }

        public bool HasTransparency { get; }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=6; CS=8; CL=4; Fingerprint=DA66FE
        // Hairs-Human:        PENDING
        public static GifPalette Build(ImageSequence sequence)
        {
            bool hasTransparency = false;
            var colors = new Dictionary<int, byte>();
            foreach (ImageFrame frame in sequence.Frames)
            {
                byte[] rgba = frame.Pixels.Rgba;
                for (int i = 0; i < rgba.Length; i += 4)
                {
                    if (rgba[i + 3] < 128)
                    {
                        hasTransparency = true;
                        continue;
                    }

                    int color = (rgba[i] << 16) | (rgba[i + 1] << 8) | rgba[i + 2];
                    if (!colors.ContainsKey(color))
                        colors[color] = 0;
                }
            }

            int capacity = hasTransparency ? 255 : 256;
            if (colors.Count <= capacity)
                return BuildExact(colors.Keys, hasTransparency);

            return BuildCube(hasTransparency);
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=4; CS=8; CL=4; Fingerprint=44302E
        // Hairs-Human:        PENDING
        public byte[] Map(ImageBuffer buffer)
        {
            byte[] indices = new byte[checked(buffer.Width * buffer.Height)];
            int output = 0;
            
            for (int i = 0; i < buffer.Rgba.Length; i += 4)
            {
                byte a = buffer.Rgba[i + 3];
                if (HasTransparency && a < 128)
                {
                    indices[output++] = TransparentIndex;
                    continue;
                }

                int color = (buffer.Rgba[i] << 16) | (buffer.Rgba[i + 1] << 8) | buffer.Rgba[i + 2];
                indices[output++] = _useCube
                    ? (byte)(_cubeOffset + CubeIndex(buffer.Rgba[i], buffer.Rgba[i + 1], buffer.Rgba[i + 2]))
                    : _exactMap![color];
            }

            return indices;
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=103937
        // Hairs-Human:        PENDING
        private static GifPalette BuildExact(IEnumerable<int> colors, bool hasTransparency)
        {
            var palette = new List<byte>();
            var map = new Dictionary<int, byte>();
            int nextIndex = 0;
            if (hasTransparency)
            {
                palette.Add(0);
                palette.Add(0);
                palette.Add(0);
                nextIndex = 1;
            }

            foreach (int color in colors)
            {
                map[color] = checked((byte)nextIndex++);
                palette.Add((byte)(color >> 16));
                palette.Add((byte)(color >> 8));
                palette.Add((byte)color);
            }

            return new GifPalette(PadColorTable(palette), hasTransparency, map, useCube: false, cubeOffset: 0);
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; CS=8; CL=4; Fingerprint=6B2927
        // Hairs-Human:        PENDING
        private static GifPalette BuildCube(bool hasTransparency)
        {
            var palette = new List<byte>();
            int offset = hasTransparency ? 1 : 0;
            if (hasTransparency)
            {
                palette.Add(0);
                palette.Add(0);
                palette.Add(0);
            }

            for (int r = 0; r < 6; r++)
                for (int g = 0; g < 6; g++)
                    for (int b = 0; b < 6; b++)
                    {
                        palette.Add((byte)(r * 255 / 5));
                        palette.Add((byte)(g * 255 / 5));
                        palette.Add((byte)(b * 255 / 5));
                    }

            return new GifPalette(PadColorTable(palette), hasTransparency, exactMap: null, useCube: true, offset);
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; CS=8; CL=4; Fingerprint=C599D2
        // Hairs-Human:        PENDING
        private static byte[] PadColorTable(List<byte> palette)
        {
            int entries = Math.Max(2, (palette.Count + 2) / 3);
            int paddedEntries = 1;
            while (paddedEntries < entries)
                paddedEntries <<= 1;

            byte[] table = new byte[checked(paddedEntries * 3)];
            palette.CopyTo(table);
            return table;
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=AF6360
        // Hairs-Human:        PENDING
        private static int CubeIndex(byte r, byte g, byte b) => Quantize6(r) * 36 + Quantize6(g) * 6 + Quantize6(b);

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=C7095F
        // Hairs-Human:        PENDING
        private static int Quantize6(byte value) => (value * 5 + 127) / 255;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=4; CS=8; CL=4; Fingerprint=3F7E38
    // Hairs-Human:        PENDING
    private static byte[] EncodeLiteralLzw(ReadOnlySpan<byte> indices, int minimumCodeSize)
    {
        int clearCode = 1 << minimumCodeSize;
        int endCode = clearCode + 1;
        int codeSize = minimumCodeSize + 1;

        var writer = new BitWriter();
        writer.Write(clearCode, codeSize);
        foreach (byte index in indices)
        {
            writer.Write(index, codeSize);
            writer.Write(clearCode, codeSize);
        }

        writer.Write(endCode, codeSize);
        return writer.ToArray();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=053453
    // Hairs-Human:        PENDING
    private static int DelayHundredths(ImageFrame frame)
    {
        double hundredths = Math.Round(frame.Duration.TotalSeconds * 100, MidpointRounding.AwayFromZero);
        return (int)Math.Clamp(hundredths, 0, ushort.MaxValue);
    }

    // Hairs-AI:           Origin=AI; Spec=GIF89a s23; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=DA888B
    // Hairs-Human:        PENDING
    private static void WriteGraphicControl(Stream output, int delayHundredths, bool hasTransparency)
    {
        output.WriteByte(0x21);
        output.WriteByte(0xF9);
        output.WriteByte(4);
        output.WriteByte((byte)(hasTransparency ? 0x01 : 0x00));
        WriteUInt16(output, delayHundredths);
        output.WriteByte(hasTransparency ? (byte)TransparentIndex : (byte)0);
        output.WriteByte(0);
    }

    // Hairs-AI:           Origin=AI; Spec=GIF89a s20; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=3DF709
    // Hairs-Human:        PENDING
    private static void WriteImageDescriptor(Stream output, int width, int height)
    {
        output.WriteByte(0x2C);
        WriteUInt16(output, 0);
        WriteUInt16(output, 0);
        WriteUInt16(output, width);
        WriteUInt16(output, height);
        output.WriteByte(0);
    }

    // Hairs-AI:           Origin=AI; Spec=GIF89a s26; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=1BF251
    // Hairs-Human:        PENDING
    private static void WriteLoopExtension(Stream output, int loopCount)
    {
        output.WriteByte(0x21);
        output.WriteByte(0xFF);
        output.WriteByte(11);
        WriteAscii(output, "NETSCAPE2.0");
        output.WriteByte(3);
        output.WriteByte(1);
        WriteUInt16(output, Math.Clamp(loopCount, 0, ushort.MaxValue));
        output.WriteByte(0);
    }

    // Hairs-AI:           Origin=AI; Spec=GIF89a s15; IP=Low; Security=Low; Resources=3; CS=8; CL=4; Fingerprint=A41599
    // Hairs-Human:        PENDING
    private static void WriteSubBlocks(Stream output, ReadOnlySpan<byte> data)
    {
        int offset = 0;
        while (offset < data.Length)
        {
            int size = Math.Min(255, data.Length - offset);
            output.WriteByte((byte)size);
            output.Write(data.Slice(offset, size));
            offset += size;
        }

        output.WriteByte(0);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; CS=8; CL=4; Fingerprint=1F4C65
    // Hairs-Human:        PENDING
    private static void WriteAscii(Stream output, string value)
    {
        foreach (char ch in value)
            output.WriteByte((byte)ch);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=6C09EA
    // Hairs-Human:        PENDING
    private static void WriteUInt16(Stream output, int value)
    {
        Span<byte> buffer = stackalloc byte[2];
        BinaryPrimitives.WriteUInt16LittleEndian(buffer, checked((ushort)value));
        output.Write(buffer);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=1EA5EE
    // Hairs-Human:        PENDING
    private static int Log2(int value)
    {
        int log = 0;
        while ((1 << log) < value)
            log++;
        return log;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=3; CS=8; CL=4; Fingerprint=71524C
    // Hairs-Human:        PENDING
    private sealed class BitWriter
    {
        private readonly MemoryStream _stream = new();
        private int _bitBuffer;
        private int _bitCount;

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=1; CS=8; CL=4; Fingerprint=0E689A
        // Hairs-Human:        PENDING
        public void Write(int code, int bitCount)
        {
            _bitBuffer |= code << _bitCount;
            _bitCount += bitCount;
            while (_bitCount >= 8)
            {
                _stream.WriteByte((byte)_bitBuffer);
                _bitBuffer >>= 8;
                _bitCount -= 8;
            }
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=3; CS=8; CL=4; Fingerprint=0C05A0
        // Hairs-Human:        PENDING
        public byte[] ToArray()
        {
            if (_bitCount > 0)
            {
                _stream.WriteByte((byte)_bitBuffer);
                _bitBuffer = 0;
                _bitCount = 0;
            }

            return _stream.ToArray();
        }
    }
}
