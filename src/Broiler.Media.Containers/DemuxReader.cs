// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   10
// Annotated:        10/10
// Exempt:           4
// Human-reviewed:   0/10
// IP risk:          Low
// Security risk:    Low
// Criteria:         0/0
// Resource impact:  0/10 max
// Unverified:       10
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

/// <summary>Reads elementary stream packets from a supported media container.</summary>
/// <remarks>
/// The caller owns the input stream and serializes reader operations. Cancellation throws
/// <see cref="OperationCanceledException"/>. Truncation and malformed framing use
/// <see cref="MediaErrorCode.InvalidData"/>, unsupported input uses
/// <see cref="MediaErrorCode.UnsupportedFormat"/>, and exhausted budgets use
/// <see cref="MediaErrorCode.LimitExceeded"/>. After cancellation or failure, reopen
/// with fresh input to retry. Repeated reads at clean EOF return null.
/// </remarks>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=793D42
// Hairs-Human:        PENDING
public interface IDemuxReader
{
    /// <summary>A snapshot of the discovered tracks. A track is visible before its first packet is returned.</summary>
    IReadOnlyList<DemuxTrack> Tracks { get; }

    /// <summary>Reads the next encoded packet in reader order, or returns null at clean EOF.</summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=B2E908
    // Hairs-Human:        PENDING
    ValueTask<DemuxPacket?> ReadPacketAsync(CancellationToken cancellationToken = default);
}

/// <summary>An optional packet-reader capability for repositioning to a presentation timestamp.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=1C4CDB
// Hairs-Human:        PENDING
public interface ISeekableDemuxReader : IDemuxReader
{
    bool CanSeek { get; }

    /// <summary>
    /// Resets packet delivery around the requested time in the reference track's time base.
    /// The caller resets its decoders and discards output before the returned per-track thresholds.
    /// </summary>
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=C18CBC
    // Hairs-Human:        PENDING
    IReadOnlyList<DemuxSeekPoint> Seek(DemuxTrackId referenceTrack, long presentationTimestamp,
        CancellationToken cancellationToken = default);
}

/// <summary>
/// Seek positions in one track's time base. Decode starts at the returned DTS,
/// which may include preroll, or is null when the container provides no DTS.
/// First presentable is the first reachable packet PTS at
/// or after the threshold, or null when the track has no such packet.
/// </summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=6A1EF6
// Hairs-Human:        PENDING
public readonly record struct DemuxSeekPoint(DemuxTrackId TrackId, long? DecodeStart, long DiscardBefore,
    long? FirstPresentable);

/// <summary>A container-native track ID or Ogg stream serial scoped to a zero-based logical link.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=E99EB1
// Hairs-Human:        PENDING
public readonly record struct DemuxTrackId(uint NativeId, int LinkIndex = 0);

/// <summary>Seconds per timestamp tick expressed as a positive fraction.</summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=DE7ACA
// Hairs-Human:        PENDING
public readonly record struct DemuxTimeBase
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=91F81F
    // Hairs-Human:        PENDING
    public DemuxTimeBase(long numerator, long denominator)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(numerator);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(denominator);
        Numerator = numerator;
        Denominator = denominator;
    }

    public long Numerator { get; }
    public long Denominator { get; }
}

/// <summary>
/// Track metadata with a stable codec identifier and format-specific configuration in header order.
/// AVC uses the avcC record, AAC uses AudioSpecificConfig, Opus uses OpusHead,
/// Vorbis uses Xiph lacing for the identification, comment, and setup headers,
/// FLAC uses the 34-byte STREAMINFO block, and PCM WAVE uses the 16-byte fmt chunk.
/// An empty configuration means no out-of-band bytes are needed. Configuration bytes
/// remain valid after subsequent reads.
/// </summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=42CE7D
// Hairs-Human:        PENDING
public sealed record DemuxTrack(DemuxTrackId Id, MediaKind Kind, string CodecId, DemuxTimeBase TimeBase,
    ReadOnlyMemory<byte> CodecConfiguration);

/// <summary>
/// An encoded packet. Timestamps and duration use the track time base. Negative timestamps are valid,
/// duration is nonnegative, and null denotes unknown timing or sync status. Payload bytes remain valid
/// after subsequent reads and do not alias the reader's reusable scratch space.
/// </summary>
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=D5E42F
// Hairs-Human:        PENDING
public sealed record DemuxPacket(DemuxTrackId TrackId, long? DecodeTimestamp, long? PresentationTimestamp,
    long? Duration, bool? IsSync, ReadOnlyMemory<byte> Payload);
