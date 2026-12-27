"""05 • Fracture of a basalt plug and the finite longitudinal flame front."""
from math import cos,sin,exp,pi
import numpy as np
from artillery import tint,unit,fade,ramp,pigments
from mineral import material

pigments.update(basalt=ramp('0d1120 29213a 753332 e48a36 ffb940'),
                coke=ramp('170f18 7c1616 d83806 fe980b fff2ab'),
                furnace=ramp('421021 a51b10 ef4b0b fda90f fff5b5'))

def breath(m,t):
    # A short white throat and an increasingly turbulent red-orange envelope.
    # Density peaks advect. The dark valleys must survive on a bright coast.
    u=np.linspace(0,1,54)[:,None]
    v=np.array([[-1,-.92,-.81,-.63,-.48,-.28,-.11,.09,.25,.45,.68,.82,.94,1]])
    end=np.interp(u,[0,.035,.12,.27,.52,.79,.86,.97,1],[.24,.41,.50,.78,.88,1,.84,.73,.02])
    a=u*17-1.36*t+1.4*v
    b=u*28-.89*t+v-.25
    high=u*67-t*2.16-3.97*v
    c=.41*np.sin(a)+.26*np.sin(b)+.19*np.sin(1.86*b-.33*t)+.138*np.sin(high)
    spine=np.sin(11*u-.72*t)*u*3.1
    pressure=(1+c*(.27+.23*u))
    y=29*end*v*pressure+spine
    x=260*(u+.067*u*(1-u)*(.41*np.sin(a)-.49*v*v))
    heat=.23+.58*(1-v*v)-.14*v+.13*c+.12*np.sin(1.21*b+2.5*v)
    opacity=np.clip((1.058-np.abs(v))*5,0,1)*np.clip(.98+.31*c,.24,1)
    m.layer('Pressure').grid(x,y,1.37*u+.23*v-.045*t,1-v*v,
        [122,134,145] if m.mode=='bare' else tint('coke',heat),opacity)
    # The dense core is cut by cooler pockets from the two fast shear
    # layers. Leave a narrow continuous spine to locate the hit volume.
    r=np.interp(u,[0,.06,.19,.62,.81,.99,1],[.09,.78,.96,1,.76,.22,.08])
    center=spine+.23*y*np.sin(.54*a)+.8*np.sin(b)+.3*np.cos(a)
    w=(16+2*np.sin(b))*(1+.36*c)
    x=260*(u+.079*u*(1-u)*(.49*np.sin(a)-.63*v*v))
    y=center+v*w*r
    local=.68+.33*(1-v*v)-.21*u+.136*np.sin(1.11*a-v*1.6)+.12*c
    # A hot-gas mask only adds light. A multiplicative mineral pass here
    # leaves a cold grey filament along the flame on the WebGL backend.
    a1=np.clip((1.04-abs(v))*3.41,0,1)
    m.layer('Pressure').grid(x,y,u,v,[190,204,211] if m.mode=='bare' else tint('furnace',local),a1*.84)
    if m.mode!='bare':
        uv=.14+.62*u-.074*np.sin(t*.71+u*1.57)+v*.039
        m.layer('Mineral','Patina',2).grid(x,y*1.26,uv,.872+.092*v+.019*c,
          tint('heat',.51+local*.32),a1*.47)
        m.layer('Undercurrent','Rill',2).grid(x,y*.91,u-.074*t,.49+.399*v+.091*c,
            tint('amber',local),.34*a1*np.clip(.28+.59*np.sin(b),0,1))
    # Detached tongues begin only on compressed portions of the jet.
    for i,(s,a0,f,dt) in enumerate([(1,11,13,12),(-1,8,17,9),(-1,43,17,8),(1,87,12,10),
                                 (1,62,17,7),(-1,91,13,9),(-1,36,15,10)]):
        age=(t+i*4)%dt
        q=age/dt
        alpha=sin(pi*q)**.72
        px=a0+age*f
        d=s*(5+a0*.091+13*q*q)
        m.shell('Vane',(px,d),s*(.16*q-.03),21+alpha*(21+i),alpha*(12+i),
                [.0,.87,.76,1,.61,.67,.13,.0],'heat',.99*alpha,heat=1.,bow=.74*s,
                rough=.26,run=.27,seed=i*.43,hard=.152*s)
        if i%2==0:m.ember('Splinter',(px,d),(5+q,3*s),age*.7,10,4.1,.046,.03,'amber',alpha)
    # Fast, narrow, broken white knots, offset from the slower outer mass.
    for i in range(3):
        q=((t+i*3.91)%11)/11
        head=10+196*q
        width=8+4*sin(q*pi)
        m.shell('Core',(head,spine[int(q*51),0]),.024,28+22*q,width,
                [.05,.41,.64,1,.81,.49,.07],'amber',.96*sin(pi*q)**.61,
                heat=1.19,bow=-.29,rough=.23,run=.37,seed=i+1.8)
    m.shell('Core',(-9,0),0,57+12*sin(t*1.42),20,[0,.81,1,.55,.74,.24,.08],
            'amber',1,heat=1.23,rough=.21)
    m.light((16,-1),47,.92,'heat',.55)
    m.light((212,-2),57,.90,'heat',.33)

