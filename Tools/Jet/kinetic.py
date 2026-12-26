"""Jet. Local 60 Hz trajectories, in world pixels. +x aims, +y points down.
The contact pass evaluates the same functions as the editable Model tracks.
"""
from math import sin, cos, pi, tau, atan2
from pathlib import Path
import numpy as np
from Stage import V,rot,side,phase,unit,ease
from motion import sample,bulge,along,bend,curve,O,X,Y

def length(v):
    return np.linalg.norm(v)

def normal(v):
    return side(v)/max(.0001,length(v))

def line(m,key,a,b,w,ink,weight=1,n=13,seed=0):
    s=sample(n)
    m.flow(key,along(a,b,s),w*bulge(s,.64),ink,weight,seed)

def rays(a):
    return np.stack([np.cos(a),np.sin(a)],axis=-1)

# 66. The pressure ridges are shed by the shoulders of the arrow. Their
# transverse velocity is retained after the arrowhead passes.
def shaft(t):
    return 36*(t+1)+56*phase(t,-1,6)

def arrow(m,t):
    x=shaft(t)
    f=1-phase(t,19,25)
    if f<=0:return
    u=sample(24)
    point=X*x
    z=phase(t,-1,4)
    start=max(0,x-224)
    p=along(X*start,point,u)
    m.flow('Slip',p,(7+28*u)*bulge(u,.75)*f,'sky',f)
    line(m,'Thread',p[0],point,5*f,'cloud',f)
    for j in (-1,1):
        # Pressure peels up, curls in and lags the arrow by 3-5 frames.
        b=V(x-4,0)
        a=V(max(0,x-(177+23*j)*z),j*(45+26*cos(.77*t+j*2))*z)
        h=curve(a,a+V(74,-j*42)*z,b+V(-52,38*j),b,u)
        w=bulge(u,.82)*z*f
        m.flow('Gusts',h,(10+21*u)*w,'sky',.84*f,j)
        m.flow('Thread',h+Y*j*(6*w[:,None]),2.2*w,'cloud',f,j)
        h=p+Y*(j*(19-12*u)*np.sin(u*6-.8*t+j*.6)*w)[:,None]
        m.flow('Gusts',h,11*w,'cloud',.74*f,j+4)
    # Bright bevel around a sharply tapered arrowhead.
    tip=along(point-X*74,point,u)
    w=f*np.interp(u,[0,.52,.56,1],[0,5,23,0])
    m.flow('Facet',tip,w,'cloud',f)
    m.flare(point-14*X,21*f,0,'sky')
    m.burst(O,t,'cloud',19)

def split(t,i):
    age=max(0,t-3)
    return V(shaft(3)+31*age,i*104*phase(age,0,9))

def shear(m,t):
    arrow(m,t)
    if t<=3 or t>=23:return
    s=sample(20)
    f=phase(t,3,6)*(1-phase(t,17,23))
    for i in (-1,1):
        tip=split(t,i)
        u=np.linspace(max(t-6,3),t,len(s))
        p=np.stack([split(h,i) for h in u])
        m.flow('Gusts',p,32*bulge(s)*f,'sky',f,i)
        m.flow('Thread',p,3*bulge(s)*f,'cloud',f)
        d=p[-1]-p[-2]
        d/=max(.01,length(d))
        line(m,'Facet',tip-43*d,tip,14*f,'cloud',f)
        m.flare(tip-5*d,15*f,0,'cloud')

def funnel(t,s):
    # Updraft starts at the foot and the top slips downwind as it opens.
    swell=phase(t,-1,7)*(1-phase(t,13,22))
    height=(72+137*phase(t,0,10))*(1-.32*phase(t,15,23))
    root=V(6*sin(.38*t),41-74*phase(t,13,22))
    axis=root+np.stack([49*s*s+19*np.sin(s*5-.31*t)*s,-height*s],axis=-1)
    radius=(14+78*s**1.5+9*np.sin(10*s-.76*t))*swell
    return axis,radius

def curl(t,h,i):
    axis,r=funnel(t,h)
    a=t*.57-12*h+i*2.43
    return axis+r[...,None]*np.stack([np.cos(a),.27*np.sin(a)],axis=-1)

