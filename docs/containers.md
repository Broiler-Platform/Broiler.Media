# Container Probing, Demuxing, and Muxing

`Broiler.Media.Containers` provides bounded, managed container probing, packet
demuxing, decoder capability inspection, and Matroska/WebM muxing. It depends
only on `Broiler.Media` and is trimming- and NativeAOT-compatible.

## Supported Profiles

| Format | Demux | Seek | Mux | Supported codecs / profiles |
| --- | :---: | :---: | :---: | --- |
| **MP4 / ISO BMFF** | ✅ | ✅ (seekable) | — | Ordinary (`moov` leading or trailing) and fragmented (`moov` + `moof`/`traf`/`mdat`) MP4 with AVC (`h264`, `avcC`) and AAC (`aac`, `AudioSpecificConfig`), local `dref`, single `stsd` per track, `stco`/`co64`, `stsz`/`stz2`, `ctts` v0/v1, and normal-rate leading/media `elst`. Forward-only streaming requires initialization before `moof`/`mdat`, finite `mdat`, and decode-order samples within each track. |
| **Ogg** | ✅ | — | — | Version 0 pages with CRC-32 validation, multi-page packets, multiplexed serials, chained logical links, Opus (`opus`, `OpusHead`, pre-skip and end trimming), Vorbis (`vorbis`, Xiph-laced ID/comment/setup headers, short/long block durations), and Ogg FLAC (`flac`, 34-byte `STREAMINFO`, CRC-8/CRC-16 frame validation). |
| **Matroska / WebM** | ✅ | ✅ (seekable with `Cues`) | ✅ | Single clear Segment, finite or unknown-length Segment/Cluster, `SimpleBlock` and `BlockGroup` (unlaced, Xiph, fixed-size, EBML lacing), `DefaultDuration`, `CodecDelay`, `SeekPreRoll`, `DiscardPadding`. WebM supports `vp8`, `vp9`, `av1`, `opus`, `vorbis`; Matroska also supports `h264` and `aac`. |
| **Native FLAC** | ✅ | — (table exposed) | — | `fLaC` signature, `STREAMINFO` (34 bytes), Vorbis comments, seek tables (`FlacStreamMetadata`), grammar-based frame boundaries, CRC-8/CRC-16 validation, and sample-clock timestamps (`flac`). |
| **MP3** | ✅ | — (hints exposed) | — | MPEG-1, MPEG-2, and MPEG-2.5 Layer III (`mp3`), leading/trailing ID3 tag skipping, bounded free-format sync, and `Mp3Inspection` (ID3v2 title/artist/album + Xing/Info/VBRI seek hints). |
| **RIFF / RF64 WAVE** | ✅ | — | — | Little-endian RIFF and RF64 (`ds64` 64-bit sizes and sample-frame check), sample-aligned PCM (`pcm`, format tag 1) for 8-, 16-, 24-, and 32-bit depths with 16-byte `fmt ` configuration. |

## Unsupported Features

- **MP4 / ISO BMFF**: External `dref` references, multiple sample descriptions per track, encrypted fragments (`senc`), non-normal-rate or tail-cutting `elst` edits, and seeking on forward-only streams.
- **Matroska / WebM**: Multiple segments, Clusters before `Info`/`Tracks`, encrypted or compressed tracks (`ContentEncodings`), non-zero `TrackOffset`, supplemental block payloads (`BlockMore`), and in-band codec state changes (`CodecState`).
- **RIFF / WAVE**: Big-endian `RIFX`, `WAVE_FORMAT_EXTENSIBLE`, IEEE float (`formatTag = 3`) and compressed WAVE source formats.
- **MP3**: Random-access packet seeking (deferred until Layer III bit-reservoir reconstruction and filter warm-up preroll are integrated on top of `Mp3Inspection` seek hints).
- **WebP / Non-WAVE RIFF**: Recognized by `MediaContainerProbe` (`WebP`, `Riff`), but not exposed as packet demuxers (`ContainerRecognitionStatus.RecognizedWithoutDemuxer`).

## Lifecycle, Ownership, and Budgets

