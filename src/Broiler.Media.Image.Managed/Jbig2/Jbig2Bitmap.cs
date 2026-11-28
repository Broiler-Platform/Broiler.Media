// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   4
// Annotated:        4/4
// Exempt:           8
// Human-reviewed:   0/4
// IP risk:          Low
// Security risk:    High
// Criteria:         4/4
// Resource impact:  7/10 max
// Unverified:       4
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Image.Managed.Jbig2;

/// <summary>
/// One decoded JBIG2 bitmap: a symbol, or a region, one byte per pixel with 1
/// meaning black.
/// </summary>
/// <remarks>
/// A byte per pixel rather than a packed bit, because every use here reads
/// individual pixels — the generic decoder forms a context from ten to sixteen
/// neighbours per pixel, and a text region composites symbols at arbitrary
/// offsets. Packing happens once, on the way out of the filter.
/// </remarks>
// Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; Fingerprint=3F7DDB
// Hairs-Falsified-If: Blank with a width and height whose product exceeds int.MaxValue returns a bitmap whose pixel array is shorter than Width x Height instead of throwing
// Hairs-Human:        PENDING
public sealed class Jbig2Bitmap
{
    // Hairs-AI:           Origin=AI; IP=None; Security=High; Resources=0; Fingerprint=14EEB1
    // Hairs-Falsified-If: a pixel array shorter than width x height is accepted, so At() inside the declared extent throws IndexOutOfRangeException instead of the mismatch being refused at construction
    // Hairs-Human:        PENDING
    public Jbig2Bitmap(int width, int height, byte[] pixels)
    {
        ArgumentNullException.ThrowIfNull(pixels);

        Width = width;
        Height = height;
        Pixels = pixels;
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>Row-major, one byte per pixel.</summary>
    public byte[] Pixels { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=7; Fingerprint=9C71BA
    // Hairs-Falsified-If: a width and height whose product exceeds int.MaxValue, such as 65536 x 65536, allocate a wrapped-around pixel array instead of raising OverflowException
    // Hairs-Human:        PENDING
    public static Jbig2Bitmap Blank(int width, int height, byte value)
    {
        var pixels = new byte[width * height];
        if (value != 0)
            Array.Fill(pixels, value);

        return new Jbig2Bitmap(width, height, pixels);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=0; Fingerprint=B42C69
    // Hairs-Falsified-If: a coordinate with x equal to Width, or y equal to -1, returns a pixel of the bitmap instead of 0
    // Hairs-Human:        PENDING
    public byte At(int x, int y) =>
        x >= 0 && x < Width && y >= 0 && y < Height ? Pixels[(y * Width) + x] : (byte)0;
}

/// <summary>How one segment's decode ended.</summary>
public enum Jbig2DecodeOutcome
{
    /// <summary>A bitmap, or a set of them.</summary>
    Decoded,

    /// <summary>
    /// The segment is well formed and states something outside this build's
    /// subset. The message names the construct met, and the caller reports it as
    /// a refusal rather than a fault in the file.
    /// </summary>
    Unsupported,

    /// <summary>The segment contradicts itself or the data it points at.</summary>
    Malformed,

    /// <summary>The segment asks for more decoded bytes than the read may spend.</summary>
    TooLarge,
}