def vortex(m,t):
    f=1-phase(t,13,22)
    u=sample(33)
    if f<=0:return
    rise=phase(t,-2,6)
    h=u*rise
    spine,r=funnel(t,h)
    m.film('Spindrift',spine-X*r[:,None],spine+X*r[:,None],'sky',f*(.95-.35*u))
    # Back-to-front depth, with gaps between successive turns.
    for j in range(5):
        h=unit((t+3-j*.98)*.064-.59+.68*u)
        q=curl(t,h,j)
        w=bulge(u,.69)*f*unit(12*h)*unit(13*(1-h))
        m.flow('Gusts',q,(9+32*h)*w,'cloud' if j%2 else 'sky',.94*f,j)
        # Lit only while facing the camera. Each crest tears away separately.
        glint=unit(.17+.74*np.cos(t*.57-12*h+j*2.43))
        m.flow('Thread',q+Y*(w*6)[:,None],2*w*glint,'cloud',f*glint,j)
    for j in range(3):
        a=4.74*u+.54*t+j*2.1
        h=unit(.04+.41*u+j*.25)*rise
        center,r=funnel(t,h)
        turn=center+np.stack([np.sin(a),.22*np.cos(a)],axis=-1)*(r+15+23*u)[:,None]*rise
        m.flow('Spume',turn,7*bulge(u)*f,'cloud',f*.8,j)
    m.burst(V(0,21),t,'sky',37)

# 70. The plasma builds along the gun axis in three ticks. Propagation,
# pinch-off and the last travelling knot all have different speeds.
def jet(t):
    return 512*phase(t,10,17),512*phase(t,-.25,3.1),1-phase(t,11,18)

def beam(m,t):
    start,end,f=jet(t)
    if end-start<1:return
    u=sample(45)
    p=along(X*start,X*end,u)
    x=p[:,0]
    front=unit((end-x)/35)*unit((x-start)/35)
    k=phase(t,-1,4)*f
    shock=np.exp(-((x-(t-2)*62)/49)**2)
    pulse=np.sin(.043*x-.87*t)+.7*np.sin(.077*x-.93*t)+.38*np.sin(.176*x-1.21*t)
    throat=1+.19*pulse+.62*shock
    breadth=(14+25*throat)*front*k
    for j in (-1,1):
        drift=(1.7+4*np.sin(17*u+t*.7+j)+3*np.sin(.11*x-.77*t+j))*k
        rim=p+Y*(j*(breadth*.49+drift))[:,None]
        m.flow('Cinders',rim,30*front*k,'fire',f*.83,j)
        # Shear streaks peel away from discrete patches of molten plasma,
        # instead of outlining the entire beam with two identical wires.
        for i in range(4):
            age=(t+1.3*i+.78*j)%6
            fraction=(.22+.173*i+.046*j)+.16*(age/6-.5)
            center=along(p[0],p[-1],fraction)
            delta=V(64+37*sin(i*9.32+j),j*age*4)*k
            foot=center-V(min(31,.067*(end-start)),-j*12)*k
            edge=foot+delta
            trail=bend(foot,foot+V(18,j*13)*k,edge,sample(12))
            f2=f*sin(pi*age/6)*phase(t,0,3)
            m.flow('Lava',trail,7*bulge(sample(12))*k,'gold',f2,i+j*4)
            m.flow('Thread',trail,1.61*bulge(sample(12))*k,'ivory',f2)
    m.flow('Lava',p,breadth*.93,'fire',f)
    m.flow('Plasma',p,front*(9+5*throat)*k,'gold',f)
    m.flow('Thread',p,front*(5+5*shock)*k,'ivory',f)
    # Material boils off the muzzle and stays behind the foremost arc.
    for h in (0,5,10):
        a=t-h
        if not 0<=a<8:continue
        r=unit((a+1)/8)
        c=X*(14+69*r)
        for j in (-1,1):
            edge=bend(c-X*25,c+V(24,j*32*r),c+V(-26,j*78*r),u)
            m.flow('Lava',edge,(1-r)*17*bulge(u),'gold',(1-r)*(1-phase(t,10,14)),j)
    m.flare(X*end,31*f,0,'gold')
    if t<12:m.flare(X*10,35*k,0,'gold')

