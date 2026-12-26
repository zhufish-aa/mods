"""Compile editable projects and mount only the release version of the score."""
import argparse
from concurrent.futures import ThreadPoolExecutor
import os
from pathlib import Path
import shutil
import subprocess
import sys
from xml.etree import ElementTree as ET
import numpy as np

src = Path(__file__).resolve().parent
repo = src.parents[1]
sys.path[:0] = [str(src.parent/d) for d in ('SecondLight','Effekseer','Overture')]
import Stage
from Pack import pack
from LayerBalance import finish as balance_layers
import motion

# Values used for the flat, texture-free movement check.
flats=dict(ocean=(33,109,182), foam=(175,246,242), sand=(227,133,45), gold=(255,217,117),
           violet=(152,108,241), moon=(109,232,250),
           sun=(255,179,55), ember=(255,84,26))

class Block:
    def __init__(self,frame,mode):
        self.pages={}
        self.t=frame
        self.full=mode=='full'

    def page(self,name,material='Flat',blend=1):
        key=(name,material,blend)
        if key not in self.pages:self.pages[key]=Stage.Page()
        return self.pages[key]

    def flow(self,name,p,width,ink,alpha,seed=0):
        v=np.gradient(p,axis=0)
        n=np.stack((-v[:,1],v[:,0]),axis=-1)
        half=n*(.5*np.asarray(width)/np.maximum(.001,np.linalg.norm(v,axis=1)))[:,None]
        self.film(name,p-half,p+half,ink,alpha,seed=seed)

    def film(self,name,a,b,ink,alpha,edge=1,seed=0):
        mid=.5*(a+b)
        p=mid[:,None,:]+(b-a)[:,None,:]*np.asarray(edge)[...,None,None]*np.array([-.5,.5])[None,:,None]
        self.page(name).grid(p[:,:,0],p[:,:,1],0.,0.,flats[ink],np.asarray(alpha)[...,None])

    def flare(self,*args):pass
    def burst(self,*args):pass

def export(name,spec,*,args,canvas,art,out,sync_models,pad_tail):
    frames,draw=spec
    layers={}
    for t in range(frames):
        m=canvas(t,args.mode)
        draw(m,t)
        if args.mode=="full":art.details(name,m,t)
        for key,page in m.pages.items():
            layers.setdefault(key,{})[t]=page
    nodes=[]
    # Some effects have foreground elements that appear before their wake.
    # Keep the original insertion order within a depth pass and by default.
    order=getattr(art,'layer_order',{})
    for label,material,blend in sorted(layers,key=lambda k:order.get(k[0],0)):
        pages=layers[label,material,blend]
        k=name+'_'+label
        # A delayed Effekseer 1.80.8 model waits one more update before
        # advancing its animation. For poses keyed to gameplay ticks, use
        # invisible lead-in samples on a common time origin.
        first=0 if sync_models else min(pages)
        end=max(pages)+1
        with (out/'Model'/(k+'.efkmodel')).open('wb') as f:
            # Some runtimes draw the Life boundary once. Avoid wrapping the
            # animated model back to the first pose on that last sample.
            stop=end+int(pad_tail)
            f.write(Stage.pack('<ifii',5,1.,1,stop-first))
            for t in range(first,stop):
                pages.get(t,Stage.Page()).write(f)
        nodes.append((k,material,blend,first,end-first))
    Stage.project(name,frames-1,nodes)
    path=out/(name+'.efkproj')
    tree=ET.parse(path)
    children=tree.find('Root/Children')
    for node in children:
        node.find('Name').text=node.findtext('Name').split('_',1)[1]
        common=node.find('RendererCommonValues')
        mat=common.findtext('ColorTexture')
        shader=mat in ('Texture/Rill.png','Texture/Garnet.png')
        if mat=='Texture/Flat.png' or shader:
            common.remove(common.find('ColorTexture'))
            common.remove(common.find('Wrap'))
        if shader:
            ET.SubElement(common,'Material').text='128'
            ET.SubElement(ET.SubElement(common,'MaterialFile'),'Path').text=f'Material/{Path(mat).stem}.efkmat'
    if args.mode=='full':
        children.extend(art.particles(name))
    ET.indent(tree)
    tree.write(path,encoding='utf-8',xml_declaration=True)
    subprocess.run([args.editor,'-cui','-in',path.name,'-o',name+'.efkefc','-e',name+'.efk','-m','1'],
                   cwd=out,check=True,timeout=60)
    assert (out/(name+'.efkefc')).read_bytes()[:4]==b'EFKE'
    print(name,frames,flush=True)

def arguments():
    cli=argparse.ArgumentParser()
    cli.add_argument('--editor',default=os.getenv('EFFEKSEER','Effekseer'))
    cli.add_argument('--mode',choices=['bare','body','full'],default='full')
    cli.add_argument('--install',action='store_true')
    args=cli.parse_args()
    if args.install and args.mode!='full':cli.error('Only install the complete score')
    return args

def compile_pack(args,label,actions,art,*,sync_models=False,pad_tail=False):
    out=repo/'Output'/(label+'-'+args.mode)
    if out.exists():shutil.rmtree(out)
    (out/'Model').mkdir(parents=True)
    Stage.root=out
    projects=actions.projects.copy()
    canvas=Block
    if args.mode!='bare':
        art.setup(out,args.mode)
        canvas=art.Paint
        projects.update(art.contacts)
    def build_one(item):
        export(*item,args=args,canvas=canvas,art=art,out=out,sync_models=sync_models,pad_tail=pad_tail)
    with ThreadPoolExecutor(max_workers=2) as pool:
        list(pool.map(build_one,projects.items()))
    target=out.with_suffix('.efkpack')
    if args.mode in ('body','full'):
        balance_layers(out)
    pack(out,target)
    return target

if __name__=='__main__':
    args=arguments()
    art=None
    if args.mode!='bare':
        import art
    target=compile_pack(args,'Undertow',motion,art)
    if args.install:
        import tracks
        tracks.generate()
        subprocess.run(['node',str(src/'pack.cjs')],check=True)
        shutil.copyfile(target,repo/'Aftertides/Assets/Effekseer/Undertow.efkpack')
