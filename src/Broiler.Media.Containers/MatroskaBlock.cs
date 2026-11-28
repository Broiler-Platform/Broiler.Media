// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   9
// Annotated:        9/9
// Exempt:           0
// Human-reviewed:   0/9
// IP risk:          Low
// Security risk:    High
// Criteria:         1/1
// Resource impact:  3/10 max
// Unverified:       9
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.Collections.Generic;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=BC7EDB
// Hairs-Human:        PENDING
internal readonly record struct MatroskaPacket(uint Track, long? Pts, long? Duration, bool Sync, long Offset, int Size,
    long Cluster, long BlockRelative, ulong BlockNumber, long CueTime)
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=64DF2A
    // Hairs-Human:        PENDING
    public DemuxPacket ToPacket(MatroskaTrack track, ReadOnlyMemory<byte> bytes) =>
        new(track.Descriptor.Id, track.Descriptor.Kind == MediaKind.Audio ? Pts : null, Pts, Duration, Sync, bytes);
}

// Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=983628
// Hairs-Human:        PENDING
internal static class MatroskaBlock
{
    // Hairs-AI:           Origin=AI; IP=Low; Security=High; Resources=3; Fingerprint=AB4BD9
    // Hairs-Falsified-If: malformed or truncated input to Parse(byte[], MatroskaElement, MatroskaElement, long, ulong, long, long, Dictionary<uint, MatroskaTrack>, bool?, long?, long) causes an out-of-bounds read/write or unbounded allocation beyond MediaLimits
    // Hairs-Human:        PENDING
    public static MatroskaPacket[] Parse(byte[] bytes, MatroskaElement element, MatroskaElement cluster,
        long blockOffset, ulong blockNumber, long clusterTime, long timestampScale, Dictionary<uint, MatroskaTrack> tracks,
        bool? groupSync, long? durationTicks, long padding)
    {
        ReadOnlySpan<byte> data = bytes;
        int header = 0;
        ulong number = ReadVint(data, ref header, element.Offset, out _);
        if (number > uint.MaxValue || !tracks.TryGetValue((uint)number, out MatroskaTrack? track))
            throw Invalid("Matroska block refers to an unknown track.", element.Offset);
        if (data.Length - header < 3)
            throw Invalid("Truncated Matroska block header.", element.Offset);

        int relative = BinaryPrimitives.ReadInt16BigEndian(data[header..]);
        byte flags = data[header + 2];
        header += 3;
        int lace = (flags >> 1) & 3;
        if (lace != 0 && !track.Lacing)
            throw Invalid("Matroska block uses lacing on a track that disables it.", element.Offset);
        Span<int> sizes = stackalloc int[256];
        int count = ReadSizes(data, ref header, lace, sizes, element.Offset);
        bool sync = groupSync ?? (flags & 0x80) != 0;
        long relativeTime = MatroskaMetadata.ScaleTicks(relative, timestampScale, track.Scale, element.Offset);
        long anchor = MatroskaMetadata.Checked((Int128)clusterTime * timestampScale + relativeTime, element.Offset);
        long? pts = MatroskaMetadata.Checked((Int128)anchor - track.CodecDelay, element.Offset);
        long? total = durationTicks is long ticks
            ? MatroskaMetadata.ScaleTicks(ticks, timestampScale, track.Scale, element.Offset) : null;

        if (padding == long.MinValue)
            throw Invalid("Invalid Matroska discard padding.", element.Offset);
        long trim = Math.Abs(padding);
        var packets = new MatroskaPacket[count];
        for (int i = 0; i < count; i++)
        {
            int size = sizes[i];
            long position = element.Payload + header;
            // A muxer can round an Opus BlockDuration after trimming. The TOC
            // and discard padding provide the exact duration for those blocks.
            long? duration = padding != 0 && track.Descriptor.CodecId == "opus"
                ? ReadOpusDuration(data.Slice(header, size), position)
                : total is long length
                ? (long)((Int128)length * (i + 1) / count - (Int128)length * i / count)
                : ReadFrameDuration(data.Slice(header, size), track, position);
            long? presented = pts;
            long? visibleDuration = duration;
            if ((padding < 0 && i == 0) || (padding > 0 && i == count - 1))
            {
                if (duration is not long original || trim > original)
                    throw MatroskaMetadata.Unsupported("Matroska discard padding requires a known duration within one lace.", position);
                visibleDuration = original - trim;
                if (padding < 0 && pts is long beginning)
                    presented = MatroskaMetadata.Checked((Int128)beginning + trim, position);
            }
            packets[i] = new MatroskaPacket((uint)number, presented, visibleDuration, sync, position, size, cluster.Offset,
                blockOffset - cluster.Payload, blockNumber, anchor);
            pts = pts is long start && duration is long elapsed
                ? MatroskaMetadata.Checked((Int128)start + elapsed, position) : null;
            header += size;
        }
        return packets;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=C30ABF
    // Hairs-Human:        PENDING
    private static long? ReadFrameDuration(ReadOnlySpan<byte> frame, MatroskaTrack track, long offset)
    {
        if (track.DefaultDuration != 0)
            return track.DefaultDuration;
        if (track.Descriptor.CodecId == "opus")
            return ReadOpusDuration(frame, offset);
        return null;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=916345
    // Hairs-Human:        PENDING
    private static long ReadOpusDuration(ReadOnlySpan<byte> frame, long offset) =>
        OpusPacketTiming.DurationAt48Khz(frame, offset) * 1_000_000_000L / 48_000;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=AD6078
    // Hairs-Human:        PENDING
    private static int ReadSizes(ReadOnlySpan<byte> data, ref int offset, int lace, Span<int> sizes, long blockOffset)
    {
        if (lace == 0)
        {
            sizes[0] = data.Length - offset;
            return 1;
        }
        if (offset == data.Length || data[offset] == 0)
            throw Invalid("Missing or invalid Matroska lace count.", blockOffset);
        int count = data[offset++] + 1;
        if (lace == 2)
        {
            int length = data.Length - offset;
            if (length % count != 0)
                throw Invalid("Matroska fixed laces do not divide the block.", blockOffset);
            sizes[..count].Fill(length / count);
            return count;
        }

        long preceding = 0;
        long sum = 0;
        for (int i = 0; i < count - 1; i++)
        {
            long size;
            if (lace == 1)
            {
                size = 0;
                byte part;
                do
                {
                    if (offset == data.Length)
                        throw Invalid("Truncated Matroska Xiph lace size.", blockOffset);
                    part = data[offset++];
                    size += part;
                } while (part == 255);
            }
            else
            {
                ulong raw = ReadVint(data, ref offset, blockOffset, out int width);
                long bias = (1L << (width * 7 - 1)) - 1;
                size = i == 0 ? (long)raw : preceding + (long)raw - bias;
            }
            if (size < 0 || size > data.Length - offset - sum)
                throw Invalid("Matroska lace exceeds its block payload.", blockOffset);
            sizes[i] = (int)size;
            preceding = size;
            sum += size;
        }
        sizes[count - 1] = data.Length - offset - (int)sum;
        return count;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; Fingerprint=D68F34
    // Hairs-Human:        PENDING
    private static ulong ReadVint(ReadOnlySpan<byte> data, ref int offset, long blockOffset, out int width)
    {
        if (!EbmlElementHeader.TryReadVint(data[offset..], 8, out ulong value, out width))
            throw Invalid("Invalid Matroska block variable integer.", blockOffset + offset);
        offset += width;
        return value;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; Fingerprint=B4512A
    // Hairs-Human:        PENDING
    private static MediaException Invalid(string message, long offset) => MatroskaMetadata.Invalid(message, offset);
}
