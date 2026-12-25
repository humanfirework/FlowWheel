"""Export the FlowWheel mark with Chromium's SVG renderer; package transparent ICO frames."""
from pathlib import Path
import os
import shutil
import struct
import subprocess

from PIL import Image

root = Path(__file__).resolve().parents[1]
browser = Path(os.environ['FLOWWHEEL_BROWSER']) if os.environ.get('FLOWWHEEL_BROWSER') else None
if browser is None:
    browser = next(iter(sorted(Path(r'C:\Program Files (x86)\Microsoft\Edge\Application').glob('*/msedge.exe'), reverse=True)), None)
if browser is None or not browser.is_file():
    raise SystemExit('Set FLOWWHEEL_BROWSER to an installed Chromium-based browser executable.')
source = root / 'tools' / 'flowwheel-icon.html'
proof = Path(os.environ['TEMP']) / 'flowwheel-app-proof.png'
if proof.exists():
    proof.unlink()
# Keep the browser profile in a disposable directory, not the app's user profile.
temp = Path(os.environ['TEMP']) / 'flowwheel-svg-render-profile'
# Isolated browser process. Only local source artwork is rendered.
proc = subprocess.run([str(browser), '--headless=new', '--disable-gpu', '--disable-extensions', '--no-first-run', f'--user-data-dir={temp}', '--hide-scrollbars', '--default-background-color=00000000', '--window-size=512,512', f'--screenshot={proof}', source.as_uri()], stdout=subprocess.PIPE, stderr=subprocess.PIPE, creationflags=subprocess.CREATE_NO_WINDOW, timeout=30)
if proc.returncode or not proof.is_file():
    raise SystemExit(f'PNG export failed: {proc.returncode} {proc.stderr.decode(errors="replace")[-500:]}')
assets = root / 'Assets' / 'icons'
shutil.copyfile(proof, assets / 'flowwheel-app.png')
master = Image.open(proof).convert('RGBA')
sizes = [256, 128, 64, 48, 32, 16]
images = [master.resize((n, n), Image.Resampling.LANCZOS) for n in sizes]
# NOTE: This script renders flowwheel-icon.html (the mascot PNG). It is NOT the
# brand icon pipeline; to losslessly compress an existing brand ICO use compress_ico.py.
from io import BytesIO
def dib_frame(im):
    # PNG-compressed ICO frames (supported since Windows Vista) avoid 32-bpp raw bloat.
    buf = BytesIO()
    im.save(buf, format='PNG')
    return buf.getvalue()
entries = [dib_frame(im) for im in images]
offset = 6 + 16 * len(sizes)
header = struct.pack('<HHH', 0, 1, len(sizes))
directory = bytearray()
for n, data in zip(sizes, entries):
    directory += struct.pack('<BBBBHHII', n % 256, n % 256, 0, 0, 1, 32, len(data), offset)
    offset += len(data)
(root / 'app.ico').write_bytes(header + directory + b''.join(entries))
print('APP_ICON_OK', master.size, sizes)
