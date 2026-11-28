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

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=CC64E9
// Hairs-Human:        PENDING
public class MediaException : Exception
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=8DCD0D
    // Hairs-Human:        PENDING
    public MediaException(MediaError error)
        : base(error?.Message) => Error = error ?? throw new ArgumentNullException(nameof(error));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=F11188
    // Hairs-Human:        PENDING
    public MediaException(MediaError error, Exception innerException)
        : base(error?.Message, innerException) => Error = error ?? throw new ArgumentNullException(nameof(error));

    public MediaError Error { get; }
}

