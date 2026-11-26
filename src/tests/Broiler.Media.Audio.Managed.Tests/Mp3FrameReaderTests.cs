using System;
using System.Buffers.Binary;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers.Mp3;

namespace Broiler.Media.Audio.Managed.Tests;

internal static class Mp3FrameReaderTests
{
    public static ValueTask ParsesLayerIIIHeaders()
    {
        (Mp3Version Version, int[] Rates, int Samples, int StereoSideLength, int MonoSideLength)[] versions =
        [
            (Mp3Version.Mpeg1, [44_100, 48_000, 32_000], 1152, 32, 17),
            (Mp3Version.Mpeg2, [22_050, 24_000, 16_000], 576, 17, 9),
            (Mp3Version.Mpeg25, [11_025, 12_000, 8_000], 576, 17, 9),
        ];

        foreach (var (version, rates, samples, stereoSideLength, monoSideLength) in versions)
        {
            for (int index = 0; index < rates.Length; index++)
            {
                byte[] bytes = Header(version, 8, index, Mp3ChannelMode.JointStereo, padding: true, crc: true, extension: 3);
                Assert.True(Mp3FrameHeader.TryParse(bytes, out Mp3FrameHeader stereo));
                int bitrate = version == Mp3Version.Mpeg1 ? 112 : 64;
                Assert.Equal(version, stereo.Version);
                Assert.Equal(3, stereo.Layer);
                Assert.Equal(8, stereo.BitrateIndex);
                Assert.Equal(index, stereo.SampleRateIndex);
                Assert.Equal(rates[index], stereo.SampleRate);
                Assert.Equal<int?>(bitrate, stereo.BitrateKbps);
                Assert.Equal<int?>((samples == 1152 ? 144 : 72) * bitrate * 1000 / rates[index] + 1, stereo.FrameLength);
                Assert.Equal(1, stereo.Padding);
                Assert.Equal(samples, stereo.SamplesPerFrame);
                Assert.Equal(2, stereo.Channels);
                Assert.Equal(Mp3ChannelMode.JointStereo, stereo.ChannelMode);
                Assert.Equal(3, stereo.ModeExtension);
                Assert.True(stereo.HasCrc);
                Assert.Equal(6, stereo.SideInformationOffset);
                Assert.Equal(stereoSideLength, stereo.SideInformationLength);
                Assert.Equal(6 + stereoSideLength, stereo.MainDataOffset);

                Assert.True(Mp3FrameHeader.TryParse(Header(version, 0, index, Mp3ChannelMode.Mono), out Mp3FrameHeader mono));
                Assert.Equal(1, mono.Channels);
                Assert.Equal(Mp3ChannelMode.Mono, mono.ChannelMode);
                Assert.False(mono.HasCrc);
                Assert.Equal(4, mono.SideInformationOffset);
                Assert.Equal(monoSideLength, mono.SideInformationLength);
                Assert.True(mono.IsFreeFormat);
                Assert.Equal<int?>(null, mono.FrameLength);
                Assert.Equal<int?>(null, mono.BitrateKbps);
            }
        }

        Span<byte> bytesToReject = stackalloc byte[4];
        foreach (uint invalid in new uint[] { 0x7ffb50c4, 0xffeb50c4, 0xfffd50c4, 0xfff950c4, 0xfffbf0c4, 0xfffb5cc4, 0xfffb50c6 })
        {
            BinaryPrimitives.WriteUInt32BigEndian(bytesToReject, invalid);
            Assert.False(Mp3FrameHeader.TryParse(bytesToReject, out _), $"Accepted reserved or non-Layer III header 0x{invalid:x8}.");
        }

        Assert.False(Mp3FrameHeader.TryParse([0xff, 0xfb, 0x50], out _));
        return ValueTask.CompletedTask;
    }

