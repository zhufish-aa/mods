"""Compressed gas and impact for the high-velocity round. The mesh travels
along the barrel. At collision its local +X points back out of the surface.
Lengths are in pixels. 1.80.8 model rate is 60 Hz.
"""
from math import exp, cos, sin, pi
import numpy as np
from artillery import unit,fade,tint

def plume(m,t,at,span,depth,alpha,heat,seed):
    """Short jet with one dense base and a turbulent, thinning front.
    A coherent local flow field advects both the soot and the edge
    fragments. The pressure and temperature decay at different rates.
    """
    if t<0 or alpha<.017:return
    u=np.linspace(0,1,23)[:,None]
    v=np.linspace(-1,1,15)[None,:]
    ridge=1-v*v
    phase=seed+1.8*(1-exp(-t*.19))+.066*t
    eddy=np.sin(8*u+1.6*v-phase)*.56+np.sin(17*u-4.6*v-phase*1.7)*.27
    shear=np.sin(29*u+6*v-1.7*phase)*.16+np.sin(33*u-7*v-2.1*phase)*.11
    noise=eddy+shear
    # Motion starts as a plug. The expanding leading half rolls into the
    # slower boundary, so gaps appear near the gun before the front clears.
    grow=1-exp(-.23*t)
    big=u+.115*noise*ridge+.04*v
    mid=v+.29*noise-.16*np.sin(u*5-phase)
    shape=1-np.sqrt(((big-.51)*1.92)**2+mid*mid+.001)
    soot=shape+.14*noise+.07*np.sin(u*21+v*6+phase)
    mass=np.clip((soot+.08)*5.6,0,1)
    holes=np.clip(1+(1.1+.56*noise-.084*t+u*.48+shear*.63)*4,0,1)
    # Map to a compressed envelope with no exposed edge of a quad. The
    # local coordinates remain monotonic through the inflection.
    x=at[0]+span*(u+.07*ridge*np.sin(3.3*v-phase)+.035*noise)
    y=at[1]+depth*(v*(.19+.39*np.sin(u*pi)**.55)+.089*noise-.048*grow*u)
    thickness=np.clip((1-np.abs(v))*5,0,1)*np.clip(np.minimum(u,1-u)*8,0,1)
    opacity=mass*alpha*thickness*holes
    if m.mode=='bare':
        m.layer('Condensate').grid(x,y,u,v,[178,188,194],opacity)
        return
    # Blue-grey rim, ochre reflected core and dense dark folds. Only the
    # local grain from the pressure-smoke material is sampled here.
    level=np.clip(.39-.36*v+.21*eddy+.38*shear-.17*mid+.15*shape,0,1)
    base=np.array([38.,34.,48.])+level[...,None]*[140,139,130]
    stored=np.clip((.46+.63*shape+noise*.31-.2*u)*heat,0,1)
    ember=tint('heat',stored)
    shade=base*(1-stored[...,None])+ember*stored[...,None]
    m.layer('Condensate').grid(x,y,u,v,shade,opacity)
    s=.19+.48*u+.056*noise-.052*phase
    h=(1.5+v*.371+.044*noise)/4
    m.layer('Mineral','Patina').grid(x,y,np.clip(s,.035,.965),h,
        .84*shade+[28,20,14],opacity*.65)

def wadding(m,t):
    if t<1:return
    age=t-1
    p=1-exp(-age*.24)
    a=fade(age,5,20)**1.38
    plume(m,age,(2+p*11,-age*.51),25+29*p,14+22*p,a*.85,fade(age,0,9),.24)
    if t<4:return
    # Smaller, denser wadding at the near edge of the breech, carried
    # forward slowly after the heavier unburnt wad has separated.
    age=t-4
    p=1-exp(-age*.33)
    plume(m,age,(4+p*11,4+age*.11),11+19*p,9+15*p,.74*fade(age,2,13),
          .61*fade(age,0,10),3.74)

def spall(m,t):
    # Elongation of the struck jacket across the surface and a short
    # reaction in the normal direction. No second expanding danger ring.
    p=1-exp(-t*1.18)
    h=fade(t,1,6)
    length=16+30*p
    m.shell('Pressure',(.4,-length*.46),pi*.5,length,(9+6*p)*h**.55,
        [0,.32,.48,.89,1,.48,.36,.13,.0],'heat',h,rough=.32,bow=-.24,heat=1.15,dense=True)
    m.shell('Core',(-4,0),-.12,18+11*p,13*h,[.41,1,.82,.44,.0],
        'gold',fade(t,1,4),heat=1.43,rough=.12,dense=True)
    m.chip('Core',(4.3,-1),1.94,22+13*p,4.1*h,'gold',h,1.4)
    age=t-1
    if age>=0:
        cool=1-exp(-.32*age)
        plume(m,age,(.3+cool*7,-1-.21*age),14+22*cool,15+29*cool,
              .93*fade(age,3,16),fade(age,0,7),1.6)
    # Individual cast iron shards peel from the band in sequence. Each
    # shard carries a hot chip which cools faster and flies further.
    for i,(delay,y,dx,dy,w,spin,life) in enumerate((
        (0,-3,3.15,-5.4,5.2,.36,14),(1,2,5.3,3.16,4.2,-.51,16),
        (1,-1,5.1,-1.8,3.9,-.34,18),(2,4,1.71,6.17,3.8,.58,12),
        (3,2,2.4,1.65,6.2,-.4,18),(2,-6,1.53,-4.7,3.7,.27,14))):
        s=t-delay
        if s<0 or s>=life:continue
        d=(1-exp(-s*.091))/.091
        normal=2+d*dx-.087*s*s
        if normal<=0:continue
        a=fade(s,life-6,life)*unit(normal/2)
        angle=spin*s+pi*(.33+i*.25)
        temp=1.29-.82*unit(s/10.)
        size=w*(1-.27*s/life)
        m.chip('Splinter',(normal,y+dy*d),angle,size*1.85,
            size*(.22+.89*abs(cos(angle))), 'iron',a,temp)
        if i<4:
            m.ember('Cinder',(2,y),(dx*1.7,dy*1.21),s,life-3,2.56,.08,.113,'gold',.95)
    m.light((3,0),35,1.19,'amber',.52*fade(t,1,7))
