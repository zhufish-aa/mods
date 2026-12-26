"""Overture motion layout. Screen space, positive Y down, 60 samples per second."""
import math, random
import numpy as np
from math import sin, cos, pi, tau
from Stage import V, rot, side, ease, phase

def gear(t):
    vertical=t>=17
    u=(t-17)/26 if vertical else t/16
    axis=vertical*pi/2+.53*sin(u*tau)
    gap=25+101*(1-sin(pi*u))
    for j in (-1,1):
        a=pi*ease(u)*j+vertical*pi*.5+(j>0)*pi/6
        yield j,rot(axis)*(gap*j),a,gap,axis

def sweep(t):
    v=t>=18
    n=(t-18 if v else t)
    u=n/(25 if v else 17)
    last=max(0,n-1)/(25 if v else 17)
    axis=v*pi/2
    offset=(-1 if v else 1)*139*(ease(u)+ease(last)-1)
    return rot(axis),side(rot(axis)),offset,max(17,278*(ease(u)-ease(last)))

def choir(t):
    u=ease(t/23)
    return -1.25+2.5*u,176+42*sin(pi*u)

from energy import (layer, polar, warp, sheet, vein, mist, burn, embers,
                    frost, honey, cream, lavender, peach, sky, mint, fire)

projects={}

def patina(t):
    return 1-.42*phase(t,23,31)

def spindle(m,t):
    for j,p,a,g,ax in gear(t):
        lock=phase(g,51,25)
        f=patina(t)
        angle=ax+(j<0)*pi
        # The tension rod pays out link by link behind each hub.
        k=0
        while 20+12*k<g:
            d=rot(angle)
            center=p-d*(20+k*12)+side(d)*(sin(k*.73-t*.36)*3)
            m.card(3,center,19,12-5*(k%2),angle+.1*cos(k),a=f*.7)
            k+=1
        plate=51 if j>0 else 55
        m.card(0,p+V(1,3),plate,plate,-a*.72,(91,83,102),f)
        for k in range(6):
            b=a+k*pi/3
            # Recess only the working teeth, never the exposed perimeter.
            r=32-10*lock*max(0,-cos(b-ax)*j)**4
            tooth=p+rot(b)*r
            m.card(1,tooth+V(-.4,2.3),23,20,b,(99,78,93),f)
            m.card(1,tooth,23,19,b,(255,250,213) if j>0 else (254,192,133),f)
        m.card(0,p,plate,plate,a,a=f)
        m.card(2,p,28,28,-a*1.44,a=f)

# A tangential wash behind the physical teeth, concentrated in the
# contact quadrant. Keep the brass, enamel and paid-out chain legible.
def heat(m,t):
    for j,p,a,g,ax in gear(t):
        u=np.linspace(.01,.99,23)
        for k in range(2):
            b=a+k*pi
            r=37+3*np.sin(u*4+.3*t)+9*(1-u)
            path=p+polar(b-j*(1-u)*2.2,r)
            sheet(m,path,np.sin(u*pi)*12,[fire,fire,honey,cream,honey,fire,fire],
                  patina(t)*.79*u**.4,(.87,-t*.082))
def valves(m,t):
    for j,p,a,g,ax in gear(t):
        u=np.linspace(0,1,17)
        for k in (0,1):
            b=ax+k*pi+j*1.05
            path=p+polar(b+j*(1-u)*1.8,35+(1-u)**2*13)
            vein(m,path,4*u,honey if k==0 else frost,u*patina(t)*.91)
        burn(m,p+V(-2,-2),14,frost,t*.12,.72*patina(t))
        burn(m,p+rot(a*2)*22,13,cream,t*.3,.94*patina(t))
    for strike in (8,30):
        if not 0<=t-strike<=10:continue
        for j in (0,1):
            direction=(strike==8)*pi/2+j*pi
            embers(m,t-strike,V(0,0),97+j,direction,.48,honey,8,1.19,.23,11)
        burn(m,V(0,0),58*phase(t-strike,6,0),honey,(strike==8)*pi/2)

