"""02 · liquid amber, thin vitreous membranes and displaced air.
The open column has exactly 200 design pixels of run. Its 26-pixel
cross section is design-space collision width, including both rims.
"""
from math import pi,sin,cos,exp
import numpy as np
from artillery import pigments,ramp,tint,unit,fade
from mineral import material

pigments.update(
    reed=ramp('1c1235 742751 b55743 ffbb4e fffbd5'),
    iris=ramp('130f36 411a84 9355de dfa2fa fff3ef'),
    dawn=ramp('300f2a 922337 f08532 ffd979 ffffee'),
    indigo=ramp('151436 31357c 5c55c3 a896e5 ffd9fc')
)

def dew(m,t):
    # The light turns on at both ends at once, then the bore compresses.
    # Real rays can terminate on an uneven surface, so never add an endcap
    # to this mesh. The impact is spawned by the game at the real endpoint.
    a=fade(t,8,15)
    if a<=.01:return
    u=np.linspace(0,1,32)[:,None]
    v=np.array([[-1.,-.89,-.7,-.51,-.38,-.12,.07,.23,.41,.62,.84,.92,1.]])
    pressure=1+.03*cos(1.3*t)+.073*exp(-.46*t)
    wind=1.14*t
    stretch=np.clip(1.10-np.abs(v)*1.01,0,1)
    fold=np.sin(10*u-1.4*v-wind)+.4*np.sin(24*u+3*v-1.39*wind)
    attack=np.exp(-(((u-.156*t)%1-.24)/.17)**2)
    pinch=.86+.11*np.cos(8*u-1.3*t)+.13*attack
    release=1-a
    y=13*pressure*(v*pinch+.09*stretch*fold)*(a**.68)
    x=(u+.006*fold*stretch*u*(1-u))*200
    k=np.clip(1-.54*release*(.73+fold),0,1)
    colour=.24+.58*stretch+.12*fold+.18*attack+.18*np.exp(-((v+.32+.06*fold)/.119)**2)
    c=tint('reed',colour) if m.mode!='bare' else [187,204,226]
    dense=np.clip((1.04-abs(v))*8,0,1)*a*k
    m.layer('Pressure','Temper').grid(x,y,u-t*.097,v*.46+.5,c,dense)
    if m.mode!='bare':
        m.layer('Undercurrent','Rill').grid(x,y*.93,u-t*.143,.48+.39*v,
            tint('dawn',.60+.2*fold+.35*attack),dense*.38)
    h=1+.32*np.sin(u*20-wind*1.64)+.67*attack
    c=tint('dawn',.91+.16*stretch-.08*fold-.11*release) if m.mode!='bare' else [240,244,251]
    m.layer('Core').grid(x,(-2.39+2.8*v*h+fold)*a,u,v,c,dense*.94)
    m.light((95,0),189,.193,'reed',.26*a)
    for j,dt in enumerate((0,1,3,6,8)):
        phase=t-dt
        if not 0<=phase<7:continue
        y=(9+j%3)*(-1)**j
        x=15+phase*27
        m.chip('Vane',(x,y),-.043*(-1)**j,14+16*sin(phase*.43),2.42,'dawn',fade(phase,4,7)*a,1.14)

def alight(m,t):
    compression=1-exp(-t*.55)
    energy=fade(t,2,10)
    reach=18+34*compression
    m.light((-5,0),49,.92,'dawn',.72*energy)
    m.shell('Pressure',(-25+8*compression,0),0,20,25*energy,[.45,.61,1,.76,.89,.37],
            'dawn',.85*energy,rough=.12,heat=1.13)
    m.chip('Core',(0,0),pi/2,reach,8.2*energy,'dawn',energy,1.25)
    for j,(vx,vy) in enumerate([(-3,-4.3),(-2.7,6),(-6.1,1.6),(-4.9,-3.2),(-5,4.7)]):
        m.ember('Cinder',(-1,vy*.71),(vx,vy),t-j,10,2.89,.29,.11,'dawn',.92,.26*(-1)**j)
    for side in (-1,1):
        w=2+31*compression
        start=(-3,side*2)
        m.shell('Condensate',start,side*1.684,w,13*fade(t,4,15),[.61,.79,1,.57,.11,0],
                'iris',.76*fade(t,1,14),heat=.87,bow=.57*side,seed=side,rough=.126)
        m.chip('Vane',(-1,side*.48*w),side*1.65,8+w*.73,4*fade(t,1,11),'dawn',energy,1.22)

def seed(m,t):
    # Hollow pigment rim and a small, denser lens refracting against a
    # lighter side. Purple beads never resemble green hit confirmation.
    q=pi*t/7
    u=np.linspace(-1,1,14)[:,None]
    v=np.array([[-1,-.83,-.64,-.42,-.09,.16,.49,.74,.93,1.]])
    span=np.sqrt(np.maximum(0,1-u*u))
    x=u*(7.18+.24*sin(q))
    y=v*span*(7.31-.25*sin(q))
    p=(u*.78+v*.85-.17*sin(q))
    edge=np.sqrt(u*u+(v*span)**2)
    reflection=np.exp(-((edge-.80)/.113)**2)
    c=tint('iris',.39+.2*np.cos(p*3)+.41*reflection-.16*v+.26*u) if m.mode!='bare' else [187,211,236]
    m.layer('Pressure').grid(x,y,u,v,c,.97)
    ink='indigo'
    l=13+2.85*sin(q-.13)
    m.shell('Underwing',(-l-4,0),0,l,10,[0,.43,.88,1,.8,.42],
        ink,.84,hard=-.23,rough=.08,bow=.21*cos(q),heat=.92)
    m.shell('Core',(-9,-1),.021,13.5,6,[.21,.53,.79,1,.41,.15],
        'iris',.87,heat=1.17,rough=.14)
    m.chip('Vane',(1,-2.25),-.32,7.3,3.34,'iris',1,1.22)
    m.light((0,0),20,.86,'iris',.48)