    public static async ValueTask ReadsReferenceFrameOffsets()
    {
        byte[] fixture = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Mp3", "mpeg1-mono-long.mp3"));
        using var stream = new MemoryStream(fixture);
        var reader = new Mp3FrameReader(stream, MediaLimits.Default);
        int[] offsets = [0, 208, 417, 626, 835, 1044];

        for (int i = 0; i < offsets.Length - 1; i++)
        {
            int length = offsets[i + 1] - offsets[i];
            Mp3Frame frame = await ReadExpectedFrame(reader, offsets[i], length).ConfigureAwait(false);
            Assert.Equal(44_100, frame.Header.SampleRate);
            Assert.Equal(1, frame.Header.Channels);
            Assert.Equal(17, frame.SideInformation.Length);
            Assert.Equal(length - 21, frame.MainData.Length);
            Assert.BytesEqual(fixture.AsSpan(offsets[i], length), frame.Bytes.Span);
        }

        Assert.True(await reader.ReadFrameAsync().ConfigureAwait(false) is null);
    }

    public static async ValueTask ReadsVariableBitrateAfterFalseSync()
    {
        byte[] first = Frame(Header(Mp3Version.Mpeg1, 5, 0, Mp3ChannelMode.DualChannel, crc: true), 208);
        byte[] second = Frame(Header(Mp3Version.Mpeg1, 9, 0, Mp3ChannelMode.Stereo, padding: true), 418);
        first[4] = 0xab;
        first[5] = 0xcd;
        first[6] = 0xef;
        byte[] junk = [0xff, 0xfb, 0x90, 0xc4, 0x22, 0x33];
        byte[] input = [.. junk, .. first, .. second];

        MediaProbeResult result = Mp3FrameProbe.Probe(input);
        Assert.Equal(MediaProbeConfidence.High, result.Confidence);
        Assert.Equal<long?>(junk.Length + first.Length + 4, result.BytesConsumed);

        using var stream = new ShortReadStream(input, 3);
        var reader = new Mp3FrameReader(stream, MediaLimits.Default);
        Mp3Frame frame = await ReadExpectedFrame(reader, junk.Length, 208).ConfigureAwait(false);
        Assert.True(frame.Header.HasCrc);
        Assert.Equal(2, frame.Header.Channels);
        Assert.Equal(Mp3ChannelMode.DualChannel, frame.Header.ChannelMode);
        Assert.Equal<int?>(64, frame.Header.BitrateKbps);
        Assert.Equal(170, frame.MainData.Length);
        Assert.Equal((byte)0xef, frame.SideInformation.Span[0]);
        Assert.BytesEqual([0xab, 0xcd], frame.Bytes.Span.Slice(4, 2));

        frame = await ReadExpectedFrame(reader, junk.Length + first.Length, 418).ConfigureAwait(false);
        Assert.Equal<int?>(128, frame.Header.BitrateKbps);
        Assert.Equal(382, frame.MainData.Length);
        Assert.True(await reader.ReadFrameAsync().ConfigureAwait(false) is null);
    }

