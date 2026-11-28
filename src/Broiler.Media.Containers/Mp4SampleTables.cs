// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   40
// Annotated:        40/40
// Exempt:           5
// Human-reviewed:   0/40
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  3/10 max
// Unverified:       40
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Threading;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=987B4C
// Hairs-Human:        PENDING
internal readonly record struct Mp4Extent(long Start, long End);
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=0BA114
// Hairs-Human:        PENDING
internal readonly record struct Mp4Sample(long Offset, int Size, long Dts, long Pts, long Duration, bool IsSync);
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=3573D3
// Hairs-Human:        PENDING
internal sealed record Mp4Track(DemuxTrack Descriptor, Mp4Sample[] Samples, long TimelineShift = 0);
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=621FCC
// Hairs-Human:        PENDING
internal readonly record struct Mp4Box(FourCc Type, ReadOnlyMemory<byte> Data, long Offset, int Depth);

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=D7110C
// Hairs-Human:        PENDING
internal sealed partial class Mp4SampleTables(DemuxLimits limits, List<Mp4Extent> extents, CancellationToken cancellationToken)
{
    private int _entries;
    public DemuxLimits Limits => limits;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=F24070
    // Hairs-Human:        PENDING
    public void CountEntries(uint count)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (count > limits.MaxIndexEntries - _entries)
            throw Limit("MP4 index entry limit exceeded.");
        _entries += (int)count;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=F5243B
    // Hairs-Human:        PENDING
    public Mp4Initialization Parse(Mp4Box movie)
    {
        List<Mp4Box> children = Children(movie);
        Mp4Box? extends = Find(children, "mvex"u8);
        long movieScale = TimeScale(Require(children, "mvhd"u8, movie));
        var tracks = new List<Mp4Track>();
        var ids = new HashSet<uint>();
        foreach (Mp4Box child in children)
        {
            if (child.Type != FourCc.FromBytes("trak"u8))
                continue;

            Mp4Track track = ReadTrack(child, movieScale, extends is not null);
            if (!ids.Add(track.Descriptor.Id.NativeId))
                throw Invalid(child, "Duplicate MP4 track ID.");
            tracks.Add(track);
        }

        if (tracks.Count == 0)
            throw Mp4DemuxReader.Unsupported("The MP4 contains no supported tracks.");

        var defaults = extends is { } fragmentDefaults ? ReadFragmentDefaults(fragmentDefaults, ids) : null;
        return new Mp4Initialization(tracks, defaults);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=C4FFC6
    // Hairs-Human:        PENDING
    private Mp4Track ReadTrack(Mp4Box track, long movieScale, bool fragmented)
    {
        List<Mp4Box> children = Children(track);
        Mp4Box tkhd = Require(children, "tkhd"u8, track);
        uint id = U32(tkhd, Version(tkhd, 1) == 0 ? 12 : 20);
        if (id == 0)
            throw Invalid(tkhd, "Invalid zero MP4 track ID.");

        Mp4Box media = Require(children, "mdia"u8, track);
        List<Mp4Box> mediaChildren = Children(media);
        long scale = TimeScale(Require(mediaChildren, "mdhd"u8, media));
        Mp4Box handler = Require(mediaChildren, "hdlr"u8, media);
        Version(handler, 0);
        uint kind = U32(handler, 8);
        MediaKind mediaKind = kind switch
        {
            0x76696465 => MediaKind.Video, // vide
            0x736f756e => MediaKind.Audio, // soun
            _ => throw Mp4DemuxReader.Unsupported("MP4 track handler is unsupported."),
        };

        Mp4Box info = Require(mediaChildren, "minf"u8, media);
        List<Mp4Box> infoChildren = Children(info);
        ValidateDataReference(Require(infoChildren, "dinf"u8, info));
        Mp4Box table = Require(infoChildren, "stbl"u8, info);
        List<Mp4Box> boxes = Children(table);
        DemuxTrack descriptor = ReadDescription(Require(boxes, "stsd"u8, table), id, mediaKind, scale);
        Mp4Edit timeline = Find(children, "edts"u8) is { } edit ? ReadEdit(edit, movieScale, scale) : default;
        // Fragmented initialization carries descriptions, while samples are supplied by moof.
        if (fragmented)
        {
            Mp4Box sizes = Find(boxes, "stsz"u8) ?? Require(boxes, "stz2"u8, table);
            if (U32(sizes, 8) != 0)
                throw Mp4DemuxReader.Unsupported("MP4 initialization with ordinary samples and fragments is unsupported.");
            return new Mp4Track(descriptor, [], timeline.Shift);
        }
        var samples = ReadSamples(table, boxes, timeline);
        return new Mp4Track(descriptor, samples);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=6D2E14
    // Hairs-Human:        PENDING
    private void ValidateDataReference(Mp4Box info)
    {
        Mp4Box references = Require(Children(info), "dref"u8, info);
        Version(references, 0);
        List<Mp4Box> entries = Children(references, 8);
        if (entries.Count == 0 || entries.Count != U32(references, 4))
            throw Invalid(references, "Invalid MP4 data-reference count.");

        Mp4Box first = entries[0];
        if (first.Type != FourCc.FromBytes("url "u8) || U32(first, 0) != 1)
            throw Mp4DemuxReader.Unsupported("External MP4 data references are unsupported.");
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=D72A33
    // Hairs-Human:        PENDING
    private DemuxTrack ReadDescription(Mp4Box box, uint id, MediaKind kind, long scale)
    {
        Version(box, 0);
        uint count = U32(box, 4);
        if (count != 1)
            throw Mp4DemuxReader.Unsupported("MP4 requires exactly one sample description per track.");

        List<Mp4Box> entries = Children(box, 8);
        if (entries.Count != 1)
            throw Invalid(box, "Invalid MP4 sample description count.");
        Mp4Box entry = entries[0];
        if (U16(entry, 6) != 1)
            throw Mp4DemuxReader.Unsupported("External MP4 data references are unsupported.");

        string codec;
        ReadOnlyMemory<byte> config;
        if (kind == MediaKind.Video && (entry.Type == FourCc.FromBytes("avc1"u8) ||
                                        entry.Type == FourCc.FromBytes("avc3"u8)))
        {
            codec = "h264";
            config = Require(Children(entry, 78), "avcC"u8, entry).Data;
        }
        else if (kind == MediaKind.Audio && entry.Type == FourCc.FromBytes("mp4a"u8) && U16(entry, 8) == 0)
        {
            codec = "aac";
            config = ReadAacConfig(Require(Children(entry, 28), "esds"u8, entry));
        }
        else
        {
            throw Mp4DemuxReader.Unsupported($"Unsupported MP4 sample entry {entry.Type}.");
        }

        if (config.IsEmpty)
            throw Invalid(entry, "Missing MP4 codec configuration.");

        return new DemuxTrack(new DemuxTrackId(id), kind, codec, new DemuxTimeBase(1, scale), config.ToArray());
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=239027
    // Hairs-Human:        PENDING
    private static ReadOnlyMemory<byte> ReadAacConfig(Mp4Box box)
    {
        Version(box, 0);
        Mp4Box es = Descriptor(box, 4, 3);
        byte flags = (byte)U8(es, 2);
        int decoderOffset = 3 + ((flags & 0x80) != 0 ? 2 : 0);
        if ((flags & 0x40) != 0)
            decoderOffset += 1 + U8(es, decoderOffset);
        if ((flags & 0x20) != 0)
            decoderOffset += 2;

        Mp4Box decoder = Descriptor(es, decoderOffset, 4);
        if (U8(decoder, 0) != 0x40 || (U8(decoder, 1) >> 2) != 5)
            throw Mp4DemuxReader.Unsupported("Unsupported MPEG-4 audio object type.");
        return Descriptor(decoder, 13, 5).Data;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=DACF85
    // Hairs-Human:        PENDING
    private static Mp4Box Descriptor(Mp4Box parent, int offset, int tag)
    {
        if (U8(parent, offset++) != tag)
            throw Invalid(parent, "Unexpected MPEG-4 descriptor tag.");
        int size = 0;
        for (int i = 0; i < 4; i++)
        {
            int next = U8(parent, offset++);
            size = (size << 7) | (next & 127);
            if ((next & 128) == 0)
            {
                RequireBytes(parent, offset, size);
                return new Mp4Box(parent.Type, parent.Data.Slice(offset, size), parent.Offset + offset, parent.Depth);
            }
        }

        throw Invalid(parent, "Invalid MPEG-4 descriptor size.");
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=52425C
    // Hairs-Human:        PENDING
    private Mp4Edit ReadEdit(Mp4Box edit, long movieScale, long trackScale)
    {
        Mp4Box list = Require(Children(edit), "elst"u8, edit);
        int version = Version(list, 1);
        int width = version == 0 ? 12 : 20;
        int count = Entries(list, 4, width);
        if (count == 0)
            return default;
        if (count > 2)
            throw Mp4DemuxReader.Unsupported("MP4 supports a single media edit with an optional leading empty edit.");

        long start = 0;
        int offset = 8;
        if (count == 2)
        {
            if (EditTime(list, offset, version) != -1 || U32(list, offset + width - 4) != 0x10000)
                throw Mp4DemuxReader.Unsupported("Unsupported MP4 leading edit.");
            start = ScaleEditDuration(list, offset, version, movieScale, trackScale);
            offset += width;
        }

        long mediaTime = EditTime(list, offset, version);
        if (mediaTime < 0 || U32(list, offset + width - 4) != 0x10000)
            throw Mp4DemuxReader.Unsupported("Unsupported MP4 media edit or playback rate.");
        long duration = ScaleEditDuration(list, offset, version, movieScale, trackScale);
        long end = Add(start, duration, list);
        // Allow for rounding between the movie and track clocks.
        long tolerance = (trackScale + movieScale - 1) / movieScale;
        return new Mp4Edit(start - mediaTime, Add(end, tolerance, list));
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=87C1EB
    // Hairs-Human:        PENDING
    private static long ScaleEditDuration(Mp4Box box, int offset, int version, long movieScale, long trackScale)
    {
        ulong duration = version == 0 ? U32(box, offset) : U64(box, offset);
        Int128 ticks = (Int128)duration * trackScale / movieScale;
        return ticks <= long.MaxValue ? (long)ticks : throw Invalid(box, "MP4 edit duration overflows the track time base.");
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=B2E101
    // Hairs-Human:        PENDING
    private static long EditTime(Mp4Box box, int offset, int version) =>
        version == 0 ? (int)U32(box, offset + 4) : (long)U64(box, offset + 8);

    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; CS=9; CL=2; Fingerprint=1BFFD8
    // Hairs-Falsified-If: malformed or truncated input to ReadSamples(Mp4Box, List<Mp4Box>, Mp4Edit) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    private Mp4Sample[] ReadSamples(Mp4Box table, List<Mp4Box> boxes, Mp4Edit timeline)
    {
        SampleSizes sizes = ReadSizes(table, boxes);
        int sampleCount = sizes.Count;
        Mp4Box decode = Require(boxes, "stts"u8, table);
        Mp4Box map = Require(boxes, "stsc"u8, table);
        Mp4Box? offsets32 = Find(boxes, "stco"u8);
        Mp4Box? offsets64 = Find(boxes, "co64"u8);
        if (offsets32.HasValue == offsets64.HasValue)
            throw Invalid(table, "MP4 requires exactly one chunk offset table.");

        Mp4Box offsets = offsets32 ?? offsets64!.Value;
        int offsetWidth = offsets32.HasValue ? 4 : 8;
        Version(offsets, 0);
        Version(map, 0);
        Version(decode, 0);
        int chunks = Entries(offsets, 4, offsetWidth);
        int runs = Entries(map, 4, 12);
        if ((chunks == 0) != (runs == 0) || (chunks == 0) != (sampleCount == 0))
            throw Invalid(table, "Inconsistent MP4 chunk and sample counts.");

        var durations = new TimingRun(decode, Entries(decode, 4, 8), signed: false);
        TimingRun composition = default;
        if (Find(boxes, "ctts"u8) is { } ctts)
            composition = new TimingRun(ctts, Entries(ctts, 4, 8), Version(ctts, 1) == 1);

        Mp4Box? sync = Find(boxes, "stss"u8);
        int syncCount = 0;
        if (sync is { } stss)
        {
            Version(stss, 0);
            syncCount = Entries(stss, 4, 4);
        }

        var samples = new Mp4Sample[sampleCount];
        int index = 0, run = 0, syncIndex = 0;
        int chunkEnd = 0;
        uint samplesPerChunk = 0;
        long dts = timeline.Shift;
        for (int chunk = 1; chunk <= chunks; chunk++)
        {
            if (chunk > chunkEnd)
            {
                int entry = 8 + run * 12;
                if (U32(map, entry) != chunk)
                    throw Invalid(map, "MP4 chunk runs are missing or out of order.");
                samplesPerChunk = U32(map, entry + 4);
                if (U32(map, entry + 8) != 1)
                    throw Mp4DemuxReader.Unsupported("MP4 sample description changes are unsupported.");
                run++;
                uint end = run < runs ? U32(map, entry + 12) - 1u : (uint)chunks;
                if (end < chunk || end > chunks || samplesPerChunk == 0)
                    throw Invalid(map, "Invalid MP4 chunk run.");
                chunkEnd = (int)end;
            }

            int field = 8 + (chunk - 1) * offsetWidth;
            ulong encodedOffset = offsetWidth == 4 ? U32(offsets, field) : U64(offsets, field);
            if (encodedOffset > long.MaxValue || samplesPerChunk > sampleCount - index)
                throw Invalid(table, "Invalid MP4 sample offset or count.");
            long position = (long)encodedOffset;
            Mp4Extent extent = FindExtent(position, offsets);
            for (int item = 0; item < samplesPerChunk; item++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                uint size = sizes.At(index);
                if (size > extent.End - position)
                    throw Invalid(offsets, "MP4 sample crosses its mdat payload boundary.");
                if (size > limits.MaxPendingPacketBytes)
                    throw Limit("MP4 sample exceeds the configured packet-byte limit.");
                long duration = durations.Next();
                long delta = composition.Present ? composition.Next() : 0;
                bool key = sync is null;
                if (sync is { } keyBox && syncIndex < syncCount)
                {
                    uint next = U32(keyBox, 8 + syncIndex * 4);
                    if (next <= index || next > sampleCount)
                        throw Invalid(keyBox, "Invalid MP4 sync sample index.");
                    key = next == index + 1;
                    if (key)
                        syncIndex++;
                }

                long pts = Add(dts, delta, table);
                if (timeline.LatestEnd is long cutoff && Add(pts, duration, table) > cutoff)
                    throw Mp4DemuxReader.Unsupported("MP4 edits that cut the end of the presented samples are unsupported.");

                samples[index++] = new Mp4Sample(position, (int)size, dts, pts, duration, key);
                dts = Add(dts, duration, table);
                position += size;
            }
        }

        if (index != sampleCount || run != runs || !durations.Done || (composition.Present && !composition.Done) ||
            syncIndex != syncCount)
            throw Invalid(table, "MP4 sample tables disagree on sample count.");

        return samples;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=282688
    // Hairs-Human:        PENDING
    private SampleSizes ReadSizes(Mp4Box table, List<Mp4Box> boxes)
    {
        Mp4Box? normal = Find(boxes, "stsz"u8);
        Mp4Box? compact = Find(boxes, "stz2"u8);
        if (normal.HasValue == compact.HasValue)
            throw Invalid(table, "MP4 requires exactly one sample size table.");

        if (normal is { } sizes)
        {
            Version(sizes, 0);
            uint fixedSize = U32(sizes, 4);
            return new SampleSizes(sizes, Entries(sizes, 8, fixedSize == 0 ? 4 : 0), fixedSize, 32);
        }

        Mp4Box small = compact!.Value;
        Version(small, 0);
        int width = U8(small, 7);
        uint count = U32(small, 8);
        if (width is not (4 or 8 or 16) || ((long)count * width + 7) / 8 != small.Data.Length - 12)
            throw Invalid(small, "Invalid MP4 compact sample size table.");

        CountEntries(count);
        return new SampleSizes(small, (int)count, 0, width);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=7CE375
    // Hairs-Human:        PENDING
    private Mp4Extent FindExtent(long offset, Mp4Box box)
    {
        int lo = 0, hi = extents.Count - 1;
        while (lo <= hi)
        {
            int middle = lo + (hi - lo) / 2;
            Mp4Extent extent = extents[middle];
            if (offset < extent.Start)
                hi = middle - 1;
            else if (offset >= extent.End)
                lo = middle + 1;
            else
                return extent;
        }

        throw Invalid(box, "MP4 chunk does not start within an mdat payload.");
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=41689F
    // Hairs-Human:        PENDING
    public void ValidateFragmentSample(Mp4Sample sample)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Mp4Extent extent = FindExtent(sample.Offset, new Mp4Box(default, default, sample.Offset, 0));
        if (sample.Size > extent.End - sample.Offset)
            throw ContainerStream.Invalid("MP4 fragment sample crosses its mdat payload boundary.", sample.Offset);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=72304A
    // Hairs-Human:        PENDING
    private List<Mp4Box> Children(Mp4Box parent, int offset = 0)
    {
        RequireBytes(parent, offset, 0);
        var boxes = new List<Mp4Box>();
        while (offset < parent.Data.Length)
        {
            CountEntries(1);
            int depth = parent.Depth + 1;
            if (depth > limits.MaxNestingDepth)
                throw Limit("MP4 box nesting limit exceeded.");

            ulong size = U32(parent, offset);
            FourCc type = new(U32(parent, offset + 4));
            int header = 8;
            if (size == 1)
            {
                size = U64(parent, offset + 8);
                header = 16;
            }
            if (type == FourCc.FromBytes("uuid"u8))
                header += 16;
            if (size < (uint)header || size > (uint)(parent.Data.Length - offset))
                throw Invalid(parent, "MP4 child box crosses its parent boundary or has an invalid size.");

            boxes.Add(new Mp4Box(type, parent.Data.Slice(offset + header, (int)size - header),
                parent.Offset + offset + header, depth));
            offset += (int)size;
        }
        return boxes;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=010935
    // Hairs-Human:        PENDING
    private int Entries(Mp4Box box, int offset, int width)
    {
        uint count = U32(box, offset);
        if ((long)count * width != box.Data.Length - offset - 4)
            throw Invalid(box, "Invalid MP4 table length.");
        CountEntries(count);
        return (int)count;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=84B2E2
    // Hairs-Human:        PENDING
    private static long TimeScale(Mp4Box box)
    {
        uint scale = U32(box, Version(box, 1) == 0 ? 12 : 20);
        return scale != 0 ? scale : throw Invalid(box, "Invalid zero MP4 time scale.");
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=0B1830
    // Hairs-Human:        PENDING
    private static long Add(long ticks, long delta, Mp4Box box)
    {
        Int128 value = (Int128)ticks + delta;
        return value >= long.MinValue && value <= long.MaxValue ? (long)value :
            throw Invalid(box, "MP4 timestamp overflows.");
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=E3400E
    // Hairs-Human:        PENDING
    private static int Version(Mp4Box box, int maximum)
    {
        int version = U8(box, 0);
        if (version > maximum)
            throw Mp4DemuxReader.Unsupported($"Unsupported {box.Type} version.");
        return version;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=20B728
    // Hairs-Human:        PENDING
    private static Mp4Box? Find(List<Mp4Box> boxes, ReadOnlySpan<byte> name)
    {
        FourCc type = FourCc.FromBytes(name);
        Mp4Box? result = null;
        foreach (Mp4Box box in boxes)
        {
            if (box.Type != type)
                continue;
            if (result is not null)
                throw Invalid(box, $"Duplicate MP4 {type} box.");
            result = box;
        }
        return result;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=123EBB
    // Hairs-Human:        PENDING
    private static Mp4Box Require(List<Mp4Box> boxes, ReadOnlySpan<byte> name, Mp4Box parent) =>
        Find(boxes, name) ?? throw Invalid(parent, $"Missing MP4 {FourCc.FromBytes(name)} box.");

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=851BEB
    // Hairs-Human:        PENDING
    private static void RequireBytes(Mp4Box box, int offset, int size)
    {
        if (offset < 0 || offset > box.Data.Length || size > box.Data.Length - offset)
            throw Invalid(box, $"Truncated MP4 {box.Type} fields.");
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=B3CA42
    // Hairs-Human:        PENDING
    private static int U8(Mp4Box box, int offset)
    {
        RequireBytes(box, offset, 1);
        return box.Data.Span[offset];
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=EA4AA2
    // Hairs-Human:        PENDING
    private static ushort U16(Mp4Box box, int offset)
    {
        RequireBytes(box, offset, 2);
        return BinaryPrimitives.ReadUInt16BigEndian(box.Data.Span[offset..]);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=237348
    // Hairs-Human:        PENDING
    private static uint U32(Mp4Box box, int offset)
    {
        RequireBytes(box, offset, 4);
        return BinaryPrimitives.ReadUInt32BigEndian(box.Data.Span[offset..]);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=FD30B6
    // Hairs-Human:        PENDING
    private static ulong U64(Mp4Box box, int offset)
    {
        RequireBytes(box, offset, 8);
        return BinaryPrimitives.ReadUInt64BigEndian(box.Data.Span[offset..]);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=79FBC4
    // Hairs-Human:        PENDING
    private static MediaException Invalid(Mp4Box box, string message) => ContainerStream.Invalid(message, box.Offset);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=DEBC30
    // Hairs-Human:        PENDING
    internal static MediaException Limit(string message) => new(new MediaError(MediaErrorCode.LimitExceeded, message));

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=F281C8
    // Hairs-Human:        PENDING
    private readonly record struct Mp4Edit(long Shift, long? LatestEnd);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=7B89F1
    // Hairs-Human:        PENDING
    private readonly record struct SampleSizes(Mp4Box Box, int Count, uint FixedSize, int Width)
    {
        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=523638
        // Hairs-Human:        PENDING
        public uint At(int index)
        {
            if (FixedSize != 0)
                return FixedSize;

            return Width switch
            {
                4 => (uint)(U8(Box, 12 + index / 2) >> ((1 - index % 2) * 4)) & 15,
                8 => (uint)U8(Box, 12 + index),
                16 => U16(Box, 12 + index * 2),
                _ => U32(Box, 12 + index * 4),
            };
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=7DD9D2
    // Hairs-Human:        PENDING
    private struct TimingRun(Mp4Box box, int count, bool signed)
    {
        private int _index;
        private uint _remaining;
        private long _value;
        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=D1DD76
        // Hairs-Human:        PENDING
        public readonly bool Present => box.Depth != 0;
        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=FEA510
        // Hairs-Human:        PENDING
        public readonly bool Done => _index == count && _remaining == 0;

        // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=502A09
        // Hairs-Human:        PENDING
        public long Next()
        {
            if (_remaining == 0)
            {
                if (_index == count)
                    throw Invalid(box, "MP4 timing table is shorter than the sample table.");
                int offset = 8 + _index++ * 8;
                _remaining = U32(box, offset);
                uint raw = U32(box, offset + 4);
                _value = signed ? (int)raw : raw;
                if (_remaining == 0)
                    throw Invalid(box, "Empty MP4 timing run.");
            }

            _remaining--;
            return _value;
        }
    }
}
