using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Tests;

internal static class MatroskaDemuxTests
{
    public static void Register(ICollection<(string Name, Func<ValueTask> Body)> tests)
    {
        tests.Add(("Matroska demux matches Xiph, fixed, and EBML lace references on short reads", () => Match("laced-opus.mkv")));
        tests.Add(("WebM demux matches interleaved VP8 and Opus reference packets", () => Match("interleaved.webm")));
        tests.Add(("WebM cues match independent video seek starts and report Opus preroll", WebmSeeks));
        tests.Add(("Audio-only Matroska seeks through Cues and reports unavailable seeks without them", MatroskaSeeks));
        tests.Add(("Matroska rejects invalid lace sizes and Cluster boundary crossings", RejectsBlockDamage));
        tests.Add(("Matroska rejects bad cue positions and WebM rejects unsupported codecs", RejectsCuesAndProfile));
        tests.Add(("Matroska maps signed relative timestamps with the track scale and codec delay", TrackTiming));
        tests.Add(("Matroska enforces metadata, packet, nesting, and index budgets", EnforcesLimits));
    }

    private static async ValueTask Match(string fixture)
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load(fixture);
        using var indexed = new MemoryStream([1, 2, 3, .. bytes]);
        indexed.Position = 3;
        IDemuxReader reader = await MatroskaDemuxReader.OpenAsync(indexed).ConfigureAwait(false);
        Assert.True(reader is ISeekableDemuxReader { CanSeek: true });
        await DemuxReaderTests.Match(reader, reference).ConfigureAwait(false);
        using var forward = new ShortReadStream(bytes);
        IDemuxReader streaming = await MatroskaDemuxReader.OpenAsync(forward).ConfigureAwait(false);
        Assert.True(streaming is not ISeekableDemuxReader && forward.BytesRead < bytes.Length);
        await DemuxReaderTests.Match(streaming, reference).ConfigureAwait(false);
    }

    private static async ValueTask WebmSeeks()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("interleaved.webm");
        SeekReference[] seekReferences = ReadSeeks("interleaved");
        using var stream = new MemoryStream(bytes);
        var reader = (ISeekableDemuxReader)await MatroskaDemuxReader.OpenAsync(stream).ConfigureAwait(false);
        ReferencePacket[] audio = reference.Packets.Where(packet => packet.NativeId == 2).ToArray();
        Assert.True(reader.CanSeek && seekReferences.Length == 2);
        foreach (SeekReference seek in seekReferences.Reverse())
        {
            IReadOnlyList<DemuxSeekPoint> points = reader.Seek(new DemuxTrackId(1), seek.Target);
            Assert.Equal(new DemuxSeekPoint(new DemuxTrackId(1), null, seek.Target, seek.FirstPresentable), points[0]);
            ReferencePacket preroll = audio.Last(packet => packet.Pts <= seek.Target - 80_000_000);
            Assert.Equal(new DemuxSeekPoint(new DemuxTrackId(2), preroll.Dts, seek.Target,
                audio.First(packet => packet.Pts >= seek.Target).Pts), points[1]);
            var first = new Dictionary<uint, DemuxPacket>();
            while (first.Count < 2 && await reader.ReadPacketAsync().ConfigureAwait(false) is { } packet)
                first.TryAdd(packet.TrackId.NativeId, packet);
            Assert.Equal<long?>(seek.Start, first[1].PresentationTimestamp);
            Assert.Equal(true, first[1].IsSync);
            DemuxFixtureReference.AssertHash(seek.Sha256, first[1].Payload.Span, "Wrong video sync packet.");
            preroll.AssertMatches(first[2], 0);
        }
    }

    private static async ValueTask MatroskaSeeks()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("laced-opus.mkv");
        using var stream = new MemoryStream(bytes);
        var reader = (ISeekableDemuxReader)await MatroskaDemuxReader.OpenAsync(stream).ConfigureAwait(false);
        Assert.True(reader.CanSeek);
        foreach (SeekReference seek in ReadSeeks("laced-opus").Reverse())
        {
            DemuxSeekPoint point = reader.Seek(new DemuxTrackId(1), seek.Target).Single();
            Assert.Equal(new DemuxSeekPoint(new DemuxTrackId(1), seek.Start, seek.Target, seek.FirstPresentable), point);
            DemuxPacket packet = (await reader.ReadPacketAsync().ConfigureAwait(false))!;
            Assert.Equal<long?>(seek.Start, packet.DecodeTimestamp);
            DemuxFixtureReference.AssertHash(seek.Sha256, packet.Payload.Span, "Wrong Matroska audio cue packet.");
        }
        int cues = Find(bytes, [0x1c, 0x53, 0xbb, 0x6b]);
        new byte[] { 0x12, 0x54, 0xc3, 0x67 }.CopyTo(bytes, cues); // Tags is a skippable Segment child.
        using var noCues = new MemoryStream(bytes);
        var unindexed = (ISeekableDemuxReader)await MatroskaDemuxReader.OpenAsync(noCues).ConfigureAwait(false);
        Assert.False(unindexed.CanSeek);
        await DemuxReaderTests.Match(unindexed, reference).ConfigureAwait(false);
    }

    private static async ValueTask RejectsBlockDamage()
    {
        (byte[] bytes, _) = DemuxFixtureReference.Load("laced-opus.mkv");
        int cluster = Find(bytes, [0x1f, 0x43, 0xb6, 0x75]);
        int fixedBlock = Find(bytes, [0x81, 0, 0, 0x84, 2], cluster);
        byte[] broken = (byte[])bytes.Clone();
        broken[fixedBlock + 4] = 3; // 507 payload bytes cannot divide into four laces.
        await AssertBroken(broken).ConfigureAwait(false);
        bytes[cluster + 4] = 0x81; // Replace unknown Cluster size with a one-byte payload.
        await AssertBroken(bytes).ConfigureAwait(false);
    }

    private static async ValueTask RejectsCuesAndProfile()
    {
        (byte[] bytes, _) = DemuxFixtureReference.Load("laced-opus.mkv");
        int start = Find(bytes, [0x1c, 0x53, 0xbb, 0x6b]);
        foreach (byte field in new byte[] { 0xf1, 0xf0 })
        {
            byte[] wrong = (byte[])bytes.Clone();
            int index = Find(wrong, [field], start);
            int length = wrong[index + 1] & 0x7f;
            wrong.AsSpan(index + 2, length).Clear();
            using var badCues = new MemoryStream(wrong);
            MediaException error = await Assert.ThrowsAsync<MediaException>(
                () => MatroskaDemuxReader.OpenAsync(badCues).AsTask()).ConfigureAwait(false);
            Assert.Equal(MediaErrorCode.InvalidData, error.Error.Code);
        }

        (byte[] webm, _) = DemuxFixtureReference.Load("interleaved.webm");
        "A_AAC"u8.CopyTo(webm.AsSpan(Find(webm, "V_VP8"u8)));
        using var stream = new ShortReadStream(webm);
        MediaException unsupported = await Assert.ThrowsAsync<MediaException>(
            () => MatroskaDemuxReader.OpenAsync(stream).AsTask()).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.UnsupportedFormat, unsupported.Error.Code);
    }

    private static ValueTask TrackTiming()
    {
        var descriptor = new DemuxTrack(new DemuxTrackId(1), MediaKind.Video, "vp8", new DemuxTimeBase(1, 1_000_000_000),
            ReadOnlyMemory<byte>.Empty);
        var tracks = new Dictionary<uint, MatroskaTrack> { [1] = new(descriptor, 0, 2000, 0, 2, true) };
        byte[] block = [0x81, 0xff, 0xfe, 0x80, 42];
        MatroskaPacket[] packets = MatroskaBlock.Parse(block, new MatroskaElement(0xa3, 20, 22, 5),
            new MatroskaElement(0x1f43b675, 10, 15, null), 20, 1, 10, 1000, tracks, null, 3, 0);
        Assert.Equal<long?>(4000, packets[0].Pts);
        Assert.Equal<long?>(6000, packets[0].Duration);
        return ValueTask.CompletedTask;
    }

    private static async ValueTask EnforcesLimits()
    {
        (byte[] bytes, _) = DemuxFixtureReference.Load("laced-opus.mkv");
        foreach (DemuxLimits limits in new DemuxLimits[]
        {
            new(maxMetadataBytes: 30), new(maxPendingPacketBytes: 32), new(maxNestingDepth: 2), new(maxIndexEntries: 8),
        })
        {
            using var stream = new MemoryStream(bytes);
            MediaException error = await Assert.ThrowsAsync<MediaException>(
                () => MatroskaDemuxReader.OpenAsync(stream, demuxLimits: limits).AsTask()).ConfigureAwait(false);
            Assert.Equal(MediaErrorCode.LimitExceeded, error.Error.Code);
        }
    }

    private static async ValueTask AssertBroken(byte[] bytes)
    {
        using var stream = new ShortReadStream(bytes);
        IDemuxReader reader = await MatroskaDemuxReader.OpenAsync(stream).ConfigureAwait(false);
        MediaException error = await Assert.ThrowsAsync<MediaException>(async () =>
        {
            while (await reader.ReadPacketAsync().ConfigureAwait(false) is not null) { }
        }).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, error.Error.Code);
    }

    private static int Find(byte[] bytes, ReadOnlySpan<byte> signature, int start = 0)
    {
        int found = bytes.AsSpan(start).IndexOf(signature);
        Assert.True(found >= 0);
        return start + found;
    }

    private static SeekReference[] ReadSeeks(string fixture)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Containers", fixture + ".seeks.json");
        return JsonSerializer.Deserialize<SeekReference[]>(File.ReadAllText(path),
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }

    private sealed record SeekReference(long Target, long Start, long? FirstPresentable, string Sha256);
}