    public static async ValueTask InfersFreeFormatPaddingAndRejectsFalseSpacing()
    {
        byte[] first = Frame(Header(Mp3Version.Mpeg2, 0, 0, Mp3ChannelMode.Mono, padding: true), 121);
        byte[] second = Frame(Header(Mp3Version.Mpeg2, 0, 0, Mp3ChannelMode.Mono), 120);
        byte[] third = Frame(Header(Mp3Version.Mpeg2, 0, 0, Mp3ChannelMode.Mono, padding: true), 121);
        second.AsSpan(0, 4).CopyTo(first.AsSpan(44));
        byte[] input = [.. first, .. second, .. third];

        Assert.Equal(MediaProbeConfidence.High, Mp3FrameProbe.Probe(input).Confidence);
        Assert.Equal(MediaProbeConfidence.Medium, Mp3FrameProbe.Probe(input.AsSpan(0, 241)).Confidence);

        using var stream = new ShortReadStream(input, 5);
        var reader = new Mp3FrameReader(stream, MediaLimits.Default);
        Mp3Frame frame = await ReadExpectedFrame(reader, 0, 121).ConfigureAwait(false);
        Assert.True(frame.Header.IsFreeFormat);
        Assert.Equal(22_050, frame.Header.SampleRate);
        Assert.Equal(576, frame.Header.SamplesPerFrame);
        Assert.Equal(108, frame.MainData.Length);
        await ReadExpectedFrame(reader, 121, 120).ConfigureAwait(false);
        await ReadExpectedFrame(reader, 241, 121).ConfigureAwait(false);
        Assert.True(await reader.ReadFrameAsync().ConfigureAwait(false) is null);

        using var twoFrames = new MemoryStream(input, 0, 241);
        var twoFrameReader = new Mp3FrameReader(twoFrames, MediaLimits.Default);
        await ReadExpectedFrame(twoFrameReader, 0, 121).ConfigureAwait(false);
        await ReadExpectedFrame(twoFrameReader, 121, 120).ConfigureAwait(false);
        Assert.True(await twoFrameReader.ReadFrameAsync().ConfigureAwait(false) is null);
        await AssertReadErrorAsync(first, MediaErrorCode.InvalidData).ConfigureAwait(false);

        // Three maximum-size frames exercise lookahead and buffer compaction.
        int maximum = Mp3FrameProbe.MaxFreeBaseLength + 1;
        byte[] largest = Frame(Header(Mp3Version.Mpeg1, 0, 2, Mp3ChannelMode.Mono, padding: true), maximum);
        using var maximumStream = new ShortReadStream([.. largest, .. largest, .. largest], 177);
        var maximumReader = new Mp3FrameReader(maximumStream, MediaLimits.Default);
        await ReadExpectedFrame(maximumReader, 0, maximum).ConfigureAwait(false);
        await ReadExpectedFrame(maximumReader, maximum, maximum).ConfigureAwait(false);
        await ReadExpectedFrame(maximumReader, 2 * maximum, maximum).ConfigureAwait(false);
        Assert.True(await maximumReader.ReadFrameAsync().ConfigureAwait(false) is null);
        Assert.True(maximumStream.LargestRequest <= Mp3FrameProbe.MaxLookahead);
    }

    public static async ValueTask HandlesId3AndProbeConfidence()
    {
        byte[] frame = Frame(Header(Mp3Version.Mpeg1, 5, 0, Mp3ChannelMode.Mono), 208);
        byte[] leading = Id3v2(4, frame.Length, footer: true);
        int leadingLength = leading.Length;
        frame.CopyTo(leading, 10);

        Assert.Equal(MediaProbeConfidence.Low, Mp3FrameProbe.Probe(frame.AsSpan(0, 4)).Confidence);
        Assert.Equal(MediaProbeConfidence.Medium, Mp3FrameProbe.Probe(frame).Confidence);
        Assert.Equal(MediaProbeConfidence.None, Mp3FrameProbe.Probe(leading).Confidence);
        Assert.Equal(MediaProbeConfidence.None, Mp3FrameProbe.Probe(leading.AsSpan(0, 100)).Confidence);
        Assert.Equal(MediaProbeConfidence.Medium, Mp3FrameProbe.Probe([.. leading, .. frame]).Confidence);

        byte[] trailing = Id3v2(4, 50, footer: true);
        var id3v1 = new byte[128];
        "TAG"u8.CopyTo(id3v1);
        byte[] input = [.. leading, .. frame, .. trailing, .. id3v1];
        using var stream = new ShortReadStream(input, 7);
        var reader = new Mp3FrameReader(stream, new MediaLimits(maxEncodedBytes: input.Length));
        await ReadExpectedFrame(reader, leadingLength, frame.Length).ConfigureAwait(false);
        Assert.True(await reader.ReadFrameAsync().ConfigureAwait(false) is null);
        Assert.Equal(input.Length, stream.BytesRead);

        using var v22 = new MemoryStream([.. Id3v2(2, 0), .. Id3v2(3, 0), .. frame]);
        var v22Reader = new Mp3FrameReader(v22, MediaLimits.Default);
        await ReadExpectedFrame(v22Reader, 20, frame.Length).ConfigureAwait(false);
        Assert.True(await v22Reader.ReadFrameAsync().ConfigureAwait(false) is null);
    }

