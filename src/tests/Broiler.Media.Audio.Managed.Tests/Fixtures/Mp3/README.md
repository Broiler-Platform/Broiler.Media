# MPEG Layer III reference fixtures

## mpeg1-mono-long

The input is an original synthetic signal generated for Broiler.Media. The
MP3 and decoded PCM artifacts are distributable under the repository's
[Apache-2.0 license](../../../../../LICENSE).

| Property | Value |
| --- | --- |
| Format | MPEG-1 Layer III, 44,100 Hz, mono, 64 kbit/s CBR |
| Encoded frame offsets | 0, 208, 417, 626, 835 bytes |
| Encoded frame sizes | 208, 209, 209, 209, 209 bytes |
| Granules | Two per frame, ten total, all normal long blocks |
| Coding features | Mono scalefactors and Huffman-coded spectral data, including selectors from the 24–31 escape codebook family. The fixture exercises padding on frames 2–5. |
| Reservoir, CRC, and tags | Every `main_data_begin` is zero. Frames are unprotected. There are no ID3 or Xing/Info tags. |
| Reference layout | Headerless mono IEEE-754 float32 little-endian, 5,760 samples, normalized to full scale |
| Reference alignment | Untrimmed. PCM sample 0 is the first output sample of encoded frame 0. Each encoded frame contributes exactly 1,152 samples. Encoder priming and trailing padding are included. |

The source contained 4,096 signed 16-bit samples at 44,100 Hz. For zero-based
sample index `i`, let `t = i / 44100` and
`envelope = min(1, i / 256, (4095 - i) / 384)`. Each sample was generated
with round-to-nearest, ties-to-even using this expression.

```text
round(32767 * envelope *
      (0.31 * sin(2*pi*(440*t + 1800*t*t)) + 0.13 * sin(2*pi*1177*t)))
```

The MP3 was encoded with LAME 3.100 from the Audacity 3.7.7 Windows distribution.
The encoder used mono mode and 64 kbit/s CBR at the input rate, with short
blocks, bit reservoir, automatic ID3, and the VBR tag disabled. The untrimmed
reference was decoded using the same distribution's separate mpg123 library,
with the `generic` decoder, gapless processing disabled, and mono float32
output at the native rate. CI uses the two fixture files directly.

| File | SHA-256 |
| --- | --- |
| `mpeg1-mono-long.mp3` | `2a919ef9905bc0a378875129075e694e815e7ed8043f99f6aa03ff01148701e8` |
| `mpeg1-mono-long.f32le` | `00e248745c7bb4286dab1decac899ee7af933a4f45ceb0a95ec9cf71eefbb6be` |
| Generation tool `libmp3lame.dll` | `b978488daa6cbbc6d6c65fec26932a4f7cb4273233043195924efc25159e95eb` |
| Reference tool `mpg123.dll` | `350c8428dd091eab9ba2daf4cc7f822d4d2f61f93cbf6e9177125232405c98db` |

## Comparing decoder output

Use the same channel order and alignment convention as the reference.
Compare the complete untrimmed stream at zero offset for this fixture.
For future gapless fixtures, compare trimmed output to a reference with
the corresponding delay and padding already removed. The diagnostic offset
search shares one offset across all channels. Passing tests use the declared
alignment and exact frame count.

For this differential fixture, allow a maximum absolute error of
`2 / 32768` and a worst-channel RMS error of `1 / 32768`, relative to full
scale. These project thresholds accommodate signed 16-bit output
quantization and small differences in arithmetic. Normalize signed 16-bit
samples by dividing by 32768 before comparing to the float reference.

