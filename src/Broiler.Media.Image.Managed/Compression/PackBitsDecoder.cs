// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        3/3
// Exempt:           4
// Human-reviewed:   0/3
// IP risk:          Low
// Security risk:    High
// Criteria:         2/2
// Resource impact:  7/10 max
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;

namespace Broiler.Media.Image.Managed.Compression;

/// <summary>How a PackBits decode ended.</summary>
public enum PackBitsOutcome
{
    Decoded,
    Malformed,
    TooLarge,
}

/// <summary>The result of decoding one PackBits stream.</summary>
// Hairs-AI:           Origin=AI; IP=None; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=9393FC
// Hairs-Human:        PENDING
public readonly record struct PackBitsResult(
    PackBitsOutcome Outcome,
    byte[]? Data,
    string? Failure);

/// <summary>
/// Byte-run-1 / PackBits (Macintosh / TIFF Compression 32773 / PDF RunLengthDecode).
/// </summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; CS=8; CL=4; Fingerprint=C48081
// Hairs-Falsified-If: a repeat run takes the output past maxBytes before TooLarge is returned
// Hairs-Human:        PENDING
public static class PackBitsDecoder
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; CS=8; CL=4; Fingerprint=26A25F
    // Hairs-Falsified-If: a literal run whose length byte claims more bytes than remain is copied from past the end of the input instead of returning Malformed
    // Hairs-Human:        PENDING
    public static PackBitsResult Decode(
        ReadOnlySpan<byte> input,
        long maxBytes = 64 * 1024 * 1024)
    {
        var output = new MemoryStream();
        int index = 0;

        while (index < input.Length)
        {
            byte length = input[index++];
            if (length == 128)
                break; // EOD

            if (length < 128)
            {
                int run = length + 1;
                if (index + run > input.Length)
                    return new PackBitsResult(PackBitsOutcome.Malformed, null, "A PackBits literal run ran past the end of the stream.");
                if (output.Length + run > maxBytes)
                    return new PackBitsResult(PackBitsOutcome.TooLarge, null, "A PackBits stream exceeded its decoded-byte ceiling.");

                output.Write(input.Slice(index, run));
                index += run;
                continue;
            }

            if (index >= input.Length)
                return new PackBitsResult(PackBitsOutcome.Malformed, null, "A PackBits repeat run had no byte to repeat.");

            int repeat = 257 - length;
            if (output.Length + repeat > maxBytes)
                return new PackBitsResult(PackBitsOutcome.TooLarge, null, "A PackBits stream exceeded its decoded-byte ceiling.");

            byte value = input[index++];
            for (int i = 0; i < repeat; i++)
                output.WriteByte(value);
        }

        return new PackBitsResult(PackBitsOutcome.Decoded, output.ToArray(), null);
    }
}
