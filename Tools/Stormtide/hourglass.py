"""13 • Water shearing over a ray. All positions are local to a CAST,
never a screen. The ray, minute spine and return path live in tModLoader.
Unlit material studies and shipping geometry share the same pressure field.
"""
from math import sin,cos,pi,exp
import numpy as np
from artillery import ramp,pigments,tint,unit,fade
from mineral import material

pigments.update(
    marcasite=ramp('181929 343650 935127 ee9c33 ffeeb2'),
    sealight=ramp('0b193d 164568 076e83 39d9bf eefff5'),
    bladeice=ramp('0c1832 192958 286b9e 81d9fc f5ffff'),
    auric=ramp('2c1331 783233 e47f22 ffcd57 fffcf1'))
def sat(f):return np.clip(f,0,1)
def fall(x):return np.exp(-x*x)

def scale(m,base,theta,length,width,hue,k,age,hot):
    """A small fluted dart. A sliding fold is strongly lit on one
    face, edge-on on the next. Silhouette stays at collision size."""
    if k<=.006 or length<.76:return
    u=np.linspace(0,1,10)[:,None]
    v=np.array([[-1,-.87,-.56,-.28,-.11,.19,.39,.81,1.]])
    w=age*.49+.37*np.cos(5*u)
    f=np.interp(u,[0,.14,.29,.56,.77,.91,1],[0,.28,.76,1,.75,.45,0])
    fold=(-.26+.17*np.sin(w))*(1-u*.54)
    light=fall(7*(v-fold+.051*np.sin(u*9)))
    x=(u-.59+.053*(1-v*v)*4*u*(1-u))*length
    y=width*.5*(v*f+.047*(1-u)*np.cos(7*u-w))
    px=base[0]+cos(theta)*x-sin(theta)*y
    py=base[1]+sin(theta)*x+cos(theta)*y
    levels=.28+.43*u-.24*v+.44*light+.11*np.cos(17*u-1.47*w+3*v)
    opacity=k*sat((1.15-abs(v))*6)
    ink=tint(hue,levels) if m.mode!='bare' else [197,204,210]
    m.layer('Pressure').grid(px,py,u,v,ink,opacity)
    if m.mode=='bare':return
    mask=hot*sat(1.6*light+.66*u-.32*v-.32)
    m.layer('Undercurrent','Temper',2).grid(px,py,u*.58-.073*age,v*.51+.5,
        tint(hue,.95+.12*light),mask*opacity)
    m.light(base,width*1.28,.79,hue,.23*k*hot)

def cutwater(m,at,theta,length,width,hue,k,delay=0,rip=1,small=False):
    """Ribbon of high pressure rolling away from the leading edge.
    x = 0 at the hard point. Spatial frequencies are biased toward the
    trailing half. Decay first erodes the dark, slow-moving underside."""
    if k<.009 or length<.61 or width<.35:return
    u=np.linspace(0,1,11 if small else 22)[:,None]
    v=np.array([[-1,-.89,-.62,-.25,.0,.34,.57,.87,1.]])
    t=m.t+delay
    wave=15.3*u-.72*t+2.31*v
    grain=.61*np.sin(wave)+.31*np.sin(1.93*wave+3.81*u)+.08*np.cos(2.67*wave-5.31*v)
    shear=np.interp(u,[0,.09,.27,.44,.51,.68,.76,.92,1.0],[.11,.74,1,.84,.72,.5,.54,.19,.01])
    curl=rip*(.085*np.sin(10*u-.65*t)+.121*grain)
    x=length*(u+(.073*v+.044*grain)*(4*u*(1-u))+.087*grain*u**3)
    y=width*.5*(v*shear*(1+.31*grain*u)+curl*(.24+.9*u))
    px=at[0]+cos(theta)*x-sin(theta)*y
    py=at[1]+sin(theta)*x+cos(theta)*y
    facet=fall((v+.41-.23*grain)*3.1)
    density=sat(1.1-.78*u+.31*grain+.27*facet)
    a=k*sat((1.12-abs(v))*4.6)*sat(4.9*(1-u+.15*grain))*density
    shade=.18+.46*density-.31*u+.19*grain-.13*v+.29*facet
    ink=tint(hue,shade) if m.mode!='bare' else [166,191,212]
    m.layer('Pressure').grid(px,py,u,v,ink,a)
    if m.mode=='bare':return
    m.layer('Undercurrent','Rill',2).grid(px,py,u-.072*t+.04*grain,.49+.44*v+.073*grain,
        tint(hue,.32+.43*density+.17*facet),a*sat(.31+.58*facet+.39*grain-.42*u))
    if not small:
        m.layer('Core','Temper',2).grid(px,py,u*1.53-.126*t,.61+.37*v,
            tint(hue,.83+.18*density),a*sat(facet*1.63-.91*u-.29+.31*grain))

