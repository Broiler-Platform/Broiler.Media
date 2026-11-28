// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           0
// Human-reviewed:   0/2
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using System.Collections.Generic;
using System.Runtime.Versioning;

namespace Broiler.Media.Video.MediaFoundation;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=CC2CAD
// Hairs-Human:        PENDING
[SupportedOSPlatform("windows")]
public static class MediaFoundationVideoCodecs
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=7; CL=5; Fingerprint=C57282
    // Hairs-Human:        PENDING
    public static IReadOnlyList<VideoCodec> CreateCodecs() => [new MediaFoundationVideoCodec()];
}
