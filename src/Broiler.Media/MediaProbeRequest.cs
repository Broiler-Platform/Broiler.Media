// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   1
// Annotated:        1/1
// Exempt:           3
// Human-reviewed:   0/1
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       1
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=194FAC
// Hairs-Human:        PENDING
public sealed class MediaProbeRequest(ReadOnlyMemory<byte> prefix, MediaSourceHints? hints = null, MediaLimits? limits = null)
{
    public ReadOnlyMemory<byte> Prefix { get; } = prefix;

    public MediaSourceHints Hints { get; } = hints ?? MediaSourceHints.Empty;

    public MediaLimits Limits { get; } = limits ?? MediaLimits.Default;
}

