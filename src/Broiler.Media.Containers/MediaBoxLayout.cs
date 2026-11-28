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

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=B72B98
// Hairs-Human:        PENDING
internal static class MediaBoxLayout
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=00480A
    // Hairs-Human:        PENDING
    public static bool TryResolve(ulong size, bool extendsToEnd, int headerLength, long? available, out long? length)
    {
        length = extendsToEnd ? available : size <= long.MaxValue ? (long)size : null;
        return length is long known
            ? known >= headerLength && (available is null || known <= available)
            : extendsToEnd;
    }
}
