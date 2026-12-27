"""Verify a standalone release with the official Effekseer 1.80.8 CLI.

The round trip must preserve the editable project and every byte of its
runtime chunk. Do not consult a project's source folder to find dependencies.
"""
from pathlib import Path
import argparse
import os
import re
import struct
import subprocess
from tempfile import TemporaryDirectory
from zipfile import ZipFile


def chunks(blob):
    if blob[:4] != b'EFKE':
        raise ValueError('Expected an editable .efkefc project')
    result = {}
    pos = 8
    while pos < len(blob):
        key, size = struct.unpack_from('<4sI', blob, pos)
        pos += 8
        result[key] = blob[pos:pos + size]
        pos += size
    if pos != len(blob) or not result[b'EDIT'] or not result[b'BIN_'].startswith(b'SKFE'):
        raise ValueError('Invalid project')
    return result


def verify(archive, editor):
    with TemporaryDirectory(prefix='Crest-') as temp, ZipFile(archive) as pack:
        root = Path(temp)
        files = set(pack.namelist())
        pack.extractall(root)
        projects = sorted(root.glob('*.efkefc'))
        if not projects:
            raise ValueError('No projects in the pack')
        used = set()
        for project in projects:
            source = project.read_bytes()
            parts = chunks(source)
            # Runtime asset paths in the INFO section are UTF-16LE.
            paths = parts[b'INFO'].decode('utf-16le', 'ignore')
            for path in re.findall(r'(?:Texture|Model|Material)/[^\0]+', paths):
                if path not in files:
                    raise FileNotFoundError(f'{project.name} references {path}')
                used.add(path)
            second = root/'Roundtrip.efkefc'
            runtime = root/'Roundtrip.efk'
            subprocess.run([editor, '-cui', '-in', project.name, '-o', second.name,
                            '-e', runtime.name, '-m', '1'], cwd=root, check=True, timeout=90)
            if chunks(second.read_bytes()) != parts or runtime.read_bytes() != parts[b'BIN_']:
                raise ValueError(f'Round trip changed {project.name}')
            second.unlink()
            runtime.unlink()
            print(project.name, 'OK', flush=True)
        missing = {n for n in files if n.endswith('.efkmodel')} - used
        if missing:
            raise ValueError(f'Unreferenced meshes: {sorted(missing)}')
        print(len(projects), 'projects,', len(used), 'referenced files,', len(files), 'entries')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('pack', type=Path, nargs='?',
                        default=Path(__file__).resolve().parents[2]/'Aftertides/Assets/Effekseer/Crest.efkpack')
    parser.add_argument('--editor', default=os.environ.get('EFFEKSEER', 'Effekseer'))
    args = parser.parse_args()
    verify(args.pack, args.editor)
