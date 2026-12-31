"""Publish a Windows x64 ZIP from Windows or Linux. Signing is opt-in."""
import argparse
import base64
from hashlib import sha256
import os
import re
import json
from xml.etree import ElementTree as ET
from pathlib import Path
import shutil
import subprocess
import tempfile
from zipfile import ZipFile, ZIP_DEFLATED
from prepare import ROOT, restore
from resources import prepare_resources, sdk_files

APPS = ("PicoManager.exe", "PicoManager.dll", "PicoManager.Core.dll")

def sign(folder, tool):
    from cryptography.hazmat.primitives import hashes
    from cryptography.hazmat.primitives.serialization import Encoding, pkcs12

    env = {"PATH": "/usr/bin:/bin", "LANG": "C"}
    raw = base64.b64decode(os.environ["WINDOWS_CERT_BASE64"])
    password = os.environ["WINDOWS_CERT_PASSWORD"].encode()
    key, cert, chain = pkcs12.load_key_and_certificates(raw, password)
    if not key or not cert:
        raise ValueError("Invalid code signing identity")
    with tempfile.TemporaryDirectory(dir=folder.parent) as temp:
        temp = Path(temp)
        pfx = temp / "windows.pfx"
        ca = temp / "issuers.pem"
        pfx.write_bytes(raw)
        ca.write_bytes(b"".join(c.public_bytes(Encoding.PEM) for c in [cert, *(chain or [])]))
        fingerprint = "sha256:" + cert.fingerprint(hashes.SHA256()).hex()
        for name in APPS:
            signed = temp / name
            subprocess.run([tool, "sign", "-pkcs12", pfx, "-readpass", "/dev/stdin",
                            "-h", "sha256", "-in", folder / name, "-out", signed],
                           input=password + b"\n", capture_output=True, check=True, env=env)
            subprocess.run([tool, "verify", "-CAfile", ca, "-require-leaf-hash", fingerprint,
                            "-in", signed], capture_output=True, check=True, env=env)
            signed.replace(folder / name)
            print("Verified Authenticode", name)

def project_version():
    version = ET.parse(ROOT / "Desktop/Desktop.csproj").findtext("./PropertyGroup/Version", "")
    if not re.fullmatch(r"[0-9]+\.[0-9]+\.[0-9]+", version):
        raise ValueError("Expected a numeric major.minor.patch project version")
    return version

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("--sign", action="store_true", help="Require and verify Authenticode signatures")
    args = parser.parse_args()
    version = project_version()
    os.chdir(ROOT)
    os.umask(0o077)
    if args.sign:
        tool = shutil.which("osslsigncode")
        if not tool or not all(os.getenv(k) for k in ("WINDOWS_CERT_BASE64", "WINDOWS_CERT_PASSWORD", "WINDOWS_PUBLISHER")):
            raise SystemExit("Windows signing credentials or osslsigncode unavailable. Release stopped.")
    else:
        print("Building an unsigned Windows x64 ZIP.")
    env = {k: v for k, v in os.environ.items() if not k.startswith(("WINDOWS_", "ANDROID_", "RP2350_SIGNING_"))}
    restore()
    subprocess.run(["dotnet", "run", "--project", "Tests", "-c", "Release"], env=env, check=True)
    dist = ROOT / "dist"
    dist.mkdir(exist_ok=True)
    with tempfile.TemporaryDirectory(dir=dist) as temp:
        folder = Path(temp) / "PicoManager"
        subprocess.run(["dotnet", "publish", "Desktop", "-c", "Release", "-r", "win-x64",
                        "--self-contained", "true", "-p:DebugType=None", "-p:DebugSymbols=false",
                        "-p:AppxGeneratePriEnabled=false", "-warnaserror", "-o", folder], env=env, check=True)
        prepare_resources(folder, env)
        if args.sign:
            try:
                sign(folder, tool)
            except Exception:
                raise SystemExit("Signing or verification failed. Release stopped.") from None
        shutil.copytree(ROOT / "Notices", folder / "Notices")
        for name in ("LICENSE", "Diagnose.cmd"):
            shutil.copy(ROOT / name, folder)
        for name in ("README.md", "README.zh-CN.md"):
            doc = (ROOT / name).read_text(encoding="utf-8")
            (folder / name).write_text(doc.replace("Desktop/Assets/key.png", "Assets/key.png"), encoding="utf-8")
        suffix = "" if args.sign else "-unsigned"
        result = Path(temp) / f"PicoManager-{version}-win-x64{suffix}.zip"
        with ZipFile(result, "w", compression=ZIP_DEFLATED) as archive:
            for file in sorted(folder.rglob("*")):
                if file.is_file():
                    archive.write(file, file.relative_to(temp))
        with ZipFile(result) as archive:
            if archive.testzip() or not archive.read("PicoManager/resources.pri").startswith(b"mrm_pri"):
                raise RuntimeError("Release archive failed integrity check")
            libraries = json.loads(archive.read("PicoManager/PicoManager.deps.json"))["libraries"]
            if f"PicoManager/{version}" not in libraries:
                raise RuntimeError("Published app version mismatch")
            for name in (*APPS, "fido2.dll", "cbor.dll", "crypto-56.dll", "zlib1.dll"):
                if archive.getinfo("PicoManager/" + name).file_size == 0:
                    raise RuntimeError(f"Empty release binary: {name}")
            if any(n.lower().endswith((".pfx", ".p12", ".pem", ".key", ".snk", ".keystore", ".jks", ".env"))
                   for n in archive.namelist()):
                raise RuntimeError("Unexpected signing material in release archive")
            for name, source in sdk_files():
                if archive.read("PicoManager/" + name) != source.read_bytes():
                    raise RuntimeError(f"Packaged SDK asset mismatch: {name}")
        digest = sha256(result.read_bytes()).hexdigest()
        result.replace(dist / result.name)
        (dist / (result.name + ".sha256")).write_text(f"{digest}  {result.name}\n", encoding="ascii")
        print(dist / result.name, digest)

if __name__ == "__main__":
    main()
