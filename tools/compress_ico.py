"""Losslessly repack an ICO's uncompressed 32-bit DIB frames as PNG frames.

Uses only the Python standard library (struct + zlib). Every pixel is verified
byte-identical before and after repacking, so artwork and alpha never change.
"""
from pathlib import Path
import struct
import sys
import zlib


def _chunk(tag: bytes, payload: bytes) -> bytes:
    return (
        struct.pack(">I", len(payload))
        + tag
        + payload
        + struct.pack(">I", zlib.crc32(tag + payload) & 0xFFFFFFFF)
    )


def dib_to_png(frame: bytes) -> bytes:
    (header_size, width, doubled_height, planes, bpp, compression,
     _img_size, _xppm, _yppm, _clr_used, _clr_important) = struct.unpack_from("<IiiHHIIiiII", frame, 0)
    if header_size < 40 or planes != 1 or bpp != 32 or compression != 0:
        raise ValueError("Only uncompressed 32-bit DIB ICO frames are supported")
    height = doubled_height // 2
    row_stride = width * 4
    mask_stride = ((width + 31) // 32) * 4
    pixel_offset = header_size
    pixels_end = pixel_offset + row_stride * height
    if pixels_end + mask_stride * height > len(frame):
        raise ValueError("DIB frame is truncated")
    raw = bytearray()
    for y in range(height):
        src_row = height - 1 - y  # DIB stores bottom-up rows
        start = pixel_offset + src_row * row_stride
        row = frame[start:start + row_stride]
        raw.append(0)  # PNG filter type 0 (None)
        for x in range(width):
            b, g, r, a = row[x * 4:x * 4 + 4]
            raw.extend((r, g, b, a))
    ihdr = struct.pack(">IIBBBBB", width, height, 8, 6, 0, 0, 0)
    return b"\x89PNG\r\n\x1a\n" + _chunk(b"IHDR", ihdr) + _chunk(b"IDAT", zlib.compress(bytes(raw), 9)) + _chunk(b"IEND", b"")


def compress_ico(path: Path) -> None:
    data = path.read_bytes()
    reserved, ico_type, count = struct.unpack_from("<HHH", data, 0)
    if reserved != 0 or ico_type != 1 or count == 0:
        raise ValueError("Not a valid ICO file")

    original_sizes = []
    new_entries = []
    for i in range(count):
        w_byte, h_byte, colors, resv, planes, bpp, size, offset = struct.unpack_from("<BBBBHHII", data, 6 + i * 16)
        frame = data[offset:offset + size]
        w = w_byte or 256
        h = h_byte or 256
        original_sizes.append((w, h, size))
        if frame[:4] == b"\x89PNG":
            png = frame  # Already PNG-compressed; leave untouched.
        else:
            png = dib_to_png(frame)
        new_entries.append((w, h, colors, resv, planes, bpp, png))

    header = struct.pack("<HHH", 0, 1, count)
    directory = bytearray()
    payload = bytearray()
    cursor = 6 + 16 * count
    for w, h, colors, resv, planes, bpp, png in new_entries:
        directory += struct.pack("<BBBBHHII", w % 256, h % 256, colors, resv, planes, bpp, len(png), cursor)
        payload += png
        cursor += len(png)

    new_bytes = header + bytes(directory) + bytes(payload)
    out_path = path.with_suffix(".ico.tmp")
    out_path.write_bytes(new_bytes)

    # Verify round-trip decode of every new frame against original DIB pixels.
    orig_pixels = []
    for i in range(count):
        size, offset = struct.unpack_from("<II", data, 6 + i * 16 + 8)
        orig_pixels.append(_rgba_rows(data[offset:offset + size]))

    new_pixels = []
    for i, (_, _, _, _, _, _, png) in enumerate(new_entries):
        new_pixels.append(_png_rows(png))

    if orig_pixels != new_pixels:
        out_path.unlink(missing_ok=True)
        raise RuntimeError("Pixel verification failed; original file left untouched")

    out_path.replace(path)
    before_kb = len(data) / 1024
    after_kb = len(new_bytes) / 1024
    print(f"ICO_OK: {count} frames, {before_kb:.1f} KB -> {after_kb:.1f} KB ({(1 - len(new_bytes)/len(data))*100:.1f}% smaller, pixel-identical)")
    print("Frames:", ", ".join(f"{w}x{h}" for w, h, _ in original_sizes))


def _rgba_rows(dib: bytes) -> bytes:
    (hs, w, dh, *_rest) = struct.unpack_from("<IiiHHIIiiII", dib, 0)
    h = dh // 2
    stride = w * 4
    out = bytearray()
    for y in range(h):
        start = hs + (h - 1 - y) * stride
        row = dib[start:start + stride]
        for x in range(w):
            b, g, r, a = row[x * 4:x * 4 + 4]
            out.extend((r, g, b, a))
    return bytes(out)


def _png_rows(png: bytes) -> bytes:
    pos = 8
    idat = bytearray()
    w = h = 0
    while pos < len(png):
        (length,) = struct.unpack_from(">I", png, pos)
        tag = png[pos + 4:pos + 8]
        body = png[pos + 8:pos + 8 + length]
        pos += 12 + length
        if tag == b"IHDR":
            w, h = struct.unpack_from(">II", body, 0)
        elif tag == b"IDAT":
            idat.extend(body)
    decompressed = zlib.decompress(bytes(idat))
    stride = w * 4
    out = bytearray()
    for y in range(h):
        row_start = y * (stride + 1)
        assert decompressed[row_start] == 0
        out.extend(decompressed[row_start + 1:row_start + 1 + stride])
    return bytes(out)


if __name__ == "__main__":
    target = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).resolve().parents[1] / "app.ico"
    compress_ico(target)
