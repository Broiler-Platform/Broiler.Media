// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           5
// Human-reviewed:   0/2
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=CD3A7E
// Hairs-Human:        PENDING
public sealed class MediaSourceHints
{
    public static MediaSourceHints Empty { get; } = new();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=6DE1BA
    // Hairs-Human:        PENDING
    public MediaSourceHints(string? mimeType = null, string? fileExtension = null, string? displayName = null, string? sourceUri = null)
    {
        MimeType = string.IsNullOrWhiteSpace(mimeType) ? null : mimeType.Trim();
        FileExtension = string.IsNullOrWhiteSpace(fileExtension) ? null : fileExtension.Trim();
        DisplayName = string.IsNullOrWhiteSpace(displayName) ? null : displayName.Trim();
        SourceUri = string.IsNullOrWhiteSpace(sourceUri) ? null : sourceUri.Trim();
        if (SourceUri is not null && !Uri.TryCreate(SourceUri, UriKind.RelativeOrAbsolute, out _))
            throw new ArgumentException("Source URI hints must be valid URI strings.", nameof(sourceUri));
    }

    public string? MimeType { get; }

    public string? FileExtension { get; }

    public string? DisplayName { get; }

    public string? SourceUri { get; }
}
