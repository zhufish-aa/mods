"""09 • directional corona, falling pressure front, articulated hit and
solid sunstone wake. All lengths are in game pixels. The game, not a fixed
sprite, supplies the occluded beam length, heat location and horn position."""
from math import cos,sin,exp,tau,pi
import numpy as np
from artillery import ramp,pigments,tint,unit,fade
from mineral import material

pigments.update(obsidian=ramp('080b1b 1a1733 443167 9076b2 ede8cd'),
                coalrim=ramp('1b1020 540c25 ab262c f95a24 fff8a5'),
                dawn=ramp('36182a a44523 f49442 ffdf81 ffffee'),
                nightfall=ramp('1b1425 522344 84505f f29249 fffbd5'))

def down(m,t):
    # The air ionises against its shadow. Two sheets share the same edge,
    # the faster inner film carries bright fractures down to the impact.
    f=fade(t,8,17)
    if f<=0:return
    surge=(.86+.29*exp(-.68*(t-2)**2)-.18*exp(-.34*(t-5)**2))
    a=np.linspace(0,1,47)[:,None]
    # Live through frame 10. From 11 onward the source collapses
    # downwards into the receiver. Taper the leading cooling boundary.
    cut=unit((t-10)/7)
    a=cut*.86+a*(1-cut*.86)
    taper=np.interp(a,[0,.013,.045,.12,.88,.974,1],[.21,.77,1,1,1,.94,.82])
    taper=taper*np.clip(1-cut*8+13*(a-.86*cut),.04,1)
    feather=np.clip((a-.86*cut)*28,0,1)*np.clip((1-a)*42,0,1)
    feather=feather*unit((t-8)/4)+1-unit((t-8)/4)
    b=np.array([[-1,-.93,-.77,-.71,-.49,-.33,-.17,.06,.21,.37,.55,.68,.78,.92,1.]])
    pulse=38*a-1.57*t+3.7*b
    grain=.51*np.sin(pulse)+.25*np.cos(3*pulse)+.24*np.sin(4.6*pulse+11*a)
    fracture=1+.25*grain+.093*np.sin(4*pulse+.8*t)
    amp=np.interp(a,[0,.05,.19,.41,.78,.91,1],[1.33,1.1,.94,.83,.88,.92,1.32])
    phase=8.41*a+1.32*t
    amp=amp*taper
    y=26*amp*f*surge*b*(1+.49*(fracture-1)*b*b)+1.23*np.sin(phase)
    x=a*240+np.sin(17*a-t*.91)*(1-b*b)*5*a*(1-a)
    r=np.abs(b-.064*np.sin(phase+2*b))
    level=np.clip(.87-1.14*r**2+.14*grain+.11*np.sin(12*b+47*a-2*t),0,1)
    ink=[196,203,211] if m.mode=='bare' else tint('coalrim',level*.96)
    m.layer('Pressure').grid(x,y,a,b,ink,f*feather*np.clip((1.05-r)*4,0,1)*.9)
    hot=np.power(np.clip(.98-r,.01,1),.62)+.091*grain+.13*np.exp(-13*r*r)
    ink=[231,237,246] if m.mode=='bare' else tint('dawn',hot)
    m.layer('Core','Temper').grid(x,y*.8,a-.131*t,b*.47+.5,ink,np.clip((1.11-r)*4,0,1)*f*.95*feather)
    if m.mode!='bare':
        detail=np.clip((.56+.7*grain+.25*np.sin(pulse*1.9))*f,0,1)
        m.layer('Undercurrent','Rill',2).grid(x,y*.81,a-.073*t+.015*grain,.47*b+.5,
             tint('dawn',detail),detail*(1-b*b)*.44*feather)
    if m.mode=='full':
        m.layer('Air','Flat',2).grid(x,y*2.24,a,b,[250,107,36],.28*f*feather*(1-b*b)**2)
    for side in (-1,1):
        lane=(.56+.133*np.sin(11*a-.97*t+.36*side)+.043*np.sin(32*a-1.92*t))*side
        phase=18*a-1.79*t+2.87*side
        core=26*f*surge*amp*lane
        speed=.51+.49*np.sin(phase+2*np.sin(6*a+.1*side))
        width=np.maximum((1-b*b)*(1.1*speed-.07),0)
        ice=tint('dawn',.47+.56*speed-.19*b) if m.mode!='bare' else [196,203,211]
        m.layer('Vane','Rill',2).grid(x,core+(2.3+speed)*b,a-.097*t,b*.48+.5,ice,f*width*.89*feather)
    for j in range(8):
        age=(t+2*j)%8
        x=(23.4*j+t*11)%225
        if x<cut*214:continue
        k=(-1)**j
        m.ember('Cinder',(x,15*k),(6.41+k,1.2*k),age,8,2.84,.007,.12,'dawn',f)

