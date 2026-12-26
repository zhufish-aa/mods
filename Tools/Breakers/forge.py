"""Create the native 1.80.8 pack and the matching world-space contact data."""
from pathlib import Path
import sys, shutil, subprocess
src=Path(__file__).resolve().parent
sys.path[:0]=[str(src.parent/d) for d in ('Undertow','Rush')]
import build
import swings

if __name__=='__main__':
    args=build.arguments()
    finish=None
    if args.mode!='bare':
        import finish
    build.flats.update(iron=(93,83,89),heat=(248,85,20),wine=(206,18,65),
        blood=(255,85,91),dawn=(255,185,41),bone=(255,244,196),feather=(67,192,211),
        gale=(30,152,201),star=(196,115,255),night=(75,42,157),snow=(230,249,255))
    pack=build.compile_pack(args,'Breakers',swings,finish,sync_models=True,pad_tail=True)
    if args.install:
        swings.export()
        subprocess.run(['node',str(src/'import.cjs')],check=True)
        shutil.copyfile(pack,build.repo/'Aftertides/Assets/Effekseer/Breakers.efkpack')