def flare_tip(t,i):
    d=rot(-1.58+.225*i+.12*sin(i*7))
    h=(79+43*sin(i*4.8)+24*cos(i*1.6))
    return d*h*(1-(1-unit((t-8-.42*abs(i))/8))**2)+Y*.38*max(0,t-13)**2

def flare(m,t):
    # Heat draws in along the ground before the short perpendicular blast.
    u=sample(29)
    q=phase(t,-2,7)
    hot=phase(t,6,10)*(1-phase(t,12,19))
    f=1-phase(t,15,27)
    if t<10:
        for j in (-1,1):
            p=bend(V(j*133,21),V(j*50,-5),O,u)
            z=bulge(u)*q
            m.flow('Cinders',p,27*z,'fire',q,j)
            m.flow('Thread',p,2*z,'gold',q)
        m.flare(O,34*q,0,'gold')
    if 5<t<19:
        a=V(34,-348)
        b=V(0,16)
        p=along(a,along(a,b,phase(t,5,9)),u)
        # The last few cross-sections converge inside the ground flare.
        # Flare width at the floor is carried by the lateral spray, so the
        # long column can never present a blunt UV cut to the camera.
        w=(1-.24*u+.26*phase(u,.71,.92))*(1-phase(u,.899,1))*hot
        m.flow('Lava',p,81*w,'fire',hot)
        m.flow('Plasma',p,38*w,'gold',hot)
        m.flow('Thread',p,11*w,'ivory',hot)
        for i in (-1,1):
            offset=i*(35+14*np.sin(u*14-t*.83+i)+6*np.sin(u*19-t*1.31))
            edge=p+X*(offset*hot*(1-phase(u,.76,.99)))[:,None]
            m.flow('Cinders',edge,33*w,'fire',hot*.86*(1-phase(u,.83,.98)),i)
            m.flow('Thread',edge,2*w*unit(np.sin(12*u-t+i)),'gold',hot)
    if t<=8 or f<=0:return
    for i in range(-6,7):
        tip=flare_tip(t,i)
        bendAt=V(12*sin(i*3.27+t*.35),-9)*phase(t,8,16)
        p=bend(tip*.62*phase(t,13,25),tip*.57+bendAt,tip,u)
        width=(18+8*cos(19*i+.6))*bulge(u)*phase(t,8,12)*f
        m.flow('Cinders',p,2*width,'fire',f,i)
        if i%2==0:m.flow('Lava',p,width,'gold',.91*f,i)
    for j in (-1,1):
        x=147*phase(t,8,16)
        a=V(j*x,5)
        p=bend(a*phase(t,14,22),a*.6+Y*7,a,u)
        m.flow('Lava',p,31*bulge(u)*f,'fire',f,j)
        m.flow('Thread',p,4*bulge(u)*f,'gold',f)
    m.burst(O,t-9,'gold',49)
    for j in (-1,1):
        for i in range(3):
            h=unit((t-9-i)/8)
            k=sin(pi*h)
            velocity=V(j*(88+17*i),-26-14*i)
            p=along(O,velocity*h,u)+Y*(38*h*h*u*u)[:,None]
            m.flow('Lava',p,(12-2*i)*k*bulge(u),'gold',k,j+i)
            m.flow('Thread',p,1.9*k*bulge(u),'ivory',k)

# 62. A falling projectile, then the dark centre eats its own accretion flow.
def seed(t):
    u=unit((t+1)/13)
    return V(u,-58*4*u*(1-u))

def kernel(m,t,r,f):
    u=sample(31)
    mid=along(-X*r,X*r,u)
    half=r*np.sqrt(np.maximum(0,1-(2*u-1)**2))
    m.film('Umbra',mid-Y*half[:,None],mid+Y*half[:,None],'core',f)
    for j in range(2):
        a=2.9*u+pi*j-.21*t
        p=rays(a)*(r*(1+.05*np.sin(a*4+.5*t)))[:,None]
        m.flow('Plasma',p,(2+.15*r)*bulge(u),'orchid',f,j)

def muzzle(m,t,ink):
    f=1-phase(t,1,9)
    u=sample(19)
    for j in (-1,1):
        d=V(41+21*j,19*j)*phase(t,-1,6)
        p=bend(O,d*.33-X*11,d,u)
        m.flow('Gusts' if ink=='sky' else 'Lava',p,18*f*bulge(u),ink,f,j)
    m.burst(O,t,ink,23)

