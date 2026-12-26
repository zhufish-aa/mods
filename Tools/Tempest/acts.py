"""Local attack space in game pixels. +X toward the target, +Y down, 60 ticks/s."""
from math import pi,cos,sin,tau
from pathlib import Path
import numpy as np
from Stage import V,rot,side,key,phase,unit,delta
from motion import X,Y,O,sample,along,bend,curve,bulge
from rush import norm,beam,shard

def fling(m,p,v,h,l,ink,i,gravity=.63):
    if not 0<=h<10:return
    f=1-phase(h,3,10)
    q=p+v*(h+.17)*(1-.033*h)+Y*gravity*h*h
    d=norm(v+2*Y*gravity*h)
    shard(m,q,d,l*f,l*.48*f,ink,f,i)
    if i%2==0:beam(m,q-d*l*f,q,1.7*f,'spark' if ink=='coal' else 'snow',f)

# 33. Scrape the underside, lever it up, cut back across and shoulder the
# weight for a final cleave. Each follow-through lands in the next guard.
great=['Dragcut','Stoke','Caldera']
turns=[
 [(0,.38),(4,.77),(6,.69),(8,-.08),(11,-1.35),(14,-1.59),(20,-1.07)],
 [(0,-1.07),(4,-1.65),(6,-1.13),(8,-.11),(10,.71),(13,.82),(17,-.75),(20,-1.91)],
 [(0,-1.91),(5,-2.74),(8,-2.61),(10,-1.49),(12,.11),(13,.115),(15,.29),(20,.38)]]
elbows=[
 [(0,.85),(4,1.53),(7,-.57),(11,-1.59),(14,-1.44),(20,-.88)],
 [(0,-.88),(5,-1.93),(8,.26),(11,1.21),(15,.51),(20,-1.32)],
 [(0,-1.32),(5,-1.97),(9,-1.04),(12,.84),(15,1.06),(20,.85)]]
torso=[
 [(0,.17),(5,-.35),(8,.49),(11,.22),(14,-.25),(20,.1)],
 [(0,.1),(5,-.46),(8,.64),(11,.56),(16,-.26),(20,-.14)],
 [(0,-.14),(7,-.47),(10,.06),(12,.68),(15,.59),(20,.17)]]
def pose(n,t):
    if n in great:
        i=great.index(n)
        a=key(t,*turns[i])
        h=key(t,*elbows[i])
        lean=key(t,*torso[i])
        dip=key(t,*[[(0,3),(5,7),(10,-3),(17,1),(20,2)],
                   [(0,2),(5,5),(9,1),(16,-1),(20,0)],
                   [(0,0),(5,-2),(9,-4),(12,7),(15,6),(20,3)]][i])
        length=132
    elif n=='Serac':
        # Lift the staff as the first shard condenses. Three short kicks.
        z=sum(phase(t,k,k+1.2)*(1-phase(t,k+1.2,k+4)) for k in (5,11,17))
        a=key(t,(0,.26),(4,-.38),(8,-.17),(17,.01),(22,.26))-.20*z
        h=a+.29-.23*z
        lean=.17-.26*z
        dip=1-2*z
        length=65
    else:
        a=key(t,(0,.08),(4,-1.16),(7,.02),(11,-.34),(16,-.17),(22,.08))
        h=a+.23
        lean=key(t,(0,.19),(4,-.31),(7,.38),(17,.07),(22,.19))
        dip=key(t,(0,0),(4,-3),(8,3),(22,0))
        length=58
    return a,length+13*cos(h-a)+lean*10*cos(a)+dip*sin(a),h,lean,dip

def point(n,t):
    a,r,*_=pose(n,t)
    return r*rot(a)

# A different travelling front leaves each stroke. These coordinates are
# relative to the hand at release and never track the moving player again.
waves=['Sunrise','Brand','Landslide']
def front(t,i):
    # Accelerate hard at the wrist, then carry the weight across the screen.
    return 143+(52,63,49)[i]*(t-1.14*(1-np.exp(-t*.56)))

