// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   5
// Annotated:        5/5
// Exempt:           6
// Human-reviewed:   0/5
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       5
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=418527
// Hairs-Human:        PENDING
public sealed class MediaProbeResult
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=13A1D3
    // Hairs-Human:        PENDING
    private MediaProbeResult(MediaKind kind, MediaProbeConfidence confidence, string? formatName,
        string? mimeType, long? bytesConsumed, string? diagnostic)
    {
        if (confidence is < MediaProbeConfidence.None or > MediaProbeConfidence.Certain)
            throw new ArgumentOutOfRangeException(nameof(confidence));

        if (bytesConsumed < 0)
            throw new ArgumentOutOfRangeException(nameof(bytesConsumed));

        Kind = kind;
        Confidence = confidence;
        FormatName = formatName;
        MimeType = mimeType;
        BytesConsumed = bytesConsumed;
        Diagnostic = diagnostic;
    }

    public MediaKind Kind { get; }

    public MediaProbeConfidence Confidence { get; }

    public string? FormatName { get; }

    public string? MimeType { get; }

    public long? BytesConsumed { get; }

    public string? Diagnostic { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=6AA838
    // Hairs-Human:        PENDING
    public bool IsMatch => Confidence != MediaProbeConfidence.None;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=5FC717
    // Hairs-Human:        PENDING
    public static MediaProbeResult NoMatch(MediaKind kind, string? diagnostic = null) =>
        new(kind, MediaProbeConfidence.None, null, null, null, diagnostic);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=29E1A1
    // Hairs-Human:        PENDING
    public static MediaProbeResult Match(MediaKind kind, MediaProbeConfidence confidence, string formatName, 
        string? mimeType = null, long? bytesConsumed = null, string? diagnostic = null)
    {
        if (confidence == MediaProbeConfidence.None)
            throw new ArgumentException("Matched probe results need positive confidence.", nameof(confidence));
        
        if (string.IsNullOrWhiteSpace(formatName))
            throw new ArgumentException("Matched probe results need a format name.", nameof(formatName));

        return new MediaProbeResult(kind, confidence, formatName, mimeType, bytesConsumed, diagnostic);
    }
}

