"""Effekseer 1.80.8. Local pixels, right-facing. Author the burst and
fracture here. World positions and the return flight belong to MoonClaw."""
import argparse
import os
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory
from zipfile import ZipFile
import numpy as np

here=Path(__file__).resolve().parent
repo=here.parents[1]
sys.path.insert(0,str(here.parent/'Harbour'))
from forge import one,pack
from artillery import unit,fade,tint
from mineral import material

def ridge(m,t):
    # Cross sections over a split plane. The centre grows first and the
    # outer planes lag, separate, and refract a band of light independently.
    v=np.array([[-1,-.94,-.74,-.49,-.39,.14,.26,.68,.94,1.]])
    r=np.linspace(0,1,12)[:,None]
    for k,(root,h,width,lean,delay) in enumerate([(-8,54,13,-14,2),(14,42,9,14,4),(0,100,19,11,0)]):
        q=t-delay
        if q<0:continue
        shear=unit((q-8)/7)
        a=fade(q,10,17)
        if a==0:continue
        growth=min(1,(.69 if not delay else .34)+q*.17)
        cut=np.maximum(0,1-r*.59)*np.minimum(1,(1-r)*5)
        u=r+(v+.25)*.06*r*(1-r)
        x=root+lean*u+width*v*cut+(k-1)*shear*8
        y=-h*growth*u+np.abs(v+.4)*width*.42*cut*r+(shear**2*28)*r
        shine=np.exp(-((u-.19*v-q*.117)/.09)**2)
        vein=np.maximum(0,np.cos(33*u+v*2-.53*q))**12
        levels=np.array([[.18,.85,.28,.37,.73,.4,.17,.38,.92,.45]])
        col=tint('slate',levels+.24*u+.49*shine+.11*vein-.07*delay)
        if m.mode=='bare':col=[176,201,220]
        alpha=a*np.clip(1.3-shear*(1.1+vein+v*.33),0,1)
        m.layer('Pressure','Temper').grid(x,y,u+.11*v,1-v*v,col,alpha)
        if not delay:
            m.chip('Core',(3,-36*growth),-1.44,69*a,3.4,'vapour',a*.94,1.26)
            material(m,(1,-2),-1.45,84*growth,24*a,0,'azure',.74*a,.57,liquid=True)
            m.light((6,-71),36,1.6,'azure',.51*fade(t,4,12))
    for j in range(11):
        split=j>=5
        birth=8+j%4 if split else j%4
        m.ember('Splinter',(6 if split else 0,-70 if split else -4),
            (1.2+(-1)**j*(1.7+j%4),-4.4-j%5),t-birth,11,4+j%4,.58,.093,'vapour',.95,.15*(-1)**j)

def sunder(m,t):
    # A successful counter splits the exposed breastplate. Carry the
    # momentum out to the shoulder joints before the heavy claws collapse.
    a=fade(t,3,13)
    for side in (-1,1):
        base=0 if side==1 else np.pi
        for i,angle in enumerate((-.16,.09,-.81,-1.28)):
            d=base+side*angle
            s=t-i%2
            if s<0:continue
            w=(18-i*2)*a
            r=(1-np.exp(-s*.68))*(123-16*i)+18
            origin=(side*max(0,s-4)*8,-2.2*i)
            m.shell('Pressure',origin,d,r,w,[.24,1,.65,.84,.17,0],
                    'amber',.98*a,heat=1.21,rough=.32,seed=2*i)
            m.chip('Core',(r*.52*np.cos(d),r*.52*np.sin(d)),d,r*.94,5*a,'gold',a,1.37)
        for j in range(13):
            m.ember('Splinter',(side*(7+j%3),-5),
                (side*(3+j*.82),-4.2-6*np.sin(j*1.7)),t-j%5,14+j%6,3+j%6,.48,.069,
                'amber' if j%3 else 'vapour',1,.17*side)
    m.light((0,0),124,.34,'amber',.85*fade(t,1,12))
    m.light((0,-4),48,.87,'gold',.94*fade(t,2,10))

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
        for name,duration,motion in [('Reefbreak',24,ridge),('Sunder',25,sunder)]:
            one(name,duration,motion,dest,opt)
            # Reopen the editable project with the same CLI before shipping.
            subprocess.run([opt.editor,'-cui','-in',name+'.efkefc','-e',name+'.efk','-m','1'],
                           cwd=dest,timeout=90,check=True)
        target=repo/('Aftertides/Assets/Effekseer' if opt.install else 'Output/Moonfall-'+opt.mode)
        pack(dest,target/'Moonfall.efkpack')

if __name__=='__main__':build()
