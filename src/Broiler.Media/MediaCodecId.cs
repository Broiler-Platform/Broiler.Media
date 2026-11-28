// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   3
// Annotated:        3/3
// Exempt:           1
// Human-reviewed:   0/3
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       3
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=DF8117
// Hairs-Human:        PENDING
public readonly record struct MediaCodecId
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=1758FF
    // Hairs-Human:        PENDING
    public MediaCodecId(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            throw new ArgumentException("A media codec id cannot be empty.", nameof(value));

        Value = value;
    }

    public string Value { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=3; Fingerprint=A2ADC2
    // Hairs-Human:        PENDING
    public override string ToString() => Value;
}

