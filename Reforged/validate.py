"""Check active RimWorld 1.7 package IDs without launching the game."""
from collections import Counter
from pathlib import Path
import xml.etree.ElementTree as ET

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
for path in (root / "Mods").glob("*/*/*.xml"):
    if path.parent.name.lower() == "about" and path.name.lower() == "about.xml":
        package = ET.parse(path).findtext("packageId", "").strip().lower()
        if package:
            packages[package] += 1

game = {"ludeon.rimworld", "ludeon.rimworld.royalty", "ludeon.rimworld.ideology",
        "ludeon.rimworld.biotech", "ludeon.rimworld.anomaly", "ludeon.rimworld.odyssey"}
errors = [f"{key}: active={count}, installed={packages[key]}"
          for key, count in active.items()
          if count != 1 or (key not in game and packages[key] != 1)]
if errors:
    raise SystemExit("\n".join(errors))
print(f"RimWorld {version}: {len(active)} active entries, {len(active.keys() - game)} mods")
