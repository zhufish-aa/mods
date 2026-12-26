"""Paths in local pixels, +y down. No world simulation depends on a renderer."""
from math import pi,tau,sin,cos,atan2
from pathlib import Path
import numpy as np
from Stage import V,rot,side,unit,ease,phase,key
from motion import X,Y,O,sample,along,curve,bend,bulge

def norm(v):return v/max(.001,np.linalg.norm(v))
def beam(m,a,b,w,ink,f=1,kind='Edge',j=0):
    if f<=0 or w<.15 or np.linalg.norm(b-a)<.8:return
    u=sample(8)
    m.flow(kind,along(a,b,u),w*bulge(u,.63),ink,f,j)
def shard(m,p,d,size,w,ink,f,j=0):
    if f<=0 or w<.2:return
    u=sample(5)
    s=along(p-d*size,p,u)
    a=s+side(d)*(np.array([0,.29,.39,.17,0])*w)[:,None]
    b=s-side(d)*(np.array([0,.41,.45,.30,0])*w)[:,None]
    m.film('Shard',a,b,ink,f,seed=j)

# 41 — Unbroken draw, reverse lift, overhead finish. The last key of each
# guard is the first key of the next. Wrist angle is independent of the blade.
forms={'Unsheathe':0,'Backcut':1,'Sundering':2,'PyreCut':3}
release=[5,6,9,7]
def stance(t,i):
    # blade, elbow reach, torso pitch, vertical compression
    if i==0:
        a=key(t,(0,.37),(3,.63),(4,.54),(6,-.065),(8,-.34),(10,-.33),(15,-.21),(19,-.11))
        arm=key(t,(0,1.07),(2,2.04),(3,1.99),(5,-.15),(7,-.55),(11,-.36),(19,.41))
        lean=key(t,(0,.04),(3,-.12),(6,.38),(8,.38),(13,.22),(19,.10))
        dip=key(t,(0,1),(3,4),(6,2),(12,1),(19,0))
    elif i==1:
        a=key(t,(0,-.11),(3,.83),(4,.91),(6,.03),(8,-1.31),(10,-1.93),(12,-2.05),(19,-1.79))
        arm=key(t,(0,.41),(2,1.38),(4,.40),(6,-.74),(8,-1.38),(12,-1.69),(19,-1.27))
        lean=key(t,(0,.10),(3,.34),(6,.24),(9,-.22),(14,-.13),(19,-.08))
        dip=key(t,(0,0),(3,4),(5,3),(9,-1),(15,0))
    elif i==2:
        a=key(t,(0,-1.79),(4,-2.49),(6,-2.47),(7,-2.08),(9,-.17),(10,-.14),
              (12,.77),(14,.83),(16,.79),(19,.37))
        arm=key(t,(0,-1.27),(5,-1.94),(7,-.84),(9,.34),(10,.35),(13,.96),(19,1.07))
        lean=key(t,(0,-.08),(5,-.28),(7,-.09),(9,.40),(11,.43),(14,.36),(19,.04))
        dip=key(t,(0,0),(4,2),(7,-1),(9,3),(12,5),(14,4),(19,1))
    else:
        a=key(t,(0,.37),(4,.88),(5,.81),(8,-.49),(10,-1.22),(14,-1.27),(19,.37))
        arm=key(t,(0,1.07),(4,1.44),(7,-.64),(11,-1.16),(13,-1.18),(19,1.07))
        lean=key(t,(0,.04),(4,.32),(8,.12),(11,-.17),(15,-.11),(19,.04))
        dip=key(t,(0,1),(4,5),(9,-1),(14,0),(19,1))
    return a,arm,lean,dip
def grip(t,i):
    a,arm,lean,dip=stance(t,i)
    return a,95+13*cos(arm-a)+10*lean*cos(a)+dip*sin(a)
def blade(t,i):
    a,r=grip(t,i)
    return rot(a)*r
def cutPoint(t,i):
    g=t-release[i]
    s=phase(g,0,7)
    if i==3:return V(90+185*s,10-137*s)
    if i==0:return V(85+332*(1-(1-unit(g/7))**1.43),14-13*s)
    if i==1:return V(94+268*s,21-91*s**1.58)
    return V(84+332*s,-16+46*s-24*phase(g,5,9))
def tear(t,i):
    a=t-8-i*1.13
    base=V(103+46*i,21-17*i)
    v=V(53+20*cos(i*2),-(95+37*sin(i*2+1)))
    return base,base+v*phase(a,-1,3),a
