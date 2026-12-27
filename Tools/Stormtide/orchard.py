"""08 • resin under pressure. A hard shell, a second mobile specular film,
slower flecks torn off the edge. Impact fragments lift out of the strike plane.
"""
from math import sin,cos,exp,pi,tau
import numpy as np
from artillery import ramp,pigments,fade,unit,tint
from mineral import material

pigments.update(resin=ramp('291326 7d2136 d53720 ff9417 fff7a9'),
                young=ramp('0c1a30 0c5046 0c9871 5ef3bc fffdda'),
                fibre=ramp('0c1324 271837 733e32 b6693a f6cf88'),
                humus=ramp('120f22 421e31 6c3237 9b5441 de9542'))

def pollen(m,t):
    # Tumbling seed. The reflection tracks the changing shell normal
    # while the underside remains deep red against forest and open sky.
    a=tau*t/14
    u=np.linspace(-1,1,16)[:,None]
    v=np.array([[-1,-.79,-.49,-.31,-.07,.14,.43,.69,.86,1.]])
    scale=np.sqrt(np.maximum(0,1-u*u))
    y=8.7*scale*v*(1+.043*np.sin(u*7+v*4+a))
    x=10.6*u+.53*scale*(1-v*v)*cos(a)
    lit=.37+.37*scale*(1-v*v)-.23*v+.13*np.sin(a*2+u*9+v)
    c=tint('resin',lit) if m.mode!='bare' else [157,171,183]
    m.layer('Underwing','Temper').grid(x,y,u*.5-.045*t,.52+.43*v,c,.99)
    material(m,(-8,0),.03,18,14,3,'resin',.78,.538,phase=1.8,liquid=True)
    u0=2.9*cos(a*.99)
    m.chip('Core',(u0,-3+sin(a)),.18*cos(a),12.1,4.1,'amber',.96,1.18)
    m.chip('Vane',(2.9,-5+.4*cos(a)),.3,5,1.7,'amber',1,1.45)
    m.shell('Pressure',(-34,1),.02,29,11,[0,.3,.24,.59,.92,1,.81,.08],
        'resin',.9,hard=-.11,rough=.24,heat=.78,bow=.09)
    m.ember('Splinter',(-6,4),(-2.89,1.01),t%7,7,2.35,.06,.054,'amber',.87)
    m.light((-1,0),20,1.16,'resin',.44)
def plant(m,t):
    k=1-exp(-.42*t)
    w=fade(t,2,8)
    m.shell('Pressure',(-7,0),0,26*k,26*w,[.08,.67,.89,1,.82,.33,0],
        'resin',w,rough=.38,heat=1.03,hard=.081,dense=True)
    m.light((0,0),32,.78,'amber',w*.48)
    for j in range(5):
        m.ember('Cinder',(2,j-2),(2.17+cos(j*4.31),1.79*(j-2)),t-j%3,10,
                4.2,-.28,.071,'fibre',.95,.24-.086*j)
def sprout(m,t):
    a=fade(t,2,14)
    # A compact shear across the soil. The live thorn has already passed
    # through it at t+3. Keep the opaque root itself clear above the bed.
    advance=1-exp(-.29*t)
    reach=22+35*advance
    m.shell('Underwing',(0,-reach*.5),pi*.5,reach,26*a,[0,.34,.24,.78,1,.62,.51,.19,0],
            'humus',.94*a,hard=.1,rough=.3,bow=-.28,heat=.68,dense=True)
    for j in [-1,1]:
        m.ember('Splinter',(0,j*8),(6.3,j*2.25),t-1.4,12,6.83,-.44,.11,'fibre',1,.21*j)
        m.ember('Cinder',(2,j*6),(5.3,j*2.49),t,9,3.3,-.48,.076,'amber',.98)
        x=12+44*advance
        h=fade(t,3,10)
        m.shell('Pressure',(3,j*7),j*.16,x,10*h,[.08,.54,.98,.73,.81,.41,0],'resin',h*.87,
                rough=.31,bow=.29*j,hard=-.05*j,heat=1.02)
    m.light((8,1),22,1.38,'amber',.57*a)
def bark(m,t):
    f=fade(t,1,7)
    m.chip('Core',(1,0),.09,33+28*unit(t/6),17*f,'resin',f,1.35)
    for j in range(8):
        u=.67*sin(2.67*j)
        dx=-2.4-4.82*cos(j*4.64)
        dy=(j-3.8)*1.91
        m.ember('Splinter',(0,(j-4)*.78),(dx,dy),t-j%3,11+2*cos(j),
            3.13+3.29*abs(u),.27,.082,'fibre',1,u)
        if j%2==0:m.ember('Cinder',(0,0),(dx*.69-1,dy),t-j%2,11,3.1,.32,.065,'resin',.96)
