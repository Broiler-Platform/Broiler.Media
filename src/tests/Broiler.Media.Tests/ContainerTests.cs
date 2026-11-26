using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Tests;

internal static class ContainerTests
{
    public static void Register(ICollection<(string Name, Func<ValueTask> Body)> tests)
    {
        tests.Add(("Container probing distinguishes formats and respects the prefix budget", ProbeRecognizesFormats));
        tests.Add(("RIFF reads short fragments and skips odd chunk padding", RiffTraversesChunks));
        tests.Add(("RIFF rejects chunks that overrun their form", RiffRejectsCrossingBoundary));
        tests.Add(("ISO BMFF reads extended UUID boxes and a final size-zero box", BmffTraversesBoxes));
        tests.Add(("ISO BMFF distinguishes truncated data, budget exhaustion, and EOF", BmffEnforcesBounds));
        tests.Add(("Ogg verifies its checksum before returning a complete page", OggVerifiesPage));
        tests.Add(("FLAC metadata stops at the first frame and rejects duplicate STREAMINFO", FlacTraversesMetadata));
    }

    private static ValueTask ProbeRecognizesFormats()
    {
        Assert.Equal(MediaContainerFormat.Wave, MediaContainerProbe.Detect(RiffBytes("WAVE"u8)));
        Assert.Equal(MediaContainerFormat.WebP, MediaContainerProbe.Detect(RiffBytes("WEBP"u8)));
        Assert.Equal(MediaContainerFormat.Riff, MediaContainerProbe.Detect(RiffBytes("AVI "u8)));
        Assert.Equal(MediaContainerFormat.Unknown, MediaContainerProbe.Detect("RIFF\0\0\0\0WAVE"u8));
        Assert.Equal(MediaContainerFormat.Unknown,
            MediaContainerProbe.Detect(RiffBytes("WAVE"u8), new MediaLimits(maxProbeBytes: 11)));

        byte[] bmff = [0, 0, 0, 8, .. "free"u8, 0, 0, 0, 1, .. "ftyp"u8, 0, 0, 0, 0, 0, 0, 0, 24, .. "isom"u8];
        Assert.True(IsoBmffReader.TryProbeFileType(bmff, out FourCc brand, out int bytes));
        Assert.Equal("isom", brand.ToString());
        Assert.Equal(bmff.Length, bytes);
        Assert.Equal(MediaContainerFormat.IsoBmff, MediaContainerProbe.Detect(bmff));
        bmff[23] = 23;
        Assert.False(IsoBmffReader.TryProbeFileType(bmff, out _, out _));

        Assert.Equal(MediaContainerFormat.WebM,
            MediaContainerProbe.Detect([0x1a, 0x45, 0xdf, 0xa3, 0x87, 0x42, 0x82, 0x84, .. "webm"u8]));
        Assert.Equal(MediaContainerFormat.Matroska,
            MediaContainerProbe.Detect([0x1a, 0x45, 0xdf, 0xa3, 0x8e, 0xec, 0x81, 0, 0x42, 0x82, 0x88, .. "matroska"u8]));
        Assert.Equal(MediaContainerFormat.Ebml,
            MediaContainerProbe.Detect([0x1a, 0x45, 0xdf, 0xa3, 0x83, 0x42, 0x82, 0x84, .. "webm"u8]));
        Assert.True(EbmlElementHeader.TryParse([0x18, 0x53, 0x80, 0x67, 0x01, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff, 0xff],
            out EbmlElementHeader element));
        Assert.Equal(0x18538067u, element.Id);
        Assert.Equal(12, element.HeaderLength);
        Assert.Equal<long?>(null, element.PayloadLength);
        Assert.False(EbmlElementHeader.TryParse([0x40, 0x01, 0x80], out _));

        Assert.Equal(MediaContainerFormat.Ogg, MediaContainerProbe.Detect(OggBytes()));
        Assert.Equal(MediaContainerFormat.Flac, MediaContainerProbe.Detect("fLaC\0\0\0\x22"u8));
        var mp3 = new byte[417 * 2];
        byte[] header = [0xff, 0xfb, 0x90, 0x00];
        header.CopyTo(mp3, 0);
        header.CopyTo(mp3, 417);
        Assert.Equal(MediaContainerFormat.Mp3, MediaContainerProbe.Detect(mp3));
        Assert.Equal(MediaContainerFormat.Unknown, MediaContainerProbe.Detect("ID3\x04\0\0\0\0\0\0"u8));
        return ValueTask.CompletedTask;
    }

