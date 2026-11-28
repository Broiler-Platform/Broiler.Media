// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           3
// Human-reviewed:   0/2
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Image.Managed.Webp;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=F28C5B
// Hairs-Human:        PENDING
internal ref struct WebpBitReader
{
    private readonly ReadOnlySpan<byte> _data;
    private int _bitOffset;

    public WebpBitReader(ReadOnlySpan<byte> data) => _data = data;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=448DFC
    // Hairs-Human:        PENDING
    public int ReadBits(int bitCount)
    {
        if (bitCount < 0 || bitCount > 24)
            throw new ArgumentOutOfRangeException(nameof(bitCount));

        if (_bitOffset + bitCount > _data.Length * 8)
            throw new FormatException("Truncated WebP lossless bitstream.");

        int value = 0;
        for (int i = 0; i < bitCount; i++)
        {
            int bit = (_data[(_bitOffset + i) >> 3] >> ((_bitOffset + i) & 7)) & 1;
            value |= bit << i;
        }

        _bitOffset += bitCount;
        return value;
    }
}