def draw(m,t,i):
    u=sample(33)
    g=t-release[i]
    p=blade(t,i)
    if g<0:
        # Charge moves from the guard to the point. Only the heavy cut holds.
        q=p*(.24+.74*phase(g,-6,-1))
        m.flare(q,(32 if i==2 else 17)*phase(t,-1,3),grip(t,i)[0],'silk')
        beam(m,q*.57,q,14 if i==2 else 8,'scarlet',.81,'Steel')
        if i==2:
            for j in (-1,1):
                k=curve(p*.28,p*.5+Y*23*j,q*.95+X*17*j,q,u)
                m.flow('Fire',k,11*bulge(u)*phase(t,1,6),'scarlet',.79,j)
    if -2<=g<8:
        h=1-phase(g,3,8)
        # Sweep on the arc-length clock. Do not pile up bright ribbons while
        # the wrist arrests the sword for one tick on contact.
        samples=np.linspace(max(release[i]-2,t-(3.8 if i==0 else 4.7)),min(t,release[i]+4),len(u))
        track=np.stack([blade(a,i) for a in samples])
        start=(.44 if i==0 else .19)+.35*(1-u)**1.6
        w=(18,28,43,29)[i]
        m.film('Slash',track*start[:,None],track*1.024,'scarlet',h*bulge(u,.28))
        m.flow('Steel',track*.9,w*h*bulge(u,.45),'scarlet',h)
        m.flow('Edge',track*1.012,5.1*bulge(u,.51),'silk',h)
        m.flare(track[-1],(34 if i==2 else 21)*h,grip(t,i)[0],'silk')
    if g<=0:return
    p=cutPoint(t,i)
    f=1-phase(g,5,10)
    if f<=0:return
    if i==0:
        # Iaido. A single hot seam races through the target at hip level.
        tail=cutPoint(max(release[i],t-5),i)
        k=bend(tail,(tail+p)*.5+Y*3,p,u)
        m.flow('Steel',k,(21+8*u)*bulge(u)*f,'scarlet',f)
        m.flow('Edge',k,5*bulge(u)*f,'silk',f)
        shard(m,p+X*9,X,47*f,12*f,'silk',f)
        m.flare(p,26*f,0,'silk')
    if i==1:
        # Catch the underside of the target and rake upward, leaving the
        # narrow upper end free of the wider curl trailing from its heel.
        tail=cutPoint(max(release[i],t-4),i)
        k=bend(tail,(tail+p)*.5+Y*32,p-Y*13,u)
        m.flow('Fire',k,(11+37*u)*bulge(u,.72)*f,'scarlet',f)
        m.flow('Steel',k-Y*(7*bulge(u))[:,None],17*f*bulge(u),'copper',f)
        m.flow('Edge',k-Y*(10*bulge(u))[:,None],4*bulge(u)*f,'silk',f)
        m.flare(p-Y*9,21*f,-1.04,'silk')
    if i==2:
        s=phase(g,0,4)
        front=bend(p+V(-18+11*s,-52-8*s),p+V(35+11*s,5),p+V(-42-46*s,54+7*s),u)
        v=bulge(u,.69)
        tail=front-X*((28+54*s)*v)[:,None]-Y*(19*v*np.sin(u*3.7+t*.41))[:,None]
        m.film('Fire',tail,front,'scarlet',f*.94*v)
        m.flow('Steel',front,33*f*v,'scarlet',f)
        m.flow('Edge',front,5*f*v,'silk',f)
        m.flare(p,29*f,-1,'silk')
    if i==3:
        a=cutPoint(max(7,t-5),i)
        tip=p+V(12,-4)
        k=bend(a,along(a,tip,.58)+V(0,14),tip,u)
        m.flow('Steel',k,29*bulge(u)*f,'scarlet',f)
        m.flow('Edge',k,4*bulge(u)*f,'silk',f)
        m.flare(tip,26*f,-.6,'silk')
        for i in range(4):
            a,b,g=tear(t,i)
            if g<0 or g>9:continue
            f=1-phase(g,2,9)
            delta=b-a
            k=curve(a, a+delta*.34+V(20,7), a+delta*.72+V(-14,-11), b, u)
            w=(38+11*cos(i*4))*phase(g,-.4,2)*f*bulge(u,.71)
            m.flow('Fire',k,w,'scarlet',f,i)
            m.flow('Fire',k-X*(w*.26)[:,None],w*.52,'copper',f,i)
            m.flow('Edge',k,w*.103,'sun',f*.91,i)
            m.flare(a,30*f,0,'sun')

