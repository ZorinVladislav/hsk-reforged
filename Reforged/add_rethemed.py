"""Build an installer overlay from the pinned UI Rethemed archives."""
import argparse
import gzip
from hashlib import sha256
import json
from pathlib import Path, PurePosixPath
import re
from tempfile import NamedTemporaryFile
from xml.etree import ElementTree as ET
from zipfile import ZIP_DEFLATED, ZipFile


CONFIG = 'ModsConfig.xml'
MANIFEST = 'Installer/manifest.sha256.gz'
PROFILE_KEY = 'Config/ModsConfig.xml'
PLANTS = 'lazyfridaystudio.uirethemed.plants'
NICE_PLANTS = 'andromeda.niceplantsmenu'


def read_module(entry, directory):
    path = directory / entry['asset']
    if sha256(path.read_bytes()).hexdigest() != entry['sha256']:
        raise ValueError(f'Контрольная сумма архива отличается: {path.name}')
    with ZipFile(path) as source:
        files = {}
        roots = set()
        for item in source.infolist():
            if item.is_dir():
                continue
            name = PurePosixPath(item.filename)
            if (len(name.parts) < 2 or name.is_absolute() or '..' in name.parts
                    or any(char in item.filename for char in '\\\r\n\t:')):
                raise ValueError(f'Некорректный путь в {path.name}: {item.filename}')
            roots.add(name.parts[0])
            dest = '/'.join(name.parts[1:])
            if dest.lower() in files:
                raise ValueError(f'Повторяющийся путь в {path.name}: {dest}')
            files[dest.lower()] = (dest, source.read(item))
    about = ET.fromstring(files['about/about.xml'][1])
    folders = ET.fromstring(files['loadfolders.xml'][1])
    if (len(roots) != 1 or about.findtext('packageId').lower() != entry['packageId']
            or '1.7' not in [node.text for node in about.findall('supportedVersions/li')]
            or not any(name.startswith('versions/1.7/assemblies/') and name.endswith('.dll')
                       for name in files)):
        raise ValueError(f'Неожиданная структура мода: {path.name}')
    for node in folders.findall('v1.7/li'):
        prefix = node.text.strip().lower().rstrip('/') + '/'
        if not any(name.startswith(prefix) for name in files):
            raise ValueError(f'Не найдена папка загрузки {node.text}: {path.name}')
    original = {f"{entry['path']}/{name}": data for name, data in files.values()}
    return about, original


def build(base, archives, output):
    registry = json.loads(Path(__file__).with_name('ui-rethemed.json').read_text(encoding='utf-8'))
    manifest = dict(line.split('\t', 1)[::-1] for line in
                    gzip.decompress((base / MANIFEST).read_bytes()).decode().splitlines())
    profile = (base / CONFIG).read_bytes()
    if sha256(profile).hexdigest() != manifest.get(PROFILE_KEY):
        raise ValueError('ModsConfig.xml не совпадает с манифестом базовой сборки')
    active = [node.text.strip().lower() for node in ET.fromstring(profile).findall('activeMods/li')]
    if len(set(active)) != len(active):
        raise ValueError('В базовом профиле есть повторяющиеся packageId')
    region = re.search(rb'<activeMods>(.*?)</activeMods>', profile, flags=re.DOTALL)
    existing = set(active)
    registered = {entry['packageId'] for entry in registry}
    if existing & registered:
        raise ValueError('Используйте распакованный базовый архив без дополнения UI Rethemed')
    if 'lazyfridaystudio.uirethemed.core' not in existing:
        raise ValueError('В базовом профиле не включён UI Rethemed Core')

    added = []
    load_after = set()
    skipped = {}
    files = {}
    for entry in registry:
        package = entry['packageId']
        about, module = read_module(entry, archives)
        required = {n.text.lower() for n in about.findall('modDependencies/li/packageId')}
        conflicts = {n.text.lower() for n in about.findall('incompatibleWith/li')}
        if package == PLANTS:
            conflicts.discard(NICE_PLANTS)
        unmet = (required - existing) | (conflicts & existing)
        if unmet:
            skipped[package] = sorted(unmet)
        else:
            load_after.update(n.text.lower() for n in about.findall('loadAfter/li'))
            load_after.update(required)
            added.append(package)
            existing.add(package)
        files.update(module)

    lines = region.group(1).splitlines(keepends=True)
    by_line = re.compile(rb'^[ \t]*<li>([^<]+)</li>[ \t]*\r?\n?$')
    insert_at = None
    for i, line in enumerate(lines):
        match = by_line.fullmatch(line)
        if match:
            package = match.group(1).decode().lower()
            if package in load_after or package.startswith('lazyfridaystudio.uirethemed.'):
                insert_at = i + 1
    if insert_at is None:
        raise ValueError('Не найдена секция UI Rethemed в ModsConfig.xml')
    newline = b'\r\n' if b'\r\n' in profile else b'\n'
    lines[insert_at:insert_at] = [f'    <li>{package}</li>'.encode() + newline for package in added]
    if PLANTS in added:
        lines = [line for line in lines if not ((match := by_line.fullmatch(line))
                 and match.group(1).decode().lower() == NICE_PLANTS)]
    profile = profile[:region.start(1)] + b''.join(lines) + profile[region.end(1):]
    actual = [n.text.strip().lower() for n in ET.fromstring(profile).findall('activeMods/li')]
    expected = [n for n in active if n != NICE_PLANTS or PLANTS not in added]
    if set(actual) != set(expected + added) or [n for n in actual if n not in added] != expected:
        raise ValueError('Не удалось сохранить порядок базового профиля')

    occupied = {name.lower() for name in manifest}
    if occupied.intersection(name.lower() for name in files):
        raise ValueError('В базовой сборке уже есть файлы дополнения')
    manifest.update({name: sha256(data).hexdigest() for name, data in files.items()})
    manifest[PROFILE_KEY] = sha256(profile).hexdigest()
    files[CONFIG] = profile
    files[MANIFEST] = gzip.compress(''.join(f'{manifest[name]}\t{name}\n'
                                           for name in sorted(manifest, key=str.lower)).encode(), mtime=0)
    with NamedTemporaryFile(dir=output.parent, delete=False) as handle:
        temporary = Path(handle.name)
    try:
        with ZipFile(temporary, 'w', compression=ZIP_DEFLATED) as overlay:
            for name, data in sorted(files.items()):
                overlay.writestr(name, data)
        temporary.replace(output)
    finally:
        temporary.unlink(missing_ok=True)
    return added, skipped


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('archives', type=Path, help='Directory with the ten original ZIP files')
    parser.add_argument('output', type=Path, help='Output overlay ZIP')
    parser.add_argument('--base', type=Path, default=Path(__file__).resolve().parents[1],
                        help='Unpacked HSK Reforged root')
    args = parser.parse_args()
    added, skipped = build(args.base, args.archives, args.output)
    print('Включены:', ', '.join(added))
    for package, reasons in skipped.items():
        print(f'Установлен без включения {package}: {", ".join(reasons)}')
    print(args.output)


if __name__ == '__main__':
    main()