    public static async ValueTask RejectsTruncationAndInvalidBoundaries()
    {
        byte[] frame = Frame(Header(Mp3Version.Mpeg1, 5, 0, Mp3ChannelMode.Mono), 208);
        await AssertReadErrorAsync(frame[..3], MediaErrorCode.InvalidData).ConfigureAwait(false);
        await AssertReadErrorAsync(frame[..^1], MediaErrorCode.InvalidData).ConfigureAwait(false);
        await AssertReadErrorAsync([.. frame, .. frame[..^1]], MediaErrorCode.InvalidData, 208).ConfigureAwait(false);
        await AssertReadErrorAsync([.. frame, .. frame, 0xff, 0xfb], MediaErrorCode.InvalidData, 416).ConfigureAwait(false);
        await AssertReadErrorAsync([.. frame, .. frame, 0x78, 0x79, 0x7a, 0x00], MediaErrorCode.InvalidData, 416).ConfigureAwait(false);
        await AssertReadErrorAsync([.. frame, .. frame, .. Header(Mp3Version.Mpeg2, 5, 0, Mp3ChannelMode.Mono)],
            MediaErrorCode.InvalidData, 416).ConfigureAwait(false);
        await AssertReadErrorAsync("ID3"u8.ToArray(), MediaErrorCode.InvalidData, 0).ConfigureAwait(false);
        await AssertReadErrorAsync(Id3v2(4, 12)[..^2], MediaErrorCode.InvalidData).ConfigureAwait(false);
        await AssertReadErrorAsync([.. frame, .. "TAG"u8], MediaErrorCode.InvalidData).ConfigureAwait(false);
        await AssertReadErrorAsync([.. frame, .. Id3v2(4, 12, footer: true)[..^1]], MediaErrorCode.InvalidData).ConfigureAwait(false);

        byte[] badFooter = Id3v2(4, 12, footer: true);
        badFooter[^1]++;
        await AssertReadErrorAsync(badFooter, MediaErrorCode.InvalidData, 22).ConfigureAwait(false);
        byte[] invalidSize = Id3v2(3, 0);
        invalidSize[6] = 128;
        await AssertReadErrorAsync(invalidSize, MediaErrorCode.InvalidData, 0).ConfigureAwait(false);
    }

    public static async ValueTask BoundsLookaheadAndTagReads()
    {
        byte[] maximumTagHeader = [.. "ID3"u8, 3, 0, 0, 127, 127, 127, 127];
        using var enormous = new ShortReadStream(maximumTagHeader, 2);
        var enormousReader = new Mp3FrameReader(enormous, new MediaLimits(maxEncodedBytes: 1024));
        MediaException excessive = await Assert.ThrowsAsync<MediaException>(() => DrainAsync(enormousReader)).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.LimitExceeded, excessive.Error.Code);
        Assert.Equal(10, enormous.BytesRead);

        byte[] frame = Frame(Header(Mp3Version.Mpeg1, 5, 0, Mp3ChannelMode.Mono), 208);
        byte[] tag = Id3v2(3, 30_001);
        using var longTag = new ShortReadStream([.. tag, .. frame], 97);
        var reader = new Mp3FrameReader(longTag, new MediaLimits(maxProbeBytes: 16));
        await ReadExpectedFrame(reader, tag.Length, 208).ConfigureAwait(false);
        Assert.True(await reader.ReadFrameAsync().ConfigureAwait(false) is null);
        Assert.True(longTag.LargestRequest <= Mp3FrameProbe.MaxLookahead);

