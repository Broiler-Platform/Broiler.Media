// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        3/3
// Exempt:           0
// Human-reviewed:   0/3
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Generic;
using Broiler.Media.Image.Managed.Jbig2;
using Broiler.Media.Image.Managed.Jpx;

namespace Broiler.Media.Image.Managed;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=8C6422
// Hairs-Human:        PENDING
public static class ManagedImageCodecs
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=FDB38F
    // Hairs-Human:        PENDING
    public static IReadOnlyList<ImageCodec> CreateCodecs() =>
    [
        new PngImageCodec(),
        new JpegImageCodec(),
        new BmpImageCodec(),
        new GifImageCodec(),
        new WebpImageCodec(),
        new Jbig2ImageCodec(),
        new JpxImageCodec(),
        new TiffImageCodec(),
    ];

    /// <summary>Creates the managed codecs and an SVG codec using the host's rasterizer.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=1A7E55
    // Hairs-Human:        PENDING
    public static IReadOnlyList<ImageCodec> CreateCodecs(Func<string, int, int, ImageBuffer> svgRasterizer) =>
        [.. CreateCodecs(), new SvgImageCodec(svgRasterizer)];
}

