using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Tests;

internal static class Mp4FragmentTests
{
    private const string Fixture = "fragmented-av.mp4";

    public static void Register(ICollection<(string Name, Func<ValueTask> Body)> tests)
    {
        tests.Add(("Fragmented MP4 delivers indexed and forward-only reference packets across a decode-time gap", MatchesReference));
        tests.Add(("Fragmented MP4 inherits trex defaults and continues decode time without tfdt", UsesFragmentDefaults));
        tests.Add(("Fragmented MP4 rejects invalid data offsets and truncated mdat payloads", RejectsInvalidFragments));
        tests.Add(("MP4 seeking matches independent sync positions and reports AAC preroll", SeeksMatchReference));
        tests.Add(("Ordinary MP4 can seek again after EOF", OrdinaryMp4Seeks));
    }

    private static async ValueTask MatchesReference()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load(Fixture);
        ReferencePacket[] video = reference.Packets.Where(packet => packet.NativeId == 1).ToArray();
        Assert.True(video.Zip(video.Skip(1)).Any(pair => pair.Second.Dts > pair.First.Dts + pair.First.Duration));
        Assert.True(video.Any(packet => packet.Pts < packet.Dts));

        using var indexed = new MemoryStream([0, 0, 0, .. bytes]);
        indexed.Position = 3;
        IDemuxReader seekable = await Mp4DemuxReader.OpenAsync(indexed).ConfigureAwait(false);
        Assert.True(seekable is ISeekableDemuxReader { CanSeek: true });
        await DemuxReaderTests.Match(seekable, reference).ConfigureAwait(false);