        byte[] input = [.. tag, .. frame];
        MediaLimits oneByteShort = new(maxEncodedBytes: input.Length - 1);
        await AssertReadErrorAsync(input, MediaErrorCode.LimitExceeded, oneByteShort.MaxEncodedBytes, oneByteShort).ConfigureAwait(false);

        using var unsynchronized = new ShortReadStream(new byte[16_384], 7);
        var unsynchronizedReader = new Mp3FrameReader(unsynchronized, new MediaLimits(maxProbeBytes: 32));
        MediaException scan = await Assert.ThrowsAsync<MediaException>(() => DrainAsync(unsynchronizedReader)).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.LimitExceeded, scan.Error.Code);
        Assert.Equal<long?>(32, scan.Error.ByteOffset);
        Assert.Equal(35, unsynchronized.BytesRead);

        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => unsynchronizedReader.ReadFrameAsync(cancellation.Token).AsTask()).ConfigureAwait(false);
    }

    private static async Task<Mp3Frame> ReadExpectedFrame(Mp3FrameReader reader, long offset, int length)
    {
        Mp3Frame? frame = await reader.ReadFrameAsync().ConfigureAwait(false);
        Assert.True(frame is not null, $"Expected MP3 frame at byte {offset}.");
        Assert.Equal(offset, frame!.Offset);
        Assert.Equal(length, frame.Bytes.Length);
        return frame;
    }

    private static async Task AssertReadErrorAsync(byte[] input, MediaErrorCode code, long? offset = null, MediaLimits? limits = null)
    {
        using var stream = new ShortReadStream(input, 9);
        var reader = new Mp3FrameReader(stream, limits ?? MediaLimits.Default);
        MediaException exception = await Assert.ThrowsAsync<MediaException>(() => DrainAsync(reader)).ConfigureAwait(false);
        Assert.Equal(code, exception.Error.Code);
        if (offset.HasValue)
            Assert.Equal(offset, exception.Error.ByteOffset);
    }

    private static async Task DrainAsync(Mp3FrameReader reader)
    {
        while (await reader.ReadFrameAsync().ConfigureAwait(false) is not null)
        {
        }
    }

    private static byte[] Header(Mp3Version version, int bitrate, int rate, Mp3ChannelMode mode,
        bool padding = false, bool crc = false, int extension = 0) =>
        [0xff, (byte)(0xe2 | ((int)version << 3) | (crc ? 0 : 1)),
            (byte)((bitrate << 4) | (rate << 2) | (padding ? 2 : 0)), (byte)(((int)mode << 6) | (extension << 4))];

    private static byte[] Frame(byte[] header, int length)
    {
        var frame = new byte[length];
        header.CopyTo(frame, 0);
        return frame;
    }

    private static byte[] Id3v2(int version, int size, bool footer = false)
    {
        var tag = new byte[10 + size + (footer ? 10 : 0)];
        "ID3"u8.CopyTo(tag);
        tag[3] = (byte)version;
        tag[5] = footer ? (byte)0x10 : (byte)0;
        for (int index = 9; index >= 6; index--)
        {
            tag[index] = (byte)(size & 127);
            size >>= 7;
        }

        if (footer)
        {
            tag.AsSpan(0, 10).CopyTo(tag.AsSpan(tag.Length - 10));
            "3DI"u8.CopyTo(tag.AsSpan(tag.Length - 10));
        }

        return tag;
    }

    private sealed class ShortReadStream(byte[] data, int chunkSize) : Stream
    {
        public int BytesRead { get; private set; }
        public int LargestRequest { get; private set; }
        public override bool CanRead => true;
        public override bool CanSeek => false;
        public override bool CanWrite => false;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            LargestRequest = Math.Max(LargestRequest, buffer.Length);
            int count = Math.Min(Math.Min(buffer.Length, chunkSize), data.Length - BytesRead);
            data.AsSpan(BytesRead, count).CopyTo(buffer.Span);
            BytesRead += count;
            return ValueTask.FromResult(count);
        }

        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override void Flush() => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();
        public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();
    }
}
