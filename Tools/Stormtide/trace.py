"""Collect the real positions and lifetimes at the renderer boundary.
Used only on a disposable, non-release tML copy, never the work tree.
"""
import sys
from pathlib import Path
source=Path(sys.argv[1]).resolve()
repo=Path(__file__).resolve().parents[2]
if source == (repo/'Aftertides').resolve() or not source.parent.name.startswith('trace.'):
    raise ValueError('Expected the temporary trace copy')
# Keep the player's gun on the same trace as the opponents. Prefix
# only the Harbour foley so "Snap" etc. cannot alias a boss sound.
import subprocess
subprocess.run([sys.executable,repo/'Tools/Harbour/capture.py',source],check=True)
gun=source/'Harbour/DeckArms.cs'
live=gun.read_text()
assert live.count('ParticleTrace.Sound(sound,volume)')==1
gun.write_text(live.replace('ParticleTrace.Sound(sound,volume)','ParticleTrace.Sound("Harbour/"+sound,volume)'))
folder=source/'Bosses/Stormtide'
for path in folder.glob('*.cs'):
    text=path.read_text()
    if path.name=='Stage.cs':
        assert 'Presents => !Main.dedServ' in text
        text=text.replace('Presents => !Main.dedServ','Presents => ParticleTrace.CanRun')
        begin=text.index('        if (Main.dedServ) return;')
        end=text.index('    }\n    internal static EffectInstance',begin)
        text=text[:begin]+'''        if (ParticleTrace.CanRun) ParticleTrace.Sound(file,gain);
'''+text[end:]
        text=text.replace(' || Main.dedServ) return;', ' || !ParticleTrace.CanRun) return;')
    if path.name=='Director.cs':
        text=text.replace('if (Main.dedServ || hit.Damage','if (!ParticleTrace.CanRun || hit.Damage')
    if 'EffectManager' in text or 'EffectInstance' in text:
        text='using EffectInstance = Aftertides.ParticleTrace;\nusing EffectManager = Aftertides.ParticleTrace;\n'+text
    path.write_text(text)