def scaleglass(m,t):
    cutwater(m,(-1,0),pi,23+2.3*cos(t*.83),11.7,'marcasite',.88,0,.81,True)
    scale(m,(1,0),0,19,14.5,'auric',1,t,1)
    m.chip('Core',(2,-1),-.09,9,3.1,'auric',.88,1.32)

def flint(m,t):
    scale(m,(0,0),.04*cos(t*.39),16.5,11.3,'bladeice',.96,t*.38,.45)
    m.chip('Core',(2,-1),.124,8.5,2.2,'bladeice',.52+.21*cos(t*.44),1.09)

def recede(m,t):
    run=unit((t+1)/4)
    cutwater(m,(3,0),pi,43*run,13,'auric',.85,4,.67,True)
    scale(m,(2,0),-.047,22.4,13.9,'auric',1,t,1.14)
    m.chip('Core',(2,-1),-.027,12,4.34,'auric',.92,1.32)

def fry(m,t):
    cutwater(m,(0,0),pi,31.3+3.5*sin(t*.54),12.7,'sealight',.98,4,.82,True)
    scale(m,(0,0),.024,21.6,13.2,'sealight',1,t,1.03)
    m.chip('Core',(2,-1),-.041,14,4.13,'bladeice',.92,1.35)

def point(m,t):
    q=unit((t+1)/4)
    cutwater(m,(17,0),pi,99*q,18,'auric',.87,1,.53)
    m.chip('Core',(8,-1),-.027,33,8,'auric',.91,1.24)
    for s in (-1,1):
        m.ember('Splinter',(0,3*s),(-11,s*1.83),(3*s+t+10)%10,10,3.59,.026,.063,'marcasite',.91)
    m.light((11,0),28,.79,'auric',.48)

def gorge(m,t):
    # Pressure breaking on the palate, bright only at the mouth.
    q=1-exp(-.46*(t+1))
    pressure=fade(t,2,10)
    cutwater(m,(-6,-2),.04,91*q,42*pressure**.5,'sealight',pressure,2)
    for s in (-1,1):
        k=t-int(s>0)
        if not 0<=k<13:continue
        decay=fade(k,2,13)
        length=(57+s*15)*unit((k+1)/5)
        cutwater(m,(3+2.3*k,5*s),s*.48,length,19*decay,'bladeice',.74*decay,4*s,1.23,True)
        m.ember('Splinter',(8,5*s),(10,5.6*s),k,11,3.9,.061,.060,'sealight',.97)
    m.chip('Core',(10,-2),.016,54*q,14*pressure,'sealight',pressure,1.39)
    m.light((12,-2),45,.78,'sealight',.62*pressure)

def skipjack(m,t):
    # One gill slit under thrust, not a full secondary explosion.
    age=fade(t,0,7)
    d=1-exp(-.83*(t+1))
    cutwater(m,(-3,0),.045,44*d,17*age**.5,'bladeice',age,0,.93,True)
    m.chip('Core',(7,-1),.01,27*d,6.5*age,'sealight',age,1.48)
    m.light((16,-2),19,1.12,'sealight',.59*age)
    m.ember('Splinter',(6,-2),(6,-3),t,9,2.32,.07,.044,'bladeice',.88)