projects['Escapement']=(44,[layer('RimHeat',heat,flow=True),
    ('RetractingPawls','Foundry','body',spindle),layer('ClutchHeat',valves,'light')])

import portico
projects['CloudGate']=(23,[layer('TwinCuts',portico.cut),
                          layer('Steel',portico.wake,flow=True),
                          layer('Sparks',portico.flare,'light')])

# The map is a rift through two drifting constellations. The individual
# banks propagate out of the travelling seam. No solid compass, ticks or grid.
def rift(m,t,flow=False):
    d,n,h,w=sweep(t)
    sign=1 if t<18 else -1
    c=n*h
    for j in (-1,1):
        s=np.linspace(.001,.999,32)
        f=np.sin(s*pi)**.41
        # Slice along a single sharp, uninterrupted seam. The taper and
        # wake, not the two end points, flex in the direction of travel.
        depth=warp(s,.32*t+j*1.5)
        p=c+d*(238*j*s)[:,None]
        path=p+n*(sign*(depth*2-5)*f)[:,None]
        width=(22+4*depth+8*np.sin(7*s-t*.62))*f+5*(1-s)
        if flow:
            sheet(m,path,width*1.63*j*sign,[lavender,lavender,sky,frost,frost,mint,frost],f,(1.14,-.119*t+j*.21))
            continue
        sheet(m,path,width*j*sign,'aurora',.87)
        core=p+n*(depth*.79)[:,None]
        sheet(m,core,w*.55*(1-.8*s**5)*j*sign,'abyss')
        vein(m,core,5*(1-s**4),frost)
        for k in (0,1):
            x=16+s*202
            y=(12+17*k+5*np.sin(11*s-t*.56+j))*np.sin(pi*s)
            trail=c+(d*j)*x[:,None]-n*(y*sign)[:,None]
            vein(m,trail,(2+2*k)*np.sin(pi*s),lavender if k else frost,.8)

def chart(m,t):
    # Each fleck retains the position and momentum of its birth tick.
    for age in range(1,11):
        born=t-age
        if born<0 or born<18<=t:continue
        d,n,h,w=sweep(born)
        direction=1 if t<18 else -1
        for j in (-1,1):
            rng=random.Random(740+born*17+j)
            x=rng.uniform(8,195)*j
            v=n*(.19*w*direction)+d*rng.uniform(2,5)*j
            q=n*h+d*x+v*age
            f=.87*phase(age,11,2)
            m.card(3,q,12,3.7,math.atan2(v[1],v[0]),frost if born%3 else cream,f)
            if born%4==0:m.card(2,q,9,13,.12,frost,f)
    d,n,h,w=sweep(t)
    c=n*h
    power=math.exp(-(h/45)**2)
    burn(m,c,31+26*power,cream,.14+t*.056,.83)
    for j in (-1,1):
        u=(t*.047+j*.21)%1
        p=c+j*d*(32+193*u)
        mist(m,p,127,63,sky,.76*sin(pi*u),math.atan2(d[1],d[0]))
        burn(m,p,28*sin(pi*u),mint,.2)
        burn(m,c+d*j*221,18,frost,t*.04)
projects['MeridianWake']=(44,[layer('SplitSky',rift),layer('SiderealDrift',lambda m,t:rift(m,t,True),flow=True),
                              layer('Parallax',chart,'light')])

