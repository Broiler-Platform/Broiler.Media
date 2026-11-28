// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           4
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

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=AB43B2
// Hairs-Human:        PENDING
public sealed class MediaError
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=2; Fingerprint=8F647D
    // Hairs-Human:        PENDING
    public MediaError(MediaErrorCode code, string message, MediaCodecId? codecId = null, long? byteOffset = null)
    {
        if (string.IsNullOrWhiteSpace(message))
            throw new ArgumentException("A media error needs a message.", nameof(message));
        
        if (byteOffset < 0)
            throw new ArgumentOutOfRangeException(nameof(byteOffset));

        Code = code;
        Message = message;
        CodecId = codecId;
        ByteOffset = byteOffset;
    }

    public MediaErrorCode Code { get; }

    public string Message { get; }

    public MediaCodecId? CodecId { get; }

    public long? ByteOffset { get; }
}

