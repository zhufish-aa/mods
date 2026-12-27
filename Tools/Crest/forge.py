"""Rebuild editable Effekseer 1.80.8 projects, including a bare movement pass.

Crest uses Undertow's 60 Hz model writer. The full pack and stage share the
same project names. A partial selection can be built but never installed.
"""
from concurrent.futures import ThreadPoolExecutor
import json
from xml.etree import ElementTree as ET
from pathlib import Path
import os, shutil, subprocess, sys

here = Path(__file__).resolve().parent
sys.path.insert(0, str(here.parent/'Undertow'))
import build
import Stage
import boards
import spray
import flock
from blows import contacts

if __name__ == '__main__':
    args = build.arguments()
    selection = os.getenv('PROJECTS')
    if selection and args.install:
        raise SystemExit('Partial projects are for review only')
    out = build.repo/'Output'/('Crest-' + args.mode + ('-study' if selection else ''))
    if out.exists(): shutil.rmtree(out)
    (out/'Model').mkdir(parents=True)
    Stage.root = out
    art = boards
    canvas = boards.Matte
    actions = {**spray.projects, **flock.projects, **contacts}
    if args.mode == 'bare':
        # Side-on untextured cutouts retain the actual contour of each
        # physical limb or implement. Never draw its opaque atlas rectangle.
        boards.cuts.update(json.loads(subprocess.check_output(['node', here/'import.cjs', '--shapes'])))
    else:
        import surfacing as art
        art.setup(out, args.mode)
        canvas = art.Paint
    if selection:
        actions = {key:actions[key] for key in selection.split(',')}
    def render(item):
        build.export(*item,args=args,canvas=canvas,art=art,out=out,sync_models=True,pad_tail=True)
        tree = ET.parse(out/(item[0]+'.efkproj'))
        labels = [node.findtext('Name') for node in tree.find('Root/Children')]
        if len(labels) != len(set(labels)):
            raise ValueError(f'Duplicate model or particle in {item[0]}: {labels}')
    # Effekseer CLI processes can race for the editor's user settings.
    # Keep the default serial. Separate build users can opt into two workers.
    with ThreadPoolExecutor(max_workers=int(os.getenv('EFK_JOBS', '1'))) as pool:
        list(pool.map(render,actions.items()))
    target = out.with_suffix('.efkpack')
    build.pack(out,target)
    if args.install:
        shutil.copyfile(target,build.repo/'Aftertides/Assets/Effekseer/Crest.efkpack')
        subprocess.run(['node',here/'import.cjs'],check=True)