        using var forward = new ShortReadStream(bytes);
        IDemuxReader streaming = await Mp4DemuxReader.OpenAsync(forward).ConfigureAwait(false);
        Assert.True(streaming is not ISeekableDemuxReader);
        Assert.Equal((long)FindBox(bytes, "moof"u8), forward.BytesRead);
        await DemuxReaderTests.Match(streaming, reference).ConfigureAwait(false);
    }

    private static async ValueTask UsesFragmentDefaults()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load(Fixture);
        int trex = FindBox(bytes, "trex"u8);
        int tfhd = FindBox(bytes, "tfhd"u8);
        // Move video defaults to trex and encode the same base as an explicit file offset.
        // The first fragment can infer its original zero decode time.
        bytes.AsSpan(tfhd + 16, 12).CopyTo(bytes.AsSpan(trex + 20));
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(tfhd), 24);
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(tfhd + 8), 1);
        BinaryPrimitives.WriteUInt64BigEndian(bytes.AsSpan(tfhd + 16), (ulong)FindBox(bytes, "moof"u8));
        BinaryPrimitives.WriteUInt32BigEndian(bytes.AsSpan(tfhd + 24), 24);
        "free"u8.CopyTo(bytes.AsSpan(tfhd + 28));

        int lastMoof = bytes.AsSpan().LastIndexOf("moof"u8) - 4;
        int finalTfdt = FindBox(bytes, "tfdt"u8, lastMoof);
        "free"u8.CopyTo(bytes.AsSpan(finalTfdt + 4));
        using var stream = new ShortReadStream(bytes);
        await DemuxReaderTests.Match(await Mp4DemuxReader.OpenAsync(stream).ConfigureAwait(false), reference)
            .ConfigureAwait(false);
    }

    private static async ValueTask RejectsInvalidFragments()
    {
        (byte[] bytes, _) = DemuxFixtureReference.Load(Fixture);
        int run = bytes.AsSpan().LastIndexOf("trun"u8) - 4;
        var invalid = (byte[])bytes.Clone();
        int media = bytes.AsSpan().LastIndexOf("mdat"u8) - 4;
        int mediaEnd = media + (int)BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(media));
        int moof = bytes.AsSpan().LastIndexOf("moof"u8) - 4;
        Assert.True((bytes[run + 11] & 1) != 0);
        BinaryPrimitives.WriteInt32BigEndian(invalid.AsSpan(run + 16), mediaEnd - moof - 2);
        using var indexed = new MemoryStream(invalid);
        MediaException badRange = await Assert.ThrowsAsync<MediaException>(
            () => Mp4DemuxReader.OpenAsync(indexed).AsTask()).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, badRange.Error.Code);

        using var forward = new ShortReadStream(invalid);
        IDemuxReader reader = await Mp4DemuxReader.OpenAsync(forward).ConfigureAwait(false);
        MediaException badData = await Assert.ThrowsAsync<MediaException>(() => DrainAsync(reader)).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, badData.Error.Code);

        using var truncated = new ShortReadStream(bytes[..^1]);
        IDemuxReader partial = await Mp4DemuxReader.OpenAsync(truncated).ConfigureAwait(false);
        MediaException badEnd = await Assert.ThrowsAsync<MediaException>(() => DrainAsync(partial)).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, badEnd.Error.Code);
    }

    private static async Task DrainAsync(IDemuxReader reader)
    {
        while (await reader.ReadPacketAsync().ConfigureAwait(false) is not null) { }
    }

    private static async ValueTask SeeksMatchReference()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load(Fixture);
        string path = Path.Combine(AppContext.BaseDirectory, "Fixtures", "Containers", "fragmented-av.seeks.json");
        SeekReference[] seeks = JsonSerializer.Deserialize<SeekReference[]>(File.ReadAllText(path),
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
        using var stream = new MemoryStream(bytes);
        var reader = (ISeekableDemuxReader)await Mp4DemuxReader.OpenAsync(stream).ConfigureAwait(false);
        Assert.True(reader.CanSeek && seeks.Length == 2);
        ReferencePacket[] audio = reference.Packets.Where(packet => packet.NativeId == 2).ToArray();
        foreach (SeekReference target in seeks.Reverse())
        {
            IReadOnlyList<DemuxSeekPoint> points = reader.Seek(new DemuxTrackId(1), target.Target);
            Assert.Equal(new DemuxSeekPoint(new DemuxTrackId(1), target.DecodeStart, target.Target, target.FirstPresentable), points[0]);
            long audioTarget = (target.Target * 48_000 + 10_239) / 10_240;
            int audioStart = Math.Max(0, Array.FindLastIndex(audio, packet => packet.Pts <= audioTarget) - 1);
            long? firstAudio = audio.First(packet => packet.Pts >= audioTarget).Pts;
            Assert.Equal(new DemuxSeekPoint(new DemuxTrackId(2), audio[audioStart].Dts!.Value, audioTarget, firstAudio), points[1]);

            var firstByTrack = new Dictionary<uint, DemuxPacket>();
            while (firstByTrack.Count != 2 && await reader.ReadPacketAsync().ConfigureAwait(false) is { } packet)
                firstByTrack.TryAdd(packet.TrackId.NativeId, packet);
            Assert.Equal(true, firstByTrack[1].IsSync);
            Assert.Equal<long?>(target.DecodeStart, firstByTrack[1].DecodeTimestamp);
            DemuxFixtureReference.AssertHash(target.Sha256, firstByTrack[1].Payload.Span, "Incorrect video seek packet.");
            audio[audioStart].AssertMatches(firstByTrack[2], audioStart);
        }
    }

    private static async ValueTask OrdinaryMp4Seeks()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("reordered-av.mp4");
        using var stream = new MemoryStream(bytes);
        var reader = (ISeekableDemuxReader)await Mp4DemuxReader.OpenAsync(stream).ConfigureAwait(false);
        await DemuxReaderTests.Match(reader, reference).ConfigureAwait(false);
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        Assert.Throws<OperationCanceledException>(() => reader.Seek(new DemuxTrackId(1), 1, cancellation.Token));
        Assert.Equal<DemuxPacket?>(null, await reader.ReadPacketAsync().ConfigureAwait(false));
        Assert.Equal(new DemuxSeekPoint(new DemuxTrackId(1), -2048, 1, 1024), reader.Seek(new DemuxTrackId(1), 1)[0]);
        reference.Packets[0].AssertMatches((await reader.ReadPacketAsync().ConfigureAwait(false))!, 0);
        Assert.Equal<long?>(null, reader.Seek(new DemuxTrackId(1), 50_000)[0].FirstPresentable);
    }

    private static int FindBox(byte[] bytes, ReadOnlySpan<byte> name, int start = 0)
    {
        int size = bytes.AsSpan(start).IndexOf(name);
        Assert.True(size >= 4);
        return start + size - 4;
    }

    private sealed record SeekReference(long Target, long DecodeStart, long? FirstPresentable, string Sha256);
}
