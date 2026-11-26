# Managed MP3 decoder roadmap

**Status** — Implemented and locally verified. The managed decoder supports
streaming MPEG-1, MPEG-2, and MPEG-2.5 Layer III in
`Broiler.Media.Audio.Managed`, using safe C# and the .NET
BCL. External encoders and decoders may generate fixtures or verify PCM during
development. The runtime and routine CI consume checked-in inputs and references.

M0 supplies the fixtures and comparison tools. Start with the M1 and M2 tasks
needed by the MPEG-1 mono fixture, then complete M3 to verify the full path to
PCM. Finish the remaining input and entropy decoding tasks before closing M4.
M5 integrates the public codec, and M6 verifies and documents the package.
Use the exit criteria to mark milestones complete.

## M0 — Reference fixtures and comparison tools

- [x] **M0.1** Record the provenance and redistribution terms for each bitstream
  and reference. Start with an MPEG-1 mono clip containing audible content and
  known long blocks. Add a reference whose expected sample alignment is known.
- [x] **M0.2** Build a comparator for frame count, channel order, sample
  alignment, peak error, and RMS error. Record the applicable ISO conformance
  criteria and the separate tolerance used for independently generated reference
  PCM. Compare gapless and untrimmed output with matching reference conventions.
- [x] **M0.3** Record each fixture's MPEG version, sample rate, channel mode,
  frame sizes, block types, and coding tools exercised. Keep vectors small
  enough for the managed audio console test suite to run routinely.

**Exit criterion** — A repeatable fixture check reads the reference and detects
an intentionally introduced sample shift, gain error, and channel swap. Use
asymmetric stereo reference data for the channel-swap check.

**Completed.** The [fixture manifest](../src/tests/Broiler.Media.Audio.Managed.Tests/Fixtures/Mp3/README.md)
records the MP3 and reference PCM provenance, layout, alignment, and comparison
thresholds. The managed audio suite verifies the fixture and detects a
one-sample delay, gain change, incorrect frame count, non-finite PCM, and
swapped stereo channels.

## M1 — Frames, synchronization, and bounded input

- [x] **M1.1** Parse the version, layer, sampling index, bitrate index, padding,
  protection bit, channel mode, and mode extension. Derive sample rate, frame
  size, samples per frame, and side-information offset. Reject reserved
  or inconsistent fields before reading a frame payload.
- [x] **M1.2** Implement bounded lookahead. Confirm sync with compatible
  consecutive headers when available, including across VBR bitrate changes.
  Define probe confidence for a single plausible frame and for a prefix that
  ends inside a tag. Infer free-format frame spacing using consecutive
  compatible headers and account for padding.
- [x] **M1.3** Skip leading ID3v2 and recognized trailing tags using bounded
  reads or validated seeks. Count skipped bytes toward the encoded-byte
  budget. Distinguish clean EOF from a truncated frame or tag.
- [x] **M1.4** Exercise the reader with seekable streams, short-reading
  forward-only streams, false sync, CRC-protected frame layout, free format,
  CBR, VBR, and truncation at header and payload boundaries.

**Exit criterion** — Fixtures produce the expected frame offsets, payload
lengths, sample rates, and channel counts. Lookahead and allocation stay bounded
when a tag claims a large size or synchronization fails.

**Completed.** The internal reader handles MPEG-1, MPEG-2, and MPEG-2.5
Layer III on seekable or forward-only inputs. It reports encoded offsets
relative to the input start and returns the frame, side information, and
main-data bytes. CRC validation and payload decoding begin in M2.

- Probing returns high confidence for two compatible bitrate-indexed headers
  or three matching free-format headers with consistent spacing. A complete
  unconfirmed bitrate-indexed frame or an unconfirmed free-format header pair
  can yield medium confidence. A lone plausible header at the expected start
  is low confidence. A prefix ending inside a leading ID3 tag yields no match.
- The reader accepts a single complete bitrate-indexed frame ending at EOF or
  a trailing tag. Free-format input requires three matching headers or two
  complete frames ending at EOF or a trailing tag. Initial synchronization
  can skip junk up to the probe budget. Corruption after lock fails at the
  expected frame boundary.
- The reader skips leading ID3v2 and trailing ID3v1 or ID3v2, validates
  ID3v2.4 footer layout, and counts tag bytes toward the encoded limit.
  Frame lookahead and tag skipping share an 8,198-byte buffer. An EOF check
  at the exact encoded budget can consume one extra byte before reporting
  an over-limit stream.
