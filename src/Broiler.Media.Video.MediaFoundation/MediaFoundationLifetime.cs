// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   9
// Annotated:        9/9
// Exempt:           3
// Human-reviewed:   0/9
// IP risk:          Low
// Security risk:    High
// Criteria:         2/2
// Resource impact:  3/10 max
// Unverified:       9
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Native.Windows;
using Broiler.Native.Windows.MediaFoundation;
using System;

namespace Broiler.Media.Video.MediaFoundation;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=FD1E2C
// Hairs-Human:        PENDING
internal sealed class MediaFoundationPlatformScope : IDisposable
{
    private readonly bool _shouldUninitializeCom;
    private bool _mediaFoundationStarted;
    private bool _disposed;

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=7; CL=5; Fingerprint=6A7DC7
    // Hairs-Falsified-If: COM or MFStartup initialization fails without balancing CoUninitialize on exception
    // Hairs-Human:        PENDING
    public MediaFoundationPlatformScope()
    {
        int comResult = ComNative.CoInitializeEx(IntPtr.Zero, ComNative.COINIT_MULTITHREADED);
        if (comResult == ComNative.S_OK || comResult == ComNative.S_FALSE)
            _shouldUninitializeCom = true;
        else if (comResult != ComNative.RPC_E_CHANGED_MODE)
            MediaFoundationFaults.ThrowIfFailed(comResult, "COM initialization failed.", "COM");

        try
        {
            int result = MediaFoundationPlatformNative.MFStartup(MediaFoundationPlatformNative.MF_VERSION, MediaFoundationPlatformNative.MFSTARTUP_NOSOCKET);
            
            MediaFoundationFaults.ThrowIfFailed(result, "Media Foundation startup failed.");
            _mediaFoundationStarted = true;
        }
        catch
        {
            if (_shouldUninitializeCom)
                ComNative.CoUninitialize();
            throw;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; CS=7; CL=5; Fingerprint=CA2CA5
    // Hairs-Falsified-If: MFShutdown or CoUninitialize is skipped or invoked twice on repeated Dispose calls
    // Hairs-Human:        PENDING
    public void Dispose()
    {
        if (_disposed)
            return;

        if (_mediaFoundationStarted)
            _ = MediaFoundationPlatformNative.MFShutdown();
        
        if (_shouldUninitializeCom)
            ComNative.CoUninitialize();
        
        _disposed = true;
    }
}

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=3FF7EA
// Hairs-Human:        PENDING
internal static class MediaFoundationFaults
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=1F6F0A
    // Hairs-Human:        PENDING
    public static MediaException CreateException(int hresult, string message, string nativeFacility = "MediaFoundation") =>
        new(new MediaError(Map(hresult), FormatNativeFailureMessage(message, hresult, nativeFacility)));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=B4DD86
    // Hairs-Human:        PENDING
    public static void ThrowIfFailed(int hresult, string message, string nativeFacility = "MediaFoundation")
    {
        if (hresult < 0)
            throw CreateException(hresult, message, nativeFacility);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=7B373D
    // Hairs-Human:        PENDING
    private static MediaErrorCode Map(int hresult) => hresult switch
    {
        ComNative.E_ACCESSDENIED => MediaErrorCode.NativeFailure,
        MediaFoundationPlatformNative.MF_E_INVALIDMEDIATYPE => MediaErrorCode.UnsupportedFormat,
        MediaFoundationPlatformNative.MF_E_PLATFORM_NOT_INITIALIZED or
            MediaFoundationPlatformNative.MF_E_NOT_INITIALIZED or
            MediaFoundationPlatformNative.MF_E_NOT_AVAILABLE or
            MediaFoundationPlatformNative.MF_E_DISABLED_IN_SAFEMODE => MediaErrorCode.NativeFailure,
        _ => MediaErrorCode.NativeFailure,
    };

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=5198B7
    // Hairs-Human:        PENDING
    private static string FormatNativeFailureMessage(string message, int hresult, string nativeFacility)
    {
        string formattedCode = "0x" + unchecked((uint)hresult).ToString("X8");
        string? name = GetNativeErrorName(hresult);
        string suffix = name is null
            ? nativeFacility + " HRESULT " + formattedCode
            : nativeFacility + " HRESULT " + formattedCode + " (" + name + ")";
        
        return message + " Native error: " + suffix + ".";
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=30577B
    // Hairs-Human:        PENDING
    private static string? GetNativeErrorName(int hresult) => hresult switch
    {
        ComNative.E_ACCESSDENIED => "E_ACCESSDENIED",
        ComNative.RPC_E_CHANGED_MODE => "RPC_E_CHANGED_MODE",
        MediaFoundationPlatformNative.MF_E_PLATFORM_NOT_INITIALIZED => "MF_E_PLATFORM_NOT_INITIALIZED",
        MediaFoundationPlatformNative.MF_E_INVALIDMEDIATYPE => "MF_E_INVALIDMEDIATYPE",
        MediaFoundationPlatformNative.MF_E_NOT_INITIALIZED => "MF_E_NOT_INITIALIZED",
        MediaFoundationPlatformNative.MF_E_NOT_AVAILABLE => "MF_E_NOT_AVAILABLE",
        MediaFoundationPlatformNative.MF_E_DISABLED_IN_SAFEMODE => "MF_E_DISABLED_IN_SAFEMODE",
        MediaFoundationPlatformNative.MF_E_SHUTDOWN => "MF_E_SHUTDOWN",
        _ => null,
    };
}

