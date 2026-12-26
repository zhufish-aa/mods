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
    build.flats.update(silver=(203,218,255),wine=(165,41,75),pearl=(245,238,210),brass=(246,136,44),
        ion=(71,122,218),honey=(250,172,54),fire=(255,121,26),lagoon=(36,159,205))
    pack=build.compile_pack(args,'Swell',acts,paint,sync_models=True,pad_tail=True)
    if args.install:
        acts.export()
        subprocess.run(['node',str(here/'import.cjs')],check=True)
        shutil.copyfile(pack,build.repo/'Aftertides/Assets/Effekseer/Swell.efkpack')
