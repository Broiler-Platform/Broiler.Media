import ctypes as c
import hashlib, json, math, struct, sys, zipfile
from pathlib import Path

if len(sys.argv) != 3:
    raise SystemExit('Usage: python generate-m4-vectors.py OUTPUT_ZIP AUDACITY_DLL_DIRECTORY')

output = Path(sys.argv[1])
folder = Path(sys.argv[2])
rate_list = (44100, 48000, 32000, 22050, 24000, 16000, 11025, 12000, 8000)
lame = c.CDLL(str(folder / 'libmp3lame.dll'))
mpg = c.CDLL(str(folder / 'mpg123.dll'))

def api(lib, name, result, *arguments):
    f = getattr(lib, name)
    f.restype, f.argtypes = result, arguments
    return f

pointer = c.c_void_p
integer = c.c_int

def lame_encode(rate, mode, crc=False, free=False, vbr=False, ms=False):
    channels = 1 if mode == 3 else 2
    count = int(0.14 * rate)
    def signal(i, frequency, phase):
        t = i / rate
        beat = (t + phase) % 0.037
        gain = 0.015 if beat < 0.012 else 0.62
        return round(26500 * gain * (0.75 * math.sin(2 * math.pi * (frequency*t+290*t*t)) +
                                     0.18 * math.sin(2 * math.pi * (3*frequency+7)*t)))
    left = (c.c_short * count)(*(signal(i, 430, 0.0) for i in range(count)))
    right = (c.c_short * count)(*(signal(i, 719, 0.003) for i in range(count)))
    handle = api(lame, 'lame_init', pointer)()
    try:
        bitrate = 384 if free else 128 if rate >= 32000 else 64 if rate >= 16000 else 32
        for field, value in [('num_channels', channels), ('in_samplerate', rate), ('out_samplerate', rate),
                             ('mode', mode), ('brate', bitrate), ('error_protection', int(crc)),
                             ('free_format', int(free)), ('bWriteVbrTag', 0), ('force_ms', int(ms)),
                             ('VBR', 4 if vbr else 0), ('VBR_q', 5)]:
            assert api(lame, 'lame_set_' + field, integer, pointer, integer)(handle, value) == 0, field
        api(lame, 'lame_set_write_id3tag_automatic', None, pointer, integer)(handle, 0)
        assert api(lame, 'lame_init_params', integer, pointer)(handle) == 0
        buf = c.create_string_buffer(65536)
        used = api(lame, 'lame_encode_buffer', integer, pointer, pointer, pointer, integer, pointer,
                   integer)(handle, left, right, count, buf, len(buf))
        assert used >= 0
        data = buf.raw[:used]
        used = api(lame, 'lame_encode_flush', integer, pointer, pointer, integer)(handle, buf, len(buf))
        assert used >= 0
        return data + buf.raw[:used]
    finally:
        api(lame, 'lame_close', integer, pointer)(handle)

def mpg_decode(data, rate, channels):
    handle = api(mpg, 'mpg123_new', pointer, c.c_char_p, pointer)(b'generic', c.byref(integer()))
    assert handle
    try:
        assert api(mpg, 'mpg123_param', integer, pointer, integer, c.c_long, c.c_double)(handle, 1, 0, 0) == 0
        assert api(mpg, 'mpg123_format_none', integer, pointer)(handle) == 0
        assert api(mpg, 'mpg123_format', integer, pointer, c.c_long, integer, integer)(handle, rate, channels, 0x200) == 0
        assert api(mpg, 'mpg123_open_feed', integer, pointer)(handle) == 0
        assert api(mpg, 'mpg123_feed', integer, pointer, c.c_char_p, c.c_size_t)(handle, data, len(data)) == 0
        read = api(mpg, 'mpg123_read', integer, pointer, pointer, c.c_size_t, pointer)
        chunk = c.create_string_buffer(32768)
        size = c.c_size_t()
        result = bytearray()
        while True:
            status = read(handle, chunk, len(chunk), c.byref(size))
            result.extend(chunk.raw[:size.value])
            if status in (-10, -12):
                break
            assert status in (0, -11), status
        arate, achannels, fmt = c.c_long(), integer(), integer()
        assert api(mpg, 'mpg123_getformat', integer, pointer, pointer, pointer, pointer)(
            handle, c.byref(arate), c.byref(achannels), c.byref(fmt)) == 0
        assert (arate.value, achannels.value, fmt.value) == (rate, channels, 0x200)
        return bytes(result)
    finally:
        api(mpg, 'mpg123_delete', None, pointer)(handle)

def bits(value, length):
    if length == 0:
        assert value == 0
        return ''
    assert 0 <= value < 1 << length
    return f'{value:0{length}b}'

