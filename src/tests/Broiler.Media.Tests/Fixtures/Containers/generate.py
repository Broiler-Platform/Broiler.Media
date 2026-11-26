"""Regenerate synthetic fixtures with FFmpeg and reference results with PyAV."""

import hashlib
import json
from pathlib import Path
import struct
import subprocess

import av
import imageio_ffmpeg

ROOT = Path(__file__).resolve().parent
FFMPEG = imageio_ffmpeg.get_ffmpeg_exe()


def encode(output, *args):
    subprocess.run([FFMPEG, "-v", "error", "-y", *args, "-fflags", "+bitexact",
                    "-map_metadata", "-1", str(output)], check=True)


def ogg_pages(data):
    offset = 0
    while offset < len(data):
        assert data[offset:offset + 4] == b"OggS"
        header = data[offset:offset + 27]
        end_table = offset + 27 + header[26]
        laces = data[offset + 27:end_table]
        end_page = end_table + sum(laces)
        yield header, laces, data[end_table:end_page]
        offset = end_page


def ogg_page(header, laces, body, sequence, flags, granule):
    page = bytearray(header + laces + body)
    struct.pack_into("<Bq", page, 5, flags, granule)
    struct.pack_into("<II", page, 18, sequence, 0)
    page[26] = len(laces)
    crc = 0
    for value in page:
        crc ^= value << 24
        for _ in range(8):
            crc = ((crc << 1) ^ (0x04C11DB7 if crc & 0x80000000 else 0)) & 0xFFFFFFFF
    struct.pack_into("<I", page, 22, crc)
    return page


def repaginate_ogg(source):
    result = bytearray()
    serials = []
    split = False
    for header, laces, body in ogg_pages(source):
        flags, granule, serial, sequence = struct.unpack_from("<BqII", header, 5)
        if flags & 2:
            serials.append(serial)
        if serial != serials[0]:
            result += header + laces + body
        elif not split and sequence >= 2 and laces and laces[0] == 255 and not flags & 1:
            # Move the first segment to its own page without changing codec bytes.
            result += ogg_page(header, laces[:1], body[:255], sequence, flags & ~4, -1)
            result += ogg_page(header, laces[1:], body[255:], sequence + 1, flags | 1, granule)
            split = True
        elif split:
            result += ogg_page(header, laces, body, sequence + 1, flags, granule)
        else:
            result += header + laces + body
    assert split and len(serials) == 2 and len(set(serials)) == 2
    return result, serials