def spindrift(m,t):
    # A bow wave with an empty middle for the live puppet. Boundary
    # layer stays around the two shoulders. The velocity of the current
    # and its separation from the animal vary along its length.
    a=unit((t+1)/4)
    for side in (-1,1):
        u=np.linspace(0,1,27)[:,None]
        v=np.array([[-1.,-.92,-.74,-.55,-.33,-.09,.19,.42,.71,1.]])
        age=t+side*3
        front=.66*np.sin(15*u+.91*v-.57*age)+.34*np.cos(24*u-.86*age-2.4*v+2.8)
        length=(209+36*a+13*np.cos(.57*age))*(.5+.5*a)
        x=22-length*(u+.045*front*u+.071*u*(1-u)*v+.023*v)
        bow=30*(1-np.exp(-u*11))+.88*front+6.1*front*u
        chord=23*np.interp(u,[0,.03,.18,.26,.38,.56,.86,1],[.13,.44,.99,.74,.81,.55,.23,.0])
        y=side*(11+bow+chord*(.3+v*.75)*(1-.19*front))
        fold=fall((v-.22+.24*front)*4)
        depth=sat(1.21-.94*u+.27*front-.06*v)
        alpha=sat(5.3*(1-abs(v)))*sat((1.13-u+.19*front)*3)*depth*(.45+.55*a)
        ink=tint('sealight',.39+.21*front+.21*v+.26*depth+.26*fold) if m.mode!='bare' else [153,187,201]
        m.layer('Pressure').grid(x,y,u,v,ink,alpha)
        if m.mode!='bare':
            m.layer('Undercurrent','Rill',2).grid(x,y,u*1.55-.098*age+.087*front,.56+.44*v,
                tint('bladeice',.58+.32*fold),alpha*sat(.48*front+.4+.77*fold-.54*u))
            m.layer('Core','Temper',2).grid(x,y,u*1.72-.147*age,.44+.51*v+.045*front,
                tint('sealight',.93+.13*depth),alpha*sat(fold*1.73-.56-.76*u))
        # Shedding starts immediately aft of the maximum wing thickness.
        for j in range(3):
            life=9+j
            born=(t+side*4-3*j)%life
            m.ember('Splinter',(-28-11*j,side*(38+5*j)),(-16-3*j,side*(.6+j)),
                    born,life,3.4,.037,.013,'bladeice',.77)
    m.light((2,2),61,1.01,'sealight',.35)

def still(m,t):
    k=fade(t,1,8)
    # Braking shears eject bright flecks forward. The remaining
    # shards decelerate rapidly and fall out under their own weight.
    for s in (-1,1):
        cutwater(m,(0,s*3),s*.71,57*unit((t+1)/4),24*k,'bladeice',k,2*s,1.1,True)
        for j in range(4):
            a=t-j%2
            m.ember('Splinter',(2*s,3*s),(-4+3.79*j,s*(12.7-1.8*j)),a,12+2*j,
                    4.4,.16,.127,'bladeice',.93,.09*s)
    m.chip('Core',(-1,1),.09,38+5*t,k*14,'sealight',k,1.45)
    m.light((1,0),42,1.3,'bladeice',.6*k)

