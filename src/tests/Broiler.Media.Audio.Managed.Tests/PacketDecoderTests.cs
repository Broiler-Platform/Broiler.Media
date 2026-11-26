using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Broiler.Media.Containers;

namespace Broiler.Media.Audio.Managed.Tests;

internal static class PacketDecoderTests
{
    public static async ValueTask SelectsTrackDecodersAndDistinguishesContainerCapabilities()
    {
        var catalog = new MediaCodecCatalog(ManagedAudioCodecs.CreateCodecs());

        // Ogg FLAC: recognized container + demuxable + FlacAudioCodec selected -> decodes to exact PCM
        byte[] oggFlac = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Flac", "stereo-flac.ogg"));
        byte[] expectedPcm = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Flac", "stereo.s16le"));

        using (var input = new MediaInput(new MemoryStream(oggFlac), leaveOpen: false))
        {
            ContainerCapabilityReport report = await MediaDemuxer.InspectCapabilitiesAsync(input, catalog).ConfigureAwait(false);
            Assert.Equal(MediaContainerFormat.Ogg, report.ContainerFormat);
            Assert.Equal(ContainerRecognitionStatus.DemuxSupported, report.ContainerStatus);
            Assert.Equal(1, report.Tracks.Count);
            Assert.Equal(TrackDecoderStatus.Available, report.Tracks[0].Status);
            Assert.True(report.Tracks[0].Decoder is FlacAudioCodec);

            IDemuxReader demuxer = await MediaDemuxer.OpenAsync(input).ConfigureAwait(false);
            DemuxTrack track = demuxer.Tracks[0];
            MediaTrackCodecMatch match = catalog.SelectForTrack(track.Kind, track.CodecId, track.CodecConfiguration)!;
            var audioCodec = (AudioCodec)match.Codec;
            using IAudioPacketDecoder packetDecoder = audioCodec.CreatePacketDecoder(track.CodecId, track.CodecConfiguration);
            var sink = new ByteCollector();
            while (await demuxer.ReadPacketAsync().ConfigureAwait(false) is { } packet)
            {
                TimeSpan timestamp = TimeSpan.FromTicks((long)((Int128)packet.PresentationTimestamp!.Value *
                    track.TimeBase.Numerator * TimeSpan.TicksPerSecond / track.TimeBase.Denominator));
                await packetDecoder.DecodePacketAsync(packet.Payload, timestamp, sink).ConfigureAwait(false);
            }
            await packetDecoder.CompleteAsync(sink).ConfigureAwait(false);
            Assert.True(sink.Completed);
            Assert.BytesEqual(expectedPcm, sink.Bytes.ToArray());
        }

        // Ogg Opus: recognized & demuxable, but no managed Opus decoder available
        byte[] oggOpus = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Flac", "continued-opus.ogg"));
        using (var opusInput = new MediaInput(new MemoryStream(oggOpus), leaveOpen: false))
        {
            ContainerCapabilityReport report = await MediaDemuxer.InspectCapabilitiesAsync(opusInput, catalog).ConfigureAwait(false);
            Assert.Equal(MediaContainerFormat.Ogg, report.ContainerFormat);
            Assert.Equal(ContainerRecognitionStatus.DemuxSupported, report.ContainerStatus);
            Assert.Equal(2, report.Tracks.Count);
            Assert.Equal(TrackDecoderStatus.NoDecoderAvailable, report.Tracks[0].Status);
            Assert.Equal(TrackDecoderStatus.NoDecoderAvailable, report.Tracks[1].Status);
        }

        // WebM: recognized & demuxable, neither VP8 nor Opus decoder available in managed audio catalog
        byte[] webm = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Flac", "interleaved.webm"));
        using (var webmInput = new MediaInput(new MemoryStream(webm), leaveOpen: false))
        {
            ContainerCapabilityReport report = await MediaDemuxer.InspectCapabilitiesAsync(webmInput, catalog).ConfigureAwait(false);
            Assert.Equal(MediaContainerFormat.WebM, report.ContainerFormat);
            Assert.Equal(ContainerRecognitionStatus.DemuxSupported, report.ContainerStatus);
            Assert.Equal(2, report.Tracks.Count);
            Assert.Equal(TrackDecoderStatus.NoDecoderAvailable, report.Tracks[0].Status);
            Assert.Equal(TrackDecoderStatus.NoDecoderAvailable, report.Tracks[1].Status);
        }

        // WAVE IEEE float fmt configuration reports UnsupportedConfiguration rather than Available
        byte[] ieeeFloatFmt = new byte[16];
        ieeeFloatFmt[0] = 3; // WAVE_FORMAT_IEEE_FLOAT
        ieeeFloatFmt[2] = 2; // 2 channels
        Assert.Equal(MediaTrackSupportStatus.UnsupportedConfiguration,
            catalog.InspectTrackSupport(MediaKind.Audio, "pcm", ieeeFloatFmt).Status);
        Assert.Equal(MediaTrackSupportStatus.UnsupportedConfiguration,
            catalog.InspectTrackSupport(MediaKind.Audio, "flac", new byte[12]).Status);
    }

