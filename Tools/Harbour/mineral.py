"""Colour and UV control for a moving pressure surface."""
import numpy as np
from math import cos, sin
from artillery import tint

def material(m,origin,angle,length,thickness,row,palette,alpha,speed,*,bend=0,phase=0,liquid=False):
    if m.mode=='bare' or alpha<.012 or thickness<.55 or length<1:return
    # Sample a limited region inside a moving cross-section. The UV offset
    # between the centre and the boundary stops the reflected light sticking
    # to the edge. Only the wet, luminous inner film uses Rill.
    u=np.linspace(0,1,13)[:,None]
    v=np.linspace(-1,1,7)[None,:]
    life=m.t+phase
    wave=u*10-speed*life
    edge=(1-v*v)*4*u*(1-u)
    r=(np.sin(wave*1.73+v)+np.sin(3.1*wave-2*v)*.52)
    width=np.interp(u,[0,.2,.43,.71,.88,1],[.37,.81,1,.75,.54,.05])
    x=length*(u+.035*r*edge+.082*v*(1-u))
    y=thickness*(v*width*.51+edge*r*.054+(1-u)*u*bend)
    dx,dy=cos(angle),sin(angle)
    px=origin[0]+dx*x-dy*y
    py=origin[1]+dy*x+dx*y
    shade=tint(palette,.58+.22*(1-abs(v))+.1*r-.16*v)
    a=np.maximum(0,edge)**.43*alpha
    # Atlas row inset covers filtering at the edge of the mesh.
    s=.08+.55*u+.22*(.5+.5*np.sin(.43*speed*life-u*1.3))+.037*r
    h=(row+.495+.39*v+.045*r)/4
    m.layer('Mineral','Patina',1).grid(px,py,s,h,shade,a)
    if liquid:
        m.layer('Undercurrent','Rill',1).grid(px,py,u-.052*life,.5+.43*v+.09*r,
            tint(palette,.59+.18*r),a*.52)
