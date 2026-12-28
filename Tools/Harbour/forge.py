"""Rebuild the isolated 1.80.8 projectile projects; nothing touches other packs."""
from pathlib import Path
from xml.etree import ElementTree as ET
import argparse
import os
import shutil
import subprocess
import sys
import tempfile
here=Path(__file__).resolve().parent
repo=here.parents[1]
sys.path[:0]=[str(here.parent/k) for k in ('SecondLight','Effekseer')]
import Stage
from Pack import pack
from artillery import projects,Plates,layers
from battle import enemies
from wardens import attacks
from contact import contacts
from cutlass import blades
from siege import guns
from storm import currents
from reeves import reeves
from omens import omens

def scalar(n,d=0):
    return f'<Center>{n:g}</Center><Max>{n+d:g}</Max><Min>{n-d:g}</Min>'

def vec(x,y,d=0):
    return f'<X>{scalar(x*.01,d*.01)}</X><Y>{scalar(-y*.01,d*.01)}</Y>'

# A few independent incandescent grains at the velocity of the breaking edge.
# None are attached to a living bullet. Coordinates are local to impact.
def grains(name):
    for i,(t,x,y,u,v,d,life,rgb) in enumerate({
        'LongNine':[(1,19,-2,9,-2.4,1.2,9,'ffe18b'),(3,36,1,12,2.1,1.4,10,'ffac48')],
        'PowderKeg':[(2,4,-13,3,-6,.93,9,'ffd96a'),(1,-1,-9,-4,-4,1.45,11,'ff9746')],
        'Hew':[(1,1,-3,1,-4,1.2,6,'ffb149')],
        'Scuttle':[(2,6,-4,5,-6,1,8,'8effb1'),(3,4,4,3,6,1.3,10,'ffdc72')],
        'Thunder':[(1,1,0,4,-3,1.1,9,'a6fafd')],
        'Blackpowder':[(1,8,-1,3,-1.8,.8,7,'ffc574')],
        'Gas':[(2,13,3,4,1.9,.5,6,'a5faff')],
        'Salvo':[(2,18,1,6,2,.7,9,'b2ffad'),(3,15,-5,6,-3,.5,8,'fcdf8b')],
        'Spall':[(1,3,-4,3.1,-4.1,.91,10,'ffcf5e'),(3,5,3,2.8,3.6,1.3,11,'f4af66')],
        'Chip':[(2,5,0,3,-4,1.5,11,'ffb03c')],
        'Pierce':[(2,15,-4,7,-2.2,1,7,'b1f7ff'),(3,8,3,6,2.4,.6,8,'5cd2ff')],
        'Breach':[(3,13,-13,4.8,-5.7,1.4,14,'ffe486'),(4,19,1,5.3,1.4,2,11,'75ffce'),
                  (5,-12,1,-4.1,-.7,2,13,'4dfda8')]
    }.get(name,())):
        r,g,b=bytes.fromhex(rgb)
        yield ET.fromstring(f"""<Node><Name>Oxide {i+1}</Name><IsRendered>True</IsRendered>
        <CommonValues><LocationEffectType>1</LocationEffectType><RotationEffectType>1</RotationEffectType>
        <Life>{scalar(life,1)}</Life><MaxGeneration><Value>2</Value></MaxGeneration>
        <Generation><GenerationTimeOffset>{scalar(t)}</GenerationTimeOffset>
        <GenerationTime>{scalar(.45)}</GenerationTime></Generation></CommonValues>
        <LocationValues><Type>1</Type><PVA><Location>{vec(x,y,.7)}</Location>
        <Velocity>{vec(u,v,d)}</Velocity><Acceleration>{vec(0,.2)}</Acceleration></PVA></LocationValues>
        <ScalingValues><Fixed><Scale><X>.022</X><Y>.014</Y><Z>.018</Z></Scale></Fixed></ScalingValues>
        <RendererCommonValues><AlphaBlend>2</AlphaBlend><ZTest>False</ZTest><ZWrite>False</ZWrite>
        <FadeOutType>1</FadeOutType><FadeOut><Frame>{life-2}</Frame></FadeOut></RendererCommonValues>
        <DrawingValues><Type>2</Type><ColorAll><Fixed><R>{r}</R><G>{g}</G><B>{b}</B><A>201</A></Fixed></ColorAll>
        <Sprite/></DrawingValues><Children/></Node>""")

