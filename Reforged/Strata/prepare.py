"""Build the Strata pair from the pinned Steam Workshop archive."""
import argparse
import hashlib
import json
import os
from pathlib import Path, PurePosixPath
from tempfile import NamedTemporaryFile
from xml.etree import ElementTree as ET
from zipfile import ZIP_DEFLATED, ZipFile

HERE = Path(__file__).resolve().parent
SOURCE_SHA256 = "ce2b6cdd95463c943ad379f8af9fc348b7c618927980786757c978db27593a48"
WORKSHOP_FOLDER = PurePosixPath("294100_3762844292")
STRATA = "Strata"
COMPATIBILITY = "HSK Reforged - Strata Compatibility"
RUSSIAN = "Languages/Russian/"


def translate(source, changes):
    parser = ET.XMLParser(target=ET.TreeBuilder(insert_comments=True))
    root = ET.fromstring(source, parser=parser) if source else ET.Element("LanguageData")
    for key, value in changes.items():
        field = root.find(key)
        if value is None:
            if field is not None:
                root.remove(field)
            continue
        if field is None:
            field = ET.SubElement(root, key)
        field.text = value
    ET.indent(root, space="  ")
    return ET.tostring(root, encoding="utf-8", xml_declaration=True) + b"\n"


def build(workshop_zip, output):
    if output.exists():
        raise ValueError(f"Output already exists: {output}")
    with workshop_zip.open("rb") as source:
        if hashlib.file_digest(source, "sha256").hexdigest() != SOURCE_SHA256:
            raise ValueError("This translation and balance patch targets the pinned Strata 5.1.1 Workshop archive.")
        source.seek(0)
        translations = json.loads((HERE / "translations.json").read_text(encoding="utf-8"))
        with NamedTemporaryFile(dir=output.parent, delete=False) as temp:
            temporary_path = Path(temp.name)
        try:
            with ZipFile(source) as upstream, ZipFile(temporary_path, "w", ZIP_DEFLATED) as result:
                for entry in upstream.infolist():
                    name = PurePosixPath(entry.filename)
                    if entry.is_dir() or not name.is_relative_to(WORKSHOP_FOLDER):
                        continue
                    relative = name.relative_to(WORKSHOP_FOLDER).as_posix()
                    if relative == "About/PublishedFileId.txt":
                        continue
                    contents = upstream.read(entry)
                    change = translations.pop(relative.removeprefix(RUSSIAN), None) if relative.startswith(RUSSIAN) else None
                    if change:
                        contents = translate(contents, change)
                    result.writestr(f"{STRATA}/{relative}", contents)

                for name, change in sorted(translations.items()):
                    result.writestr(f"{STRATA}/{RUSSIAN}{name}", translate(None, change))
                result.write(HERE / "Strata-LICENSE.txt", f"{STRATA}/LICENSE")
                compatibility = HERE / "Compatibility"
                for file in sorted(compatibility.rglob("*.xml")):
                    name = file.relative_to(compatibility).as_posix()
                    result.write(file, f"{COMPATIBILITY}/{name}")

            os.link(temporary_path, output)
        finally:
            temporary_path.unlink(missing_ok=True)


if __name__ == "__main__":
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument("workshop_zip", type=Path)
    cli.add_argument("output", type=Path, help="Path to a new ZIP archive")
    args = cli.parse_args()
    try:
        build(args.workshop_zip, args.output)
    except (OSError, ValueError) as error:
        cli.exit(1, f"{error}\n")
