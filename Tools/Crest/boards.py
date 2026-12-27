"""Motion-test fixtures and shared measurement units. +x right, +y down."""
from pathlib import Path
from math import pi, sin, cos, atan2
import numpy as np
from Stage import V, rot, side, phase, unit, Page
from motion import sample, O, X, Y
from art import colors

cuts = {}
# Dark contact, reflected plane, pigment, lit plane, specular edge.
pigment = {key:colors(hexes) for key,hexes in {
    'sea':'041c44 064782 037aaa 37dbed dffffc',
    'surf':'0d3c6c 12659a 2bc3d9 a4f6f4 fffff2',
    'mist':'07194b 113a8d 4273bb 80b9ed defcff',
    'air':'141957 2540a3 3574dd 55dbff e8ffff',
    'sky':'09295a 016883 1ca6c3 73f6f1 fffff5',
    'lava':'210e20 6b131a eb3009 ff951f ffe9a5',
    'smoke':'201821 3f2830 6b4240 a86a50 ffbd6f',
    'hot':'5d141c b43113 f67213 ffcc48 fffff0',
    'nacre':'0b2945 124ca6 227dbc 66effa eeffff',
    'gilt':'5e231b cd5d11 f29720 ffdf7d fffff2',
    'brass':'461723 91402a e67520 feb747 fff3b4',
    'leaf':'0e373b 086d78 2ebfba 85ede7 fffedd',
    'ice':'221c62 4043c4 659cf6 b7ddff f3fffc',
    'iris':'301050 602685 9757eb c9a1ff fff5ff',
    'solar':'4b210f 9c4b13 f89314 ffe469 fffff0',
    'clock':'133938 06595e 18a796 82eac8 f9ffdb',
    'rose':'4c0924 9b0a32 da174f ff7084 fffbcc',
    'rosebud':'551335 aa134e ed3766 ffa494 fff0e1',
    'light':'562d23 a95220 e9972f ffd883 fffff2',
    'paper':'0b484f 248b97 70c9d4 ffeeca ffffff',
    'whale':'102770 17489e 1c83c6 45dbff effbff'
}.items()}

layer_order = dict(Atmosphere=-8, Shade=-6, Soft=-6, Scum=-4, Footing=-3, Back=-1, Tail=-1, String=0,
                   Spine=1, Core=2, Plane=3, Coat=4, Bristles=5, Fore=6, Teeth=7, Melt=8, Sparks=9, Lustre=10)


def width_axis(path, radius):
    d = np.gradient(path, axis=0)
    return np.column_stack((-d[:,1],d[:,0]))*(np.asarray(radius)/np.maximum(.001,np.linalg.norm(d,axis=1)))[:,None]


def obj(m, label, tex, p, w, h, angle=0, pin=(.5,.5), ink='nacre', alpha=1, tint=(255,255,255),
        warp=None, div=(2,2)):
    if alpha <= .002: return
    if m.bare:
        hull=np.array(cuts[tex])
        u=hull[:,0:1]
        v=hull[:,1:]
        mat='Flat'
        tint=pigment[ink][3 if label in ('Fore','Coat','Bristles') else 2]*np.array(tint)/255
    else:
        u=sample(div[0])[:,None]
        v=sample(div[1])[None,:]
        mat=tex
    dx=(u-pin[0])*w
    dy=(v-pin[1])*h
    if warp: dx,dy=warp(u,v,dx,dy)
    d=rot(angle)
    xy=p+dx[...,None]*d+dy[...,None]*side(d)
    m.page(label,mat).grid(*xy.transpose(2,0,1),u,v,tint,alpha)


def run(m, p, width, ink, alpha=1, *, form='edge', seed=0, clock=None, label='Plane', bevel=0):
    if np.max(alpha)<=.001 or len(p)<2: return
    half=width_axis(p,np.asarray(width)*.5)
    m.sheet(label,p,half,ink,alpha,form,seed,m.t if clock is None else clock,bevel)


def facet(m, name, p, v, length, width, ink, alpha, k=0, hot=False):
    if length<.1 or width<.1 or alpha<=.01:return
    # Detached chip rotation and axial stretch are independent.
    d=rot(v)
    spine=p+np.array([-.55,-.13+.13*cos(k),.25,.54])[:,None]*d*length
    off=np.array([-.05,-.5,-.37,0.])[:,None]*side(d)*width
    lower=np.array([.02,.22,.49,.09])[:,None]*side(d)*width
    hinge=pigment[ink]
    rgb=hinge[[1,3,4]] if hot else hinge[[0,2,3]]
    xy=spine[:,None,:]+np.stack((off,off*.18,lower),axis=1)
    m.page(name).grid(*xy.transpose(2,0,1),0,0,rgb,alpha)


def point(m,p,angle,leng,w,ink,f,label='Teeth'):
    if w<.03 or leng<.1 or f<=.01:return
    d=rot(angle)
    s=np.array([0,.28,.75,1])
    halfwidth=w*np.array([0,.39,.44,0])
    xy=p+d*(s[:,None,None]-.5)*leng+side(d)*(halfwidth[:,None]*[-1,0,1])[...,None]
    m.page(label).grid(*xy.transpose(2,0,1),0,0,pigment[ink][[2,4,3]],f)


class Matte:
    bare=True
    def __init__(self,t,mode):
        self.t=t
        self.full=False
        self.pages={}
    def page(self,label,mat='Flat',blend=1):
        return self.pages.setdefault((label,mat,blend),Page())
    def sheet(self,label,p,half,ink,alpha,form,seed,t,bevel):
        xy=p[:,None]+half[:,None]*np.array([-1.,1.])[None,:,None]
        self.page(label).grid(*xy.transpose(2,0,1),0,0,pigment[ink][2],np.asarray(alpha)[...,None])
    def glare(self,*args,**kwargs): pass
    def residue(self,*args,**kwargs): pass
    def glint(self,*args,**kwargs): pass
