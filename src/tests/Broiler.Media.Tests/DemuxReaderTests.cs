using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Tests;

internal static class DemuxReaderTests
{
    public static void Register(ICollection<(string Name, Func<ValueTask> Body)> tests)
    {
        tests.Add(("MP4 demux matches the independent packet reference with leading and trailing metadata", Mp4Matches));
        tests.Add(("MP4 demux rejects malformed boxes and samples outside mdat", Mp4RejectsInvalidOffsets));
        tests.Add(("MP4 demux reads signed composition offsets and compact sample sizes", Mp4AlternateTables));
        tests.Add(("MP4 demux enforces metadata, nesting, index, and packet budgets", Mp4Limit));
        tests.Add(("Ogg Opus demux matches the independent packet reference on short reads", () => OggMatches("continued-opus.ogg")));
        tests.Add(("Ogg Vorbis demux matches the independent packet reference on short reads", () => OggMatches("timed-vorbis.ogg")));
        tests.Add(("Ogg demux preserves link identity when chained serials repeat", OggChains));
        tests.Add(("Ogg demux rejects missing continuation pages and truncated final pages", OggRejectsBrokenPages));
        tests.Add(("Ogg demux honors cancellation while retrieving a page", OggCancels));
        tests.Add(("Ogg demux enforces pending-packet and logical-stream budgets", OggLimit));
    }

    private static async ValueTask Mp4Matches()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("reordered-av.mp4");
        using var stream = new MemoryStream(bytes);
        await Match(await Mp4DemuxReader.OpenAsync(stream).ConfigureAwait(false), reference).ConfigureAwait(false);

