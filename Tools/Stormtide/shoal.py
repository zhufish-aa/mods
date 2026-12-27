"""01 · bronze impact, sand under shear, freshly split salt.
The skimming wave rides the actual terrain. The trailing tongue is a low
rolling shoulder of sand. Its contact patch stays under the shot centre.
"""
import numpy as np
from math import cos,sin,pi,exp
from artillery import unit,fade,ramp,pigments,tint
from mineral import material

pigments.update({
    'copper':ramp('260f27 7a2718 d65b26 f4b44a fff1b9'),
    'calcite':ramp('172844 175675 0eadaf 91ebdc fcfbd9'),
    'silica':ramp('271927 56332f 9e6141 dca966 ffe6a2')
})
def ground(m,t):
    # A short skid that travels out of the compression point in real time.
    # The front loads first. At t=4 the hard grit coasts past the dust.
    a=fade(t,2,10)
    if a>0:
        m.shell('Pressure',(-9,-2),-1.08,11+9*(1-a),26*a,[.34,1,.89,.48,.0],
                'copper',a,rough=.19,hard=.08,heat=1.16)
        m.chip('Core',(1,-3),-.089,31+23*(1-a),7*a,'gold',a,1.13)
        m.light((0,-6),54,.64,'amber',.68*fade(t,1,6))
    for side in (-1,1):
        d=t if side<0 else max(0,t-.32)
        q=1-exp(-d*.18)
        x=q*53
        w=9+41*q
        h=11.5*fade(d,3,17)
        if h>.1:
            theta=0 if side==1 else pi
            start=((x-w)*side,-3.8)
            m.shell('Condensate',start,theta,w,h,[.0,.29,.61,.63,1,.53,.07],
                    'silica',.87*fade(d,4,16),bow=.38*side,tilt=-.13*side,seed=2*side,hard=-.13,rough=.17,heat=.74)
            material(m,start,theta,w,h*1.62,2,'silica',.53*fade(d,3,17),.6,bend=.51*side)
            m.chip('Vane',(x*side,-3),-.04*side,9+20*q,4.1*fade(d,0,10),
                   'gold',fade(d,2,11),1.09)
    for j,(vx,vy,w,k) in enumerate([(-5.4,-3.6,5,1),(6.3,-7.8,5.6,1),(-3.4,-6.5,4.3,3),
                                    (3,-5.3,3.8,3),(-8.1,-2.1,3.1,4),(7,-3.2,2.8,5)]):
        m.ember('Splinter',(vx*1.8,-3.9),(vx,vy),t-k,13 if abs(vy)>4 else 8,
                w,.53,.098,'silica' if j in (2,3,4) else 'amber',.98,.22*(-1)**j)

def shear(m,t):
    # The two contacts are opposed teeth. The bright width collapses as
    # the plates meet, but the bite keeps moving three more ticks.
    a=fade(t,2,9)
    q=1-exp(-.5*t)
    for s in (-1,1):
        base=(-10+q*4,s*(7-5*q))
        theta=-s*(.41-.25*q)
        m.shell('Pressure',base,theta,25+12*q,9*a,[.13,.84,1,.67,.13,.0],'copper',a,
                 heat=1.18,hard=-s*.058,rough=.091,seed=8*s,tilt=s*.18)
        m.chip('Core',(9+q*11,s*.5),-.074*s,13+21*q,3*a,'gold',a,1.28)
    m.light((6,0),31,.69,'copper',.6*a)
    for i,(x,y) in enumerate([(6.4,-1.3),(4,3.4),(3.4,-3.9)]):
        m.ember('Splinter',(9,0),(x,y),t-i,10-i,2.9,.13,.106,'amber',.98,.068)

def quartz(m,t):
    # A moving octahedral pressure point and a strip of evaporating brine.
    phase=t*pi/7
    back=-13+2.4*sin(phase)
    m.shell('Underwing',(back-15,0),0,-back+15,7,[0,.1,.33,.48,1,.0],'calcite',.66,
            rough=.21,bow=.13*sin(phase*.5),heat=.84,hard=-.16)
    material(m,(back-12,0),0,11-back,9,0,'calcite',.71,.95,liquid=True)
    m.shell('Pressure',(-9,-.5),0,17,15,[.18,.7,.98,.9,.18],'calcite',1,
            heat=1.02,rough=.053,seed=7,hard=-.06)
    m.chip('Core',(1,-1),-.3+.25*sin(phase),12.1,8.5,'calcite',1,1.18)
    m.chip('Vane',(-.83,-3.73),-.31,9+sin(phase),2.33,'vapour',1,1.11)
    m.light((0,0),18,1,'calcite',.43)