- **Stream ownership**: Callers own input streams on `MediaInput` / `IDemuxReader` and output streams on `IMuxWriter` (configurable via `MuxOptions.LeaveOpen`, which defaults to `true`).
- **Concurrency**: Operations on a reader or writer must be serialized by the caller.
- **EOF and errors**: `IDemuxReader.ReadPacketAsync` returns `null` at clean EOF and continues returning `null` on repeat calls. Truncation or malformed framing throws `MediaException` with `MediaErrorCode.InvalidData`; unsupported features throw `MediaErrorCode.UnsupportedFormat`; exhausted limits throw `MediaErrorCode.LimitExceeded`; output write failures throw `MediaErrorCode.OutputFailed`; cancellation throws `OperationCanceledException`. After failure or cancellation, reopen with fresh input/output.
- **Budgets**: All readers enforce `MediaLimits.MaxEncodedBytes` and `DemuxLimits` (`MaxNestingDepth = 32`, `MaxMetadataBytes = 8 MiB`, `MaxIndexEntries = 1,000,000`, `MaxPendingPacketBytes = 16 MiB`, `MaxLogicalStreams = 256`).

## Seek Behavior

Seekable containers implement `ISeekableDemuxReader` (`CanSeek == true` when a usable index/cue table is present):

- `Seek(referenceTrack, presentationTimestamp)` returns one `DemuxSeekPoint` per track in that track's time base:
  - `DecodeStart`: Earliest packet DTS to feed to the decoder (includes preroll when applicable, or `null` when the container omits video DTS as in Matroska/WebM).
  - `DiscardBefore`: Rescaled target timestamp; callers discard decoded samples/frames with PTS earlier than `DiscardBefore`.
  - `FirstPresentable`: First reachable packet PTS at or after `DiscardBefore`, or `null` if none exists.
- **Preroll rules**: Seekable MP4 selects the preceding video sync sample and one prior AAC audio packet when available. Seekable Matroska/WebM selects the preceding video keyframe Cue and audio packets starting at or before `target - SeekPreRoll` (such as 80 ms for Opus). Callers must reset their decoders after calling `Seek`.

## Performance Measurements and Regression Thresholds (M6.2)

Measured on Windows x64 (.NET SDK 10.0.404, Release configuration) via:

```sh
dotnet run --project src/tests/Broiler.Media.Tests -c Release -- --demux-benchmark
```

| Workload | Mode | TTFP | Throughput | Packet rate | Post-GC delta |
| --- | --- | ---: | ---: | ---: | ---: |
| MP4 (`reordered-av`) | Seekable | 0.103 ms | 85.3 MB/s | 535,238 pkt/s | 5,136 B |
| fMP4 (`fragmented-av`) | Seekable | 0.146 ms | 54.8 MB/s | 350,165 pkt/s | 0 B |
| fMP4 (`fragmented-av`) | Forward-only | 8.063 ms | 61.1 MB/s | 390,361 pkt/s | 12,224 B |
| Ogg Opus (`continued-opus`) | Forward-only | 0.338 ms | 81.0 MB/s | 170,081 pkt/s | 290,760 B |
| Ogg Vorbis (`timed-vorbis`) | Forward-only | 0.102 ms | 38.6 MB/s | 167,790 pkt/s | 11,912 B |
| WebM (`interleaved`) | Seekable | 0.268 ms | 46.0 MB/s | 259,137 pkt/s | 48 B |
| WebM (`interleaved`) | Forward-only | 0.899 ms | 52.6 MB/s | 296,429 pkt/s | 11,888 B |
| Matroska (`laced-opus`) | Forward-only | 0.041 ms | 41.3 MB/s | 217,712 pkt/s | 23,808 B |
| Native FLAC (`stereo`) | Forward-only | 0.181 ms | 18.1 MB/s | 10,261 pkt/s | 26,064 B |
| WebM Muxer (`interleaved`) | Seekable | n/a | 53.0 MB/s | 333,173 pkt/s | 10,400 B |

