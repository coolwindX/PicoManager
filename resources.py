"""Prepare and check PRI files for a Windows release."""
import json
import os
from pathlib import Path, PureWindowsPath
import shutil
import subprocess
import tempfile
from xml.etree import ElementTree as ET

from prepare import ROOT

ASSETS = ("Assets/key.png", "Assets/app.ico", "Assets/icon.png")
FRAMEWORK = {
    "Microsoft.WindowsAppSDK.WinUI": ("Microsoft.UI.Xaml.Controls.pri",
        "Microsoft.UI.Xaml/Assets/NoiseAsset_256x256_PNG.png", "Microsoft.UI.Xaml/Assets/map.html"),
    "Microsoft.WindowsAppSDK.Foundation": ("Microsoft.WindowsAppRuntime.pri",),
    "Microsoft.WindowsAppSDK.InteractiveExperiences": ("Microsoft.UI.pri",),
}

def sdk_files():
    restore = json.loads((ROOT / "Desktop/obj/project.assets.json").read_text(encoding="utf-8-sig"))
    for package, names in FRAMEWORK.items():
        matches = [v["path"] for k, v in restore["libraries"].items() if k.split("/")[0] == package]
        if len(matches) != 1:
            raise RuntimeError(f"Expected one resolved version of {package}")
        for name in names:
            candidates = (Path(folder) / matches[0] / "runtimes-framework/win-x64/native" / name
                          for folder in restore["packageFolders"])
            source = next((path for path in candidates if path.is_file()), None)
            if source is None:
                raise FileNotFoundError(name)
            yield name, source

def prepare_resources(folder: Path, env):
    # The staging root must contain only application assets, never an earlier PRI.
    with tempfile.TemporaryDirectory(dir=folder.parent) as tmp:
        work = Path(tmp)
        for name in ASSETS:
            target = work / "input" / name
            target.parent.mkdir(exist_ok=True, parents=True)
            shutil.copyfile(folder / name, target)
        shutil.copyfile(ROOT / "Desktop/cross-pri.xml", work / "picopriconfig.xml")
        command = [env["MAKEPRI_EXE"]]
        if os.name != "nt":
            command.insert(0, env.get("WINE64", "wine64"))
        def makepri(*args):
            run = subprocess.run(command + list(args), cwd=work, env=env, stdout=subprocess.PIPE, stderr=subprocess.STDOUT)
            if run.returncode:
                raise RuntimeError(run.stdout.decode("utf-16-le", errors="replace"))
        makepri("new", "/pr", "input", "/cf", "picopriconfig.xml", "/in", "PicoManager", "/of", "resources.pri", "/o")
        makepri("dump", "/if", "resources.pri", "/of", "dump.xml", "/dt", "detailed", "/o")
        resource_map = ET.parse(work / "dump.xml").find("./ResourceMap[@name='PicoManager']")
        if resource_map is None:
            raise RuntimeError("PicoManager resource map missing")
        indexed = {e.attrib["uri"]: PureWindowsPath(e.findtext("Candidate/Value")).as_posix()
                   for e in resource_map.iter("NamedResource")}
        if indexed != {"ms-resource://PicoManager/Files/" + name: name for name in ASSETS}:
            raise RuntimeError("Unexpected resource map: " + str(indexed))
        shutil.copyfile(work / "resources.pri", folder / "resources.pri")
        print("MakePri verified application map and all asset paths")
    for name, source in sdk_files():
        target = folder / name
        target.parent.mkdir(exist_ok=True, parents=True)
        shutil.copyfile(source, target)
        if target.suffix == ".pri" and not target.read_bytes().startswith(b"mrm_pri"):
            raise ValueError(f"Invalid PRI: {name}")
        print("SDK resource:", name)
