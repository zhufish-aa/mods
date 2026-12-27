"""The captain's cutlass in pixels. Steel travels down from the hilt in
pose 4 to pose 5. A separate horizontal incision follows the exact clipped
charge in reverse. The delayed fire is rooted at each measured patch of deck.
"""
from math import atan2,cos,sin,pi,exp
import numpy as np
from artillery import tint,unit,fade
from mineral import material

def hone(m,t):
    # The raised edge is only 32px long. Traverse it once from guard to tip.
    q=unit(t/12)
    a=min(1,.24+t*.23)*fade(t,12,16)
    x=-12+28*q
    y=-33-3*sin(q*pi)
    m.shell('Pressure',(-12,-32),-.085,31,5.1,[.12,.91,1,.63,.1,0],
        'fire',a*.7,hard=.02,bow=-.28,rough=.045)
    m.chip('Core',(x,y),-.27+.54*q,6+16*q,3.4,'lime',a,1.29)
    m.chip('Vane',(x,y),-1.31,19*unit(q**3*2),2.1,'gold',a,1.42)
    m.light((x,y),12+15*q,.94,'lime',a*.62)

def draw(m,t):
    # Weapon pose 5. The guard is fixed 17.5px ahead and 6.5px below
    # the pivot. Sample the exact joint turn in Carriage.BladeAngle.
    # The active edge is ahead of the hand, never behind the hat.
    theta=np.array([-1.18,-.91,-.47,-.04,.32,.51,.39,.24,.1,0])
    if t<9:
        a=fade(t,4,9)
        age=np.linspace(0,1,19)[:,None]
        v=np.array([[0,.17,.37,.56,.79,.92,.972,1.]])
        time=np.clip(t-(1-age)*min(4.5,t+.13),0.,5.)
        angle=np.interp(time,np.arange(len(theta)),theta)-.285
        press=unit((t+.4)/3)*fade(t,5,10)
        flow=np.sin(3.88*time-.77*t+v)*.58+np.sin(time*7.43+v*3)*.42
        # The luminous, moving part is the tip. A small fan of air is
        # sheared down ahead of it, then separates into the dash wake.
        length=(14+16*v+press*(5+11*v))+.96*flow
        x=17.5+length*np.cos(angle)-(1-age)*press*38
        y=6.5+length*np.sin(angle)
        value=.11+.43*age+.24*v+.47*np.exp(-((v-.952)/.073)**2)+flow*.085
        col=tint('lime',value) if m.mode!='bare' else [191,225,233]
        alpha=age**.51*np.minimum(1,3*v)*a
        m.layer('Underwing','Temper').grid(x,y,time*.26,v,col,alpha)
        tip=(17.5+26.5*cos(theta[t]-.285),6.5+26.5*sin(theta[t]-.285))
        m.chip('Vane',tip,theta[t]-.32,16+10*press,3.6*a,'gold',a,1.38)
        m.light(tip,20+9*press,.82,'lime',a*.48)
    # Turbulent wake on the trailing side. It never swallows the head.
    w=unit((t+.23)/3)*fade(t,10,17)
    x0=7-153*w
    m.shell('Pressure',(x0,7),-.01,148*w,23*w,
        [0,.11,.33,.29,.71,.82,.42,.02],'fire',.75*w,rough=.29,hard=-.16,bow=.11,tilt=-.06,heat=.83,dense=True)
    material(m,(x0+6,5),-.035,125*w,21*w,2,'fire',w*.84,.91,liquid=True)
    if t>3:
        m.chip('Core',(17,6),-.08,42*w,3.75,'lime',.88*w,1.31)
    for j in range(3):
        m.ember('Splinter',(24-j*9,4),(-14-j*3,(-1)**j*(1+j)),t-4-j*3,
            8,3.3-j*.59,.22,.083,'lime',.84,.045*(j-1))

def sever(m,t):
    # The cut already exists along its full length on the first active
    # tick. One compression ridge races back along it in five ticks. The
    # cut closes in patches behind the pressure wave, then breaks away.
    u=np.linspace(0,1,65)[:,None]
    v=np.array([[-1,-.82,-.57,-.28,-.1,0,.14,.43,.72,1.]])
    head=-.08+t*.265
    age=t-3.8*u
    front=np.exp(-((u-head)/.24)**2)
    close=np.clip((10.5-age)/6.5,0,1)
    p=np.sin(17*u-.67*t+v)+.48*np.sin(35*u+1.23*t)
    chip=.21*np.sin(99*u+v*2)+.24*np.cos(57*u+1.4*v)
    taper=np.clip(u*8,0,1)*np.clip((1-u)*9,0,1)
    energy=.22+.59*front+.35*np.exp(-(age/2.8)**2)
    split=np.maximum(age-4.4,0)
    width=(3+11*energy+1.1*p+chip*3)*taper
    width=width*close**.76+.8
    y=width*v+(v+.12)*split**1.22*(.75+.54*p)+v*chip*2.1
    x=320*u+(1-(u*2-1)**2)*(v*10+chip*6)*energy
    depth=(1-np.abs(v))*.73+energy*.22+.13*p*abs(v)+.05
    alpha=np.clip(close+.21*p-.11-chip,0,1)*taper**.32*np.clip((1.1-np.abs(v))*4,0,1)
    col=tint('fire',depth) if m.mode!='bare' else [136,187,201]
    m.layer('Pressure','Temper').grid(x,y,u*3.1-t*.16,v*.41+.45,col,alpha)
    if m.mode!='bare':
        m.layer('Undercurrent','Rill').grid(x,y,u*.87-t*.067,v*.41+.5,tint('lime',depth+.09),alpha*.52)
    q=np.array([[-1.,-.58,.72,1.]])
    light=taper*np.clip(1.02+front-np.maximum(age-2,0)*.21,0,1)
    m.layer('Core').grid(u*320,q*(.7+2*energy)*light,u,q,
        [255,255,224],np.minimum(1.,(1.34-.62*np.abs(q))*light))
    m.light((max(2,min(318,head*320)),0),76,.44,'lime',.68*fade(t,4,7))
    for i,(x0,vy) in enumerate(((14,-2.1),(54,1.9),(105,-4.4),(139,1.4),(208,-2.8),(225,2.4),(291,-3.1))):
        dt=t-1-int(x0/75)
        m.ember('Vane',(x0,0),(7+4*sin(i),vy),dt,9+i%4,2.8+i%3*.57,.15,.14,
                'gold' if i in (2,5) else 'lime',.83,.045*(i%4))