def weld(m,t,sign,scale):
    # At the two boundaries the light runs across the contact surface,
    # not out along the beam. Keep the two ends of the column unobscured.
    a=np.linspace(-1,1,19)[:,None]
    b=np.linspace(-1,1,8)[None,:]
    q=fade(t,1,10)
    if q<.02:return
    radius=scale*(15+23*(1-exp(-.49*t)))
    band=np.clip(1-a*a,0,1)
    flicker=np.sin(21*a-t*1.146+3*b)
    y=a*radius
    x=sign*(b*(7-2*abs(a))+3+1.94*flicker+2*a*a)
    e=band**.71*np.maximum(0,1-b*b)*q
    colour=tint('dawn',.68+.11*flicker+.24*e) if m.mode!='bare' else [236,237,251]
    m.layer('Core','Temper',2).grid(x,y,a*.5+.5,b*.5+.5,colour,.93*e)
    # Hot gas is stretched in opposite directions along either exposed
    # lip. The same speed field feeds the few escaping embers.
    for side in (-1,1):
        elapsed=t-(1 if side>0 else 0)
        if elapsed<0:continue
        g=fade(elapsed,2,10)
        l=(9+scale*26*(1-exp(-.53*elapsed)))
        m.shell('Vane',(0,side*9),side*(pi*.5-sign*.32),l,
            8.7*g,[.69,.93,.88,.51,.58,.26,.04],'dawn',g*.78,
            hard=.24*side,rough=.32,heat=1.34,bow=-sign*.27*side,seed=side)

def umbra(m,t):
    q=fade(t,1,8)
    weld(m,t,1,.88)
    m.light((0,0),29,1.29,'dawn',.46*q)
    for j in range(6):
        angle=(-1)**j*(.43+.19*j)
        v=4.73+1.67*cos(j*5.72)
        m.ember('Splinter',(4,6*(-1)**j),(v*cos(angle),v*sin(angle)),t-j%3,12+j%3,
            3.6-j%3,.08,.089,'dawn' if j%2==0 else 'coalrim',.88,.052-j*.02)

def vent(m,t):
    # Exhalation as the plate opens. The turbulent root drops out seven
    # frames before the glitter from the hinge.
    a=fade(t,1,10)
    f=1-exp(-t*.39)
    m.shell('Pressure',(-3,0),-.04,14+42*f,31*a,[.49,1,.63,.83,.47,.53,.13,0],
        'nightfall',a*.87,bow=-.18,hard=.26,rough=.46,heat=1.04,dense=True)
    material(m,(3,-3),-.09,46*f,23*a,3,'dawn',a,.73)
    m.chip('Core',(12,-1),.16,41+14*f,8.1*a,'gold',a,1.31)
    m.light((0,0),33,.92,'dawn',.62*a)
    for j in range(4):
        m.ember('Cinder',(-2,j-2),(5.13+1.8*cos(j*2.3),1.89*(j-1.61)),t-j*.86,11,
            3.63-j*.28,.13,.08,'dawn',1)
def fleck(m,t):
    angle=sin(t*tau/14)
    m.shell('Underwing',(-35,-1),-.03,31,14,[0,.38,.14,.61,.92,.71,.03],
         'coalrim',.91,rough=.21,heat=.89,bow=.11*angle,hard=.11)
    m.chip('Vane',(-2,0),.18*angle,22,14,'obsidian',1,.89)
    m.chip('Core',(1,-2),.21*angle,14,8,'dawn',1,1.32)
    m.chip('Core',(-4,3),-.19,10,4,'coalrim',1,1.21)
    m.ember('Cinder',(-2,4),(-3.59,.81),t%7,7,2.77,-.11,.11,'gold',.88)
    m.light((0,-1),18,1.07,'dawn',.51)
def crack(m,t,cold=False):
    # x is the attack axis, so the broken shell ejects material in the
    # negative x hemisphere. Gravity is down towards the shell again.
    weld(m,t,-1,1.2)
    m.light((-3,0),35,1.47,'dawn',.53*fade(t,2,11))
    for j in range(10):
        ang=(j-4.5)*.33
        v=7.21+2.94*cos(1.61*j)
        dx,dy=-v*cos(ang),v*sin(ang)
        m.ember('Cinder',(-5,j-5),(dx*1.24,dy*1.32),t-j%3,13,
                3.2+j%2,.14,.082,'dawn',1)
        if j%2 or cold:
            age=t-j%4
            if age<0:continue
            d=(1-exp(-.09*age))/.09
            x=d*dx+.17*age*age
            y=j-5+d*dy
            z=.17*age*(1 if j%2 else -1)-ang
            k=fade(age,8,18)
            m.chip('Splinter',(x,y),z,11+(j%4),8.71-j%3,'obsidian',k,.82)
            m.chip('Vane',(x-1,y-1),z+.22,8,3.5,'dawn',k*.9,1.03)