# 29 — Raised in the hand, a spinning axe travels on two separate arcs.
# The hand catches it on its fourth full turn. The wake is shed by the edge.
def windup(t):
    return key(t,(0,-.97),(2,-1.62),(4,-.38),(7,.33),(17,.11),(23,.31),(25,-.54),(28,-.95)),87
def axe(t):
    if t<4 or t>=24:
        a,r=windup(t)
        return rot(a)*58,a
    start=rot(windup(4)[0])*58
    end=rot(windup(24)[0])*58
    s=(t-4)/20
    p=curve(start,V(306,-85),V(392,-17),V(281,10),phase(t,4,12.5)) if t<12.5 else curve(V(281,10),V(255,84),V(104,50),end,phase(t,12.5,24))
    spin=windup(4)[0]+s*(tau*4+windup(24)[0]-windup(4)[0])
    return p,spin
def tooth(t):
    p,a=axe(t)
    return p+rot(a)*29+side(rot(a))*21
def throw(m,t):
    if t<3:return
    u=sample(31)
    p,a=axe(t)
    f=1-phase(t,22,27)
    if 5<=t<=24:
        # The inside of the wake lags the blade. It breaks into wisps at the turn.
        k=np.stack([axe(s)[0] for s in np.linspace(max(4,t-6),t,len(u))])
        for j in (0,1):
            c=k+Y*((7+10*j)*np.sin(u*(4+2*j)+t*.54+2*j)*bulge(u))[:,None]
            m.flow('Squall',c,(47-20*j)*bulge(u),'jade' if not j else 'sea',f,j)
    k=np.stack([tooth(s) for s in np.linspace(max(1.2,t-2.65),t,len(u))])
    m.flow('Squall',k,(8+30*u)*bulge(u,.58),'jade',f)
    m.flow('Edge',k,(3+2*u)*bulge(u,.74),'sea',f)
    if 4<=t<24:
        if hasattr(m,'axe'):m.axe(p,a)
        else:
            v=rot(a)
            beam(m,p-50*v,p+42*v,9,'metal')
            beam(m,p+27*v-side(v)*14,p+29*v+side(v)*25,33,'sea')
        m.flare(tooth(t),15,a,'sea')
    if 10<=t<21:
        h=t-10
        for i in (0,1):
            s=np.linspace(0,phase(h,-1,6),len(u))
            c=curve(axe(10+i)[0],V(398,-63+i*32),V(373,133-i*77),V(221,106-i*44),s)
            fade=1-phase(h,2+i,10)
            m.flow('Squall',c,(42-23*i)*bulge(u)*fade,'sea',fade,i)

# 47 — A forked electrical channel grows in steps from the crystal.
# Segments branch at discharge sites. The alternate builds towards the cursor.
def wire(a,b,n,seed,width):
    u=sample(n)
    v=side(norm(b-a))
    noise=np.random.default_rng(279+seed).normal(0,1,n)
    noise[1:-1]+=.8*np.sin(u[1:-1]*14+.34*seed)
    return along(a,b,u)+v*(width*bulge(u,.33)*noise)[:,None]
def arc(m,k,w,f,j):
    u=sample(len(k))
    if f<=0:return
    sizes=w*(1.15-.73*u)*(.79+.3*np.sin(u*19+j))
    m.flow('Corona',k,sizes*2.48,'iris',f,j)
    m.flow('Edge',k,sizes*.49,'bolt',f)
    if w>=9:
        # A thin, travelling return stroke separates near high curvature.
        branch=k+side(norm(k[-1]-k[0]))*(.75*sizes*bulge(u)*np.sin(11*u+m.t*.92+j))[:,None]
        m.flow('Edge',branch,1.84*bulge(u),'iris',f*.79,j)
def spark(t):
    return V(302*unit((t-1)/4),0)
