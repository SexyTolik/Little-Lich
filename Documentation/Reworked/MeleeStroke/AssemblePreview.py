"""Package native Game View PNG captures into a lossless APNG preview.

Only the PNG animation container is written. Original compressed image data is
copied verbatim: no drawing, resizing, palette conversion or retouching.
"""
from pathlib import Path
import struct
import zlib

ROOT = Path(__file__).resolve().parent
SIGNATURE = b'\x89PNG\r\n\x1a\n'

def chunks(path):
    data = path.read_bytes()
    assert data[:8] == SIGNATURE
    offset = 8
    result = []
    while offset < len(data):
        length, = struct.unpack('>I', data[offset:offset+4])
        kind = data[offset+4:offset+8]
        payload = data[offset+8:offset+8+length]
        crc, = struct.unpack('>I', data[offset+8+length:offset+12+length])
        assert crc == zlib.crc32(kind+payload) & 0xffffffff
        result.append((kind, payload))
        offset += length+12
    return result

def chunk(kind, data):
    return struct.pack('>I', len(data))+kind+data+struct.pack('>I', zlib.crc32(kind+data) & 0xffffffff)

sources = [(ROOT/f'Slash-pose-{i}.png', 4) for i in range(3)] + [(ROOT/'Idle.png', 80)]
frames = [chunks(path) for path, _ in sources]
header = frames[0][0][1]
assert all(frame[0] == (b'IHDR', header) for frame in frames)
width, height = struct.unpack('>II', header[:8])
out = SIGNATURE+chunk(b'IHDR', header)+chunk(b'acTL', struct.pack('>II', len(frames), 0))
sequence = 0
for index, (frame, (_, duration)) in enumerate(zip(frames, sources)):
    control = struct.pack('>IIIIIHHBB', sequence, width, height, 0, 0, duration, 100, 0, 0)
    out += chunk(b'fcTL', control)
    sequence += 1
    for kind, payload in frame:
        if kind != b'IDAT':
            continue
        if index == 0:
            out += chunk(b'IDAT', payload)
        else:
            out += chunk(b'fdAT', struct.pack('>I', sequence)+payload)
            sequence += 1
out += chunk(b'IEND', b'')
destination = ROOT/'Preview.png'
destination.write_bytes(out)
assert sum(kind == b'fcTL' for kind, _ in chunks(destination)) == 4
print(f'Native capture preview: {width}x{height}, 4 lossless frames, {len(out)} bytes')