def outrush(m,t):
    # Releases here stay in world space after the creature has left;
    # the sustained wake above is attached to the moving shoulder.
    life=fade(t,3,14)
    run=1-exp(-.54*(t+1))
    cutwater(m,(2+t*1.6,0),-.009,153*run,47*life**.7,'sealight',.94*life,4)
    for s in (-1,1):
        f=t-int(s>0)
        if f<0:continue
        cutwater(m,(8+f,7*s),pi-s*.37,88*run,27*life,'bladeice',.79*life,s*3)
        for j in range(3):
            m.ember('Splinter',(7,s*8),(14.1-5.7*j,s*(3+3.7*j)),f-j,15+j,4.8,.09,.045,'bladeice',1)
    m.chip('Core',(18,-1),-.024,112*run,21*fade(t,1,6),'sealight',life,1.23)
    m.light((3,-3),64,.85,'sealight',.6*life)

def fracture(m,t):
    # The broken barb splits on the direction it arrived from. Two
    # heavier plates fall late. Keep the player silhouette clear.
    k=fade(t,1,8)
    m.chip('Core',(1,-2),-.13,72+6*t,23*k,'bladeice',k,1.32)
    for s in (-1,1):
        cutwater(m,(0,0),s*1.13,74*unit((t+1)/5),21*k,'bladeice',.87*k,3*s)
        for j in range(6):
            v=(13.3-4.95*j+s*1.07,s*(4+7.9*sin(j*.8+.17)))
            m.ember('Splinter',(5-j*2,s),v,t-j%3,15+2*j,4.8+3*(j==3),.31,.052,
                    'auric' if j==1 else 'sealight',.96,s*.17)
        m.ember('Mineral',(1,5*s),(-5+2*s,5.5*s-3.2),t-1,24,10,.49,.028,'bladeice',1,.28*s)
    m.light((3,0),63,.92,'sealight',.72*k)

def wingbeat(m,t):
    # A thin amber sheet from the real trailing fin. The front has
    # already separated into its own projectiles on the first tick.
    k=fade(t,2,10)
    q=unit((t+1)/5)
    cutwater(m,(-8,-4),-.16,76*q,36*k,'auric',k,.82)
    cutwater(m,(-5,4),.42,47*q,24*k,'marcasite',k,-2.38)
    for j in range(7):
        a=(j-2.8)*.47
        v=8.7+1.51*cos(j*3.44)
        m.ember('Splinter',(3,j-2),(v*cos(a),v*sin(a)),t-j%3,10+(j%3)*2,4,
            .041,.069,'marcasite' if j%2 else 'auric',1,.037)
    m.chip('Core',(8,-3),.06,48*q,12*k,'auric',k,1.32)
    m.light((12,-3),42,1.14,'auric',.48*k)

def spur(m,t):
    q=1-exp(-.53*(t+1))
    k=fade(t,1,12)
    for s in (-1,1):
        cutwater(m,(-3,2*s),s*.14,119*q,25*k,'marcasite' if s>0 else 'auric',.91*k,s*4)
        for j in range(3):
            m.ember('Splinter',(-3*j,3*s),(-4+j*6.8,s*(7.9-2*j)),t-2*j,
                14-j,5.07,.19,.069,'auric',.93,.068*s)
    m.chip('Core',(21,0),0,103*q,13*fade(t,1,6),'auric',k,1.41)
    m.light((0,1),62,.84,'auric',.62*k)

horology={
    'Scaleglass':(43,scaleglass),
    'Flint':(39,flint),
    'Fry':(29,fry),
    'Gorge':(15,gorge),
    'Recede':(43,recede),
    'Skipjack':(10,skipjack),
    'Spindrift':(31,spindrift),
    'TemperPoint':(31,point),
    'Hibernate':(20,still,('Foam',1,(0,0),(3,0),5.6,.18,'8ff6ff',2.9,11,3)),
    'Outrush':(20,outrush,('Cavitation',0,(4,1),(8,0),6,.04,'7fefe5',3.4,14,4,True)),
    'PointBreak':(28,fracture,('Frost',1,(1,0),(-3,-1),7.4,.26,'94daff',3.81,16,5,True)),
    'Wingbeat':(18,wingbeat),
    'Spur':(20,spur,('Barb',1,(0,0),(6,0),6,.22,'fff088',3.14,14,4,True))
}
