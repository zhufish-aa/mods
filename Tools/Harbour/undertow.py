"""Secondary motions. They attach only to the working part of an attack:
the snail's foot, bell, hull release and the actual rock/water interface.
The lift and the impact don't share an emitter. No projectile is painted.
"""
from math import sin, cos, exp, pi
import numpy as np
from artillery import fade, unit, tint
from mineral import material

def chalk(m,t):
    # +X is the departing foot. Most of the salt stays almost flush with
    # the ground. The two bigger crystals rotate about their own centres.
    push=1-exp(-.49*t)
    f=fade(t,2,10)
    m.shell('Pressure',(9,-1.3),pi+.11,19+29*push,8*f**.5,
            [.14,.81,.91,.47,.38,0],'slate',.79*f,hard=.03,rough=.19,bow=-.23)
    material(m,(9,-2),pi+.12,23+18*push,13,0,'vapour',.67*f,.83,bend=.57)
    for i,(x,dx,dy,width,gravity) in enumerate((
        (-3,-4.2,-3.7,5.6,.34),(-1,-6,-1.6,3.4,.27),
        (-4,-1.8,-3.4,3.8,.44),(2,-5,-2.8,4.1,.41),
        (1,-3.7,-1.4,2.9,.36),(6,-2.1,-1.1,3,.29))):
        age=t-i%3
        if age<0:continue
        dist=(1-exp(-age*.048))/.048
        y=dy*age+gravity*.5*age**2
        if y>0:continue
        ang=.33*i+age*(.24-i*.093)
        x+=dist*dx
        a=(1-fade(abs(y),0,3))*fade(t,10,18)
        light=.66+.59*max(0,cos(3.4*ang))
        m.chip('Splinter',(x,y),ang,width*1.96,width,'vapour' if i<=2 else 'slate',a,light)
        if i<2 and light>.92:
            m.chip('Cinder',(x+.38*width*cos(ang),y+.38*width*sin(ang)),ang+.1,
                   width*.62,1.8,'vapour',a,1.44)
    m.light((-3,-2),24,.51,'azure',.32*fade(t,0,6))

def clapper(m,t):
    # Foreshortened air pressure on the underside of the bell. The arms
    # discharge upwards past the metal. They never trace closed contours.
    stretch=1-exp(-.42*t)
    hold=fade(t,22,32)
    size=sin(t*.65)*.07+1
    for i,(x,y) in enumerate(((-21,13),(28,14))):
        phase=t-2*i
        if phase<0:continue
        p=unit((phase+1)/7)
        a=hold*p*(.84+.11*sin(t*.86+i))
        l=(21+23*p)*size*(1-.18*i)
        w=(9+6*stretch)*(1-.17*i)*hold
        theta=-pi*.5+(i-.5)*.44
        m.shell('Condensate',(x,y),theta,l,w,[.25,1,.86,.54,.61,.08,0],
                'slate',.56*a,bow=.28-i*.45,tilt=.22,rough=.22,run=.24,seed=i*5)
        material(m,(x,y),theta,l,1.32*w,2,'vapour',a*.59,.94,phase=i*4)
    # The moving lip catches a single amber reflection. A cool shadow is
    # retained between the metal rim and the pressure ridge.
    radius=13+14*stretch
    y=28+1.23*sin(t*.68)
    m.shell('Pressure',(4-radius,y),0,radius*2,10*size*hold,
            [0,.58,.71,1,.74,.46,0],'slate',hold*.89,bow=.43,rough=.12,heat=.87)
    m.chip('Core',(5+4*sin(t*.55),y-1),-.04,18+4*sin(.4*t),5,
           'gold',hold*(.86+.1*sin(t*.65)),1.21)
    m.light((4,y),30,.71,'amber',hold*.38)
    for i in range(5):
        a=t-2-i*4
        m.ember('Cinder',(2+(-1)**i*(18+2*i),22),((-1)**i*(2+.26*i),-8.7),
                a,7,2.8,-.07,.061,'vapour',.79)

def bay(m,t):
    # Charge release, +X down the chute. A pair of valve seams breathe
    # outwards, clearing the fast dark shot instead of masking it.
    for i,side in enumerate((-1,1)):
        k=t-i
        if k<0:continue
        a=fade(k,1,8)
        p=1-exp(-k*.67)
        x=3+8*p
        theta=side*(.91+.16*p)
        root=(x,-1+side*(5+5*p))
        m.shell('Condensate',root,theta,9+13*p,11*a**.5,
                [.37,.93,.87,.93,.36,.0],'vapour',a*.72,bow=-side*.53,rough=.38,seed=i)
        material(m,root,theta,9+12*p,15,1,'slate',.9*a,.65)
        m.ember('Cinder',(0,side*6),(2.3,side*3.9),k,7,2.4,.018,.19,'amber',.8)
    a=fade(t,1,4)
    m.chip('Core',(.7,0),pi*.5,21,6,'gold',a,1.12)
    m.light((1,1),22,1.48,'amber',a*.58)

def reef(m,t):
    # Impact at submerged rock. +X is the real surface normal.
    # Release the trapped water sideways first. Gravel lags the compressed
    # film; two small transparent bubbles drift perpendicular to it.
    a=fade(t,2,10)
    progress=1-exp(-.36*t)
    span=11+33*progress
    for i,side in enumerate((-1,1)):
        at=(3+progress*5,side*(1+progress*8))
        angle=side*(1.47-.26*progress)
        extent=span*(.82+i*.16)
        h=(11+progress*8)*a**.62
        m.shell('Pressure',at,angle,extent,h,
                [.93,.79,1,.74,.54,.19,.0],'slate',a*.82,bow=side*.27,
                rough=.25,hard=.04,heat=1,run=.21,seed=i*3)
        material(m,at,angle,extent,1.23*h,2,'vapour',a*.86,.88,phase=2*i,liquid=True)
    m.chip('Core',(6,0),pi*.49,22+7*progress,10,'vapour',fade(t,0,6),1.3)
    m.light((6,.3),32,1.27,'azure',.42*a)
    for i,(speed,drift,life,size) in enumerate(((3.9,1.5,14,3.3),(1.2,-6.3,11,3),
        (4.1,-3.7,17,4.6),(2.8,5.3,15,4),(2.7,-1.8,16,2.6))):
        m.ember('Splinter',(4,drift*1.3),(speed,drift),t-i%3,life,size,.12,.124,
            'slate' if i in (2,3) else 'vapour',.95,.2*i)
    # Surface reflections are sampled on the two compressed sides of a
    # changing cross section. They remain clear at the inspection camera.
    for i,(dx,dy,r) in enumerate(((5,-2,4.3),(3,3,2.8),(4,1,3.2))):
        u=t-2-i
        if u<0:continue
        dist=(1-exp(-u*.14))/.14
        x=dx*dist+6
        y=dy*dist*1.4+.81*sin(u*.47)
        w=r*(.75+.27*unit(u*.42)+.14*sin(u*.73))
        radial=np.array([[0],[.77],[.89],[1]])
        angle=np.linspace(-pi,pi,10)[None,:]
        shine=np.maximum(0,np.cos(angle+1.23))**3
        rgb=tint('vapour',.29+.41*radial+shine*.43) if m.mode!='bare' else [218,224,245]
        alpha=(np.array([[0],[.09],[.47],[.13]])+.38*shine)*fade(t,11+i,19)
        m.layer('Vane').grid(x+radial*w*np.cos(angle),y+radial*(2*r-w)*np.sin(angle),radial,angle,rgb,alpha)
