"""Contact studies. A hit starts a new local clock at the real contact with
+X along the incoming segment. No target search, damage, or hit prediction
here. In particular the little mining charges can miss without a flash.
"""
from math import sin, cos, atan2, pi
import numpy as np
from Stage import V, rot, side, phase, unit
from motion import O, X, Y, sample, along, bend, bulge
from boards import facet, point, run, obj, pigment
from spray import spray, drop


def crack(m,t,ink,size,theta,depth,sharp=1):
    # Very short compression followed by decompression. Keep the solid
    # strike only at the point of contact, even for a long, piercing hit.
    g=1-phase(t,.5,4.6)
    d=rot(theta)
    p=d*min(t*1.6,4)
    if g>0:
        point(m,p,theta,size*(.49+.25*g),depth*(.37+.63*g),ink,g)
        m.glint(p,theta,size*(.74+.4*sin(.83*t)),depth*1.68,ink,sharp*g)
    m.glare(p,size*1.04,depth*7.6,theta,ink,(1-phase(t,0,6))*.67)


def flake(m,t,ink,theta,velocity,width,*,birth=0,life=9,g=.48,spin=.23,hot=False,key=0,base=O):
    h=t-birth
    if not 0<=h<life:return
    f=h/life
    v=rot(theta)*velocity
    p=base+v*(h+.63)*(1-f*.42)+Y*(g*h*h*.5)
    facet(m,'Sparks',p,theta+spin*h,velocity*(2.27-1.51*f),width*(1-.78*f),
          ink,1-phase(f,.45,1),key,hot)
    if hot and h<4:m.glare(p,velocity*3,width*3,theta,ink,.4*(1-h/4))


def dewbreak(m,t):
    # The rim punches through the water. A thick check to one side,
    # a faster, shallower spurt on the exit side, then a few fat drops.
    # Pressure piles up on the leeward face of the skipping disk.
    # Its lips separate before the thin wall starts breaking into drops.
    spread=phase(t,-1.5,5)
    pulse=1-phase(t,.35,4.3)
    s=sample(15)
    lip=bend(V(-4-4*spread,-8-19*spread),V(21+10*spread,-1-3*spread),
             V(-2,10+13*spread),s)
    run(m,lip,(13-5*spread)*bulge(s,.56),'surf',1-phase(t,.52,5.5),
        form='spray',seed=1.24)
    at=V(3.5+6*spread,-1)
    m.glint(at,1.43-.33*spread,19+9*spread,5.3,'surf',.85*pulse)
    m.glare(at,43,39,0,'sea',.61*pulse)
    drop(m,at,V(1,-.17),8*pulse,19*pulse,pulse,'surf',True)
    u=sample(13)
    for j in (-1,1):
        f=phase(t,-1,7+j)
        p=bend(V(-4,0),V(7,j*(6+17*f)),V(6+28*f,j*(7+15*f+6*j)),u)
        run(m,p,(13+3*j)*bulge(u**1.5,.52),'sea',1-f,form='water',seed=2.5*j)
        spray(m,t,1+j*.41,V(5,4*j),V(7+2.3*j,4.13*j),.29,5.4+j*.75,9,'surf',.07)
    spray(m,t,1.1,V(-1,4),V(-2.95,-5.8),.82,4.67,11,'sea')
    spray(m,t,2,V(4,-8),V(2.4,-6),.55,2.54,9,'surf')
    spray(m,t,2.8,V(11,4),V(5.7,2.77),.26,2.7,6,'sky')


def aircut(m,t):
    # Narrow entry and long exit. A second, slower fracture is revealed
    # under the cut and drifts across the passing gust.
    g=phase(t,-1,4.4)
    crack(m,t,'surf',71,.016,4.9,.83)
    u=sample(13)
    f=1-phase(t,2,8)
    if f>0:
        p=along(V(-19+49*(1-f),1),V(26+34*g,-2),u)
        w=(9-6*g)*bulge(u,.63)
        run(m,p,w,'sky',f,form='blade')
    for i,(a,v,d) in enumerate([(-.37,10,0),(.51,7,1),(-2.76,5,0),(1.14,3,2)]):
        flake(m,t,'sky' if i%2 else 'air',a,v,2.7+i*.46,birth=d,life=7+i,g=.03,
              spin=0 if i<2 else -.13,hot=i==0,key=i)