def crest(t,i,u):
    x=front(t,i)
    r=.25+.75*phase(t,-.35,5)
    drift=phase(t,5,23)
    v=2*np.asarray(u)-1
    if i==1:
        # Broad, thin leading bevel, temper line and a torn back edge.
        w=(.28+.72*phase(t,0,6))*(1-.19*phase(t,16,24))
        y=-16+v*123*r-58*v*v*r
        lag=(286+43*v)*abs(v)**1.84*w
    elif i==0:
        y=-4 - 41*r + 183*v*r - 18*drift
        lag=(222+78*v+31*sin(.43*t))*v*v*r+53*v*r
    else:
        y=13-107*r+206*v*r+22*drift
        lag=(244-82*v+31*sin(.38*t))*v*v*r-94*v*r
    return np.stack((x-lag,y),axis=-1)

def windage(t,i,u):
    # The cold half is still carried along the collision edge. The hot half
    # accelerates past it. Reverse the direction of the roll on the return.
    s=1-u if i==0 else u
    q=crest(t,i,s)
    a=phase(t,0,4)
    lean=np.sin(11*u-1.2*t+i)*1.2+np.sin(24*u-.7*t)*.6
    return q+(Y*lean[...,None]+X*(lean*.83)[...,None])*a

def wake(m,k,width,ink,f,seed,style='Comb'):
    # Breaks out of a moving feature of a larger wave. Keep the base in
    # place while the free end lengthens and cools.
    u=sample(len(k))
    w=width*bulge(u,.67)
    m.flow(style,k,w,ink,f,seed)
    if style=='Comb':
        m.flow('Razor',k,w*.066,ink,f*np.minimum(1,1.5-u),seed)

def wave(m,t,i):
    end=(26,22,27)[i]
    release=phase(t,-1,4)
    decay=phase(t,end-6,end-1)
    f=(1-decay)*(.49+.51*release)
    if f<=0:return
    u=sample(43)
    q=windage(t,i,u)
    # Tangent and inward normal are measured on the actual curved front.
    # Its thickness is independent of the direction of flight, even at the
    # overhanging tips. The hot spot travels from heel to toe.
    tangent=np.gradient(q,axis=0)
    tangent/=np.maximum(np.linalg.norm(tangent,axis=1)[:,None],.01)
    normal=np.column_stack([-tangent[:,1],tangent[:,0]])*(-1 if i==0 else 1)
    centre=.39+.26*phase(t,-1,7)-.17*phase(t,9,21)
    heat=np.exp(-((u-centre)/(.27 if i!=2 else .29))**2)
    z=bulge(u,.44)
    cresting=.22+.78*release
    chop=np.sin(19*u-.84*t)+.55*np.sin(36*u-1.12*t+i)+.31*np.sin(57*u-.5*t)
    size=(81,59,111)[i]*cresting*z*(.51+.69*heat+.094*chop)
    inside=q+normal*(size*.55)[:,None]-X*(size*.29)[:,None]
    edge=q-normal*(size*(.26+.08*chop))[:,None]
    v=sample(15)
    sign=-1 if i==0 else 1
    # Shear in the wake. The oldest part slips back along the previous
    # front, then separates into hot tongues with a cool, transparent gap.
    for j in range(5):
        a=(.077*t+.379*j)%1
        power=bulge(a)
        b=.24+.125*j+.15*a
        base=windage(t,i,b)
        d=norm(base-windage(t,i,b-.02))
        lift=(36+93*a)*cresting
        drift=X*((130+111*cos(4*j)**2)*cresting*(.35+.74*a))
        k=curve(base,base+d*lift*.7,base-drift*.68+Y*sign*lift*.52,base-drift+d*lift*.6,v)
        wake(m,k,(51+53*a)*power*cresting,'coal' if j%3==0 else 'lava',f*power,j,'Smoke')
        if j!=0:
            wake(m,k,(33+21*a)*power*cresting,'lava',f*power*.94,j,'Foam')
    # A crosscut throws a long, low jet. The finisher throws material down
    # and back along its lower lip instead of firing another pointed bolt.
    if i==1:
        p=windage(t,i,.56)
        back=p-X*(100+349*release)
        span=32*release
        k=curve(p,p-X*113+Y*span,back+X*95-Y*(span*.73),back+Y*span*.27,u)
        wake(m,k,88*cresting,'lava',f,2,'Foam')
        wake(m,k,19*cresting,'spark',f*.59,1)
    if i==2:
        p=windage(t,i,.68)
        k=curve(p,p+V(-41,92)*release,p+V(-188,98)*release,p+V(-382,33)*release,u)
        wake(m,k,104*cresting,'coal',f,2,'Smoke')
        wake(m,k,48*cresting,'lava',f,3)
    # Cool heel of the wave. Keep the contact surface visible as its light
    # separates into a few torn filaments. The heel has less energy than the
    # driven end and should never read as a second pointed sword.
    erosion=phase(t,1,6)*(1-phase(u,.04,.34))
    crack=unit(.44+.59*np.sin(u*49+t*.91)+.24*np.sin(78*u+.43*t))
    broken=1-erosion*(.44+.53*crack)
    if t>=2:
        heel=sample(19)
        for j in (-1,1):
            a=.05+.09*sin(t*.39+j)+.27*heel
            k=windage(t,i,unit(a))
            age=(1-heel)*release
            drift=age*(21+14*np.sin(heel*6-t*.55+j))
            k=k+Y*(j*drift)[:,None]-X*(age*61)[:,None]
            wake(m,k,52*release,'spark' if j==1 else 'lava',f*release*.85,j,'Foam')
    m.film('Plume',inside,edge,'lava',f*z*(.56+.44*heat)*broken,seed=i)
    # Tapered, interrupted blade light. A small moving hot core should
    # survive the suppression of glow. Leave the trailing half see-through.
    m.flow('Foam',q,size*1.48,'spark',f*z*(.59+.41*heat),i)
    cut=along(q,edge,.17)
    m.flow('Comb',cut,size*.37,'spark',f*z*broken,i)
    m.flow('Razor',cut,(4.6+11*heat+2*chop)*z*cresting,'spark',f*z*(.44+.56*heat)*broken**2,i)
    # The toe turns back into the slipstream. Throw the illuminated spray
    # tangent to the crest, then let the air shear it towards the cold side.
    # Do not project a straight continuation above the tip of the weapon.
    for j in range(4):
        age=(.073*t+.271*j)%1
        a=.51+.28*age+.062*sin(j*2)
        base=windage(t,i,a)
        d=norm(base-windage(t,i,a-.03))
        outward=side(d)*(-sign)
        lift=26+45*age+16*sin(j*4.63)
        tip=base+(d*(27+44*age)+Y*sign*lift-X*(58+126*age))*cresting
        k=curve(base,base+(d*65+outward*14)*cresting,
                tip+(X*89+Y*sign*7)*cresting,tip,v)
        wake(m,k,(46+46*age)*cresting,'spark' if j%2 else 'lava',f*bulge(age),j+3,'Foam')
    m.flare(windage(t,i,centre),42*f,sign*1.05,'spark')