def vorbis_configuration(data, decoder_config):
    # libavformat retains the identification and setup headers but normalizes
    # comments. Keep the comment bytes from the source for the expected config.
    packets = []
    packet = bytearray()
    for _, laces, body in ogg_pages(data):
        offset = 0
        for size in laces:
            packet += body[offset:offset + size]
            offset += size
            if size != 255:
                packets.append(bytes(packet))
                packet.clear()
            if len(packets) == 3:
                break
        if len(packets) == 3:
            break
    identification, comment, setup = packets
    assert decoder_config[0] == 2 and decoder_config[1] == len(identification)
    assert decoder_config[3:3 + len(identification)] == identification
    assert decoder_config.endswith(setup)

    def lace(size):
        return b"\xff" * (size // 255) + bytes([size % 255])

    return b"\x02" + lace(len(identification)) + lace(len(comment)) + identification + comment + setup


def probe(path, serials=None, video_pts_origin=None, matroska_opus_duration=None):
    source = path.read_bytes()
    tracks = []
    track_ids = {}
    packets = []
    with av.open(str(path)) as container:
        for stream in container.streams:
            track_id = serials[stream.index] if serials is not None else stream.id
            track_ids[stream.index] = track_id
            config = stream.codec_context.extradata or b""
            if stream.codec_context.name == "vorbis":
                config = vorbis_configuration(source, config)
            tracks.append(dict(nativeId=track_id, linkIndex=0, kind=stream.type,
                               codecId=stream.codec_context.name, numerator=stream.time_base.numerator,
                               denominator=stream.time_base.denominator, configurationSize=len(config),
                               configurationSha256=hashlib.sha256(config).hexdigest()))
            if matroska_opus_duration is not None:
                tracks[-1].update(numerator=1, denominator=1_000_000_000)

        for packet in container.demux():
            if packet.dts is None and packet.pts is None and packet.size == 0:
                continue  # PyAV's flush sentinel
            assert packet.time_base == packet.stream.time_base
            packets.append(dict(nativeId=track_ids[packet.stream.index], linkIndex=0, dts=packet.dts,
                                pts=packet.pts, duration=packet.duration or None, isSync=packet.is_keyframe,
                                size=packet.size, sha256=hashlib.sha256(bytes(packet)).hexdigest(),
                                offset=packet.pos if serials is None else None))
            if matroska_opus_duration is not None:
                factor = int(packet.stream.time_base * 1_000_000_000)
                audio = packet.stream.type == "audio"
                # These fixtures use the default millisecond Segment clock and
                # 6.5 ms Opus codec delay. Libavformat rounds the delay to a tick.
                pts = packet.pts * factor + (500_000 if audio else 0)
                duration = packet.duration * factor or (matroska_opus_duration if audio else None)
                for side in packet.iter_sidedata():
                    if side.data_type == "skip_samples":
                        _, discard = struct.unpack_from("<II", memoryview(side))
                        if discard:
                            duration = matroska_opus_duration - discard * 1_000_000_000 // 48_000
                packets[-1].update(dts=pts if audio else None, pts=pts, duration=duration, offset=None)
    if video_pts_origin is not None:
        # libavformat moves the entire video PTS timeline to compensate for
        # negative composition offsets. Normalize to the fixture's known
        # first native PTS while preserving the independent PTS deltas.
        video = [packet for packet in packets if packet["nativeId"] == 1]
        shift = video[0]["pts"] - video_pts_origin
        for packet in video:
            packet["pts"] -= shift
    output = dict(sourceSha256=hashlib.sha256(source).hexdigest(), tracks=tracks, packets=packets)
    path.with_suffix(".json").write_text(json.dumps(output, indent=2) + "\n", encoding="utf-8", newline="\n")
    return packets


def mp4_boxes(data, start, stop):
    while start < stop:
        size, kind = struct.unpack_from(">I4s", data, start)
        assert 8 <= size <= stop - start
        yield kind, start + 8, start + size
        start += size


def add_fragment_gap(path):
    with av.open(str(path)) as container:
        gaps = {stream.id: int(1 / (5 * stream.time_base)) for stream in container.streams}
    data = bytearray(path.read_bytes())
    fragments = 0
    for kind, start, stop in mp4_boxes(data, 0, len(data)):
        if kind != b"moof":
            continue
        fragments += 1
        if fragments == 1:
            continue
        for kind, start, stop in mp4_boxes(data, start, stop):
            if kind != b"traf":
                continue
            children = {kind: start for kind, start, _ in mp4_boxes(data, start, stop)}
            track_id = struct.unpack_from(">I", data, children[b"tfhd"] + 4)[0]
            offset = children[b"tfdt"]
            field = ">Q" if data[offset] == 1 else ">I"
            timestamp = struct.unpack_from(field, data, offset + 4)[0]
            struct.pack_into(field, data, offset + 4, timestamp + gaps[track_id])
    assert fragments >= 3
    path.write_bytes(data)


def reference_seeks(path, packets):
    video = [packet for packet in packets if packet["nativeId"] == 1]
    keys = [packet["pts"] for packet in video if packet["isSync"]]
    seeks = []
    for before, after in zip(keys, keys[1:]):
        target = before + (after - before) * 2 // 3
        with av.open(str(path)) as container:
            track = container.streams.video[0]
            container.seek(target, stream=track, backward=True)
            start = next(packet for packet in container.demux(track) if packet.size)
            assert start.is_keyframe
            digest = hashlib.sha256(bytes(start)).hexdigest()
        index = next(i for i, packet in enumerate(video) if packet["sha256"] == digest and packet["dts"] == start.dts)
        presentable = min((packet["pts"] for packet in video[index:] if packet["pts"] >= target), default=None)
        seeks.append(dict(target=target, decodeStart=start.dts, firstPresentable=presentable, sha256=digest))
    path.with_suffix(".seeks.json").write_text(json.dumps(seeks, indent=2) + "\n", encoding="utf-8", newline="\n")


def ebml_vint(value):
    width = max(1, (value.bit_length() + 6) // 7)
    if value == (1 << (7 * width)) - 1:
        width += 1
    return (value | (1 << (7 * width))).to_bytes(width, "big")


def ebml(identifier, data, unknown=False):
    key = identifier.to_bytes((identifier.bit_length() + 7) // 8, "big")
    return key + (b"\xff" if unknown else ebml_vint(len(data))) + data


def ebml_uint(identifier, value):
    return ebml(identifier, value.to_bytes(max(1, (value.bit_length() + 7) // 8), "big"))


def make_laced_matroska(path, opus):
    with av.open(str(opus)) as container:
        stream = container.streams.audio[1]
        config = stream.codec_context.extradata
        frames = [bytes(packet) for packet in container.demux(stream) if packet.size]
    assert len(frames) >= 3 and len(set(map(len, frames[:3]))) == 3
    head = ebml(0x1A45DFA3, ebml_uint(0x4286, 1) + ebml_uint(0x42F7, 1) + ebml_uint(0x42F2, 4)
                + ebml_uint(0x42F3, 8) + ebml(0x4282, b"matroska") + ebml_uint(0x4287, 4) + ebml_uint(0x4285, 2))
    info = ebml(0x1549A966, ebml_uint(0x2AD7B1, 1_000_000) + ebml(0x4D80, b"Broiler") + ebml(0x5741, b"Broiler"))
    audio = ebml(0xE1, ebml(0xB5, struct.pack(">d", 48000.0)) + ebml_uint(0x9F, 1))
    track = ebml(0xAE, ebml_uint(0xD7, 1) + ebml_uint(0x73C5, 1) + ebml_uint(0x83, 2) + ebml_uint(0x9C, 1)
                 + ebml(0x86, b"A_OPUS") + ebml(0x63A2, config) + ebml_uint(0x23E383, 60_000_000)
                 + ebml_uint(0x56AA, 6_500_000) + ebml_uint(0x56BB, 80_000_000) + audio)
    payload = info + ebml(0x1654AE6B, track)
    cues = b""
    for mode in (1, 2, 3):
        pts = (mode - 1) * 180
        stamp = ebml_uint(0xE7, pts)
        parts = frames[:3] if mode != 2 else [frames[0]] * 3
        laces = b""
        if mode == 1:
            for part in parts[:-1]:
                laces += b"\xff" * (len(part) // 255) + bytes([len(part) % 255])
        elif mode == 3:
            parts = [frames[1], frames[0], frames[2]]
            laces = ebml_vint(len(parts[0])) + ebml_vint(63 + len(parts[1]) - len(parts[0]))
        block = b"\x81\0\0" + bytes([(mode << 1) | (0x80 if mode != 1 else 0), 2]) + laces + b"".join(parts)
        coded = ebml(0xA0, ebml(0xA1, block) + ebml_uint(0x9B, 180)) if mode == 1 else ebml(0xA3, block)
        position = ebml_uint(0xF7, 1) + ebml_uint(0xF1, len(payload)) + ebml_uint(0xF0, len(stamp))
        cues += ebml(0xBB, ebml_uint(0xB3, pts) + ebml(0xB7, position))
        payload += ebml(0x1F43B675, stamp + coded, unknown=True)
    path.write_bytes(head + ebml(0x18538067, payload + ebml(0x1C53BB6B, cues), unknown=True))


def reference_matroska_seeks(path, packets, audio=False):
    primary = [packet for packet in packets if packet["nativeId"] == 1]
    keys = [packet["pts"] for packet in primary if packet["isSync"]]
    targets = [280_000_000, 450_000_000] if audio else [(a + b) // 2 for a, b in zip(keys, keys[1:])]
    seeks = []
    for target in targets:
        with av.open(str(path)) as container:
            track = container.streams.audio[0] if audio else container.streams.video[0]
            anchor = target - (80_000_000 if audio else 0)
            tick = track.time_base * 1_000_000_000
            container.seek(int(anchor / tick), stream=track, backward=True)
            start = next(packet for packet in container.demux(track) if packet.size)
            assert start.is_keyframe
            digest = hashlib.sha256(bytes(start)).hexdigest()
            timestamp = int(start.pts * tick) + (500_000 if audio else 0)
        index = next(i for i, packet in enumerate(primary) if packet["sha256"] == digest and packet["pts"] == timestamp)
        presentable = min((packet["pts"] for packet in primary[index:] if packet["pts"] >= target), default=None)
        seeks.append(dict(target=target, start=timestamp, firstPresentable=presentable, sha256=digest))
    path.with_suffix(".seeks.json").write_text(json.dumps(seeks, indent=2) + "\n", encoding="utf-8", newline="\n")


def make_flac_fixtures():
    native = ROOT / "stereo.flac"
    wrapped = ROOT / "stereo-flac.ogg"
    for target, mux in ((native, "flac"), (wrapped, "ogg")):
        encode(target, "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=48000:duration=0.13",
               "-f", "lavfi", "-i", "sine=frequency=663:sample_rate=48000:duration=0.13",
               "-filter_complex", "amerge=inputs=2", "-c:a", "flac", "-sample_fmt", "s16",
               "-metadata", "TITLE=Broiler FLAC", "-f", mux)
    entries = []
    with av.open(str(native)) as container:
        for packet in container.demux(audio=0):
            if packet.size:
                entries.append((packet.pts, packet.pos, packet.duration))
    table = b"".join(struct.pack(">QQH", pts, position - entries[0][1], duration)
                     for pts, position, duration in entries)
    assert len(entries) >= 2
    data = native.read_bytes()
    assert data[:8] == b"fLaC\0\0\0\x22"
    native.write_bytes(data[:42] + b"\x03" + len(table).to_bytes(3, "big") + table + data[42:])
    probe(native, [1])
    serials = [struct.unpack_from("<I", header, 14)[0] for header, _, _ in ogg_pages(wrapped.read_bytes()) if header[5] & 2]
    probe(wrapped, serials)
    subprocess.run([FFMPEG, "-v", "error", "-y", "-i", str(native), "-f", "s16le", str(ROOT / "stereo.s16le")],
                   check=True)


def main():
    mp4 = ROOT / "reordered-av.mp4"
    encode(mp4, "-f", "lavfi", "-i", "testsrc2=size=64x48:rate=10:duration=0.6",
           "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=48000:duration=0.6",
           "-c:v", "libx264", "-threads:v", "1", "-bf", "2", "-g", "6",
           "-x264-params", "b-adapt=0:scenecut=0", "-flags:v", "+bitexact",
           "-c:a", "aac", "-flags:a", "+bitexact", "-b:a", "32k")
    packets = probe(mp4)
    video_pts = [p["pts"] for p in packets if p["nativeId"] == 1]
    assert video_pts != sorted(video_pts)

    fragmented = ROOT / "fragmented-av.mp4"
    encode(fragmented, "-f", "lavfi", "-i", "testsrc2=size=64x48:rate=10:duration=1.2",
           "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=48000:duration=1.2",
           "-c:v", "libx264", "-threads:v", "1", "-bf", "2", "-g", "4",
           "-x264-params", "b-adapt=0:scenecut=0", "-flags:v", "+bitexact",
           "-c:a", "aac", "-flags:a", "+bitexact", "-b:a", "32k", "-use_editlist", "0", "-frag_interleave", "1",
           "-movflags", "+empty_moov+default_base_moof+frag_keyframe+negative_cts_offsets+skip_trailer")
    add_fragment_gap(fragmented)
    reference_seeks(fragmented, probe(fragmented, video_pts_origin=0))

    ogg = ROOT / "continued-opus.ogg"
    encode(ogg, "-f", "lavfi", "-i", "sine=frequency=660:sample_rate=48000:duration=0.18",
           "-f", "lavfi", "-i", "sine=frequency=880:sample_rate=48000:duration=0.18",
           "-map", "0:a", "-map", "1:a", "-c:a", "libopus", "-frame_duration", "60",
           "-b:a:0", "96k", "-b:a:1", "24k", "-flags:a", "+bitexact", "-page_duration", "60000")
    data, serials = repaginate_ogg(ogg.read_bytes())
    ogg.write_bytes(data)
    probe(ogg, serials)

    matroska = ROOT / "laced-opus.mkv"
    make_laced_matroska(matroska, ogg)
    reference_matroska_seeks(matroska, probe(matroska, [1], matroska_opus_duration=60_000_000), audio=True)

    webm = ROOT / "interleaved.webm"
    encode(webm, "-f", "lavfi", "-i", "testsrc2=size=64x48:rate=10:duration=0.9",
           "-f", "lavfi", "-i", "sine=frequency=440:sample_rate=48000:duration=0.9",
           "-c:v", "libvpx", "-threads:v", "1", "-g", "3", "-lag-in-frames", "0", "-auto-alt-ref", "0",
           "-c:a", "libopus", "-b:a", "32k", "-flags:a", "+bitexact", "-cluster_time_limit", "300")
    reference_matroska_seeks(webm, probe(webm, [1, 2], matroska_opus_duration=20_000_000))

    vorbis = ROOT / "timed-vorbis.ogg"
    encode(vorbis, "-f", "lavfi", "-i", "sine=frequency=520:sample_rate=48000:duration=0.35",
           "-c:a", "libvorbis", "-flags:a", "+bitexact", "-page_duration", "100000")
    serials = [struct.unpack_from("<I", header, 14)[0] for header, _, _ in ogg_pages(vorbis.read_bytes()) if header[5] & 2]
    probe(vorbis, serials)
    make_flac_fixtures()


if __name__ == "__main__":
    main()