def plunge(m,t):
    a=min(1,.56+t*.19)*fade(t,12,22)
    length=min(148,33+22*t)
    m.shell('Underwing',(14,1),pi,length,54*a,[.49,.97,.69,.57,.21,.19,.06,0],
        'fire',a*.69,rough=.35,hard=.07,heat=.66,seed=2,dense=True)
    for j in (-1,1):
        d=length*(.87-.13*j)
        m.shell('Pressure',(29,3*j),pi-.041*j,d,12*a,[0,.47,.99,.69,.48,.12,.03],
            'lime',a*.85,rough=.35,bow=-1.27*j,hard=.14*j,tilt=.17,heat=1.13,dense=True)
    material(m,(10,-1),pi,length,54*a,3,'fire',.81*a,1.63,liquid=True)
    m.chip('Core',(32,0),-.08,55*a,7*a,'lime',a,1.36)
    m.light((24,0),44,.86,'lime',.33*a)

def scuttle(m,t):
    # Normal points out of the deck (+x before game rotation).
    a=fade(t,2,11)
    d=1-exp(-.44*t)
    m.shell('Pressure',(0,0),0,35+64*d,57*a,[.98,1,.69,.48,.18,.11,0],
        'fire',.89*a,rough=.38,hard=-.03,tilt=.28,dense=True)
    for i,s in enumerate((1,-1)):
        length=(31+78*d)*(1-.12*i)
        m.shell('Cinder',(2,0),s*1.38,length,19*fade(t,4,12),
            [.48,1,.52,.44,.21,.05],'lime',a,heat=1.1,rough=.39,bow=.42*s,hard=.13*s)
        m.chip('Core',(5,s*length*.44),s*1.49,length,8*a,'gold',fade(t,2,7),1.42)
        for k in range(5):
            m.ember('Splinter',(4,s*8),(3+5*sin(k*4.7+i)**2,(5+k*.89)*s),
                t-k%3,13+k,3+k%3,.0,.067,'rust' if k%2==0 else 'gold',.97,.27*s)
    material(m,(3,2),-.09,67,42*a,2,'lime',.84*a,1.2,liquid=True)
    m.light((14,0),62,1.86,'lime',.59*fade(t,1,9))

def pyre(m,t):
    # A short, ragged flame column. Growth starts at the actual foot of
    # the fire, with a denser hot centre and detached cooler upper tufts.
    a=fade(t,9,20)
    l=(.73+.26*unit(t/2))*122
    x=np.linspace(0,1,25)[:,None]
    y=np.linspace(-1,1,13)[None,:]
    turbulence=np.sin(x*13-t*.93)+.46*np.sin(x*21-t*.74+1.3)
    taper=(1-x**2.7)
    center=x*(5+4*turbulence)+y*x*1.4
    edge=np.sin(x*24-t*.84+y*3)
    width=(17.5+2*edge+2*turbulence)*taper*max(.06,a)**.67
    drift=max(t-9,0)*3.6
    X=center+y*width
    Y=-(x*l*(1+.08*np.sin(y*4+t*.6)+.052*y)+drift)
    heat=.24+.78*(1-np.abs(y))-.32*x+.13*turbulence+.21*edge*x
    alpha=np.clip(1.11-np.abs(y)**3+.45*edge*x,0,1)*a*np.clip(1.22-1.2*x,0,1)**.4
    col=tint('fire',heat) if m.mode!='bare' else [171,215,226]
    m.layer('Pressure','Temper').grid(X,Y,x*2-t*.19,y*.38+.49,col,alpha)
    material(m,(1,-2),-1.53,98,26*a,3,'lime',.76*a,.91,liquid=True)
    m.shell('Core',(1,-1),-1.57,70+9*sin(t),9*a,[.93,1,.6,.38,.04],
        'lime',a,rough=.38,heat=1.3,bow=.24*sin(t*.64))
    m.light((1,-20),36,1.56,'fire',a*.59)
    for i in range(4):
        m.ember('Splinter',(10*(-1)**i,-28-7*i),(.23+i*.24,-7.6+i*.4),t-i*3,
            11,3.1,-.18,.067,'lime',.87,.05)

blades={'Hone':(16,hone),'Draw':(17,draw),'Sever':(17,sever),
        'Plunge':(22,plunge),'Scuttle':(19,scuttle),'Pyre':(22,pyre)}
