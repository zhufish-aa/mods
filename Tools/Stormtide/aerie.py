"""03 · pressure cuts, hard keratin and a trapped diving bird.
No albedo of a wing or feather is sampled here. The live split vane and
hollow shaft follow a single projectile, including the extraction stroke.
"""
from math import exp,pi,sin,cos
import numpy as np
from artillery import pigments,ramp,tint,unit,fade
from mineral import material

pigments.update(
    tern=ramp('101931 174565 008899 80efe6 fffce0'),
    windward=ramp('0b233b 195575 629ac0 b1ecf6 fffff5'),
    flint=ramp('15172c 3a2a43 675153 b89063 ffe893')
)

def barb(m,t):
    u=np.linspace(0,1,30)[:,None]
    v=np.array([[-1,-.88,-.71,-.35,-.17,-.04,.17,.31,.46,.74,.91,1]])
    phase=t*pi/14
    flexibility=(1-u)**2
    lift=1.08*np.sin(phase+u*4)*flexibility
    w=np.interp(u,[0,.22,.33,.5,.66,.72,1],[.0,2.1,4.1,6.7,6.9,4.3,0])
    # Teeth are cuts into the unlit back shoulder. They do not break
    # the leading edge which stays on the actual contact capsule.
    gap=(np.exp(-((u-.312-v*.18)/.023)**2)*.64+
         np.exp(-((u-.58+v*.14)/.021)**2)*.77)
    cut=1-gap*np.abs(v)**3*(u<.71)
    x=34*u-21-v*v*(1-u)*u*12
    y=w*v*cut+lift+(1-u)*u*3.5*np.sin(u*4)
    heat=(.14+.24*u+.31*(v<0)+.26*np.cos((u+.11*abs(v))*39-phase)*np.abs(v)
          +.26*np.exp(-((v+.84)/.14)**2)+.34*(u>.73))
    c=tint('tern',heat) if m.mode!='bare' else [147,183,208]
    m.layer('Pressure').grid(x,y,u,v,c,1)
    material(m,(-21,.5),.022,34,11.6,0,'tern',.73,.47,bend=.36)
    # Rigid gold keratin with a travelling white catch along one face.
    u=np.linspace(0,1,18)[:,None]
    v=np.array([[-1,-.63,-.22,.43,1.]])
    x=-20+u*32
    y=.72*(1-u)*np.sin(u*4+phase)+v*(1.61-u*.77)+2.07*u*(1-u)
    wave=.97-abs(v+.48)*.23+.12*np.cos(u*7-phase)-.29*(v>.48)
    c=tint('dawn',wave) if m.mode!='bare' else [231,241,251]
    m.layer('Core').grid(x,y,u,v,c,.98)
    m.chip('Vane',(7,0),-.036,13,5.12,'windward',.94,1.14)
    m.light((0,0),22,.56,'tern',.27)

def draft(m,t):
    q=t*pi/7
    for s in (-1,1):
        m.shell('Underwing',(-18+sin(q+s)*3,s*1.93),-.12*s,21,6.77,[0,.28,.53,.76,1,.52,.22],
                'tern',.81,hard=.13*s,heat=.86,bow=.58*s,seed=2*s)
    m.shell('Pressure',(-11,0),.017,19,14,[0,.41,.92,1,.81,.25,.03],
            'windward',1,heat=.96,hard=-.11,rough=.046,taper=.05,bow=-.11)
    material(m,(-17,0),0,22,9,0,'tern',.8,1.16)
    m.chip('Vane',(1,-1),-.14,17,6.97,'windward',1,1.23)
    m.light((0,0),19,.84,'tern',.48)

def wing(m,t):
    # Compressed volume only under the striking edge. Two turbulent
    # pockets take the breast's momentum away from the contact point.
    q=1-exp(-.245*t)
    a=fade(t,2,13)
    l=18+q*48
    m.light((14,0),60,.72,'tern',.47*a)
    m.shell('Underwing',(-19+25*q,0),0,l,53*a,[.18,.71,1,.86,.41,.09,0],
            'tern',a*.79,hard=-.18,bow=.07,heat=.78,rough=.17,dense=True)
    material(m,(-10+19*q,0),-.069,l,49*a,2,'windward',.82*a,.84,liquid=True)
    for s in (-1,1):
        d=t-(s+1)
        if d<0:continue
        f=fade(d,3,14)
        k=1-exp(-.25*d)
        m.shell('Pressure',(6+39*k,7*s*k),s*(1.04+.13*s),14+28*k,14*f,
            [.24,.86,1,.87,.44,0],'windward',f*.95,hard=.14,heat=1.03,
            bow=-s*.48,rough=.13,seed=3*s)
        m.chip('Core',(11+38*k,14*s*k),s*1.06,18+23*k,5.2*f,'windward',f,1.18)
    for j,(x,y) in enumerate([(4,-6),(4.88,7.6),(9,4),(8,-4.6)]):
        m.ember('Cinder',(15,y),(x,y),t-j,11,3.42,.089,.14,'tern',.91,.036)

