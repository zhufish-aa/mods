"""Build editable 1.80.8 projects, packed effects and contact samples."""
from pathlib import Path
import shutil, subprocess, sys
here=Path(__file__).resolve().parent
sys.path[:0]=[str(here.parent/d) for d in ('Undertow','Rush')]
import build
import acts

if __name__=='__main__':
    args=build.arguments()
    paint=None
    if args.mode!='bare':
        import paint
    build.flats.update(coal=(99,59,62),lava=(231,82,34),spark=(255,196,65),
        mist=(81,163,199),wind=(96,216,211),snow=(203,239,253),cobalt=(72,103,236),
        steel=(106,99,150),shade=(120,62,203),lilac=(210,151,239),
        moss=(30,123,75),acid=(165,224,51),tooth=(243,224,130))
    pack=build.compile_pack(args,'Tempest',acts,paint,sync_models=True,pad_tail=True)
    if args.install:
        acts.export()
        subprocess.run(['node',str(here/'import.cjs')],check=True)
        shutil.copyfile(pack,build.repo/'Aftertides/Assets/Effekseer/Tempest.efkpack')
