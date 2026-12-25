"""Pack unmodified runtime files, including straight RGBA PNGs, inside a tModLoader opaque asset."""
from pathlib import Path
from zipfile import ZipFile, ZipInfo, ZIP_DEFLATED
import argparse

def pack(folder, output):
    extensions = {'.efkefc', '.efkmodel', '.efkmat', '.efkmatd', '.efkcurve', '.png', '.dds', '.tga', '.efk'}
    files = sorted(p for p in folder.rglob('*') if p.is_file() and p.suffix.lower() in extensions
                   and 'Source' not in p.relative_to(folder).parts and not (p.suffix == '.efk' and p.with_suffix('.efkefc').exists()))
    if not any(p.suffix == '.efkefc' for p in files):
        raise ValueError('No compiled Effekseer projects')
    output.parent.mkdir(parents=True, exist_ok=True)
    with ZipFile(output, 'w') as z:
        for p in files:
            z.writestr(ZipInfo(p.relative_to(folder).as_posix()), p.read_bytes(), compress_type=ZIP_DEFLATED)
    print(output, len(files), output.stat().st_size)

if __name__ == '__main__':
    parser = argparse.ArgumentParser()
    parser.add_argument('folder', type=Path)
    parser.add_argument('name')
    parser.add_argument('--out', type=Path, default=Path(__file__).resolve().parents[2]/'Aftertides/Assets/Effekseer')
    args = parser.parse_args()
    pack(args.folder, args.out/(args.name+'.efkpack'))
