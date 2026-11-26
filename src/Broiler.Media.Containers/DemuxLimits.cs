using System;

namespace Broiler.Media.Containers;

/// <summary>Resource budgets applied during container demuxing in addition to <see cref="MediaLimits.MaxEncodedBytes"/>.</summary>
public sealed class DemuxLimits
{
    public static DemuxLimits Default { get; } = new();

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
