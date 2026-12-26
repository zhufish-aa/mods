"""Use the shared Effekseer exporter and the Surge motion and shading passes."""
from pathlib import Path
import shutil
import subprocess
import sys

src=Path(__file__).resolve().parent
sys.path.insert(0,str(src.parent/'Undertow'))
import build
import actions

if __name__=='__main__':
    args=build.arguments()
    finish=None
    if args.mode!='bare':
        import finish
    build.flats.update(jade=(25,187,140),mint=(191,255,185),steel=(139,155,255),
        frost=(123,222,255),ruby=(218,41,58),ash=(79,36,47),silver=(236,248,255))
    package=build.compile_pack(args,'Surge',actions,finish,sync_models=True)
    if args.install:
        actions.write_tracks()
        subprocess.run(['node',str(src/'pack.cjs')],check=True)
        shutil.copyfile(package,build.repo/'Aftertides/Assets/Effekseer/Surge.efkpack')
