"""Build in a fresh directory with the 1.80.8 CLI. No desktop or .NET on PATH required."""
import argparse, os, subprocess, sys, shutil
from pathlib import Path
import xml.etree.ElementTree as ET
from concurrent.futures import ThreadPoolExecutor
import resvg_py

src = Path(__file__).resolve().parent
repo = src.parents[1]
sys.path[:0] = [str(src.parent/'SecondLight'), str(src.parent/'Effekseer')]
import Stage
from Pack import pack
from LayerBalance import finish as balance_layers


def export(name, spec):
    frames, layers = spec
    nodes = []
    for label, material, role, draw in layers:
        if args.mode != "full" and (role != "body" or args.mode=="bare" and material=="Rill"):
            continue
        k=name+'_'+label
        Stage.bake(k, range(frames), draw)
        nodes.append((k,material,2 if role=='light' else 1,0,frames))
    Stage.project(name, frames-1, nodes)
    path=out/(name+'.efkproj')
    tree=ET.parse(path)
    for node in tree.findall('Root/Children/Node'):
        common=node.find('RendererCommonValues')
        if args.mode=='bare':
            common.remove(common.find('ColorTexture'))
        elif common.findtext('ColorTexture')=='Texture/Rill.png':
            common.remove(common.find('ColorTexture'))
            common.remove(common.find('Wrap'))
            ET.SubElement(common,'Material').text='128'
            ET.SubElement(ET.SubElement(common,'MaterialFile'),'Path').text='Material/Rill.efkmat'
        node.find('Name').text=node.findtext('Name').split('_',1)[1]
    if args.mode=='full':
        from native import particles
        tree.find('Root/Children').extend(particles(name))
    ET.indent(tree)
    tree.write(path,encoding='utf-8',xml_declaration=True)
    run=['-cui','-in',name+'.efkproj','-o',name+'.efkefc','-e',name+'.efk','-m','1']
    subprocess.run([args.editor,*run],cwd=out,check=True,timeout=50)
    if (out/(name+'.efkefc')).read_bytes()[:4]!=b'EFKE':
        raise RuntimeError(name)
    print(name,frames,flush=True)

if __name__=='__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--editor',default=os.getenv('EFFEKSEER','Effekseer'))
    parser.add_argument('--mode',choices=['draft','bare','body','full'],default='full')
    parser.add_argument('--out',type=Path)
    parser.add_argument('--install',action='store_true')
    args=parser.parse_args()
    out=(args.out or repo/'Output'/('Overture-'+args.mode)).resolve()
    Stage.root=out
    if args.mode=="draft":
        from draft import projects
    else:
        from score import projects
        if args.mode=="bare":
            from draft import part, cams
            projects["Escapement"]=(44,part(cams))
    for folder in ['Model','Texture']:
        (out/folder).mkdir(exist_ok=True,parents=True)
    for atlas in src.glob('*.svg'):
        if args.mode=='bare':continue
        if atlas.stem=='Weapons':continue
        if atlas.stem=='Mote' and args.mode!='full':continue
        if (atlas.stem=='Block') != (args.mode=='draft'):continue
        data=resvg_py.svg_to_bytes(svg_path=str(atlas))
        (out/'Texture'/(atlas.stem+'.png')).write_bytes(data)
    if args.mode not in ('draft','bare'):
        (out/'Material').mkdir(exist_ok=True)
        shutil.copyfile(src.parent/'LavaFang/Rill.efkmat',out/'Material/Rill.efkmat')
        for f in ['Bias.png','Glaze.png']:
            shutil.copyfile(repo/'Aftertides/Assets/Ossuary'/f,out/'Texture'/f)
    with ThreadPoolExecutor(max_workers=2) as pool:
        list(pool.map(lambda item:export(*item),projects.items()))
    target=out.parent/('Overture-'+args.mode+'.efkpack')
    # Do not ship working images or stale assets from earlier edits.
    files={p for p in out.rglob('*') if p.suffix in ('.png','.efkefc','.efkmodel')}
    expected={out/(k+'.efkefc') for k in projects}
    for name,(_,layers) in projects.items():
        for label,atlas,role,_ in layers:
            if args.mode!='full' and (role!='body' or args.mode=='bare' and atlas=='Rill'):continue
            expected.add(out/'Model'/(name+'_'+label+'.efkmodel'))
            if args.mode=='bare':continue
            if atlas=='Rill':
                expected.update([out/'Texture/Bias.png',out/'Texture/Glaze.png'])
            else:expected.add(out/'Texture'/(atlas+'.png'))
    if args.mode=='full':expected.add(out/'Texture/Mote.png')
    if files!=expected:raise RuntimeError('Use a clean output folder: '+str(files^expected))
    if args.mode in ('body','full'):
        balance_layers(out)
    pack(out,target)
    if args.install:
        if args.mode!='full':raise ValueError('Only install full builds')
        import portico, weapons
        portico.grip_file()
        weapons.build()
        (repo/'Aftertides/Assets/Effekseer/Overture.efkpack').write_bytes(target.read_bytes())
