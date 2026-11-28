// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   14
// Annotated:        14/14
// Exempt:           0
// Human-reviewed:   0/14
// IP risk:          Low
// Security risk:    Critical
// Criteria:         8/8
// Resource impact:  6/10 max
// Unverified:       14
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.Runtime.InteropServices;
using Broiler.Native.Windows;
using Broiler.Native.Windows.Wic;

namespace Broiler.Media.Image.Managed.Webp;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=BD2D49
// Hairs-Human:        PENDING
internal static class WebpWicDecoder
{
    // WIC failures that mean "there is no usable WebP decoder on this machine"
    // rather than "this data is wrong". The WebP decoder ships as an optional
    // Windows component: present on a typical desktop, and on Windows Server and
    // hosted CI images either missing outright or registered but not activatable
    // - windows-latest returns COMPONENTINITIALIZEFAILURE, not COMPONENTNOTFOUND.
    // None of these say anything about the bytes, so they must not surface as a
    // FormatException claiming the input was malformed.

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=945054
    // Hairs-Human:        PENDING
    public static ImageBuffer Decode(ReadOnlySpan<byte> webpData)
    {
        if (!OperatingSystem.IsWindows())
            throw new NotSupportedException("Lossy VP8 WebP decoding requires the Windows Imaging Component WebP decoder on Windows.");

        try
        {
            return DecodeWindows(webpData);
        }
        catch (COMException ex) when (ex.HResult is WicNative.WinCodecErrUnknownImageFormat
                                                 or WicNative.WinCodecErrComponentNotFound
                                                 or WicNative.WinCodecErrInvalidRegistration
                                                 or WicNative.WinCodecErrComponentInitializeFailure)
        {
            throw new NotSupportedException(
                $"Lossy VP8 WebP decoding requires the Windows Imaging Component WebP decoder, which is not available on this machine (HRESULT 0x{ex.HResult:X8}).",
                ex);
        }
        catch (DllNotFoundException ex)
        {
            throw new NotSupportedException("Lossy VP8 WebP decoding requires Windows COM and WIC runtime support.", ex);
        }
        catch (EntryPointNotFoundException ex)
        {
            throw new NotSupportedException("Lossy VP8 WebP decoding requires Windows COM and WIC runtime support.", ex);
        }
        catch (COMException ex)
        {
            // Carry the HRESULT: without it a WIC failure is indistinguishable
            // from malformed input at the call site and in test output.
            throw new FormatException(
                $"Windows Imaging Component could not decode the lossy VP8 WebP data (HRESULT 0x{ex.HResult:X8}).",
                ex);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=4895FB
    // Hairs-Human:        PENDING
    public static ImageBuffer DecodeVp8Payload(ReadOnlySpan<byte> vp8Payload) => Decode(WrapVp8Payload(vp8Payload));

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=5; CS=7; CL=5; Fingerprint=98D224
    // Hairs-Falsified-If: COM/WIC interfaces or CoInitializeEx/CoUninitialize balance is leaked on an error or early-return path
    // Hairs-Human:        PENDING
    private static ImageBuffer DecodeWindows(ReadOnlySpan<byte> webpData)
    {
        bool uninitializeCom = InitializeComForCurrentThread();
        IStream? stream = null;
        WicNative.IWICImagingFactory? factory = null;
        WicNative.IWICBitmapDecoder? decoder = null;
        WicNative.IWICBitmapFrameDecode? frame = null;
        WicNative.IWICFormatConverter? converter = null;

        try
        {
            stream = CreateComStream(webpData);
            factory = CreateFactory();

            ThrowIfFailed(factory.CreateDecoderFromStream(stream, IntPtr.Zero, 0, out decoder));
            ThrowIfFailed(decoder.GetFrame(0, out frame));
            ThrowIfFailed(factory.CreateFormatConverter(out converter));

            ThrowIfFailed(frame.GetPixelFormat(out Guid sourceFormat));
            ImageBuffer? image = TryConvertAndCopy(converter, frame, sourceFormat, WicNative.PixelFormat32bppRgba, swizzleBgraToRgba: false);
            if (image is not null)
                return image;

            image = TryConvertAndCopy(converter, frame, sourceFormat, WicNative.PixelFormat32bppBgra, swizzleBgraToRgba: true);
            if (image is not null)
                return image;

            throw new NotSupportedException("Windows Imaging Component could not convert lossy VP8 WebP pixels to RGBA.");
        }
        finally
        {
            Release(converter);
            Release(frame);
            Release(decoder);
            Release(factory);
            Release(stream);

            if (uninitializeCom)
                ComNative.CoUninitialize();
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=7; CL=5; Fingerprint=C25FD8
    // Hairs-Falsified-If: malformed or truncated input to TryConvertAndCopy(WicNative.IWICFormatConverter, WicNative.IWICBitmapFrameDecode, Guid, Guid, bool) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    private static ImageBuffer? TryConvertAndCopy(WicNative.IWICFormatConverter converter, WicNative.IWICBitmapFrameDecode source,
        Guid sourceFormat, Guid destinationFormat, bool swizzleBgraToRgba)
    {
        Guid requestedFormat = destinationFormat;
        int hr = converter.CanConvert(ref sourceFormat, ref requestedFormat, out int canConvert);

        if (hr < 0 || canConvert == 0)
            return null;

        requestedFormat = destinationFormat;
        hr = converter.Initialize(source, ref requestedFormat, 0, IntPtr.Zero, 0, 0);
        if (hr < 0)
            return null;

        ThrowIfFailed(converter.GetSize(out uint widthValue, out uint heightValue));

        int width = checked((int)widthValue);
        int height = checked((int)heightValue);
        int stride = checked(width * 4);
        byte[] rgba = new byte[checked(stride * height)];

        CopyPixels(converter, stride, rgba);

        if (swizzleBgraToRgba)
            SwizzleBgraToRgba(rgba);

        return new ImageBuffer(width, height, rgba);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Critical; Resources=4; CS=7; CL=5; Fingerprint=16E1BB
    // Hairs-Falsified-If: Marshal.AllocHGlobal buffer size mismatches pixels.Length or Marshal.FreeHGlobal is skipped on CopyPixels failure
    // Hairs-Human:        PENDING
    private static void CopyPixels(WicNative.IWICFormatConverter converter, int stride, byte[] pixels)
    {
        IntPtr buffer = Marshal.AllocHGlobal(pixels.Length);
        try
        {
            ThrowIfFailed(converter.CopyPixels(IntPtr.Zero, (uint)stride, (uint)pixels.Length, buffer));
            Marshal.Copy(buffer, pixels, 0, pixels.Length);
        }
        finally
        {
            Marshal.FreeHGlobal(buffer);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=7; CL=5; Fingerprint=3915C1
    // Hairs-Falsified-If: malformed or truncated input to WrapVp8Payload(ReadOnlySpan<byte>) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    private static byte[] WrapVp8Payload(ReadOnlySpan<byte> vp8Payload)
    {
        int paddedPayloadLength = checked(vp8Payload.Length + (vp8Payload.Length & 1));
        byte[] webp = new byte[checked(12 + 8 + paddedPayloadLength)];

        WriteFourCc(webp.AsSpan(0, 4), "RIFF");
        BinaryPrimitives.WriteUInt32LittleEndian(webp.AsSpan(4, 4), checked((uint)(webp.Length - 8)));

        WriteFourCc(webp.AsSpan(8, 4), "WEBP");
        WriteFourCc(webp.AsSpan(12, 4), "VP8 ");
        BinaryPrimitives.WriteUInt32LittleEndian(webp.AsSpan(16, 4), checked((uint)vp8Payload.Length));

        vp8Payload.CopyTo(webp.AsSpan(20));
        return webp;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; CS=7; CL=5; Fingerprint=87B25F
    // Hairs-Falsified-If: CoUninitialize is called when CoInitializeEx returned RPC_E_CHANGED_MODE or failed
    // Hairs-Human:        PENDING
    private static bool InitializeComForCurrentThread()
    {
        int hr = ComNative.CoInitializeEx(IntPtr.Zero, ComNative.COINIT_MULTITHREADED);

        if (hr == 0 || hr == 1)
            return true;

        if (hr == ComNative.RPC_E_CHANGED_MODE)
            return false;

        Marshal.ThrowExceptionForHR(hr);
        return false;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=7; CL=5; Fingerprint=B48951
    // Hairs-Falsified-If: CreateFactory() leaks a native/COM handle or accesses an unvalidated pointer/buffer length
    // Hairs-Human:        PENDING
    private static WicNative.IWICImagingFactory CreateFactory()
    {
        Guid clsid = WicNative.ClsidWicImagingFactory;
        Guid iid = WicNative.IidWicImagingFactory;
        ThrowIfFailed(ComNative.CoCreateInstance(in clsid, IntPtr.Zero, ComNative.CLSCTX_INPROC_SERVER, in iid, out WicNative.IWICImagingFactory factory));
        return factory;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Critical; Resources=4; CS=7; CL=5; Fingerprint=7601DD
    // Hairs-Falsified-If: Marshal.AllocHGlobal buffer is leaked if CreateStreamOnHGlobal fails or fDeleteOnRelease ownership is mishandled
    // Hairs-Human:        PENDING
    private static IStream CreateComStream(ReadOnlySpan<byte> data)
    {
        IntPtr hglobal = Marshal.AllocHGlobal(data.Length);
        try
        {
            Marshal.Copy(data.ToArray(), 0, hglobal, data.Length);
            ThrowIfFailed(ComNative.CreateStreamOnHGlobal(hglobal, fDeleteOnRelease: true, out IStream stream));
            hglobal = IntPtr.Zero;
            return stream;
        }
        finally
        {
            if (hglobal != IntPtr.Zero)
                Marshal.FreeHGlobal(hglobal);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=66A134
    // Hairs-Human:        PENDING
    private static void SwizzleBgraToRgba(byte[] pixels)
    {
        for (int i = 0; i < pixels.Length; i += 4)
            (pixels[i], pixels[i + 2]) = (pixels[i + 2], pixels[i]);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=E98807
    // Hairs-Human:        PENDING
    private static void WriteFourCc(Span<byte> destination, string fourCc)
    {
        destination[0] = (byte)fourCc[0];
        destination[1] = (byte)fourCc[1];
        destination[2] = (byte)fourCc[2];
        destination[3] = (byte)fourCc[3];
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=A37A10
    // Hairs-Human:        PENDING
    private static void ThrowIfFailed(int hr)
    {
        if (hr < 0)
            Marshal.ThrowExceptionForHR(hr);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=7; CL=5; Fingerprint=1AB17E
    // Hairs-Falsified-If: Release(object?) leaks a native/COM handle or accesses an unvalidated pointer/buffer length
    // Hairs-Human:        PENDING
    private static void Release(object? comObject)
    {
        if (OperatingSystem.IsWindows())
            ComNative.ReleaseComObject(comObject);
    }

}
