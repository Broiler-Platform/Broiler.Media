# Broiler.Media Roadmap

**Status** — Active preview. The runtime includes managed image codecs, WAVE PCM,
MP3, and native FLAC decoders, a Windows Media Foundation video session, and the
container probing, demuxing, capability selection, and Matroska/WebM muxing stack
described below.

## Container roadmap

`Broiler.Media.Containers` depends on the shared `Broiler.Media` contracts.
Container code handles identification, framing, offsets, and container metadata.
Audio and video implementations own codec-specific decoding and presentation.
The readers work from the stream's starting position, enforce
`MediaLimits.MaxEncodedBytes` and `DemuxLimits`, and support forward-only input
where specified. Callers own their streams and serialize operations on each reader
or writer.

| Format | Implemented | Notes |
| --- | --- | --- |
| RIFF / WAVE | RIFF and RF64 (`ds64`) traversal, odd-byte padding, parent boundary checks, shared chunk-layout bounds with WebP, `WaveDemuxReader` (`"pcm"` packets), and `WaveAudioCodec` packet decoding. | [RIFF reference](https://learn.microsoft.com/en-us/windows/win32/xaudio2/resource-interchange-file-format--riff-) |
| MP3 | MPEG Layer III probe, frame reader, ID3 skipping, bounded free-format sync, `Mp3Inspection`, `Mp3DemuxReader` (`"mp3"` packets), and `Mp3AudioCodec` reservoir-preserving packet decoding. | Packet seeking deferred until reservoir/filter warm-up preroll is added. |
| MP4 / ISO BMFF | `ftyp` identification, top-level boxes, shared `MediaBoxLayout` with JP2/JPX, ordinary and fragmented MP4 demuxing (`moof`/`traf`), and `ISeekableDemuxReader` seeking. Media Foundation uses the shared probe. | [ISO/IEC 14496-12](https://www.iso.org/obp/ui/#iso:std:iso-iec:14496:-12:ed-8:v1:en) |
| Matroska / WebM | EBML element header parsing, unknown-length Segment/Cluster traversal, lacing (Xiph, fixed, EBML), track timing, Cues seeking, WebM profile checks, and `MatroskaMuxWriter` (`IMuxWriter`). | [EBML](https://www.rfc-editor.org/rfc/rfc8794.html), [Matroska](https://www.rfc-editor.org/rfc/rfc9559.html), [WebM](https://www.webmproject.org/docs/container/) |
| Ogg | Physical pages with checksums, lacing tables, sequence numbers, stream serials, granule-based timing, chained links, Opus, Vorbis, and Ogg FLAC packet assembly. | [Ogg framing](https://www.rfc-editor.org/rfc/rfc3533.html) |
| Native FLAC | Signature, metadata block traversal (`STREAMINFO`, comments, seek tables), grammar-based frame parser with CRC-8/CRC-16, `FlacDemuxReader`, and `FlacAudioCodec` stream and packet decoding. | [FLAC](https://www.rfc-editor.org/rfc/rfc9639.html) |

### M0 — Container foundation (complete)

- [x] **M0.1** Add the platform-neutral project to the solution and the
  `Broiler.Media.All` package. Add its dependency direction to the architecture
  tests.
- [x] **M0.2** Add bounded format probing and structural readers. Move RIFF/WAVE
  and MP3 framing into the container assembly and share ISO BMFF probing with
  Media Foundation.
- [x] **M0.3** Cover forward-only short reads, malformed sizes, truncation,
  Ogg checksums, and WAVE boundary enforcement with regression tests.

**Exit criterion** — The managed codec suites, container tests, architecture
checks, and local package validation pass.

### M1 — Reference fixtures and a provisional demux contract (complete)

**Dependency** — M0.

- [x] **M1.1** Check in small seekable MP4 and forward-only Ogg fixtures with
  documented provenance, redistribution terms, and expected outputs. Cover MP4
  with reordered video and multiple tracks, and Ogg with cross-page packets and
  multiple logical stream serials.
- [x] **M1.2** Record independent reference results for track IDs, codec
  configuration, packet byte counts and hashes, timestamps, and durations
  where defined. Add reusable comparison and short-read helpers to the console
  test suite.
- [x] **M1.3** Define provisional track and packet types for M2. Specify
  track identity, codec configuration, decode and presentation timestamps,
  time bases, sync flags, packet lifetime, and how unknown values are represented.
- [x] **M1.4** Define reader lifecycle and error behavior for cancellation, clean
  EOF, truncation, and unsupported features. Set initial limits for nesting,
  metadata, index entries, and pending packet bytes.

**Exit criterion** — The reference comparison detects a changed timestamp and
payload, and the provisional contract covers both fixture sets. Routine CI can
run the comparisons from checked-in fixtures and reference data.

The synthetic fixtures ship with independent libavformat results. The offline
suite checks MP4 packet bytes, reads the Ogg fixture through two-byte reads, and
verifies that the comparator rejects a one-tick timestamp shift and a flipped
payload bit. M2 supplies the readers that will be compared end to end.
[Fixture provenance and regeneration](../src/tests/Broiler.Media.Tests/Fixtures/Containers/README.md)

The [demux contract](../src/Broiler.Media.Containers/DemuxReader.cs) (introduced
internally in M1 and promoted to public API in M6) uses MP4 track IDs or Ogg
serials scoped to a logical link. It provides signed timestamps, nullable timing
and sync fields, and packet and configuration bytes that remain valid across
reads. Reader operations are serialized and streams remain caller-owned. Clean
EOF returns null, cancellation propagates, and invalid data, unsupported
features, and exhausted budgets have distinct error codes. Retrying after
cancellation or failure requires fresh input.

Initial reader budgets are 32 nesting levels, 8 MiB of parsed metadata,
1,000,000 index entries, and 16 MiB of packet bytes pending across all tracks,
in addition to the shared encoded-byte limit. M2 applies these caps before
allocation and reviews them against the fixture results.

### M2 — First timed packet readers for MP4 and Ogg (complete)

**Dependency** — M1. The MP4 and Ogg tasks can proceed in parallel.

- [x] **M2.1** Add parent-bounded ISO BMFF box traversal. Parse `moov` track
  descriptions, per-track time scales, and sample descriptions with codec
  configuration. Cover both leading and trailing `moov` on seekable inputs.
- [x] **M2.2** Resolve sample offsets, sizes, sync flags, decode and composition
  times, and supported edit lists from the sample tables. Validate each byte
  range against its `mdat` extent before reading the sample.
- [x] **M2.3** Assemble Ogg packets by stream serial across pages. Bound pending
  packets and per-stream state, and define behavior for sequence gaps,
  continuation flags, interleaving, and chained streams.
- [x] **M2.4** Extract Opus and Vorbis codec headers and map their granule
  positions to packet timing. Cover Opus pre-skip and the final granule position
  in reference comparisons.
- [x] **M2.5** Use both readers to review the shared track and packet contract,
  including ownership across reads and the handling of unknown timing values.

**Exit criterion** — Both readers deliver matching track metadata, packet
payloads, and timestamps for their supported reference fixtures. Forward-only
Ogg passes fragmented-read and cancellation checks within the configured
pending-byte budget.

The internal MP4 reader supports seekable, unfragmented AVC and AAC with local
data references and one sample description per track. It emits packets in
per-track decode order, choosing the next eligible packet by file offset. It
supports fixed and variable sample sizes, compact size tables, 32-bit and
64-bit chunk offsets, and signed or unsigned composition offsets. Supported
edits shift the timeline through one normal-rate media edit with an optional
leading empty edit. Packets before presentation start are retained for
preroll. Edits that cut the tail of the sample presentation are unsupported.

The internal Ogg reader emits Opus and Vorbis packets in page completion
order, with granule-derived timing, Opus pre-skip, and final-page trimming.
It distinguishes chained tracks by logical link and serial, and rejects page
sequence gaps, invalid continuation, and incomplete logical streams. The
pending-byte budget covers queued packets and partial packets across serials.
Physical page storage is bounded by the Ogg page size. Logical stream
discovery is capped at 256 streams across all links by default.
[Opus encapsulation](https://www.rfc-editor.org/rfc/rfc7845.html),
[Vorbis specification](https://xiph.org/vorbis/doc/Vorbis_I_spec.html)

The fixture suite compares timestamps, sync flags, track configuration, and
encoded payloads after reading to EOF, which also checks packet lifetime.
Both readers produce known timing for the supported profiles. The shared
contract keeps nullable fields for cases where future readers lack timing
or sync information.
[Reference fixtures](../src/tests/Broiler.Media.Tests/Fixtures/Containers/README.md)

### M3 — Fragmented MP4 and seeking (complete)

**Dependency** — M2's MP4 reader and the shared packet contract.

- [x] **M3.1** Read initialization metadata and resolve `moof`/`traf` runs,
  including track defaults, base decode times, composition offsets, and
  `mdat` range checks. Support an initialization segment followed by sequential
  fragments on forward-only input.
- [x] **M3.2** Expose seeking as a reader capability. Define the returned decode
  start, first presentable timestamp, sync sample handling, and any audio
  preroll. Build seek indexes for supported seekable MP4 layouts.
- [x] **M3.3** Add fixtures for multiple fragments, track interleaving, timestamp
  discontinuities, invalid sample offsets, and seeks between sync samples.

**Exit criterion** — Fragment delivery and supported seek points match
independent references. Forward-only fragment reading works with short reads,
and the API reports which inputs support seeking.

The MP4 entry point opens ordinary or fragmented AVC/AAC. Fragment parsing
resolves `trex`, `tfhd`, and `trun` defaults, signed data and composition
offsets, and explicit `tfdt` gaps. When a fragment omits `tfdt`, that track
continues at its preceding decode end. Each sample must fit within an
`mdat` payload. Forward-only reading opens at the end of initialization,
keeps one fragment's index, and reads samples in physical order. It requires
finite following media-data boxes and physical decode order within each track.
The initial profile uses a single initialization segment with empty sample
tables and one local sample description per track.
[ISO BMFF byte stream format](https://www.w3.org/TR/mse-byte-stream-format-isobmff/)

Seekable MP4 builds indexes from the sample tables and fragment runs. The
seek capability selects the preceding video sync sample or the earliest
available sync sample for a target before the track. Audio starts with one
prior AAC packet where available. Each track reports its decode start,
discard threshold, and first reachable packet PTS at or after that threshold.
Callers reset their decoders after seeking. A forward-only reader reports
the capability by the absence of the seek interface.

The interleaved three-fragment fixture covers a 200 ms decode-time gap, signed
composition offsets, and two independent backward-seek references. Tests
also exercise explicit data bases, inherited defaults, an omitted `tfdt`,
malformed sample ranges, and truncated media data.
[Reference fixtures](../src/tests/Broiler.Media.Tests/Fixtures/Containers/README.md)

### M4 — Matroska and WebM demuxing (complete)

**Dependency** — M2 for packets. Use M3's seek contract for the Cues task.

- [x] **M4.1** Traverse Segment and Cluster scopes with bounded depth. Handle
  unknown-length elements according to the schema and enforce parent bounds.
- [x] **M4.2** Parse track entries, codec private data, time scales, and blocks.
  Split unlaced blocks and blocks using Xiph, fixed-size, or EBML lacing.
- [x] **M4.3** Map cluster and block timestamps to packet timing. Read Cues
  for supported seekable streams and apply the WebM profile to the shared
  Matroska reader.
- [x] **M4.4** Add reference fixtures with multiple tracks, unknown-length
  clusters, and laced blocks. Cover invalid lace sizes, cue offsets, and
  container/profile combinations.

**Exit criterion** — Matroska and WebM each pass packet and timestamp
comparisons, and seeking through supported Cues returns the expected decode
start. Malformed lacing and parent-boundary violations fail with media errors.

The internal reader supports a single clear Matroska or WebM Segment, with
Info and Tracks before Clusters and each Cluster timestamp before its blocks.
Known sizes are checked against their parents. An unknown-length Cluster ends
at a recognized Segment sibling, its enclosing boundary, or EOF. Both
`SimpleBlock` and `BlockGroup` can carry unlaced, Xiph-laced, fixed-size, or
EBML-laced packets. Forward-only reading buffers one block at a time.
[Matroska specification](https://www.rfc-editor.org/rfc/rfc9559.html)

WebM accepts VP8, VP9, AV1, Opus, and Vorbis track mappings. Matroska also
accepts AVC and AAC. The packet model uses nanoseconds, preserves codec
private data, and accounts for track scales, codec delay, and supported
discard padding. Video DTS and durations with no reliable source are
reported as unknown. Tracks requiring encryption, compression, supplemental
block payloads, or in-band codec state changes are unsupported.
[WebM container guidelines](https://www.webmproject.org/docs/container/)

Seekable input builds a bounded packet index and validates each cue against
the target Cluster, track, sync block, and supplied relative position or
block number. Video starts at the preceding cue. Audio uses its
`SeekPreRoll`, with audio-only tracks using their matching Cues when
available. Independent references cover audio-only and interleaved seeking,
and the fixture suite also checks all three lacing modes, malformed
boundaries, bad cue offsets, and unsupported WebM codecs.
[Reference fixtures](../src/tests/Broiler.Media.Tests/Fixtures/Containers/README.md)

### M5 — Audio extensions and shared parser refactors (complete)

**Dependencies** — Metadata and compatibility work can start after M0. Packet
adapters and Ogg FLAC use the M2 contract.

- [x] **M5.1** Add RF64/`ds64` support with sparse or synthetic fixtures for
  64-bit sizes. Track RIFX, WAVE_FORMAT_EXTENSIBLE, and additional WAVE
  encodings as separate compatibility decisions.
- [x] **M5.2** Expose selected ID3 fields and MP3 seek metadata for inspection.
  Verify that a packet adapter preserves the managed decoder's Xing/LAME
  gapless output and bit-reservoir behavior. Define preroll before exposing
  seeking through the adapter.
- [x] **M5.3** Parse native FLAC STREAMINFO fields, comments, and seek tables.
  Establish frame boundaries and CRC validation alongside a FLAC codec, then
  add the FLAC mapping to the Ogg packet reader.
- [x] **M5.4** Evaluate WAVE and native FLAC packet adapters with a consumer.
  Verify sample-aligned WAVE packet boundaries and derive FLAC timestamps
  from validated frame sample positions.
- [x] **M5.5** Pin WebP behavior for RIFF padding and nested `ANMF` payloads,
  then extract the boundary checks that can serve both WebP and WAVE.
- [x] **M5.6** Compare JP2/JPX box semantics against ISO BMFF and use a common
  primitive where the existing image conformance fixtures demonstrate
  equivalent behavior.

**Exit criterion** — New audio capabilities have reference fixtures. Migrations
preserve the tested WAVE, MP3, WebP, and JP2/JPX behavior, and the documentation
records the outcome of each compatibility decision.

RF64 uses `ds64` for 64-bit form and chunk sizes and validates a supplied
sample count against the PCM data. `RiffChunk.PayloadLength` is now a
`long`. `WaveDemuxReader` exposes sample-aligned `"pcm"` packets with the
16-byte `fmt ` configuration, and `WaveAudioCodec` consumes it on its decode path.
The following compatibility decisions are independent of RF64 framing.

- RIFX remains outside the little-endian reader until big-endian chunk
  fields and sample conversion can be verified together.
- WAVE_FORMAT_EXTENSIBLE requires explicit subtype, valid-bit, and
  channel-mask handling before decode support is added.
- IEEE float and compressed WAVE source formats require independent format
  parsing and reference vectors. Float32 output from integer PCM is supported.

`Mp3Inspection` reports leading ID3v2 title, artist, and album, plus
Xing/Info or VBRI counts and the Xing TOC when present. The forward adapter
preserves complete encoded audio frames and retains the metadata frame
separately. A packet round trip reproduces the managed codec's independent
gapless PCM reference across frames that use the bit reservoir. A future
seek must start at a verified reservoir restart, satisfy the following
frames' reservoir references, warm the synthesis filters, and discard
preroll before the gapless presentation target. The adapter exposes sequential
reading and the seek metadata remains available for inspection.

Native and Ogg FLAC share a grammar-based frame parser with CRC-8 and CRC-16
validation. The native metadata API exposes STREAMINFO, Vorbis comments, and
seek points. The native decoder consumes validated, sample-timed packets
and reconstructs PCM. STREAMINFO's MD5 is exposed as metadata. Ogg FLAC
checks its granules against validated frame positions and delivers encoded
packets through the Ogg reader. [FLAC specification](https://www.rfc-editor.org/rfc/rfc9639.html)

WebP and WAVE share checked RIFF payload and padding arithmetic. WebP keeps
its existing top-level pad tolerance and applies strict parent bounds within
`ANMF`. JP2/JPX and ISO BMFF share box-length validation for normal,
extended, and size-to-end boxes while JP2/JPX keeps its own codestream and
header interpretation. [Reference fixtures](../src/tests/Broiler.Media.Tests/Fixtures/Containers/README.md)

### M6 — Consumer integration and read-side release (complete)

**Dependency** — M2 for the first integration. Apply the release checks to the
completed M3–M5 capabilities included in the release.

- [x] **M6.1** Integrate decoder selection using track codec identifiers and
  configuration from the demuxer. Verify that capability reporting distinguishes
  a recognized container from an available decoder for a given track.
- [x] **M6.2** Measure memory, time to first packet, and throughput for supported
  seekable and forward-only inputs. Record limits and regression thresholds from
  representative fixtures.
- [x] **M6.3** Document supported profiles, unsupported features, lifecycle,
  and seek behavior. Add examples for inspecting tracks, reading packets, and
  choosing a decoder. Verify the package from a standalone consumer.

**Exit criterion** — A packaged consumer can inspect and demux the documented
profiles and select an available decoder. Conformance, malformed-input,
streaming resource, and package checks pass as part of release verification.

`MediaDemuxer` and the public `IDemuxReader` / `ISeekableDemuxReader` contract
expose unified probing, demuxing, and capability inspection across MP4/fMP4, Ogg
(Opus, Vorbis, FLAC), Matroska/WebM, native FLAC, MP3, and RIFF/RF64 WAVE.
`MediaCodec.ProbeTrack`, `MediaCodecCatalog.SelectForTrack`, and
`MediaCodecCatalog.InspectTrackSupport` match tracks by codec identifier and
out-of-band configuration, while `MediaDemuxer.InspectCapabilitiesAsync`
separates `Unrecognized`, `RecognizedWithoutDemuxer`,
`RecognizedUnsupportedContent`, and `DemuxSupported` from per-track
`Available`, `NoDecoderAvailable`, and `UnsupportedConfiguration` states.
`IAudioPacketDecoder` lets callers feed demuxed `"flac"`, `"mp3"`, and `"pcm"`
packets into the managed audio decoders (including Ogg FLAC).

Streaming resource gates and `--demux-benchmark` measurements, limits, and
usage examples are recorded in [Container Probing, Demuxing, and Muxing](containers.md).
Package validation (`eng/pack.ps1`, `eng/verify-feed.ps1`) and a standalone
packaged consumer verified restoration, demuxing, track decoder selection, and
packet decoding without project references.

### M7 — First container writer (complete)

**Dependency** — M6 and a concrete muxing use case.

- [x] **M7.1** Choose a format with a consumer. Define packet input, output
  stream ownership, supported stream capabilities, and finalization behavior.
- [x] **M7.2** Implement the initial writer and cover timestamp ordering,
  cancellation, and write or finalization failures.
- [x] **M7.3** Verify a round trip through the corresponding reader and check
  the output with an independent reader. Use the result to scope editing.

**Exit criterion** — The first consumer can write a file whose tracks,
packets, and timestamps match the expected round-trip results.

`IMuxWriter` and `MatroskaMuxWriter` implement Matroska and WebM muxing for
`vp8`, `vp9`, `av1`, `opus`, `vorbis` (WebM + Matroska) and `h264`, `aac`
(Matroska). Callers own the output stream (configurable via `MuxOptions.LeaveOpen`),
serialize operations, and finalize explicitly through `CompleteAsync`.
Seekable outputs patch Cluster and Segment sizes and emit `Cues` for keyframe
and audio-only seeking; forward-only outputs emit unknown-length Segment and
Cluster headers. Round-trip tests verify `interleaved.webm`, `laced-opus.mkv`,
and `reordered-av.mp4` (`h264` B-frames + `aac` priming) against both
`MatroskaDemuxReader` and an independent EBML structural validator, and cover
timestamp-ordering errors, profile validation, cancellation, and `OutputFailed`
write/finalization failures. See [Container Probing, Demuxing, and Muxing](containers.md#m73-editing-scope-notes)
for the scoped editing follow-up.

## Contract and conformance freeze

- Revisit ADR 0002 limits/ownership and ADR 0003 pixel-format choices against
  real consumers before freezing public names and XML documentation.
- Add formal allocation and throughput gates for representative image, audio,
  and video workloads. Existing malformed-input/conformance tests remain
  mandatory.
- Run real Windows end-to-end video presentation, resize, destruction,
  cancellation, and teardown evidence in addition to the deterministic session
  tests.

## Packaging and release

- Validate every package from a feed without project references to the aggregate
  repository.
- Verify native/runtime requirements and SourceLink/symbol metadata in the
  consumed packages.
- Complete API, dependency, license, and human review, then perform the approved
  version bump and publish.

## Cross-component handoffs

HTML media elements, JavaScript bindings, source selection, a real-time playback
driver, and browser WPT enablement belong to the HTML/application playback layer.
Broiler.Media should provide capability, decode, session, and output contracts
without absorbing DOM, JavaScript, browser policy, or window ownership.
