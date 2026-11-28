// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   8
// Annotated:        8/8
// Exempt:           21
// Human-reviewed:   0/8
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       8
//
// GENERATED - DO NOT EDIT MANUALLY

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
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=356CEF
// Hairs-Human:        PENDING
public interface IMuxWriter : IAsyncDisposable
{
    /// <summary>The tracks configured for the output container.</summary>
    IReadOnlyList<MuxTrackDefinition> Tracks { get; }

    /// <summary>Writes one encoded packet to the container.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=AF089A
    // Hairs-Human:        PENDING
    ValueTask WritePacketAsync(DemuxPacket packet, CancellationToken cancellationToken = default);

    /// <summary>Finalizes pending clusters, seek indexes, and container sizes.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=31DBDC
    // Hairs-Human:        PENDING
    ValueTask CompleteAsync(CancellationToken cancellationToken = default);
}

/// <summary>Track configuration used to initialize a container writer.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=21A775
// Hairs-Human:        PENDING
public sealed record MuxTrackDefinition
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=B10807
    // Hairs-Human:        PENDING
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
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=BCD3F1
    // Hairs-Human:        PENDING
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
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=1779A6
// Hairs-Human:        PENDING
public sealed class MuxOptions
{
    public static MuxOptions Default { get; } = new();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=D7DD72
    // Hairs-Human:        PENDING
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
