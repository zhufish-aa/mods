"""Create a local recording build. Leave the shipping mod and source tree alone."""
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile

root = Path(__file__).resolve().parent.parent
with tempfile.TemporaryDirectory(dir=root/'build') as stage:
    source = Path(stage)/'Aftertides'
    shutil.copytree(root.parent/'Aftertides', source,
                    ignore=shutil.ignore_patterns('bin','obj','.vs','compile_temp','__pycache__'))
    shutil.copyfile(root/'recorder/ParticleTrace.cs',source/'ParticleTrace.cs')
    for name in ('LavaFang.cs','WakeFlux.cs','Overture.cs','Undertow.cs','Surge.cs','Jet.cs','Impact.cs','Rush.cs','Breakers.cs','Tempest.cs','Flare.cs','Breakwater.cs','Shoal.cs','Swell.cs','SandGlass.cs','Crest.cs','OrganPipe.cs'):
        path = source/('VFX' if name=='OrganPipe.cs' else 'Items/Armory')/name
        code = path.read_text(encoding='utf-8-sig')
        hook = 'ArmoryLayer(ref ' if name in ('Flare.cs','Breakwater.cs','Shoal.cs','Swell.cs','SandGlass.cs') else 'EffectInstance '
        if hook not in code or (name!='SandGlass.cs' and 'EffectManager.Play(' not in code):
            raise RuntimeError(f'Check recording hooks after changes to {name}')
        if name=='LavaFang.cs':
            gate = 'if(!Main.dedServ)UpdateFangEffects(player);'
            if code.count(gate)!=1:
                raise RuntimeError('Check the LavaFang visual trigger')
            code = code.replace(gate,'if(ParticleTrace.CanRun)UpdateFangEffects(player);')
        # Redirect the graphics API in the effect controllers only.
        if name=='Crest.cs':
            code=code.replace("if (Main.dedServ) return;", 'ParticleTrace.Sound("Crest"+file,gain); if (Main.dedServ) return;')
        if name=='Breakers.cs':
            code=code.replace("if (Main.dedServ) return;", "ParticleTrace.Sound(file,gain); if (Main.dedServ) return;")
        path.write_text('using EffectInstance = Aftertides.ParticleTrace;\n'
                        'using EffectManager = Aftertides.ParticleTrace;\n'+code)
    subprocess.run([*sys.argv[1:],'-build',str(source)],check=True)
