"""Compare weapon simulation on two unchanged tModLoader packages, using the
same inputs as the gallery. No recording mod replaces the VFX or sound calls.
Run on the Linux studio host with the SDK environment activated.
"""
import argparse
import json
import os
from pathlib import Path
import shutil
import subprocess
from tempfile import TemporaryDirectory

ROOT = Path(__file__).resolve().parents[3]
CREST = [2,4,11,12,18,20,24,36,44,52,60,72,76,82,84]
RANGED = [2,11,18,82]
CASES = dict(normal=list(range(1,85)), left=CREST, near=RANGED, far=RANGED,
             crowd=[n for n in CREST if n%4==0], swarm=[44,60,84],
             cancel=CREST, wall=[72], miss=CREST)


def exercise(work, args):
    tml = Path(os.environ['TMLRoot']).resolve()
    mod = work/'CloudStage'
    shutil.copytree(ROOT/'Aftertides-Studio/CloudStage', mod)
    save, traces = work/'build/save', work/'build/fx'
    for folder in [traces,*(save/k for k in ('Worlds','Players','Mods','EmptyWorkshop'))]:
        folder.mkdir(exist_ok=True, parents=True)
    (save/'Mods/enabled.json').write_text('["Aftertides","CloudStage"]')
    env = dict(os.environ, SDL_VIDEODRIVER='offscreen', FNA_PLATFORM_BACKEND='SDL2',
               FNA3D_FORCE_DRIVER='OpenGL', LP_NUM_THREADS='1', LIBGL_ALWAYS_SOFTWARE='1',
               LD_LIBRARY_PATH=str(tml/'Libraries/Native/Linux')+':'+os.environ.get('LD_LIBRARY_PATH',''),
               STUDIO_ROOT=str(work), STUDIO_ASSETS=str(ROOT/'Aftertides/Assets'), STUDIO_MODE='combat')
    executable = ['dotnet','tModLoader.dll','-server','-nosteam','-tmlsavedirectory',save,
                  '-steamworkshopfolder',save/'EmptyWorkshop','-modpath',save/'Mods']

    def run(*options):
        result = subprocess.run([*executable,*options],cwd=tml,env=env,
                                stdout=subprocess.PIPE,stderr=subprocess.STDOUT,text=True,timeout=600)
        if result.returncode or '-world' in options and 'STUDIO Finished' not in result.stdout:
            raise RuntimeError(result.stdout[-4000:])
        return [line for line in result.stdout.splitlines() if line.startswith('STUDIO Contact ')]

    # Keep both packages read-only. Only ever change the temporary link.
    link = save/'Mods/Aftertides.tmod'
    link.symlink_to(args.after.resolve(strict=True))
    run('-build',mod)

    def take(package,keys):
        link.unlink()
        link.symlink_to(package.resolve(strict=True))
        for ext in ('.wld','.twld'):
            world = 'Driftglass07'+ext
            shutil.copyfile(args.fixture/world,save/'Worlds'/world)
        for name in keys:
            (traces/(name+'.log')).unlink(missing_ok=True)
        events = run('-world',save/'Worlds/Driftglass07.wld','-noupnp','-noprompt',
                     '-ip','127.0.0.1','-port',str(args.port),'-maxplayers','1')
        stats = json.loads((work/'catalog.json').read_bytes())
        for item in stats:
            if item['id'] in CREST:
                item.pop('texture')
        logs = {k:(traces/(k+'.log')).read_text().splitlines() for k in keys}
        return stats,events,logs

    for case in args.cases:
        keys = ['w'+str(n) for n in CASES[case]]
        env.update(STUDIO_CASE='' if case=='normal' else case, STUDIO_SET=','.join(keys))
        prior,old_hits,a = take(args.before,keys)
        stats,hits,b = take(args.after,keys)
        if stats!=prior:
            raise ValueError(f'{case}: catalog changed outside the 15 texture paths')
        for key in keys:
            if not a[key] or len(a[key])!=len(b[key]):
                raise ValueError(f'{case} {key}: length mismatch')
            for i,(u,v) in enumerate(zip(a[key],b[key])):
                if u!=v:
                    raise ValueError(f'{case} {key} line {i+1}\nold {u}\nnew {v}')
        if hits!=old_hits:
            raise ValueError(f'{case}: damage event mismatch')
        ticks = sum(x.startswith('t=') for rows in a.values() for x in rows)
        print('PASS',case,len(keys),'weapons',ticks,'ticks',
              sum(map(len,a.values())),'state rows',len(hits),'Crest contacts',flush=True)


if __name__=='__main__':
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('before',type=Path)
    cli.add_argument('after',type=Path)
    cli.add_argument('--fixture',type=Path,default=Path('/workspace/.aftertides/fixture'))
    cli.add_argument('--port',type=int,default=17789)
    cli.add_argument('--cases',nargs='+',choices=list(CASES),default=['normal'])
    args = cli.parse_args()
    with TemporaryDirectory(prefix='Combat-') as tmp:
        exercise(Path(tmp).resolve(), args)
