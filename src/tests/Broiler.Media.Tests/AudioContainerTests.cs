using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Tests;

internal static class AudioContainerTests
{
    public static void Register(ICollection<(string Name, Func<ValueTask> Body)> tests)
    {
        tests.Add(("RF64 uses ds64 table entries to skip a sparse chunk beyond 4 GiB", SparseRf64));
        tests.Add(("Native FLAC metadata and CRC-validated packets match reference frames", NativeFlac));
        tests.Add(("Ogg FLAC mapping delivers CRC-validated frames with matching granules", OggFlac));
    }

    private static async ValueTask SparseRf64()
    {
        long junkSize = (long)uint.MaxValue + 3;
        long dataOffset = 68 + junkSize;
        byte[] prefix = new byte[68];
        "RF64"u8.CopyTo(prefix);
        prefix.AsSpan(4, 4).Fill(0xff);
        "WAVEds64"u8.CopyTo(prefix.AsSpan(8));
        BinaryPrimitives.WriteUInt32LittleEndian(prefix.AsSpan(16), 40);
        BinaryPrimitives.WriteUInt64LittleEndian(prefix.AsSpan(20), (ulong)dataOffset + 4);
        BinaryPrimitives.WriteUInt64LittleEndian(prefix.AsSpan(28), 4);
        BinaryPrimitives.WriteUInt64LittleEndian(prefix.AsSpan(36), 2);
        BinaryPrimitives.WriteUInt32LittleEndian(prefix.AsSpan(44), 1);
        "JUNK"u8.CopyTo(prefix.AsSpan(48));
        BinaryPrimitives.WriteUInt64LittleEndian(prefix.AsSpan(52), (ulong)junkSize);
        "JUNK"u8.CopyTo(prefix.AsSpan(60));
        prefix.AsSpan(64, 4).Fill(0xff);
        byte[] data = [.. "data"u8, 255, 255, 255, 255, 3, 4, 5, 6];
        using var stream = new SparseInput(prefix, dataOffset, data);
        var limits = new MediaLimits(maxEncodedBytes: stream.Length);
        RiffReader reader = await RiffReader.OpenAsync(stream, limits).ConfigureAwait(false);
        Assert.Equal<long?>(2, reader.DeclaredSampleFrames);
        RiffChunk junk = (await reader.ReadChunkAsync().ConfigureAwait(false))!.Value;
        Assert.Equal(junkSize, junk.PayloadLength);
        RiffChunk chunk = (await reader.ReadChunkAsync().ConfigureAwait(false))!.Value;
        Assert.Equal(dataOffset, chunk.HeaderOffset);
        byte[] pcm = new byte[4];
        await reader.ReadPayloadExactlyAsync(pcm).ConfigureAwait(false);
        Assert.SequenceEqual<byte>([3, 4, 5, 6], pcm);
        Assert.Equal<RiffChunk?>(null, await reader.ReadChunkAsync().ConfigureAwait(false));

        prefix.AsSpan(44, 4).Fill(0xff);
        using var bad = new SparseInput(prefix, dataOffset, data);
        MediaException error = await Assert.ThrowsAsync<MediaException>(() => RiffReader.OpenAsync(bad, limits).AsTask())
            .ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, error.Error.Code);
    }

    private static async ValueTask NativeFlac()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("stereo.flac");
        using var stream = new ShortReadStream(bytes);
        FlacDemuxReader reader = await FlacDemuxReader.OpenAsync(stream).ConfigureAwait(false);
        FlacStreamMetadata metadata = reader.Metadata;
        Assert.Equal(48_000, metadata.StreamInfo.SampleRate);
        Assert.Equal(2, metadata.StreamInfo.Channels);
        Assert.Equal(16, metadata.StreamInfo.BitsPerSample);
        Assert.Equal(6240L, metadata.StreamInfo.TotalSamples);
        Assert.True(metadata.Comments.Contains("TITLE=Broiler FLAC", StringComparer.OrdinalIgnoreCase));
        Assert.Equal(reference.Packets.Length, metadata.SeekPoints.Count);
        long offset = 0;
        for (int i = 0; i < reference.Packets.Length; i++)
        {
            ReferencePacket packet = reference.Packets[i];
            Assert.Equal(new FlacSeekPoint(packet.Pts!.Value, offset, (int)packet.Duration!.Value), metadata.SeekPoints[i]);
            offset += packet.Size;
        }
        await DemuxReaderTests.Match(reader, reference).ConfigureAwait(false);

        using var limited = new MemoryStream(bytes);
        FlacDemuxReader small = await FlacDemuxReader.OpenAsync(limited, demuxLimits: new DemuxLimits(maxPendingPacketBytes: 16))
            .ConfigureAwait(false);
        MediaException failure = await Assert.ThrowsAsync<MediaException>(() => small.ReadPacketAsync().AsTask())
            .ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.LimitExceeded, failure.Error.Code);
    }

    private static async ValueTask OggFlac()
    {
        (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load("stereo-flac.ogg");
        using var stream = new ShortReadStream(bytes);
        IDemuxReader reader = await OggDemuxReader.OpenAsync(stream).ConfigureAwait(false);
        await DemuxReaderTests.Match(reader, reference).ConfigureAwait(false);
    }

    private sealed class SparseInput(byte[] prefix, long suffixOffset, byte[] suffix) : Stream
    {
        public override bool CanRead => true;
        public override bool CanSeek => true;
        public override bool CanWrite => false;
        public override long Length => suffixOffset + suffix.Length;
        public override long Position { get; set; }
        public override long Seek(long offset, SeekOrigin origin)
        {
            Position = origin == SeekOrigin.Current ? Position + offset : origin == SeekOrigin.Begin ? offset : Length + offset;
            return Position;
        }
        public override int Read(byte[] buffer, int offset, int count) => Read(buffer.AsSpan(offset, count));
        public override int Read(Span<byte> buffer)
        {
            int count = (int)Math.Min(buffer.Length, Length - Position);
            for (int i = 0; i < count; i++, Position++)
                buffer[i] = Position < prefix.Length ? prefix[(int)Position] :
                    Position >= suffixOffset ? suffix[(int)(Position - suffixOffset)] : (byte)0;
            return count;
        }
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return ValueTask.FromResult(Read(buffer.Span));
        }
        public override void Flush() => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
