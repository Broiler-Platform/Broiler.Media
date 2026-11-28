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
using System.Collections.Generic;
using System.Linq;

namespace Broiler.Media;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=9588CC
// Hairs-Human:        PENDING
public sealed class MediaCodecDescriptor
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=4B9431
    // Hairs-Human:        PENDING
    public MediaCodecDescriptor(MediaCodecId id, string displayName, MediaKind kind, 
        MediaCodecCapabilities capabilities, IEnumerable<MediaFormatDescriptor>? formats = null)
    {
        if (string.IsNullOrWhiteSpace(id.Value))
            throw new ArgumentException("A media codec descriptor needs a non-empty id.", nameof(id));
        
        if (string.IsNullOrWhiteSpace(displayName))
            throw new ArgumentException("A media codec descriptor needs a display name.", nameof(displayName));

        Id = id;
        DisplayName = displayName;
        Kind = kind;
        Capabilities = capabilities;
        Formats = Array.AsReadOnly((formats ?? []).ToArray());
    }

    public MediaCodecId Id { get; }

    public string DisplayName { get; }

    public MediaKind Kind { get; }

    public MediaCodecCapabilities Capabilities { get; }

    public IReadOnlyList<MediaFormatDescriptor> Formats { get; }
}

