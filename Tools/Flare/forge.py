"""Build editable 1.80.8 projects, packed effects and contact samples."""
from pathlib import Path
import shutil, subprocess, sys
here=Path(__file__).resolve().parent
sys.path[:0]=[str(here.parent/d) for d in ('Undertow','Rush','.')]
import build
import acts

if __name__=='__main__':
    args=build.arguments()
    paint=None
    if args.mode!='bare':
        import paint
    build.flats.update(ink=(38,73,145),glass=(104,194,225),pearl=(201,242,247),
        soot=(91,57,48),brass=(230,128,31),fire=(255,197,77),amber=(251,170,64),
        light=(255,235,181),night=(41,41,129),arc=(89,163,244),spark=(202,240,255),
        jade=(44,161,123),leaf=(149,238,167),china=(239,220,137))
    pack=build.compile_pack(args,'Flare',acts,paint,sync_models=True,pad_tail=True)
    if args.install:
        acts.export()
        subprocess.run(['node',str(here/'import.cjs')],check=True)
        shutil.copyfile(pack,build.repo/'Aftertides/Assets/Effekseer/Flare.efkpack')
