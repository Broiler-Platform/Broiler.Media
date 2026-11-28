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
// Security risk:    High
// Criteria:         2/2
// Resource impact:  6/10 max
// Unverified:       10
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=3CE0F6
// Hairs-Human:        PENDING
internal sealed partial class Mp4DemuxReader : ISeekableDemuxReader
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=C979DD
    // Hairs-Human:        PENDING
    internal static readonly FourCc Movie = FourCc.FromBytes("moov"u8);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=A5C2B8
    // Hairs-Human:        PENDING
    internal static readonly FourCc MediaData = FourCc.FromBytes("mdat"u8);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=3C4E4A
    // Hairs-Human:        PENDING
    internal static readonly FourCc Fragment = FourCc.FromBytes("moof"u8);
    private readonly Stream _stream;
    private readonly long _origin;
    private readonly PriorityQueue<TrackCursor, (long Offset, int Order)> _ready = new();

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=954E1C
    // Hairs-Human:        PENDING
    private Mp4DemuxReader(Stream stream, long origin, List<Mp4Track> tracks, Mp4SampleTables parser,
        CancellationToken cancellationToken)
    {
        _stream = stream;
        _origin = origin;
        var descriptors = new DemuxTrack[tracks.Count];
        for (int i = 0; i < tracks.Count; i++)
        {
            Mp4Track track = tracks[i];
            descriptors[i] = track.Descriptor;
            if (track.Samples.Length != 0)
                _ready.Enqueue(new TrackCursor(track, i, 0), (track.Samples[0].Offset, i));
        }

        Tracks = Array.AsReadOnly(descriptors);
        _seekIndex = BuildSeekIndex(tracks, parser, cancellationToken);
    }

    public IReadOnlyList<DemuxTrack> Tracks { get; }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=EABB08
    // Hairs-Human:        PENDING
    public static async ValueTask<IDemuxReader> OpenAsync(Stream stream, MediaLimits? mediaLimits = null,
        DemuxLimits? demuxLimits = null, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        cancellationToken.ThrowIfCancellationRequested();
        DemuxLimits limits = demuxLimits ?? DemuxLimits.Default;
        var reader = new IsoBmffReader(stream, mediaLimits);
        if (!stream.CanSeek)
            return await StreamingMp4DemuxReader.OpenAsync(reader, limits, cancellationToken).ConfigureAwait(false);

        long origin = stream.Position;
        var extents = new List<Mp4Extent>();
        var parser = new Mp4SampleTables(limits, extents, cancellationToken);
        Mp4Box? movie = null;
        Mp4Initialization? initialization = null;
        var samples = new Dictionary<uint, List<Mp4Sample>>();
        var shifts = new Dictionary<uint, long>();
        var nextDecodeTimes = new Dictionary<uint, long>();
        while (await reader.ReadBoxAsync(cancellationToken).ConfigureAwait(false) is { } box)
        {
            parser.CountEntries(1);
            if (box.Type == MediaData)
                extents.Add(new Mp4Extent(box.PayloadOffset, box.PayloadOffset + box.PayloadLength!.Value));
            else if (box.Type == Movie)
            {
                if (movie is not null || initialization is not null)
                    throw ContainerStream.Invalid("Multiple MP4 movie boxes.", box.HeaderOffset);
                movie = await ReadMetadataAsync(reader, box, limits, cancellationToken).ConfigureAwait(false);
            }
            else if (box.Type == Fragment)
            {
                if (initialization is null)
                {
                    if (movie is not { } init)
                        throw ContainerStream.Invalid("MP4 fragment precedes its initialization.", box.HeaderOffset);
                    initialization = parser.Parse(init);
                    movie = null;
                    foreach (Mp4Track track in initialization.Tracks)
                    {
                        uint id = track.Descriptor.Id.NativeId;
                        samples.Add(id, []);
                        shifts.Add(id, track.TimelineShift);
                    }
                }
                if (initialization.FragmentDefaults is not { } defaults)
                    throw ContainerStream.Invalid("MP4 fragment has no track defaults.", box.HeaderOffset);

                Mp4Box fragment = await ReadMetadataAsync(reader, box, limits, cancellationToken).ConfigureAwait(false);
                foreach (Mp4FragmentSample sample in parser.ReadFragment(fragment, box.HeaderOffset, defaults, shifts, nextDecodeTimes))
                    samples[sample.TrackId].Add(sample.Sample);
            }
        }

        initialization ??= movie is { } metadata ? parser.Parse(metadata) : throw Unsupported("An MP4 movie box is required.");
        var tracks = initialization.Tracks;
        for (int i = 0; i < tracks.Count && samples.Count != 0; i++)
        {
            Mp4Track track = tracks[i];
            List<Mp4Sample> indexed = samples[track.Descriptor.Id.NativeId];
            foreach (Mp4Sample sample in indexed)
                parser.ValidateFragmentSample(sample);
            tracks[i] = track with { Samples = indexed.ToArray() };
        }
        return new Mp4DemuxReader(stream, origin, tracks, parser, cancellationToken);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=01F867
    // Hairs-Falsified-If: malformed or truncated input to ReadMetadataAsync(IsoBmffReader, IsoBmffBox, DemuxLimits, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    internal static async ValueTask<Mp4Box> ReadMetadataAsync(IsoBmffReader reader, IsoBmffBox box,
        DemuxLimits limits, CancellationToken cancellationToken)
    {
        if (box.PayloadLength is not long length)
            throw Unsupported("MP4 metadata boxes require a finite size.");
        if (length > limits.MaxMetadataBytes)
            throw Mp4SampleTables.Limit("MP4 metadata exceeds the configured byte limit.");
        byte[] bytes = new byte[(int)length];
        await reader.ReadPayloadAsync(bytes, cancellationToken).ConfigureAwait(false);
        return new Mp4Box(box.Type, bytes, box.PayloadOffset, 1);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=E31664
    // Hairs-Falsified-If: malformed or truncated input to ReadPacketAsync(CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public async ValueTask<DemuxPacket?> ReadPacketAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!_ready.TryPeek(out TrackCursor cursor, out _))
            return null;

        Mp4Sample sample = cursor.Track.Samples[cursor.Index];
        _stream.Position = _origin + sample.Offset;
        var bytes = new byte[sample.Size];
        int read = await _stream.ReadAtLeastAsync(bytes, bytes.Length, throwOnEndOfStream: false, cancellationToken)
            .ConfigureAwait(false);
        if (read != bytes.Length)
            throw ContainerStream.Invalid("Truncated MP4 sample.", sample.Offset + read);

        _ready.Dequeue();
        int next = cursor.Index + 1;
        if (next < cursor.Track.Samples.Length)
        {
            _ready.Enqueue(cursor with { Index = next }, (cursor.Track.Samples[next].Offset, cursor.Order));
        }

        return new DemuxPacket(cursor.Track.Descriptor.Id, sample.Dts, sample.Pts, sample.Duration, sample.IsSync, bytes);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=69CA77
    // Hairs-Human:        PENDING
    internal static MediaException Unsupported(string message) =>
        new(new MediaError(MediaErrorCode.UnsupportedFormat, message));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=467A14
    // Hairs-Human:        PENDING
    private readonly record struct TrackCursor(Mp4Track Track, int Order, int Index);
}