def spit(m,t):
    q=1-exp(-.48*t)
    a=fade(t,2,10)
    m.shell('Pressure',(-7+6*q,0),0,11+29*q,13*a,[.3,.92,.9,1,.51,.04],'calcite',a,
        hard=.13,rough=.13,heat=1.15)
    material(m,(3*q,0),0,15+24*q,15*a,1,'vapour',a*.77,1.26,liquid=True)
    m.chip('Core',(9+17*q,0),.02,20+27*q,5*a,'vapour',a,1.32)
    for j,angle in enumerate((-.72,.44,-.17)):
        m.ember('Cinder',(6,angle*6),(7*cos(angle),7*sin(angle)),t-j-1,8,3-j*.4,.11,.14,'calcite',.86,.1)
    m.light((9,0),33,.7,'calcite',.59*a)

def breaker(m,t):
    # Radius twelve, Y=12 at floor level. A blunt pressure ridge with a
    # flat dark underside and a single hard white plane facing the travel.
    q=pi*t/7
    u=np.linspace(0,1,15)[None,:]
    v=np.array([[0,.19,.46,.65,.81,.94,1]]).T
    x=u*44-31
    y=np.interp(u,[0,.12,.27,.5,.68,.81,.95,1],[1,3,6,10,18,22,17,5])
    n=np.sin(21*u-1.28*t+.43*v)+.41*np.sin(12*u-.86*t-2.1*v)
    lip=np.clip(.6+.35*np.sin(9*u-q*2),.32,1)
    x=x-5.7*v**1.48+1.29*v*n+1.95*(1-v)*(u>.78)
    y=12-v*(y+1.37*lip*n)
    level=.10+.19*v+.15*u+.107*n+.54*np.exp(-((v-.81-.034*n)/.104)**2)+.27*np.exp(-((u-.90)/.068)**2)
    c=tint('copper',level) if m.mode!='bare' else [178,202,225]
    m.layer('Pressure','Temper').grid(x,y,u-.046*t,v,c,unit(1)*np.clip(u*6,.22,1))
    material(m,(-30,5),-.17,37,13,2,'silica',.67,.68,bend=-.07)
    m.chip('Core',(7.2,-2),.79+sin(q)*.12,13,4.5,'gold',.99,1.12)
    m.shell('Mineral',(-20,10),-.26,29,10,[0,.31,.67,.88,1,.52,0],
            'silica',.83,heat=.92,bow=-.43,rough=.15,seed=4)
    m.chip('Core',(2,2+sin(q)),-.64,16,3,'gold',.98,1.09)
    m.chip('Vane',(-6+cos(q)*2,-4.5),-.43,15+sin(q)*3,3.38,'amber',.92,.94)
    m.chip('Splinter',(-14,9),-.02,32,4,'silica',1,.84)
    m.light((1,0),25,.72,'amber',.39)
    for k in (1,6,12,19,24):
        m.ember('Cinder',(-7,-6),(-4.4,-1.42-.54*sin(k)),t-k,9,
                2.6,.42,.068,'silica',.92,-.41)

shoal={
    'Seabed':(22,ground,('Sheared chip',1,(7,-2),(5.1,-4),1.12,.36,'ffca74',9,10,2,True),
                         ('Near tooth',2,(-13,-5),(-4,-2.8),.86,.31,'ffda92',8,9,2)),
    'Bite':(15,shear,('Incandescent filing',1,(9,0),(7,-2),.6,.14,'ffcb78',8,7,1,True)),
    'Quartz':(29,quartz),
    'Spit':(14,spit,('Cold fleck',1,(6,-1),(5,2),1,.29,'bde7ef',7,9,2)),
    'Breakwater':(29,breaker)
}
