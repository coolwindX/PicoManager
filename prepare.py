"""Restore only the four native runtime DLLs, with a pinned upstream SHA-256."""
from hashlib import sha256
from io import BytesIO
from pathlib import Path
from urllib.request import urlopen
from zipfile import ZipFile

URL = "https://developers.yubico.com/libfido2/Releases/libfido2-1.17.0-win.zip"
SHA = "9d07f27328fc6f3d79e3e9b5ede1c48f521d432cc62c51ac7d9f9b13b0eb428e"
DLLS = ["fido2.dll", "cbor.dll", "crypto-56.dll", "zlib1.dll"]
ROOT = Path(__file__).resolve().parent

def restore():
    with urlopen(URL, timeout=90) as response:
        data = response.read()
    if sha256(data).hexdigest() != SHA:
        raise SystemExit("Unexpected libfido2 archive. No files written.")
    out = ROOT / "native"
    out.mkdir(exist_ok=True)
    with ZipFile(BytesIO(data)) as archive:
        for name in DLLS:
            (out / name).write_bytes(archive.read("libfido2-1.17.0-win/Win64/Release/v143/dynamic/" + name))
    print("libfido2 1.17.0 x64 ready")

if __name__ == "__main__":
    restore()