# The Rest. One narrow and one broad swing; the third downbeat
# fills between five real pressure points instead of drawing five spokes.
def pulse(m,t,chorus,flow=False):
    angle,r=choir(t)
    gain=sin(t*pi/23)**.85
    u=np.linspace(.001,.999,65)
    f=np.sin(pi*u)**.63
    delay=(.6+1.38*gain)
    span=2.02 if chorus else .19
    theta=angle+(1-u)*span*.53-u*(delay+span*.48)
    # The sharp outer edge rides the same moving reach as the contact.
    radius=r-5-49*u**3+1.6*np.sin(u*11+t*.37)
    if chorus:radius+=5*np.cos(17*u+t*.32)
    path=polar(theta,radius)
    w=(55 if chorus else 35)+gain*21+8*warp(u,t*.41)
    edge=np.sin(pi*u)**.35
    depth=w*f*.85
    if flow:
        sheet(m,path,depth*1.55,[sky,lavender,peach,cream,peach,lavender,sky],f,(1.34,t*.105))
    else:
        sheet(m,path,depth,'lilac',edge)
        vein(m,path,8*f,cream)
        # Short hot lip and a separate, slowly shearing inner edge.
        lip=polar(theta,radius+depth*.20)
        vein(m,lip,8*edge,peach)
        inner=polar(theta-.16,radius-depth*(.74+.12*warp(u,t*.39)))
        sheet(m,inner,16*f,'coral',edge*.81)
        for k in (0,1):
            end=polar(theta-.13*k,radius+(17+11*k+2*warp(u,t*.39))*edge)
            vein(m,end,3.7*f,lavender if k else peach,edge)
    # Energy accelerates out of the hand, tracing only the leading cut.
    draw_angle=angle+.94*chorus
    path=polar(draw_angle-.018*(1-u)**2+.009*warp(u,.29*t),u*(r-70)+70)
    if flow:
        sheet(m,path,f*35,[sky,lavender,lavender,cream,peach,lavender,sky],f,(.83,-t*.099))
        return
    sheet(m,path,(18+11*gain)*f,'coral',edge)
    vein(m,path,5*f,cream)
    if chorus:
        s=np.linspace(-1.38,1.38,42)
        weight=np.exp(-((s-angle)*1.13)**2)
        z=polar(s,127+2*np.sin(s*11-t*.55))
        sheet(m,z,9+16*weight,'lilac',(.47+.45*weight)*np.sin(np.linspace(0,pi,len(s)))**.4)

def echoes(m,t,chorus):
    a,r=choir(t)
    for k in (range(-2,3) if chorus else (0,)):
        theta=a+.48*k
        if k==0 or chorus and k==2:
            burn(m,rot(theta)*(r-11),36,peach,theta)
        for j in range(4):
            b=t-j*2-1
            if b<0:continue
            b0,r0=choir(b)
            q=rot(b0+.48*k)*r0
            prev,r1=choir(max(0,b-1))
            velocity=(q-rot(prev+.48*k)*r1)*.32
            pos=q+velocity*(t-b)+rot(theta+1.4*j)*(t-b)*2.1
            m.card(3,pos,6+np.linalg.norm(velocity),4.4,theta+1.5,cream if k else lavender,1-j*.21)
    mist(m,rot(a)*166,148,87,peach,.32,a)
for title,third in [('Downbeat',False),('Cadenza',True)]:
    projects[title]=(24,[layer('Resonance',lambda m,t,v=third:pulse(m,t,v)),
        layer('Vibrato',lambda m,t,v=third:pulse(m,t,v,True),flow=True),
        layer('Overtones',lambda m,t,v=third:echoes(m,t,v),'light')])

# The submerged choir: travel down the actual beam axis from the origin.
# No extra columns and no light thrown into the safe lane. The warning
# travels towards the source. The live jet reverses that flow.
def breath(m,t):
    strength=phase(t,0,18)
    head=phase(t,28,44)
    x=np.linspace(0,1270,54)
    vein(m,np.column_stack((x,np.zeros_like(x))),3+2*head,honey,.39+.42*strength)
    for j in (-1,1):
        cusp=(1.3+np.cos(x*.019+t*.29))*3
        offset=j*(4+(.2+strength)*(7+np.sin(x*.023+t*.27)*4))*(1-head)
        path=np.column_stack((x,offset))
        vein(m,path,cusp,peach,.42*strength)
        # Staggered, upward beats collapse into the projected centre.
        for k in range(3):
            u=((t+k*15)/45)%1
            q=1250-1190*u
            s=np.linspace(0,1,12)
            curve=np.column_stack((q+54*s,j*(s**2*12+2)*(1-head)))
            sheet(m,curve,5*j*(1-s),'coral',(.42+.57*head)*sin(u*pi))