def octets(bit_string):
    bit_string += '0' * (-len(bit_string) % 8)
    return int(bit_string, 2).to_bytes(len(bit_string) // 8, 'big') if bit_string else b''

def synthetic_frame(rate, mode, extension, block_types, mixed=False, lsf_scale=0):
    sample_index = rate_list.index(rate)
    mpeg1 = sample_index < 3
    channels = 1 if mode == 3 else 2
    version = 3 if mpeg1 else 2 if sample_index < 6 else 0
    sample_index %= 3
    channel_bits = 5 if channels == 1 else 3
    side = bits(0, 9+channel_bits+4*channels if mpeg1 else 8+channels)
    data = ''
    for granule, block in enumerate(block_types):
        for channel in range(channels):
            intensity = channel == 1 and (extension & 1) != 0
            compress = (13 if mpeg1 else 258+lsf_scale) if intensity else 0
            coded = ''
            if intensity:
                count = 35 if block == 2 and mixed else 36 if block == 2 else 21
                for band in range(count):
                    coded += bits((3, 1, 2, 7, 5, 0, 6)[band % 7], 3)
            if intensity:
                active = [2, 6, 14, 26] if block == 2 else [2, 5, 13]
            elif channel == 0:
                active = [0, 17, 18, 35, 36, 40, 52, 70, 87, 100, 113, 119]
            else:
                active = [2, 10, 19, 22, 37, 53, 65, 81, 97]
            pairs = max(active)//2 + 1
            codes = {(0,0):'1', (0,1):'001', (1,0):'01', (1,1):'000'}
            for i in range(pairs):
                x, y = int(2*i in active), int(2*i+1 in active)
                coded += codes[x,y]
                if x:
                    coded += bits((i+granule+channel) & 1, 1)
                if y:
                    coded += bits((i+channel) & 1, 1)
            side += bits(len(coded), 12) + bits(pairs, 9) + bits(190 if channel == 0 else 188, 8)
            side += bits(compress, 4 if mpeg1 else 9)
            if block:
                side += '1' + bits(block, 2) + bits(int(block == 2 and mixed), 1) + '0000100001'
                side += '000001010'
            else:
                side += '0' + '000010000100001' + '0000000'
            side += '000' if mpeg1 else '00'
            data += coded
    expected_side = ((17 if channels == 1 else 32) if mpeg1 else (9 if channels == 1 else 17))
    assert len(side) == expected_side * 8
    length = (144 if mpeg1 else 72) * (128000 if mpeg1 else 64000) // rate
    header = bytes([0xff, 0xe3 | (version << 3), (9 if mpeg1 else 8) << 4 | sample_index << 2,
                    mode << 6 | extension << 4])
    payload = header + octets(side) + octets(data)
    assert len(payload) <= length
    return payload.ljust(length, b'\0')

vectors = [
    ('8000-crc', 8000, 2, lame_encode(8000, 0, crc=True)),
    ('11025-joint', 11025, 2, lame_encode(11025, 1, ms=True)),
    ('12000-stereo', 12000, 2, lame_encode(12000, 0)),
    ('16000-mono', 16000, 1, lame_encode(16000, 3)),
    ('22050-stereo', 22050, 2, lame_encode(22050, 0)),
    ('24000-joint', 24000, 2, lame_encode(24000, 1, ms=True)),
    ('32000-vbr', 32000, 2, lame_encode(32000, 0, vbr=True)),
    ('44100-free', 44100, 2, lame_encode(44100, 0, free=True)),
    ('48000-joint', 48000, 2, lame_encode(48000, 1, ms=True)),
    ('44100-mixed', 44100, 1, b''.join(synthetic_frame(44100, 3, 0, b, mixed=True) for b in [(0,1), (2,2), (3,0)])),
    ('44100-dual', 44100, 2, synthetic_frame(44100, 2, 0, (0,0))*2),
    ('44100-intensity', 44100, 2, b''.join(synthetic_frame(44100, 1, 1, b) for b in [(0,1), (2,2), (3,0)])),
    ('22050-combined', 22050, 2, b''.join(synthetic_frame(22050, 1, 3, (b,), lsf_scale=i%2) for i,b in enumerate([0,1,2,2,3,0]))),
]

def archive_record(archive, name, data):
    entry = zipfile.ZipInfo(name)
    entry.compress_type = zipfile.ZIP_DEFLATED
    archive.writestr(entry, data, compresslevel=9)

assert api(mpg, 'mpg123_init', integer)() == 0
try:
    with zipfile.ZipFile(output, 'x') as archive:
        for name, rate, channels, encoded in vectors:
            pcm = mpg_decode(encoded, rate, channels)
            peak = max(abs(v[0]) for v in struct.iter_unpack('<f', pcm))
            assert 0.0001 < peak and len(pcm) % (4 * channels) == 0
            archive_record(archive, name + '.mp3', encoded)
            archive_record(archive, name + '.f32le', pcm)
            print(name, len(encoded), len(pcm) // (4 * channels), f'{peak:.5f}')
finally:
    api(mpg, 'mpg123_exit', None)()

print('zip', output.stat().st_size, hashlib.sha256(output.read_bytes()).hexdigest())
