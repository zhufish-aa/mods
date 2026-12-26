"""Build the three passes with the same Effekseer exporter and tick origin."""
from pathlib import Path
import shutil
import subprocess
import sys

src=Path(__file__).resolve().parent
sys.path.insert(0,str(src.parent/'Undertow'))
import build
import kinetic

if __name__=='__main__':
    args=build.arguments()
    coating=None
    if args.mode!='bare':
        import coating
    build.flats.update(sky=(29,183,195),cloud=(175,233,234),core=(54,34,92),
        orchid=(186,97,254),wine=(190,39,71),pink=(255,175,156),fire=(215,56,18),
        lightning=(236,175,44),ivory=(255,255,214),steel=(44,108,200))
    package=build.compile_pack(args,'Jet',kinetic,coating,sync_models=True)
    if args.install:
        kinetic.export()
        subprocess.run(['node',str(src/'pack.cjs')],check=True)
        shutil.copyfile(package,build.repo/'Aftertides/Assets/Effekseer/Jet.efkpack')