def meltstrike(m,t):
    # A short, dense ignition. The later shower of pumice stays legible.
    # The hot rock splits under load. A dense yellow face opens out
    # between the two tumbling halves before the hotter jet clears it.
    crush=1-phase(t,.34,4.5)
    relief=phase(t,-.5,5.6)
    for i,sign in enumerate((-1,1)):
        at=V((3-6*i)*relief,sign*(3+16*relief))
        a=sign*(.51+relief*.97)-.32
        obj(m,'Coat','Cinderchip',at,21-10*relief,12-5*relief,a,ink='lava',
            alpha=1-phase(t,2.4,6.2))
        facet(m,'Teeth',at-Y*sign*3,a*.53,19-9*relief,8,'hot',crush,i,True)
    m.glare(O,56,59,-.18,'lava',.75*crush)
    m.glint(V(2,-2),-.55,29,8,'hot',.82*crush)
    u=sample(11)
    for k,(a,w,l,d) in enumerate([(-2.3,19,37,0),(-.61,27,44,.32),(.42,13,36,1.41)]):
        h=t-d
        if h<0:continue
        f=phase(h,-.6,5.3)
        g=1-phase(h,.91,7)
        p=bend(O,rot(a+.2)*l*f*.63,rot(a)*l*(.34+.72*f)-Y*h*.74,u)
        run(m,p,w*bulge(u**1.24,.56)*g**.52,'lava' if k!=1 else 'hot',
            g,form='fire',seed=1.9*k)
    for i,(theta,v,h) in enumerate([(-2.15,7,0),(-.97,9,1),(-.67,5,0),(.58,6,0),(2.96,5,1)]):
        flake(m,t,'hot' if i%2 else 'lava',theta,v,3+i*.51,birth=h,life=10,g=.82,
              spin=.12*i-.29,key=i,hot=i%2==1)
    m.residue(V(3+t,-3-t*1.26),t,58,37,'smoke',.67*(1-phase(t,5,14)))


def keen(m,t):
    # Two scale splinters carry the shot forward. The shorter gilt chips
    # leave the binding and tumble backward in the deceleration.
    crack(m,t,'gilt',72,-.04,5.4,.85)
    for i,(a,v) in enumerate([(-.25,11.3),(.37,8.4)]):
        h=t-i
        if h<0:continue
        p=rot(a)*v*(h+1)*(1-.042*h)
        g=1-phase(h,3,9)
        facet(m,'Teeth',p,a+.014*h,(29-6*i)*g,4.8-i,'nacre',g,i,True)
        m.glint(p,a,21*g,2.3,'surf',.8*g)
    for i,a in enumerate((-2.24,2.93,1.04,-.15)):
        flake(m,t,'gilt',a,3.8+1.31*i,4.34-i*.61,birth=i%2,g=.43,life=8+i,
              spin=.38-.11*i,hot=i%2==1,key=i)


def chime(m,t):
    # Glancing bronze impact and the kickback of the clapper.
    # A blunt brass face, followed by a narrow edge as it recoils.
    g=1-phase(t,.45,4.2)
    r=phase(t,-.92,4.2)
    p=V(2.7-7*r,1.4-6*r)
    facet(m,'Teeth',p,.99+.63*r,21+5*r,13-9*r,'brass',g,1,True)
    m.glint(p,1.12-.21*r,24,4.4,'gilt',g)
    m.glare(p,34,36,.64,'brass',.6*g)
    for i,(a,v) in enumerate([(-1.12,4.9),(-.49,6.6),(1.93,3.2)]):
        flake(m,t,'brass' if i!=1 else 'gilt',a,v,4.56,birth=i%2,life=8+i,
              g=.86,spin=-.47+.28*i,hot=i==0,key=i)
    if t<=5:
        p=V(-2.8*t,-.8*t)
        m.glint(p,.94-.25*t,19,2,'gilt',.89*sin(.49*t))


