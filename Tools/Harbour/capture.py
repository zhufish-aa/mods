"""Inject harmless effect logging into a disposable tModLoader build only."""
import sys
from pathlib import Path

base = Path(__file__).resolve().parents[2]
source = Path(sys.argv[1]).resolve()
if source == (base/"Aftertides").resolve() or not (source/"Harbour").is_dir():
    raise RuntimeError("Use an isolated copy of the mod sources.")
trace = (base/"Aftertides-Studio/recorder/ParticleTrace.cs").read_text()
hooks = {
    'Entity parent;': 'Entity parent; Vector2 delta;',
    'internal ParticleTrace AttachToNPC(NPC n) => Attach(n);':
    '''internal ParticleTrace AttachToNPC(NPC n,Vector2 offset=default) {
        delta=offset; return Attach(n).SetPosition(n.Center+delta); }''',
    'item.SetPosition(item.parent.Center);':'item.SetPosition(item.parent.Center+item.delta);',
    'ParticleTrace AttachToProjectile(Projectile p) => Attach(p);':
    '''ParticleTrace AttachToProjectile(Projectile p,Vector2 offset=default,bool followRotation=false)
        => followRotation ? Attach(p).SetRotation(p.rotation) : Attach(p);'''
}
for old,new in hooks.items():
    if trace.count(old)!=1:
        raise RuntimeError('Review the attachment trace')
    trace=trace.replace(old,new)
(source/"ParticleTrace.cs").write_text(trace)

for name in ("DeckArms","Ordnance","Gunnery","SeaWarden","StrikeLane"):
    path=source/"Harbour"/(name+".cs")
    text=path.read_text()
    if name=="DeckArms":
        text=text.replace("if (!Main.dedServ)\n            SoundEngine.PlaySound",
            "if (ParticleTrace.CanRun) ParticleTrace.Sound(sound,volume);\n        else if (!Main.dedServ)\n            SoundEngine.PlaySound")
        text=text.replace("&& !Main.dedServ) {", "&& ParticleTrace.CanRun) {")
        text=text.replace("if (!Main.dedServ) {","if (ParticleTrace.CanRun) {")
        if text.count("ParticleTrace.CanRun")!=3:
            raise RuntimeError("Check the muzzle trigger")
    elif name=="StrikeLane":
        text=text.replace("Age<0 || Main.dedServ","Age<0 || !ParticleTrace.CanRun")
        if text.count("ParticleTrace.CanRun")!=1:
            raise RuntimeError("Check the fixed lane trigger")
    elif name=="SeaWarden":
        text=text.replace("Main.dedServ || hit.Damage <= 0","!ParticleTrace.CanRun || hit.Damage <= 0")
        if text.count("ParticleTrace.CanRun")!=1:
            raise RuntimeError("Check the NPC response")
    elif name=="Gunnery":
        text=text.replace("if (Main.dedServ || !EffectManager.CanRun", "if (!EffectManager.CanRun")
        text=text.replace("if (Main.dedServ) return;\n        if (Play(", "if (!ParticleTrace.CanRun) return;\n        if (Play(")
        text=text.replace("p.ai[2] >= 0 && !Main.dedServ", "p.ai[2] >= 0 && ParticleTrace.CanRun")
        text=text.replace("timeLeft <= 0 || Main.dedServ", "timeLeft <= 0 || !ParticleTrace.CanRun")
        if text.count("ParticleTrace.CanRun")!=3:
            raise RuntimeError("Check the enemy effects")
    else:
        text=text.replace("if (Main.dedServ) return;", "if (!ParticleTrace.CanRun) return;")
        if text.count("ParticleTrace.CanRun")!=2:
            raise RuntimeError("Check the round and impact triggers")
    path.write_text('using EffectInstance = Aftertides.ParticleTrace;\nusing EffectManager = Aftertides.ParticleTrace;\n'+text)

# Dispatch the same successful opener's private response on the virtual
# client when an actual server-validated lock or parcel is opened.
world = source/"Harbour/HarbourWorld.cs"
send = world.read_text()
needle = 'if (Main.netMode == NetmodeID.SinglePlayer) { Feedback(p, key, data); return; }'
if send.count(needle)!=1:
    raise RuntimeError("Check opening response")
world.write_text(send.replace(needle,'if (key==2 && ParticleTrace.CanRun) { Feedback(p,key,data); return; }\n        '+needle))
