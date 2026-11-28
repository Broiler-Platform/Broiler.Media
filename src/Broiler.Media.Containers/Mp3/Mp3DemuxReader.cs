// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   4
// Annotated:        4/4
// Exempt:           4
// Human-reviewed:   0/4
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       4
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers.Mp3;

// Seeking is intentionally absent. The Layer III reservoir and decoder history
// must be rebuilt before exposing random access from Xing/VBRI hints.
// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=BBF0F7
// Hairs-Human:        PENDING
internal sealed class Mp3DemuxReader(Mp3FrameReader reader, Mp3Frame first, Mp3Frame? metadata) : IDemuxReader
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=47F163
    // Hairs-Human:        PENDING
    private static readonly DemuxTrackId TrackId = new(1);
    private Mp3Frame? _first = first;
    private long _position;
    public Mp3Frame? MetadataFrame { get; } = metadata;

    public IReadOnlyList<DemuxTrack> Tracks { get; } = Array.AsReadOnly(new[]
    {
        new DemuxTrack(TrackId, MediaKind.Audio, "mp3", new DemuxTimeBase(1, first.Header.SampleRate),
            ReadOnlyMemory<byte>.Empty),
    });

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=61DA1C
    // Hairs-Human:        PENDING
    public static async ValueTask<Mp3DemuxReader> OpenAsync(Stream stream, MediaLimits? limits = null,
        CancellationToken cancellationToken = default)
    {
        var reader = new Mp3FrameReader(stream, limits);
        Mp3Frame first = await reader.ReadFrameAsync(cancellationToken).ConfigureAwait(false) ??
            throw ContainerStream.Invalid("Missing MP3 frame.", 0);
        if (!Mp3Metadata.Read(first).IsTagFrame)
            return new Mp3DemuxReader(reader, first, null);
        Mp3Frame audio = await reader.ReadFrameAsync(cancellationToken).ConfigureAwait(false) ??
            throw ContainerStream.Invalid("MP3 metadata is missing its audio frames.", first.Offset);
        return new Mp3DemuxReader(reader, audio, first);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=97E9F3
    // Hairs-Human:        PENDING
    public async ValueTask<DemuxPacket?> ReadPacketAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Mp3Frame? frame = _first ?? await reader.ReadFrameAsync(cancellationToken).ConfigureAwait(false);
        _first = null;
        if (frame is null)
            return null;
        int duration = frame.Header.SamplesPerFrame;
        var packet = new DemuxPacket(TrackId, _position, _position, duration, null, frame.Bytes);
        _position += duration;
        return packet;
    }
}
