// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   4
// Annotated:        4/4
// Exempt:           6
// Human-reviewed:   0/4
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       4
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Image;

/// <summary>
/// What a bounded header inspection learned about an encoded image, without
/// decoding a single pixel.
/// </summary>
/// <remarks>
/// <para>
/// This exists because a caller frequently needs an image's intrinsic size before
/// it needs the image. Placing a picture in a document at its natural dimensions,
/// checking a pixel budget before committing to a decode, and deciding whether a
/// resource is placeable at all are all questions about the header, and answering
/// them by decoding is both wasteful and — for untrusted input — the wrong order:
/// a decompression bomb is refused by measuring it, and measuring it is exactly
/// what this does.
/// </para>
/// <para>
/// The distinction from <see cref="MediaProbeResult"/> is what each is for. A
/// probe answers "which codec owns these bytes", reads a few bytes, and is how a
/// catalog dispatches. An inspection answers "what image is this", and needs the
/// format's own header structure — so it belongs to the codec that already knows
/// that structure rather than to the catalog.
/// </para>
/// <para>
/// Raster codecs report fields from the encoded header. Vector codecs report
/// the dimensions and pixel format of their default raster output.
/// </para>
/// </remarks>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=385B72
// Hairs-Human:        PENDING
public sealed class ImageInfo
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=92E885
    // Hairs-Human:        PENDING
    public ImageInfo(int width, int height, int components, int bitDepth, string formatName, string mediaType)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width), width, "An inspected image has a positive width.");
        
        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height), height, "An inspected image has a positive height.");
        
        if (components <= 0)
            throw new ArgumentOutOfRangeException(nameof(components), components, "An inspected image has at least one component.");
        
        if (bitDepth <= 0)
            throw new ArgumentOutOfRangeException(nameof(bitDepth), bitDepth, "An inspected image has a positive bit depth.");
        
        if (string.IsNullOrWhiteSpace(formatName))
            throw new ArgumentException("An inspected image names its format.", nameof(formatName));
        
        if (string.IsNullOrWhiteSpace(mediaType))
            throw new ArgumentException("An inspected image names its media type.", nameof(mediaType));

        Width = width;
        Height = height;
        Components = components;
        BitDepth = bitDepth;
        FormatName = formatName;
        MediaType = mediaType;
    }

    /// <summary>Intrinsic width of a raster image or default raster width of a vector image, in pixels.</summary>
    public int Width { get; }

    /// <summary>Intrinsic height of a raster image or default raster height of a vector image, in pixels.</summary>
    public int Height { get; }

    /// <summary>
    /// Components per pixel as the format stores them — one for greyscale or a
    /// palette index, three for colour, four with alpha. This is the stored
    /// count for a raster image, so a palettized PNG reports one. Vector images
    /// report the component count of the default raster output.
    /// </summary>
    public int Components { get; }

    /// <summary>Bits per component as stored, or as rasterized for a vector image.</summary>
    public int BitDepth { get; }

    /// <summary>The format's short name, matching its codec descriptor.</summary>
    public string FormatName { get; }

    /// <summary>The IANA media type for <see cref="FormatName"/>.</summary>
    public string MediaType { get; }

    /// <summary>
    /// Pixels the image would decode to, as a 64-bit count so a hostile header
    /// declaring 65535x65535 is compared rather than overflowed.
    /// </summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=C3F7A1
    // Hairs-Human:        PENDING
    public long PixelCount => (long)Width * Height;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=539901
    // Hairs-Human:        PENDING
    public override string ToString() =>
        $"{Width}x{Height} {FormatName}, {Components} component{(Components == 1 ? string.Empty : "s")} at {BitDepth}-bit";
}
