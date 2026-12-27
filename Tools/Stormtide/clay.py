"""04 · dense, opaque porcelain, thin running glaze and brittle fractures."""
from math import exp,pi,sin,cos
import numpy as np
from artillery import pigments,ramp,tint,unit,fade
from mineral import material

pigments.update(
    cobalt=ramp('0b112d 12317e 236cca 94e2fc fffff2'),
    ceramic=ramp('10162c 273566 656bb4 cbd8ff fffff6'),
    kiln=ramp('210d22 742330 e34b05 ffb237 fffddd')
)

def frit(m,t):
    # Opposed faces with different bevels. The edge light travels along
    # the ridge, the silhouette remains legible throughout the camera pass.
    u=np.linspace(0,1,17)[:,None]
    v=np.array([[-1,-.81,-.56,-.40,.09,.20,.86,1]])
    k=t*pi/14
    r=np.interp(u,[0,.24,.36,.57,.81,1],[0,4.7,5.6,6.7,3.6,0])
    x=29*u-18+.73*v-.5*np.cos(k)*u*(1-u)*v
    y=v*r+.77*np.sin(k+5*u)*(1-u)**2
    burn=.21+.15*u+.47*(v<.2)-.21*(v<-.41)+.36*(v<-.8)+.13*np.sin(k*3-u*5)
    m.layer('Pressure').grid(x,y,u,v,tint('cobalt',burn) if m.mode!='bare' else [109,150,175],1)
    material(m,(-15,-1),-.062,23,10,2,'cobalt',.72,.65,phase=2)
    m.chip('Core',(1.7+2.1*sin(k*2),-.55),.102,16,4,'ceramic',.97,1.02)
    m.chip('Vane',(-10+4*cos(2*k),-3.9),-.29,9,2.6,'kiln',1,1.13)
    m.light((1,0),19,.79,'cobalt',.55)

def fireclay(m,t):
    k=t*pi/14
    m.shell('Underwing',(-23,0),.05,33,14,[0,.36,.58,.69,1,.91,.33,0],
        'kiln',.84,hard=.22,heat=.74,bow=-.24,run=.26,rough=.18,dense=True)
    m.chip('Pressure',(-.64,0),-.05,24.5,16,'kiln',.99,.91)
    material(m,(-11,-1),.02,19.8,12.7,1,'kiln',.93,.91)
    m.chip('Core',(1.9,-1.4),.02,14,7+2*cos(2*k),'amber',1,1.25)
    m.chip('Core',(-6+2*cos(k),4.5),-.26,10.8,3.4,'ceramic',1,1.02)
    m.light((1,-1),26,.71,'kiln',.81)

def slip(m,t):
    a=fade(t,1,9)
    q=1-exp(-.27*t)
    m.chip('Core',(8+13*q,0),.014,24+29*q,12*a,'amber',a,1.23)
    m.light((5,0),48,.69,'kiln',.68*a)
    for sign in [-1,1]:
        f=fade(t,4,13)
        m.shell('Pressure',(-2+10*q,sign*4*q),sign*.25,26+15*q,9*f,[.32,.84,1,.96,.41,.01],
            'cobalt',f,hard=.08,heat=.99,bow=-sign*.45,rough=.17,seed=.71*sign)
        m.ember('Splinter',(6,0),(5.2+sign,2.9*sign),t-(sign+1),13,4.7,.21,.165,'ceramic',1,.19*sign)

def land(m,t):
    f=fade(t,4,15)
    for s in (-1,1):
        x=1-exp(-.32*t)
        angle=0 if s==1 else pi
        m.shell('Condensate',(s*15*x,-3),angle,11+26*x,12*f,[0,.67,1,.79,.58,.6,.1],
            'ceramic',.69*f,bow=-s*.64,hard=.08,rough=.21,heat=.64,seed=3*s)
        m.chip('Core',(12*s*x,-2),.05,45,6*f,'kiln',fade(t,1,8),1.12)
        for k,(vx,vy,w) in enumerate([(3.3,-4.1,5),(6.1,-2.9,3.4),(5.3,-5.2,3.2)]):
            m.ember('Splinter',(10*s,-1),(s*vx,vy),t-k-(s+1),13,w,.67,.12,'ceramic',.91,s*.32)
    m.light((0,-2),44,.39,'ceramic',.53*f)