- The regression suite verifies the M0 fixture's frame offsets, all nine
  sampling rates, VBR, CRC layout, free-format padding, maximum lookahead,
  forward-only short reads, metadata, and truncation.

## M2 — Side information, reservoir, and entropy decoding

- [x] **M2.1** Parse side information for each version and channel layout.
  Validate block types, region boundaries, table selectors, big-value counts,
  and `part2_3_length`. Validate CRC-protected frames against the protected
  fields and test both valid and damaged CRCs.
- [x] **M2.2** Retain the bounded main-data history needed for
  `main_data_begin`. Give each granule and channel its own bit limit within
  the assembled payload. Distinguish missing history on a midstream start
  from a bit overrun in a complete stream. Define how decode state resets
  when synchronization is lost.
- [x] **M2.3** Decode MPEG-1 scalefactors and reuse flags, then implement the
  MPEG-2 and MPEG-2.5 low-sampling-frequency partitions. Keep the scalefactors
  needed by intensity stereo alongside the spectral values.
- [x] **M2.4** Add all defined Layer III pair codebooks, escape values and signs,
  and both count1 quadruple codebooks. Document the provenance of the tables.
  Validate lookup boundaries, the handling of unused spectral lines, and the
  576-line output size.

**Exit criterion** — Granule fixtures verify decoded scalefactors and
coefficients, including data split across frame boundaries. Malformed
codewords and invalid bit budgets produce controlled failures.

**Completed.** The internal main-data decoder verifies the Layer III CRC,
parses the granule layout, and produces 576 signed quantized coefficients
per channel and granule. Coefficients remain in bitstream order. The result
carries gain and block information, scalefactors, and transmitted intensity
positions for later reconstruction. The reader supports MPEG-1 scalefactor
reuse and all six low-sampling-frequency compression partitions.

- The reservoir keeps only the unused tail of the previous main data, up to
  511 bytes for MPEG-1 and 255 for MPEG-2 or MPEG-2.5. An initial frame with
  missing history can be skipped while accumulating its available tail.
  Missing history after a successful decode, an impossible aggregate bit
  budget, and an overrun in required data produce an invalid-data error.
  A frame offset or format discontinuity, or an explicit reset, discards
  reservoir state. Incomplete final count1 groups are treated as stuffing.
