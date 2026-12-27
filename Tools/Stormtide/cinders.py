"""12 • Amber glass, hammered brass, live coals and cold ivory.
Effekseer 1.80.8. Local +X is the launch axis; positions are pixels.
The lantern, gauntlet, travel, reflection and all collisions belong to tML.
"""
from math import sin,cos,pi,exp
import numpy as np
from artillery import ramp,pigments,tint,unit,fade
from mineral import material

pigments.update(
    charr=ramp('260e22 7f1b23 d63b10 ff991e fff3a9'),
    flame=ramp('461320 c23412 f9760c ffc942 fffff2'),
    leafgold=ramp('472031 ac3d1b eb8d21 ffe278 fffbf1'),
    brasswork=ramp('251529 6a3425 b66b28 ffb84d fff0b4'),
    unlit=ramp('2b182a 6c4143 bd8164 ffcfb1 fffced'),
    verdigris=ramp('191538 146872 4baeac 98ffdc fffff2'))
def sat(x):return np.clip(x,0,1)
def peak(x):return np.exp(-x*x)

def fire(m,at,angle,length,width,strength,offset=0,shape=1,dash=False):
    """A flame narrows at the pressure source, turns over along its wind
    axis, then loses chunks from the cooling side. Upper and lower edges
    shed at different rates. Light only rides the pressurised channel."""
    if min(length,width)<.45 or strength<.012:return
    u=np.linspace(0,1,11 if dash else 17)[:,None]
    v=np.array([[-1,-.68,-.31,.04,.43,.76,1.]])
    f=m.t+offset
    phase=12.3*u-f*.84+v*1.92+offset*.31
    field=np.sin(phase)*.62+np.sin(phase*1.9-u*2)*.29+np.cos(phase*3.8)*.09
    taper=np.interp(u,[0,.087,.31,.52,.64,.79,.91,1.],
                    [.11,.63,1.,.77,.61,.57,.29,.0])
    sway=shape*(.093*np.sin(phase*.74)+.08*np.cos(1.65*phase))*u
    side=v*taper*(1+field*(.08+.32*u))+sway
    fall=4*u*(1-u)
    x=length*(u+.049*v*fall+.12*field*u*u)
    y=width*.5*(side+(.15*field+.082*v)*fall)
    c,s=cos(angle),sin(angle)
    px=at[0]+x*c-y*s
    py=at[1]+x*s+y*c
    streak=v+.14+.23*np.sin(phase*.61)
    core=sat(1-abs(streak))
    crust=sat(.75+.47*field+.41*core-1.07*u)
    alpha=strength*sat(5.3*(1.13-abs(v)))*sat(1.41-.93*u)*sat((1.24-u+.18*field)*4)
    ink=tint('charr',.14+.42*core+.35*crust+.28*field-.22*u) if m.mode!='bare' else [181,187,202]
    m.layer('Pressure').grid(px,py,u,v,ink,alpha)
    if m.mode=='bare':return
    m.layer('Undercurrent','Rill',2).grid(px,py,u*.95-.081*f+.035*field,.49+.46*v+.06*field,
        tint('flame',.45+.37*core+.14*field),alpha*sat(.77*crust+.56*core-.48*u))
    if not dash:
        strip=peak(streak*2.8)*sat(.84-u+.39*field)
        m.layer('Core','Temper',2).grid(px,py,.11+1.23*u-.12*f,v+.07*field,
            tint('leafgold',.68+.22*crust+.18*field),alpha*strip*.81)

def clinker(m,t):
    # Tiny, clearly bounded hot coal. A slower dark surface against
    # the forward lip is visible even in the no-glow pass.
    fire(m,(3,0),pi,28+2*sin(.87*t),14,.81,2.1,.58,True)
    x=np.linspace(0,1,9)[:,None]
    v=np.array([[-1,-.71,-.18,.22,.66,1]])
    py=7.9*np.interp(x,[0,.24,.54,.82,1],[.06,.85,1,.84,.03])*v
    turn=1.7*v+.39*t+5.7*x
    px=16*x-8+.79*np.sin(turn)
    lode=.16+.31*(1-v*v)+.39*x+.14*np.cos(turn*2.3)+.11*np.sin(turn)
    if m.mode=='bare':col=[193,191,188]
    else:col=tint('flame',lode)
    m.layer('Vane').grid(px,py,x,v,col,sat(5*(1.18-abs(v))))
    m.chip('Core',(3,-2+.76*sin(.47*t)),.25,8,4,'leafgold',.94,1.12)
    m.light((2,-1),16,1.11,'flame',.34)

def match(m,t):
    m.shell('Pressure',(-23,0),0,34,13.7,[0,.23,.42,.39,.93,1,.59,.23,.0],
            'brasswork',1,hard=.025,rough=.074,heat=.95)
    m.chip('Core',(2,.7),-.04,23,7.1,'leafgold',.99,1.03)
    m.chip('Core',(4,-1.2),.04,16.4,3.7,'leafgold',1,1.33)
    for s in (-1,1):
        z=(t+2*s+7)%7
        m.ember('Splinter',(-6,s*2.9),(-6.5,1.09*s),z,7,2.7,.04,.078,'flame',.89)
    m.light((3,0),18,.79,'leafgold',.33)

