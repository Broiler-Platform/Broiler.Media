using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Tests;

internal static class DemuxFixtureTests
{
    public static void Register(ICollection<(string Name, Func<ValueTask> Body)> tests)
    {
        tests.Add(("MP4 reference covers two tracks and reordered video", Mp4Reference));
        tests.Add(("Ogg reference covers multiplexing and a continued packet on short reads", OggReference));
        tests.Add(("Demux comparison detects a changed timestamp and payload", ComparisonDetectsChanges));
    }

    private static ValueTask Mp4Reference()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("reordered-av.mp4");
        Assert.Equal(MediaContainerFormat.IsoBmff, MediaContainerProbe.Detect(bytes));
        Assert.Equal(2, reference.Tracks.Length);
        ReferenceTrack video = reference.Tracks.Single(track => track.Kind == "video");
        Assert.Equal("aac", reference.Tracks.Single(track => track.Kind == "audio").CodecId);
        long?[] videoPts = reference.Packets.Where(packet => packet.Id == video.Id).Select(packet => packet.Pts).ToArray();
        Assert.True(videoPts.Length > 2 && !videoPts.SequenceEqual(videoPts.Order()), "Video presentation order must differ.");
        foreach (ReferencePacket packet in reference.Packets)
            packet.AssertPayload(bytes.AsSpan(packet.Offset!.Value, packet.Size));

        return ValueTask.CompletedTask;
    }

    private static async ValueTask OggReference()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("continued-opus.ogg");
        using var stream = new ShortReadStream(bytes);
        var reader = new OggPageReader(stream);
        var tracks = new List<DemuxTrack>();
        OggPage? previous = null;
        bool matchedSplit = false;
        while (await reader.ReadPageAsync().ConfigureAwait(false) is { } page)
        {
            if (page.Flags.HasFlag(OggPageFlags.BeginningOfStream))
            {
                Assert.True(page.Payload.Span.StartsWith("OpusHead"u8));
                tracks.Add(new(new DemuxTrackId(page.StreamSerialNumber), MediaKind.Audio, "opus",
                    new DemuxTimeBase(1, 48_000), page.Payload));
            }

            if (page.Flags.HasFlag(OggPageFlags.ContinuedPacket))
            {
                Assert.True(previous is not null);
                Assert.Equal(page.StreamSerialNumber, previous!.StreamSerialNumber);
                Assert.Equal(-1L, previous.GranulePosition);
                Assert.SequenceEqual<byte>([255], previous.SegmentTable.ToArray());
                ReadOnlySpan<byte> laces = page.SegmentTable.Span;
                int remainder = 0;
                int laceIndex = 0;
                while (laceIndex < laces.Length && laces[laceIndex] == 255)
                {
                    remainder += 255;
                    laceIndex++;
                }

                Assert.True(laceIndex < laces.Length);
                remainder += laces[laceIndex];
                byte[] joined = [.. previous.Payload.Span, .. page.Payload.Span[..remainder]];
                reference.Packets.First(packet => packet.NativeId == page.StreamSerialNumber).AssertPayload(joined);
                matchedSplit = true;
            }

            previous = page;
        }

        Assert.Equal(2, tracks.Count);
        Assert.True(tracks[0].Id != tracks[1].Id);
        Assert.True(matchedSplit);
        reference.AssertTracks(tracks);
    }

    private static ValueTask ComparisonDetectsChanges()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("reordered-av.mp4");
        DemuxPacket[] expected = reference.Packets.Select(packet => new DemuxPacket(packet.Id, packet.Dts,
            packet.Pts, packet.Duration, packet.IsSync, bytes.AsMemory(packet.Offset!.Value, packet.Size))).ToArray();
        reference.AssertPackets(expected);

        DemuxPacket original = expected[0];
        expected[0] = original with { PresentationTimestamp = original.PresentationTimestamp!.Value + 1 };
        Assert.Throws<AssertException>(() => reference.AssertPackets(expected));

        byte[] damaged = original.Payload.ToArray();
        damaged[0] ^= 1;
        expected[0] = original with { Payload = damaged };
        Assert.Throws<AssertException>(() => reference.AssertPackets(expected));
        return ValueTask.CompletedTask;
    }
}
