// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   1
// Annotated:        1/1
// Exempt:           2
// Human-reviewed:   0/1
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       1
//
// GENERATED - DO NOT EDIT MANUALLY

namespace Broiler.Media.Image;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=F8B2B4
// Hairs-Human:        PENDING
public sealed class ImageDecodeOptions(MediaLimits? limits = null, bool preserveAnimation = true)
{
    public MediaLimits Limits { get; } = limits ?? MediaLimits.Default;

    public bool PreserveAnimation { get; } = preserveAnimation;
}

