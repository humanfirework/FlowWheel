#!/usr/bin/env python3
"""Pack PNG frames (icon_256.png, ..., icon_16.png) into a Windows .ico.

ICO frames here are PNG-compressed (Vista+ format). This keeps the file tiny and
lossless; Windows 10/11 Explorer, WPF and Visual Studio all read PNG frames fine.

Window / taskbar icons per DPI:
- 100%: 16 (tray), 32 (taskbar)
- 125%: 20 (tray), 40 (taskbar)
- 150%: 24 (tray), 48 (taskbar)
- 200%: 32 (tray), 64 (taskbar)
plus 96/128/256 for large thumbnails, Alt+Tab and Explorer.

Usage: python tools/pack_ico.py <frames_dir> <out.ico> [--copy-largest <png_out>]
"""
import os
import struct
import sys

SIZES = [256, 128, 96, 64, 48, 40, 32, 24, 20, 16]


def build_ico(frames_dir: str, out_path: str) -> None:
    blobs = []
    for size in SIZES:
        path = os.path.join(frames_dir, f"icon_{size}.png")
        if not os.path.exists(path):
            print(f"skip missing frame: {path}")
            continue
        data = open(path, "rb").read()
        if data[:8] != b"\x89PNG\r\n\x1a\n":
            raise SystemExit(f"not a PNG: {path}")
        blobs.append((size, data))

    if not blobs:
        raise SystemExit("no frames found")

    header = struct.pack("<HHH", 0, 1, len(blobs))
    entries = []
    offset = 6 + 16 * len(blobs)
    for size, data in blobs:
        w = 0 if size >= 256 else size
        h = 0 if size >= 256 else size
        # width, height, colors, reserved, planes, bitcount, bytes, offset
        entries.append(struct.pack("<BBBBHHII", w, h, 0, 0, 1, 32, len(data), offset))
        offset += len(data)

    with open(out_path, "wb") as f:
        f.write(header)
        for entry in entries:
            f.write(entry)
        for _, data in blobs:
            f.write(data)
    print(f"wrote {out_path}: {offset} bytes, {len(blobs)} frames")


if __name__ == "__main__":
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    frames_dir, out_path = sys.argv[1], sys.argv[2]
    build_ico(frames_dir, out_path)
    if "--copy-largest" in sys.argv:
        idx = sys.argv.index("--copy-largest")
        largest_path = os.path.join(frames_dir, "icon_256.png")
        dst = sys.argv[idx + 1]
        with open(largest_path, "rb") as src, open(dst, "wb") as out:
            out.write(src.read())
        print(f"copied largest frame -> {dst}")