def sword(m,t,i):
    n=great[i]
    strike=(8,8,12)[i]
    g=t-strike
    tip=point(n,t)
    u=sample(31)
    if g<=0:
        # Temperature races up the blade. A brief glint breaks the pause
        # before the shoulder and edge accelerate.
        a=phase(t,-1,strike-3)
        q=tip*(.26+.74*a)
        beam(m,tip*.17,q,4+9*a,'lava',a,'Steel')
        m.flare(q,12+40*bulge(a)+21*a,delta(O,q),'spark')
        if i==0:
            for j in range(6):
                p=point(n,j)*.89
                fling(m,p,V(-6-6*cos(j)**2,-3-3*sin(j)**2),t-j,11,'lava',j,.43)
    if -4<g<10:
        f=phase(g,-3.6,-.2)*(1-phase(g,1,7))
        times=np.linspace(max(strike-3.5,t-6.5),min(t,strike+(1 if i==2 else 3.7)),len(u))
        rim=np.stack([point(n,s) for s in times])
        h=np.maximum(0,t-times)
        # Old positions retain angular momentum instead of moving with the
        # hand. The leading end is always pinned to the actual blade tip.
        v=np.stack([point(n,s)-point(n,s-.23) for s in times])
        sweep=phase(g,-3,2)
        extent=.3+.22*sweep if i!=2 else .49+.32*sweep
        outside=rim*(1+extent*bulge(u)*sweep)[:,None]+v*(.34*h)[:,None]
        inside=rim*(.58+.19*u**4)[:,None]
        m.film('Plume',inside,outside,'lava',f*bulge(u,.51)*.94,seed=i)
        m.flow('Foam',outside,(31+53*sweep)*bulge(u),'spark',f*.9,i+3)
        m.flow('Razor',outside,9.5*bulge(u),'spark',f,i)
        for j in range(3):
            a=times[len(u)//4+j*6]
            age=t-a
            p=point(n,a)
            d=norm(point(n,a+.12)-p)
            k=bend(p,p+d*age*14,p+d*age*23+norm(p)*age*9,u[::2])
            wake(m,k,39,'lava',f*bulge(age/9),j,'Foam')
        m.flare(rim[-1],57*f,delta(O,tip),'spark')
    if i==2 and g>=0:
        contact=point(n,strike)
        m.burst(contact,g,'lava',79)
        for j in range(12):
            v=V(-12+21*sin(j*5)**2,-6-15*cos(j*1.25)**2)
            fling(m,contact,v,g-.21*j,19+10*sin(3*j)**2,'coal' if j%3 else 'lava',j,1.44)



# 23. The crystal grows backwards from its point. Splinters leave the flanks
# of three accelerating lances as each one cuts the air.
def needle(t,j):
    age=t-(5+j*6)
    y=[-56,52,0][j]
    axis=norm(V(230,-y))
    s=unit((age+.35)/5.6)
    spawn=V(129-9*j,y)
    release=V(104-9*j,y)
    tip=along(spawn,release,phase(age,-2,0))+axis*(569*(.55*s+.45*s*s))
    return tip,axis,age
def winter(m,t):
    u=sample(17)
    p=point('Serac',t)
    for j in range(3):
        q,d,g=needle(t,j)
        birth=-5 if j==0 else -9
        if g<birth or g>10:continue
        h=phase(g,birth,-1.5)
        a=delta(O,d)
        q=along(p,q,h)
        n=side(d)
        weight=1 if j!=2 else 1.36
        f=h*(.56+.44*phase(g,-3,1))*(1-phase(g,4.9,7))
        w=weight*f
        if g<=0:
            # Condense from two sides of the staff. Detach each crystal at
            # full extension. The vanishing mist marks the recoil.
            k=curve(p,p+V(36,(-23,18,6)[j]),q-d*53+n*37*(1-j),q,u)
            wake(m,k,32,'mist',bulge(h),j,'Comb')
            for i in (-1,1):
                v=q-42*d+n*i*51
                b=bend(v,q-d*89-n*i*14,q,u)
                wake(m,b,19,'snow',bulge(h),i,'Foam')
        if g>=0:
            # Trail lags the penetrating point, opening out into frozen
            # vapour. Split off facets where the cold front overtook them.
            fade=1-phase(g,4,10)
            back=needle(t-min(4.3,g),j)[0]-d*30
            span=phase(g,-1,4)
            k=bend(q,along(back,q,.49)+n*8,back,u)
            wake(m,k,(34+43*span)*weight,'mist',fade,j,'Smoke')
            for s in (-1,1):
                fin=curve(q,q-d*63+n*s*17*w,back+d*47+n*s*(36*span),back-n*s*31*span,u)
                m.flow('IceDust',fin,weight*(19+36*u)*bulge(u),'snow',fade*.95,j+s)
            wake(m,k,23*w,'cobalt',f,j)
            for i in range(9):
                age=g-i*.55
                if not 0<=age<6:continue
                z=needle(t-age,j)[0]-d*(31+14*sin(i))
                s=(-1)**i
                v=(d*(8+17*cos(i*4)**2)+n*s*(6+6*sin(i*13)**2))
                tip=z+v*age*(1-.066*age)
                size=bulge((age+.4)/6.4)
                shard(m,tip,norm(d+n*s*.53),39*size*weight,10*size,'cobalt',size,i)
        if w>.02:
            # The shaft grows backwards from the point. Auxiliary facets
            # separate on release. Keep the white line along its upper face.
            for i in (-1,1):
                b=q-d*37*w+n*i*(4+11*phase(g,-2,4))*w
                shard(m,b,norm(d-n*i*.21),72*w,16*w,'mist',f,i)
            if hasattr(m,'rigid'):m.rigid('Crystal','Icicle',q,a,106*w,31*w,1,.51)
            else:shard(m,q,d,106*w,31*w,'cobalt',1)
            beam(m,q-d*96*w+n*5*w,q,4.3*w,'snow',.83)
            m.flare(q,(18+47*bulge((g+2)/6))*w,a,'snow')
        if 0<=g<5:
            m.flare(p,(1-phase(g,0,5))*54*weight,a,'cobalt')


# 39. The staff expels a short gust. A moving funnel forms from air swept
# up from below the casting point. Far and near faces turn at different rates.
def breath(m,t):
    u=sample(17)
    p=point('Zephyr',t)
    f=phase(t,-1,5)*(1-phase(t,8,15))
    times=np.linspace(max(0,t-5.7),min(t,9),len(u))
    k=np.stack([point('Zephyr',s) for s in times])
    wind=X*(np.maximum(0,t-times)**1.37*5)[:,None]
    lip=k+wind
    m.film('Plume',k*.44,lip,'wind',f*bulge(u),seed=2)
    wake(m,lip,58,'snow',f,2,'Foam')
    m.flare(p,35*f,0,'snow')

def whirl(t,s,lane=0):
    spin=lane*tau/3+t*.75-11.87*s+.26*np.sin(t*.42+s*5.4)
    radius=(11+79*unit(s)**1.8+7*np.sin(8*s+t*.47))*phase(t,-1,7)
    rise=phase(t,1,10)
    roll=phase(t,18,27)
    spine=(-29+58*phase(t,4,20))*(1-s*.58)+15*sin(t*.31)*s+15*np.sin(4*s+t*.3)
    v=38-205*s*rise-89*roll
    return np.stack((spine+radius*np.cos(spin),v+10*radius/90*np.sin(spin)),axis=-1)
def draft(t,h):
    # whirl() is the centre of each section of the gameplay volume, with
    # three equidistant offsets. Integrating the air around that axis keeps
    # the core over the target. The lifted skirt can break above it.
    return sum(whirl(t,h,lane) for lane in range(3))/3

def funnel(m,t):
    f=phase(t,-1,5)*(1-phase(t,18,27))
    if f<.005:return
    u=sample(23)
    # First a low gust sweeps in, then a second swell lifts the eye. The
    # rising column is dense on the lee side and hollow above the throat.
    rise=phase(t,1,10)
    h=u+.24*phase(t,18,26)*(1-u)
    k=draft(t,h)
    radius=(16+56*h**1.52+11*np.sin(8*h-t*.52))*f
    wake(m,k,113*f,'mist',f*.88,1,'Smoke')
    for s in [-1,1]:
        lip=k+X*(s*radius*.83)[:,None]
        inside=lip-X*(s*radius*1.19)[:,None]+Y*(radius*.37)[:,None]
        m.film('Plume',inside,lip,'mist' if s==1 else 'wind',f*bulge(u)*.77,seed=s)
    # Separate drift and angular motion. Rotate in depth with a clear
    # distinction between the shadow at the back and the lit near face.
    for j in range(6):
        age=((t+j*3.33)%19)/19
        turn=t*(.49+.092*cos(7*j))+j*2.73
        beta=turn+u*(2.7+1.81*cos(j)**2)
        z=age**1.26+(.37+.13*age)*(u-.5)
        centre=draft(t,z)
        r=(24+85*unit(z)**1.5+7*np.sin(7*z-.81*t))*f
        k=centre+X*(np.cos(beta)*r)[:,None]+Y*(np.sin(beta)*r*.28)[:,None]
        a=f*bulge(age,.45)
        w=(13+29*age)*bulge(u,.56)
        m.flow('Foam',k,1.65*w,'mist',a*.66,j)
        near=unit(.46+.67*np.sin(beta))
        m.flow('Comb',k,w*(.34+.64*near),'wind',a*(.31+.58*near),j)
        m.flow('Razor',k,5.6*bulge(u),'snow',a*near,j)
    # Inflow at the foot and a broad, escaping upper gust. They break free
    # on different beats to avoid drawing a second, concentric funnel.
    for j in (-1,1):
        age=t-2 if j==1 else t-11
        if not 0<=age<14:continue
        a=phase(age,0,4)*(1-phase(age,5,14))
        z=draft(t,.11)
        left=z-X*(j*(68+65*phase(age,0,9)))
        k=curve(left+Y*16,z+X*j*79+Y*36,z+X*j*64-Y*48,z-Y*109*rise,u)
        wake(m,k,57,'wind',a,j)
        wake(m,k,101,'mist',.75*a,j,'Foam')
    # Heavier chips start underneath the back wall. Their outer orbit
    # lags the bright face and unravels as the stem pulls upward.
    for j in range(11):
        age=((t+j*1.73)%18)/18
        spine=draft(t,age)
        p=whirl(t,age,j*.53)
        v=p-whirl(t-.27,age-.02,j*.53)
        p+=X*(p[0]-spine[0])*(.29+.53*age)
        shard(m,p,norm(v),(10+j%4*4)*f*bulge(age),7*f,'coal' if j%3 else 'snow',f*bulge(age),j)


# 48. A single autonomous sword. The hilt checks its sideways momentum
# and pivots over the tip to set up the second, vertical strike.
def rapier(t,idle=False):
    if idle:
        return V(6*sin(t*tau/32),-8*sin(t*tau/32)),1.86+.14*cos(t*tau/32)
    if t<6:p=bend(V(-119,-70),V(-168,-83),V(-142,-47),phase(t,0,6))
    elif t<13:p=curve(V(-142,-47),V(-62,-15),V(26,17),V(132,41),unit((t-6)/7)**1.45)
    elif t<22:p=curve(V(132,41),V(253,-51),V(84,-153),V(23,-124),phase(t,13,22))
    elif t<29:p=along(V(23,-124),V(-12,62),unit((t-22)/7)**2)
    else:p=curve(V(-12,62),V(-92,32),V(-94,-99),V(-119,-70),phase(t,29,42))
    a=key(t,(0,.92),(5,.21),(10,.32),(13,.32),(16,-1.2),(19,-3.29),(22,-4.59),(26,-4.51),
          (29,-4.51),(32,-3.94),(37,-5.48),(42,.92-tau))
    return p,a

def phantom(m,t,idle):
    p,a=rapier(t,idle)
    d=rot(a)
    tip=p+61*d
    u=sample(25)
    hot=0
    if not idle:
        for start,end in [(6,13),(23,29)]:
            f=phase(t,start-3,start+2)*(1-phase(t,end,end+9))
            if f<=0:continue
            thrust=1-phase(t,end-1,end+3)
            hot=f*thrust
            # The sword exits first. The seam behind it pinches closed,
            # then ruptures from the entry point towards the exit wound.
            z=np.linspace(max(start-1,t-13),min(t,end),len(u))
            cuts=[rapier(s) for s in z]
            trail=np.stack([q+rot(b)*57 for q,b in cuts])
            tangent=norm(trail[-1]-trail[0])
            n=side(tangent)
            age=t-z
            slit=phase(age,0,3)*(1-phase(age,4,12))
            depth=(36 if start==6 else 46)*slit*bulge(u)
            line=trail-n*(depth*.13)[:,None]
            for j in [-1,1]:
                ink='steel' if j==1 else 'shade'
                edge=line+n*(j*depth*(.92+.23*np.sin(u*11-t*.6+j)))[:,None]
                m.film('Plume',edge,line,ink,f*bulge(u),seed=j)
                m.flow('Foam',edge,depth*1.29,'shade',f*.76,j)
            # A cool incision is left underneath the leading silver glint.
            m.flow('Split',line,depth*.71,'steel',f*slit*.89,1)
            m.flow('Razor',line,(4+9*slit)*bulge(u),'lilac',f*(1-phase(age,2,6)),1)
            if t>=start:
                k=along(p-d*97,tip,u)
                wake(m,k,44,'lilac',hot,4,'Foam')
                # These flecks leave the splitting seam, not the moving
                # centre of the target. Velocity is retained through recovery.
                for j in range(10):
                    release=start+(end-start)*((j*.618)%1)
                    h=t-release-1
                    if not 0<=h<9:continue
                    q,b=rapier(release)
                    v=rot(b)*(4+8*cos(j)**2)+side(rot(b))*(-1)**j*(7+9*sin(15*j)**2)
                    x=q+rot(b)*57+v*h*(1-.039*h)
                    shard(m,x,norm(v),34*(1-h/9),6,'lilac',f,j)
        # The handle turns over the point. Sample the entire cutting edge,
        # leaving a thin ghost along the retreating side of the blade.
        if 13<t<25:
            z=np.linspace(max(13,t-5.6),min(21,t),len(u))
            poses=[rapier(v) for v in z]
            edge=np.stack([q+rot(b)*61 for q,b in poses])
            heel=np.stack([q-rot(b)*17 for q,b in poses])
            a0=bulge((t-13)/12)
            m.film('Plume',heel,edge,'shade',bulge(u)*a0*.82,seed=5)
            wake(m,edge,47,'lilac',a0,5,'Foam')
            m.flow('Razor',edge,4*bulge(u),'lilac',a0)
    if hasattr(m,'rigid'):m.rigid('Guard','Wraith',p,a,122,34)
    else:shard(m,tip,d,122,24,'steel',1)
    k=tip-d*85
    beam(m,k,tip,2.8,'lilac',.72)
    m.flare(k,14+4*sin(t*.39),a,'lilac')
    m.flare(tip,14+41*hot,a,'lilac')


# 32. The tail lags the jaw. The belly travels down the wave while the
# forward section uncoils. The bite closes over the target just after contact.
def viper(t,idle=False):
    if idle:
        return V(13*sin(t*tau/32),7*cos(t*tau/32)),.18*sin(t*tau/32),.16
    if t<8:p=bend(V(-114,-42),V(-161,-41),V(-142,-79),phase(t,0,8))
    elif t<16:p=curve(V(-142,-79),V(-97,-82),V(-44,18),V(27,10),phase(t,8,16))
    elif t<24:p=curve(V(27,10),V(91,26),V(-12,78),V(-68,44),phase(t,16,24))
    else:p=curve(V(-68,44),V(-165,33),V(-61,-59),V(-114,-42),phase(t,24,36))
    a=key(t,(0,.09),(5,-.15),(10,.66),(13,.57),(16,-.02),(18,.42),(22,-.83),(30,-.41),(36,.09))
    gape=key(t,(0,.14),(5,.25),(10,1),(13,1),(15,.02),(20,.03),(26,.4),(36,.14))
    return p,a,gape

def coils(t,idle,u):
    p,a,_=viper(t,idle)
    x=1-u
    pull=0 if idle else phase(t,6,13)*(1-phase(t,15,25))
    w=1-pull*.72
    beat=t*tau/(32 if idle else 36)
    # Wave runs towards the tail. Avoid folding the ribbon back on itself.
    k=p-(x*(136+45*pull))[:,None]*X
    k+=Y*(w*(33*np.sin(x*8.1-2*beat)*phase(x,0,.39)+32*x))[:,None]
    k-=Y*(28*sin(a)*np.sin(x*pi))[:,None]
    k+=X*(w*x*9*np.sin(x*7+beat))[:,None]
    return k
def bite(m,t,idle):
    p,a,gape=viper(t,idle)
    u=sample(29)
    k=coils(t,idle,u)
    d=rot(a)
    if not idle:
        # A compression wave starts at the tail. When the jaw opens it
        # escapes in two sheets. Closing the mouth pinches them off.
        charge=phase(t,0,6)*(1-phase(t,10,16))
        pulse=np.exp(-((u-.12-.065*t)/.23)**2)
        pressure=phase(t,7,12)*(1-phase(t,15,24))
        m.flow('Foam',k,(25+41*pulse)*bulge(u),'acid',charge*.83,8)
        if pressure>0:
            times=np.linspace(max(7,t-10),min(t,16.8),len(u))
            jaw=[viper(s) for s in times]
            for j in (-1,1):
                fang=np.stack([q+rot(b)*51+side(rot(b))*j*(3+v*13) for q,b,v in jaw])
                recoil=(t-times)*(5+np.sin(u*16-j*t)*2)
                lip=fang+(np.stack([side(rot(b)) for q,b,v in jaw])*j-Y*.41)*recoil[:,None]
                m.film('Plume',lip,fang,'moss',pressure*bulge(u),seed=j)
                m.flow('Foam',lip,54*bulge(u),'acid',pressure*.87,j)
                m.flow('Razor',fang,5.4*bulge(u),'acid',pressure,j)
        # The tail sweeps out under the head as the snake recoils. Droplets
        # leave the teeth while the body returns to guard.
        if 13<=t<29:
            f=bulge((t-13)/16)
            times=np.linspace(12,min(26,t),len(u))
            line=np.stack([q+rot(b)*26 for q,b,_ in (viper(s) for s in times)])
            wake(m,line,67,'moss',f,8,'Foam')
            for j in range(9):
                age=t-(13+j*.64)
                if not 0<=age<9:continue
                q,b,_=viper(t-age)
                v=rot(b+sin(j*9)*1.4)*(8+9*sin(16*j)**2)
                loc=q+rot(b)*49+v*age*(1-.04*age)+Y*.64*age*age
                beam(m,loc-v,loc,(6+5*cos(j)**2)*(1-age/9),'acid',f,'Razor')
    if hasattr(m,'viper'):m.viper(p,a,k,gape)
    else:
        m.flow('Spine',k,u**.62*22,'moss',1)
        for j in (-1,1):
            beam(m,p,p+d*55+side(d)*j*(6+10*gape),15,'acid',1,'Shard')
    m.flare(p+d*36-side(d)*12,9+9*gape,a,'tooth')


projects={n:(27 if i==2 else 21,lambda m,t,i=i:sword(m,t,i)) for i,n in enumerate(great)}
projects.update({n:((26,22,27)[i],lambda m,t,i=i:wave(m,t,i)) for i,n in enumerate(waves)})
projects.update(Serac=(28,winter),Zephyr=(16,breath),Maelstrom=(28,funnel),
    Revenant=(42,lambda m,t:phantom(m,t,False)),Vigil=(32,lambda m,t:phantom(m,t,True)),
    Sidewinder=(36,lambda m,t:bite(m,t,False)),Nest=(32,lambda m,t:bite(m,t,True)))

# A new damage window starts on release, never on the tail of a previous
# lance. The broad end of the funnel has a wider sweep than its foot.
def contacts(n,t):
    if n in great:
        i=great.index(n)
        h=t-[8,8,12][i]
        if -2<=h<=(4 if i==0 else 2):
            for v in np.linspace(t-1,t,6):
                p=point(n,v)
                yield p*.11,p,25
    if n in waves:
        i=waves.index(n)
        if t<(24,20,25)[i]:
            # The wide cutting surface, including its travel in the last tick.
            # Its transparent tips and trailing sparks never deal damage.
            for u in np.linspace(.085,.915,12):
                q=crest(t,i,u)
                prev=crest(max(0,t-1),i,u)
                yield prev-X*13,q,21+26*bulge(u)
    if n=='Serac':
        for j in range(3):
            q,d,g=needle(t,j)
            if 0<=g<6:yield needle(t-1,j)[0]-d*43,q,19 if j<2 else 27
    if n=='Maelstrom' and 5<=t<22:
        u=sample(5)
        p=np.mean([whirl(t,u,lane) for lane in range(3)],axis=0)
        for j in range(4):
            yield p[j],p[j+1],(30+33*j)*phase(t,0,8)
    if n=='Revenant' and (7<=t<=13 or 24<=t<=29):
        a,b=rapier(t-1)
        p,r=rapier(t)
        yield a-rot(b)*24,p+rot(r)*61,21
    if n=='Sidewinder' and 10<=t<=19:
        p,a,g=viper(t)
        q,b,_=viper(t-1)
        yield q+rot(b)*12,p+rot(a)*53,26+9*g

def export():
    def vec(p):return f'new({p[0]:.4f}f,{p[1]:.4f}f)'
    dest=Path(__file__).resolve().parents[2]/'Aftertides/Items/Armory/TempestTracks.g.cs'
    text=['// Generated from Tools/Tempest/acts.py. Local pixels, one sample per logic tick.',
          'using Microsoft.Xna.Framework;','','namespace Aftertides;','']
    for kind,names in [('WakeTrace',great+waves+['Maelstrom','Serac']),('WakeFriend',['Revenant','Sidewinder'])]:
        text+=['public sealed partial class '+kind,'{']
        for n in names:
            duration=projects[n][0]
            if kind=='WakeTrace' and n not in waves:
                text.append(f'    static readonly StrokeKey[] {n}Keys = {{')
                for t in range(duration):
                    text.append('        new('+', '.join(f'{a:.5f}f' for a in pose(n,t))+'),')
            elif kind=='WakeFriend':
                text.append(f'    static readonly Vector2[] {n}Body = {{')
                for t in range(duration):
                    text.append('        '+vec((rapier if n=='Revenant' else viper)(t)[0])+',')
            if n not in waves:text+=['    };']
            text.append(f'    static readonly JetBar[][] {n}Path = {{')
            for t in range(duration):
                row=', '.join(f'new({vec(a)}, {vec(b)}, {w:.2f}f)' for a,b,w in contacts(n,t))
                text.append('        new JetBar[] { '+row+' },' if row else '        System.Array.Empty<JetBar>(),')
            text.append('    };')
        text+=['}','']
    dest.write_text('\n'.join(text))
