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
    build.flats.update(forge=(199,72,21),sun=(255,210,90),reef=(21,123,122),mint=(172,255,205),
        deep=(24,93,159),surf=(90,197,229),spray=(191,236,245),fern=(32,145,91),citron=(213,239,105),
        violet=(113,73,213),quartz=(241,187,255))
    pack=build.compile_pack(args,'Breakwater',acts,paint,sync_models=True,pad_tail=True)
    if args.install:
        acts.export()
        subprocess.run(['node',str(here/'import.cjs')],check=True)
        shutil.copyfile(pack,build.repo/'Aftertides/Assets/Effekseer/Breakwater.efkpack')
