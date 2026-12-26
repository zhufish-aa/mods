"""Per-node opacity keys for overlapping attacks, authored in 60 Hz model time.

Run on the new build directory once, before packing. For the original legacy
packs the command below also supports a frozen input revision. No camera,
texture, frame count, collision, animation positions or blend modes change.
"""
from pathlib import Path
import struct
from math import hypot

# Each line controls a specific visual element. A list is an envelope of
# (frame, transmission) keys. It multiplies the artist's existing envelope.
models = {}

def key(projects, layers, gain):
    for project in projects.split():
        for layer in layers.split():
            name = project + '_' + layer if project != '.' else layer
            if name in models:
                raise ValueError(name)
            models[name] = gain

# Early weapons. The crystal impact has six faces behind a star. Let the
# faces turn, but clear the star almost immediately after the first flash.
key('.', 'GeodeStar', [(0,.40),(2,.17),(5,.04),(7,0)])
key('.', 'GeodeGlow', [(0,.84),(4,.56),(10,.24)])
key('.', 'GeodeFace', [(0,.87),(5,.8),(13,.41)])
key('.', 'WispGlow', .68)
key('.', 'WispStar', .78)
key('.', 'CopperLight', [(0,.56),(4,.77),(7,.42),(11,.15)])
key('.', 'CopperPlane', [(0,.68),(5,.84),(7,.72),(12,.39)])
key('.', 'ClinkLight ClinkChip', [(0,.83),(3,.6),(7,.15)])
key('.', 'MalletSoft', .69)
key('.', 'ShaleSoft ShaleEdge', [(0,.88),(3,.69),(7,.31)])
key('.', 'ThreadSoft', .55)
key('.', 'LaceSoft LaceEdge', [(0,.87),(3,.49),(10,.27)])
key('.', 'BrambleSoft', .66)
key('.', 'RosetteSoft', [(0,.73),(5,.44),(10,.2)])
key('.', 'RimeSoft', .53)
key('.', 'FrostchipSoft', .56)
key('.', 'FullHeat', [(0,.58),(3,.82),(6,.54),(12,.24)])
key('.', 'GoldThreads Embers', .61)

# Overture. Keep the actual gears and the intersections of the two cuts.
key('Escapement','ClutchHeat RimHeat',.59)
key('Swarf','Release',.47)
key('CloudGate','Sparks',.68)
key('Tilebreak','Release',.63)
key('Cadenza Downbeat','Vibrato',.56)
key('Cadenza Downbeat','Overtones',.72)
key('Aftertone','Release',[(0,.84),(4,.43),(9,.15)])
key('MeridianWake','SiderealDrift',.45)
key('MeridianWake','Parallax',.78)

# Detached slashes have to give way to their pressure wave. Highlights
# at the leading edge keep their own opacity, even during overlap.
key('Jade Flourish Gale Whirl','Dust',.52)
key('Jade Flourish','CutLight',.71)
key('Moonbreak','Striation Heavy',[(0,.83),(5,.92),(10,.62),(16,.32)])
key('Moonbreak','Dust RimLight',.58)
key('Meteor','Vapour Dust',[(0,.68),(8,.58),(16,.35),(26,.18)])
key('Meteor','Scatter Glitter',.55)
key('Firecast','Light',.66)
key('Gravity','Nebula Veil',.62)
key('Collapse','Halo Plasma',.65)
key('Jab Overload Uppercut','Voltage',.73)
key('Jab Overload Uppercut','Halo Radiance',.48)
key('Spark','Flash Light',[(0,.83),(2,.64),(6,.24)])
key('Forgefall Fault','HotAir',.63)
key('Crush','Flash Light',.72)
key('Knockout Hook Drive','HotAir Wake',.56)
key('Smash','Flint Spray',.54)
key('Judgment','HotAir Spirit',[(0,.8),(4,.77),(9,.5),(14,.29)])
key('Sever','Light Spray',.64)
key('Unsheathe Backcut Sundering PyreCut','Steel Slip',.71)
key('Unsheathe Backcut Sundering PyreCut','Incandescence Diffusion',.59)
key('Bloodsteel','Light Snap',[(0,.86),(2,.63),(6,.21)])
key('Fulmination','Corona Mist',.54)
key('Discharge','Diffusion',.71)
key('ArcBurn','Light',.68)
key('Detonation','Soot Spray',.54)
key('Spall','Light',.68)
key('Daystar Sunsurge Sunfall','Slip Steel',.69)
key('Daystar Sunsurge Sunfall','Ridges Incandescence',.55)
key('Rayburst','Light Snap',.6)
key('Caldera Dragcut Stoke','Incandescence Ridges',.58)
key('Caldera','Steel Slip',[(0,.79),(9,.88),(12,.62),(15,.27)])
key('Landslide','Vapour Shreds',.6)
key('Maelstrom','Vapour Flecks',.57)
key('Maelstrom','Underside',.72)
key('Gust','Flash Light',.65)

# Separate the almost simultaneous white ridge and blue veil. The actual
# tip remains fully visible right up to and through the last contact.
key('Drawtide Moonfall','HotLip Underside',[(0,.82),(6,.84),(10,.51),(14,.28)])
key('Drawtide Moonfall Rift Verdict','Shreds SprayLight',.43)
key('Rift Verdict','Underside Undercurrent',.52)
key('Verdict','HotLip Breakers',[(0,.8),(3,.74),(6,.48),(10,.31)])
key('Warhead','Vapour Shreds',.61)
key('Wildfire','Vapour Flecks SprayLight',[(0,.73),(3,.61),(7,.32)])
key('Wildfire','Light',.74)
key('Helios','HotLip Underside Undercurrent',[(0,.89),(4,.88),(6,.67),(10,.37),(16,.19)])
key('Helios','Shreds SprayLight Diffusion',.45)
key('Helios','Breakers Ember',[(0,.88),(4,.92),(7,.65),(13,.27),(20,.06)])
key('Sunburst','Flash Light',[(0,.89),(2,.69),(6,.19)])

