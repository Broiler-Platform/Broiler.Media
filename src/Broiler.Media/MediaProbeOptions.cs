// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           2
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

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=474698
// Hairs-Human:        PENDING
public sealed class MediaProbeOptions
{
    public static MediaProbeOptions Default { get; } = new();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=1325BC
    // Hairs-Human:        PENDING
    public MediaProbeOptions(MediaLimits? limits = null)
    {
        Limits = limits ?? MediaLimits.Default;
        if (Limits.MaxProbeBytes <= 0)
            throw new ArgumentOutOfRangeException(nameof(limits));
    }

    public MediaLimits Limits { get; }
}