def kindle(m,t):
    # The oil touches a real tile or disappears. This is a small, fast
    # ground runner with a broad root and a breaking crest, not a pillar.
    fire(m,(13,7),-2.67,51+3.2*sin(t*.55),25,.95,2)
    fire(m,(11,9),-2.12,31+3*sin(.81*t),15,.96,-3,.82,True)
    m.chip('Core',(2,6),-.1,23,11,'flame',1)
    for i in range(3):
        m.ember('Cinder',(-2,7),(-4-i*1.8,-3-i),(t+3*i)%9,9,4.1,.36,.065,'flame',.9)
    m.light((0,3),29,.82,'flame',.57)

def wick(m,t):
    # Behind the lantern with the burner exactly at the foot of its
    # glass globe. No independent copy of the lantern in any clip.
    k=unit((t+1)/4)
    fire(m,(-4,0),pi,73*k,28*k,.94)
    for i in range(3):
        m.ember('Cinder',(-11,4*(i-1)),(-8.3-i,2.4*(i-1)),(t+3*i)%10,10,4,.11,.052,'flame',k)
    m.light((1,0),31,1.02,'leafgold',.43*k)

def blowback(m,t):
    # The pressure face stays under the wrist during the downstroke.
    # Nearly all of the length is behind that point, in the local wind.
    k=unit((t+1)/3)
    strength=fade(t,20,26)
    fire(m,(11,0),pi,74*k,36*k,strength,6,.72)
    fire(m,(6,12),pi-.087,56*k,13*k,.74*strength,-7,.52,True)
    for i in range(3):
        m.ember('Splinter',(2,6*(i-1)),(-11+2*i,(i-1)*2.7),(t+5*i)%9,9,
                3.9,.016,.061,'leafgold',strength)
    m.light((0,0),28,1.32,'flame',strength*.42)

def smite(m,t):
    # The seam of the brass glove flashes shut. Pressure escapes forwards
    # and breaks into a short, fast shower that stops before the live coals.
    light=fade(t,1,6)
    k=fade(t,3,9)
    kick=1-exp(-.54*(t+1))
    fire(m,(-7,0),-.07,66*kick,52*k,k,.4)
    m.shell('Pressure',(-19,1),-.057,86*kick,24*k,
            [.17,.7,.76,1,.44,.7,.23,0],'flame',.92*k,rough=.23,heat=1.16)
    for i in range(10):
        angle=-1.61+3.2*i/9+.133*sin(i*4.33)
        speed=10+7.5*cos(i*3.97)
        m.ember('Splinter',(8,(i-4)*2.2),(speed*cos(angle),speed*sin(angle)),
                t-i%3,10+i%6,3+i%3,.148,.095,'leafgold',.97,.17*(-1)**i)
    m.chip('Core',(10,0),-.07,83,21*light,'leafgold',light,1.36)
    m.light((8,0),49,1.21,'flame',light*.74)

def hearth(m,t):
    # Ground contact, local Y=0. The moving cross section advances along
    # the struck surface. Its low, hot leading lip cools into clinker
    # independently of the pressure at the glove.
    hot=fade(t,2,8)
    u=np.linspace(0,1,21)[:,None]
    v=np.array([[0,.1,.23,.4,.61,.72,.88,1.]])
    for s in (-1,1):
        dt=t+.5-.27*s
        run=1-exp(-.33*dt)
        k=fade(dt,4,18+s)
        length=run*(105+13*s)
        phase=13.1*u-.94*dt+s*2.23
        eddy=.58*np.sin(phase+.77*v)+.42*np.sin(2.21*phase-1.54*v)
        lip=peak((u-.76+.065*s)*4.1)
        heat=sat(1-.5*u-.66*v+.25*eddy+.33*lip-.06*max(0,t-4))
        high=(21+27*peak(u*2.7)+14*lip)*(1-.77*u**4)*(.92+.34*eddy+.21*np.sin(phase*3.1))
        y=-1-v*high*(.35+.65*run)*k
        x=s*(length*u+(5.8*eddy+9.26)*v**2*run)
        a=k*sat(4.1*(1.04-v)+.48*eddy)*sat((1.02-u)*5)*sat(1.19+.31*eddy-.17*max(0,t-6)*(1.1-u))
        c=tint('charr',heat) if m.mode!='bare' else [193,190,185]
        m.layer('Pressure').grid(x,y,u,v,c,a*.94)
        if m.mode!='bare':
            m.layer('Undercurrent','Rill',2).grid(x,y,u-.087*t,.5+.45*v+.059*eddy,
                tint('flame',heat+.24),a*sat(.28+.51*heat+.27*eddy-.36*v))
            m.layer('Core','Temper',2).grid(x,y,.06+u-.13*t,v,tint('leafgold',heat+.12),
                a*sat(1.3-3.2*v+.14*eddy))
        for i in range(5):
            speed=8.2+5.6*sin(i*3.1+s)
            m.ember('Splinter',(s*(i*4.1+7),-3),(s*speed,-5.2-1.9*i),
                    t-i%3,10+i,3.2+i*.49,.61,.096,'leafgold' if i!=2 else 'brasswork',.95,.13*s)
    m.chip('Core',(0,-9),-.027,68+4*t,14*hot,'leafgold',hot,1.32)
    m.light((0,-11),69,.59,'flame',hot*.69)

