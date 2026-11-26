using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Tests;

internal static class CapabilityAndDemuxerTests
{
    public static void Register(ICollection<(string Name, Func<ValueTask> Body)> tests)
    {
        tests.Add(("MediaDemuxer opens every supported container on seekable and forward-only inputs", OpensAllSupportedContainers));
        tests.Add(("MediaDemuxer distinguishes recognized containers from track decoder availability", DistinguishesContainerFromDecoder));
        tests.Add(("MediaCodecCatalog selects and validates track codecs by id and configuration", CatalogSelectsAndValidatesTracks));
    }

    private static async ValueTask OpensAllSupportedContainers()
    {
        string[] fixtureNames =
        [
            "reordered-av.mp4",
            "fragmented-av.mp4",
            "continued-opus.ogg",
            "timed-vorbis.ogg",
            "laced-opus.mkv",
            "interleaved.webm",
            "stereo.flac",
            "stereo-flac.ogg",
        ];

        foreach (string name in fixtureNames)
        {
            (byte[] bytes, DemuxFixtureReference reference) = DemuxFixtureReference.Load(name);
            using (var seekable = new MediaInput(new MemoryStream(bytes), leaveOpen: false))
            {
                IDemuxReader reader = await MediaDemuxer.OpenAsync(seekable).ConfigureAwait(false);
                await DemuxReaderTests.Match(reader, reference).ConfigureAwait(false);
            }

            if (name != "reordered-av.mp4")
            {
                using var forward = new MediaInput(new ShortReadStream(bytes), leaveOpen: false);
                IDemuxReader reader = await MediaDemuxer.OpenAsync(forward).ConfigureAwait(false);
                await DemuxReaderTests.Match(reader, reference).ConfigureAwait(false);
            }
        }

        byte[] wave = BuildWave(8_000, 2, 16, [1, 0, 2, 0, 3, 0, 4, 0]);
        using (var waveInput = new MediaInput(new ShortReadStream(wave), leaveOpen: false))
        {
            IDemuxReader reader = await MediaDemuxer.OpenAsync(waveInput).ConfigureAwait(false);
            Assert.Equal(1, reader.Tracks.Count);
            Assert.Equal("pcm", reader.Tracks[0].CodecId);
            Assert.Equal(16, reader.Tracks[0].CodecConfiguration.Length);
            DemuxPacket packet = (await reader.ReadPacketAsync().ConfigureAwait(false))!;
            Assert.Equal<long?>(2, packet.Duration);
            Assert.SequenceEqual<byte>([1, 0, 2, 0, 3, 0, 4, 0], packet.Payload.ToArray());
            Assert.Equal<DemuxPacket?>(null, await reader.ReadPacketAsync().ConfigureAwait(false));
        }

        byte[] mp3Frame = new byte[417];
        mp3Frame[0] = 0xff;
        mp3Frame[1] = 0xfb;
        mp3Frame[2] = 0x90;
        mp3Frame[3] = 0x00;
        byte[] mp3 = [.. mp3Frame, .. mp3Frame];
        using (var mp3Input = new MediaInput(new ShortReadStream(mp3), leaveOpen: false))
        {
            IDemuxReader reader = await MediaDemuxer.OpenAsync(mp3Input).ConfigureAwait(false);
            Assert.Equal(1, reader.Tracks.Count);
            Assert.Equal("mp3", reader.Tracks[0].CodecId);
            Assert.True((await reader.ReadPacketAsync().ConfigureAwait(false)) is not null);
            Assert.True((await reader.ReadPacketAsync().ConfigureAwait(false)) is not null);
            Assert.Equal<DemuxPacket?>(null, await reader.ReadPacketAsync().ConfigureAwait(false));
        }
    }

