"""Check active RimWorld 1.7 package IDs without launching the game."""
from collections import Counter
from pathlib import Path
import xml.etree.ElementTree as ET

import yaml

root = Path(__file__).resolve().parents[1]
config = ET.parse(root / "ModsConfig.xml")
version = config.findtext("version", "")
if not version.startswith("1.7."):
    raise SystemExit(f"Unexpected RimWorld version: {version}")

active = Counter((item.text or "").strip().lower()
                 for item in config.findall("activeMods/li"))
if not active or active["ludeon.rimworld"] != 1:
    raise SystemExit("Missing or duplicate RimWorld Core")

packages = Counter()
metadata = {}
for path in (root / "Mods").glob("*/*/*.xml"):
    if path.parent.name.lower() == "about" and path.name.lower() == "about.xml":
        tree = ET.ElementTree(ET.fromstring(path.read_text(encoding="utf-8-sig"))) if path.parent.parent.name.startswith("[custom] ") else ET.parse(path)
        package = tree.findtext("packageId", "").strip().lower()
        if package:
            packages[package] += 1
            metadata[package] = tree

game = {"ludeon.rimworld", "ludeon.rimworld.royalty", "ludeon.rimworld.ideology",
        "ludeon.rimworld.biotech", "ludeon.rimworld.anomaly", "ludeon.rimworld.odyssey"}
errors = [f"{key}: active={count}, installed={packages[key]}"
          for key, count in active.items()
          if count != 1 or (key not in game and packages[key] != 1)]
sources = yaml.safe_load((root / "sources.yaml").read_text(encoding="utf-8"))
required = {item["packageId"].lower() for mod in sources["mods"]
            if mod.get("activation") == "required"
            for item in mod.get("packages", [mod])}
optional = {item["packageId"].lower() for mod in sources["mods"]
            if mod.get("activation") == "optional"
            for item in mod.get("packages", [mod])}
checked = required | optional
disabled = {key.lower() for key in sources["disabled"]}
for mod in sources["mods"]:
    if mod.get("activation") not in ("required", "optional", "pending"):
        continue
    for item in mod.get("packages", [mod]):
        folder = root / item["path"]
        if not folder.name.startswith("[custom] "):
            errors.append(f"Missing [custom] prefix: {folder}")
        if mod["activation"] == "pending":
            disabled.add(item["packageId"].lower())
        else:
            about = folder / "About/About.xml"
            if not about.exists():
                errors.append(f"Missing bundled mod: {folder.name}")
            elif ET.fromstring(about.read_text(encoding="utf-8-sig")).findtext("packageId", "").lower() != item["packageId"].lower():
                errors.append(f"Unexpected package ID in {folder}")
for dll in ("[custom] LWM.DeepStorage/1.7/Assemblies/LWM.DeepStorage.dll",
            "[custom] Local-HSK-Russian-Supplement/Assemblies/LocalHskRussian.dll"):
    file = root / "Mods" / dll
    if not file.is_file() or file.read_bytes()[:2] != b"MZ":
        errors.append(f"Missing or invalid assembly: {dll}")
if "lwm.deepstorage" in active:
    storage = root / "Mods" / "[custom] LWM.DeepStorage"
    legacy_assemblies = {"0harmony.dll", "hugslib.dll", "lwm.deepstorage.dll"}
    for dll in (storage / "Assemblies").glob("*.dll"):
        if dll.name.lower() in legacy_assemblies:
            errors.append(f"Deep Storage bundles a duplicate assembly: {dll.name}")
    common_defs = {p.name.lower() for p in (storage / "Defs").glob("*.xml")}
    versioned_defs = {p.name.lower() for p in (storage / "1.7" / "Defs").glob("*.xml")}
    for name in sorted(common_defs & versioned_defs):
        errors.append(f"Deep Storage loads duplicate XML for 1.7: {name}")
order = {key: i for i, key in enumerate(active)}
for key in sorted(required - order.keys()):
    errors.append(f"Required mod missing: {key}")
for key in sorted(disabled & order.keys()):
    errors.append(f"Disabled mod active: {key}")

# Check both directions, including constraints declared by upstream mods.
for key in order.keys() & metadata.keys():
    for tag in ("modDependencies", "incompatibleWith", "loadAfter", "loadBefore",
                "forceLoadAfter", "forceLoadBefore"):
        query = tag + "/li" + ("/packageId" if tag == "modDependencies" else "")
        for node in metadata[key].findall(query):
            other = (node.text or "").strip().lower()
            if key not in checked and other not in checked and other not in disabled:
                continue
            if other not in order:
                if tag == "modDependencies":
                    errors.append(f"{key} requires {other}")
                continue
            if (tag == "incompatibleWith"
                    or (tag.endswith("Before") and order[key] >= order[other])
                    or (tag.endswith("After") and order[key] <= order[other])):
                errors.append(f"{key}: {tag} {other}")
if errors:
    raise SystemExit("\n".join(errors))
print(f"RimWorld {version}: {len(active)} active entries, {len(active.keys() - game)} mods")