def chaff(m,t):
    crack(m,t,'paper',50,-.12,2.6,.74)
    # Two little paper folds. Their projected width flips as they turn.
    for k in (0,1):
        h=t-k
        if h<0:continue
        g=1-phase(h,3,10)
        p=V((6-1.6*k)*h*(1-.057*h),h*(-3.1+5.2*k)+h*h*.24)
        facet(m,'Teeth',p,.13+.24*h*(1-2*k),14-4*k,9.14*abs(cos(h*.61+1.4*k)),
              'paper',g,k,k==1)
    flake(m,t,'leaf',-.86,6.7,2.3,birth=1,life=7,g=.24,spin=.04,hot=True)


def coalburst(m,t):
    # A soft coal leaves a dark pocket of gas, not a second cannon blast.
    # A pressed ember splits, with a brief exposed orange interior.
    pressure=1-phase(t,.24,3.6)
    for j in (-1,1):
        a=.87*j-.18
        lead=1.4+3.03*t-.41*t*t
        p=V(2,0)+rot(a)*lead
        facet(m,'Teeth',p,a,10+1.7*t,8.6-1.34*t,'hot' if j>0 else 'lava',
              1-phase(t,.7,5),j,True)
    m.glint(V(1,-2),-.76,14,6.3,'gilt',.84*pressure)
    m.glare(V(1,-1),36,29,.33,'lava',.82*pressure)
    for i,(v,w) in enumerate([((3.1,-3.6),8.7),((-1.8,-5),5.3),((4,1),4.6)]):
        h=t-i%2
        if h<0:continue
        g=1-phase(h,2.3,11)
        at=V(*v)*h*(1-.036*h)+Y*h*h*.36
        obj(m,'Coat','Cinderchip',at,w,w*.85,-i*1.75+.63*h,ink='lava',alpha=g)
        m.glare(at,w*3.3,w*3.1,.27,'lava',.71*g)
    m.residue(V(4,-4-t*1.52),t,32,31,'smoke',.72*(1-phase(t,4,12)))


def hoarfrost(m,t):
    # The pressure face breaks perpendicular to the rabbit's downward
    # movement. +X is still the incoming direction, not always world up.
    crack(m,t,'ice',38,1.52,4.51,.78)
    for k,(a,v,w) in enumerate([(1.62,6,7),(-1.87,6.8,5),(-2.4,4.6,8),(2.63,4,3)]):
        flake(m,t,'ice' if k!=1 else 'nacre',a,v,w,birth=k*.37,life=9,
              g=.024,spin=.12*(-1)**k,hot=k%2==0,key=k)
    for j in (-1,1):
        h=phase(t,1,8)
        m.residue(V(3,15*h*j),t,24,21,'ice',.58*(1-h))


def honeycomb(m,t):
    # A compact amber pellet crushes, then splits along a rough seam.
    f=phase(t,-1,6)
    v=1-phase(t,.18,5.51)
    for s in (-1,1):
        p=V(3.2+s*(2+13*f),s*(2.2+7*f)-4*f)
        a=s*(.91+.4*f)
        facet(m,'Teeth',p,a,18-5*f,12-7*f,'brass',v,3+s,s==-1)
        facet(m,'Teeth',p-X*s*1.72,a+.09,14-2*f,4.51,'solar',v,3+s,True)
    m.glint(V(2,-1),1.04,21,4.57,'solar',v*(1-f))
    m.glare(V(1,-1),44,38,-.27,'solar',.62*v)
    for k,(a,v,w) in enumerate([(-2.6,4.2,6.4),(-1,4.7,4.8),(.61,6.1,3.7)]):
        h=t-.51*k
        if h<0:continue
        g=1-phase(h,2.9,10)
        p=rot(a)*h*v+V(0,h*h*.37)
        facet(m,'Teeth',p,a-.37*h,w*1.31,w,'solar',g,k,k==1)
        if k==0:m.glint(p,a-.37*h,15,3.1,'gilt',g*.74)