def coal(m,t):
    # Dense, dark moving clast with a bright fissure on its forward face.
    k=t*pi/7.
    r=1+sin(k)*.12
    m.shell('Condensate',(-21,1),-.057,27,12*r,[.04,.48,.39,.89,1,.24,0],'coke',.86,heat=1.,rough=.26)
    m.chip('Pressure',(0,0),-.16,17.8,18.5,'basalt',1,.66)
    m.chip('Pressure',(1,-1),.30,13,12,'heat',1,1.02)
    material(m,(-7,0),.05,16,13,2,'furnace',.81,.57)
    m.chip('Core',(3+.56*cos(k),.8*sin(k)),-1+.17*sin(k),12,6,'amber',1,1.12)
    m.chip('Vane',(-1.8,3),.05,6,4,'basalt',1,.65)
    m.light((0,-1),23,.83,'heat',.72)

def scale(m,t):
    q=1-exp(-.21*t)
    a=fade(t,1,10)
    m.shell('Underwing',(-13*q,-1),.033,19+36*q,10*a,[0,.5,.93,1,.35,.07],'coke',.80*a,heat=.87,rough=.22)
    m.chip('Core',(4+21*q,.3),.04,15+18*q,4*a,'amber',a,.96)
    for i,s in enumerate((-1,1)):
        m.ember('Splinter',(2,s*3),(3.1+i,1.31*s),t,10,4,.14,.13,'basalt',1,.43*s)

def mouth(m,t):
    a=fade(t,2,12)
    q=1-exp(-.32*t)
    m.shell('Underwing',(-9,0),0,27+61*q,37*a,[.33,.85,.91,1,.82,.60,.76,.41,0],
            'coke',a,heat=1.,rough=.25,dense=True)
    for i in [-1,1]:
        m.shell('Pressure',(-5,0),.241*i,14+45*q,(25-i*3)*a,[.3,.99,.84,.47,.56,.02],
                'heat',a,heat=1.,rough=.3,bow=i*.23,seed=.4*i)
    material(m,(-9,-2),.034,14+39*q,32*a,2,'heat',a,.79)
    m.chip('Core',(14*q+4,0),.01,47+38*q,22*a,'amber',a,1.19)
    m.light((14,0),54,.87,'gold',.84*a)

def warning(m,t):
    x=min(t,22)
    q=unit(x/18)
    for s in [-1,1]:
        m.chip('Pressure',(-3,s*11),pi/2,25+26*q,9,'coke',.97,.87+.21*q)
        m.chip('Core',(-3,s*(13+6*q)),pi/2,21+25*q,5,'amber',.95,.82+.32*q)
        i=(t+3*s)%11
        m.ember('Vane',(0,s*17),(2.7,.92*s),i,9,4,.21,.13,'heat',.90,-.32*s)
    m.light((4,0),37,1.32,'heat',q*.64)