def one(name,duration,draw,work,opts):
    inputs={}
    for tick in range(duration):
        m=Plates(opts.mode,tick)
        draw(m,tick)
        for spec,mesh in m.pages.items():
            inputs.setdefault(spec,{})[tick]=mesh
    nodes=[]
    allocated=set()
    for spec,frames in sorted(inputs.items(), key=lambda item: layers.index(item[0][0])):
        label,material,blend=spec
        # A stroke and a shaded volume can share their draw order.
        # They still need separate models in the editor and in the pack.
        key=name+'_'+label
        if key in allocated:key+=f'-{material}-{blend}'
        if key in allocated:raise ValueError(f'Duplicate model {key}')
        allocated.add(key)
        start,last=min(frames),max(frames)
        with (work/'Model'/(key+'.efkmodel')).open('wb') as f:
            f.write(Stage.pack('<ifii',5,1.,1,last-start+2))
            for t in range(start,last+2):
                frames.get(t,Stage.Page()).write(f)
        nodes.append((key,material,blend,start,last-start+1))
    Stage.root=work
    Stage.project(name,duration-1,nodes)
    project=work/(name+'.efkproj')
    tree=ET.parse(project)
    top=tree.find('Root/Children')
    for node in top:
        node.find('Name').text=node.findtext('Name').split('_',1)[1]
        render=node.find('RendererCommonValues')
        material=Path(render.findtext('ColorTexture')).stem
        if material in ('Patina','Overtones'):continue
        render.remove(render.find('ColorTexture'))
        render.remove(render.find('Wrap'))
        if material not in ('Flat','Rill','Temper'):raise ValueError(material)
        if material!='Flat':
            ET.SubElement(render,'Material').text='128'
            ET.SubElement(ET.SubElement(render,'MaterialFile'),'Path').text=f'Material/{material}.efkmat'
    if opts.mode=='full':top.extend(grains(name))
    ET.indent(tree)
    tree.write(project,encoding='utf-8',xml_declaration=True)
    subprocess.run([opts.editor,'-cui','-in',project.name,'-o',name+'.efkefc','-e',name+'.efk','-m','1'],
        cwd=work,timeout=90,check=True)
    project_bytes=(work/(name+'.efkefc')).read_bytes()
    if project_bytes[:4]!=b'EFKE':
        raise RuntimeError('Invalid editable project '+name)
    # A second material using the same layer must survive in the binary
    # resource list. Check the exported file, not just the XML node names.
    if len(allocated)!=len(inputs):
        raise ValueError(f'Missing model for {name}')
    for key in allocated:
        resource=('Model/'+key+'.efkmodel\0').encode('utf-16le')
        if resource not in project_bytes:raise ValueError(f'Unreferenced model {key}')

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('mode',choices=['bare','body','full'])
    parser.add_argument('--editor',default=os.environ.get('EFFEKSEER','Effekseer'))
    parser.add_argument('--install',action='store_true')
    opt=parser.parse_args()
    if opt.install and opt.mode!='full':parser.error('Cannot install a review pass.')
    target=repo/'Output'/('Harbour-'+opt.mode)
    target.mkdir(exist_ok=True,parents=True)
    with tempfile.TemporaryDirectory(dir=target) as scratch:
        work=Path(scratch)
        (work/'Model').mkdir()
        if opt.mode!='bare':
            from temper import material
            (work/'Material').mkdir()
            material(work/'Material/Temper.efkmat')
            shutil.copyfile(here.parent/'LavaFang/Rill.efkmat',work/'Material/Rill.efkmat')
            (work/'Texture').mkdir()
            subprocess.run(['node',here/'patina.cjs',work/'Texture/Patina.png'],check=True)
            for mask in ('Glaze.png','Bias.png'):
                shutil.copyfile(repo/'Aftertides/Assets/Ossuary'/mask,work/'Texture'/mask)
        for name,(length,draw) in (projects|enemies|attacks|contacts|blades|guns|currents|reeves|omens).items():
            one(name,length,draw,work,opt)
        result=target/'Harbour.efkpack'
        pack(work,result)
        if opt.install:shutil.copyfile(result,repo/'Aftertides/Assets/Effekseer'/result.name)
if __name__=='__main__':main()
