// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   2
// Annotated:        2/2
// Exempt:           6
// Human-reviewed:   0/2
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       2
//
// GENERATED - DO NOT EDIT MANUALLY

using System;

namespace Broiler.Media.Containers;

/// <summary>Resource budgets applied during container demuxing in addition to <see cref="MediaLimits.MaxEncodedBytes"/>.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=9CDE7B
// Hairs-Human:        PENDING
public sealed class DemuxLimits
{
    public static DemuxLimits Default { get; } = new();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=97C272
    // Hairs-Human:        PENDING
    public DemuxLimits(int maxNestingDepth = 32, int maxMetadataBytes = 8 * 1024 * 1024,
        int maxIndexEntries = 1_000_000, int maxPendingPacketBytes = 16 * 1024 * 1024,
        int maxLogicalStreams = 256)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxNestingDepth);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxMetadataBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxIndexEntries);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxPendingPacketBytes);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxLogicalStreams);
        MaxNestingDepth = maxNestingDepth;
        MaxMetadataBytes = maxMetadataBytes;
        MaxIndexEntries = maxIndexEntries;
        MaxPendingPacketBytes = maxPendingPacketBytes;
        MaxLogicalStreams = maxLogicalStreams;
    }

    public int MaxNestingDepth { get; }
    public int MaxMetadataBytes { get; }
    public int MaxIndexEntries { get; }
    public int MaxPendingPacketBytes { get; }
    public int MaxLogicalStreams { get; }
}