    private static async ValueTask DistinguishesContainerFromDecoder()
    {
        var catalog = new MediaCodecCatalog([
            new FakeTrackCodec("fake.flac", MediaKind.Audio, "flac", requireValidFlacConfig: true),
            new FakeTrackCodec("fake.pcm", MediaKind.Audio, "pcm", requireValidFlacConfig: false),
        ]);

        // Unrecognized bytes
        using (var unknown = new MediaInput(new MemoryStream([1, 2, 3, 4, 5, 6, 7, 8]), leaveOpen: false))
        {
            ContainerCapabilityReport report = await MediaDemuxer.InspectCapabilitiesAsync(unknown, catalog).ConfigureAwait(false);
            Assert.Equal(MediaContainerFormat.Unknown, report.ContainerFormat);
            Assert.Equal(ContainerRecognitionStatus.Unrecognized, report.ContainerStatus);
            Assert.Equal(0, report.Tracks.Count);
        }

        // Recognized container without a packet demuxer (WebP and AVI RIFF)
        byte[] webp = [.. "RIFF"u8, 12, 0, 0, 0, .. "WEBP"u8, .. "VP8L"u8, 0, 0, 0, 0];
        using (var webpInput = new MediaInput(new MemoryStream(webp), leaveOpen: false))
        {
            ContainerCapabilityReport report = await MediaDemuxer.InspectCapabilitiesAsync(webpInput, catalog).ConfigureAwait(false);
            Assert.Equal(MediaContainerFormat.WebP, report.ContainerFormat);
            Assert.Equal(ContainerRecognitionStatus.RecognizedWithoutDemuxer, report.ContainerStatus);
            Assert.False(report.CanSeek);
        }

        byte[] avi = [.. "RIFF"u8, 12, 0, 0, 0, .. "AVI "u8, .. "JUNK"u8, 0, 0, 0, 0];
        using (var aviInput = new MediaInput(new MemoryStream(avi), leaveOpen: false))
        {
            ContainerCapabilityReport report = await MediaDemuxer.InspectCapabilitiesAsync(aviInput, catalog).ConfigureAwait(false);
            Assert.Equal(MediaContainerFormat.Riff, report.ContainerFormat);
            Assert.Equal(ContainerRecognitionStatus.RecognizedWithoutDemuxer, report.ContainerStatus);
        }

        // Recognized & demuxable container with unsupported profile (WebM carrying A_AAC)
        (byte[] webm, _) = DemuxFixtureReference.Load("interleaved.webm");
        byte[] badWebm = (byte[])webm.Clone();
        int vp8Index = badWebm.AsSpan().IndexOf("V_VP8"u8);
        "A_AAC"u8.CopyTo(badWebm.AsSpan(vp8Index));
        using (var badWebmInput = new MediaInput(new MemoryStream(badWebm), leaveOpen: false))
        {
            ContainerCapabilityReport report = await MediaDemuxer.InspectCapabilitiesAsync(badWebmInput, catalog).ConfigureAwait(false);
            Assert.Equal(MediaContainerFormat.WebM, report.ContainerFormat);
            Assert.Equal(ContainerRecognitionStatus.RecognizedUnsupportedContent, report.ContainerStatus);
        }

        // Recognized & demuxable container (MP4) where no registered decoder matches h264 or aac
        (byte[] mp4, _) = DemuxFixtureReference.Load("reordered-av.mp4");
        using (var mp4Stream = new MemoryStream(mp4))
        using (var mp4Input = new MediaInput(mp4Stream, leaveOpen: false))
        {
            ContainerCapabilityReport report = await MediaDemuxer.InspectCapabilitiesAsync(mp4Input, catalog).ConfigureAwait(false);
            Assert.Equal(0L, mp4Stream.Position, "InspectCapabilitiesAsync should restore seekable stream position.");
            Assert.Equal(MediaContainerFormat.IsoBmff, report.ContainerFormat);
            Assert.Equal(ContainerRecognitionStatus.DemuxSupported, report.ContainerStatus);
            Assert.True(report.CanSeek);
            Assert.Equal(2, report.Tracks.Count);
            Assert.Equal(TrackDecoderStatus.NoDecoderAvailable, report.Tracks[0].Status);
            Assert.Equal(TrackDecoderStatus.NoDecoderAvailable, report.Tracks[1].Status);
        }

        // Recognized & demuxable Ogg FLAC where FLAC track decoder IS available
        (byte[] oggFlac, _) = DemuxFixtureReference.Load("stereo-flac.ogg");
        using (var oggFlacInput = new MediaInput(new MemoryStream(oggFlac), leaveOpen: false))
        {
            ContainerCapabilityReport report = await MediaDemuxer.InspectCapabilitiesAsync(oggFlacInput, catalog).ConfigureAwait(false);
            Assert.Equal(MediaContainerFormat.Ogg, report.ContainerFormat);
            Assert.Equal(ContainerRecognitionStatus.DemuxSupported, report.ContainerStatus);
            Assert.False(report.CanSeek);
            Assert.Equal(1, report.Tracks.Count);
            Assert.Equal("flac", report.Tracks[0].Track.CodecId);
            Assert.Equal(TrackDecoderStatus.Available, report.Tracks[0].Status);
            Assert.Equal("fake.flac", report.Tracks[0].Decoder!.Id.Value);
        }
    }