def pellet(m,t):
    f=1-phase(t,10,13)
    s=sample(20)
    for i in (-1,1):
        p=bend(V(-70,i*(9+11*cos(t+i))),V(-29,i*15),O,s)
        m.flow('Nebula',p,31*bulge(s)*f,'orchid',f,i)
        m.flow('Thread',p,2*bulge(s)*f,'pink',f)
    kernel(m,t,(10+7*phase(t,0,9))*f,f)

def horizon(t):
    return (13+33*phase(t,-2,6))*(1-phase(t,6,12))

def pull(t,u,i):
    # Eccentric, tilted paths accelerate towards the implosion.
    q=unit((t+2-i%4*.85+u*6)/15.7)
    a=i*2.397+q*q*4.8+.2*u
    r=(171+39*cos(i*4.31))*(1-q**1.93)
    return rays(a)*r[...,None]*V(1,.61)+Y*(.245*np.cos(a)*r)[...,None]

def rift(m,t):
    u=sample(30)
    if t<14:
        f=phase(t,-2,3)*(1-phase(t,9,14))
        for i in range(9):
            p=pull(t,u,i)
            w=bulge(u,.74)*unit(np.linalg.norm(p,axis=1)/44)*f
            m.flow('Nebula',p,(24+16*u)*w,'orchid' if i%3 else 'core',.94*f,i)
            if i%2==0:m.flow('Thread',p,1.96*w,'orchid',f*unit(.28+.72*np.cos(7*u-t*.59+i)),i)
        r=horizon(t)
        if r>.5:
            kernel(m,t,r,1)
            # The near rim crosses the front of the opaque core.
            s=np.linspace(-1,1,40)
            arc=X*(r*s*2.37)[:,None]+Y*(r*(.46*s+.24+.11*np.sin(4*s)))[:,None]
            m.flow('Plasma',arc,bulge((s+1)/2)*10,'orchid',f)
            m.flow('Thread',arc,2*bulge((s+1)/2),'pink',f)
    if t<11:return
    h=t-11
    f=1-phase(h,2,12)
    d=rot(-.34)
    m.burst(O,h,'orchid',38)
    for j in (-1,1):
        k=d*j
        p=k*168*phase(h,-1,3)
        trail=along(p*phase(h,2,12),p,u)
        m.flow('Nebula',trail,45*bulge(u)*f,'orchid',f,j)
        m.flow('Thread',trail,5*bulge(u)*f,'pink',f)

# 46. Throw on the fourth frame. Twin knives scissor at x=240, then pass
# one another. The third throw climbs steeply, stalls and dives from above.
def knives(rain):
    return [-2,-1,0,1,2] if rain else [-1,1]

def flight(t,i,rain):
    h=t-(3+(.9*(i+2) if rain else .91*(i+1)))
    return unit(h/(15 if rain else 12))

def blade(u,i,rain):
    if rain:
        x=240+37*i
        lift=114+24*cos(i*3.11)+13*i
        # X and Y have different easing. The tips brake horizontal motion
        # as they pitch over, gaining speed as they plunge.
        a=unit(u/.76)
        return np.stack([x*(1-(1-a)**2.5)+26*unit((u-.76)/.24),
                         430*u*(u-.76)*(lift/76)+i*6*u],axis=-1)
    return np.stack([365*u, i*(73 if i>0 else 53)*np.sin(pi*1.52*u)],axis=-1)

def knife(t,i,rain):
    return blade(flight(t,i,rain),i,rain)

def volley(m,t,rain):
    for i in knives(rain):
        u=flight(t,i,rain)
        if u<=0:continue
        s=sample(23)
        a=flight(t-6.5,i,rain)
        if a>.998:continue
        p=blade(a+(u-a)*s,i,rain)
        opacity=(1-phase(a,.65,1))
        w=(11+21*s)*bulge(s,.69)*opacity
        m.flow('Scarlet',p,w,'wine',opacity,i)
        m.flow('Thread',p,2.8*bulge(s),'pink',.93*opacity,i)
        q=p+Y*(np.sin(s*8+i*5-t*.68)*w*.55)[:,None]
        m.flow('Spume',q,8*bulge(s),'wine',opacity*.86,i+3)
        thread=p+Y*(w*.49*np.sin(5*s-t*.45+i))[:,None]
        m.flow('Thread',thread,1.7*bulge(s),'pink',opacity*unit(1-s*.91),i)
        if u>=1:continue
        tip=p[-1]
        d=blade(u,i,rain)-blade(u-.013,i,rain)
        d=d/max(.01,length(d))
        if hasattr(m,'dagger'):
            m.dagger(tip,d,u)
        else:
            line(m,'Facet',tip-38*d,tip,10,'pink')
        m.flare(tip-5*d,11*phase(u,0,.13),atan2(*d[::-1]),'pink')

