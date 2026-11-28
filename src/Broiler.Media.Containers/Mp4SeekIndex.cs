// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   11
// Annotated:        11/11
// Exempt:           1
// Human-reviewed:   0/11
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  3/10 max
// Unverified:       11
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Collections.Generic;
using System.Threading;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=09963F
// Hairs-Human:        PENDING
internal sealed partial class Mp4DemuxReader
{
    private readonly SeekTrack[] _seekIndex;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=6D50C2
    // Hairs-Human:        PENDING
    public bool CanSeek => _seekIndex.Length != 0;

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; Fingerprint=443101
    // Hairs-Falsified-If: malformed or truncated input to Seek(DemuxTrackId, long, CancellationToken) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public IReadOnlyList<DemuxSeekPoint> Seek(DemuxTrackId referenceTrack, long presentationTimestamp,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!CanSeek)
            throw Unsupported("MP4 has no usable sample seek index.");
        DemuxTrack? reference = null;
        foreach (DemuxTrack descriptor in Tracks)
        {
            if (descriptor.Id == referenceTrack)
            {
                reference = descriptor;
                break;
            }
        }
        if (reference is null)
            throw new ArgumentException("Unknown MP4 reference track.", nameof(referenceTrack));

        var points = new DemuxSeekPoint[_seekIndex.Length];
        var cursors = new TrackCursor[_seekIndex.Length];
        for (int i = 0; i < _seekIndex.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            SeekTrack entry = _seekIndex[i];
            DemuxTimeBase timeBase = entry.Track.Descriptor.TimeBase;
            long threshold = Rescale(presentationTimestamp, reference.TimeBase, timeBase, ceiling: true);
            long latestStart = Rescale(presentationTimestamp, reference.TimeBase, timeBase, ceiling: false);
            int after = UpperBound(entry.Starts, latestStart);
            int index = entry.Starts[Math.Max(0, after - 1)].SampleIndex;
            // AAC uses one previous packet as preroll, when available.
            if (entry.Track.Descriptor.Kind == MediaKind.Audio && index > 0)
                index--;

            long? firstPresentable = null;
            int first = LowerBound(entry.Presentation, threshold);
            for (int j = first; j < entry.Presentation.Length; j++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                SeekEntry candidate = entry.Presentation[j];
                if (candidate.SampleIndex >= index)
                {
                    firstPresentable = candidate.Timestamp;
                    break;
                }
            }
            points[i] = new DemuxSeekPoint(entry.Track.Descriptor.Id, entry.Track.Samples[index].Dts, threshold,
                firstPresentable);
            cursors[i] = new TrackCursor(entry.Track, entry.Order, index);
        }

        _ready.Clear();
        foreach (TrackCursor cursor in cursors)
            _ready.Enqueue(cursor, (cursor.Track.Samples[cursor.Index].Offset, cursor.Order));

        return Array.AsReadOnly(points);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=3E7A42
    // Hairs-Human:        PENDING
    private static SeekTrack[] BuildSeekIndex(List<Mp4Track> tracks, Mp4SampleTables parser,
        CancellationToken cancellationToken)
    {
        var result = new List<SeekTrack>();
        for (int order = 0; order < tracks.Count; order++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Mp4Track track = tracks[order];
            if (track.Samples.Length == 0)
                continue;

            bool video = track.Descriptor.Kind == MediaKind.Video;
            int startCount = 0;
            if (video)
            {
                foreach (Mp4Sample sample in track.Samples)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (sample.IsSync)
                        startCount++;
                }
                if (startCount == 0)
                    return [];
            }

            parser.CountEntries((uint)track.Samples.Length);
            parser.CountEntries((uint)startCount);
            var presentation = new SeekEntry[track.Samples.Length];
            var starts = video ? new SeekEntry[startCount] : presentation;
            int startIndex = 0;
            for (int i = 0; i < track.Samples.Length; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                Mp4Sample sample = track.Samples[i];
                var entry = new SeekEntry(sample.Pts, i);
                presentation[i] = entry;
                if (video && sample.IsSync)
                    starts[startIndex++] = entry;
            }

            Array.Sort(presentation);
            if (video)
                Array.Sort(starts);
            cancellationToken.ThrowIfCancellationRequested();
            result.Add(new SeekTrack(track, order, presentation, starts));
        }
        return result.ToArray();
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=8AE6B9
    // Hairs-Human:        PENDING
    private static long Rescale(long timestamp, DemuxTimeBase from, DemuxTimeBase to, bool ceiling)
    {
        // MP4 time bases are one tick over a 32-bit time scale.
        Int128 scaled = (Int128)timestamp * to.Denominator;
        Int128 rounded = scaled / from.Denominator;
        Int128 remainder = scaled % from.Denominator;
        if (ceiling && remainder > 0)
            rounded++;
        else if (!ceiling && remainder < 0)
            rounded--;
        return rounded < long.MinValue ? long.MinValue : rounded > long.MaxValue ? long.MaxValue : (long)rounded;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=9046AB
    // Hairs-Human:        PENDING
    private static int UpperBound(SeekEntry[] entries, long timestamp) => Bound(entries, timestamp, includeEqual: true);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=8CC012
    // Hairs-Human:        PENDING
    private static int LowerBound(SeekEntry[] entries, long timestamp) => Bound(entries, timestamp, includeEqual: false);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=8931DF
    // Hairs-Human:        PENDING
    private static int Bound(SeekEntry[] entries, long timestamp, bool includeEqual)
    {
        int low = 0, high = entries.Length;
        while (low < high)
        {
            int middle = low + (high - low) / 2;
            long current = entries[middle].Timestamp;
            if (current < timestamp || (includeEqual && current == timestamp))
                low = middle + 1;
            else
                high = middle;
        }
        return low;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=9A2BF3
    // Hairs-Human:        PENDING
    private sealed record SeekTrack(Mp4Track Track, int Order, SeekEntry[] Presentation, SeekEntry[] Starts);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=33BFFA
    // Hairs-Human:        PENDING
    private readonly record struct SeekEntry(long Timestamp, int SampleIndex) : IComparable<SeekEntry>
    {
        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=902A76
        // Hairs-Human:        PENDING
        public int CompareTo(SeekEntry other)
        {
            int order = Timestamp.CompareTo(other.Timestamp);
            return order != 0 ? order : SampleIndex.CompareTo(other.SampleIndex);
        }
    }
}
