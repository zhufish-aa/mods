"""Effekseer 1.80.8 project compiler. Geometry and hits share game tick zero."""
from pathlib import Path
import shutil, sys, subprocess
src=Path(__file__).resolve().parent
sys.path.insert(0,str(src.parent/'Undertow'))
import build
import rush

if __name__=='__main__':
    args=build.arguments()
    surface=None
    if args.mode!='bare':
        import surface
    build.flats.update(scarlet=(217,20,53),silk=(255,208,171),copper=(218,76,20),
        sun=(255,208,41),jade=(13,149,106),sea=(88,234,177),ash=(104,76,87),
        iris=(135,66,238),bolt=(212,182,255),ice=(85,218,255),cold=(25,119,203),
        metal=(183,207,229),white=(255,250,239))
    pack=build.compile_pack(args,'Rush',rush,surface,sync_models=True,pad_tail=True)
    if args.install:
        rush.export()
        subprocess.run(['node',str(src/'import.cjs')],check=True)
        shutil.copyfile(pack,build.repo/'Aftertides/Assets/Effekseer/Rush.efkpack')
