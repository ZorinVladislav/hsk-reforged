"""Install pinned external mods locally, without overwriting existing folders."""
import hashlib
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
import urllib.request
import xml.etree.ElementTree as ET
import zipfile

import yaml

root = Path(__file__).resolve().parents[1]


def install(mod):
    dest = root / mod["path"]
    if dest.parent != root / "Mods" or not dest.name.startswith("[custom] "):
        raise ValueError(f"Invalid folder: {dest}")
    if dest.is_symlink():
        raise ValueError(f"Refusing symlink: {dest}")
    marker = ".reforged-sha256"
    if dest.exists():
        if (dest / marker).is_file() and (dest / marker).read_text().strip() == mod["sha256"]:
            return
        raise FileExistsError(f"Back up and move existing folder first: {dest}")

    repo = mod["repository"]
    if mod["method"] == "release":
        url = f"https://github.com/{repo}/releases/download/{mod['tag']}/{mod['asset']}"
    else:
        url = f"https://codeload.github.com/{repo}/zip/{mod['commit']}"
    print(f"Downloading {repo}", flush=True)
    with tempfile.TemporaryDirectory(dir=root / "Mods") as tmp:
        archive = Path(tmp) / "download.zip"
        with urllib.request.urlopen(url, timeout=120) as response, archive.open("wb") as target:
            shutil.copyfileobj(response, target)
        if hashlib.sha256(archive.read_bytes()).hexdigest() != mod["sha256"]:
            raise ValueError(f"SHA256 mismatch: {repo}")
        stage = Path(tmp) / "unpacked"
        with zipfile.ZipFile(archive) as z:
            z.extractall(stage)
        top, = stage.iterdir()
        folder = top / mod.get("source", "")
        if not folder.resolve().is_relative_to(stage.resolve()):
            raise ValueError("Invalid archive path")
        about = ET.fromstring((folder / "About/About.xml").read_text(encoding="utf-8-sig"))
        if about.findtext("packageId", "").lower() != mod["packageId"].lower():
            raise ValueError(f"Unexpected package ID: {repo}")
        if mod.get("source") and (top / "LICENSE").is_file() and not (folder / "LICENSE").exists():
            shutil.copy2(top / "LICENSE", folder)
        (folder / marker).write_text(mod["sha256"] + "\n")
        folder.rename(dest)


if __name__ == "__main__":
    for entry in yaml.safe_load((root / "sources.yaml").read_text(encoding="utf-8"))["mods"]:
        if entry["method"] in ("download", "release") and entry["activation"] == "required":
            install(entry)
    subprocess.run([sys.executable, str(root / "Reforged/validate.py")], check=True)
