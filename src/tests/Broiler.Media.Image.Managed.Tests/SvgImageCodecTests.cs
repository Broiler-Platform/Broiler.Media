using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

namespace Broiler.Media.Image.Managed.Tests;

internal static class SvgImageCodecTests
{
    private const string SvgMediaType = "image/svg+xml";

    public static void Register(List<(string Name, Func<ValueTask> Body)> tests)
    {
        tests.Add(("SVG is selected by its XML root and rasterized through the catalog", CatalogDecode));
        tests.Add(("SVG signature recognition requires the SVG root", SignatureRecognition));
        tests.Add(("SVG inspection resolves raster dimensions without rendering", InspectSize));
        tests.Add(("Invalid and oversized SVGs never reach the renderer", DecodeGuards));
        tests.Add(("A zero SVG viewBox renders a transparent viewport", EmptyViewBox));
    }

    private static async ValueTask CatalogDecode()
    {
        int calls = 0;
        var catalog = new MediaCodecCatalog(ManagedImageCodecs.CreateCodecs((svg, width, height) =>
        {
            calls++;
            Assert.True(svg.StartsWith("<svg", StringComparison.Ordinal));
            Assert.True(svg.Contains("<rect", StringComparison.Ordinal));
            Assert.Equal(3, width);
            Assert.Equal(2, height);
            byte[] rgba = new byte[width * height * 4];
            rgba[3] = 255;
            return new ImageBuffer(width, height, rgba);
        }));

        byte[] data = "<?xml version='1.0'?><!-- before root --><!DOCTYPE svg SYSTEM 'file:///missing.dtd'><svg xmlns='http://www.w3.org/2000/svg' width='3' height='2'><rect /></svg>"u8.ToArray();
        using var input = new MediaInput(new MemoryStream(data));
        MediaCodecMatch? match = await catalog.SelectAsync(MediaKind.Image, input).ConfigureAwait(false);
        Assert.Equal(SvgMediaType, match?.Result.MimeType);
        var codec = (SvgImageCodec)match!.Codec;
        Assert.Equal(MediaCodecCapabilities.Decode, codec.Descriptor.Capabilities);
        ImageInfo? info = await codec.InspectAsync(input).ConfigureAwait(false);
        Assert.Equal(3, info?.Width);
        Assert.Equal(2, info?.Height);
        Assert.Equal(0, calls);

        input.Stream.Position = 0;
        ImageSequence sequence = await codec.DecodeAsync(input).ConfigureAwait(false);
        Assert.Equal(1, sequence.Frames.Count);
        Assert.Equal((byte)255, sequence.FirstFrame.Rgba[3]);
        Assert.Equal(1, calls);

        input.Stream.Position = 0;
        Assert.BytesEqual(sequence.FirstFrame.Rgba, codec.Decode(input).FirstFrame.Rgba);
        Assert.Equal(2, calls);
    }

    private static ValueTask SignatureRecognition()
    {
        Assert.Equal(SvgMediaType, ImageFormats.ContentTypeForExtension(".SVG"));
        Assert.Equal("svg", ImageFormats.ExtensionForContentType(SvgMediaType));
        byte[] utf16 = [.. Encoding.Unicode.GetPreamble(),
            .. Encoding.Unicode.GetBytes("<s:svg xmlns:s='http://www.w3.org/2000/svg'/>")];
        Assert.Equal(SvgMediaType, ImageFormats.ContentTypeForSignature(utf16));
        Assert.Equal(SvgMediaType, ImageFormats.ContentTypeForSignature("<svg width='3'>"u8));
        Assert.Equal<string?>(null, ImageFormats.ContentTypeForSignature("<svg-other/>"u8));
        Assert.Equal<string?>(null, ImageFormats.ContentTypeForSignature("<svg xmlns='urn:foreign'/>"u8));
        Assert.Equal<string?>(null, ImageFormats.ContentTypeForSignature("<!--<svg/>--><html><svg/></html>"u8));
        Assert.Equal<string?>(null, ImageFormats.ContentTypeForSignature("<svg width='"u8));
        return ValueTask.CompletedTask;
    }

    private static ValueTask InspectSize()
    {
        var codec = new SvgImageCodec(UnexpectedRasterize);
        Assert.True(codec.TryInspect("<svg width='25%' viewBox='0,0,1,1'/>"u8, out ImageInfo? fit));
        Assert.Equal(150, fit!.Width);
        Assert.Equal(150, fit.Height);
        Assert.True(codec.TryInspect("<svg width='1IN' viewBox='0 0 2 1'/>"u8, out ImageInfo? singleAxis));
        Assert.Equal(96, singleAxis!.Width);
        Assert.Equal(48, singleAxis.Height);
        Assert.True(codec.TryInspect("<svg/>"u8, out ImageInfo? fallback));
        Assert.Equal(300, fallback!.Width);
        Assert.Equal(150, fallback.Height);
        return ValueTask.CompletedTask;
    }

    private static ValueTask DecodeGuards()
    {
        AssertDecodeError("<svg width='2' height='2'><rect></svg>"u8, MediaErrorCode.InvalidData);
        AssertDecodeError("<svg/><svg/>"u8, MediaErrorCode.InvalidData);
        AssertDecodeError("<!DOCTYPE svg [<!ENTITY external SYSTEM 'file:///missing'>]><svg>&external;</svg>"u8,
            MediaErrorCode.InvalidData);
        AssertDecodeError("<svg width='100' height='2'/>"u8, MediaErrorCode.LimitExceeded,
            new MediaLimits(maxImageDimension: 32));
        AssertDecodeError("<svg width='10' height='10'/>"u8, MediaErrorCode.LimitExceeded,
            new MediaLimits(maxImagePixels: 99));
        AssertDecodeError("<svg width='10' height='10'/>"u8, MediaErrorCode.LimitExceeded,
            new MediaLimits(maxDecodedBytes: 399));
        return ValueTask.CompletedTask;
    }

    private static ValueTask EmptyViewBox()
    {
        var codec = new SvgImageCodec(UnexpectedRasterize);
        using var input = new MediaInput(new MemoryStream("<svg width='2' height='1' viewBox='0 0 0 1'/>"u8.ToArray()));
        Assert.BytesEqual(new byte[8], codec.Decode(input).FirstFrame.Rgba);
        return ValueTask.CompletedTask;
    }

    private static void AssertDecodeError(ReadOnlySpan<byte> data, MediaErrorCode expected, MediaLimits? limits = null)
    {
        var codec = new SvgImageCodec(UnexpectedRasterize);
        using var input = new MediaInput(new MemoryStream(data.ToArray()));
        try
        {
            codec.Decode(input, new ImageDecodeOptions(limits));
        }
        catch (MediaException error)
        {
            Assert.Equal(expected, error.Error.Code);
            return;
        }

        throw new InvalidOperationException("Expected a structured SVG decode error.");
    }

    private static ImageBuffer UnexpectedRasterize(string svg, int width, int height) =>
        throw new InvalidOperationException("The rasterizer should not be called.");
}