For formal MPEG-1 decoder conformance, ISO/IEC 11172-4 Annex A specifies a
20 Hz–10 kHz sweep at −20 dBFS and a supplied reference output. Full
arithmetic accuracy requires RMS error below `2^-15 / sqrt(12)` and peak
absolute error at most `2^-14`, relative to full scale. The limited
accuracy RMS threshold is below `2^-11 / sqrt(12)`. The standards sweep
and reference are tracked under M6. [ISO/IEC 11172-4](https://www.iso.org/standard/22691.html)

The console suite verifies the fixture layout and checks that its PCM
comparator rejects a one-sample shift, a gain change, an incorrect frame
count, non-finite samples, and swapped channels on asymmetric stereo input.

```sh
dotnet run --project src/tests/Broiler.Media.Audio.Managed.Tests -c Release
```

## M4 reconstruction vectors

The `m4-vectors.zip` archive contains 13 short streams and matching untrimmed,
interleaved float32 little-endian PCM. PCM sample frame zero is the first
sample frame produced from the first MP3 frame. Each stereo file uses a
single alignment offset for both channels. The console tests read the
checked-in files directly.

| Vector | Rate (Hz) | Channels | MP3 frames | Coverage |
| --- | ---: | ---: | ---: | --- |
| `8000-crc` | 8,000 | 2 | 4 | MPEG-2.5, protected frames, short bands, reservoir |
| `11025-joint` | 11,025 | 2 | 5 | MPEG-2.5, mid/side, short blocks and padding |
| `12000-stereo` | 12,000 | 2 | 5 | MPEG-2.5, independent stereo |
| `16000-mono` | 16,000 | 1 | 6 | MPEG-2, mono |
| `22050-stereo` | 22,050 | 2 | 8 | MPEG-2, independent stereo and padding |
| `24000-joint` | 24,000 | 2 | 8 | MPEG-2, mid/side |
| `32000-vbr` | 32,000 | 2 | 5 | MPEG-1, three bitrates |
| `44100-free` | 44,100 | 2 | 7 | MPEG-1, 384 kbit/s free format with padding |
| `48000-joint` | 48,000 | 2 | 7 | MPEG-1, mid/side |
| `44100-mixed` | 44,100 | 1 | 3 | MPEG-1, long, start, mixed short, stop |
| `44100-dual` | 44,100 | 2 | 2 | MPEG-1, asymmetric dual channel |
| `44100-intensity` | 44,100 | 2 | 3 | MPEG-1, intensity stereo on long and short blocks |
| `22050-combined` | 22,050 | 2 | 6 | MPEG-2, combined mid/side and intensity, both intensity scales |

The rate-sweep vectors use original synthetic chirps with abrupt level
transitions, encoded with LAME 3.100. The mixed, dual-channel, intensity,
and combined vectors are original bitstreams with explicitly selected
scalefactors and Huffman-coded spectral lines. All references use the
mpg123 generic decoder with gapless processing disabled. The tools and their
DLL checksums are listed above. The generated assets use the repository's
[Apache-2.0 license](../../../../../LICENSE).

Archive SHA-256 is
`2f758757c51fdcd7d4ee18fff5877e665779efb021069c313b1b50367d8522ae`.
The optional generator accepts an output path and the directory containing
the 64-bit Audacity 3.7.7 Windows DLLs. It can reproduce the archive from the
original signal and bitstream definitions.

```powershell
python generate-m4-vectors.py regenerated.zip 'C:\Program Files\Audacity'
```

## M5 gapless vectors

The `m5-gapless.zip` archive contains two original LAME 3.100 streams and
independent mpg123 gapless PCM references. The inputs use the 0.14-second
synthetic chirps from the M4 generator. The encoder had its VBR tag enabled,
and `lame_get_lametag_frame` supplied the finalized placeholder frame
after encoding. The mpg123 generic decoder used its default gapless
behavior and wrote interleaved float32 little-endian PCM. The assets use
the repository's [Apache-2.0 license](../../../../../LICENSE).

| Vector | Source | Audio MPEG frames | Encoder delay | Encoder padding | Reference PCM sample frames |
| --- | --- | ---: | ---: | ---: | ---: |
| `info-44100-mono` | MPEG-1, 44.1 kHz mono, CBR Info | 7 | 576 | 1,314 | 6,174 |
| `xing-22050-stereo` | MPEG-2, 22.05 kHz stereo, CRC-protected VBR Xing | 8 | 576 | 945 | 3,087 |

Archive SHA-256 is
`0b5a984b496950cfc0e1dd0763ed44e559f3067353f37be9b2457daf5bb9e55d`.
The tests compare both public output formats against the same reference
alignment, check that timestamps end at the exact trimmed sample count,
and verify that the LAME tag's CRC controls trimming.