        int movie = FindBox(bytes, "moov"u8);
        int media = FindBox(bytes, "mdat"u8);
        int movieSize = bytes.Length - movie;
        byte[] leading = [.. bytes.AsSpan(0, media), .. bytes.AsSpan(movie), .. bytes.AsSpan(media, movie - media)];
        int search = media;
        int match;
        while ((match = leading.AsSpan(search, media + movieSize - search).IndexOf("stco"u8)) >= 0)
        {
            int fields = search + match + 8;
            int count = (int)BinaryPrimitives.ReadUInt32BigEndian(leading.AsSpan(fields));
            for (int i = 0; i < count; i++)
            {
                Span<byte> entry = leading.AsSpan(fields + 4 + i * 4, 4);
                BinaryPrimitives.WriteUInt32BigEndian(entry, BinaryPrimitives.ReadUInt32BigEndian(entry) + (uint)movieSize);
            }
            search = fields + 4 + count * 4;
        }
        using var embedded = new MemoryStream([9, 8, 7, .. leading]);
        embedded.Position = 3;
        await Match(await Mp4DemuxReader.OpenAsync(embedded).ConfigureAwait(false), reference).ConfigureAwait(false);
    }

    private static async ValueTask Mp4RejectsInvalidOffsets()
    {
        (byte[] bytes, _) = DemuxFixtureReference.Load("reordered-av.mp4");
        int chunkOffsets = FindBox(bytes, "stco"u8);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(chunkOffsets + 16), (uint)FindBox(bytes, "mdat"u8));
        using var wrongOffset = new MemoryStream(bytes);
        MediaException error = await Assert.ThrowsAsync<MediaException>(() => Mp4DemuxReader.OpenAsync(wrongOffset).AsTask())
            .ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, error.Error.Code);

        int track = FindBox(bytes, "trak"u8);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(track), (uint)bytes.Length);
        using var wrongSize = new MemoryStream(bytes);
        error = await Assert.ThrowsAsync<MediaException>(() => Mp4DemuxReader.OpenAsync(wrongSize).AsTask())
            .ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, error.Error.Code);
    }

    private static async ValueTask Mp4Limit()
    {
        (byte[] bytes, _) = DemuxFixtureReference.Load("reordered-av.mp4");
        foreach (DemuxLimits limits in new DemuxLimits[]
        {
            new(maxMetadataBytes: 128), new(maxNestingDepth: 2), new(maxIndexEntries: 20), new(maxPendingPacketBytes: 16),
        })
        {
            using var stream = new MemoryStream(bytes);
            MediaException error = await Assert.ThrowsAsync<MediaException>(
                () => Mp4DemuxReader.OpenAsync(stream, demuxLimits: limits).AsTask()).ConfigureAwait(false);
            Assert.Equal(MediaErrorCode.LimitExceeded, error.Error.Code);
        }
    }

    private static async ValueTask Mp4AlternateTables()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("reordered-av.mp4");
        int composition = FindBox(bytes, "ctts"u8);
        bytes[composition + 8] = 1;
        uint runs = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(composition + 12));
        for (int i = 0; i < runs; i++)
        {
            Span<byte> offset = bytes.AsSpan(composition + 20 + i * 8, 4);
            BinaryPrimitives.WriteInt32BigEndian(offset, BinaryPrimitives.ReadInt32BigEndian(offset) - 2048);
        }
        int edit = FindBox(bytes, "elst"u8);
        bytes.AsSpan(edit + 20, 4).Clear();

        int sizes = FindBox(bytes, "stsz"u8);
        uint size = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(sizes));
        int count = (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(sizes + 16));
        int compactSize = 20 + count * 2;
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(sizes), (uint)compactSize);
        "stz2"u8.CopyTo(bytes.AsSpan(sizes + 4));
        bytes[sizes + 15] = 16;
        for (int i = 0; i < count; i++)
        {
            uint sampleSize = BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(sizes + 20 + i * 4));
            BinaryPrimitives.WriteUInt16BigEndian(bytes.AsSpan(sizes + 20 + i * 2), checked((ushort)sampleSize));
        }
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(sizes + compactSize), size - (uint)compactSize);
        "free"u8.CopyTo(bytes.AsSpan(sizes + compactSize + 4));

        reference = reference with
        {
            Packets = reference.Packets.Select(packet => packet.NativeId == 1
                ? packet with { Dts = packet.Dts + 2048 }
                : packet).ToArray(),
        };
        using var stream = new MemoryStream(bytes);
        await Match(await Mp4DemuxReader.OpenAsync(stream).ConfigureAwait(false), reference).ConfigureAwait(false);
    }

    private static async ValueTask OggMatches(string fixture)
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load(fixture);
        using var stream = new ShortReadStream(bytes);
        DemuxLimits? limits = fixture == "continued-opus.ogg"
            ? new DemuxLimits(maxPendingPacketBytes: reference.Packets.Max(packet => packet.Size))
            : null;
        await Match(await OggDemuxReader.OpenAsync(stream, demuxLimits: limits).ConfigureAwait(false), reference)
            .ConfigureAwait(false);
    }

    private static async ValueTask OggChains()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("continued-opus.ogg");
        using var stream = new ShortReadStream([.. bytes, .. bytes]);
        var reader = await OggDemuxReader.OpenAsync(stream).ConfigureAwait(false);
        IReadOnlyList<DemuxTrack> firstTracks = reader.Tracks;
        for (int link = 0; link < 2; link++)
        {
            for (int index = 0; index < reference.Packets.Length; index++)
            {
                DemuxPacket packet = (await reader.ReadPacketAsync().ConfigureAwait(false))!;
                Assert.Equal(link, packet.TrackId.LinkIndex);
                reference.Packets[index].AssertMatches(packet with { TrackId = packet.TrackId with { LinkIndex = 0 } }, index);
            }
        }
        Assert.Equal(2, firstTracks.Count);
        Assert.Equal(4, reader.Tracks.Count);
        Assert.Equal<DemuxPacket?>(null, await reader.ReadPacketAsync().ConfigureAwait(false));
    }

    private static async ValueTask OggCancels()
    {
        (byte[] bytes, _) = DemuxFixtureReference.Load("continued-opus.ogg");
        using var stream = new CancellableStream(bytes);
        var reader = await OggDemuxReader.OpenAsync(stream).ConfigureAwait(false);
        await reader.ReadPacketAsync().ConfigureAwait(false);
        using var cancellation = new CancellationTokenSource();
        stream.OnRead = cancellation.Cancel;
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => reader.ReadPacketAsync(cancellation.Token).AsTask()).ConfigureAwait(false);
    }

    private static async ValueTask OggRejectsBrokenPages()
    {
        (byte[] bytes, _) = DemuxFixtureReference.Load("continued-opus.ogg");
        using var intact = new MemoryStream(bytes);
        var pages = new OggPageReader(intact);
        OggPage? previous = null;
        while (await pages.ReadPageAsync().ConfigureAwait(false) is { } next)
        {
            if (next.Flags.HasFlag(OggPageFlags.ContinuedPacket))
            {
                byte[] missing = [.. bytes.AsSpan(0, (int)previous!.Offset), .. bytes.AsSpan((int)next.Offset)];
                using var gap = new ShortReadStream(missing);
                MediaException error = await Assert.ThrowsAsync<MediaException>(() => OggDemuxReader.OpenAsync(gap).AsTask())
                    .ConfigureAwait(false);
                Assert.Equal(MediaErrorCode.InvalidData, error.Error.Code);
                break;
            }
            previous = next;
        }

        using var truncated = new ShortReadStream(bytes[..^1]);
        var reader = await OggDemuxReader.OpenAsync(truncated).ConfigureAwait(false);
        MediaException truncation = await Assert.ThrowsAsync<MediaException>(async () =>
        {
            while (await reader.ReadPacketAsync().ConfigureAwait(false) is not null) { }
        }).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, truncation.Error.Code);
    }

    private static async ValueTask OggLimit()
    {
        (byte[] bytes, _) = DemuxFixtureReference.Load("continued-opus.ogg");
        foreach (DemuxLimits limits in new DemuxLimits[]
        {
            new(maxPendingPacketBytes: 300), new(maxLogicalStreams: 1), new(maxMetadataBytes: 18),
        })
        {
            using var stream = new ShortReadStream(bytes);
            MediaException error = await Assert.ThrowsAsync<MediaException>(
                () => OggDemuxReader.OpenAsync(stream, demuxLimits: limits).AsTask()).ConfigureAwait(false);
            Assert.Equal(MediaErrorCode.LimitExceeded, error.Error.Code);
        }
    }

    internal static async ValueTask Match(IDemuxReader reader, DemuxFixtureReference reference)
    {
        reference.AssertTracks(reader.Tracks);
        var packets = new List<DemuxPacket>();
        while (await reader.ReadPacketAsync().ConfigureAwait(false) is { } packet)
            packets.Add(packet);
        reference.AssertPackets(packets); // Also detects reuse of payload storage across reads.
        reference.AssertTracks(reader.Tracks);
        Assert.Equal<DemuxPacket?>(null, await reader.ReadPacketAsync().ConfigureAwait(false));
    }

    private static int FindBox(byte[] bytes, ReadOnlySpan<byte> type)
    {
        int index = bytes.AsSpan().IndexOf(type);
        Assert.True(index >= 4);
        return index - 4;
    }

    private sealed class CancellableStream(byte[] bytes) : MemoryStream(bytes, writable: false)
    {
        public Action? OnRead { get; set; }
        public override bool CanSeek => false;

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            OnRead?.Invoke();
            return base.ReadAsync(buffer[..Math.Min(2, buffer.Length)], cancellationToken);
        }
    }
}