def prismchip(m,t):
    # The chipped edge reflects cyan and violet on different faces as
    # the flint turns. The reflected beam itself comes from the live lane.
    # At the beam junction, a pair of narrow facets are pulled apart
    # along separate axes, exposing the gap in the cyan and violet planes.
    f=phase(t,-.86,5.55)
    g=1-phase(t,.42,4.61)
    for k,(ink,a,l) in enumerate([('iris',-.92,21),('nacre',.51,27)]):
        r=rot(a)
        centre=r*(4+11*f)
        facet(m,'Teeth',centre,a+.18*f,l+8*f,7-3.2*f,ink,g,k,True)
        m.glint(centre,a,l,.8+2*g,ink,.76*g)
    m.glare(O,32,29,.57,'iris',g*.59)
    for i,a in enumerate((-.68,-1.78,1.24)):
        h=t-i*.65
        if h<0:continue
        p=rot(a)*(3+h*(4.6-.92*i))
        tone='iris' if i==1 else 'ice'
        g=1-phase(h,3,8)
        facet(m,'Teeth',p,a+.083*h,16-2*i,5+.83*cos(h+i),tone,g,i,i%2==0)
        m.glint(p,a+.073*h,12,1.4,'iris',g*.69)


def ticktock(m,t):
    # Ratchet. The paw catches, then unwinds across the first impact.
    snap=1-phase(t,.55,3.5)
    back=phase(t,.7,2.6)*(1-phase(t,2.6,6.1))
    m.glint(V(1+t*3,0),.25,24,4.1,'clock',snap)
    m.glint(V(8.2-3.7*(t-1),2.1),-.19,19.4,2.9,'gilt',.81*back)
    m.glare(O,38,23,.08,'clock',.51*snap)
    m.glare(V(-2,2),26,22,-.29,'gilt',.51*back)
    for j in (-1,1):
        p=V((t+1)*(4+j),j*(1+t*1.67))
        point(m,p,.21*j,19-t*1.6,2.71,'gilt' if j>0 else 'clock',1-phase(t,2,7))
    h=t-2
    if h>=0:
        # A short counter-step against the direction of the first stroke.
        flake(m,h,'brass',-2.91,4,3.37,life=6,g=.24,spin=.43,hot=True)


def rouge(m,t):
    # Barb shears across the quill. Keep the centre clear of red rings.
    crack(m,t,'rosebud',44,-.27,3.05,.81)
    for i,(a,v) in enumerate([(-.81,5.35),(-.34,7.11),(.41,4.8)]):
        flake(m,t,'rose' if i!=1 else 'gilt',a,v,4.5-i*.67,birth=i%2,
              life=9-i,g=.26,spin=.07*(i-1),hot=i==1,key=i)


def flint(m,t):
    # The wick advances across the target. A tiny, hot spot outlasts it.
    crack(m,t,'light',34,1.23,5.31)
    m.glint(V(1,.41*t),-.14,24,3.85,'gilt',.78*(1-phase(t,2,7)))
    flake(m,t,'gilt',-1.13,4.67,2.44,g=.71,life=8,hot=True)
    flake(m,t,'brass',.88,3.24,2.81,g=.3,birth=1,life=7,spin=.6)


