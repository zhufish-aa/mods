"""Stormtide · export editable Effekseer 1.80.8 model and native particle nodes.
Run from a clean checkout. Output contains only referenced runtime resources.
"""
from pathlib import Path
import argparse
from xml.etree import ElementTree as ET
from zipfile import ZipFile
import os, shutil, sys, subprocess, tempfile

here=Path(__file__).resolve().parent
repo=here.parents[1]
dock=here.parent/'Harbour'
sys.path.insert(0,str(dock))
import forge
from forge import scalar,vec,pack
from temper import material
from shoal import shoal
from lanterns import lamps

def droplet(title,t,origin,flight,spread,gravity,colour,size,ticks,qty=1,trail=False):
    r,g,b=bytes.fromhex(colour)
    color=f'<ColorAll><Fixed><R>{r}</R><G>{g}</G><B>{b}</B><A>201</A></Fixed></ColorAll>'
    common='<ZTest>False</ZTest><ZWrite>False</ZWrite><AlphaBlend>2</AlphaBlend><FadeOutType>1</FadeOutType>'
    # Bind once at birth. A two- or three-tick memory peels off the live
    # fragment without tethering it to the subsequent position of the boss.
    child=''
    if trail:
        child=f"""<Node><Name>Short hot edge</Name><IsRendered>True</IsRendered>
        <CommonValues><LocationEffectType>1</LocationEffectType><RotationEffectType>1</RotationEffectType>
        <ScaleEffectType>1</ScaleEffectType><Life>{scalar(3)}</Life>
        <MaxGeneration><Value>{ticks-2}</Value></MaxGeneration><Generation/></CommonValues>
        <RendererCommonValues>{common}<FadeOut><Frame>3</Frame></FadeOut></RendererCommonValues>
        <DrawingValues><Type>3</Type>{color}<Ribbon><ViewpointDependent>True</ViewpointDependent><Position>1</Position>
        <Position_Fixed_L>-0.102</Position_Fixed_L><Position_Fixed_R>0.102</Position_Fixed_R>
        </Ribbon></DrawingValues><Children/></Node>"""
    return ET.fromstring(f"""<Node><Name>{title}</Name><IsRendered>True</IsRendered>
    <CommonValues><LocationEffectType>1</LocationEffectType><RotationEffectType>1</RotationEffectType>
    <Life>{scalar(ticks,1)}</Life><MaxGeneration><Value>{qty}</Value></MaxGeneration>
    <Generation><GenerationTimeOffset>{scalar(t)}</GenerationTimeOffset>
    <GenerationTime>{scalar(.44)}</GenerationTime></Generation></CommonValues>
    <LocationValues><Type>1</Type><PVA><Location>{vec(*origin,.56)}</Location>
    <Velocity>{vec(*flight,spread)}</Velocity><Acceleration>{vec(0,gravity)}</Acceleration></PVA></LocationValues>
    <ScalingValues><Fixed><Scale><X>{size/100}</X><Y>{size/100}</Y><Z>{size/100}</Z></Scale></Fixed></ScalingValues>
    <RendererCommonValues>{common}<ColorTexture>Texture/Mote.png</ColorTexture>
    <FadeOut><Frame>{ticks-1}</Frame></FadeOut></RendererCommonValues>
    <DrawingValues><Type>2</Type>{color}<Sprite/></DrawingValues><Children>{child}</Children></Node>""")

from aerie import feathers
from clay import porcelain
from smelter import caldera
from winter import elk
from battery import hardware
from orchard import branches
from azimuth import sunlight
from skywater import altitude
from wells import refraction
from cinders import incense
from hourglass import horology
from woodwind import orchestra
from overtones import overtones
books=[shoal,lamps,feathers,porcelain,caldera,elk,hardware,branches,sunlight,altitude,refraction,incense,horology,orchestra,overtones]

def particles(name):
    for row in next(b[name] for b in books if name in b)[2:]:
        yield droplet(*row)

def main():
    p=argparse.ArgumentParser()
    p.add_argument('mode',choices=['bare','body','full'])
    p.add_argument('--editor',default=os.environ.get('EFFEKSEER','Effekseer'))
    p.add_argument('--install',action='store_true')
    p.add_argument('--resume',default=os.environ.get('STORM_REBUILD',''),
                   help='Local iteration only. Space-separated projects to rebuild. Reuse the rest from the same mode.')
    args=p.parse_args()
    requested=set(args.resume.split())
    catalogue={name for book in books for name in book}
    if missing:=requested-catalogue:p.error('Unknown effects '+str(missing))
    if requested and args.install:p.error('Regenerate every project for installation')
    if args.install and args.mode!='full':p.error('Only install full effects')
    # Optionally keep an A/B study separate from the previous cut that
    # the render workers are still using. Shipping always uses a full pass.
    out=Path(os.environ.get('STORM_PACKS',repo/'Output'))/('Stormtide-'+args.mode)
    out.mkdir(parents=True,exist_ok=True)
    effects=repo/'Aftertides/Assets/Effekseer'
    target=out/'Stormtide.efkpack'
    with tempfile.TemporaryDirectory(dir=out) as tmp:
        work=Path(tmp)
        (work/'Model').mkdir()
        if args.mode!='bare':
            (work/'Material').mkdir()
            material(work/'Material/Temper.efkmat')
            shutil.copyfile(here.parent/'LavaFang/Rill.efkmat',work/'Material/Rill.efkmat')
            (work/'Texture').mkdir()
            subprocess.run(['node',dock/'patina.cjs',work/'Texture/Patina.png'],check=True)
            subprocess.run(['node',here/'overtones.cjs',work/'Texture/Overtones.png'],check=True)
            for mask in ['Glaze.png','Bias.png']:
                shutil.copyfile(repo/'Aftertides/Assets/Ossuary'/mask,work/'Texture'/mask)
        if args.mode=='full':
            with ZipFile(effects/'Overture.efkpack') as m:
                (work/'Texture/Mote.png').write_bytes(m.read('Texture/Mote.png'))
        # Use Harbour's exporter unchanged. Only the independent native
        # emitters and the author-defined motion functions are local.
        previous=forge.grains
        forge.grains=particles
        names=set()
        prior=ZipFile(target) if requested and target.exists() else None
        try:
            for book in books:
                for name,(duration,draw,*rest) in book.items():
                    if name in names:raise ValueError(name)
                    names.add(name)
                    path=name+'.efkefc'
                    if prior and name not in requested and path in prior.namelist():
                        (work/path).write_bytes(prior.read(path))
                        for k in prior.namelist():
                            if k.startswith('Model/'+name+'_') and Path(k).suffix=='.efkmodel':
                                if len(Path(k).parts)!=2:raise ValueError(k)
                                (work/k).write_bytes(prior.read(k))
                    else:forge.one(name,duration,draw,work,args)
        finally:
            if prior:prior.close()
            forge.grains=previous
        # The viewer may be reading an earlier cut during iteration.
        # Swap only after every project has successfully exported.
        candidate=work/target.name
        pack(work,candidate)
        with ZipFile(candidate) as archive:assert archive.testzip() is None
        os.replace(candidate,target)
        with ZipFile(target) as archive:
            assert archive.testzip() is None
            assert names=={Path(k).stem for k in archive.namelist() if k.endswith('.efkefc')}
        print(target,len(names),target.stat().st_size)
        if args.install:shutil.copyfile(target,effects/target.name)
if __name__=='__main__':main()