# 25. Keep the gold head rigid in the player's grip. The long thrust
# propagates from that tip. Forks leave the extending discharge, never the hilt.
def lance(t,name):
    if name=='Uppercut':
        return 1.02-1.85*phase(t,2.9,10.4)+.87*phase(t,11,23),100+7*sin(pi*phase(t,2,10))
    return -.32+.38*phase(t,2,6)-.15*phase(t,8,18),99-8*phase(t,0,3)+19*phase(t,3,6)-11*phase(t,9,18)

def head(t,name):
    a,l=lance(t,name)
    return rot(a)*l

def shock(t,name):
    if name=='Uppercut':
        return V(101+116*phase(t,3,10),81-252*phase(t,4,12))
    return V(88+(371 if name=='Overload' else 151)*phase(t,2,9 if name=='Overload' else 7),4*sin(.6*t))

def fork(t,i):
    tip=shock(t,'Overload')
    s=phase(t,5+i*.22,11+i*.17)
    start=V(min(tip[0],163+i*66+17*sin(8*i)),0)
    return start,start+s*V(59+34*cos(i*4),(-1)**i*(69+31*sin(i*5)))

def discharge(m,a,b,t,k,f,w):
    if f<=0 or length(a-b)<4:return
    u=sample(32)
    s=bulge(u,.53)
    n=normal(b-a)
    jag=np.random.default_rng(419+int(t//2)*37+k*13).uniform(-1,1,len(u))
    p=along(a,b,u)+n*(s*(jag*7+5*np.sin(u*19+k+.4*t)))[:,None]
    m.flow('Voltage',p,w*s*f,'lightning',f,k)
    m.flow('Thread',p,2.1*s*f,'ivory',f,k)
    for j in (9,19):
        z=p[j]
        e=z+(b-a)*.14+n*float(jag[j]*32)
        h=bend(z,z*.6+e*.4+X*8,e,sample(7))
        m.flow('Thread',h,1.4*bulge(sample(7)),'lightning',.96*f)

def thrust(m,t,name):
    h=head(t,name)
    e=shock(t,name)
    heavy=name=='Overload'
    up=name=='Uppercut'
    release=phase(t,1,5)
    f=release*(1-phase(t,9 if heavy or up else 7,17 if heavy or up else 13))
    if t<6:
        line(m,'Voltage',h*.43,h,20,'steel',phase(t,-2,2))
        m.flare(h,18*(1-release),0,'lightning')
    if f<=0:return
    u=sample(26)
    if up and t>=3:
        # The spear pulls a zigzag up from under the target.
        s=np.linspace(max(3,t-4),min(t,12),21)
        p=np.stack([shock(a,name) for a in s])
        m.flow('Voltage',p,61*bulge(sample(21))*f,'steel',f)
        foot=V(91,76)
        discharge(m,foot,e,t,4,f,27)
        for i in (0,1):
            p=along(foot,e,.34+.32*i)
            discharge(m,p,p+V(65+i*19,-45+32*i)*f,t,6+i,f,14)
    else:
        # Flattened pressure front, followed by hot, broken branches.
        p=along(h,e,u)
        w=(67 if heavy else 51)*bulge(u,.74)*(1-.62*u)*f
        m.flow('Voltage',p,w,'steel',f)
        line(m,'Plasma',h,e,14*f,'lightning',f)
        if heavy:
            for i in range(4):
                a,b=fork(t,i)
                discharge(m,a,b,t,i+1,f,12)
        for j in (-1,1):
            # Successive leaders detach from points behind the hot nose.
            base=along(h,e,.71+.09*j)
            v=V(24+15*j,j*(52+19*sin(.73*t+j)))*phase(t,2,7)
            discharge(m,base,base+v,t,j+13,.88*f,9)
        line(m,'Thread',h,e,4*f,'ivory',f)
    discharge(m,h,e,t,0,f,19)
    m.flare(e,26*f,0,'lightning')

projects={
    'Squall':(26,arrow),'Shear':(26,shear),'Twister':(23,vortex),
    'Sunjet':(19,beam),'Daybreak':(28,flare),
    'Primer':(10,lambda m,t:muzzle(m,t,'gold')),'Nock':(10,lambda m,t:muzzle(m,t,'sky')),
    'Gravity':(13,pellet),'Collapse':(25,rift),
    'Scissors':(24,lambda m,t:volley(m,t,False)),
    'Downpour':(29,lambda m,t:volley(m,t,True)),
    'Jab':(15,lambda m,t:thrust(m,t,'Jab')),
    'Overload':(19,lambda m,t:thrust(m,t,'Overload')),
    'Uppercut':(19,lambda m,t:thrust(m,t,'Uppercut'))
}

def contacts(name,t):
    if name=='Shear' and 4<=t<=19:
        for i in (-1,1):
            yield split(t-1,i),split(t,i),16
    if name in ('Squall','Shear') and t<21:
        yield X*shaft(t-1),X*shaft(t),21
    if name=='Twister' and 2<=t<=17:
        for s in np.linspace(0,phase(t,-2,6),7):
            p,r=funnel(t,s)
            yield p-X*r*.85,p+X*r*.85,28
    if name=='Sunjet' and 1<=t<=15:
        a,b,f=jet(t)
        yield X*a,X*b,34*f
    if name=='Daybreak' and 9<=t<=20:
        if t<=15:yield V(28,-288),V(0,15),45
        r=147*phase(t,8,16)
        yield V(-r,5),V(r,5),25
        for i in range(-6,7,2):
            yield O,flare_tip(t,i),23
    if name=='Collapse':
        if t<=10:
            r=horizon(t)
            yield -X*r*.65,X*r*.65,max(16,r*1.85)
        if 12<=t<=16:
            d=rot(-.34)*168*phase(t-11,-1,3)
            yield -d,d,27
    if name in ('Scissors','Downpour'):
        rain=name=='Downpour'
        for i in knives(rain):
            if 0<flight(t,i,rain) and flight(t-1,i,rain)<1:
                yield knife(t-1,i,rain),knife(t,i,rain),16
    if name in ('Jab','Uppercut','Overload') and 3<=t<=(9 if name=='Jab' else 13):
        h=head(t,name)
        e=shock(t,name)
        yield h*.22,h,21
        yield h,e,24
        if name=='Uppercut':
            yield V(91,76),e,28
            for i in (0,1):
                p=along(V(91,76),e,.34+.32*i)
                yield p,p+V(65+i*19,-45+32*i)*phase(t,1,5)*(1-phase(t,9,17)),14
        if name=='Overload':
            for i in range(4):
                a,b=fork(t,i)
                if length(b-a)>4:yield a,b,12

def export():
    def vec(p):
        return f'new({p[0]:.4f}f,{p[1]:.4f}f)'
    out=Path(__file__).resolve().parents[2]/'Aftertides/Items/Armory/JetTracks.g.cs'
    text=['// Generated by Tools/Jet/kinetic.py. Local coordinates in game pixels.',
          'using Microsoft.Xna.Framework;','','namespace Aftertides;','',
          'public sealed partial class WakeTrace','{']
    for name,(duration,_) in projects.items():
        if name=='Gravity':
            samples=[seed(t) for t in range(13)]
        elif name in ('Jab','Overload','Uppercut'):
            samples=[lance(t,name) for t in range(24)]
        else:samples=[]
        if samples:
            text.append(f'    static readonly Vector2[] {name}Pose = {{')
            text.extend('        '+vec(p)+',' for p in samples)
            text.append('    };')
        if name=='Gravity':continue
        text.append(f'    static readonly JetBar[][] {name}Path = {{')
        for t in range(duration):
            row=', '.join(f'new({vec(a)}, {vec(b)}, {w:.2f}f)' for a,b,w in contacts(name,t))
            text.append('        new JetBar[] { '+row+' },' if row else '        System.Array.Empty<JetBar>(),')
        text.append('    };')
    out.write_text('\n'.join(text+['}','']))