def unmask(m,t):
    # Pale, faceted enamel falls under gravity as the inner wick goes out.
    h=fade(t,2,9)
    for j in range(12):
        w=-1.8+3.6*(j%7)/6+.23*sin(j)
        speed=10+5*cos(j*2.4)
        m.ember('Splinter',(4,j%5-3),(cos(w)*speed,sin(w)*speed),
                t-j%4,17+j,7+j%4,.56,.143,'unlit',1,.28*(-1)**j)
    for s in (-1,1):
        m.shell('Pressure',(-8,0),s*.49,74+3*t,19*h,[.16,.83,.66,1,.35,.94,.27,.01],
            'verdigris',h,rough=.22,heat=1.17,run=-.17)
    m.chip('Core',(3,0),-.13,96+5*t,15*h,'verdigris',h,1.43)
    m.light((4,0),61,1.14,'verdigris',.61*h)

def spill(m,t):
    hot=fade(t,6,19)
    power=1-exp(-.33*(t+1))
    fire(m,(-9,0),-.12,90*power,55*hot,hot,0,1.1)
    for s in (-1,1):
        fire(m,(-8,5*s),s*(.72+.21*s),power*(76+18*s),36*hot,hot,7*s)
        for i in range(4):
            m.ember('Splinter',(2,s*6),(14-2.6*i,s*(3.2+3.1*i)),t-i,14+i,5.6,.13,.051,'leafgold',.94,.16*i)
    m.chip('Core',(7,1),.1,34,27*fade(t,2,7),'flame',hot,1.18)
    m.light((15,0),60,1,'flame',.74*hot)

def loft(m,t):
    k=fade(t,2,11)
    fire(m,(0,0),.096,48*(1-exp(-.48*(t+1))),19*k,k)
    for j in range(5):
        m.ember('Cinder',(2,j-2),(9+j%3,(j-2)*2.35),t-j%2,
                10+j,4+j%3,.23,.106,'charr',1,.18)
    m.light((2,0),29,1.2,'charr',.52*k)

def brass(m,t):
    k=fade(t,1,7)
    for j in range(7):
        theta=(j-3.13)*.46
        speed=10+2.5*cos(4*j)
        m.ember('Splinter',(0,j-3),(cos(theta)*speed,sin(theta)*speed),
                t-j%2,11+(j%3)*3,4+j%4,.26,.097,'brasswork',.98,.22*(-1)**j)
    m.chip('Core',(1,-3),1.24,59,9*k,'leafgold',k,1.3)
    m.light((5,-3),39,1,'leafgold',.54*k)

def singe(m,t):
    k=fade(t,2,9)
    m.chip('Core',(4,1),-.1,65+6*t,13*k,'verdigris',k,1.32)
    for s in (-1,1):
        for j in range(3):
            m.ember('Splinter',(3,s*6),(11-j*3,s*(4.4+j*3)),t-j,11+j,5.4,.01,.074,'verdigris',1)
    m.light((0,0),41,1.34,'verdigris',.68*k)

def bellows(m,t):
    k=fade(t,2,9)
    for s in (-1,1):
        fire(m,(1,2*s),s*.36,56*(1-exp(-.72*(t+1))),19*k,k,7*s,.66,True)
    m.chip('Core',(5,1),-.084,41,11*k,'leafgold',k,1.32)
    m.light((4,0),37,1.08,'leafgold',.61*k)

incense={
    'Clinker':(29,clinker),
    'Match':(29,match),
    'Kindle':(29,kindle),
    'Wicklight':(56,wick),
    'Blowback':(26,blowback),
    'Hearth':(21,hearth,('Scale',1,(0,-6),(0,-6),6.1,.27,'ffe28b',3.23,12,4,True)),
    'Smite':(20,smite,('Brass',1,(12,0),(7,0),6.4,.25,'ffc352',3.64,13,4,True)),
    'Unmask':(33,unmask,('Enamel',2,(3,0),(5,0),6,.39,'ffeac4',4.07,13,5,True)),
    'Spill':(22,spill,('Live embers',0,(4,0),(7,0),6,.16,'ff8e37',3.77,15,4)),
    'HotAir':(17,loft),
    'Singe':(16,singe),
    'CastIron':(20,brass),
    'Bellows':(12,bellows)
}