    private static async ValueTask RiffTraversesChunks()
    {
        byte[] riff = RiffBytes("WAVE"u8);
        using var stream = new ShortReadStream(riff);
        var reader = await RiffReader.OpenAsync(stream).ConfigureAwait(false);
        Assert.Equal("WAVE", reader.FormType.ToString());
        RiffChunk first = (await reader.ReadChunkAsync().ConfigureAwait(false))!.Value;
        Assert.Equal("JUNK", first.Type.ToString());
        Assert.Equal(12L, first.HeaderOffset);
        Assert.Equal(3L, first.PayloadLength);

        var leadingByte = new byte[1];
        await reader.ReadPayloadExactlyAsync(leadingByte).ConfigureAwait(false);
        Assert.Equal((byte)1, leadingByte[0]);
        RiffChunk data = (await reader.ReadChunkAsync().ConfigureAwait(false))!.Value;
        Assert.Equal("data", data.Type.ToString());
        Assert.Equal(24L, data.HeaderOffset);
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => reader.ReadPayloadExactlyAsync(new byte[3]).AsTask()).ConfigureAwait(false);
        var payload = new byte[2];
        await reader.ReadPayloadExactlyAsync(payload).ConfigureAwait(false);
        Assert.SequenceEqual<byte>([4, 5], payload);
        Assert.Equal<RiffChunk?>(null, await reader.ReadChunkAsync().ConfigureAwait(false));
        Assert.Equal(34L, reader.Offset);
        Assert.Equal(99, stream.ReadByte());
    }

    private static async ValueTask RiffRejectsCrossingBoundary()
    {
        byte[] bytes = RiffBytes("WAVE"u8);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4), 15);
        using var stream = new MemoryStream(bytes);
        var reader = await RiffReader.OpenAsync(stream).ConfigureAwait(false);
        MediaException crossing = await Assert.ThrowsAsync<MediaException>(() => reader.ReadChunkAsync().AsTask())
            .ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, crossing.Error.Code);
        Assert.Equal<long?>(12, crossing.Error.ByteOffset);
        Assert.Equal(20L, stream.Position);

        using var large = new MemoryStream("RIFF\0\x01\0\0WAVE"u8.ToArray());
        MediaException limit = await Assert.ThrowsAsync<MediaException>(
            () => RiffReader.OpenAsync(large, new MediaLimits(maxEncodedBytes: 128)).AsTask()).ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.LimitExceeded, limit.Error.Code);
    }

    private static async ValueTask BmffTraversesBoxes()
    {
        byte[] userType = Convert.FromHexString("00112233445566778899AABBCCDDEEFF");
        byte[] bytes = [0, 0, 0, 1, .. "uuid"u8, 0, 0, 0, 0, 0, 0, 0, 33, .. userType, 42,
            0, 0, 0, 0, .. "mdat"u8, 1, 2, 3];
        using var stream = new ShortReadStream(bytes);
        var reader = new IsoBmffReader(stream, new MediaLimits(maxEncodedBytes: bytes.Length));
        IsoBmffBox uuid = (await reader.ReadBoxAsync().ConfigureAwait(false))!.Value;
        Assert.Equal("uuid", uuid.Type.ToString());
        Assert.Equal(32L, uuid.PayloadOffset);
        Assert.Equal<long?>(1, uuid.PayloadLength);
        Assert.Equal<Guid?>(Guid.Parse("00112233-4455-6677-8899-aabbccddeeff"), uuid.UserType);

        IsoBmffBox mdat = (await reader.ReadBoxAsync().ConfigureAwait(false))!.Value;
        Assert.Equal(33L, mdat.HeaderOffset);
        Assert.Equal<long?>(null, mdat.PayloadLength);
        var payload = new byte[1];
        Assert.Equal(1, await reader.ReadPayloadAsync(payload).ConfigureAwait(false));
        Assert.Equal((byte)1, payload[0]);
        Assert.Equal<IsoBmffBox?>(null, await reader.ReadBoxAsync().ConfigureAwait(false));
    }

    private static async ValueTask BmffEnforcesBounds()
    {
        using var truncated = new MemoryStream([0, 0, 0, 7, .. "free"u8]);
        var reader = new IsoBmffReader(truncated);
        await Assert.ThrowsAsync<MediaException>(() => reader.ReadBoxAsync().AsTask()).ConfigureAwait(false);
        using var overflow = new MemoryStream([0, 0, 0, 1, .. "mdat"u8, 0x80, 0, 0, 0, 0, 0, 0, 0]);
        var overflowReader = new IsoBmffReader(overflow);
        await Assert.ThrowsAsync<MediaException>(() => overflowReader.ReadBoxAsync().AsTask()).ConfigureAwait(false);

        using var shortBody = new MemoryStream([0, 0, 0, 10, .. "mdat"u8, 1]);
        var shortReader = new IsoBmffReader(shortBody);
        Assert.True((await shortReader.ReadBoxAsync().ConfigureAwait(false)).HasValue);
        MediaException missingPayload = await Assert.ThrowsAsync<MediaException>(() => shortReader.ReadBoxAsync().AsTask())
            .ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.InvalidData, missingPayload.Error.Code);
        Assert.Equal<long?>(9, missingPayload.Error.ByteOffset);

        using var extra = new ShortReadStream([0, 0, 0, 0, .. "mdat"u8, 1]);
        var limited = new IsoBmffReader(extra, new MediaLimits(maxEncodedBytes: 8));
        Assert.True((await limited.ReadBoxAsync().ConfigureAwait(false)).HasValue);
        MediaException limit = await Assert.ThrowsAsync<MediaException>(() => limited.ReadPayloadAsync(new byte[1]).AsTask())
            .ConfigureAwait(false);
        Assert.Equal(MediaErrorCode.LimitExceeded, limit.Error.Code);
    }

    private static async ValueTask OggVerifiesPage()
    {
        byte[] bytes = OggBytes();
        using var stream = new ShortReadStream(bytes);
        var reader = new OggPageReader(stream, new MediaLimits(maxEncodedBytes: bytes.Length));
        OggPage page = (await reader.ReadPageAsync().ConfigureAwait(false))!;
        Assert.Equal(OggPageFlags.BeginningOfStream | OggPageFlags.EndOfStream, page.Flags);
        Assert.Equal(123L, page.GranulePosition);
        Assert.Equal(17u, page.StreamSerialNumber);
        Assert.SequenceEqual<byte>([3, 0], page.SegmentTable.ToArray());
        Assert.SequenceEqual<byte>([97, 98, 99], page.Payload.ToArray());
        Assert.Equal<OggPage?>(null, await reader.ReadPageAsync().ConfigureAwait(false));

        bytes[^1] ^= 1;
        using var damaged = new MemoryStream(bytes);
        var damagedReader = new OggPageReader(damaged);
        await Assert.ThrowsAsync<MediaException>(() => damagedReader.ReadPageAsync().AsTask()).ConfigureAwait(false);
    }

    private static async ValueTask FlacTraversesMetadata()
    {
        byte[] bytes = [.. "fLaC"u8, 0, 0, 0, 34, .. new byte[34], 0x81, 0, 0, 1, 0, 0xff];
        using var stream = new ShortReadStream(bytes);
        var reader = await FlacMetadataReader.OpenAsync(stream).ConfigureAwait(false);
        FlacMetadataBlock info = (await reader.ReadBlockAsync().ConfigureAwait(false))!.Value;
        Assert.Equal(new FlacMetadataBlock(0, false, 8, 34), info);
        await reader.ReadPayloadExactlyAsync(new byte[8]).ConfigureAwait(false);
        Assert.Equal<FlacMetadataBlock?>(new FlacMetadataBlock(1, true, 46, 1),
            await reader.ReadBlockAsync().ConfigureAwait(false));
        Assert.Equal<FlacMetadataBlock?>(null, await reader.ReadBlockAsync().ConfigureAwait(false));
        Assert.Equal(0xff, stream.ReadByte());

        bytes[42] = 0x80;
        using var duplicate = new MemoryStream(bytes);
        var duplicateReader = await FlacMetadataReader.OpenAsync(duplicate).ConfigureAwait(false);
        Assert.True((await duplicateReader.ReadBlockAsync().ConfigureAwait(false)).HasValue);
        await Assert.ThrowsAsync<MediaException>(() => duplicateReader.ReadBlockAsync().AsTask()).ConfigureAwait(false);
    }

    private static byte[] RiffBytes(ReadOnlySpan<byte> form) =>
        [.. "RIFF"u8, 26, 0, 0, 0, .. form, .. "JUNK"u8, 3, 0, 0, 0, 1, 2, 3, 0,
            .. "data"u8, 2, 0, 0, 0, 4, 5, 99];

    // The final packet is empty. CRC 0xf94fed24 was computed bitwise with the RFC 3533 polynomial.
    private static byte[] OggBytes() =>
        [.. "OggS"u8, 0, 6, 123, 0, 0, 0, 0, 0, 0, 0, 17, 0, 0, 0, 0, 0, 0, 0,
            36, 237, 79, 249, 2, 3, 0, .. "abc"u8];
}
