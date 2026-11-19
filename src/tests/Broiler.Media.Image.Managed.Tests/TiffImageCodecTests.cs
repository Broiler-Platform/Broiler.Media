using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace Broiler.Media.Image.Managed.Tests;

internal static class TiffImageCodecTests
{
    public static void Register(List<(string Name, Func<ValueTask> Body)> tests)
    {
        tests.Add(("TIFF LZW codes grow wider one code early", LzwCodesGrowWiderOneCodeEarly));
        tests.Add(("TIFF PackBits expands runs and literals around a no-op", PackBitsExpandsRunsAndLiterals));
    }

    private static ValueTask LzwCodesGrowWiderOneCodeEarly()
    {
        // Enough distinct strings to take the table past 511, 1023 and 2047 entries.
        var data = new byte[20000];
        var random = new Random(236);
        random.NextBytes(data);
        for (int i = 0; i < data.Length; i += 7)
            data[i] = (byte)(i % 5);

        Assert.BytesEqual(data, TiffImageCodec.DecodeLzw(EncodeLzw(data), data.Length));
        return ValueTask.CompletedTask;
    }

    private static ValueTask PackBitsExpandsRunsAndLiterals()
    {
        byte[] packed = [2, 1, 2, 3, unchecked((byte)-3), 9, 0x80, 0, 7];

        Assert.BytesEqual([1, 2, 3, 9, 9, 9, 9, 7], TiffImageCodec.DecodePackBits(packed, 8));
        return ValueTask.CompletedTask;
    }

    /// <summary>A TIFF LZW encoder: MSB-first codes, a clear first, early width change, a clear when the table fills.</summary>
    private static byte[] EncodeLzw(byte[] input)
    {
        var output = new List<byte>();
        int buffer = 0, bits = 0, width = 9, next = 258;
        void Emit(int code)
        {
            buffer = (buffer << width) | code;
            bits += width;
            while (bits >= 8)
            {
                output.Add((byte)(buffer >> (bits - 8)));
                bits -= 8;
            }
            buffer &= (1 << bits) - 1;
        }

        var table = new Dictionary<(int, byte), int>();
        Emit(256);
        int prefix = input[0];
        for (int i = 1; i < input.Length; i++)
        {
            byte value = input[i];
            if (table.TryGetValue((prefix, value), out int code))
            {
                prefix = code;
                continue;
            }
            Emit(prefix);
            table[(prefix, value)] = next++;
            if (next == 1 << width && width < 12)
                width++;
            if (next >= 4094)
            {
                Emit(256);
                table.Clear();
                (next, width) = (258, 9);
            }
            prefix = value;
        }
        Emit(prefix);
        Emit(257);
        if (bits > 0)
            output.Add((byte)(buffer << (8 - bits)));
        return [.. output];
    }
}
