"""Detached sword attacks. Time starts at each release, in game pixels."""
from math import sin,cos,pi
import numpy as np
from Stage import V,phase,unit,rot,side
from motion import sample,bulge,along,bend,curve,X,Y

def gale(h):
    # Leave the leading edge on the extended third cut. The two ends curl
    # backwards at different speeds while the edge keeps travelling.
    u=sample(27)
    q=unit(h/14)
    p=phase(h,-2,4)
    centre=V(253+202*(1-(1-q)**1.36),-30+36*phase(h,0,9))
    x=-(1-bulge(u,.81))*(46+66*q)*p + (u-.6)*(-20+80*q)
    y=(u-.45)*(115+72*q)*p
    return centre+np.stack([x,y],axis=-1)

def wind(m,h):
    p=gale(h)
    u=sample(len(p))
    power=phase(h,-1,2)*(1-phase(h,8,15))
    ridge=bulge(u,.68)
    last=gale(max(0,h-4))
    back=p-X*(11+33*power)*ridge[:,None]+(last-p)*ridge[:,None]*.27
    m.film('WindSlice',back,p,'jade',power*ridge)
    m.flow('Trace',p,4.3*ridge*power,'mint',power)
    m.flow('Silk',back*.5+p*.5,17*ridge*power,'mint',power)
    # Pressure pulls two curling streamers out of the moving edge.
    for j,k in enumerate([4,13,22]):
        head=p[k]
        tip=gale(max(0,h-5))[k]
        tail=tip-X*[4,97,39][j]
        tail[1]+=(j-1)*-16+21*sin(h*.56+j)
        path=curve(tail,tail+V(42,16*cos(j+h*.39)),head-V(47,22*(j-1)),head,u)
        a=power*(.86 if j==1 else .64)
        m.flow('Wind',path,(21+5*cos(4*j))*bulge(u), 'jade',a,j)
        m.flow('Trace',path,1.8*bulge(u),'mint',a*(.68+.32*np.sin(12*u-.43*h)))
    m.flare(p[15],18*power,.12,'mint')

def breaker(h,back):
    # Low rolling fronts; leave a clear gap around the wielder. At full
    # pressure the leading lip outruns the detaching plume above it.
    q=unit(h/10)
    dist=39+(157 if back else 296)*(1-(1-q)**1.53)
    height=(57 if back else 123)*phase(h,-1,4)*(1-.74*phase(h,6,11))
    lean=13+54*q
    u=sample(27)
    lead=V(dist,26)
    p=curve(lead,lead+V(4,-height*.57),lead+V(-lean*.78,-height*1.1),
            lead+V(-lean-13,-height),u)
    p[:,0]*=-1 if back else 1
    return p

def quake(m,h):
    u=sample(27)
    power=phase(h,-1,1)*(1-phase(h,6,11))
    m.burst(V(78,15),h,'silver',58)
    for back in (False,True):
        p=breaker(h,back)
        j=-1 if back else 1
        a=power*(.62 if back else 1)
        crest=bulge(u,.59)
        rear=p.copy()
        rear[:,0]-=j*(26+54*crest)*a
        rear[:,1]+=18*crest
        m.film('Surge',rear,p,'steel',a*(1-u**4))
        m.flow('Trace',p,5*crest,'silver',a)
        # Horizontal scouring and upward pressure move on distinct axes.
        for k in range(4):
            head=p[[2,6,13,21][k]]
            length=(56+69*phase(h,-1,6)+18*cos(33*k))*j
            tail=V(head[0]-length,21-4*k+6*cos(5*k+.6*h))
            c=curve(tail,tail+V(.4*length,7),head-V(.46*length,12*sin(h*.56+k)),head,u)
            m.flow('Gust',c,(12+14*crest)*crest,'steel',a*(1-.12*k),k)
            if k==2:m.flow('Silk',c,9*crest,'moon',a*.7)
            if k in (0,2):m.flow('Trace',c,2.6*crest,'silver',a)
        foot=p[0]
        impact=along(V(j*24,24),foot+X*j*11,u)
        impact[:,1]+=2*np.sin(12*u+h)
        m.flow('HotEdge',impact,(1+6*u)*crest,'silver',a*unit(.39+u))
        m.flare(foot,35*a,0,'silver')
