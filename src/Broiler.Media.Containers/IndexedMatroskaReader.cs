using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using static Broiler.Media.Containers.MatroskaMetadata;

namespace Broiler.Media.Containers;

internal sealed class IndexedMatroskaReader(Stream stream, long origin, IReadOnlyList<DemuxTrack> descriptors,
    List<MatroskaPacket> packets, Dictionary<uint, IndexedMatroskaReader.TrackIndex> tracks, bool canSeek)
    : ISeekableDemuxReader
{
    private Dictionary<uint, int>? _seekStarts;
    private int _cursor;

    public IReadOnlyList<DemuxTrack> Tracks => descriptors;
    public bool CanSeek => canSeek;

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

    private readonly record struct CueKey(long Cluster, uint Track, long Time, long? Relative, ulong? BlockNumber)
    {
        public static CueKey From(MatroskaCue cue, long scale) =>
            new(cue.Cluster, cue.Track, ScaleTicks(cue.Time, scale, 1, cue.Cluster), cue.Relative, cue.BlockNumber);
    }

    internal sealed class TrackIndex(MatroskaTrack track)
    {
        public MatroskaTrack Track { get; } = track;
        public List<int> Packets { get; } = [];
        public List<int> Cues { get; } = [];
    }
}
