// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   9
// Annotated:        9/9
// Exempt:           2
// Human-reviewed:   0/9
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  6/10 max
// Unverified:       9
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using System.Xml;

namespace Broiler.Media.Image.Managed;

/// <summary>Decodes SVG images through a rasterizer supplied by the host.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=F65E50
// Hairs-Human:        PENDING
public sealed class SvgImageCodec : ImageCodec
{
    public static MediaCodecDescriptor CodecDescriptor { get; } = new(
        new MediaCodecId("broiler.image.svg"), "Broiler SVG", MediaKind.Image, MediaCodecCapabilities.Decode,
        [new MediaFormatDescriptor("SVG", [SvgImageFormat.MediaType], [".svg"])]);

    private readonly Func<string, int, int, ImageBuffer> _rasterize;

    /// <param name="rasterize">
    /// Renders the SVG markup into an RGBA8 buffer with the requested width and height in pixels.
    /// The renderer must treat scripts and external resources as inert. A renderer shared between
    /// callers must support concurrent decodes.
    /// </param>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=D06895
    // Hairs-Human:        PENDING
    public SvgImageCodec(Func<string, int, int, ImageBuffer> rasterize) : base(CodecDescriptor)
    {
        ArgumentNullException.ThrowIfNull(rasterize);
        _rasterize = rasterize;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=E14055
    // Hairs-Human:        PENDING
    public override ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return ValueTask.FromResult(SvgImageFormat.Matches(request.Prefix.Span)
            ? MediaProbeResult.Match(MediaKind.Image, MediaProbeConfidence.Certain, "SVG", SvgImageFormat.MediaType)
            : MediaProbeResult.NoMatch(MediaKind.Image));
    }

    /// <summary>Reports the default raster size and RGBA8 output without rendering the image.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=4A3E1B
    // Hairs-Human:        PENDING
    public override bool TryInspect(ReadOnlySpan<byte> data, out ImageInfo? info)
    {
        info = null;
        try
        {
            using var stream = new MemoryStream(data[..Math.Min(data.Length, MaxInspectionBytes)].ToArray(), writable: false);
            using XmlReader reader = SvgImageFormat.Open(stream);
            if (!SvgImageFormat.MoveToRoot(reader) || !TryGetSize(reader, out Size size, out _))
                return false;

            info = new ImageInfo(size.Width, size.Height, 4, 8, "SVG", SvgImageFormat.MediaType);
            return true;
        }
        catch (Exception error) when (SvgImageFormat.IsXmlReadError(error))
        {
            return false;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=7; CL=5; Fingerprint=8E788F
    // Hairs-Falsified-If: malformed or truncated input to DecodeCore(ReadOnlySpan<byte>, ImageDecodeOptions) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    protected override ImageSequence DecodeCore(ReadOnlySpan<byte> data, ImageDecodeOptions options)
    {
        Size size;
        bool empty;
        string svg;
        try
        {
            using var stream = new MemoryStream(data.ToArray(), writable: false);
            using XmlReader reader = SvgImageFormat.Open(stream);
            if (!SvgImageFormat.MoveToRoot(reader))
                throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "Expected an SVG document.", Id));

            if (!TryGetSize(reader, out size, out empty))
                throw LimitExceeded();

            CheckOutputSize(size, options.Limits);
            svg = reader.ReadOuterXml();
            while (reader.Read())
            {
                // Validate the rest of the document before calling the renderer.
            }
        }
        catch (Exception error) when (SvgImageFormat.IsXmlReadError(error))
        {
            throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "Invalid SVG XML.", Id), error);
        }

        if (empty)
            return ImageSequence.Static(new ImageBuffer(size.Width, size.Height, new byte[checked(size.Width * size.Height * 4)]));

        ImageBuffer buffer = _rasterize(svg, size.Width, size.Height);
        if (buffer is null || buffer.Width != size.Width || buffer.Height != size.Height)
            throw new MediaException(new MediaError(MediaErrorCode.OutputFailed, "SVG rasterizer returned an invalid buffer.", Id));
        if (buffer.Pixels.Length > options.Limits.MaxDecodedBytes)
            throw LimitExceeded();

        return ImageSequence.Static(buffer);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=235062
    // Hairs-Human:        PENDING
    private void CheckOutputSize(Size size, MediaLimits limits)
    {
        long pixels = (long)size.Width * size.Height;
        if (size.Width > limits.MaxImageDimension || size.Height > limits.MaxImageDimension ||
            pixels > limits.MaxImagePixels || pixels > limits.MaxDecodedBytes / 4 || pixels > Array.MaxLength / 4)
        {
            throw LimitExceeded();
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=2A753F
    // Hairs-Human:        PENDING
    private MediaException LimitExceeded() =>
        new(new MediaError(MediaErrorCode.LimitExceeded, "SVG raster dimensions exceed the image limits.", Id));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=BD7B72
    // Hairs-Human:        PENDING
    private static bool TryGetSize(XmlReader root, out Size size, out bool empty)
    {
        const double defaultWidth = 300;
        const double defaultHeight = 150;
        double? width = ReadAbsoluteLength(root.GetAttribute("width"));
        double? height = ReadAbsoluteLength(root.GetAttribute("height"));
        bool hasViewBox = SvgViewBox.TryParse(root.GetAttribute("viewBox").AsSpan(), out RectangleF viewBox) &&
            viewBox.Width >= 0 && viewBox.Height >= 0;
        empty = width == 0 || height == 0 || (hasViewBox && (viewBox.Width == 0 || viewBox.Height == 0));
        double? ratio = hasViewBox && viewBox.Width > 0 && viewBox.Height > 0
            ? (double)viewBox.Width / viewBox.Height
            : null;

        if (width == 0)
            width = null;
        if (height == 0)
            height = null;

        if (ratio is double aspectRatio)
        {
            if (width.HasValue)
                height ??= width.Value / aspectRatio;
            else if (height.HasValue)
                width = height.Value * aspectRatio;
            else
            {
                width = Math.Min(defaultWidth, defaultHeight * aspectRatio);
                height = Math.Min(defaultHeight, defaultWidth / aspectRatio);
            }
        }

        double rasterWidth = Math.Ceiling(width ?? defaultWidth);
        double rasterHeight = Math.Ceiling(height ?? defaultHeight);
        if (rasterWidth > int.MaxValue || rasterHeight > int.MaxValue)
        {
            size = default;
            return false;
        }

        size = new Size(Math.Max(1, (int)rasterWidth), Math.Max(1, (int)rasterHeight));
        return true;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=2266E1
    // Hairs-Human:        PENDING
    private static double? ReadAbsoluteLength(string? text)
    {
        ReadOnlySpan<char> value = text.AsSpan().Trim();
        int unitStart = value.Length;
        while (unitStart > 0 && char.IsAsciiLetter(value[unitStart - 1]))
            unitStart--;

        double scale = value[unitStart..].ToString().ToLowerInvariant() switch
        {
            "" or "px" => 1,
            "in" => 96,
            "cm" => 96 / 2.54,
            "mm" => 96 / 25.4,
            "q" => 96 / 101.6,
            "pt" => 96 / 72.0,
            "pc" => 16,
            _ => 0,
        };
        return scale > 0 &&
            double.TryParse(value[..unitStart], NumberStyles.Float, CultureInfo.InvariantCulture, out double length) &&
            length >= 0
            ? length * scale
            : null;
    }
}