Automated regression gates enforced in `Broiler.Media.Tests` (`StreamingResourceGate`):
- **Peak live heap delta during multi-MB forward-only streaming**: `<= 4 MiB` above baseline (well under `DemuxLimits.Default.MaxPendingPacketBytes`).
- **Post-GC retained heap delta**: `<= 512 KiB`.
- **Minimum forward-only streaming throughput**: `>= 5.0 MB/s`.

## Usage Examples

### 1. Inspecting Container Capabilities vs. Decoder Availability

```csharp
using Broiler.Media;
using Broiler.Media.Audio.Managed;
using Broiler.Media.Containers;

var catalog = new MediaCodecCatalog(ManagedAudioCodecs.CreateCodecs());
await using var stream = File.OpenRead("clip.webm");
using var input = new MediaInput(stream);

ContainerCapabilityReport report = await MediaDemuxer.InspectCapabilitiesAsync(input, catalog);
Console.WriteLine($"Container: {report.ContainerFormat} ({report.ContainerStatus}), Seekable: {report.CanSeek}");

foreach (TrackDecoderSelection track in report.Tracks)
{
    Console.WriteLine($"Track {track.Track.Id.NativeId} ({track.Track.Kind} / {track.Track.CodecId}): {track.Status}");
}
```

### 2. Demuxing Packets, Seeking, and Decoding a Supported Audio Track

```csharp
using Broiler.Media;
using Broiler.Media.Audio;
using Broiler.Media.Audio.Managed;
using Broiler.Media.Containers;

var catalog = new MediaCodecCatalog(ManagedAudioCodecs.CreateCodecs());
await using var stream = File.OpenRead("stereo-flac.ogg");
using var input = new MediaInput(stream);

IDemuxReader demuxer = await MediaDemuxer.OpenAsync(input);
DemuxTrack track = demuxer.Tracks[0];

MediaTrackCodecMatch? match = catalog.SelectForTrack(track.Kind, track.CodecId, track.CodecConfiguration);
if (match?.Codec is AudioCodec audioCodec)
{
    using IAudioPacketDecoder decoder = audioCodec.CreatePacketDecoder(track.CodecId, track.CodecConfiguration);
    while (await demuxer.ReadPacketAsync() is { } packet)
    {
        if (packet.TrackId != track.Id)
            continue;

        TimeSpan? pts = packet.PresentationTimestamp is long ticks
            ? TimeSpan.FromTicks((long)((Int128)ticks * track.TimeBase.Numerator * TimeSpan.TicksPerSecond / track.TimeBase.Denominator))
            : null;
        await decoder.DecodePacketAsync(packet.Payload, pts, audioOutput);
    }

    await decoder.CompleteAsync(audioOutput);
}
```

### 3. Muxing Tracks and Packets to Matroska or WebM

```csharp
using Broiler.Media.Containers;

var muxTracks = demuxer.Tracks.Select(t => MuxTrackDefinition.FromDemuxTrack(t)).ToArray();
await using FileStream output = File.Create("remuxed.webm");
await using MatroskaMuxWriter writer = await MatroskaMuxWriter.CreateAsync(
    output, muxTracks, new MuxOptions(MediaContainerFormat.WebM));

while (await demuxer.ReadPacketAsync() is { } packet)
    await writer.WritePacketAsync(packet);

await writer.CompleteAsync();
```

## M7.3 Editing Scope Notes

Round-tripping `interleaved.webm` (VP8 + Opus with pre-skip and discard padding), `laced-opus.mkv`, and `reordered-av.mp4` (H.264 B-frames + AAC priming) through `MatroskaMuxWriter` and `MatroskaDemuxReader` establishes the boundary for future container-editing work:

- **Supported now**: Sequential remuxing/appending of non-decreasing cluster timelines, Opus pre-skip (`CodecDelay`) and tail trimming (`DiscardPadding`), per-track `CodecPrivate`, keyframe `Cues`, and both seekable and unknown-length forward-only outputs.
- **Scoped for future editing**: In-place metadata patching (`Tags`/chapters/duration update without rewriting clusters), timeline trimming/splitting across non-keyframe boundaries, and MP4/Ogg mux writers.
