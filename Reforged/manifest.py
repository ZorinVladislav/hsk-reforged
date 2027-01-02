"""Rebuild the offline installer inventory from a committed tree or its GitHub ZIP."""
import gzip
import hashlib
from pathlib import Path
import subprocess
import sys
import tempfile
import zipfile

root = Path(__file__).resolve().parents[1]
output = root / 'Installer' / 'manifest.sha256.gz'


def build(archive):
    rows = {}
    prefix = '' if 'ModsConfig.xml' in archive.namelist() else archive.namelist()[0].split('/')[0] + '/'
    for member in archive.infolist():
        if member.is_dir() or not member.filename.startswith(prefix):
            continue
        name = member.filename[len(prefix):]
        # Ammo icons such as .50BMG_EMP.png are actual game textures.
        parts = name.split('/')
        if any(part.startswith('.') for part in parts[:-1]):
            continue
        if parts[-1].startswith('.') and not ('Textures' in parts and name.lower().endswith('.png')):
            continue
        if name == 'ModsConfig.xml':
            name = 'Config/ModsConfig.xml'
        elif not (name.startswith('Mods/') or name == 'Config/KeyPrefs.xml'
                  or (name.startswith('Config/Mod_') and name.endswith('.xml') and name.count('/') == 1)):
            continue
        if name.lower() in rows or any(c in name for c in '\r\n\t'):
            raise ValueError(name)
        rows[name.lower()] = hashlib.sha256(archive.read(member)).hexdigest() + '\t' + name + '\n'
    assert 'config/modsconfig.xml' in rows and any(key.startswith('mods/') for key in rows)
    data = ''.join(rows[key] for key in sorted(rows)).encode()
    output.parent.mkdir(exist_ok=True)
    with output.open('wb') as f, gzip.GzipFile(filename='', mode='wb', fileobj=f, mtime=0) as compressed:
        compressed.write(data)
    print(len(rows), 'files', output.stat().st_size, 'bytes')


if __name__ == '__main__':
    with tempfile.TemporaryDirectory() as tmp:
        if len(sys.argv) > 1:
            source = sys.argv[1]
        else:
            source = Path(tmp) / 'snapshot.zip'
            subprocess.run(['git', 'archive', '--format=zip', '-o', str(source), 'HEAD'], cwd=root, check=True)
        with zipfile.ZipFile(source) as archive:
            build(archive)
