"""06. Solid, turning ice with a dark face and a second, oblique fracture.
Separate mats for the inside of the crystals and the powder on the ground.
"""
from math import cos, sin, pi, exp, atan2
import numpy as np
from artillery import pigments,ramp,tint,unit,fade
from mineral import material

pigments.update(frost=ramp('090f32 153773 127fc3 70edff eefbff'),
                rime=ramp('0b1c4b 4251a6 6892e3 c9e5ff fffcf5'))

def stone(m,x,y,k,d,w,alpha,spin=0,tip=0):
    if alpha<.01:return
    # Split faces on a hard ridge. One corner occludes a trapped layer
    # of air as the fracture turns past the light.
    u=np.array([[0,.23,.51,.84,1],[0,.17,.58,.86,1],[0,.26,.63,.74,1],
        [0,.26,.63,.74,1],[0,.16,.49,.84,1],[0,.25,.54,.81,1]])
    v=np.array([[0,-.27,-.50,-.19,0],[0,-.25,-.41,-.15,0],[0,-.12,-.06,-.03,0],
        [0,-.12,-.06,-.03,0],[0,.29,.35,.151,0],[0,.36,.42,.19,0]])
    angle=spin+m.t*.39
    ridge=(.17*sin(angle))*4*u*(1-u)
    v=v+ridge*(1.0-abs(2*v))
    p=(u-.52)*d
    q=w*v*(1.22-.58*tip*u)
    hue=.5+np.array([[-.26],[.20],[.43],[-.16],[-.32],[.03]])+.11*np.cos(angle-u*5)+.17*(u-.4)
    hue+=.11*(np.sin(v*17-2*u+angle))
    c=[159,178,207] if m.mode=='bare' else tint('frost',hue)
    m.layer('Pressure').grid(x+p*cos(k)-q*sin(k),y+p*sin(k)+q*cos(k),u,v,c,alpha)
    p0=(x-.34*d*cos(k),y-.34*d*sin(k))
    material(m,p0,k,.74*d,.76*w,1,'rime',alpha*.69,.67,bend=-.14)
    shine=.52+.47*cos(1.72*angle)
    m.chip('Core',(x+.11*d*cos(k),y+.11*d*sin(k)),k-.07,d*(.21+.42*shine),
           (1.2+.87*shine)*min(1,d/10),'vapour',alpha,.98+shine*.49)

def rime(m,t):
    # Streamwise compression in the pointed hail. Long axis stays on
    # the launch vector, the inner refraction slides against the motion.
    a=2*pi*t/14
    m.shell('Vane',(-39+4*cos(a),1),-.02,38,11,[0,.15,.42,.34,.77,1,.54,0],
            'frost',.66,hard=-.19,bow=-.14,heat=.93)
    stone(m,-2,0,.019*sin(a),27,12,1,tip=1)
    for i in range(2):
        m.ember('Cinder',(-8,1-i*3),(-3.4,(-1)**i*.54),(t+3*i)%7,7,2.3,.07,.048,'rime',.91)
    m.light((0,0),21,1.4,'frost',.56)

def knuckle(m,t):
    stone(m,.4,0,.31*t,20,16,1)
    stone(m,-7.5,-3.7,.45*t,11,8,.96,2)
    m.light((0,-2),26,1.24,'azure',.43)
    m.ember('Cinder',(-5,-4),(-1.57,-.83),t%7,8,4,.17,.064,'rime',.94,-.2)

def hoof(m,t):
    f=1-exp(-.24*t)
    age=fade(t,3,17)
    # Small, grounded snowbank. No horizontal streak through a foot.
    u=np.linspace(0,1,18)[:,None]
    v=np.array([[0,.19,.46,.62,.84,1]])
    base=(1+.32*np.cos(13*u+1.33*v-t*.4)+.18*np.sin(24*u-t*.6))
    high=np.interp(u,[0,.13,.4,.7,.94,1],[0,.72,1,.61,.5,0])
    x=-12+u*(22+63*f)+v*v*u*(1-u)*23
    y=-v*base*high*(11+14*f)
    c=[143,159,181] if m.mode=='bare' else tint('rime',.22+.66*v+.17*np.sin(2*v-u*23+t*.5))
    m.layer('Pressure').grid(x,y,u,v,c,.81*age)
    material(m,(-4,-8),-.08,19+41*f,21,3,'frost',.73*age,.54)
    m.chip('Core',(3,-2),0,32+57*f,6,'vapour',fade(t,1,9),1.3)
    m.light((4,-6),35,1.8,'azure',fade(t,1,8)*.82)
    for j,(dx,dy) in enumerate([(5.2,-6),(3.9,-2.3),(6.7,-3.2),(2,-3.4),(-1.9,-2.8)]):
        m.ember('Splinter',(j*2,-1),(dx,dy),t-j%2,12-j%3,6-j*.6,.38,.062,'rime',1,.34-j*.17)

def fracture(m,t):
    # A compression flash then thin planes, carrying the initial
    # velocity of the animal. No expanding ring.
    f=fade(t,1,8)
    m.chip('Core',(0,-1),-.08,54+34*(1-f),21*f,'vapour',f,1.41)
    m.light((1,-2),47,1.41,'frost',f*.82)
    for j,(x,vx,vy,w) in enumerate([(-27,-2,-2.6,9),(-20,.42,-4.21,13),(-6,3,-5.1,17),
            (1,5.6,-3.6,14),(8,3.81,-1.2,13),(20,7.7,-2.5,17),(25,9,.1,11)]):
        i=t-j%3
        if i<0:continue
        a=fade(i,6,17+j%3)
        d=(1-exp(-.075*i))/.075
        p=x+vx*d
        y=vy*d+.179*i*i
        stone(m,p,y,(j-3)*.28+.165*i*(-1)**j,w*(.54+.55*a),w*.72,a,j)
        m.ember('Cinder',(x,-2),(vx-.5,vy*1.21),i,12,3,.45,.073,'rime',1,-.18)
def loose(m,t):
    a=fade(t,1,9)
    f=unit(t/5)
    m.shell('Core',(-5,-1),-.03,27+24*f,18*a,[0,.77,1,.61,.42,0],'frost',a,heat=1.35,hard=-.24)
    m.light((3,0),27,1.21,'rime',.7*a)
    for i in range(4):
        m.ember('Vane',(0,0),(5.1+i*.9,(i-1.5)*1.62),t-i%2,9,4.1,.11,.17,'vapour',1,0)
def crown(m,t):
    f=unit(t/12)
    a=f*fade(t,10,14)
    # Cold pressure gathering over individual tines. Closes inward.
    for j in range(4):
        r=(1-f)**1.7*(15+5*j)+2
        d=j*1.76-.21
        m.chip('Cinder',(r*cos(d),r*sin(d)),d,6-3*f,3,'rime',fade(t,7,11),1.13)
    m.chip('Core',(0,0),-.23,19*a,8*a,'vapour',a,1.41)
    m.light((0,0),23,1.33,'frost',a*.84)

elk={
    'Crown':(14,crown),
    'Hoof':(18,hoof,('Packed snow',0,(1,-2),(5.7,-2.1),1.06,.39,'cbe7ff',6,10,3,False)),
    'Crust':(23,fracture,('Ice scale',2,(2,-4),(3.2,-3.6),2.23,.29,'b5e1ff',6,12,5,True)),
    'Loose':(12,loose),
    'Rime':(29,rime),
    'Knuckle':(29,knuckle)
}
