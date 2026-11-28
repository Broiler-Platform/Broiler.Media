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

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=3804C7
// Hairs-Human:        PENDING
internal static class RiffChunkLayout
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=5F017C
    // Hairs-Human:        PENDING
    public static bool TryGetNext(long payloadOffset, long size, long payloadBoundary, long paddingBoundary, out long next)
    {
        next = 0;
        if (size < 0 || payloadOffset < 0 || payloadOffset > payloadBoundary || size > payloadBoundary - payloadOffset)
            return false;
        long end = payloadOffset + size;
        long padding = size & 1;
        if (end > paddingBoundary || padding > paddingBoundary - end)
            return false;
        next = end + padding;
        return true;
    }
}
