"""Motion in game pixels and zero-based 60 Hz ticks. The same sampling functions
supply the deforming Effekseer meshes and the tModLoader contact tracks."""
from math import pi, tau, sin, cos
import numpy as np
from Stage import V, rot, unit, ease, phase

O=V(0,0)
X=V(1,0)
Y=V(0,1)

def sample(n=23):
    return np.linspace(0.,1.,n)

def along(a,b,s):
    return a+np.asarray(s)[...,None]*(b-a)

def bend(a,b,c,s):
    return along(along(a,b,s),along(b,c,s),s)

def curve(a,b,c,d,u):
    return along(bend(a,b,c,u),bend(b,c,d,u),u)

def bulge(u,p=.65):
    return np.maximum(0,np.sin(pi*u))**p

# 79. One pitched crest runs away from the hand. The trough then rushes back.
def tide(t):
    if t<18:
        q=(t+1)/18
        return 400*(1-(1-q)**1.34), (39+76*phase(t,-1,11))*(1-.39*phase(t,14,18))
    q=unit((t-18)/15)
    return 400*(1-ease(q)), 59*(1-.46*phase(t,24,33))

def ridge(t,s):
    x,h=tide(t)
    sign=1 if t<18 else -1
    travel=phase(t,-1,6) if t<18 else phase(t,17,24)
    roll=phase(t,4,17) if t<18 else phase(t,20,31)
    tail=V(x-sign*158*travel,h*.66)
    top=V(x-sign*(23-19*roll),-h*.78)
    tip=V(x+sign*(16+9*travel),h*(-.49+.67*roll))
    return (curve(tail,tail+V(102*travel*sign,-8),top+V(-96*travel*sign,11),top,unit(s/.72))
            +curve(top,top+V(39*sign,-7),tip+V(14*sign,-31),tip,unit((s-.72)/.28))-top)

def tidewall(m,t):
    u=sample(36)
    x,h=tide(t)
    j=1 if t<18 else -1
    weight=(1-.4*phase(t,14,18)) if t<18 else .87*(1-phase(t,31,38))
    p=ridge(t,u)
    foot=curve(p[0],p[0]+V(48*j,8),V(x+j*18,h*.76),p[-1],u)
    m.film('Water',foot,p,'ocean',weight,edge=bulge(u,.38))
    for i in range(5):
        root=foot[9+4*i]
        crest=p[24+i*2]
        q=curve(root,root+V(52*j,-12),crest+V(-36*j,-3),crest,u)
        m.flow('Uplift',q,(20+14*cos(7*i))*bulge(u),'ocean',.85*weight,i)
    m.flow('Breaker',p,(21+.17*h)*bulge(u,.59),'ocean',weight)
    m.flow('Foam',p-Y*5,13*bulge(u,.44),'foam',weight)
    for i in range(3):
        start=ridge(t,.61+.16*i)
        tip=start+V(j*(23+17*cos(t*.45+i)),-18+13*i+14*sin(t*.43+i*3))
        wave=bend(start,start+V(22*j,-28+i*9),tip,u)
        m.flow('Foam',wave,9*bulge(u),'foam',weight,i+1)
    m.burst(V(400,3),t-16,'foam',57)

# 50. Opening blast, then a tighter burst, both fixed to the muzzle.
def pellets(t):
    if t<0 or t>=18:return []
    k=t%9
    n=5 if t<9 else 3
    return [rot(a)*(k+1)*(43+3*cos(i*4.77)) for i,a in enumerate(
        np.linspace(-.226,.226,5) if n==5 else (-.103,.013,.119))]

def sandshot(m,t,delay=0):
    u=sample(17)
    k=t
    if t<9:
        t+=delay
        for i,p in enumerate(pellets(t)):
            v=p/(k+1)
            tail=v*max(0,k-1.6)
            track=bend(tail,(tail+p)*.5+V(0,4*sin(i*11+t)),p,u)
            m.flow('Wind',track,(10+4*cos(i*2))*bulge(u),'sand',.86,i)
            m.flow('Cutter',track[-8:],7*bulge(sample(8),.42),'gold',.98,i)
            m.flare(p,19,0,'gold')
            # The accelerated round leaves a fine path long after its head passes.
            m.flow('Trace',along(p-v*min(k+.9,4.3),p,u),1.8*bulge(u,.35),'gold',.94*u,i)
        for i in range(5):
            tip=rot(.61*sin(7*i))*(50+34*cos(i*11)+3*k)
            m.flow('Gust',bend(O,tip*.56+V(0,11*sin(i*4+t)),tip,u),19*bulge(u),'gold',1-phase(k,0,6),i)
        m.burst(X*18,k,'gold',45)
    elif t<13:
        for i,p in enumerate(pellets(8+delay)):
            v=p/9
            m.flow('Trace',along(p-v*(13-t)*.67,p,u),1.3*bulge(u),'gold',.6*(1-phase(t,8,13)),i)