def craze(m,t):
    # Damaged chest plate. A few large, dark-backed pieces first, then
    # hot gold inlay released by the same break.
    a=fade(t,2,9)
    q=1-exp(-.36*t)
    m.light((0,0),57,.81,'kiln',a*.75)
    m.chip('Core',(5,0),.04,36+32*q,21*a,'kiln',a,1.31)
    m.chip('Core',(-3,-2),-.89,31+24*q,8*a,'amber',a,1.23)
    for j,(p,x,y,vx,vy,r) in enumerate([
            (.67,9,-6,5,-6.2,10),(-.43,4,1,6,2,8),(-1.14,0,5,1.8,5.86,10.2),
            (.23,-6,-2,-4,-2,5),(.23,7,-8,-1,-6.7,8),(.4,-5,4,-2,4,6.3)]):
        age=t-j%3
        if age<0:continue
        dist=(1-exp(-age*.136))/.136
        k=fade(age,8,19)
        ax=x+vx*dist;ay=y+vy*dist+.11*age**2
        z=p+.32*age*(-1)**j
        m.chip('Pressure',(ax,ay),z,r*1.63*k,r*k,'cobalt',k,.93)
        m.chip('Vane',(ax,ay),z,r*1.52*k,r*.39*k,'ceramic',k,1.18)
        m.ember('Cinder',(x,y),(vx*1.6,vy*.76),age-3,12,2.63,.115,.18,'kiln',.94,.04)
    material(m,(-16,0),0,52,38*a,1,'kiln',a,.72)

def cobalt(m,t):
    # Fracture rises in the direction of propagation. The edge tracks the
    # actual 14 x 57 movement; the bottom remains buried during withdrawal.
    h=unit((t+1)*.32)*unit((12-t)*.31)
    if h>.01:
        u=np.linspace(0,1,23)[:,None]
        v=np.array([[-1,-.88,-.69,-.58,-.08,.19,.23,.7,.84,1]])
        r=np.interp(u,[0,.18,.34,.54,.92,1],[11,13,10,9,4,0])
        x=14*u*h+r*v+3*u*(1-u)
        y=-58*u*h+4*v*(1-u)
        z=.3+.33*(v>.18)+.27*(v>.83)-.20*(v>.24)+.17*u+.12*np.sin(4*u-.61*t+.3*v)
        m.layer('Pressure').grid(x,y,u,v,tint('cobalt',z) if m.mode!='bare' else [92,113,177],.99)
        material(m,(1,-2),-1.34,54*h,18,2,'cobalt',.72,.8,bend=-.27)
        m.chip('Core',(4+5*h,-34*h),-1.34,52*h,3.7,'ceramic',1,1.14)
        m.chip('Vane',(9,-14*h),-1.18,22*h,1.88,'kiln',1,1.12)
        m.light((8,-8),34,.75,'cobalt',.64)
    for j,(x,y,w) in enumerate([(-3.45,-5.8,5.3),(4.71,-6.8,6),(-1.88,-8.4,3.9),(3.1,-5.4,4.1)]):
        m.ember('Splinter',(x*1.81,-5),(x,y),t-j%2,14,w,.74,.17,'ceramic',1,.21*(-1)**j)
        m.ember('Splinter',(x*1.5,-17),(x,-2.7),t-8-j,8,w*.87,.66,.21,'cobalt',1,.27)

def enamel(m,t):
    a=fade(t,3,13)
    q=1-exp(-.23*t)
    m.shell('Pressure',(-19-33*q,0),-.044,48+36*q,26*a,[0,.63,.74,1,.87,.12],
            'cobalt',a*.88,hard=-.13,heat=.84,rough=.192,bow=.46,dense=True)
    material(m,(-20-24*q,0),-.04,56+21*q,23*a,1,'cobalt',a*.8,.67)
    m.chip('Core',(-7-18*q,1),-.019,24+56*q,9*a,'amber',a,1.15)
    for i,(x,y) in enumerate([(-9,2.76),(-4,-4),(-7.1,-2.39),(-6,1)]):
        m.ember('Vane',(-4,0),(x,y),t-i,12,4.14,.17,.078,'ceramic',.86,(-1)**i*.11)

porcelain={
    'Frit':(29,frit),'Fireclay':(29,fireclay),
    'Slipcast':(15,slip,('Chip',1,(5,-1),(5.8,-1.8),.44,.21,'ffda91',9,9,2,True)),
    'Stonejaw':(17,land),
    'Craze':(23,craze,('Flying inlay',1,(1,1),(4,-3.3),1.4,.24,'fff1c0',6,14,3,True)),
    'Cobalt':(20,cobalt,('Loose edge',2,(5,-15),(1,-5.4),1.7,.32,'b7caff',8,10,2)),
    'Enamel':(16,enamel)
}
