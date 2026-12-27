"""Render actual editor frames from the shipped EFK pack on headless Linux.

Requires Effekseer 1.80.8 Linux (self-contained), dotnet SDK 8+, xvfb-run and
a GL 3.3 implementation. Never launches the shared desktop or edits the SDK.
"""
import argparse
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
from tempfile import TemporaryDirectory
from zipfile import ZipFile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
STUDIO = ROOT/'Aftertides-Studio'
sys.path.insert(0, str(STUDIO))
from viewer.build import frame_count


def compile_helper(home, work):
    # Use the assemblies that ship with this version of the editor, including
    # its self-contained .NET runtime. Don't package any of these in the mod.
    compiler = None
    for entry in subprocess.check_output(['dotnet', '--list-sdks'], text=True).splitlines():
        version, path = entry.split(' [', 1)
        if int(version.split('.')[0]) >= 8:
            compiler = Path(path.rstrip(']'))/version/'Roslyn/bincore/csc.dll'
    if compiler is None:
        raise RuntimeError('Install .NET SDK 8 or later')
    for f in [*home.glob('*.dll'), *home.glob('*.so'), home/'resources', home/'tools']:
        (work/f.name).symlink_to(f)
    for ext in ['deps.json', 'runtimeconfig.json']:
        shutil.copyfile(home/('Effekseer.'+ext), work/('Render.'+ext))
    refs = [f'-r:{f.name}' for pattern in ('System*.dll','EffekseerCore*.dll','netstandard.dll','mscorlib.dll')
            for f in work.glob(pattern)]
    subprocess.run(['dotnet',compiler,'-nologo','-noconfig','-nostdlib+','-target:exe',
                    *refs,'-out:Render.dll',HERE/'Render.cs'], cwd=work, check=True)


def render(pack, editor, output, only):
    executable = Path(shutil.which(str(editor)) or editor).resolve()
    if not (executable.is_file() and executable.with_name('libViewer.so').is_file()):
        raise FileNotFoundError('Set EFFEKSEER or --editor to the 1.80.8 Linux executable')
    output = output.resolve()
    output.mkdir(parents=True, exist_ok=True)
    source = (STUDIO/'viewer/replay.js').read_text()
    block = source.split('const cameras={', 1)[1].split('};', 1)[0]
    cameras = {n:cam.split(',')[1:] for n,cam in re.findall(r'(\w+):\[([^\]]+)\]',block)}
    with TemporaryDirectory() as temp, ZipFile(pack) as z:
        work = Path(temp)
        compile_helper(executable.parent, work)
        assets = work/'assets'
        z.extractall(assets)
        entries = {f.stem:f for f in assets.glob('*.efkefc')}
        if not (set(only) <= entries.keys() <= cameras.keys() if only else cameras.keys() == entries.keys()):
            raise ValueError('Mismatch between the editable pack and gallery cameras')
        rows = []
        counts = {}
        for name in only or sorted(entries):
            f = entries[name]
            ticks = frame_count(f.read_bytes())
            counts[name] = ticks
            rows.append('\t'.join([str(f),str(output/name),str(ticks),*cameras[name]]))
        (work/'list.tsv').write_text('\n'.join(rows)+'\n')
        env = dict(os.environ, **{
            'LD_LIBRARY_PATH': str(work)+':'+os.environ.get('LD_LIBRARY_PATH',''),
            'ALSOFT_DRIVERS':'null', 'SDL_AUDIODRIVER':'dummy',
            'XDG_RUNTIME_DIR':str(work), 'LP_NUM_THREADS':'2',
        })
        subprocess.run(['xvfb-run','-a','-s','-screen 0 1000x600x24 -nolisten tcp',
                        'dotnet','Render.dll','list.tsv'], env=env, cwd=work, check=True)
        for name,ticks in counts.items():
            for i in range(ticks):
                if not (output/f'{name}.{i}.png').is_file():
                    raise FileNotFoundError(f'{name} frame {i}')
        print('OK', len(counts), 'projects', sum(counts.values()), 'frames')


if __name__ == '__main__':
    ap = argparse.ArgumentParser(description=__doc__)
    ap.add_argument('--editor',type=Path,default=os.environ.get('EFFEKSEER','Effekseer'))
    ap.add_argument('--pack',type=Path,default=ROOT/'Aftertides/Assets/Effekseer/Crest.efkpack')
    ap.add_argument('--output',type=Path,default=ROOT/'Output/Crest-editor')
    ap.add_argument('projects',nargs='*')
    opt = ap.parse_args()
    render(opt.pack, opt.editor, opt.output, opt.projects)
