using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

/// <summary>Writes elementary stream packets into a media container.</summary>
/// <remarks>
/// Callers own the output stream (unless <see cref="MuxOptions.LeaveOpen"/> is false) and
/// serialize operations on the writer. Call <see cref="CompleteAsync"/> to finalize the
/// container before disposing.
/// </remarks>
public interface IMuxWriter : IAsyncDisposable
{
    /// <summary>The tracks configured for the output container.</summary>
    IReadOnlyList<MuxTrackDefinition> Tracks { get; }

    /// <summary>Writes one encoded packet to the container.</summary>
    ValueTask WritePacketAsync(DemuxPacket packet, CancellationToken cancellationToken = default);

    /// <summary>Finalizes pending clusters, seek indexes, and container sizes.</summary>
    ValueTask CompleteAsync(CancellationToken cancellationToken = default);
}

/// <summary>Track configuration used to initialize a container writer.</summary>
public sealed record MuxTrackDefinition
{
    public MuxTrackDefinition(DemuxTrackId id, MediaKind kind, string codecId, DemuxTimeBase timeBase,
        ReadOnlyMemory<byte> codecConfiguration = default, long codecDelayNanoseconds = 0,
        long seekPreRollNanoseconds = 0, long defaultDurationNanoseconds = 0,
        int? pixelWidth = null, int? pixelHeight = null, int? sampleRate = null, int? channels = null)
    {
        if (id.NativeId == 0)
            throw new ArgumentOutOfRangeException(nameof(id), "Track native ID must be positive.");
        ArgumentException.ThrowIfNullOrWhiteSpace(codecId);
        ArgumentOutOfRangeException.ThrowIfNegative(codecDelayNanoseconds);
        ArgumentOutOfRangeException.ThrowIfNegative(seekPreRollNanoseconds);
        ArgumentOutOfRangeException.ThrowIfNegative(defaultDurationNanoseconds);
        if (pixelWidth <= 0)
            throw new ArgumentOutOfRangeException(nameof(pixelWidth));
        if (pixelHeight <= 0)
            throw new ArgumentOutOfRangeException(nameof(pixelHeight));
        if (sampleRate <= 0)
            throw new ArgumentOutOfRangeException(nameof(sampleRate));
        if (channels <= 0)
            throw new ArgumentOutOfRangeException(nameof(channels));

        Id = id;
        Kind = kind;
        CodecId = codecId;
        TimeBase = timeBase;
        CodecConfiguration = codecConfiguration;
        CodecDelayNanoseconds = codecDelayNanoseconds;
        SeekPreRollNanoseconds = seekPreRollNanoseconds;
        DefaultDurationNanoseconds = defaultDurationNanoseconds;
        PixelWidth = pixelWidth;
        PixelHeight = pixelHeight;
        SampleRate = sampleRate;
        Channels = channels;
    }

    public DemuxTrackId Id { get; }
    public MediaKind Kind { get; }
    public string CodecId { get; }
    public DemuxTimeBase TimeBase { get; }
    public ReadOnlyMemory<byte> CodecConfiguration { get; }
    public long CodecDelayNanoseconds { get; }
    public long SeekPreRollNanoseconds { get; }
    public long DefaultDurationNanoseconds { get; }
    public int? PixelWidth { get; }
    public int? PixelHeight { get; }
    public int? SampleRate { get; }
    public int? Channels { get; }

    /// <summary>Creates a mux track definition from a demuxed track, inferring Opus pre-skip delay when present.</summary>
    public static MuxTrackDefinition FromDemuxTrack(DemuxTrack track, long? codecDelayNanoseconds = null,
        long? seekPreRollNanoseconds = null, long defaultDurationNanoseconds = 0)
    {
        ArgumentNullException.ThrowIfNull(track);
        long delay = codecDelayNanoseconds ?? (string.Equals(track.CodecId, "opus", StringComparison.OrdinalIgnoreCase) &&
            track.CodecConfiguration.Length >= 12
            ? System.Buffers.Binary.BinaryPrimitives.ReadUInt16LittleEndian(track.CodecConfiguration.Span.Slice(10, 2)) *
              1_000_000_000L / 48_000
            : 0);
        long preroll = seekPreRollNanoseconds ?? (string.Equals(track.CodecId, "opus", StringComparison.OrdinalIgnoreCase)
            ? 80_000_000L
            : 0);

        return new MuxTrackDefinition(track.Id, track.Kind, track.CodecId, track.TimeBase, track.CodecConfiguration,
            delay, preroll, defaultDurationNanoseconds);
    }
}

/// <summary>Configuration for container writers.</summary>
public sealed class MuxOptions
{
    public static MuxOptions Default { get; } = new();

    public MuxOptions(MediaContainerFormat format = MediaContainerFormat.Matroska, bool leaveOpen = true,
        long timestampScaleNanoseconds = 1_000_000, long maxClusterDurationNanoseconds = 5_000_000_000,
        int maxClusterBytes = 4 * 1024 * 1024, bool writeCuesOnSeekableStream = true, DemuxLimits? limits = null)
    {
        if (format is not (MediaContainerFormat.Matroska or MediaContainerFormat.WebM))
            throw new ArgumentException($"Container format '{format}' is not supported for muxing.", nameof(format));
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(timestampScaleNanoseconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxClusterDurationNanoseconds);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(maxClusterBytes);

        Format = format;
        LeaveOpen = leaveOpen;
        TimestampScaleNanoseconds = timestampScaleNanoseconds;
        MaxClusterDurationNanoseconds = maxClusterDurationNanoseconds;
        MaxClusterBytes = maxClusterBytes;
        WriteCuesOnSeekableStream = writeCuesOnSeekableStream;
        Limits = limits ?? DemuxLimits.Default;
    }

    public MediaContainerFormat Format { get; }
    public bool LeaveOpen { get; }
    public long TimestampScaleNanoseconds { get; }
    public long MaxClusterDurationNanoseconds { get; }
    public int MaxClusterBytes { get; }
    public bool WriteCuesOnSeekableStream { get; }
    public DemuxLimits Limits { get; }
}