# The old blade was still fully lit three frames into Sunblade.
key('Headsman','Sheet Granulation Undercurrent',[(0,.86),(14,.86),(16,.66),(19,.12),(23,0)])
key('Headsman','Diffusion BladeLip Drift SprayLight',[(0,.86),(15,.84),(19,.22),(22,.07)])
key('Headsman','Breakers Shreds Underside Ember',[(0,1),(15,1),(18,.47),(21,.15),(25,0)])
key('Ripcut','Sheet Drift',.67)
key('Sunblade','Granulation Undercurrent',.59)
key('Sunblade','Sheet Drift',[(0,.58),(4,.78),(7,.59),(12,.35)])
key('Sunblade','SprayLight Shreds',.46)
key('Skate Scissor','Sheet Drift',.64)
key('Wheelride','Shreds Flecks',.47)
key('Flechette','Undercurrent Breakers',.74)
key('Splitwood','Flash Light',[(0,.79),(3,.48),(6,.21)])
key('Prism','Sheet Granulation',.58)
key('Prism','SprayLight Diffusion',.52)
key('Starcrack','Flash Light',.63)
key('Twinfall','Undercurrent Flecks',.73)
key('Starwake','Laminar Strata',[(0,.75),(3,.8),(6,.52),(12,.26)])
key('Starwake','SprayLight Shreds',.42)
key('AstralBurst','Light Flash',[(0,.8),(3,.57),(6,.17)])

def sample(keys, frame):
    if isinstance(keys, float):
        return keys
    for (t0,a),(t1,b) in zip(keys,keys[1:]):
        if frame <= t1:
            x=max(0,(frame-t0)/(t1-t0))
            return a+(b-a)*x*x*(3-2*x)
    return keys[-1][1]

def balance(name, raw):
    """RGBA8 at the end of an Effekseer 1.80 model vertex, per model frame."""
    keys=models.get(name)
    if keys is None:
        return raw
    version,scale,instances,count=struct.unpack_from('<ifii',raw)
    if (version,scale,instances)!=(5,1,1) or count<=0:
        raise ValueError('Unexpected model format '+name)
    data=bytearray(raw)
    offset=16
    for t in range(count):
        n,=struct.unpack_from('<i',data,offset)
        offset+=4
        end=offset+n*60
        if n<0 or end+4>len(raw):
            raise ValueError(name)
        gain=sample(keys,t)
        table=bytes(round(i*gain) for i in range(256))
        data[offset+59:end:60]=data[offset+59:end:60].translate(table)
        if name in ('GeodeStar','CopperPlane','CopperLight'):
            # Leave only a small crystal core white. The copper sword's
            # inside face must stay translucent where the two cuts overlap.
            for start in range(offset,end,60):
                x,y=struct.unpack_from('<ff',data,start)
                radius=hypot(x,y)*100
                if name=='GeodeStar':
                    weight=sample([(0,1),(15,.94),(33,.20),(63,.07),(106,.01)],radius)
                else:
                    weight=sample([(0,.24),(231,.32),(281,.69),(305,1),(338,.91)],radius)
                data[start+59]=round(data[start+59]*weight)
        triangles,=struct.unpack_from('<i',data,end)
        offset=end+4+12*triangles
    if offset!=len(raw) or len(data)!=len(raw):
        raise ValueError('Invalid model length '+name)
    return bytes(data)

def finish(folder):
    for model in (folder/'Model').glob('*.efkmodel'):
        if model.stem in models:
            model.write_bytes(balance(model.stem,model.read_bytes()))

if __name__=='__main__':
    from zipfile import ZipFile
    from io import BytesIO
    import argparse, subprocess, tempfile
    from Pack import pack
    parser=argparse.ArgumentParser(description='Rebuild the adjusted packs from a pristine input revision')
    parser.add_argument('--ref',default='ff2c41a735ff1cb1592e69068c5b3c885ba35bf6')
    parser.add_argument('--out',required=True,type=Path)
    parser.add_argument('--only',nargs='+',help='Limit repacking during an iteration')
    args=parser.parse_args()
    repo=Path(__file__).resolve().parents[2]
    assets=Path('Aftertides/Assets/Effekseer')
    seen=set()
    for folder in ('LavaFang','Flux','Overture','Surge','Jet','Impact','Rush','Breakers','Tempest','Flare','Breakwater','Shoal'):
        if args.only and folder not in args.only:continue
        name=folder+'.efkpack'
        origin=subprocess.check_output(['git','show',f'{args.ref}:{assets/name}'],cwd=repo)
        with tempfile.TemporaryDirectory() as tmp,ZipFile(BytesIO(origin)) as z:
            root=Path(tmp)
            z.extractall(root)
            seen.update(x.stem for x in (root/'Model').glob('*.efkmodel'))
            finish(root)
            result=args.out/name
            pack(root,result)
            with ZipFile(result) as out:
                assert set(z.namelist())==set(out.namelist())
                for f in z.namelist():
                    expected=balance(Path(f).stem,z.read(f)) if f.endswith('.efkmodel') else z.read(f)
                    if expected!=out.read(f):raise ValueError(f)
    if not args.only and models.keys()-seen:raise ValueError('Unmatched layers '+str(sorted(models.keys()-seen)))
