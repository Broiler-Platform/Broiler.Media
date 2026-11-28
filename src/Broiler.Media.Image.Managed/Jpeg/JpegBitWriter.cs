// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   5
// Annotated:        5/5
// Exempt:           2
// Human-reviewed:   0/5
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  1/10 max
// Unverified:       5
//
// GENERATED - DO NOT EDIT MANUALLY

using System.IO;

namespace Broiler.Media.Image.Managed.Jpeg;

/// <summary>
/// Writes bits MSB-first into a JPEG entropy stream, performing <c>0xFF -&gt; 0xFF 0x00</c>
/// byte-stuffing. Markers (restart, EOI) are written raw and must follow a byte-aligning
/// <see cref="FlushToByte"/>.
/// </summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=1; CS=9; CL=2; Fingerprint=69F3DD
// Hairs-Human:        PENDING
internal sealed class JpegBitWriter(Stream stream)
{
    private int _accumulator;
    private int _bitCount;

    /// <summary>Appends the low <paramref name="size"/> bits of <paramref name="code"/> (MSB first).</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=1; CS=9; CL=2; Fingerprint=B8F311
    // Hairs-Human:        PENDING
    public void WriteBits(int code, int size)
    {
        for (int i = size - 1; i >= 0; i--)
        {
            _accumulator = (_accumulator << 1) | ((code >> i) & 1);
            _bitCount++;

            if (_bitCount == 8)
                Emit();
        }
    }

    /// <summary>Writes a Huffman-coded symbol using the table's code and size.</summary>
    // Hairs-AI:           Origin=AI; IP=None; Security=Medium; Resources=0; CS=9; CL=2; Fingerprint=36A81D
    // Hairs-Human:        PENDING
    public void WriteSymbol(JpegHuffmanTable table, int symbol) => WriteBits(table.CodeOf(symbol), table.SizeOf(symbol));

    // Hairs-AI:           Origin=AI; Spec=T.81 sF.1.2.3; IP=Low; Security=Medium; Resources=0; CS=9; CL=2; Fingerprint=24EE44
    // Hairs-Human:        PENDING
    private void Emit()
    {
        byte b = (byte)_accumulator;
        stream.WriteByte(b);
        if (b == 0xFF)
            stream.WriteByte(0x00); // byte stuffing
        _accumulator = 0;
        _bitCount = 0;
    }

    /// <summary>Pads the current partial byte with 1-bits and flushes it, restoring byte alignment.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=0; CS=9; CL=2; Fingerprint=C3952C
    // Hairs-Human:        PENDING
    public void FlushToByte()
    {
        if (_bitCount > 0)
        {
            while (_bitCount < 8)
            {
                _accumulator = (_accumulator << 1) | 1;
                _bitCount++;
            }

            Emit();
        }
    }
}
