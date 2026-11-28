// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   7
// Annotated:        7/7
// Exempt:           6
// Human-reviewed:   0/7
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       7
//
// GENERATED - DO NOT EDIT MANUALLY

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
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=92F42A
// Hairs-Human:        PENDING
public sealed record MediaTrackSupportResult(MediaTrackSupportStatus Status, string? Diagnostic = null)
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=70996A
    // Hairs-Human:        PENDING
    public bool IsSupported => Status == MediaTrackSupportStatus.Supported;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=DC3DB9
    // Hairs-Human:        PENDING
    public static MediaTrackSupportResult Supported(string? diagnostic = null) =>
        new(MediaTrackSupportStatus.Supported, diagnostic);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=63E97C
    // Hairs-Human:        PENDING
    public static MediaTrackSupportResult UnsupportedCodec(string? diagnostic = null) =>
        new(MediaTrackSupportStatus.UnsupportedCodec, diagnostic);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=63AACC
    // Hairs-Human:        PENDING
    public static MediaTrackSupportResult UnsupportedConfiguration(string? diagnostic = null) =>
        new(MediaTrackSupportStatus.UnsupportedConfiguration, diagnostic);
}

/// <summary>A codec selected for a demuxed track together with its support assessment.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=A6DA77
// Hairs-Human:        PENDING
public sealed class MediaTrackCodecMatch
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=6A52C3
    // Hairs-Human:        PENDING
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
