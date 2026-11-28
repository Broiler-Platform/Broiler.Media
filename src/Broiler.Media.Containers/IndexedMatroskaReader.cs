// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   10
// Annotated:        10/10
// Exempt:           6
// Human-reviewed:   0/10
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  6/10 max
// Unverified:       10
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Broiler.Media.Containers.MatroskaMetadata;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=F58420
// Hairs-Human:        PENDING
internal sealed class IndexedMatroskaReader(Stream stream, long origin, IReadOnlyList<DemuxTrack> descriptors,
    List<MatroskaPacket> packets, Dictionary<uint, IndexedMatroskaReader.TrackIndex> tracks, bool canSeek)
    : ISeekableDemuxReader
{
    private Dictionary<uint, int>? _seekStarts;
    private int _cursor;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=8BDDEB
    // Hairs-Human:        PENDING
    public IReadOnlyList<DemuxTrack> Tracks => descriptors;
    public bool CanSeek => canSeek;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=8; CL=4; Fingerprint=47ABE5
    // Hairs-Human:        PENDING
    internal static async ValueTask<IndexedMatroskaReader> OpenAsync(Stream stream, long origin,
        MatroskaDemuxReader scanner, DemuxLimits limits, CancellationToken ct)
    {
        var packets = new List<MatroskaPacket>();
        var tracks = scanner.TrackMap.ToDictionary(pair => pair.Key, pair => new TrackIndex(pair.Value));
        while (await scanner.ReadPacketIndexAsync(ct).ConfigureAwait(false) is { } packet)
        {
            if (packets.Count >= limits.MaxIndexEntries - scanner.CueEntries.Count)
                throw Limit("Matroska packet and cue index limit exceeded.", packet.Offset);
            tracks[packet.Track].Packets.Add(packets.Count);
            packets.Add(packet);
        }
        if (scanner.CueEntries.Count > limits.MaxIndexEntries - packets.Count)
            throw Limit("Matroska packet and cue index limit exceeded.", 0);

        IndexCues(scanner.CueEntries, scanner.TimestampScale, packets, tracks, ct);
        bool seekable = scanner.CueEntries.Count != 0 && tracks.Values.All(track =>
            track.Packets.Count == 0 || track.Track.Descriptor.Kind == MediaKind.Audio || track.Cues.Count != 0);
        return new IndexedMatroskaReader(stream, origin, scanner.Tracks, packets, tracks, seekable);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=6; CS=8; CL=4; Fingerprint=99A693
    // Hairs-Falsified-If: malformed or truncated input to ReadPacketAsync(CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public async ValueTask<DemuxPacket?> ReadPacketAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        while (_cursor < packets.Count)
        {
            MatroskaPacket packet = packets[_cursor];
            if (_seekStarts is not null && _cursor < _seekStarts[packet.Track])
            {
                _cursor++;
                continue;
            }
            stream.Position = origin + packet.Offset;
            var bytes = new byte[packet.Size];
            int count = await stream.ReadAtLeastAsync(bytes, bytes.Length, throwOnEndOfStream: false, cancellationToken)
                .ConfigureAwait(false);
            if (count != bytes.Length)
                throw Invalid("Truncated Matroska packet.", packet.Offset + count);
            _cursor++;
            return packet.ToPacket(tracks[packet.Track].Track, bytes);
        }
        return null;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=1159A1
    // Hairs-Human:        PENDING
    public IReadOnlyList<DemuxSeekPoint> Seek(DemuxTrackId referenceTrack, long presentationTimestamp,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!CanSeek)
            throw Unsupported("Matroska has no usable cue index.", 0);
        if (referenceTrack.LinkIndex != 0 || !tracks.ContainsKey(referenceTrack.NativeId))
            throw new ArgumentException("Unknown Matroska reference track.", nameof(referenceTrack));

        var starts = new Dictionary<uint, int>(tracks.Count);
        var points = new List<DemuxSeekPoint>(tracks.Count);
        int first = packets.Count;
        bool audioOnly = descriptors.All(track => track.Kind == MediaKind.Audio);
        foreach (DemuxTrack descriptor in descriptors)
        {
            uint id = descriptor.Id.NativeId;
            TrackIndex track = tracks[id];
            if (track.Packets.Count == 0)
                continue;
            bool audio = descriptor.Kind == MediaKind.Audio;
            Int128 preroll = (Int128)presentationTimestamp - track.Track.SeekPreroll;
            long anchor = audio ? (long)Int128.Max(preroll, long.MinValue) : presentationTimestamp;
            List<int> choices = !audio || (audioOnly && track.Cues.Count != 0) ? track.Cues : track.Packets;
            int start = FindStart(choices, anchor, cancellationToken);
            long? presentable = null;
            foreach (int index in track.Packets)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (index >= start && packets[index].Pts is long pts && pts >= presentationTimestamp &&
                    (presentable is null || pts < presentable))
                    presentable = pts;
            }
            first = Math.Min(first, start);
            starts.Add(id, start);
            points.Add(new DemuxSeekPoint(descriptor.Id, audio ? packets[start].Pts : null, presentationTimestamp, presentable));
        }
        _seekStarts = starts;
        _cursor = first;
        return points.AsReadOnly();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=569229
    // Hairs-Human:        PENDING
    private int FindStart(List<int> choices, long target, CancellationToken ct)
    {
        int earliest = choices[0], before = -1;
        long firstTime = long.MaxValue, lastTime = long.MinValue;
        foreach (int index in choices)
        {
            ct.ThrowIfCancellationRequested();
            if (packets[index].Pts is not long time)
                continue;
            if (time < firstTime)
            {
                earliest = index;
                firstTime = time;
            }
            if (time <= target && (before < 0 || time > lastTime))
            {
                before = index;
                lastTime = time;
            }
        }
        return before < 0 ? earliest : before;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=3EAD8F
    // Hairs-Human:        PENDING
    private static void IndexCues(List<MatroskaCue> cues, long scale, List<MatroskaPacket> packets,
        Dictionary<uint, TrackIndex> tracks, CancellationToken ct)
    {
        var positions = new Dictionary<CueKey, int>();
        foreach (MatroskaCue cue in cues)
        {
            ct.ThrowIfCancellationRequested();
            if (!tracks.ContainsKey(cue.Track))
                throw Invalid("Matroska cue references an unknown track.", cue.Cluster);
            positions.TryAdd(CueKey.From(cue, scale), -1);
        }
        long previousCluster = -1;
        ulong previousBlock = 0;
        for (int i = 0; i < packets.Count; i++)
        {
            ct.ThrowIfCancellationRequested();
            MatroskaPacket packet = packets[i];
            if (packet.Cluster == previousCluster && packet.BlockNumber == previousBlock)
                continue;
            previousCluster = packet.Cluster;
            previousBlock = packet.BlockNumber;
            if (!packet.Sync)
                continue;
            var key = new CueKey(packet.Cluster, packet.Track, packet.CueTime, null, null);
            Match(key, i);
            Match(key with { Relative = packet.BlockRelative }, i);
            Match(key with { BlockNumber = packet.BlockNumber }, i);
            Match(key with { Relative = packet.BlockRelative, BlockNumber = packet.BlockNumber }, i);
        }
        foreach (MatroskaCue cue in cues)
        {
            ct.ThrowIfCancellationRequested();
            int start = positions[CueKey.From(cue, scale)];
            if (start < 0)
                throw Invalid("Matroska cue does not point to a matching sync block.", cue.Cluster);
            tracks[cue.Track].Cues.Add(start);
        }

        void Match(CueKey key, int index)
        {
            if (positions.TryGetValue(key, out int existing) && existing < 0)
                positions[key] = index;
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=CAF990
    // Hairs-Human:        PENDING
    private readonly record struct CueKey(long Cluster, uint Track, long Time, long? Relative, ulong? BlockNumber)
    {
        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=C11B9E
        // Hairs-Human:        PENDING
        public static CueKey From(MatroskaCue cue, long scale) =>
            new(cue.Cluster, cue.Track, ScaleTicks(cue.Time, scale, 1, cue.Cluster), cue.Relative, cue.BlockNumber);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=8; CL=4; Fingerprint=982F77
    // Hairs-Human:        PENDING
    internal sealed class TrackIndex(MatroskaTrack track)
    {
        public MatroskaTrack Track { get; } = track;
        public List<int> Packets { get; } = [];
        public List<int> Cues { get; } = [];
    }
}
