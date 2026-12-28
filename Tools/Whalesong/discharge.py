"""A travelling dielectric breakdown, a jaw concussion and a rupturing roe.
Local X follows the cast. All times are 60 Hz updates."""
from pathlib import Path
import argparse,os,subprocess
from tempfile import TemporaryDirectory
from zipfile import ZipFile
import sys
import numpy as np
here=Path(__file__).resolve().parent
repo=here.parents[1]
sys.path.insert(0,str(here.parent/'Harbour'))
from forge import one,pack
from artillery import fade,unit,tint,pigments,ramp
pigments['arc']=ramp('191245 302e90 566bf6 46dafa f0ffff')
def voltage(m,t):
    # The primary conductor, its ion sheath and the shorter lateral
    # discharges are sampled independently. Both ends stay pinned.
    a=fade(t,10,18)
    if not a:return
    u=np.linspace(0,1,97)[:,None]
    v=np.array([[-1,-.71,-.54,-.21,-.1,.12,.38,.85,1]])
    rng=np.random.default_rng(801+t//3)
    def crack(k):
        knots=rng.uniform(-1,1,k)
        return np.interp(u,np.linspace(0,1,k),knots)
    stem=(crack(24)*8+crack(46)*5+crack(94)*1.7)*np.minimum(1,22*u*(1-u))
    current=np.sin(u*36-1.7*t)+.6*np.cos(u*69-t*1.2)
    surge=.7+.3*np.cos(u*16-t*.64)**2
    radius=(11+3*current)*(1+.64*np.exp(-u*10))*a**.68
    x=900*u+v*2*current
    y=stem+v*radius
    light=.25+.67*(1-v*v)**2+.14*current+.09*v
    opacity=np.clip((1.1-abs(v))*4,0,1)*a*surge
    col=tint('arc',light) if m.mode!='bare' else [161,186,221]
    m.layer('Pressure','Temper').grid(x,y,6*u-t*.21+.09*v,v*.49+.5,col,opacity)
    m.layer('Core').grid(x,stem+v*(1.5+1.1*surge)*a,6*u+0*v,v+.0*u,
        [235,254,255],a*np.clip((1.02-abs(v))*6,0,1)*surge)
    if m.mode=='bare':return
    m.layer('Undercurrent','Rill').grid(x,stem+v*radius*1.7,6*u-.36*t+v*.16,
        v*.41+.5,tint('arc',light+.09),opacity*(.32+.17*current))
    for j in range(7):
        base=5+j*13
        k=np.arange(10)[:,None]
        direction=-1 if j%2 else 1
        height=18+32*abs(np.sin(j*4.7+t//4))
        yy=stem[base]+direction*(k/9*height+np.sin(k*2.2+t+j)*4)+v*(1-k/10)*2.6
        xx=base*9.375+k*9.375+3*v
        m.layer('Vane').grid(xx,yy,k/9+v*0,v+k*0,[128,214,255],(1-k/10)*(1-v*v)*a)
        jx=900*((j*.155+.119*t)%1)
        m.light((jx,0),78,.47,'arc',.43*a)
    for j in range(17):
        m.ember('Splinter',(16+j*51,0),(5+j%4,-(-1)**j*(2+j%3)),t-j%9,10,2+j%2,.08,.12,'vapour',a)
    m.light((24,0),107,.84,'arc',a*.74)
def pulse(m,t):
    # Fractured layers released parallel to the two moving jaws.
    a=fade(t,4,18)
    p=1-np.exp(-.28*(t+1))
    for s in (-1,1):
        for i in range(3):
            angle=s*(.14+i*.33)*p
            L=(170-i*31)*p
            m.shell('Pressure',(t*1.35,0),angle,L,(47-9*i)*a,[.9,.74,1,.43,.21,0],
                    'arc',a,hard=-.04,heat=1.09,rough=.39,seed=i+3*s,dense=True)
            m.chip('Core',(L*.44, s*L*.54*abs(np.sin(angle))),angle,L*.93,8*a,'vapour',a,1.22)
        for j in range(12):
            m.ember('Splinter',(0,0),(7+j*1.8,s*(2+8*abs(np.sin(j*4.13)))),t-j%5,14,3+j%4,.02,.086,'arc',1,.09*s)
    m.light((34,0),102,.72,'arc',.77*fade(t,2,10))
    m.light((5,0),53,1,'vapour',.81*fade(t,1,8))
def hatch(m,t):
    a=fade(t,1,9)
    for j in range(7):
        angle=j*2*np.pi/7+.84
        q=(15+j%3*11)*(1-np.exp(-.6*(t+1)))
        m.shell('Pressure',(0,0),angle,q,14*a,[.59,1,.6,.18,.04],'amber',a,heat=1.24,rough=.34)
        m.ember('Splinter',(0,0),(np.cos(angle)*7,np.sin(angle)*7),t-j%2,11,3,.18,.112,'gold',.99)
    m.light((0,0),57,.84,'gold',.74*a)
def build():
    parser=argparse.ArgumentParser()
    parser.add_argument('mode',choices=['bare','body','full'])
    parser.add_argument('--editor',default=os.getenv('EFFEKSEER','Effekseer'))
    parser.add_argument('--install',action='store_true')
    opt=parser.parse_args()
    if opt.install and opt.mode!='full':parser.error('Review variants are never shipped')
    with TemporaryDirectory() as tmp:
        dest=Path(tmp)
        (dest/'Model').mkdir()
        if opt.mode!='bare':
            with ZipFile(repo/'Aftertides/Assets/Effekseer/Harbour.efkpack') as z:
                for asset in ('Material/Temper.efkmat','Material/Rill.efkmat','Texture/Patina.png',
                              'Texture/Glaze.png','Texture/Bias.png'):
                    z.extract(asset,dest)
        for name,duration,motion in [('Voltaic',19,voltage),('BreakerPulse',21,pulse),('Hatch',14,hatch)]:
            one(name,duration,motion,dest,opt)
            # Reopen the editable project with the same CLI before shipping.
            subprocess.run([opt.editor,'-cui','-in',name+'.efkefc','-e',name+'.efk','-m','1'],
                           cwd=dest,timeout=90,check=True)
        target=repo/('Aftertides/Assets/Effekseer' if opt.install else 'Output/Whalesong-'+opt.mode)
        pack(dest,target/'Whalesong.efkpack')

if __name__=='__main__':build()