    private static ValueTask CatalogSelectsAndValidatesTracks()
    {
        var flacCodec = new FakeTrackCodec("fake.flac", MediaKind.Audio, "flac", requireValidFlacConfig: true);
        var catalog = new MediaCodecCatalog([flacCodec]);

        byte[] validStreamInfo = new byte[34];
        MediaTrackCodecMatch? match = catalog.SelectForTrack(MediaKind.Audio, "flac", validStreamInfo);
        Assert.True(match is not null);
        Assert.Same(flacCodec, match!.Codec);

        MediaTrackCodecMatch? badConfig = catalog.SelectForTrack(MediaKind.Audio, "flac", new byte[10]);
        Assert.True(badConfig is null);

        MediaTrackSupportResult assessment = catalog.InspectTrackSupport(MediaKind.Audio, "flac", new byte[10]);
        Assert.Equal(MediaTrackSupportStatus.UnsupportedConfiguration, assessment.Status);

        MediaTrackSupportResult missing = catalog.InspectTrackSupport(MediaKind.Video, "h264", ReadOnlyMemory<byte>.Empty);
        Assert.Equal(MediaTrackSupportStatus.UnsupportedCodec, missing.Status);
        return ValueTask.CompletedTask;
    }

    private static byte[] BuildWave(int sampleRate, int channels, int bitsPerSample, ReadOnlySpan<byte> data)
    {
        int blockAlign = channels * (bitsPerSample / 8);
        int byteRate = sampleRate * blockAlign;
        int riffSize = 4 + 24 + 8 + data.Length + (data.Length & 1);
        byte[] bytes = new byte[8 + riffSize];
        "RIFF"u8.CopyTo(bytes);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(4), (uint)riffSize);
        "WAVE"u8.CopyTo(bytes.AsSpan(8));
        "fmt "u8.CopyTo(bytes.AsSpan(12));
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(16), 16);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(20), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(22), (ushort)channels);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(24), (uint)sampleRate);
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(28), (uint)byteRate);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(32), (ushort)blockAlign);
        BinaryPrimitives.WriteUInt16LittleEndian(bytes.AsSpan(34), (ushort)bitsPerSample);
        "data"u8.CopyTo(bytes.AsSpan(36));
        BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(40), (uint)data.Length);
        data.CopyTo(bytes.AsSpan(44));
        return bytes;
    }

    private sealed class FakeTrackCodec(string id, MediaKind kind, string codecId, bool requireValidFlacConfig)
        : MediaCodec(new MediaCodecDescriptor(new MediaCodecId(id), id, kind, MediaCodecCapabilities.Decode,
            [new MediaFormatDescriptor(codecId, codecIds: [codecId])]))
    {
        public override ValueTask<MediaProbeResult> ProbeAsync(MediaProbeRequest request, CancellationToken cancellationToken = default) =>
            ValueTask.FromResult(MediaProbeResult.NoMatch(Kind));

        public override MediaTrackSupportResult ProbeTrack(MediaKind trackKind, string trackCodecId,
            ReadOnlyMemory<byte> codecConfiguration = default)
        {
            MediaTrackSupportResult baseResult = base.ProbeTrack(trackKind, trackCodecId, codecConfiguration);
            if (!baseResult.IsSupported)
                return baseResult;

            if (requireValidFlacConfig && codecConfiguration.Length != 34)
                return MediaTrackSupportResult.UnsupportedConfiguration("Expected 34-byte STREAMINFO.");

            return MediaTrackSupportResult.Supported();
        }
    }
}