# 43. A bolt grows down a broken ionisation path, then discharges. The
# successive strike locations march in the cast's facing direction.
def lightning(i):
    rng=np.random.default_rng(446+17*i)
    u=sample(23)
    x=rng.normal(0,7,len(u))+17*np.sin(u*14+i*3)
    return np.stack([82*i+x*(1-u**3),-202*(1-u)],axis=1)

def thunder(m,t):
    for i in range(3):
        k=t-i*10
        if k<0 or k>=14:continue
        p=lightning(i)
        shown=min(23,6+6*k)
        strength=1-phase(k,4,13)
        end=p[shown-1]
        q=p[:shown].copy()
        q[:,0]+=np.sin(np.arange(shown)*3+k*1.2)*min(4,k)*(1-phase(np.arange(shown),17,22))
        voltage=phase(k,1,3)*(1-phase(k,4,8))
        width=(1.2+11*voltage)*(.82+.27*np.cos(np.arange(shown)*2.62+i+.77*k))
        m.flow('Skylight',q,width*1.67,'violet',strength,i)
        m.flow('Shaft',q,width*.38,'foam',strength,i)
        for j in range(3,shown-5,5):
            rng=np.random.default_rng(42*i+j)
            u=sample(11)
            branch=along(q[j],q[j+5]+X*(1 if j%2 else -1)*rng.uniform(27,57),u)
            branch[:,0]+=rng.normal(0,6,len(u))*bulge(u)
            m.flow('Rain',branch,7*bulge(u),'violet',strength*(1-u),i+j)
            m.flow('Trace',branch,1.6*(1-u),'violet',voltage*(1-u),i+j)
        if k>=3:
            for sideway in (-1,1):
                u=sample(16)
                d=sideway*(16+45*phase(k,2,10))
                arc=bend(end,end+V(d*.73,-32),end+V(d,-13),u)
                m.flow('Arc',arc,9*bulge(u),'violet',strength,sideway)
            m.burst(end,k-3,'foam',63)

# 35 and 75 use differently shaped hot projectiles. The former runs
# from the staff to the cursor. The latter follows a piercing ice lance.
def bow(m,t,head,r,ink):
    # Gas peels off the pressure front. The leading edge stays in focus while
    # the two shoulders curl, flatten, then tear at different velocities.
    u=sample(25)
    a=(u-.5)*2.97
    radius=r*(.41+.59*phase(t,-1,3))
    x=(np.cos(a)-1)*radius*(1.19+.22*np.sin(a+t*.5))
    y=np.sin(a)*radius*(.92+.06*np.sin(4*a-.56*t))
    rim=head+np.stack((x,y),axis=1)
    field=bulge(u,.58)
    skirt=rim-X*radius*(1.25+.34*np.sin(13*u-t*.72))[:,None]
    m.film('Pressure',skirt,rim,ink,.7*field,edge=field)
    m.flow('HotEdge',rim,field*5.1,ink,1)
    m.flow('Trace',rim,field*2.4,ink,1)
    for i in (-1,1):
        start=rim[3 if i<0 else -4]
        tip=start+V(-radius*(1.2+.68*phase(t,-1,4)),(6+3*sin(t*.6+i))*i)
        warp=bend(start,start+V(-12,6*i),tip,u)
        m.flow('Trace',warp,1.4*bulge(u,.31),ink,(1-u)*.9,i)

def bolt(m,t,head,r):
    u=sample()
    for i in range(4):
        tip=head+V(-5+2*i,4*sin(i*7))
        back=head+V(-(66+14*i)*phase(t,-3,4),r*.65*sin(i*2.6+t*.38))
        p=curve(back,back+V(38,12*sin(t*.48+i)),tip+V(-29,(i-1.4)*r*.9),tip,u)
        m.flow('Firetrail',p,(r*.82+6*sin(i*8))*bulge(u,.59),'ember',.84,i)
    bow(m,t,head,r,'ember')
    m.flare(head-X*8,29,0,'gold')