def conduit(m,t):
    m.burst(O,t,'bolt',27)
    if t<2:return
    f=1-phase(t,8,16)
    if f<=0:return
    k=wire(O,spark(t),23,27+t//2,11)
    arc(m,k,12+6*sin(t*3)**2,f,0)
    for j in range(6):
        p=k[3+j*3]
        d=V(39+24*sin(j*31),(-1 if j%2 else 1)*(31+27*cos(j*4)))
        q=wire(p,p+d,8,t//3+31*j,6)
        arc(m,q,5.3,f*(.62+.37*sin(t+j)),j)
    if t>=5:
        m.burst(k[-1],t-5,'bolt',42)
        for j in (1,-1):
            a=t-5
            p=k[-1]
            q=p+V(62,j*63)*phase(a,-1,4)
            arc(m,wire(p,q,11,t//2+j+7,9),11,1-phase(a,2,8),j)
def storm(t,j):
    a=t-1.7*(j%3)
    p=rot(.19+1.36*j)*(146+35*sin(j*13))
    return p,p*(1-phase(a,-1,7)),a
def collapse(m,t):
    if t<12:
        for j in range(5):
            p,q,a=storm(t,j)
            if not 0<=a<9:continue
            k=wire(along(p,q,phase(a,3,8)),q,13,57*j+t//2,9)
            arc(m,k,9,1-phase(a,5,9),j)
            m.flare(q,17,0,'iris')
    m.burst(O,t-6,'bolt',68)
    if 6<=t<22:
        u=sample(23)
        for j in range(5):
            a=t-6-.62*(j%3)
            if a<0:continue
            d=rot((-.28,.33,2.56,3.38,-1.4)[j])*V(181,136)*(1+.15*cos(3*j))
            p=d*phase(a,-1,5)
            k=wire(p*phase(a,2,9),p,12,7*j+t//2,11)
            f=1-phase(a,3,12)
            arc(m,k,11,f,j)
            q=bend(p*.25,d*.54+side(d)*.06,p,u)
            m.flow('Mist',q,20*bulge(u)*f,'iris',f*.57,j)
def charge(m,t):
    u=sample(15)
    for j in (1,-1):
        p=V(8,32*j)*(1-phase(t,-1,5))
        f=1-phase(t,3,8)
        arc(m,wire(p,O,7,t//2+j+1,4),7,f,j)
    m.burst(O,t,'bolt',27)

# 78 — The booster coughs first, then catches. In-game, the origin of
# this assembly advances towards the captured aim point, independent of recoil.
def flight(t):
    k=unit(t/14)
    return (.48*k+.52*k*k)
def missile(t,i):
    s=unit(t/14)
    return V(-i*i*18*sin(pi*s),i*78*sin(pi*s)+(-13 if i==0 else -32)*sin(tau*s))
def rocket(m,t,multi):
    u=sample(24)
    for i in ([-1,0,1] if multi else [0]):
        p=missile(t,i)
        d=norm(V(15+1.25*t,0)+p-missile(t-1,i))
        if t>14:continue
        size=.69 if multi else 1
        if t<14:
            shard(m,p+d*11*size,d,35*size,18*size,'metal',1)
            shard(m,p+d*13*size,d,17*size,13*size,'copper',1)
        # Reconstruct previous positions in local space for the jet wake.
        samples=np.linspace(max(-.22,t-6),t,len(u))
        y=np.stack([missile(a,i)+X*(flight(a)-flight(t))*274 for a in samples])
        y-=d*(17*size)
        z=1-phase(t,13,15)
        ripple=Y*(np.sin(18*u+t*.86+i)*6*(1-u))[:,None]
        m.flow('Soot',y+ripple,(49-28*u)*size*bulge(u,.37),'ash',.93*z,i)
        m.flow('Fire',y+ripple*.57,(12+14*u)*size*bulge(u,.69),'copper',z,i)
        beam(m,p-d*56*size,p-d*13*size,8*size,'sun',z)
        m.flare(p-d*19*size,18*size,0,'sun')
def tube(m,t):
    f=1-phase(t,1,8)
    for j in (0,1):
        p=O if j==0 else -X*89
        v=X if j==0 else -X
        for i in range(3):
            q=p+v*(31+5*t+i*14)+Y*(i-1)*(8+3*t)
            beam(m,p,q,26*f,'copper',f,'Fire',i)
            beam(m,p,q*.65+p*.35,7*f,'sun',f)
    m.burst(O,t,'sun',30)
def lobe(t,j):
    g=t-(j%4)*.57
    s=phase(g,-1,6+.32*(j%3))
    v=rot((.10,-.66,-1.35,-2.03,2.8,-2.81,1.17,-1.1,-2.35)[j])*V(1,.97)
    r=(64+25*cos(4*j))*s
    return v*r-Y*(.37*max(0,g-3)**1.81),v,g
def blast(m,t):
    # Rising pockets of smoke roll outward, exposing then covering their cores.
    u=sample(25)
    m.burst(O,t,'sun',80)
    for j in (6,3,8,5,2,1,7,0,4):
        p,v,g=lobe(t,j)
        if g<0:continue
        f=1-phase(g,6,15+.57*(j%4))
        r=(23+12*cos(j*17)+13*phase(g,3,12))*phase(g,-2,4)
        a=atan2(v[1],v[0])+g*.134
        ang=a+(u-.5)*2.46
        k=p+np.stack([np.cos(ang),np.sin(ang)],axis=1)*r*(.64+.11*np.sin(u*21+.4*g))[:,None]
        h=1-phase(g,3,10)
        m.flow('Soot',k,r*1.47*f*bulge(u,.41),'ash',f,j)
        m.flow('Fire',k-v*r*.35,r*1.21*h*bulge(u,.46),'copper',h,j)
        if g<8:m.flow('Fire',k-v*r*.53,r*.62*h*bulge(u,.78),'sun',h,j+7)
        if g<9:
            v0=rot(a-g*.134)
            k=curve(O,p*.41+v0*4,p-side(v0)*13,p+v0*r*.8,u)
            m.flow('Fire',k,(54+19*cos(j))*h*bulge(u,.44),'sun' if j%3==0 else 'copper',h,j)
    for i in range(12):
        a=t-.54*(i%4)
        if a<0:continue
        v=rot(4.71+2.31*sin(8*i))*V(25,23)*(1+.29*sin(i*6.1))
        p=v*(a+.42)*(1-.041*a)+Y*.86*a*a
        f=1-phase(a,2,10)
        if f<=0:continue
        beam(m,p-v*f*2.75,p,17*f,'copper',f,'Fire',i)
        beam(m,p-v*f*1.89,p,4*f,'sun',f)
        shard(m,p,norm(v+Y*a*1.72),10,7,'ash',f)

# 14 — String, arrowhead, ice sheets and the delayed volley.
def string(t):
    return key(t,(0,-16),(3,-32),(4,1),(5,5),(6,-8),(8,-2),(11,-5))
def nock(m,t):
    p=V(string(t),0)
    for j in (-1,1):
        # Taut pale filament between the two bow tips.
        k=along(V(-5,j*46),p,sample(6))
        m.flow('Edge',k,np.ones(len(k))*1.52,'ice',1-phase(t,16,21))
    if t<5:
        m.flare(p+X*42,17,0,'ice')
    m.burst(O,t-4,'ice',23)
def arrow(t,j):
    age=t-4-abs(j)*1.25
    if age<0:return X*(string(t)+49)
    u=unit(age/14)
    x=50+778*(u+.23*u*(1-u))
    return V(x,j*(44+8*abs(j))*sin(u*2.48*pi)*(.79-.22*u))
def rime(m,t,triple):
    u=sample(25)
    for j in ([-2,2,-1,1,0] if triple else [0]):
        g=t-4-abs(j)*1.25
        if g<0 and j!=0:continue
        p=arrow(t,j)
        d=norm(p-arrow(t-.24,j)) if .18<g<=14 else X
        f=1-phase(g,11,16)
        w=(.52 if j else 1)*(1.42 if triple else 1)*f
        if f<=0:continue
        if g>0:
            k=np.stack([arrow(a,j) for a in np.linspace(max(t-5.4,t-g),t,len(u))])
            m.flow('Frost',k,(18+22*u)*bulge(u)*w,'cold',f,j)
            m.flow('Edge',k,4.6*bulge(u)*w,'ice',f)
            for i in (-1,1):
                wing=k+side(d)*(i*bulge(u)*w*(16+7*np.sin(12*u-1.27*g+i)))[:,None]
                m.flow('Frost',wing,9*bulge(u)*w,'ice',.78*f,i)
        shard(m,p+X*5*w,d,53*w,18*w,'cold',f,j)
        shard(m,p+X*9*w,d,32*w,11*w,'white',f,j)
        beam(m,p-52*d*w,p,3*w,'white',f)
        if not j:
            for sideSign in (1,-1):
                e=p-d*16*w
                v=norm(d-side(d)*sideSign*.42)
                shard(m,e,v,27*w,11*w,'cold',f,sideSign)
        m.flare(p,15*w,0,'ice')

projects={
    **{name:(20,lambda m,t,k=i:draw(m,t,k)) for name,i in forms.items()},
    'Tomahawk':(27,throw),'Discharge':(17,conduit),'Fulmination':(23,collapse),'Capacitor':(10,charge),
    'Booster':(15,lambda m,t:rocket(m,t,False)),'Battery':(15,lambda m,t:rocket(m,t,True)),
    'Exhaust':(11,tube),'Detonation':(21,blast),
    'Hailshot':(21,lambda m,t:rime(m,t,False)),'Whiteout':(24,lambda m,t:rime(m,t,True)),
    'Bowstring':(21,nock)
}

def contacts(name,t):
    if name in forms:
        i=forms[name]
        g=t-release[i]
        if -1<=g<=3:
            for k in np.linspace(t-1,t,5):
                tip=blade(k,i)
                yield tip*.18,tip,25
        if 1<=g<=7:
            yield cutPoint(t-1,i),cutPoint(t,i),[22,30,49,28][i]
        if i==3:
            for j in range(4):
                p,q,g=tear(t,j)
                if 0<=g<4:yield p,q,27
    if name=='Tomahawk' and 3<=t<=24:
        for k in np.linspace(t-1,t,4):
            p,a=axe(k)
            yield p+rot(a)*7,tooth(k),45
        yield axe(t-1)[0],axe(t)[0],53
    if name=='Discharge' and 2<=t<=10:
        k=wire(O,spark(t),23,27+t//2,11)
        for a,b in zip(k,k[1:]):yield a,b,24
        if t>=5:
            for j in (-1,1):yield k[-1],k[-1]+V(62,j*63)*phase(t-5,-1,4),18
    if name=='Fulmination':
        for j in range(5):
            p,q,g=storm(t,j)
            if 0<=g<=7:yield along(p,q,phase(g,3,8)),q,21
        for j in range(5):
            a=t-6-.62*(j%3)
            if 0<=a<=5:
                v=rot((-.28,.33,2.56,3.38,-1.4)[j])*V(181,136)*(1+.15*cos(3*j))
                yield O,v*phase(a,-1,5),30
    if name in ('Booster','Battery'):
        for j in ([-1,0,1] if name=='Battery' else [0]):
            yield missile(t-1,j),missile(t,j)+X*9,22
    if name=='Detonation' and t<=7:
        for j in range(9):
            p,v,g=lobe(t,j)
            if g>=0:yield O,p+v*18,56
    if name in ('Hailshot','Whiteout'):
        for j in ([-2,-1,0,1,2] if name=='Whiteout' else [0]):
            g=t-4-abs(j)*1.25
            if 0<=g<=14:yield arrow(t-1,j),arrow(t,j),22 if j else 27

def export():
    def vec(p):return f'new({p[0]:.4f}f,{p[1]:.4f}f)'
    out=Path(__file__).resolve().parents[2]/'Aftertides/Items/Armory/RushTracks.g.cs'
    text=['// Generated by Tools/Rush/rush.py. Local pixels.','using Microsoft.Xna.Framework;',
          '','namespace Aftertides;','','public sealed partial class WakeTrace','{']
    text.append('    static readonly float[] RocketStep = { '+', '.join(f'{flight(t):.6f}f' for t in range(15))+' };')
    for name,(duration,_) in projects.items():
        if name in forms:
            text.append(f'    static readonly Vector3[] {name}Body = {{')
            for t in range(20):
                _,arm,lean,dip=stance(t,forms[name])
                text.append(f'        new({arm:.5f}f,{lean:.5f}f,{dip:.5f}f),')
            text.append('    };')
        if name in forms or name=='Tomahawk':
            text.append(f'    static readonly Vector2[] {name}Pose = {{')
            for t in range(29 if name=='Tomahawk' else 20):
                text.append('        '+vec(windup(t) if name=='Tomahawk' else grip(t,forms[name]))+',')
            text.append('    };')
        if name in ('Exhaust','Bowstring','Capacitor'):continue
        text.append(f'    static readonly JetBar[][] {name}Path = {{')
        for t in range(duration):
            row=', '.join(f'new({vec(a)}, {vec(b)}, {w:.2f}f)' for a,b,w in contacts(name,t))
            text.append('        new JetBar[] { '+row+' },' if row else '        System.Array.Empty<JetBar>(),')
        text.append('    };')
    out.write_text('\n'.join(text+['}','']))
