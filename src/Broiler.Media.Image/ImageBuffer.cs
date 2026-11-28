// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   4
// Annotated:        4/4
// Exempt:           7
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

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=CD53E6
// Hairs-Human:        PENDING
public sealed class ImageBuffer
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=1374D9
    // Hairs-Human:        PENDING
    public ImageBuffer(int width, int height, byte[] rgba)
        : this(width, height, ImagePixelFormat.Rgba8, ImageAlphaMode.Straight, checked(width * BytesPerPixel(ImagePixelFormat.Rgba8)), rgba)
    {
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=4F15D8
    // Hairs-Human:        PENDING
    public ImageBuffer(int width, int height, ImagePixelFormat pixelFormat, ImageAlphaMode alphaMode, int stride, ReadOnlyMemory<byte> pixels)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(stride);

        int minimumStride = checked(width * BytesPerPixel(pixelFormat));
        if (stride < minimumStride)
            throw new ArgumentException("Image stride is smaller than the minimum row size.", nameof(stride));

        int minimumLength = checked(((height - 1) * stride) + minimumStride);
        if (pixels.Length < minimumLength)
            throw new ArgumentException("The image pixel buffer is smaller than the described image dimensions.", nameof(pixels));

        Width = width;
        Height = height;
        PixelFormat = pixelFormat;
        AlphaMode = alphaMode;
        Stride = stride;
        Rgba = pixels.ToArray();
        Pixels = Rgba;
    }

    public int Width { get; }

    public int Height { get; }

    public ImagePixelFormat PixelFormat { get; }

    public ImageAlphaMode AlphaMode { get; }

    public int Stride { get; }

    public ReadOnlyMemory<byte> Pixels { get; }

    public byte[] Rgba { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=501DA8
    // Hairs-Human:        PENDING
    public static int BytesPerPixel(ImagePixelFormat pixelFormat) => pixelFormat switch
    {
        ImagePixelFormat.Rgba8 => 4,
        _ => throw new ArgumentOutOfRangeException(nameof(pixelFormat), pixelFormat, "Unknown image pixel format."),
    };
}
