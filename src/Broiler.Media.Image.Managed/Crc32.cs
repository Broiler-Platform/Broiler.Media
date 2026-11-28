// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   5
// Annotated:        5/5
// Exempt:           0
// Human-reviewed:   0/5
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  3/10 max
// Unverified:       5
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Image.Managed;

/// <summary>
/// Standard CRC-32 (ISO 3309 / zlib polynomial <c>0xEDB88320</c>) used for PNG
/// chunk checksums. Implemented locally so the managed image codec carries no
/// dependency on any platform CRC facility.
/// </summary>
// Hairs-AI:           Origin=AI; Spec=PNG s5.5; IP=Low; Security=Medium; Resources=3; Fingerprint=8ABCD3
// Hairs-Human:        PENDING
internal static class Crc32
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=1; Fingerprint=6A9C07
    // Hairs-Human:        PENDING
    private static readonly uint[] Table = BuildTable();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=1; Fingerprint=F8C1AD
    // Hairs-Human:        PENDING
    private static uint[] BuildTable()
    {
        var table = new uint[256];
        for (uint n = 0; n < 256; n++)
        {
            uint c = n;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
            table[n] = c;
        }
        return table;
    }

    /// <summary>Computes the CRC-32 of <paramref name="data"/>.</summary>
    // Hairs-AI:           Origin=AI; Spec=PNG s5.5; IP=Low; Security=Medium; Resources=3; Fingerprint=853FD9
    // Hairs-Human:        PENDING
    public static uint Compute(ReadOnlySpan<byte> data) => Update(0xFFFFFFFFu, data) ^ 0xFFFFFFFFu;

    /// <summary>Feeds more bytes into a running CRC; pass <c>0xFFFFFFFF</c> as the seed.</summary>
    // Hairs-AI:           Origin=AI; Spec=PNG s5.5; IP=Low; Security=Medium; Resources=3; Fingerprint=AED89D
    // Hairs-Human:        PENDING
    public static uint Update(uint crc, ReadOnlySpan<byte> data)
    {
        foreach (byte b in data)
            crc = Table[(crc ^ b) & 0xFF] ^ (crc >> 8);

        return crc;
    }
}
