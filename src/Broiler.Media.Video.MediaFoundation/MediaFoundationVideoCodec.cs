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
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       9
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.IO;
using System.Runtime.Versioning;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers;
using Broiler.Media.Video.Windows;

namespace Broiler.Media.Video.MediaFoundation;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=6C3535
// Hairs-Human:        PENDING
[SupportedOSPlatform("windows")]
public sealed class MediaFoundationVideoCodec : VideoCodec
{
    public static MediaCodecDescriptor CodecDescriptor { get; } = new(new MediaCodecId("broiler.video.mediafoundation.windows"), "Broiler Windows Media Foundation video",
        MediaKind.Video, MediaCodecCapabilities.Decode | MediaCodecCapabilities.Streaming | MediaCodecCapabilities.DirectPresentation,
        [new MediaFormatDescriptor("MPEG-4 video", ["video/mp4"], [".mp4"])]);

    private readonly Func<IHwndVideoOutput?, VideoSessionOptions, IMediaFoundationMediaEngine> _createEngine;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=7A9092
    // Hairs-Human:        PENDING
    public MediaFoundationVideoCodec() : this((target, options) =>
    {
        nint? hwnd = target?.Hwnd;
        return new MediaFoundationEngineThread(
            () => new MediaFoundationPlatformScope(),
            () => MediaFoundationMediaEngine.Create(hwnd, options));
    }) { }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=D126DF
    // Hairs-Human:        PENDING
    internal MediaFoundationVideoCodec(Func<IHwndVideoOutput?, VideoSessionOptions, IMediaFoundationMediaEngine> createEngine)
        : base(CodecDescriptor) => _createEngine = createEngine;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=386194
    // Hairs-Human:        PENDING
    public override ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        bool hasFileType = IsoBmffReader.TryProbeFileType(request.Prefix.Span, out _, out int bytesExamined);
        if (hasFileType || IsMp4Hint(request.Hints))
        {
            return ValueTask.FromResult(MediaProbeResult.Match(MediaKind.Video, MediaProbeConfidence.High,
                "MPEG-4 video", "video/mp4", bytesConsumed: hasFileType ? bytesExamined : null));
        }

        return ValueTask.FromResult(MediaProbeResult.NoMatch(MediaKind.Video));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=7; CL=5; Fingerprint=81E61B
    // Hairs-Human:        PENDING
    public override async ValueTask<VideoStreamInfo> GetInfoAsync(MediaInput input, VideoDecodeOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        cancellationToken.ThrowIfCancellationRequested();

        string sourceUri = ResolveSourceUri(input.Hints);
        using IMediaFoundationMediaEngine engine = _createEngine(
            null,
            new VideoSessionOptions(autoplay: false, muted: true));

        var metadataReady = new TaskCompletionSource<VideoStreamInfo>(TaskCreationOptions.RunContinuationsAsynchronously);
        var callbacks = new MediaFoundationCallbackQueue(ex =>
        {
            metadataReady.TrySetException(ex);
            return ValueTask.CompletedTask;
        });
        EventHandler<MediaFoundationMediaEngineEvent> handler = (_, e) => callbacks.Post(() =>
        {
            if (e.Kind is MediaFoundationMediaEngineEventKind.LoadedMetadata or MediaFoundationMediaEngineEventKind.FormatChange)
            {
                try
                {
                    metadataReady.TrySetResult(engine.GetStreamInfo());
                }
                catch (Exception ex)
                {
                    metadataReady.TrySetException(ex);
                }
            }
            else if (e.Kind is MediaFoundationMediaEngineEventKind.Error or
                MediaFoundationMediaEngineEventKind.ResourceLost or
                MediaFoundationMediaEngineEventKind.StreamRenderingError)
            {
                MediaError error = new(MediaErrorCode.NativeFailure, "Media Foundation failed while loading video metadata.", Id);
                metadataReady.TrySetException(new MediaException(error));
            }
            return ValueTask.CompletedTask;
        });
        engine.EventReceived += handler;
        try
        {
            engine.SetSource(sourceUri);
            engine.Load();
            return await metadataReady.Task.WaitAsync(cancellationToken).ConfigureAwait(false);
        }
        finally
        {
            engine.EventReceived -= handler;
            callbacks.Stop();
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=A228AB
    // Hairs-Human:        PENDING
    public override async ValueTask<IVideoSession> OpenSessionAsync(MediaInput input, IVideoOutput output,
        VideoSessionOptions? options = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(output);
        cancellationToken.ThrowIfCancellationRequested();

        if (output is not IHwndVideoOutput target)
        {
            throw new ArgumentException("Media Foundation video sessions require an IHwndVideoOutput presentation target.", nameof(output));
        }

        target.ThrowIfUsableTargetRequired();
        
        string sourceUri = ResolveSourceUri(input.Hints);
        VideoSessionOptions effectiveOptions = options ?? new VideoSessionOptions();
        IMediaFoundationMediaEngine? engine = null;
        MediaFoundationVideoSession? session = null;

        try
        {
            engine = _createEngine(target, effectiveOptions);
            session = new MediaFoundationVideoSession(engine, target);
            engine = null;
            await session.LoadAsync(sourceUri, cancellationToken).ConfigureAwait(false);

            if (effectiveOptions.Autoplay)
                await session.PlayAsync(cancellationToken).ConfigureAwait(false);

            MediaFoundationVideoSession opened = session;
            session = null;
            return opened;
        }
        catch
        {
            if (session is not null)
                await session.DisposeAsync().ConfigureAwait(false);
            engine?.Dispose();
            throw;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=D52193
    // Hairs-Human:        PENDING
    private static bool IsMp4Hint(MediaSourceHints hints)
    {
        if (string.Equals(hints.MimeType, "video/mp4", StringComparison.OrdinalIgnoreCase))
            return true;

        return string.Equals(NormalizeExtension(hints.FileExtension), ".mp4", StringComparison.OrdinalIgnoreCase);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=988A3B
    // Hairs-Human:        PENDING
    private static string ResolveSourceUri(MediaSourceHints hints)
    {
        if (string.IsNullOrWhiteSpace(hints.SourceUri))
            throw new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat, "Media Foundation video requires a source URI hint."));

        string source = hints.SourceUri.Trim();
        if (Uri.TryCreate(source, UriKind.Absolute, out Uri? uri))
        {
            if (uri.IsFile)
                return uri.AbsoluteUri;

            if (uri.Scheme is "http" or "https")
                throw new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat, "Network video sources remain an integration-layer responsibility."));

            return uri.AbsoluteUri;
        }

        if (Path.IsPathFullyQualified(source))
            return new Uri(source).AbsoluteUri;

        throw new MediaException(new MediaError(MediaErrorCode.UnsupportedFormat, "Media Foundation video source URI hints must be absolute."));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=9D385E
    // Hairs-Human:        PENDING
    private static string? NormalizeExtension(string? extension)
    {
        if (string.IsNullOrWhiteSpace(extension))
            return null;

        string trimmed = extension.Trim();
        return trimmed.StartsWith(".", StringComparison.Ordinal) ? trimmed : "." + trimmed;
    }
}
