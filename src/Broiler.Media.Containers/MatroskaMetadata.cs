// SPDX-FileCopyrightText: 2026 Broiler Platform contributors
// SPDX-License-Identifier: Apache-2.0
//
// HAIRS Code Assurance
// --------------------
// Relevant units:   22
// Annotated:        22/22
// Exempt:           3
// Human-reviewed:   0/22
// IP risk:          Low
// Security risk:    Medium
// Criteria:         0/0
// Resource impact:  2/10 max
// Unverified:       22
//
// GENERATED - DO NOT EDIT MANUALLY

using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.Text;
using System.Threading;

namespace Broiler.Media.Containers;

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=21A902
// Hairs-Human:        PENDING
internal sealed record MatroskaTrack(DemuxTrack Descriptor, long DefaultDuration, long CodecDelay, long SeekPreroll,
    double Scale, bool Lacing);
// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=D88BC0
// Hairs-Human:        PENDING
internal readonly record struct MatroskaCue(uint Track, long Time, long Cluster, long? Relative, ulong? BlockNumber);

// Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=5BED74
// Hairs-Human:        PENDING
internal static class MatroskaMetadata
{
    public const uint Header = 0x1a45dfa3, Segment = 0x18538067, Info = 0x1549a966, Tracks = 0x1654ae6b,
        Cluster = 0x1f43b675, Cues = 0x1c53bb6b, Timestamp = 0xe7, SimpleBlock = 0xa3, BlockGroup = 0xa0;
    public const long DefaultTimestampScale = 1_000_000;
    private const long Nanoseconds = 1_000_000_000;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=096E0A
    // Hairs-Human:        PENDING
    public static bool IsSegmentChild(uint id) => id is 0x114d9b74 or Info or Tracks or Cluster or Cues
        or 0x1941a469 or 0x1043a770 or 0x1254c367;

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=31FE77
    // Hairs-Human:        PENDING
    public static bool ParseHeader(byte[] data, MatroskaElement element, DemuxLimits limits, CancellationToken ct)
    {
        List<Node> children = Children(new Node(element.Id, data, element.Payload, 1), limits, ct);
        if (Unsigned(children, 0x42f7, 1) > 1 || Unsigned(children, 0x42f2, 4) > 4 ||
            Unsigned(children, 0x42f3, 8) > 8 || Unsigned(children, 0x4285, 1) > 4)
            throw Unsupported("Unsupported Matroska or EBML reader version.", element.Offset);

        ReadOnlySpan<byte> type = Find(children, 0x4282) is { } docType ? docType.Bytes.Span : default;
        if (type.SequenceEqual("webm"u8))
            return true;
        if (!type.SequenceEqual("matroska"u8))
            throw Unsupported("Unsupported EBML document type.", element.Offset);
        return false;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=165600
    // Hairs-Human:        PENDING
    public static long ParseScale(byte[] data, MatroskaElement element, DemuxLimits limits, CancellationToken ct)
    {
        List<Node> children = Children(new Node(element.Id, data, element.Payload, 2), limits, ct);
        long scale = ToLong(Unsigned(children, 0x2ad7b1, DefaultTimestampScale), element.Offset);
        return scale > 0 ? scale : throw Invalid("Invalid Matroska timestamp scale.", element.Offset);
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=7BED5E
    // Hairs-Human:        PENDING
    public static Dictionary<uint, MatroskaTrack> ParseTracks(byte[] data, MatroskaElement element, bool webm,
        DemuxLimits limits, CancellationToken ct)
    {
        var tracks = new Dictionary<uint, MatroskaTrack>();
        foreach (Node entry in Children(new Node(element.Id, data, element.Payload, 2), limits, ct))
        {
            if (entry.Id != 0xae)
                continue;
            if (tracks.Count == limits.MaxLogicalStreams)
                throw Limit("Matroska track limit exceeded.", entry.Offset);
            List<Node> children = Children(entry, limits, ct);
            ulong number = Unsigned(children, 0xd7, 0);
            if (number == 0 || number > uint.MaxValue || tracks.ContainsKey((uint)number))
                throw Invalid("Invalid or duplicate Matroska track number.", entry.Offset);
            if (Find(children, 0x6d80) is not null)
                throw Unsupported("Matroska compression and encryption are unsupported.", entry.Offset);
            if (Unsigned(children, 0x537f, 0) != 0)
                throw Unsupported("Matroska TrackOffset is unsupported.", entry.Offset);

            ulong kind = Unsigned(children, 0x83, 0);
            string id = Find(children, 0x86) is { } name ? Encoding.ASCII.GetString(name.Bytes.Span) : string.Empty;
            (MediaKind mediaKind, string codec) = id switch
            {
                "V_VP8" when kind == 1 => (MediaKind.Video, "vp8"),
                "V_VP9" when kind == 1 => (MediaKind.Video, "vp9"),
                "V_AV1" when kind == 1 => (MediaKind.Video, "av1"),
                "A_OPUS" when kind == 2 => (MediaKind.Audio, "opus"),
                "A_VORBIS" when kind == 2 => (MediaKind.Audio, "vorbis"),
                "V_MPEG4/ISO/AVC" when kind == 1 && !webm => (MediaKind.Video, "h264"),
                "A_AAC" when kind == 2 && !webm => (MediaKind.Audio, "aac"),
                _ => throw Unsupported($"Unsupported {(webm ? "WebM" : "Matroska")} track type or codec ID.", entry.Offset),
            };
            ReadOnlyMemory<byte> privateData = Find(children, 0x63a2)?.Bytes ?? default;
            if (codec is "opus" or "vorbis" or "h264" or "aac" && privateData.IsEmpty)
                throw Invalid("Missing Matroska codec private data.", entry.Offset);
            double scale = Find(children, 0x23314f) is { } clock ? ReadFloat(clock) : 1;
            if (!double.IsFinite(scale) || scale <= 0)
                throw Invalid("Invalid Matroska track timestamp scale.", entry.Offset);
            bool lacing = Unsigned(children, 0x9c, 1) switch
            {
                0 => false,
                1 => true,
                _ => throw Invalid("Invalid Matroska lacing flag.", entry.Offset),
            };
            var descriptor = new DemuxTrack(new DemuxTrackId((uint)number), mediaKind, codec,
                new DemuxTimeBase(1, Nanoseconds), privateData.ToArray());
            tracks.Add((uint)number, new MatroskaTrack(descriptor,
                ToLong(Unsigned(children, 0x23e383, 0), entry.Offset),
                ToLong(Unsigned(children, 0x56aa, 0), entry.Offset),
                ToLong(Unsigned(children, 0x56bb, 0), entry.Offset), scale, lacing));
        }

        if (tracks.Count == 0)
            throw Unsupported("Matroska contains no supported tracks.", element.Offset);
        return tracks;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=74EEA7
    // Hairs-Human:        PENDING
    public static void ParseCues(byte[] data, MatroskaElement element, long segmentStart, List<MatroskaCue> cues,
        DemuxLimits limits, CancellationToken ct)
    {
        foreach (Node cue in Children(new Node(element.Id, data, element.Payload, 2), limits, ct))
        {
            if (cue.Id != 0xbb)
                continue;
            List<Node> children = Children(cue, limits, ct);
            long time = ToLong(ReadRequired(children, 0xb3, cue), cue.Offset);
            int count = cues.Count;
            foreach (Node position in children)
            {
                if (position.Id != 0xb7)
                    continue;
                if (cues.Count == limits.MaxIndexEntries)
                    throw Limit("Matroska cue entry limit exceeded.", position.Offset);
                List<Node> positions = Children(position, limits, ct);
                ulong track = ReadRequired(positions, 0xf7, position);
                if (track == 0 || track > uint.MaxValue)
                    throw Invalid("Invalid Matroska cue track number.", position.Offset);
                long cluster = Checked((Int128)segmentStart + ToLong(ReadRequired(positions, 0xf1, position),
                    position.Offset), position.Offset);
                long? relative = Find(positions, 0xf0) is { } offset ? ToLong(Unsigned(offset), offset.Offset) : null;
                ulong? block = Find(positions, 0x5378) is { } index ? Unsigned(index) : null;
                if (block == 0)
                    throw Invalid("Invalid zero Matroska cue block number.", position.Offset);
                cues.Add(new MatroskaCue((uint)track, time, cluster, relative, block));
            }
            if (cues.Count == count)
                throw Invalid("Matroska cue has no track positions.", cue.Offset);
        }
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=DE6235
    // Hairs-Human:        PENDING
    public static long ScaleTicks(long ticks, long scale, double trackScale, long offset)
    {
        if (trackScale == 1)
            return Checked((Int128)ticks * scale, offset);
        double value = Math.Round(ticks * (double)scale * trackScale);
        if (!double.IsFinite(value) || value < long.MinValue || value >= 9223372036854775808d)
            throw Invalid("Matroska timestamp overflows.", offset);
        return (long)value;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=07ED27
    // Hairs-Human:        PENDING
    public static long Checked(Int128 value, long offset) => value <= long.MaxValue && value >= long.MinValue
        ? (long)value : throw Invalid("Matroska integer or timestamp overflows.", offset);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=C75ADA
    // Hairs-Human:        PENDING
    public static long ToLong(ulong value, long offset) => value <= long.MaxValue ? (long)value :
        throw Invalid("Matroska unsigned integer exceeds Int64.", offset);

    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=50A6F2
    // Hairs-Human:        PENDING
    internal static ulong ReadUnsigned(ReadOnlySpan<byte> bytes)
    {
        ulong value = 0;
        foreach (byte item in bytes)
            value = (value << 8) | item;
        return value;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=3CED1B
    // Hairs-Human:        PENDING
    private static List<Node> Children(Node parent, DemuxLimits limits, CancellationToken ct)
    {
        int offset = 0;
        var result = new List<Node>();
        while (offset < parent.Bytes.Length)
        {
            ct.ThrowIfCancellationRequested();
            if (parent.Depth >= limits.MaxNestingDepth || result.Count == limits.MaxIndexEntries)
                throw Limit("Matroska metadata nesting or entry limit exceeded.", parent.Offset + offset);
            ReadOnlyMemory<byte> remaining = parent.Bytes[offset..];
            if (!EbmlElementHeader.TryParse(remaining.Span, out EbmlElementHeader header) ||
                header.PayloadLength is not long size || size > remaining.Length - header.HeaderLength)
                throw Invalid("EBML metadata child crosses its parent boundary.", parent.Offset + offset);
            int payload = offset + header.HeaderLength;
            result.Add(new Node(header.Id, parent.Bytes.Slice(payload, (int)size), parent.Offset + payload, parent.Depth + 1));
            offset = payload + (int)size;
        }
        return result;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=057D7D
    // Hairs-Human:        PENDING
    private static Node? Find(List<Node> nodes, uint id)
    {
        Node? found = null;
        foreach (Node node in nodes)
        {
            if (node.Id != id)
                continue;
            if (found is not null)
                throw Invalid("Duplicate Matroska metadata element.", node.Offset);
            found = node;
        }
        return found;
    }

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=8DD06D
    // Hairs-Human:        PENDING
    private static ulong ReadRequired(List<Node> nodes, uint id, Node parent) => Find(nodes, id) is { } node
        ? Unsigned(node) : throw Invalid("Missing required Matroska metadata element.", parent.Offset);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=17D20B
    // Hairs-Human:        PENDING
    private static ulong Unsigned(List<Node> nodes, uint id, ulong fallback) => Find(nodes, id) is { } node
        ? Unsigned(node) : fallback;
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=CE4AF9
    // Hairs-Human:        PENDING
    private static ulong Unsigned(Node node) => node.Bytes.Length <= 8 ? ReadUnsigned(node.Bytes.Span) :
        throw Invalid("Invalid Matroska integer size.", node.Offset);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Medium; Resources=2; CS=9; CL=2; Fingerprint=233FE8
    // Hairs-Human:        PENDING
    private static double ReadFloat(Node node) => node.Bytes.Length switch
    {
        4 => BinaryPrimitives.ReadSingleBigEndian(node.Bytes.Span),
        8 => BinaryPrimitives.ReadDoubleBigEndian(node.Bytes.Span),
        _ => throw Invalid("Invalid Matroska floating-point size.", node.Offset),
    };

    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=9929F0
    // Hairs-Human:        PENDING
    internal static MediaException Invalid(string message, long offset) => ContainerStream.Invalid(message, offset);
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=B3F431
    // Hairs-Human:        PENDING
    internal static MediaException Limit(string message, long offset) =>
        new(new MediaError(MediaErrorCode.LimitExceeded, message, byteOffset: offset));
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=47CB34
    // Hairs-Human:        PENDING
    internal static MediaException Unsupported(string message, long offset) =>
        new(new MediaError(MediaErrorCode.UnsupportedFormat, message, byteOffset: offset));
    // Hairs-AI:           Origin=AI; IP=Low; Security=Low; Resources=0; CS=9; CL=2; Fingerprint=056A64
    // Hairs-Human:        PENDING
    private readonly record struct Node(uint Id, ReadOnlyMemory<byte> Bytes, long Offset, int Depth);
}