def loose(m,t):
    a=fade(t,2,10)
    q=1-exp(-.32*t)
    x=4+12*q
    m.shell('Pressure',(x-11,1),-.05,13+23*q,13*a,
            [.31,.63,1,.78,.59,.24,.03],'tern',a,heat=1.1,hard=.11,rough=.19)
    m.chip('Core',(x+5,0),-.09,17+22*q,5.57*a,'windward',a,1.19)
    for j,k in enumerate([(6.9,-3.9),(5.3,3.9),(4,1.5)]):
        m.ember('Splinter',(4,0),k,t-j,9,3.35,.02,.121,'windward',.96,.11)
    m.light((2,0),24,.9,'tern',.62*a)

def slam(m,t,catch):
    # Two talons cut across the deck, followed by a single mechanical
    # recoil. A broken shaft throws larger chips at a shallower angle.
    a=fade(t,2,11 if catch else 8)
    contraction=1-exp(-.39*t)
    extent=1 if catch else .77
    for side in (-1,1):
        theta=.012 if side==1 else pi-.01
        f=fade(t,6,21 if catch else 17)
        shift=extent*61*(1-exp(-.17*t))
        at=(side*(shift-22),-5.2)
        m.shell('Condensate',at,theta,(28+32*contraction)*extent,21*f,[0,.52,1,.66,.91,.65,.17],
                'flint',f*.93,hard=.18*side,heat=.68,tilt=-side*.075,rough=.22,seed=5*side,bow=-side*.41)
        material(m,at,theta,24+48*contraction,23*f,2,'flint',f*.59,.41,bend=-side*.62)
        m.shell('Pressure',(side*8,-4),theta,23+55*contraction,11*a,[.22,.91,1,.51,.14,0],
                'dawn' if catch else 'windward',a,rough=.136,heat=1.13,hard=.067,seed=side*.54)
    m.shell('Core',(-23,-6),-.02,63,18*a,[.14,.91,.73,1,.2,0],
            'dawn' if catch else 'tern',a,heat=1.26,hard=-.09,rough=.18)
    m.light((0,-7),65,.73,'dawn' if catch else 'tern',.57*a)
    for i,(x,y) in enumerate([(-10,-4),(6,-7),(-5,-9),(8,-3),(-6,-4),(3,-10),(-8,-3.2)]):
        m.ember('Cinder',(1.8*x,-6),(x*extent,y*extent),t-i%5,15-i%4,
                4.7-i*.36,.64,.077,'flint',.95,(-1)**i*.24)
    if catch:
        for j,(x,y,ratio) in enumerate([(-7.56,-6.91,8),(8,-5.6,10),(-3,-7.46,6),(5,-9.73,5)]):
            age=t-j
            if not 0<=age<19:continue
            d=(1-exp(-.098*age))/.098
            m.chip('Vane',(x*(d+1),-9+y*d+.25*age**2),(.4-j*.2+age*.23)*(-1)**j,
                ratio*1.91,ratio*.81,'tern',fade(age,9,19),1.18-.029*age)

def caught(m,t):slam(m,t,True)
def miss(m,t):slam(m,t,False)
feathers={
    'Barb':(29,barb),
    'Draft':(29,draft),
    'Pinion':(18,wing,('Cold flake',1,(20,-5),(3.1,-4.9),.51,.19,'b5fcff',7,10,2,True)),
    'Keelwind':(12,loose),
    'Buckle':(25,caught,('Cracked shaft',0,(-13,-11),(-6.2,-6.1),1.2,.55,'fff1bc',8,11,2,True),
                         ('Grit on the deck',1,(28,-3),(5.5,-4),1,.44,'ffc081',8,9,1)),
    'Scree':(19,miss,('Claw dust',2,(11,-4),(5,-4.6),.76,.48,'c2edff',7,8,2))
}