- The packed Huffman data come from [minimp3 under CC0-1.0](https://github.com/lieff/minimp3/blob/master/minimp3.h).
  All 1,378 pair codewords were cross-checked against [FFmpeg's published code lengths and symbols](https://github.com/FFmpeg/FFmpeg/blob/master/libavcodec/mpegaudiodec_common.c).
  The switched-region boundaries for the de facto MPEG-2.5 extension follow
  [mpg123's Layer III implementation](https://github.com/madebr/mpg123/blob/master/src/libmpg123/layer3.c).
- Regression tests verify the spectral and scalefactor hashes of all ten M0
  granules. Synthetic cases cover cross-frame data, CRC failure, granule
  limits, scalefactor reuse, low-sampling-frequency partitions, both
  count1 books, and escape values. A separate development check decoded
  306 CRC-protected LAME frames across all nine rates in mono and stereo,
  including 288 frames with reservoir references and 323 short granule
  channels. Neither the runtime nor the test suite needs those tools.

## M3 — First reference-verified PCM

- [x] **M3.1** Requantize signed spectral lines with global gain, scalefactors,
  and pre-emphasis where signaled. Apply alias reduction to eligible long
  subbands.
- [x] **M3.2** Implement long-block IMDCT, windowing, overlap-add, and frequency
  inversion. Preserve overlap between granules and frames.
- [x] **M3.3** Implement the 32-band polyphase synthesis filterbank, including
  the synthesis window and persistent channel history. Verify the table and
  normalization against reference output.
- [x] **M3.4** Run the internal frame-to-PCM path on the M0 mono fixture. Use
  silence, an impulse or isolated spectral line, and a sustained signal to
  check zero output, transform ordering, continuity, and scaling.

**Exit criterion** — A complete MPEG-1 mono clip decodes to correctly aligned
PCM within the M0 tolerance. Granule and frame boundaries introduce no extra
or missing samples.

**Completed.** The internal PCM path requantizes and reduces aliasing in
MPEG-1 mono long blocks, runs the 36-point windowed IMDCT with overlap and
frequency inversion, and produces float32 PCM through a stateful 32-band
polyphase filterbank. Both filters preserve state across contiguous
granules and frames and reset at a discontinuity. The synthesis window uses
the exact integer representation of the ISO Table B.3 coefficients.
[ISO/IEC 11172-3](https://www.iso.org/standard/22412.html)
[Published synthesis window integers](https://github.com/FFmpeg/FFmpeg/blob/master/libavcodec/mpegaudiodsp_data.c)

The full M0 clip produced 5,760 untrimmed samples with zero alignment offset,
a peak absolute error of 2.98 × 10⁻⁷, and an RMS error of 4.96 × 10⁻⁸ relative
to full scale. Both errors meet the M0 differential thresholds. Focused tests
verify silence, an isolated spectral line, the polyphase impulse response,
and state reset. Stereo and switched block reconstruction are tracked in M4.
Public codec registration is tracked in M5.

## M4 — Full Layer III reconstruction

- [x] **M4.1** Add start, short, stop, and mixed blocks. Apply subblock gain,
  reorder short-window coefficients, and limit alias reduction to the long
  portion of mixed blocks. Verify block transitions and overlap.
- [x] **M4.2** Reconstruct stereo, dual channel, mid/side stereo, and intensity
  stereo. Cover the MPEG-1 and low-sampling-frequency intensity rules and
  streams combining mid/side with intensity stereo.
- [x] **M4.3** Exercise all nine rates (8 to 48 kHz), including the MPEG-2.5
  8 kHz band layout. Verify normalized PCM across MPEG-1, MPEG-2, and MPEG-2.5,
  variable bitrate, free format, CRC protection, and changing padding.
- [x] **M4.4** Verify damaged-stream behavior, including recovery or failure at
  the documented boundary. Ensure any recovered frame uses valid reservoir
  and synthesis state.

**Exit criterion** — Every supported rate, channel mode, stereo tool, and block
type has a reference-backed test. Comparisons pass for each channel with a shared alignment offset, preserving
relative channel timing.

**Completed.** The internal decoder handles start, short, stop, and mixed
blocks, including subblock gain, spectral reordering, and alias reduction
within the long part of a mixed block. It reconstructs mono, stereo, dual
channel, and joint stereo and emits interleaved float32 PCM. The
MPEG-2.5 8 kHz mixed layout uses a 72-line long portion, verified separately
with an analytical test.

The [M4 vector manifest](../src/tests/Broiler.Media.Audio.Managed.Tests/Fixtures/Mp3/README.md#m4-reconstruction-vectors)
documents 13 independent PCM references covering all nine rates, all block
types and channel modes, mid/side and intensity tools, VBR, free format,
CRC, padding, and reservoir use. All 69 MP3 frames and 55,296 PCM sample
frames matched their expected lengths and had a shared alignment offset
of zero. The worst peak error was 2.38 × 10⁻⁷ and the worst channel RMS
error was 3.83 × 10⁻⁸ relative to full scale.

Once the input reader has synchronized, a malformed frame boundary causes
failure. A malformed payload, failed CRC, or incompatible joint-stereo
block layout produces `InvalidData` and clears the PCM decoder's reservoir
and filter state. If a caller resumes from a known frame boundary, the
decoder skips output until that frame's reservoir dependency is available.
Regression tests verify this behavior and compare the restarted state with
a fresh decoder.

## M5 — Public codec and metadata

- [x] **M5.1** Implement `Mp3AudioCodec` probing, info inspection, and decode
  through the existing audio contracts. Preserve probed bytes on forward-only
  catalog inputs. `SelectAsync` currently rewinds only seekable streams.
  Reuse the existing prefix replay support where practical and verify
  selection followed by decode on the same input.
- [x] **M5.2** Deliver interleaved signed 16-bit and float32 PCM through
  `IAudioOutput`. Verify conversion, channel order, and clipping. Respect
  `MaxFramesPerBuffer`, await writes for backpressure, and derive timestamps
  and durations from the start and end PCM frame indices. Exercise
  cancellation and the completion and failure callbacks.
- [x] **M5.3** Enforce encoded-byte and decoded-sample limits before reading
  or emitting data beyond them. Count samples across channels. Use
  `MediaException` with the appropriate error code for malformed streams
  and exceeded limits. Check both the exact limit and one unit over it.
- [x] **M5.4** Parse Xing/Info and VBRI frame counts and valid LAME delay
  and padding. Verify the metadata frame, decoder delay, and tail trimming
  against gapless references. Bound any retained tail. Fall back to unknown
  duration when the count cannot be established and verify that reported
  counts match emitted PCM when available. Document the decoded PCM
  representation used for the `AudioStreamInfo` format fields.
- [x] **M5.5** Register the codec in `ManagedAudioCodecs.CreateCodecs()` after
  the reference checks pass. Update the managed audio provider test and
  verify WAVE selection and decode through the same catalog.

**Exit criterion** — The public catalog selects and decodes an MP3 from both a
seekable file and a short-reading forward-only stream. Output buffer sizes,
timestamps, finish signals, and gapless counts match the declared behavior.

**Completed.** `ManagedAudioCodecs.CreateCodecs()` exposes
`Mp3AudioCodec` alongside WAVE. The catalog replays a bounded prefix on
forward-only `MediaInput` streams, including bytes read before a canceled
probe. A large leading ID3v2 tag can select MP3 with low confidence when
an MP3 MIME type or extension hint accompanies the tag.

- Decoding emits interleaved signed 16-bit or float32 PCM. Signed 16-bit
  output rounds and saturates. Float32 preserves synthesis headroom.
  Buffers obey `MaxFramesPerBuffer` and remain contiguous on the output
  sample timeline. Cancellation propagates, and read or output errors
  trigger the failure callback. A change in channel count produces
  `UnsupportedFormat`.
- Encoded bytes include metadata and skipped bytes. Seekable input checks the
  length before reading. At the exact forward-only encoded budget, a single
  EOF check can consume one extra byte to distinguish overflow from a stream
  ending at the limit. Output limits count retained PCM across all channels
  after trimming and include the selected output format's byte size.
- Seekable `GetInfoAsync` counts actual decodable frames and restores the
  input position. Forward-only inspection consumes its initial lookahead
  and reports a plausible Xing, Info, or VBRI count when available.
  Forward-only input without a reliable count has unknown duration.
  `AudioStreamInfo` format fields describe the selected decoded
  representation. Catalog selection followed by decode works on the same
  forward-only input.
- A recognized metadata frame is skipped. A CRC-validated LAME extension
  applies encoder delay and padding using the 529-sample decoder-delay
  convention and a bounded tail. A bad extension checksum leaves the PCM
  untrimmed. Decode reports a mismatched frame count when a valid gapless
  tag declares a different length than the audio that follows.
- The [gapless fixture manifest](../src/tests/Broiler.Media.Audio.Managed.Tests/Fixtures/Mp3/README.md#m5-gapless-vectors)
  records two independent references. The Info and Xing results matched at
  zero offset, including channel order and the exact trimmed output counts
  of 6,174 and 3,087 sample frames.
  [LAME tag writer](https://github.com/lameproject/lame/blob/master/libmp3lame/VbrTag.c)
  [FFmpeg MP3 metadata reader](https://github.com/FFmpeg/FFmpeg/blob/master/libavformat/mp3dec.c)

## M6 — Conformance and release readiness

- [x] **M6.1** Run applicable MPEG audio conformance vectors and differential
  tests. Report the worst peak and RMS errors, any alignment offsets, and the
  coverage of versions, features, and failure cases.
- [x] **M6.2** Run malformed-input regressions for false sync, truncated tags
  and frames, reservoir underflow, invalid Huffman data, and inconsistent
  gapless metadata. Check bounded memory and record throughput on a
  representative long stream.
- [x] **M6.3** Build `Broiler.Media.slnx` and run the existing console suites
  with `eng/run-tests.sh Release`. Confirm the managed audio package's
  dependency list, trimming and AOT compatibility checks, and Windows
  and Linux CI results.
- [x] **M6.4** Update the README format table and usage guide. Document
  error handling, timing and gapless behavior, and the evidence supporting
  the advertised format coverage.

**Exit criterion** — Conformance and existing regression suites pass. The
package exposes streaming MP3 decoding through the normal audio entry point
and has no new runtime dependencies.

**Completed for the supported Layer III scope.** The
[verification report](mp3-verification.md) records the conformance-vector
comparisons, deliberate rejection boundaries, cross-platform Release
runs, package and NativeAOT checks, and streaming measurements. The
conformance run exposed a mixed start and stop window bug, which is fixed
and covered by a regression. Hosted GitHub checks await a commit
containing the changes.

## References

- [ISO/IEC 11172-3 MPEG-1 Audio](https://www.iso.org/standard/22412.html)
- [ISO/IEC 13818-3 MPEG-2 Audio](https://www.iso.org/standard/26797.html)
- [ISO/IEC 11172-4 Compliance testing](https://www.iso.org/standard/22691.html)
