// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   4
// Annotated:        4/4
// Exempt:           0
// Human-reviewed:   0/4
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       4
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Containers;

/// <summary>An EBML element header with a marker-preserving ID and optional payload length.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=B15906
// Hairs-Human:        PENDING
public readonly record struct EbmlElementHeader(uint Id, int HeaderLength, long? PayloadLength)
{
    /// <summary>Parses an ID of up to four bytes and a size of up to eight bytes from a bounded prefix.</summary>
    /// <remarks>A null size represents an unknown-length element. Only the format schema can validate its placement.</remarks>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=7BCA88
    // Hairs-Human:        PENDING
    public static bool TryParse(ReadOnlySpan<byte> prefix, out EbmlElementHeader header)
    {
        header = default;
        if (!TryReadVint(prefix, 4, out ulong idValue, out int idWidth) ||
            idValue == MaxValue(idWidth) || (idWidth > 1 && idValue < MaxValue(idWidth - 1)) ||
            !TryReadVint(prefix[idWidth..], 8, out ulong size, out int sizeWidth))
            return false;

        uint id = (uint)((1UL << (idWidth * 7)) | idValue);
        header = new EbmlElementHeader(id, idWidth + sizeWidth, size == MaxValue(sizeWidth) ? null : (long)size);
        return true;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=4F90B2
    // Hairs-Human:        PENDING
    private static ulong MaxValue(int width) => (1UL << (width * 7)) - 1;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=E7C66F
    // Hairs-Human:        PENDING
    internal static bool TryReadVint(ReadOnlySpan<byte> bytes, int maxWidth, out ulong value, out int width)
    {
        value = 0;
        width = 0;
        if (bytes.IsEmpty || bytes[0] == 0)
            return false;

        byte marker = 0x80;
        width = 1;
        while ((bytes[0] & marker) == 0)
        {
            marker >>= 1;
            width++;
        }

        if (width > maxWidth || width > bytes.Length)
            return false;

        value = (ulong)(bytes[0] & (marker - 1));
        for (int i = 1; i < width; i++)
            value = (value << 8) | bytes[i];

        return true;
    }
}
