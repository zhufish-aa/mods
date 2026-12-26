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
    for name in ('LavaFang.cs','WakeFlux.cs'):
        path = source/'Items/Armory'/name
        code = path.read_text(encoding='utf-8-sig')
        if 'EffectInstance ' not in code or 'EffectManager.Play(' not in code:
            raise RuntimeError(f'Check recording hooks after changes to {name}')
        if name=='WakeFlux.cs':
            # On the return tick sin(float.Pi) is slightly negative. The
            # fractional exponent would emit a non-finite Flurry coordinate.
            code = code.replace('Pow(Sin(PI * u), 0.91f)', 'Pow(Max(0f, Sin(PI * u)), 0.91f)')
        if name=='LavaFang.cs':
            gate = 'if(!Main.dedServ)UpdateFangEffects(player);'
            if code.count(gate)!=1:
                raise RuntimeError('Check the LavaFang visual trigger')
            code = code.replace(gate,'if(ParticleTrace.CanRun)UpdateFangEffects(player);')
        # Redirect the graphics API in just these two compilation units.
        path.write_text('using EffectInstance = Aftertides.ParticleTrace;\n'
                        'using EffectManager = Aftertides.ParticleTrace;\n'+code)
    subprocess.run([*sys.argv[1:],'-build',str(source)],check=True)