def intake(m,t):
    for i in range(6):
        u=(t/26+i*.162)%1
        mist(m,(1256-1200*u,0),51,21,honey,.29+phase(t,33,44)*.27)

def jet(m,t,flow=False):
    x=np.linspace(0,1270,105)
    pulse=.5+.5*np.sin(x*.031-t*.71)
    swell=warp(x/284,t*.49)
    shock=math.exp(-t*.26)
    stream=np.column_stack((x,swell*1.45))
    if flow:
        sheet(m,stream,(14+8*pulse+3*swell),[lavender,sky,sky,frost,cream,frost,sky],
              .77+.16*pulse,(3.3,-t*.104))
        return
    # Dense 12px central band remains visible through every oscillation.
    sheet(m,stream,13+3*pulse+1.35*swell,'abyss',.92)
    vein(m,np.column_stack((x,.6*swell)),7+2*shock+1.5*pulse,frost,.96)
    for j in (-1,1):
        fringe=j*(7+2*swell+4*shock+3*np.sin(x*.033-.50*t+j))
        p=np.column_stack((x,fringe))
        vein(m,p,3+2*pulse,lavender if j<0 else sky,.72*pulse)
    for k in (0,1,2):
        u=((t+k*12)/37)%1
        pos=1300*u
        v=np.linspace(-1,1,19)
        for j in (-1,1):
            q=np.column_stack((pos+v*62,(5+(14+3*j)*(1-v)*.57+2*swell[0])*j))
            vein(m,q,(1-v*v)*7,mint,sin(u*pi)*.9)
def prismatic(m,t):
    for k in range(3):
        u=((t+k*12)/37)%1
        mist(m,(1300*u,0),137,38,sky,.62*sin(u*pi))
        burn(m,V(1300*u,0),23*sin(u*pi),frost,pi/2,.9)
        for i in range(5):
            # Feed a little spindrift off each pressure bulge.
            x=1300*u-14*i
            q=(x,(-1)**i*(6+3*i+3*sin(.47*t+i*3)))
            m.card(3,q,13,4,0,frost,1-i*.17)
            if i==2:m.card(6,(x,q[1]*-1.25),8,8,0,mint,.67)
projects['ReedBreath']=(45,[layer('Intake',breath),layer('Contraction',intake,'light')])
projects['ReedJet']=(37,[layer('Pressure',jet),layer('Advection',lambda m,t:jet(m,t,True),flow=True),
                         layer('Dispersion',prismatic,'light')])

def impulse(m,t,kind):
    # Different break patterns. Only reached via an accepted NPC contact.
    s=np.linspace(.005,.995,18)
    u=t/15
    for j in (-1,1):
        if kind==0:
            p=polar(3.7*s+pi*(j>0)+u*3,7+39*u+6*s)
        elif kind==1:
            p=(s*(30+30*u))[:,None]*rot(-1.16+(j<0)*pi)
        elif kind==2:
            p=polar(j*(1.3*s-.68)+.45*j,12+55*u)
        else:
            p=np.column_stack((s*66-33,12*np.sin(7*s+t*.33)+34*u*j))
        sheet(m,p,(1-u)*np.sin(s*pi)*15,['plume','jade','lilac','aurora'][kind],1-u)
def sparks(m,t,kind):
    c=[honey,mint,peach,frost][kind]
    d=[1.32,-1.38,.48,-.69][kind]
    if kind==1:
        burn(m,V(0,0),68*phase(t,7,0),frost,-1.16,.86)
        embers(m,t,V(0,0),82,-.43,1.31,frost,7,.79,.36,9)
        return
    burn(m,V(0,0),89*(1-t/15)**2,c,d,.86)
    for j in (-1,1):
        embers(m,t,V(0,0),701+j+kind,d+(j<0)*pi,.73,c if j>0 else cream,11,.97,.31)
for i,title in enumerate(['Swarf','Tilebreak','Aftertone','Northfall']):
    projects[title]=(16,[layer('Break',lambda m,t,k=i:impulse(m,t,k)),
                         layer('Release',lambda m,t,k=i:sparks(m,t,k),'light')])