def film(m, centre, width, age, index, opacity):
    # A 4 to 10 pixel bubble, with light from above reflected in the far
    # edge. Break the film from the crown. Its centre stays transparent.
    if opacity<.01:return
    peel=phase(age,5.3-index*.76,8.7-index*.65)
    a=sample(19)[:,None]*2*pi
    r=np.array([[.06,.43,.72,.88,1.]])
    shift=age*.71+1.2*index
    x=np.cos(a)
    y=np.sin(a)
    wall=.5*width*(1+.047*np.sin(3*a+shift)+.21*peel)
    xx=centre[0]+r*wall*(x*(1-.12*cos(shift))+.053*y)
    yy=centre[1]+r*wall*y*(.89+.12*cos(shift))
    facing=np.maximum(0,-.71*x-.704*y)
    rim=np.maximum(0,.41*x+.91*y)
    light=(.49+.38*facing+.19*rim)+.26*facing**6
    opacity=opacity*unit((y+1.41-2.81*peel)*3.1)
    if m.bare:
        m.page('Coat').grid(xx,yy,0,0,pigment['sky'][2],opacity)
        return
    color=pigment['nacre'][[1,1,2,3,4]][None,:,:]*light[...,None]
    color+=np.array([118,47,1])*(rim**7*r)[...,None]
    alpha=([.04,.21,.34,.69,.41]+.62*facing**9*r+.34*rim**5*r)*opacity
    m.page('Coat').grid(xx,yy,0,0,color,alpha)
    if age<5.4:
        p=centre-width*V(.21,.23)
        drop(m,p,V(.72,-.66),.15*width,.32*width,1-peel,'surf',True)


def bubbles(m,t):
    # Two schools, two different colours of flung scale. The vesicles
    # lift through the gap after the short burst breaks.
    g=1-phase(t,.3,3.7)
    for j in (-1,1):
        d=rot(j*.87)
        at=V(-1,.2)+d*(3+t*4.31)
        drop(m,at,d,7*g,14+t*2.22,g,'gilt' if j<0 else 'sky',True)
    m.glint(V(2,-1),-.53,19,4.3,'nacre',.72*g)
    m.glare(V(2,-1),31,30,.38,'sky',.62*g)
    for i,(x,y,size) in enumerate([(3,-2.5,10),(1.6,-4,6.3),(-2,-2.1,4.1)]):
        h=t-i*.72
        if h<0:continue
        g=1-phase(h,5,11-i)
        p=V(x*h*(1-.05*h)+1.1*sin(.69*h),y*h*(1-.044*h))
        w=size*(.65+.41*phase(h,-1,4))
        film(m,p,w,h,i,g)
        if i==0:m.glare(p,w*2.3,w*2.1,0,'sky',.53*g)
    spray(m,t,1,O,V(5.8,2.7),-.1,3.2,7,'gilt',.066)


def soundwave(m,t):
    # Skimming at the point of contact sends a short sheet sideways.
    # Blowhole is a separate vertical plume on the actual command.
    h=phase(t,-.89,5.7)
    pulse=1-phase(t,.12,4.76)
    # Flattened contact at the waterline feeds a single swept splash.
    foot=V(3+9*h,1-5*h)
    m.glare(foot,45,26,.07,'whale',pulse*.73)
    drop(m,foot,rot(-.42),10*pulse,26+16*h,pulse,'surf',True)
    m.glint(foot,-.45-.42*h,23.6,4.71,'surf',pulse*.87)
    spray(m,t,.28,V(4,1),V(3.54,4.1),.11,6.4,7,'nacre',.052)
    u=sample(11)
    f=phase(t,-.8,8)
    p=bend(V(-9+11*f,3),V(16*f,-5-f),V(12+31*f,-11-11*f),u)
    run(m,p,17*bulge(u**1.34,.43),'whale',1-f,form='water')
    for i,a in enumerate([-.64,-1.57,.83]):
        spray(m,t,i*.63,O,rot(a)*(5.7-.41*i),.62,4.8-.92*i,10-i,
              'surf' if i!=1 else 'gilt',.053)


contacts={
    'Dewbreak':(12,dewbreak), 'Aircut':(12,aircut), 'Meltstrike':(15,meltstrike),
    'Keen':(13,keen), 'Chime':(12,chime), 'Chaff':(12,chaff),
    'Coalburst':(13,coalburst), 'Hoarfrost':(12,hoarfrost), 'Honeycomb':(12,honeycomb),
    'Prismchip':(11,prismchip), 'Ticktock':(10,ticktock), 'Rouge':(11,rouge),
    'Flint':(10,flint), 'Bubbles':(12,bubbles), 'Soundwave':(12,soundwave)
}
