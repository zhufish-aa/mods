"""Rebuild Impact's editable Model, Sprite and Ribbon layers in Effekseer 1.80.8."""
from pathlib import Path
import shutil, subprocess, sys
src=Path(__file__).resolve().parent
sys.path.insert(0,str(src.parent/'Undertow'))
import build
import blows

if __name__=='__main__':
    args=build.arguments()
    finish=None
    if args.mode!='bare':
        import finish
    build.flats.update(honey=(234,141,42),ivory=(255,244,188),stone=(153,84,45),
        red=(222,28,53),heat=(255,145,68),green=(35,192,152),chalk=(159,255,213),
        abyss=(32,94,224),surf=(49,201,254),night=(112,61,200),edge=(236,184,255))
    pack=build.compile_pack(args,'Impact',blows,finish,sync_models=True)
    if args.install:
        blows.export()
        subprocess.run(['node',str(src/'pack.cjs')],check=True)
        shutil.copyfile(pack,build.repo/'Aftertides/Assets/Effekseer/Impact.efkpack')
