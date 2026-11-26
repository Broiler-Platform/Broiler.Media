using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Tests;

internal static class MatroskaMuxTests
{
    public static void Register(ICollection<(string Name, Func<ValueTask> Body)> tests)
    {
        tests.Add(("WebM muxer round-trips interleaved VP8 and Opus with cues and discard padding", RoundTripsWebm));
        tests.Add(("Matroska muxer round-trips reordered H.264 and AAC with cues", RoundTripsMatroskaAvcAac));
        tests.Add(("Matroska muxer writes valid forward-only unknown-length streams", WritesForwardOnlyStream));
        tests.Add(("Matroska muxer validates timestamp order, profile rules, cancellation, and write failures", ValidatesErrorsAndFailures));
    }

    private static async ValueTask RoundTripsWebm()
    {
        (byte[] sourceBytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("interleaved.webm");
        var muxed = new MemoryStream();
        using (var input = new MediaInput(new MemoryStream(sourceBytes), leaveOpen: false))
        {
            IDemuxReader reader = await MediaDemuxer.OpenAsync(input).ConfigureAwait(false);
            var tracks = reader.Tracks.Select(t => MuxTrackDefinition.FromDemuxTrack(t)).ToArray();
            await using MatroskaMuxWriter writer = await MatroskaMuxWriter
                .CreateAsync(muxed, tracks, new MuxOptions(MediaContainerFormat.WebM)).ConfigureAwait(false);

            while (await reader.ReadPacketAsync().ConfigureAwait(false) is { } packet)
                await writer.WritePacketAsync(packet).ConfigureAwait(false);

            await writer.CompleteAsync().ConfigureAwait(false);
        }

        byte[] outputBytes = muxed.ToArray();
        VerifyIndependentEbmlStructure(outputBytes, expectedDocType: "webm", expectKnownSizes: true, expectCues: true);

        // Round-trip through MediaDemuxer (both seekable and forward-only) and match the independent reference
        using (var roundTripInput = new MediaInput(new MemoryStream(outputBytes), leaveOpen: false))
        {
            IDemuxReader demuxer = await MediaDemuxer.OpenAsync(roundTripInput).ConfigureAwait(false);
            Assert.True(demuxer is ISeekableDemuxReader { CanSeek: true });
            await DemuxReaderTests.Match(demuxer, reference).ConfigureAwait(false);

            var seekable = (ISeekableDemuxReader)demuxer;
            IReadOnlyList<DemuxSeekPoint> seekPoints = seekable.Seek(new DemuxTrackId(1), 200_000_000);
            Assert.Equal(2, seekPoints.Count);
            DemuxPacket? firstAfterSeek = await seekable.ReadPacketAsync().ConfigureAwait(false);
            Assert.True(firstAfterSeek is not null);
        }

        using (var streamingInput = new MediaInput(new ShortReadStream(outputBytes), leaveOpen: false))
        {
            IDemuxReader streaming = await MediaDemuxer.OpenAsync(streamingInput).ConfigureAwait(false);
            await DemuxReaderTests.Match(streaming, reference).ConfigureAwait(false);
        }
    }

    private static async ValueTask RoundTripsMatroskaAvcAac()
    {
        (byte[] mp4Bytes, DemuxFixtureReference mp4Reference) = DemuxFixtureReference.Load("reordered-av.mp4");
        var originalPackets = new List<DemuxPacket>();
        IReadOnlyList<DemuxTrack> mp4Tracks;
        using (var mp4Input = new MediaInput(new MemoryStream(mp4Bytes), leaveOpen: false))
        {
            IDemuxReader reader = await MediaDemuxer.OpenAsync(mp4Input).ConfigureAwait(false);
            mp4Tracks = reader.Tracks;
            while (await reader.ReadPacketAsync().ConfigureAwait(false) is { } packet)
                originalPackets.Add(packet);
        }

        var muxed = new MemoryStream();
        long aacPrimingNs = 1024L * 1_000_000_000L / 48_000;
        var muxTracks = mp4Tracks.Select(t => MuxTrackDefinition.FromDemuxTrack(t,
            codecDelayNanoseconds: t.CodecId == "aac" ? aacPrimingNs : null)).ToArray();
        await using (MatroskaMuxWriter writer = await MatroskaMuxWriter.CreateAsync(
            muxed, muxTracks, new MuxOptions(MediaContainerFormat.Matroska, timestampScaleNanoseconds: 1_000_000)).ConfigureAwait(false))
        {
            foreach (DemuxPacket packet in originalPackets)
                await writer.WritePacketAsync(packet).ConfigureAwait(false);
            await writer.CompleteAsync().ConfigureAwait(false);
        }

        byte[] outputBytes = muxed.ToArray();
        VerifyIndependentEbmlStructure(outputBytes, expectedDocType: "matroska", expectKnownSizes: true, expectCues: true);

        using var mkvInput = new MediaInput(new MemoryStream(outputBytes), leaveOpen: false);
        IDemuxReader mkvReader = await MediaDemuxer.OpenAsync(mkvInput).ConfigureAwait(false);
        Assert.Equal(2, mkvReader.Tracks.Count);
        Assert.Equal("h264", mkvReader.Tracks[0].CodecId);
        Assert.Equal("aac", mkvReader.Tracks[1].CodecId);
        Assert.SequenceEqual(mp4Tracks[0].CodecConfiguration.ToArray(), mkvReader.Tracks[0].CodecConfiguration.ToArray());
        Assert.SequenceEqual(mp4Tracks[1].CodecConfiguration.ToArray(), mkvReader.Tracks[1].CodecConfiguration.ToArray());

        var roundTripped = new List<DemuxPacket>();
        while (await mkvReader.ReadPacketAsync().ConfigureAwait(false) is { } packet)
            roundTripped.Add(packet);

        Assert.Equal(originalPackets.Count, roundTripped.Count);
        for (int i = 0; i < originalPackets.Count; i++)
        {
            DemuxPacket expected = originalPackets[i];
            DemuxPacket actual = roundTripped[i];
            Assert.Equal(expected.TrackId, actual.TrackId);
            Assert.Equal(expected.IsSync, actual.IsSync);
            long expectedNs = ScaleToNs(expected.PresentationTimestamp!.Value, mp4Tracks[(int)expected.TrackId.NativeId - 1].TimeBase);
            Assert.True(Math.Abs(expectedNs - actual.PresentationTimestamp!.Value) <= 1_000_000,
                $"Packet {i} PTS delta exceeded 1 ms: expected {expectedNs}, actual {actual.PresentationTimestamp}.");
            Assert.Equal(Convert.ToHexStringLower(SHA256.HashData(expected.Payload.Span)),
                Convert.ToHexStringLower(SHA256.HashData(actual.Payload.Span)));
        }

        var seekable = (ISeekableDemuxReader)mkvReader;
        Assert.True(seekable.CanSeek);
        IReadOnlyList<DemuxSeekPoint> points = seekable.Seek(new DemuxTrackId(1), 0);
        Assert.Equal(2, points.Count);
        Assert.True((await seekable.ReadPacketAsync().ConfigureAwait(false)) is not null);
    }

    private static async ValueTask WritesForwardOnlyStream()
    {
        (byte[] sourceBytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("laced-opus.mkv");
        var muxed = new MemoryStream();
        using (var forwardOut = new NonSeekableWriteStream(muxed))
        using (var input = new MediaInput(new MemoryStream(sourceBytes), leaveOpen: false))
        {
            IDemuxReader reader = await MediaDemuxer.OpenAsync(input).ConfigureAwait(false);
            var tracks = reader.Tracks.Select(t => MuxTrackDefinition.FromDemuxTrack(t)).ToArray();
            await using MatroskaMuxWriter writer = await MatroskaMuxWriter
                .CreateAsync(forwardOut, tracks, new MuxOptions(MediaContainerFormat.Matroska, leaveOpen: true, maxClusterBytes: 256))
                .ConfigureAwait(false);

            while (await reader.ReadPacketAsync().ConfigureAwait(false) is { } packet)
                await writer.WritePacketAsync(packet).ConfigureAwait(false);

            await writer.CompleteAsync().ConfigureAwait(false);
        }

        byte[] outputBytes = muxed.ToArray();
        VerifyIndependentEbmlStructure(outputBytes, expectedDocType: "matroska", expectKnownSizes: false, expectCues: false);

        using var roundTripInput = new MediaInput(new ShortReadStream(outputBytes), leaveOpen: false);
        IDemuxReader roundTrip = await MediaDemuxer.OpenAsync(roundTripInput).ConfigureAwait(false);
        await DemuxReaderTests.Match(roundTrip, reference).ConfigureAwait(false);
    }

    private static async ValueTask ValidatesErrorsAndFailures()
    {
        var opusConfig = new byte[19];
        "OpusHead"u8.CopyTo(opusConfig);
        opusConfig[8] = 1;
        opusConfig[9] = 2;

        // WebM rejects H.264
        await Assert.ThrowsAsync<MediaException>(() => MatroskaMuxWriter.CreateAsync(
            new MemoryStream(),
            [new MuxTrackDefinition(new DemuxTrackId(1), MediaKind.Video, "h264", new DemuxTimeBase(1, 1000), new byte[] { 1, 2, 3 })],
            new MuxOptions(MediaContainerFormat.WebM)).AsTask()).ConfigureAwait(false);

        // Missing codec config for Opus throws InvalidData
        MediaException missingConfig = await Assert.ThrowsAsync<MediaException>(() => MatroskaMuxWriter.CreateAsync(
            new MemoryStream(),
            [new MuxTrackDefinition(new DemuxTrackId(1), MediaKind.Audio, "opus", new DemuxTimeBase(1, 1000))],
            new MuxOptions(MediaContainerFormat.WebM)).AsTask()).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, missingConfig.Error.Code);

        // Out-of-order timestamps rejected
        var track = new MuxTrackDefinition(new DemuxTrackId(1), MediaKind.Audio, "opus", new DemuxTimeBase(1, 1_000_000_000), opusConfig);
        await using (MatroskaMuxWriter writer = await MatroskaMuxWriter.CreateAsync(new MemoryStream(), [track]).ConfigureAwait(false))
        {
            await writer.WritePacketAsync(new DemuxPacket(track.Id, 20_000_000, 20_000_000, 20_000_000, true, new byte[] { 0xf8, 1 })).ConfigureAwait(false);
            MediaException orderError = await Assert.ThrowsAsync<MediaException>(() => writer.WritePacketAsync(
                new DemuxPacket(track.Id, 10_000_000, 10_000_000, 20_000_000, true, new byte[] { 0xf8, 1 })).AsTask()).ConfigureAwait(false);
            Assert.Equal(MediaErrorCode.InvalidData, orderError.Error.Code);
        }

        // Cancellation faults writer
        await using (MatroskaMuxWriter writer = await MatroskaMuxWriter.CreateAsync(new MemoryStream(), [track]).ConfigureAwait(false))
        {
            using var cts = new CancellationTokenSource();
            cts.Cancel();
            await Assert.ThrowsAsync<OperationCanceledException>(() => writer.WritePacketAsync(
                new DemuxPacket(track.Id, 0, 0, 20_000_000, true, new byte[] { 0xf8, 1 }), cts.Token).AsTask()).ConfigureAwait(false);
        }

        // Write failure wraps IOException as OutputFailed
        using var failingStream = new FailingWriteStream(failAfterWrites: 1);
        await using (MatroskaMuxWriter writer = await MatroskaMuxWriter.CreateAsync(failingStream, [track]).ConfigureAwait(false))
        {
            MediaException writeFailure = await Assert.ThrowsAsync<MediaException>(() => writer.WritePacketAsync(
                new DemuxPacket(track.Id, 0, 0, 20_000_000, true, new byte[] { 0xf8, 1 })).AsTask()).ConfigureAwait(false);
            Assert.Equal(MediaErrorCode.OutputFailed, writeFailure.Error.Code);
        }

        // LeaveOpen=false disposes underlying stream
        var ownedStream = new TrackDisposeStream();
        await using (MatroskaMuxWriter writer = await MatroskaMuxWriter.CreateAsync(
            ownedStream, [track], new MuxOptions(leaveOpen: false)).ConfigureAwait(false))
        {
            await writer.WritePacketAsync(new DemuxPacket(track.Id, 0, 0, 20_000_000, true, new byte[] { 0xf8, 1 })).ConfigureAwait(false);
            await writer.CompleteAsync().ConfigureAwait(false);
        }
        Assert.True(ownedStream.Disposed);
    }

    private static long ScaleToNs(long ticks, DemuxTimeBase timeBase) =>
        (long)((Int128)ticks * timeBase.Numerator * 1_000_000_000L / timeBase.Denominator);

    // Independent EBML/Matroska byte-level validator (does not share code with MatroskaDemuxReader).
    private static void VerifyIndependentEbmlStructure(byte[] bytes, string expectedDocType, bool expectKnownSizes, bool expectCues)
    {
        int offset = 0;
        (uint ebmlId, long? ebmlLen) = ReadElement(bytes, ref offset);
        Assert.Equal(0x1a45dfa3u, ebmlId);
        Assert.True(ebmlLen is > 0);
        int ebmlEnd = offset + (int)ebmlLen!.Value;
        string? docType = null;
        while (offset < ebmlEnd)
        {
            (uint childId, long? childLen) = ReadElement(bytes, ref offset);
            Assert.True(childLen is not null);
            if (childId == 0x4282)
                docType = Encoding.ASCII.GetString(bytes, offset, (int)childLen!.Value);
            offset += (int)childLen!.Value;
        }
        Assert.Equal(expectedDocType, docType);

        (uint segId, long? segLen) = ReadElement(bytes, ref offset);
        Assert.Equal(0x18538067u, segId);
        Assert.Equal(expectKnownSizes, segLen is not null);
        if (segLen is long knownSegLen)
            Assert.Equal(bytes.Length, offset + knownSegLen);

        bool sawInfo = false, sawTracks = false, sawCluster = false, sawCues = false;
        while (offset < bytes.Length)
        {
            (uint childId, long? childLen) = ReadElement(bytes, ref offset);
            if (childId == 0x1549a966u) { sawInfo = true; offset += (int)childLen!.Value; }
            else if (childId == 0x1654ae6bu) { sawTracks = true; offset += (int)childLen!.Value; }
            else if (childId == 0x1c53bb6bu) { sawCues = true; offset += (int)childLen!.Value; }
            else if (childId == 0x1f43b675u)
            {
                sawCluster = true;
                Assert.Equal(expectKnownSizes, childLen is not null);
                int clusterEnd = childLen is long len ? offset + (int)len : bytes.Length;
                while (offset < clusterEnd)
                {
                    (uint itemId, long? itemLen) = ReadElement(bytes, ref offset);
                    if (itemId is 0x1f43b675u or 0x1c53bb6bu)
                    {
                        // Rewind unknown-length cluster before sibling
                        offset -= HeaderWidth(bytes, offset, itemId);
                        break;
                    }
                    Assert.True(itemLen is not null);
                    offset += (int)itemLen!.Value;
                }
            }
            else
            {
                Assert.True(childLen is not null);
                offset += (int)childLen!.Value;
            }
        }
        Assert.True(sawInfo && sawTracks && sawCluster);
        Assert.Equal(expectCues, sawCues);
    }

    private static int HeaderWidth(byte[] bytes, int currentOffset, uint id)
    {
        int idWidth = id <= 0xff ? 1 : id <= 0xffff ? 2 : id <= 0xffffff ? 3 : 4;
        // Back up by idWidth + sizeWidth (unknown size is 8 bytes)
        for (int back = idWidth + 1; back <= Math.Min(idWidth + 8, currentOffset); back++)
        {
            int pos = currentOffset - back;
            int probe = pos;
            (uint parsedId, _) = ReadElement(bytes, ref probe);
            if (parsedId == id && probe == currentOffset)
                return back;
        }
        return idWidth + 1;
    }

    private static (uint Id, long? Size) ReadElement(byte[] bytes, ref int offset)
    {
        uint id = (uint)ReadRawVint(bytes, ref offset, preserveMarker: true);
        (ulong rawSize, int sizeWidth) = ReadRawVintWithWidth(bytes, ref offset, preserveMarker: false);
        ulong max = (1UL << (sizeWidth * 7)) - 1;
        return (id, rawSize == max ? null : (long)rawSize);
    }

    private static ulong ReadRawVint(byte[] bytes, ref int offset, bool preserveMarker) =>
        ReadRawVintWithWidth(bytes, ref offset, preserveMarker).Value;

    private static (ulong Value, int Width) ReadRawVintWithWidth(byte[] bytes, ref int offset, bool preserveMarker)
    {
        byte first = bytes[offset];
        int width = 1;
        byte mask = 0x80;
        while ((first & mask) == 0)
        {
            mask >>= 1;
            width++;
        }
        ulong value = preserveMarker ? first : (ulong)(first & (mask - 1));
        for (int i = 1; i < width; i++)
            value = (value << 8) | bytes[offset + i];
        offset += width;
        return (value, width);
    }

    private sealed class NonSeekableWriteStream(Stream inner) : Stream
    {
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() => inner.Flush();
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => inner.Write(buffer, offset, count);
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default) =>
            inner.WriteAsync(buffer, cancellationToken);
    }

    private sealed class FailingWriteStream(int failAfterWrites) : Stream
    {
        private int _writes;
        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override void Flush() { }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count)
        {
            if (_writes++ >= failAfterWrites)
                throw new IOException("Simulated disk full.");
        }
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            Write(Array.Empty<byte>(), 0, 0);
            return ValueTask.CompletedTask;
        }
    }

    private sealed class TrackDisposeStream : MemoryStream
    {
        public bool Disposed { get; private set; }
        protected override void Dispose(bool disposing)
        {
            Disposed = true;
            base.Dispose(disposing);
        }
    }
}