def gilt(m,t):
    # Pearl with an asymmetric glowing throat. A minute secondary drop
    # periodically separates from the rear, not a copy of the full projectile.
    q=t*pi/7
    back=16+3.1*cos(q)
    h=12.4+.46*sin(q*2)
    m.shell('Pressure',(-back,0),0,back+7,h,[0,.19,.41,.6,.72,1,.95,.71,0],
        'reed',1,hard=.02,taper=.025,heat=1.07,rough=.04,bow=-.07)
    material(m,(-back,0),0,back+4,9,1,'dawn',.53,1.16,liquid=True)
    m.chip('Core',(1,-1),-.09,10,8.94,'dawn',1,1.27)
    m.chip('Vane',(-2,-4.31),-.24,7+cos(q),2.5,'dawn',.95,1.21)
    m.light((-1,0),19,.98,'dawn',.54)
    g=t%14
    m.chip('Splinter',(-13-g,1.92*sin(q*.5)),.01,4.7,3.5,'reed',fade(g,1,11),.94)

def sigh(m,t):
    q=1-exp(-t*.53)
    a=fade(t,1,10)
    m.shell('Pressure',(-5,0),0,18+17*q,16*a,[.34,1,.89,.81,.57,.04],
           'iris',a,heat=1.12,taper=.04,rough=.12,bow=-.23)
    m.chip('Core',(2+8*q,-1),-.045,18+23*q,6*a,'dawn',a,1.2)
    m.light((6,0),28,.84,'iris',.66*a)
    for j,(x,y) in enumerate([(4.3,3.5),(3,-2.9),(7,-1.4)]):
        m.ember('Splinter',(3,y),(x,y),t-j,10,2.79,.063,.19,'dawn',.92,.18)

def jet(m,t):
    # Pressure front accelerates out of the animal. Two shear planes
    # separate from a smoky interior and slow in different times.
    q=1-exp(-t*.21)
    a=fade(t,4,17)
    length=23+81*q
    start=-27+64*q*q
    m.shell('Underwing',(start,0),0,length,53*a,[.18,.65,1,.93,.51,.16,0],'indigo',
             .83*a,hard=-.06,heat=.81,rough=.17,seed=8)
    material(m,(start,0),0,length,46*a,2,'iris',.79*a,.62,liquid=True,bend=-.18)
    for side in (-1,1):
        d=t if side==1 else max(0,t-2)
        h=fade(d,1,14)
        pos=(start+8,side*(8+10*q))
        m.shell('Pressure',pos,side*(.17+.043*side),length*.76,19*h,[.0,.63,1,.7,.52,0],
             'iris',.78*h,hard=.15*side,heat=.93,rough=.18,seed=side*7,bow=-.34*side)
        m.chip('Core',(start+length*.29,pos[1]),side*.15,11+49*q,4.82*h,'iris',h,1.19)
    m.light((4,0),61,.78,'iris',.51*fade(t,2,13))
    for j,(vx,vy) in enumerate([(6,3.4),(7,-5.8),(5,-3.2),(9,5.65)]):
        m.ember('Cinder',(12,vy*3),(vx,vy),t-j,11,4,.08,.13,'iris',.91,.14)

def quench(m,t):
    a=fade(t,1,7)
    m.light((0,0),37,.98,'dawn',a*.81)
    m.chip('Core',(0,0),-.41,18+23*(1-a),12*a,'dawn',a,1.21)
    m.shell('Pressure',(-9,3),-.27,19,23*a,[0,.74,1,.81,0],'iris',a,heat=1.1)
    for j,(x,y) in enumerate([(-4.3,-6.6),(1.71,-5.83),(4.89,-1.28),(-6,1.66),(6.86,2.21),
                               (3.33,3.14),(-1,4.71),(-4,3)]):
        m.ember('Splinter',(x*.86,y*.76),(x,y),t-(j%3),12-j%3,4.33-j*.21,
                .49,.13,'iris' if j in (0,3,5) else 'dawn',1,(-1)**j*.43)

lamps={
    'Dewfall':(17,dew),
    'Dewstop':(16,alight,('Quartz dust',1,(-7,8),(-4,3),.65,.22,'ffca6d',7,9,2)),
    'Seed':(29,seed),
    'Gilt':(29,gilt),
    'Sigh':(14,sigh,('Wick',1,(5,0),(3.3,1.2),.46,.04,'ffcb91',7,7)),
    'Pulse':(18,jet,('Vapour',2,(18,-12),(6,-2.1),1,.11,'d2a9fd',8,8,2,True)),
    'Quench':(14,quench,('Shard of glass',1,(1,1),(-3.2,-4),1,.38,'ffd880',7,11,2,True))
}
