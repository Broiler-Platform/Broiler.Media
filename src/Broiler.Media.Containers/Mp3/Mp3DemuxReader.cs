using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers.Mp3;

// Seeking is intentionally absent. The Layer III reservoir and decoder history
// must be rebuilt before exposing random access from Xing/VBRI hints.
internal sealed class Mp3DemuxReader(Mp3FrameReader reader, Mp3Frame first, Mp3Frame? metadata) : IDemuxReader
{
    private static readonly DemuxTrackId TrackId = new(1);
    private Mp3Frame? _first = first;
    private long _position;
    public Mp3Frame? MetadataFrame { get; } = metadata;

    public IReadOnlyList<DemuxTrack> Tracks { get; } = Array.AsReadOnly(new[]
    {
        new DemuxTrack(TrackId, MediaKind.Audio, "mp3", new DemuxTimeBase(1, first.Header.SampleRate),
            ReadOnlyMemory<byte>.Empty),
    });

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
