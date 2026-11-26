using System;

namespace Broiler.Media;

/// <summary>Outcome of evaluating whether a registered codec can decode a demuxed track.</summary>
public enum MediaTrackSupportStatus
{
    /// <summary>No registered codec supports the track's media kind and codec identifier.</summary>
    UnsupportedCodec,

    /// <summary>A codec matches the identifier, but the track's configuration or profile is unsupported.</summary>
    UnsupportedConfiguration,

    /// <summary>A registered codec can decode packets from the track.</summary>
    Supported,
}

/// <summary>Result of testing whether a codec supports a demuxed track's identifier and configuration.</summary>
public sealed record MediaTrackSupportResult(MediaTrackSupportStatus Status, string? Diagnostic = null)
{
    public bool IsSupported => Status == MediaTrackSupportStatus.Supported;

    public static MediaTrackSupportResult Supported(string? diagnostic = null) =>
        new(MediaTrackSupportStatus.Supported, diagnostic);

    public static MediaTrackSupportResult UnsupportedCodec(string? diagnostic = null) =>
        new(MediaTrackSupportStatus.UnsupportedCodec, diagnostic);

    public static MediaTrackSupportResult UnsupportedConfiguration(string? diagnostic = null) =>
        new(MediaTrackSupportStatus.UnsupportedConfiguration, diagnostic);
}

/// <summary>A codec selected for a demuxed track together with its support assessment.</summary>
public sealed class MediaTrackCodecMatch
{
    public MediaTrackCodecMatch(MediaCodec codec, MediaTrackSupportResult result)
    {
        Codec = codec ?? throw new ArgumentNullException(nameof(codec));
        Result = result ?? throw new ArgumentNullException(nameof(result));
        if (!result.IsSupported)
            throw new ArgumentException("A track codec match requires a supported track result.", nameof(result));
    }

    public MediaCodec Codec { get; }

    public MediaTrackSupportResult Result { get; }
}
