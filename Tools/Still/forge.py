"""Effekseer 1.80.8. Replace the two private sets of effects, leaving shared
resources and every other weapon's projects byte-for-byte unchanged."""
from pathlib import Path
from zipfile import ZipFile, ZIP_DEFLATED, ZipInfo
from xml.etree import ElementTree as ET
import argparse, json, os, shutil, subprocess, sys
here=Path(__file__).resolve().parent
repo=here.parents[1]
assets=repo/'Aftertides/Assets/Effekseer'
sys.path[:0]=[str(here.parent/x) for x in ('Crest','Undertow','SecondLight','Effekseer','Overture')]
import Stage, boards
from strokes import projects, Frame
from Pack import pack

def export(name, duration, draw, folder, args):
    layers={}
    for tick in range(duration):
        m=Frame(args.mode,tick)
        draw(m,tick)
        for spec,page in m.pages.items():
            layers.setdefault(spec,{})[tick]=page
    items=[]
    for spec,pages in sorted(layers.items(),key=lambda entry:Frame.depth(entry[0][0])):
        label,material,blend=spec
        tag=f'{name}_{label}'
        end=max(pages)+1
        with (folder/'Model'/(tag+'.efkmodel')).open('wb') as f:
            f.write(Stage.pack('<ifii',5,1.,1,end+1))
            for tick in range(end+1):
                pages.get(tick,Stage.Page()).write(f)
        items.append((tag,material,blend,0,end))
    if not items:raise ValueError('empty project '+name)
    Stage.root=folder
    Stage.project(name,duration-1,items)
    xml=folder/(name+'.efkproj')
    tree=ET.parse(xml)
    for node in tree.find('Root/Children'):
        node.find('Name').text=node.findtext('Name').split('_',1)[1]
        common=node.find('RendererCommonValues')
        mat=Path(common.findtext('ColorTexture')).stem
        if mat=='Flat' or mat in ('Depth','Tempering'):
            common.remove(common.find('ColorTexture'))
            common.remove(common.find('Wrap'))
        if mat in ('Depth','Tempering'):
            ET.SubElement(common,'Material').text='128'
            ET.SubElement(ET.SubElement(common,'MaterialFile'),'Path').text=f'Material/{mat}.efkmat'
    ET.indent(tree)
    tree.write(xml,encoding='utf-8',xml_declaration=True)
    subprocess.run([args.editor,'-cui','-in',xml.name,'-o',name+'.efkefc',
                    '-e',name+'.efk','-m','1'],cwd=folder,check=True,timeout=45)
    if (folder/(name+'.efkefc')).read_bytes()[:4]!=b'EFKE': raise ValueError(name)
    print(name,duration,flush=True)

def compile_set(group,folder,args):
    if folder.exists():shutil.rmtree(folder)
    (folder/'Model').mkdir(parents=True)
    stock=assets/(group+'.efkpack')
    if args.mode!='bare':
        if group=='Crest':
            # Only the minion itself uses existing artwork. No cards in the strikes.
            with ZipFile(stock) as z:
                for tex in ('Court','Train','Crown','Talons'):z.extract('Texture/'+tex+'.png',folder)
        from material import write
        (folder/'Material').mkdir()
        write(folder/'Material',group)
    for name,(duration,draw) in projects[group].items():
        export(name,duration,draw,folder,args)
    delta=folder.with_suffix('.efkpack')
    pack(folder,delta)
    if not args.install:return
    names=set(projects[group])
    updated=stock.with_suffix('.tmp')
    with ZipFile(delta) as patch,ZipFile(stock) as old,ZipFile(updated,'w',ZIP_DEFLATED) as new:
        def owned(item):
            return (item.startswith('Model/') and Path(item).stem.split('_')[0] in names
                    or item in {name+'.efkefc' for name in names}
                    or item == ('Material/Depth.efkmat' if group=='Impact' else 'Material/Tempering.efkmat'))

        # Preserve registration order as the bridge assigns numeric FX keys
        # in zip order. Reject new or changed dependencies outside our set.
        changes=set(patch.namelist())
        for item in changes:
            if not owned(item) and (item not in old.namelist() or old.read(item)!=patch.read(item)):
                raise ValueError('Unexpected shared asset '+item)
        for item in old.namelist():
            if item in changes:
                data=patch.read(item)
                changes.remove(item)
            elif owned(item):
                continue
            else:
                data=old.read(item)
            new.writestr(ZipInfo(item),data,compress_type=ZIP_DEFLATED)
        for item in sorted(changes):
            new.writestr(ZipInfo(item),patch.read(item),compress_type=ZIP_DEFLATED)
    updated.replace(stock)

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--mode',choices=('bare','body','full'),default='full')
    parser.add_argument('--editor',default=os.getenv('EFFEKSEER','Effekseer'))
    parser.add_argument('--install',action='store_true')
    args=parser.parse_args()
    if args.install and args.mode!='full':parser.error('Only a full set can be installed')
    if args.mode=='bare':
        boards.cuts.update(json.loads(subprocess.check_output(['node',here.parent/'Crest/import.cjs','--shapes'])))
    for group in projects:
        compile_set(group,repo/'Output'/('Still-'+args.mode)/group,args)
