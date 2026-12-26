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
    build.flats.update(leaf=(25,143,99),lime=(199,255,158),volt=(210,194,255),coal=(88,30,34),
        fire=(252,121,20),spark=(255,232,144),smoke=(117,73,76),petal=(221,92,115),pollen=(255,195,170),tide=(35,168,203))
    pack=build.compile_pack(args,'Shoal',acts,paint,sync_models=True,pad_tail=True)
    if args.install:
        acts.export()
        subprocess.run(['node',str(here/'import.cjs')],check=True)
        shutil.copyfile(pack,build.repo/'Aftertides/Assets/Effekseer/Shoal.efkpack')