def fireball(m,t):
    bolt(m,t,O,32)

def plume(t,i):
    a=2.4*i+.7
    age=unit((t-i%4*.71)/17)
    return rot(a)*(.76+.23*sin(i*6.71))*phase(age,0,.68)+V(.09*age,-.52*age**2)

def inferno(m,t):
    u=sample(17)
    for i in range(14):
        d=i%4*.71
        life=phase(t,d-2,d+2)*(1-phase(t,8+d,17+d))
        tip=plume(t,i)*129
        v=rot(2.4*i+pi/2+.7)
        base=plume(max(0,t-6),i)*98
        offset=v*(20+15*sin(3*i+.38*t))
        p=curve(base,base+offset,tip-offset*.6,tip,u)
        width=(47+18*sin(i*7))*(1-.46*u)*bulge(u,.5)
        m.flow('Flame',p,width,'ember',life*.9,i)
        if i%3==0:m.flow('HotGas',p+offset*.13,width*.48,'gold',life*.83,i)
    m.burst(O,t,'gold',91)
    # The fire front ruptures in the direction of the expanding gas.
    for i in (0,1,3,4,6,7,10):
        age=t-(i%4)*.71
        if age<3 or age>13:continue
        end=plume(t,i)*143
        mid=plume(t-1,i)*127
        p=bend(plume(t-2,i)*121,mid+rot(2.4*i+pi/2+.7)*8,end,u)
        m.flow('Trace',p,(2.1+cos(7*i))*bulge(u,.41),'gold',1-phase(age,5,12),i)

def fire_length(t):
    return (54+235*phase(t,-1,8))*(1-phase(t,21,31))

def flamethrower(m,t):
    u=sample()
    cutoff=phase(fire_length(t),5,82)
    if not cutoff:return
    for j in range(6):
        r=(.86+.14*cos(j*4+t*.42))*fire_length(t)
        p=along(O,V(r,0),u)
        p[:,1]+=cutoff*(u*(11*(j-2.5)+17*np.cos(u*9-t*.57+5*j))-22*u**3)
        m.flow('Flame',p,(17+32*u)*bulge(u,.5),'ember',.85,j)
        if j in (2,3):m.flow('HotGas',p,18*bulge(u)*cutoff,'gold',.85*cutoff,j)
    m.flare(X*17,27*cutoff,0,'gold')

def lance(t):
    return V(min(12,max(0,t+1))*37,0)

def frostfire(m,t,hot=False):
    if t<12:
        u=sample(21)
        tip=lance(t)
        if hot:
            bolt(m,t,tip,23)
        else:
            spine=along(lance(t-5),tip,u)
            m.flow('Current',spine,(8+22*u)*bulge(u,.48),'moon',.91)
            m.flow('Shaft',spine,4*bulge(u,.55),'foam',.97)
            for j in (-1,1):
                p=spine.copy()
                p[:,1]+=j*16*(1-u)*np.sin(u*4+t*.31)
                m.flow('Slipstream',p,11*bulge(u),'moon',.92,j)
            bow(m,t,tip,24,'moon')
            m.flare(tip,24,0,'foam')
    if t>=11:
        age=t-11
        ink='gold' if hot else 'moon'
        m.burst(lance(11),age,ink,47)
        u=sample(12)
        for i in range(6):
            v=rot(sin(12*i+1)*1.18)*(3+6*abs(cos(7*i)))
            p=lance(11)+V(-7,9*sin(i*3.9))+along(v*max(0,age-.7),v*(age+1),u)
            m.flow('Trace',p,2*bulge(u),ink,1-phase(age,2,6),i)

projects={'Tidewall':(39,tidewall),'Sandshot':(14,sandshot),'Volley':(14,lambda m,t:sandshot(m,t,9)),
          'Thunder':(35,thunder),'Frostfire':(18,frostfire),'EmberLance':(18,lambda m,t:frostfire(m,t,True)),
          'Fireball':(12,fireball),'Inferno':(20,inferno),'FlameJet':(32,flamethrower)}
