# Container demux reference fixtures

The fixtures and their reference data were generated for Broiler from
synthetic color patterns and sine waves. They can be redistributed under the
repository's [Apache-2.0 license](../../../../../LICENSE). No third-party
source media or tool binaries are included.

| Fixture | Coverage | Expected output |
| --- | --- | --- |
| `reordered-av.mp4` | Seekable, unfragmented MP4 with a trailing `moov`, 64×48 H.264 video with B-frames, and 48 kHz AAC audio | Track IDs 1 and 2, with 6 video packets and 30 audio packets. Video presentation timestamps differ from decode timestamps and are out of order in decode order. |
| `fragmented-av.mp4` | Initialization segment followed by three interleaved H.264/AAC fragments with signed composition offsets. A synthetic 200 ms decode-time gap precedes the second fragment. | 12 video and 58 audio packets. Two seeks between video sync samples verify the decoder start and the first reachable presentation timestamp. |
| `continued-opus.ogg` | Two multiplexed 48 kHz Opus streams with serial numbers 0 and 1. The first audio packet on serial 0 starts on a page containing a single 255-byte segment and completes on the next page. | Four audio packets per serial. The first packets have negative timestamps from Opus pre-skip, and the final packets reflect end trimming. |
| `timed-vorbis.ogg` | Mono 48 kHz Vorbis using short and long blocks over several pages. | Eighteen encoded packets with the first at DTS/PTS −128 and a final duration of 864 samples after end trimming. |
| `laced-opus.mkv` | Opus in an unknown-length Segment with three unknown-length Clusters. The blocks use Xiph, fixed-size, and EBML lacing. | Nine packets with 60 ms duration. Two Cues-based audio seeks verify the first preroll packet. |
| `interleaved.webm` | Interleaved VP8 and Opus, with keyframe Cues and a final Opus BlockGroup carrying discard padding. | Nine video and 46 audio packets. The last Opus packet has 6.5 ms of presentation duration. Two backward seeks verify the selected video sync packet. |
| `stereo.flac` and `stereo-flac.ogg` | The same 48 kHz stereo tones in native FLAC and Ogg FLAC, with different tones per channel. The native file has a title comment and a seek table built from independent frame positions. | Matching encoded packet hashes and sample-clock timing. `stereo.s16le` contains 6,240 independently decoded stereo PCM frames. |

Each JSON sidecar includes the file SHA-256, track identity, codec
configuration length and SHA-256, rational time base, and packet order as
returned by libavformat. Packet entries record the stream identity, encoded
size and SHA-256, DTS, PTS, duration, and sync flag. A null timing field
represents an unavailable value. MP4 packet offsets locate the encoded bytes
in the fixture. Ogg offsets are null because one packet can span pages.
Codec configurations use the decoder bytes returned by libavformat for these
formats. For Vorbis, the expected configuration retains the comment packet
from the source. The identification and setup packets are checked against
libavformat, which normalizes comments. Ogg identities use the native serials
from the beginning-of-stream pages, in discovery order, and zero-based link
indexes.

For fragmented MP4, the generator subtracts libavformat's constant video
presentation shift to match the file's native first PTS of zero. The
`fragmented-av.seeks.json` sidecar records the independent backward-seek
packet hash and decode timestamp, plus the earliest presentation timestamp at
or after each target among the remaining video packets.

The Matroska and WebM references use nanoseconds. The generator corrects
libavformat's millisecond rounding of the 6.5 ms Opus codec delay and uses
the known encoded frame duration and libavformat's discard side data for
the last WebM packet. Video DTS is represented as unknown. The seek
sidecars record libavformat's backward-seek packet hash and presentation
start, along with the first reachable PTS at or after each target.

## Reproduction

Run with Python 3.11 or later from this directory. The checked-in results use
FFmpeg 9.0.2 from `imageio-ffmpeg` and PyAV 18.1.1 with libavformat 62.12.103.
Different encoder builds can produce different valid bytes.

```sh
python -m pip install av==18.1.1 imageio-ffmpeg==0.8.1
python generate.py
```

The generator repaginates the first Opus packet before using PyAV to demux
the final files. Routine CI reads the checked-in inputs and references with
the .NET console test suite.
