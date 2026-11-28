// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   21
// Annotated:        21/21
// Exempt:           6
// Human-reviewed:   0/21
// IP risk:          Low
// Security risk:    High
// Criteria:         3/3
// Resource impact:  5/10 max
// Unverified:       21
//
// GENERATED - DO NOT EDIT MANUALLY

using Broiler.Native.Windows.MediaFoundation;
using Broiler.Native.Windows;
using Broiler.Media.Video.Windows;
using System;
using System.Runtime.InteropServices;
using System.Runtime.InteropServices.Marshalling;
using System.Runtime.Versioning;

namespace Broiler.Media.Video.MediaFoundation;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=85BAC6
// Hairs-Human:        PENDING
[SupportedOSPlatform("windows")]
internal sealed partial class MediaFoundationMediaEngine : IMediaFoundationMediaEngine
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=2EB7A1
    // Hairs-Human:        PENDING
    private static readonly StrategyBasedComWrappers s_comWrappers = new();

    private readonly MediaEngineNotify _notify;
    private IMFMediaEngine? _engine;
    private object? _factoryObject;
    private object? _attributesObject;
    private bool _disposed;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=B9B6DF
    // Hairs-Human:        PENDING
    private MediaFoundationMediaEngine(IMFMediaEngine engine, object factoryObject, object attributesObject, MediaEngineNotify notify)
    {
        _engine = engine;
        _factoryObject = factoryObject;
        _attributesObject = attributesObject;
        _notify = notify;
        _notify.EventReceived += OnNotifyEventReceived;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=107020
    // Hairs-Human:        PENDING
    public event EventHandler<MediaFoundationMediaEngineEvent>? EventReceived;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=2DA1A5
    // Hairs-Human:        PENDING
    public TimeSpan Position
    {
        get
        {
            IMFMediaEngine engine = GetEngine();
            double seconds = engine.GetCurrentTime();

            return double.IsFinite(seconds) && seconds > 0 ? TimeSpan.FromSeconds(seconds) : TimeSpan.Zero;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=5; CS=7; CL=5; Fingerprint=4FC3DC
    // Hairs-Falsified-If: COM factory/notify IUnknown pointers or MediaEngine instance are leaked when an attribute or CreateInstance call fails
    // Hairs-Human:        PENDING
    public static MediaFoundationMediaEngine Create(nint? targetHwnd, VideoSessionOptions options)
    {
        int result = MediaFoundationPlatformNative.MFCreateAttributes(out IMFAttributes attributes, 4);
        MediaFoundationFaults.ThrowIfFailed(result, "Media Foundation media engine attribute creation failed.");

        object attributesObject = attributes;
        object? factoryObject = null;
        IMFMediaEngine? engine = null;
        IntPtr factoryPointer = IntPtr.Zero;
        var notify = new MediaEngineNotify();

        try
        {
            Guid callback = MediaFoundationNative.MF_MEDIA_ENGINE_CALLBACK;

            // The attribute store takes its own reference to the callback.
            IntPtr notifyPointer = s_comWrappers.GetOrCreateComInterfaceForObject(notify, CreateComInterfaceFlags.None);
            try
            {
                result = attributes.SetUnknown(ref callback, notifyPointer);
            }
            finally
            {
                ComNative.ReleaseIUnknown(notifyPointer);
            }

            MediaFoundationFaults.ThrowIfFailed(result, "Media Foundation media engine callback configuration failed.");

            Guid synchronousClose = MediaFoundationNative.MF_MEDIA_ENGINE_SYNCHRONOUS_CLOSE;

            result = attributes.SetUINT32(ref synchronousClose, 1);
            MediaFoundationFaults.ThrowIfFailed(result, "Media Foundation media engine synchronous close configuration failed.");

            Guid browserMode = MediaFoundationNative.MF_MEDIA_ENGINE_BROWSER_COMPATIBILITY_MODE;
            Guid edgeMode = MediaFoundationNative.MF_MEDIA_ENGINE_BROWSER_COMPATIBILITY_MODE_IE_EDGE;
            result = attributes.SetGUID(ref browserMode, ref edgeMode);
            MediaFoundationFaults.ThrowIfFailed(result, "Media Foundation browser compatibility configuration failed.");

            if (targetHwnd is not null)
            {
                Guid hwnd = MediaFoundationNative.MF_MEDIA_ENGINE_PLAYBACK_HWND;

                result = attributes.SetUINT64(ref hwnd, targetHwnd.Value);
                MediaFoundationFaults.ThrowIfFailed(result, "Media Foundation media engine HWND configuration failed.");
            }

            Guid clsid = MediaFoundationNative.CLSID_MFMediaEngineClassFactory;
            Guid iid = MediaFoundationNative.IID_IMFMediaEngineClassFactory;

            result = ComNative.CoCreateInstance(in clsid, IntPtr.Zero,
                ComNative.CLSCTX_INPROC_SERVER, in iid, out factoryPointer);

            MediaFoundationFaults.ThrowIfFailed(result, "Media Foundation media engine factory creation failed.", "COM");

            var factory = ComNative.GetOrCreateComObject<IMFMediaEngineClassFactory>(factoryPointer)!;
            factoryObject = factory;
            ComNative.ReleaseIUnknown(factoryPointer);

            factoryPointer = IntPtr.Zero;

            uint createFlags = MediaFoundationNative.MF_MEDIA_ENGINE_DISABLE_LOCAL_PLUGINS;

            if (options.Muted)
                createFlags |= MediaFoundationNative.MF_MEDIA_ENGINE_FORCEMUTE;

            result = factory.CreateInstance(createFlags, attributes, out engine);
            MediaFoundationFaults.ThrowIfFailed(result, "Media Foundation media engine creation failed.");

            result = engine.SetMuted(options.Muted ? 1 : 0);
            MediaFoundationFaults.ThrowIfFailed(result, "Media Foundation media engine mute configuration failed.");

            result = engine.SetAutoPlay(options.Autoplay ? 1 : 0);
            MediaFoundationFaults.ThrowIfFailed(result, "Media Foundation media engine autoplay configuration failed.");

            return new MediaFoundationMediaEngine(engine, factoryObject!, attributesObject, notify);
        }
        catch
        {
            notify.Disconnect();

            if (factoryPointer != IntPtr.Zero)
                ComNative.ReleaseIUnknown(factoryPointer);

            try
            {
                // Creation succeeded but configuration may have failed before ownership transferred.
                engine?.Shutdown();
            }
            finally
            {
                ComNative.ReleaseComObject(engine);
                ComNative.ReleaseComObject(factoryObject);
                ComNative.ReleaseComObject(attributesObject);
            }

            throw;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=15F8D2
    // Hairs-Human:        PENDING
    public void SetSource(string sourceUri) =>
        MediaFoundationFaults.ThrowIfFailed(GetEngine().SetSource(sourceUri), "Media Foundation media engine source assignment failed.");

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=9CDA4E
    // Hairs-Human:        PENDING
    public void Load() => MediaFoundationFaults.ThrowIfFailed(GetEngine().Load(), "Media Foundation media engine load failed.");

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=DAA7C0
    // Hairs-Human:        PENDING
    public void Play() => MediaFoundationFaults.ThrowIfFailed(GetEngine().Play(), "Media Foundation media engine play failed.");

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=228F10
    // Hairs-Human:        PENDING
    public void Pause() => MediaFoundationFaults.ThrowIfFailed(GetEngine().Pause(), "Media Foundation media engine pause failed.");

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=6EBFF6
    // Hairs-Human:        PENDING
    public void Seek(TimeSpan position)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(position, TimeSpan.Zero);
        MediaFoundationFaults.ThrowIfFailed(GetEngine().SetCurrentTime(position.TotalSeconds), "Media Foundation media engine seek failed.");
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=A53305
    // Hairs-Human:        PENDING
    public VideoStreamInfo GetStreamInfo()
    {
        IMFMediaEngine engine = GetEngine();
        int result = engine.GetNativeVideoSize(out uint width, out uint height);
        MediaFoundationFaults.ThrowIfFailed(result, "Media Foundation media engine video size lookup failed.");

        if (width == 0 || height == 0 || width > int.MaxValue || height > int.MaxValue)
            throw new MediaException(new MediaError(MediaErrorCode.InvalidData, "Media Foundation did not expose a valid native video size."));

        TimeSpan? duration = null;
        double seconds = engine.GetDuration();
        if (double.IsFinite(seconds) && seconds >= 0)
            duration = TimeSpan.FromSeconds(seconds);

        return new VideoStreamInfo((int)width, (int)height, (int)width, (int)height, duration);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=82A57A
    // Hairs-Human:        PENDING
    public void OnTargetChanged(IHwndVideoOutput target)
    {
        if (target.IsDestroyed)
            Shutdown();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; CS=7; CL=5; Fingerprint=D0C253
    // Hairs-Falsified-If: IMFMediaEngine.Shutdown is not invoked or leaves native callbacks active after shutdown
    // Hairs-Human:        PENDING
    public void Shutdown()
    {
        IMFMediaEngine? engine = _engine;
        if (engine is null)
            return;

        _engine = null;
        try
        {
            engine.Shutdown();
        }
        finally
        {
            ComNative.ReleaseComObject(engine);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=1; CS=7; CL=5; Fingerprint=1946CA
    // Hairs-Falsified-If: IMFMediaEngine.Shutdown or COM object release is skipped or throws on repeated Dispose calls
    // Hairs-Human:        PENDING
    public void Dispose()
    {
        if (_disposed)
            return;

        _disposed = true;
        _notify.EventReceived -= OnNotifyEventReceived;
        _notify.Disconnect();
        try
        {
            Shutdown();
        }
        finally
        {
            ComNative.ReleaseComObject(_attributesObject);
            ComNative.ReleaseComObject(_factoryObject);
            _attributesObject = null;
            _factoryObject = null;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=A4984D
    // Hairs-Human:        PENDING
    private IMFMediaEngine GetEngine() => _engine ?? throw new ObjectDisposedException(nameof(MediaFoundationMediaEngine));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=7DA34B
    // Hairs-Human:        PENDING
    private void OnNotifyEventReceived(object? sender, MediaFoundationMediaEngineEvent e) => EventReceived?.Invoke(this, e);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=3FFF7B
    // Hairs-Human:        PENDING
    [GeneratedComClass]
    private sealed partial class MediaEngineNotify : IMFMediaEngineNotify
    {
        private volatile bool _connected = true;

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=107020
        // Hairs-Human:        PENDING
        public event EventHandler<MediaFoundationMediaEngineEvent>? EventReceived;

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=90265F
        // Hairs-Human:        PENDING
        public int EventNotify(uint @event, UIntPtr param1, uint param2)
        {
            if (_connected)
                EventReceived?.Invoke(this, new MediaFoundationMediaEngineEvent((MediaFoundationMediaEngineEventKind)@event, param1, param2));

            return ComNative.S_OK;
        }

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=C00C96
        // Hairs-Human:        PENDING
        public void Disconnect()
        {
            _connected = false;
            EventReceived = null;
        }
    }
}
