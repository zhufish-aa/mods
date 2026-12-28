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


def jet(m,t):
    # The pressure head reaches full extension on tick four. Its wet skin
    # lags behind the centre, then breaks into separate levels of spray.
    reach=min(1,(t+1)*.2)
    fadeout=fade(t,16,22)
    if fadeout<=0:return
    u=np.linspace(0,1,63)[:,None]
    v=np.array([[-1,-.82,-.61,-.28,-.18,.1,.32,.49,.73,1]])
    phase=44*u-1.23*t
    ripple=np.sin(phase+.8*v)+.51*np.sin(phase*2.3-2*v)
    mask=np.minimum(1,(1-u)*28+.22)
    pressure=np.clip(1.21-1.15*abs(v+.13)+.19*ripple,0,1)
    x=1000*reach*u+np.minimum(1,u*33)*(1-v*v-1)*20
    y=(v*16+v**3*(2+1.7*ripple)+1.2*ripple)*mask*(1+.24*np.cos(u*15-1.5*t))*fadeout**.45
    level=.18+.47*pressure+.16*ripple+.22*np.exp(-((v+.25)*11)**2)
    col=tint('slate',level) if m.mode!='bare' else [149,187,205]
    a=fadeout*np.clip((1.1-abs(v))*4,0,1)*np.clip(1.3+pressure-(1-fadeout)*1.35,0,1)
    m.layer('Pressure','Temper').grid(x,y,u*6-.21*t+.09*v,1-v*v,col,a)
    if m.mode!='bare':
        m.layer('Undercurrent','Rill').grid(x,y*.85,u*8-.38*t+v*.17,.5+.43*v,
            tint('azure',.55+.24*ripple+.19*pressure),a*.64)
    for i in range(9):
        q=(.19*i+.092*t)%1
        at=q*reach*968
        m.chip('Core',(at+8,3*np.sin(i*3.1+t*.51)-3),.011*np.sin(i),min(166,17+at*.5,2*(reach*1000-at)),3+i%4,'vapour',fadeout*.93,1.15)
        for s in (-1,1):
            m.chip('Splinter',(at,s*(14+q*(8+i%4*3))),s*.045,38+i*4,1.9+3*q,'slate',
                   fadeout*(1-q)*.91,1.21)
    for j in range(15):
        m.ember('Cinder',(0,0),(10+j%6*4,(-1)**j*(2+j%4*1.41)),t-j%9,11,4,.19,.054,'vapour',fadeout,.025)
    m.light((36,0),100,.63,'azure',fadeout*.62)
    m.light((reach*1000-24,0),64,.85,'slate',fadeout*.72)

def shaft(m,t):
    # A vertical fall of moonlight. It touches down two ticks after the
    # crown opens. Individual breaks travel downward inside the column.
    a=fade(t,11,18)
    if not a:return
    u=np.linspace(0,1,42)[:,None]
    v=np.array([[-1,-.84,-.76,-.42,-.17,.03,.20,.42,.68,.94,1]])
    impact=min(1,(t+1)/3)
    p=u*29-t*1.7
    q=.55*np.cos(p+v*1.3)+.45*np.sin(p*2.19+v)
    edges=1-v*v
    foot=(u*impact)**12
    y=800*(impact*u-1)
    x=(v*(26+q*3+foot*13)+q*1.7)*a**.65
    profile=.29+.34*edges+.21*q+.13*foot+.23*np.exp(-((v-.15)*6)**2)
    alpha=a*np.minimum(1,(1.07-abs(v))*6)
    col=tint('vapour',profile) if m.mode!='bare' else [177,192,214]
    m.layer('Pressure','Temper').grid(x,y+v*0,3*u-.2*t+v*.16,edges+q*.09,col,alpha)
    if m.mode!='bare':
        m.layer('Undercurrent','Rill').grid(x*.65,y+v*0,4*u-.23*t,.5+.46*v,tint('slate',profile+.09),alpha*.68)
    for j in range(8):
        phase=(j*.23+.133*t)%1
        m.chip('Core',((j%3-1)*8,800*(impact*phase-1)),np.pi*.5,
               min(157,1598*impact*(1-phase)),2+j%4,'vapour',a,.96+phase*.32)
    if t<2:return
    m.light((0,-11),83,.66,'vapour',fade(t,4,15)*.78)
    for j in range(16):
        m.ember('Splinter',(4*(-1)**j,-2),((-1)**j*(2+j%4*2.2),-5-12*(np.sin(j*2.12)**2)),
                t-2-j%5,13,4+j%3,.73,.089,'slate',.95,.09*(-1)**j)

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
        for name,duration,motion in [('Reefbreak',24,ridge),('Sunder',25,sunder),
                                     ('Riptide',24,jet),('Skylight',21,shaft)]:
            one(name,duration,motion,dest,opt)
            # Reopen the editable project with the same CLI before shipping.
            subprocess.run([opt.editor,'-cui','-in',name+'.efkefc','-e',name+'.efk','-m','1'],
                           cwd=dest,timeout=90,check=True)
        target=repo/('Aftertides/Assets/Effekseer' if opt.install else 'Output/Moonfall-'+opt.mode)
        pack(dest,target/'Moonfall.efkpack')

if __name__=='__main__':build()
