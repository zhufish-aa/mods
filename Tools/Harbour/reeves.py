"""Wood and salt. Both attacks are rooted in intact parts of the room."""
from math import sin,pi,exp
import numpy as np
from artillery import fade,unit,tint
from mineral import material

def prism(m,t):
    # Fracture grows up a single oblique cleavage plane. Three facets
    # refract independently. The luminous core erodes before the shell.
    a=fade(t,11,19)
    growth=.81+.19*unit(t/2)
    v=np.array([[-1.,-.85,-.54,-.32,-.05,.12,.42,.58,.91,1.]])
    u=np.linspace(0,1,18)[:,None]
    split=np.maximum(0,t-10)
    width=np.interp(u,[0,.15,.33,.69,.85,.94,1.],[.85,1,.93,.74,.48,.22,.0])
    x=width*(13*v+v*split*.82)+u*6-2
    y=-u*(84*growth-.28*split**2)-width*(v+.17)*np.sqrt(u)*8
    veining=np.maximum(0,np.sin(23*u-2*v-t*.77))**9
    caustic=np.exp(-((u-.31*v-.12-t*.068)/.117)**2)
    brightness=np.array([[.22,.89,.43,.63,.52,.35,.27,.92,.62,.18]])
    col=tint('vapour',brightness+.35*caustic+.13*veining+.16*u)
    if m.mode=='bare':col=[164,218,227]
    alpha=.98*a*np.clip(a*3-veining*.85+u*.14-.16,0,1)
    m.layer('Pressure').grid(x,y,u,v,col,alpha)
    material(m,(-3,-2),-1.51,68,16*a,0,'slate',.71*a,.44)
    m.chip('Core',(4,-51*growth),-1.49,56*a,2.5*a,'vapour',fade(t,1,11),1.51)
    m.light((4,-65*growth),26,.86,'azure',.51*fade(t,2,7))
    for i in range(6):
        delay=9+i if i<3 else i-3
        m.ember('Splinter',(4,-59 if i<3 else -7),((-1)**i*(.89+i*.32),-4-i*.36),
                t-delay,10,6-i*.43,.71,.077,'vapour',.95,.29*(-1)**i)

def hew(m,t):
    # A single advancing kick through a plank. The top edge splits first;
    # chips from that edge obey gravity and die on reaching the deck.
    h=fade(t,5,15)
    r=unit((t+.4)/2)
    m.shell('Pressure',(-18,-3),-.24,42,23*h,[.39,.76,1,.91,.66,.1],
            'rust',.99*h,heat=1,rough=.38,bow=-.09,hard=-.15)
    m.chip('Cinder',(-3,-12-r*3),-.43,41*h,13*h,'iron',h,.84)
    m.chip('Core',(8,-12-r*6),-.66,19*h,6*h,'amber',.93*h,1.14)
    material(m,(-17,-4),-.45,36,24*h,0,'amber',.72*h,.91)
    for j,(x,dx,dy) in enumerate(((-9,-2.2,-3.3),(-3,1.1,-5.2),(3,3,-4.1),(6,2.3,-2.5))):
        q=t-j%2
        y=-4+dy*q+.38*q*q
        if y>0 or q<0:continue
        m.chip('Splinter',(x+dx*q,y),-.24+(j-1)*q*.25,
               9-j,5-j*.55,'amber' if j>1 else 'iron',.91*fade(t,7,15))
    m.light((3,-5),36,.82,'amber',.59*fade(t,1,7))

reeves={'Prism':(24,prism),'Hew':(16,hew)}