def breakplate(m,t):
    crack(m,t,True)
    if t>5:
        # Cold blue edges separate the hot chips from the solar beam.
        for j in (-1,1):
            age=t-5
            r=5*(1-exp(-age*.26))
            m.ember('Splinter',(0,r*j),(-4.37,6.64*j),age,16,8,.29,.084,'obsidian',1,.23*j)
            m.ember('Cinder',(-1,r*j),(-5.12,4.31*j),age,14,3.1,.15,.11,'dawn',1)
def breach(m,t):
    crack(m,t)
def land(m,t):
    k=1-exp(-.39*t)
    a=fade(t,3,17)
    core=fade(t,1,7)
    for i in (-1,1):
        x=12+61*k
        m.shell('Pressure',(-4,-i*4),i*1.701,x,32*a,[.56,.92,.63,1,.76,.29,.51,.06,0],
            'nightfall',a*.87,bow=i*.25,hard=i*.15,rough=.42,heat=.81,dense=True)
        material(m,(-3,i*3),i*1.75,x,19*a,3,'coalrim',a*.76,.95,bend=.49*i,phase=3*i)
        for j in range(4):
            v=2.83+2.16*j
            m.ember('Splinter',(-4,i*3),(-7.2+j*1.63,i*v),t-j%3,15+j%2,6-j*.71,.12,.076,'obsidian',1,.17*j)
            m.ember('Cinder',(-4,i*2),(-6.13+j,i*1.32*v),t-1,13,2.93,.37,.088,'dawn',1)
    m.chip('Core',(-5,1),1.64,50+83*k,12*core,'dawn',core,1.33)
    m.light((-2,-1),48,1.13,'dawn',core*.86)

def stone(m,t):
    # Two granular streams peel over a rolling ingot, never over its face.
    for i in (-1,1):
        width=19+5*sin(.87*t+1.78*i)
        m.shell('Underwing',(-68,i*9),i*.14,66,width,[0,.27,.06,.64,.45,1,.72,.51,0],
             'coalrim',.91,heat=1.19,rough=.41,hard=-.08*i,bow=.19*i,seed=1.7*i,dense=True)
        m.ember('Cinder',(-17,i*13),(-5.92,i*1.56),(t+4*i)%11,11,4.12,.05,.058,'dawn',.97)
        material(m,(-59,i*12),i*.08,56,17,2,'dawn',.79,1.2,bend=.32*i,phase=i*2,liquid=True)
    m.light((-12,0),46,.88,'coalrim',.54)
def scoop(m,t):
    f=1-exp(-.37*t)
    a=fade(t,2,11)
    m.shell('Pressure',(-4,-3),.03,23+80*f,29*a,[.3,.7,.55,1,.64,.39,.05,0],
          'coalrim',.91*a,rough=.24,bow=-.37,hard=-.05,heat=1.18,dense=True)
    material(m,(-2,-2),0,19+74*f,26*a,1,'dawn',a,.87,bend=-.74)
    m.chip('Core',(17+16*f,-8),-.061,27+69*f,10*a,'gold',a,1.23)
    for i in range(5):
        m.ember('Splinter',(1,i-3),(10.61-2.43*sin(i*2),i*1.47-4.13),
                t-i%2,13+i%3,4,.14,.08,'dawn' if i%2 else 'obsidian',1,.043+.057*i)
    m.light((4,-4),36,.88,'dawn',.68*a)

sunlight={
 'Umbra':(19,umbra,('Molten edges',1,(2,-1),(2.6,.12),3.16,.18,'fbac63',4.6,11,3,False)),
 'Zenith':(18,down),
 'Flareout':(21,land,('Glowing shale',0,(-3,1),(-3.73,.63),3.3,.24,'ef8d37',5,14,3,False)),
 'Breach':(23,breach),
 'Fleck':(29,fleck),
 'Chaff':(16,vent),
 'Kilnstone':(31,stone),
 'Scoop':(18,scoop,('Shaved scales',0,(8,-7),(5.68,-.14),2.73,.21,'ffc361',4,11,3,True)),
 'Breakshell':(26,breakplate,('Slag',2,(0,2),(-3,-1),4.31,.33,'ffd383',6,14,5,True))
}
