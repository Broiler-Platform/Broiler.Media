# Managed MP3 verification

Verification used .NET SDK 10.0.404 on Windows x64 and Ubuntu 24.04 x64
under WSL2 on November 26, 2026. The public `Mp3AudioCodec` was the entry
point for the external PCM comparisons.

## Accuracy and coverage

The checked-in differential fixtures exercise MPEG-1, MPEG-2, and MPEG-2.5
Layer III, all nine sample rates, independent and joint stereo, dual channel,
mono, every block shape, VBR, free format, CRC, and reservoir reuse. The
13 reconstruction vectors had a worst peak error of **2.38 × 10⁻⁷** and a
worst-channel RMS error of **3.83 × 10⁻⁸** relative to full scale. The original
mono fixture and both gapless fixtures also passed at zero offset.
[Fixture manifest](../src/tests/Broiler.Media.Audio.Managed.Tests/Fixtures/Mp3/README.md)

The table reports the public MPEG-1 Layer III vectors mirrored by FFmpeg.
Each PCM comparison used a shared zero-frame alignment across the
channels. The signed 16-bit comparison saturates and rounds the decoded
PCM and compares it with the mirror's 16-bit reference. Float references
are separate FFmpeg differential checks. Some files contain an extra
complete frame beyond the reference. The test checks those frame counts
before comparing the reference span. [FATE vectors](https://fate-suite.ffmpeg.org/mp3-conformance/)
[FFmpeg test definitions](https://github.com/FFmpeg/FFmpeg/blob/master/tests/fate/mp3.mak)

| Vector | PCM sample frames compared | S16 peak | Worst-channel S16 RMS | Result |
| --- | ---: | ---: | ---: | --- |
| `compl` | 248,832 | 3.052 × 10⁻⁵ | 5.082 × 10⁻⁷ | Sweep matched. Incomplete final frame rejected at byte 41,472. |
| `he_32khz` | 171,648 | 3.052 × 10⁻⁵ | 1.792 × 10⁻⁶ | Reference matched. |
| `he_44khz` | 471,168 | 3.052 × 10⁻⁵ | 1.796 × 10⁻⁶ | Reference matched. |
| `he_48khz` | 171,648 | 3.052 × 10⁻⁵ | 1.792 × 10⁻⁶ | Reference matched. |
| `he_free` | 77,184 | 3.052 × 10⁻⁵ | 1.785 × 10⁻⁶ | Reference matched. |
| `he_mode` | 11,520 | 3.052 × 10⁻⁵ | 1.706 × 10⁻⁶ | Mono prefix matched. The public codec reported `UnsupportedFormat` at the first channel-count change, byte 4,179. |
| `hecommon` | 11,520 | 3.052 × 10⁻⁵ | 1.706 × 10⁻⁶ | Stereo prefix matched. A header with reserved emphasis was rejected at byte 4,179. |
| `si` | 134,784 | 3.052 × 10⁻⁵ | 1.440 × 10⁻⁷ | Reference matched. |
| `si_block` | 72,576 | 3.052 × 10⁻⁵ | 1.602 × 10⁻⁷ | Reference matched with corrected mixed start and stop windows. |
| `si_huff` | 85,248 | 3.052 × 10⁻⁵ | 3.232 × 10⁻⁶ | Reference matched. |
| `sin1k0db` | 362,880 | 3.052 × 10⁻⁵ | 2.459 × 10⁻⁶ | Reference matched after initial reservoir priming. Incomplete final frame rejected at byte 132,708. |

The worst S16 peak was one least-significant bit, and the worst S16 RMS
was **3.232 × 10⁻⁶**. Across the seven float comparisons, the worst peak
was **7.018 × 10⁻⁷** and the worst-channel RMS was **1.010 × 10⁻⁷**.
The sweep meets the arithmetic thresholds used for the check with the
mirror's representation. These results cover the listed vectors and the
fixed-channel-count Layer III API. The MPEG-2 and MPEG-2.5 results are
differential fixture results. [ISO/IEC 11172-4](https://www.iso.org/standard/22691.html)

## Stream and release checks

- Windows Release build and the repository runner passed **178 tests**.
  Ubuntu Release build and the same runner passed **151 tests**.
  The 27 Media Foundation tests are Windows-specific. Both builds
  completed with zero warnings and the FATE results matched across the
  two platforms. The local runs exercised the Windows and Linux build
  and test steps. Hosted GitHub runs require a commit containing the
  changes.
- Failure tests cover false synchronization, truncated headers, payloads
  and tags, missing reservoir data, invalid Huffman tables and bit budgets,
  CRC failure, and inconsistent gapless frame counts. The conformance test
  also verifies the public errors and offsets for the four cases above.
- Local NuGet packages contain managed assemblies with dependency chain
  `Broiler.Media.Audio.Managed → Broiler.Media.Audio → Broiler.Media`.
  A package-only Windows x64 consumer restored from the local feed and both
  the trimmed and NativeAOT builds decoded 5,760 reference sample frames.
  The packages contain no codec binaries outside the managed assemblies
  and no test fixtures.

## Streaming performance

The benchmark streams 1,800 repetitions of the 48 kHz two-channel joint
stereo fixture, including reservoir use and window switching. A forward-only
source holds one compressed segment, and the output counts frames without
retaining PCM. The separate live-heap pass forces GC every 30 seconds of
decoded audio. The peak is the largest sampled increase over the measured
baseline while the decoder was active.

| Platform | Audio duration | Wall time | Real-time multiple | Peak sampled live heap above baseline |
| --- | ---: | ---: | ---: | ---: |
| Windows x64 | 302.4 s | 1.992 s | 151.8× | 59,568 bytes |
| Ubuntu x64 under WSL2 | 302.4 s | 1.892 s | 159.8× | 50,304 bytes |

The long run allocated about 432 MB cumulatively on each platform, mostly
short-lived PCM, frame and granule buffers. Post-run live heap after full
GC changed by 88 bytes on Windows and 40 bytes on Ubuntu. These are
measurements on one host.

## Reproduce

From the repository root, with the standard .NET SDK and Bash:

```sh
dotnet build Broiler.Media.slnx -c Release
bash eng/run-tests.sh Release
dotnet run --project src/tests/Broiler.Media.Audio.Managed.Tests -c Release --no-build -- --mp3-benchmark
```

Use the public vectors in their supplied format for the comparison. The
downloads are kept under the ignored `artifacts` directory.

```sh
vectors=artifacts/mp3-m6/vectors
source=https://fate-suite.ffmpeg.org/mp3-conformance
mkdir -p "$vectors"
for name in compl he_32khz he_44khz he_48khz he_free he_mode hecommon si si_block si_huff sin1k0db
do
  curl -fL "$source/$name.bit" -o "$vectors/$name.bit" || exit 1
  curl -fL "$source/$name.pcm" -o "$vectors/$name.pcm" || exit 1
done
for name in compl he_32khz he_44khz he_48khz hecommon si si_block
do
  curl -fL "$source/$name.f32" -o "$vectors/$name.f32" || exit 1
done
dotnet run --project src/tests/Broiler.Media.Audio.Managed.Tests -c Release --no-build -- --mp3-conformance "$vectors"
```
