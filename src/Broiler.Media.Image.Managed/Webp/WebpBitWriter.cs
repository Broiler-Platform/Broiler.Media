// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        3/3
// Exempt:           3
// Human-reviewed:   0/3
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;

namespace Broiler.Media.Image.Managed.Webp;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=5749AA
// Hairs-Human:        PENDING
internal sealed class WebpBitWriter(MemoryStream stream)
{
    private readonly MemoryStream _stream = stream ?? throw new ArgumentNullException(nameof(stream));
    private int _bitBuffer;
    private int _bitCount;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=03264C
    // Hairs-Human:        PENDING
    public void WriteBits(int value, int bitCount)
    {
        if (bitCount < 0 || bitCount > 24)
            throw new ArgumentOutOfRangeException(nameof(bitCount));

        _bitBuffer |= value << _bitCount;
        _bitCount += bitCount;
        while (_bitCount >= 8)
        {
            _stream.WriteByte((byte)_bitBuffer);
            _bitBuffer >>= 8;
            _bitCount -= 8;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=946A7B
    // Hairs-Human:        PENDING
    public void Flush()
    {
        if (_bitCount == 0)
            return;

        _stream.WriteByte((byte)_bitBuffer);
        _bitBuffer = 0;
        _bitCount = 0;
    }
}