def harrow(m,t):
    k=2*pi*t/14
    # Leading clinker and folded shovel of fire. It contacts the floor
    # along y = +12. The rear edge breaks into sliding chips of crust.
    m.shell('Underwing',(-48,9),-.114,58,23,[0,.5,.37,.76,.84,1,.9,.3,0],
            'coke',1,heat=.98,rough=.28,bow=-.29,dense=True,hard=-.19)
    m.chip('Pressure',(-1,0),-.63,29,29,'basalt',1,.68)
    material(m,(-25,5),-.35,37,18,2,'heat',.89,.59)
    m.chip('Core',(3.5,2),-.61+.051*cos(k),24,9,'amber',1,1.1)
    m.chip('Core',(-7,8),-.09,26,5.5,'furnace',1,1.1)
    for i in range(2):
        m.ember('Vane',(-7,1),(-3,-3+i),(t+i*6)%11,10,6,.29,.04,'coke',1,.44)
    m.light((-5,2),41,.73,'coke',.49)

def vent(m,t,force):
    # Shock breaks a single clast into rough, expanding pieces. Gravity
    # separates the dark ejecta from the hot core during the next 10 ticks.
    a=fade(t,3,16)
    q=1-exp(-.27*t)
    u=np.linspace(0,1,19)[:,None]
    v=np.array([[-1,-.9,-.6,-.21,.07,.31,.53,.8,1]])
    r=(.7+.29*np.sin(3.4*u))
    r=r*(.64+.36*np.sin(pi*u)**.66)*np.clip((1-u)*7,.0,1)
    dx=63*q+10
    x=(u+u*(1-u)*(.26*np.cos(11*u+v*4+t*.21)-.34*v*v))*dx-10
    y=(v*r*(1+.23*np.sin(20*u-v*4.42+t*.66))*(17+q*29)+6*np.cos(11*u+t*.51)*u)
    shade=.59+.46*(1-v*v)-.36*u+.13*np.sin(v*4+25*u-t)-.072*v
    m.layer('Pressure').grid(x*force,y*force,u,v,
        tint('coke',shade) if m.mode!='bare' else [183,207,220],a*np.clip((1.14-np.abs(v))*3,0,1))
    material(m,(-8,-1),-.11,(28+33*q)*force,(32+26*q)*force,2,'heat',.96*a,.46,bend=.18)
    inner=fade(t,1,7)
    m.shell('Core',(-15,1),.01,(40+35*q)*force,36*force*inner,[.04,.81,.97,1,.83,.44,.0],
            'gold',inner,heat=1.31,bow=-.16,rough=.17)
    m.light((7,0),57*force,1.03,'heat',a*.83)
    m.light((16,1),53*force,.91,'amber',.91*inner)
    for i,(x,y,w) in enumerate([(6,3,9),(5,-5,11),(9,1,9),(2,7,8),(6,6,6),(12,-3,6),(3,-7,10)]):
        if i>3 and force<1:break
        z=i%4
        m.ember('Vane',(x,y),(x*force,y*force),t-z,16,w,.27,.12,'basalt',1,-.15+.072*i)
        m.ember('Splinter',(x,y),(x*force,y*force),t-z+.22,12,w*.45,.27,.14,'heat',1,-.19+.084*i)

def returnblast(m,t):vent(m,t,.82)
def throat(m,t):vent(m,t,1.23)

caldera={
    'Kilnfire':(30,breath), 'Coal':(29,coal),'Scales':(12,scale),
    'Firemouth':(14,mouth,('Shaken free',0,(9,-2),(7.3,-.38),1.71,.21,'fec973',7,10,3,True)),
    'Flashpoint':(24,warning),'Harrow':(29,harrow),
    'Backdraft':(19,returnblast,('Sintered grit',1,(0,0),(6.4,1.2),2.44,.19,'ffc973',9,13,4,True)),
    'Throat':(23,throat,('Rupture',1,(1,1),(5.9,.1),3.1,.079,'ffbe54',7,14,5,True))
}