def shear(m,t):
    a=fade(t,2,9)
    k=1-exp(-.56*t)
    x=14+48*k
    m.shell('Underwing',(-7,0),.06,x,32*a,[.04,.52,.63,.95,.68,.97,.52,.09,0],
           'resin',.93*a,heat=.88,rough=.53,bow=.26,hard=-.16,dense=True)
    material(m,(0,0),.06,x*.9,26*a,3,'resin',a,.94,phase=5)
    m.chip('Core',(x*.4,-1),-.073,x,11*a,'gold',a,1.15)
    m.light((6,1),34,1.18,'amber',.69*a)
    for j in range(6):
        v=(j-2.5)*.29
        k=5+sin(j*1.7)
        m.ember('Splinter',(0,j-2),(k*cos(v),k*sin(v)),t-j%3,14,
                3+sin(j),.26,.076,'fibre',1,.17-j*.05)
def split(m,t):
    a=fade(t,1,8)
    k=1-exp(-.47*t)
    m.shell('Pressure',(-13,-1),-.05,24+69*k,26*a,[0,.92,1,.67,.33,.12,.05,0],
           'young',a,heat=1.18,rough=.31,bow=-.18,hard=-.09,dense=True)
    m.chip('Core',(9,0),.18,21+67*k,16*a,'amber',a,1.26)
    m.light((0,0),41,1.13,'young',a*.74)
    # In the plane of the hit the sap continues forward; dry timber
    # breaks off to the sides in larger, much slower chips.
    for i in [-1,1]:
        for j in range(3):
            vx=5.3-4.14*j
            vy=(6.9-1.52*j)*i
            m.ember('Splinter',(3,5*i),(vx,vy),t-j*.71,15+1.25*j,6.3-j,
                    .29,.071,'fibre',1,(.27+.06*j)*i)
            m.ember('Cinder',(0,2*i),(8.7+cos(j*2.1),i*(1+2*j)),t-j,
                    11,3.3,.071,.069,'young',.93)
def pound(m,t):
    k=1-exp(-.24*t)
    a=fade(t,3,18)
    # Project the dust back along two low fronts. Breaking up the upper
    # edge and bailing out early keeps the next ground warning visible.
    for j in [-1,1]:
        dist=(6+48*k)*j
        m.shell('Underwing',(-8,dist*.25),j*pi*.53,23+58*k,22*a,
            [0,.47,.39,.71,1,.71,.81,.52,.17,0],'humus',a*.84,
            heat=.8,bow=.27*j,hard=.18*j,rough=.4,dense=True)
        material(m,(-4,dist*.26),j*pi*.53,16+57*k,21*a,1,'humus',a*.67,.46,bend=.76*j,phase=2*j)
        for i in range(4):
            m.ember('Splinter',(-3,(1+2*i)*j),(-7.37+i*1.53,(3.01+i*1.3)*j),
                t-i%3,14+i,7.13-i,.18,.083,'fibre',1,.17*j)
            if i%2==0:m.ember('Cinder',(0,6*j),(-4.1+i,7.22*j),t-1,13,3,.34,.073,'resin',.88)
    core=fade(t,1,7)
    m.light((-7,0),45,1.13,'resin',.76*core)
    m.chip('Core',(-2,0),pi/2,48+33*k,17*core,'amber',core,1.33)
def graft(m,t):
    a=fade(t,2,11)
    k=1-exp(-.66*t)
    m.shell('Pressure',(-5,0),.03,12+32*k,21*a,[.23,.67,.91,1,.51,.32,0],
        'young',a,heat=1.16,rough=.22,bow=-.21,hard=-.11,dense=True)
    material(m,(0,0),0,31*k,16,0,'young',a*.81,.71,liquid=True)
    m.light((3,1),32,1.11,'young',a*.57)
    for j in [-2,-1,1,2]:
        m.ember('Cinder',(1,j),(6.96-1.54*abs(j),j*2.27),t-abs(j),13,3.6,-.31,.091,'young',1)
def knock(m,t):
    # Air squeezed past the working knuckle. The far and near edges
    # slide independently, but leave the bone and thumb uncovered.
    e=fade(t,8,17)*unit((t+1)/3)
    k=unit(t/10)
    for side in (-1,1):
        a=.04*side
        size=38+26*k+side*6
        reach=10+2*side
        h=8+side*2.7
        m.shell('Underwing',(reach-size,side*10),a,size,h*e,
               [0,.28,.51,.7,.43,.86,1,.5,0],'resin',.94*e,heat=1.16,
               hard=-side*.21,rough=.17,bow=side*.41,dense=True)
        material(m,(11-size*.76,side*10),a,size*.68,h*e,2,'gold',.73*e,1.3,bend=side*.67,phase=2*side)
    m.chip('Core',(10,1),1.32,16*e,5*e,'amber',e,1.14)
    m.light((7,-1),23,1.17,'resin',e*.51)

branches={
    'Knock':(19,knock,('Hot flecks',1,(1,-8),(-2,.24),1.45,.18,'fbb964',4,8,2,False)),
    'Plant':(15,plant),
    'Pollen':(29,pollen),
    'Sprout':(17,sprout),
    'Bark':(17,bark,('Spalled timber',1,(2,-2),(-3,.31),2.47,.23,'df843c',5,10,2,False)),
    'Shear':(18,shear),
    'SeedSplit':(21,split,('Split grain',0,(5,0),(4.2,-.2),2.87,.31,'acffce',6,14,3,True)),
    'RootFall':(22,pound,('Red loam',1,(-2,1),(-2,-.84),3.54,.31,'e9873d',6,13,3,False)),
    'Sap':(16,graft)
}