    public static async ValueTask PacketDecodersMatchFullStreamMp3AndWave()
    {
        var catalog = new MediaCodecCatalog(ManagedAudioCodecs.CreateCodecs());

        // MP3 packet decoder preserves bit reservoir across packets
        byte[] mp3 = File.ReadAllBytes(Path.Combine(AppContext.BaseDirectory, "Fixtures", "Mp3", "mpeg1-mono-long.mp3"));
        var fullMp3 = new ByteCollector();
        using (var input = new MediaInput(new MemoryStream(mp3), leaveOpen: false))
            await new Mp3AudioCodec().DecodeAsync(input, fullMp3).ConfigureAwait(false);

        var packetMp3 = new ByteCollector();
        using (var input = new MediaInput(new MemoryStream(mp3), leaveOpen: false))
        {
            IDemuxReader reader = await MediaDemuxer.OpenAsync(input).ConfigureAwait(false);
            DemuxTrack track = reader.Tracks[0];
            var codec = (AudioCodec)catalog.SelectForTrack(track.Kind, track.CodecId, track.CodecConfiguration)!.Codec;
            using IAudioPacketDecoder decoder = codec.CreatePacketDecoder(track.CodecId, track.CodecConfiguration);
            while (await reader.ReadPacketAsync().ConfigureAwait(false) is { } packet)
                await decoder.DecodePacketAsync(packet.Payload, null, packetMp3).ConfigureAwait(false);
            await decoder.CompleteAsync(packetMp3).ConfigureAwait(false);
        }
        Assert.BytesEqual(fullMp3.Bytes.ToArray(), packetMp3.Bytes.ToArray());

        // WAVE packet decoder converts PCM packets identically
        byte[] waveFmt = [1, 0, 1, 0, 0x40, 0x1f, 0, 0, 0x80, 0x3e, 0, 0, 2, 0, 16, 0];
        var waveCodec = (AudioCodec)catalog.SelectForTrack(MediaKind.Audio, "pcm", waveFmt)!.Codec;
        var waveCollector = new ByteCollector();
        using (IAudioPacketDecoder decoder = waveCodec.CreatePacketDecoder("pcm", waveFmt,
            new AudioDecodeOptions(AudioSampleFormat.Float32Interleaved)))
        {
            await decoder.DecodePacketAsync(new byte[] { 0x00, 0x80, 0xff, 0x7f }, TimeSpan.Zero, waveCollector).ConfigureAwait(false);
            await decoder.CompleteAsync(waveCollector).ConfigureAwait(false);
        }
        Assert.True(waveCollector.Completed);
        Assert.Equal(8, waveCollector.Bytes.Count);
    }

    private sealed class ByteCollector : IAudioOutput
    {
        public List<byte> Bytes { get; } = [];
        public bool Completed { get; private set; }

        public ValueTask WriteAsync(AudioBuffer buffer, CancellationToken cancellationToken = default)
        {
            Bytes.AddRange(buffer.Samples.Span);
            return ValueTask.CompletedTask;
        }

        public ValueTask CompleteAsync(CancellationToken cancellationToken = default)
        {
            Completed = true;
            return ValueTask.CompletedTask;
        }

        public ValueTask FailAsync(MediaError error, CancellationToken cancellationToken = default) =>
            throw new MediaException(error);
    }
}
