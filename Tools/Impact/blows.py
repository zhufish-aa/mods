"""Local space in pixels, +y down. Sample once per 60 Hz tick for models AND hits."""
from math import pi,tau,sin,cos,atan2
from pathlib import Path
import numpy as np
from Stage import V,rot,side,key,ease,phase,unit
from motion import X,Y,O,along,bend,curve,bulge,sample

def length(v):return np.linalg.norm(v)
def norm(v):return v/max(.001,length(v))
def beam(m,a,b,w,c,f=1,layer='Glint',i=0,n=10):
    if f<=0 or length(a-b)<1:return
    u=sample(n)
    m.flow(layer,along(a,b,u),w*bulge(u,.63),c,f,i)

def chip(m,p,d,size,c,f,k):
    # Irregular splinters with a detached, independently lit bevel.
    if size<=.3 or f<=0:return
    x=d*size
    n=side(x)*(.32+.26*cos(15*k)**2)
    q=along(p-x*.55,p+x*.55,sample(5))
    a=q+n*np.array([0,-.73,-.98,-.45,.05])[:,None]
    b=q+n*np.array([0,.57,.88,.85,.05])[:,None]
    m.film('Rock',a,b,c,f,seed=k)

# 69. Push the head well behind the shoulder then land in less than 4 frames.
# The head holds while the compressed bed cracks under the strike.
def mallet(t):
    a=key(t,(-1,-.84),(3,-1.99),(4,-1.95),(6,-1.05),(8,.049),(10,.054),(14,-.18),(20,-.5),(27,-.81))
    return a,102+7*phase(t,3,7)-6*phase(t,12,21)
def head(t):
    a,r=mallet(t)
    return rot(a)*r
bed=V(109,23)
def swing(m,t):
    a,r=mallet(t)
    e=head(t)
    u=sample(31)
    if t<=5:
        v=rot(a)
        beam(m,e-42*v,e+6*v,14,'honey',1-phase(t,2,6),'Gold')
        m.flare(e,21*phase(t,-1,4),a,'ivory')
    if 4<=t<=12:
        s=along(max(3,t-4.8)*X,min(t,8)*X,u)[:,0]
        h=np.stack([head(k) for k in s])
        f=1-phase(t,8,12)
        m.flow('Weight',h,(17+51*u)*bulge(u,.75)*f,'honey',f)
        for j in (0,1,2):
            mid=h*(.82+j*.158+.025*np.sin(u*10+2*j))[:,None]
            m.flow('Gold',mid,(4+19*j)*bulge(u,.78)*f,'ivory' if j==1 else 'honey',.9*f,j)
        m.flow('Glint',h*1.125,5*bulge(u)*f,'ivory',f)
    if 7<=t<=10:m.burst(e,t-7,'ivory',36)
def quake(t,i):
    g=t-13-i*1.14
    h=[107,79,129,62,73][i]
    p=bed+V(5+41*i,0)
    q=phase(g,-.75,2.4)*(1-phase(g,3,8))
    return p,p+V(23+11*i,-h)*q,g
def fault(m,t):
    a=t-8
    if a<0:return
    u=sample(19)
    m.burst(bed,a,'ivory',55)
    for j in (-1,1):
        radius=(78 if j==-1 else 236)*phase(a,-2,7)
        f=1-phase(a,6,14)
        q=bed+X*j*radius
        beam(m,bed-X*j*6,q,15*f,'honey',f,'Gold')
        beam(m,bed,q,3*f,'ivory',f)
        for i in range(5):
            age=a-i*.42
            if age<0:continue
            p=bed+X*j*(5+i*2)
            v=V(j*(9+2*i),-(16-1.7*i+6*sin(21*i+j)))
            end=p+v*(age+.6)+Y*.73*age**2
            l=1-phase(age,2,9)
            z=bend(p,along(p,end,.52)-Y*(4+i),end,u)
            m.flow('Weight',z,(18-2*i)*bulge(u)*l,'honey',l,i)
            chip(m,end,rot(j*i+age*.37),17*l,'stone',l,i)
    if t<13:return
    for i in range(5):
        p,q,g=quake(t,i)
        if g<-.6 or g>=8:continue
        f=1-phase(g,3,8)
        n=side(norm(q-p))
        k=along(p,q,u)
        w=np.interp(u,[0,.15,.54,.69,.96,1],[22,50,40,44,11,1])*f
        w*=.79+.16*np.sin(u*18+31*i)
        k+=n*(f*5*np.sin(u*13+i*5)*bulge(u))[:,None]
        for j in range(3):
            e=q+V(21*j-19,-8-9*j)*phase(g,-1,4)
            chip(m,e,rot(g*.27+5*i+j*4),f*(8+6*j),'stone',f,9*i+j)
        m.flow('Crust',k,w,'stone',f,i)
        m.flow('Gold',k+n*w[:,None]*.33,w*.48,'honey',f,i)
        m.flow('Glint',k+n*(w*.49)[:,None],3*f*bulge(u),'ivory',f)
        beam(m,p,q+V(22,-25),9*f,'ivory',f,'Gold')
        # The sunlit seam chases the rising rock, then crumbles at the crest.
        flash=phase(g,-1,1)*(1-phase(g,2,7))
        seam=k-n*(w*(.31+.24*np.sin(u*8+i*3)))[:,None]
        m.flow('Lava',seam,w*.59*bulge(u),'honey',flash,i)
        m.flow('Spec',seam,w*.158*bulge(u),'ivory',flash)
        for j in (0,1):
            root=p+X*(11-30*j)
            peak=root+V(42-23*j,-65-31*sin(2*i+j))*phase(g,-2,3+j)
            beam(m,root,peak,12*flash,'honey',flash,'Lava')
            beam(m,root,peak,3*flash,'ivory',flash,'Spec')
        m.flare(q,17*f,1.28,'honey')

# 61. The jab punches straight through, the hook rolls upwards and the
# third blow releases a bigger pressure front AFTER the knuckles stop.
forms=('Drive','Hook','Knockout')
def fist(t,name):
    wind=name=='Knockout'
    hook=name=='Hook'
    s=t-(2 if wind else 0)
    a=key(s,(-3,.55 if hook else -.24),(1,.72 if hook else -.53),(4,.22 if hook else 0),(7,-.58 if hook else 0),(14,.12))
    r=key(s,(-3,43),(1,33),(4,57),(6,56),(10,44),(16,38))
    return a,r
def knuckle(t,name):
    a,r=fist(t,name)
    return rot(a)*r
def jet(t,name):
    g=t-(5 if name=='Knockout' else 3)
    p=knuckle(4+(2 if name=='Knockout' else 0),name)
    if name=='Hook':
        return curve(p,V(164,76),V(213,-36),V(219,-108),phase(g,0,7))
    if name=='Knockout':
        return p+X*(115*phase(g,0,2.6)+206*phase(g,3.6,8))
    return p+X*164*phase(g,0,4.8)
def punch(m,t,name):
    heavy=name=='Knockout'
    hook=name=='Hook'
    start=5 if heavy else 3
    g=t-start
    if g<=2:
        h=knuckle(t,name)
        m.flare(h,17+12*heavy,0,'red')
        for j in (-1,1):
            v=rot(fist(t,name)[0])
            beam(m,h-v*(22+7*heavy)+side(v)*7*j,h,7,'red',1,'Heat')
    if g<0:return
    end=jet(t,name)
    v=norm(jet(t+.35,name)-jet(t-.65,name))
    if length(v)<.6:v=norm(end-jet(t-3.6,name))
    if length(v)<.6:v=V(.2,-.98) if hook else X
    f=1-phase(g,8 if heavy else 6,14 if heavy else 11)
    if f<=0:return
    u=sample(26)
    size=(1.51 if heavy else 1)*phase(g,-1,2)*f
    # Resample the whole centreline by distance. A hook must shed heat from
    # its previous tangent, never from the final angle of the knuckles.
    t0=phase(g,3,12)
    path=np.stack([jet(k,name) for k in np.linspace(start,t,60)])
    distance=np.r_[0,np.cumsum(np.linalg.norm(np.diff(path,axis=0),axis=1))]
    if distance[-1]<.5:return
    reach=distance[-1]
    span=(290 if heavy else 235 if hook else 159)*(1-.81*t0)
    d=reach-np.minimum(span,reach)*(1-u)
    axis=np.stack([np.interp(d,distance,c) for c in path.T],axis=-1)
    tangent=np.gradient(axis,axis=0)
    normal=np.stack([-tangent[:,1],tangent[:,0]],axis=1)/np.maximum(.001,np.linalg.norm(tangent,axis=1))[:,None]
    # The hot centre is continuous with the wrist. The red skin breaks up
    # asymmetrically as it cools, leaving gaps between the tongues of fire.
    w=(26+36*u)*size*bulge(u,.46)*(.94+.18*np.sin(16*u-.51*g))
    core=axis+normal*(.08*w*np.sin(12*u-.63*g))[:,None]
    m.flow('Wake',core,w*1.53,'red',f*.89)
    m.flow('Heat',core,w*.77,'heat',f*.97,1)
    for i,j in enumerate((-.51,.34,-.17,.14,-.33)):
        ripple=np.sin(11*u-.76*g+i*1.9)+.31*np.cos(27*u-1.13*g+i*.4)
        q=core+normal*(w*(j+.105*ripple))[:,None]
        wind=unit(.59+.48*np.sin(8*u-.61*g+3*i)+.22*ripple)
        h=bulge(u,.72)*wind
        m.flow('Heat',q,w*(.47 if i<2 else .35)*h,'red' if i<2 else 'heat',f,i)
        if i>=2:m.flow('Glint',q,4.1*h*h*size,'heat',f*.68)
    if hasattr(m,'prop'):
        m.prop('Fist',end,v,84*size,.54,.97,f*(1-phase(g,8 if heavy else 6,12 if heavy else 10)))
    else:beam(m,end-v*54*size,end,41*size,'heat',f,'Heat')
    # The piston expels its charge behind the travelling fist on release.
    if heavy and g>=3:
        h=g-3
        m.burst(V(171,0),h,'heat',28)
        for i in range(6):
            age=h-.34*(i%3)
            if not 0<=age<7:continue
            base=jet(start+2.6,name)+Y*(12 if i%2 else -16)
            flow=V(16+9*cos(4*i),(7+5*sin(4*i))*(1 if i%2 else -1))
            l=1-phase(age,1,7)
            k=base+flow*(age+.2)
            beam(m,k-flow*(.67+1.9*l),k,15*l,'red',.9*l,'Wake',i)

# 38. Short-lived ballistic spark, curling slipstream and a spent case.
def bore(t):
    return min(943,158*(t+1))
def rifle(m,t):
    u=sample(38)
    f=1-phase(t,4,13)
    if t<6:
        x=bore(t)
        beam(m,X*(x-144),X*x,12,'green',1,'Hot')
        beam(m,X*(x-170),X*x,3,'chalk')
        m.flare(X*(x-5),21,0,'chalk')
    if f>0:
        s=unit((t+1-6*u)/8)
        x=943*u
        g=unit((bore(t)-x)/47)*f
        p=x[:,None]*X
        drift=.48*np.sin(21*u-3*s)+.19*np.cos(16*u+6*s)+.2*np.sin(39*u+7*s)
        opening=unit(.59+.59*np.sin(17*u-1.8*s)+.17*np.cos(31*u+14*s))
        q=p+Y*((6+26*s)*drift-27*s*s)[:,None]
        m.flow('Slip',q,(10+32*s)*g,'green',g*opening*.86)
        for j in range(3):
            v=sample(19)
            end=min(935,216+j*297+t*6)
            if end>bore(t):continue
            k=bend(X*(end-157),V(end-82,-8-3*t),V(end,3),v)
            m.flow('Slip',k,13*bulge(v)*f,'green',.58*f,j)
        m.flow('Glint',q,2.3*g,'chalk',g*opening*.64)
        m.flow('Hot',p,(7+12*(1-u))*g,'green',g*.92)
        m.flow('Glint',p,3.1*g,'chalk',g)
        for i in range(7):
            if i*140>bore(t):continue
            a=X*(i*129+14)+Y*(i%3-1)*10*s[i]
            beam(m,a,a+X*(117-8*i),2.2*f,'chalk',f*.63)
    muzzle(m,t)
def muzzle(m,t):
    if t<=6:
        f=1-phase(t,1,6)
        for i in (-1,1):
            p=V(12,0)
            v=V(28+8*t,41*i)*phase(t,-2,3)
            beam(m,p,p+v,18*f,'green',f,'Hot')
            beam(m,p,p+v*.8,4*f,'chalk',f)
        beam(m,-X*3,X*110,31*f,'green',f,'Hot')
        m.burst(X*11,t,'chalk',37)
        for j in range(4):
            p=X*(8+t*(6+j*6))+Y*(3*j-4)
            q=p+V(39+14*sin(j*4),(-1 if j%2 else 1)*(12+8*j))
            beam(m,p,q,5*f,'chalk',f,'Hot')
    if 1<=t<16:
        # Hot brass arcs backwards and rotates independently of recoil.
        h=t-1
        a=V(-50-4.7*h,-5-8*h+.52*h*h)
        chip(m,a,rot(h*.7),12,'honey',1-phase(h,10,16),5)
def pellet(t,i):
    j=(i-2)
    z=phase(t,4+.54*abs(j),10+.83*abs(j))
    return X*(175-15*j*j)*z+Y*j*(49*z-14*z*z)
def breach(m,t):
    if t<=5:
        z=phase(t,-1,4)
        p=-X*173*(1-z)
        beam(m,p-X*92*(1-z),p,18,'green',1,'Hot')
        m.flare(p,16,0,'chalk')
    m.burst(O,t-4,'green',41)
    if t<5:return
    for i in range(5):
        u=sample(11)
        k=np.stack([pellet(s,i) for s in np.linspace(max(t-5,4),min(t,13),len(u))])
        f=1-phase(t,11+.3*i,16+.4*i)
        m.flow('Slip',k,18*f*bulge(u),'green',f,i)
        m.flow('Glint',k,4*f*bulge(u),'chalk',f)
        m.flare(k[-1],14*f,.2*(i-2),'green')

# 3. A low well bulges then tears under pressure. Two lips roll outwards
# while the main body necks and the detached water continues its own arc.
def source(t):
    return V(0,44+13*phase(t,0,4))
def crown(t):
    h=phase(t,3,11)
    return V(24*sin(.27*t)*h,43-191*h+.91*max(0,t-11)**2)
def stream(t,j):
    k=t-(6+(j*7)%4)
    p=source(t)
    v=V(j*4.8+1.5*sin(41*j),-27+1.7*abs(j)+3*sin(j*13))
    return p+v*max(0,k)+Y*1.06*max(0,k)**2
def spring(m,t):
    u=sample(26)
    c=crown(t)
    foot=source(t)
    if t<11:
        h=phase(t,-3,5)
        f=1-phase(t,5,11)
        p=foot+X*((u-.5)*157*h)[:,None]-Y*(bulge(u)*32*h)[:,None]
        m.flow('Pool',p,21*bulge(u)*f,'abyss',f)
        m.flow('Foam',p-Y*6,10*bulge(u)*f,'surf',f)
    if t<4:return
    f=1-phase(t,12,20)
    h=phase(t,2,10)
    if f>0:
        # The throat narrows as pressure is spent. The foamy rim rolls sooner.
        p=curve(foot,foot+V(-23,-43)*h,c+V(10,81)*h,c,u)
        w=(55+39*u+19*np.sin(8*u-t*.48))*h*bulge(u,.46)*f
        m.flow('Pool',p,w,'abyss',f)
        for j in (-1,1):
            q=p+X*(w*j*(.33+.134*np.sin(11*u-.6*t+j)))[:,None]
            m.flow('Wash',q,w*.58,'surf',f,j)
            m.flow('Glint',q,(1.9+1.85*np.sin(11*u-.7*t+j))*f*bulge(u),'surf',f)
            r=phase(t,5+j,14+2*j)
            k=curve(c+Y*24,c+V(8*j,-29+14*j),c+V(72*j,-28+16*j)*r,c+V((77+j*18)*j,39-j*32)*r,u)
            m.flow('Foam',k,23*bulge(u)*r*f,'surf',f,j)
            # Rolls separate at the top instead of staying attached like a cap.
            for i in (0,1):
                age=t-(8+i*2+j)
                if not 0<=age<12:continue
                p0=crown(t-age)
                d=(p0-crown(t-age-1))*.34+V(j*(8+i*2),-4-4*i)
                ageu=u*min(5,age)+(age-min(5,age))
                y=p0+d*ageu[:,None]+Y*.98*ageu[:,None]**2
                l=1-phase(age,4,11)
                m.flow('Foam',y,14*l*bulge(u),'surf',l,i)
        m.flare(c,18*f,.34,'surf')
    for j in (-3,-2,-1,1,2,3):
        g=t-(6+(j*7)%4)
        if g<=0:continue
        life=1-phase(g,10,18)
        q=np.stack([stream(s,j) for s in np.linspace(max(t-8+phase(g,8,17)*6,t-g),t,len(u))])
        w=(14+14*cos(j*4)**2)*life*bulge(u,.69)
        m.flow('Wash',q,w,'abyss',life,j)
        m.flow('Foam',q+X*3,w*.64,'surf',life,j)
        m.flare(q[-1],8*life,0,'surf')
    if t>=18:
        for j in (-1,1):
            p=V(55*j,41)
            q=p+X*j*93*phase(t,17,26)
            f=1-phase(t,21,30)
            m.flow('Foam',bend(p,p+V(16*j,-33),q,u),12*bulge(u)*f,'surf',f,j)

def cast(m,t,ink):
    d=1-phase(t,2,9)
    for i in range(3):
        v=rot(.49*(i-1)+.09*sin(.4*t))
        beam(m,O,v*(23+7*t),11*d,ink,d,'Wash' if ink=='surf' else 'Spirit',i)
    m.burst(O,t,ink,20)

# 63. Sword magic. Short flash of bare steel before each burial, then the
# blade dissolves from point to guard. The heavy stays pinned for two pulses.
def blade(t,i):
    big=i==3
    v=rot([1.01,2.11,1.34,1.46][i])
    g=t-15*i if not big else t
    hit=8 if big else 6
    lift=18*phase(g,0,hit-4)
    drive=phase(g,hit-4,hit+.7)
    h=-(171+lift)*(1-drive)+drive*47-7*phase(g,hit+1,hit+3)
    if big:
        # The last two pulses physically re-seat the blade with a short recoil.
        h+=key(t,(0,0),(10,0),(13,-47),(15,16),(18,0),(25,0),(28,-86),(30,21),(33,4),(43,0))
        v=rot(1.46+.14*sin(.5*t)*(phase(t,10,13)-phase(t,14,16)+phase(t,24,27)-phase(t,30,34)))
    size=(235 if big else 146 if i==2 else 118)
    return v*h,v,size,g,hit

def fissure(t,i):
    g=t-15*i
    p=V(4,28)
    d=rot(.05 if i==1 else -1.08)
    q=(130 if i==1 else 152)*phase(g,-.5,4)
    return p-d*q,p+d*q

def swords(m,t,big):
    u=sample(21)
    for i in ([3] if big else range(3)):
        q,v,size,g,hit=blade(t,i)
        if g<0 or g>=(43 if big else 17):continue
        n=side(v)
        f=phase(g,-1,3)*(1-phase(g,29 if big else 9,42 if big else 16))
        dark=phase(g,hit-3,hit)
        tail=q-size*v
        # Blade wake slips over the crossguard. On release, it separates from the blade.
        if g<hit+7:
            r=(1-phase(g,hit,hit+7))*f
            w=(56+35*big)*bulge(u)*r
            p=along(q-v*(size+67*dark),q,u)
            m.flow('Spirit',p,w,'night',r,i)
            for j in (-1,1):
                k=p+n*(j*w*(.37+.15*np.sin(11*u+.6*t+j)))[:,None]
                m.flow('Shard',k,w*.35,'edge',r,j)
        # Light runs towards the point as the sword falls and back up the
        # bevel on the rebound. Separate streaks dissipate in its old path.
        for j in (-1,1):
            release=phase(g,hit-4,hit+2)
            wake=q+n*j*size*.047
            h=phase(g,hit-1,hit+9)
            w=along(wake-v*size*(1.32-h),wake,u)
            w+=n*j*((9+20*release)*np.sin(u*3.14)*(1-h)+2*np.sin(19*u+t*.79))[:,None]
            m.flow('Spirit',w,(17+14*big)*bulge(u),'night',f*(1-h),j)
            m.flow('Glint',w,2.7*bulge(u),'edge',.83*f*(1-h))
        if hasattr(m,'prop'):m.prop('Sword',q,v,size,.3,.982,f)
        else:
            beam(m,tail,q,26+11*big,'night',f,'Shard')
            beam(m,q-v*.72*size+n*.135*size,q-v*.72*size-n*.135*size,9,'edge',f)
        beam(m,q-v*.63*size,q,3.6*f,'edge',f)
        m.flare(q-v*.74*size,19*f,1.47,'edge')
        travel=(1-phase(g,hit-4,hit))+phase(g,hit,hit+11)
        if big:travel+=-.88*phase(g,12,15)+.88*phase(g,15,22)-.91*phase(g,26,30)+.91*phase(g,30,40)
        lit=q-v*(.1+.59*travel)*size+n*.024*size
        beam(m,lit-v*.22*size,lit+v*.16*size,5*f,'edge',f,'Spec')
        m.flare(lit,13*f,1.49,'edge')
        a=g-hit
        if a<0:continue
        m.burst(q,a,'edge',35+17*big)
        for j in (-1,1):
            p=q-Y*5
            b=p+V(j*(77 if not big else 135),-16)*phase(a,-1,5)
            r=1-phase(a,2,8)
            m.flow('Shard',bend(p,p+V(47*j,-4),b,u),28*bulge(u)*r,'night',r,j)
            beam(m,p,b,3*r,'edge',r)
    # Fracture spits violet shards from the particular point of burial.
    for h in ([8,15,30] if big else [6,21,36]):
        age=t-h
        if not 0<=age<11:continue
        base=blade(h,3 if big else h//15)[0]
        for j in range(7):
            a=age-.37*(j%3)
            if a<0:continue
            sign=1 if j%2 else -1
            d=V(sign*(6+6*sin(7*j+2)), -12-7*cos(3.7*j))*(1.23 if big else .84)
            k=(max(0,a-4)+u*min(4,a))[:,None]
            r=base+d*k+Y*.72*k*k
            opacity=1-phase(a,2,9)
            m.flow('Shard',r,(14+6*big)*bulge(u)*opacity,'night',opacity,j)
            m.flow('Spec',r,2.8*bulge(u)*opacity,'edge',opacity)
    if not big:return
    for i in (1,2):
        g=t-15*i
        if g<0 or g>12:continue
        a,b=fissure(t,i)
        f=1-phase(g,2,11)
        p=along(a,b,u)
        m.flow('Shard',p,(46+19*i)*f*bulge(u),'night',f,i)
        m.flow('Glint',p,6*f*bulge(u),'edge',f)
        m.burst(V(4,28),g,'edge',34)

projects={'Forgefall':(21,swing),'Fault':(27,fault),
          **{name:(20 if name=='Knockout' else 16,lambda m,t,k=name:punch(m,t,k)) for name in forms},
          'Sabot':(16,rifle),'Breach':(18,breach),'Blast':(16,muzzle),
          'Spring':(30,spring),'Wellcast':(9,lambda m,t:cast(m,t,'surf')),
          'Judgment':(47,lambda m,t:swords(m,t,False)),'Decree':(44,lambda m,t:swords(m,t,True)),
          'Invoke':(9,lambda m,t:cast(m,t,'night'))}

def contacts(name,t):
    if name=='Forgefall' and 5<=t<=9:
        yield head(t-1),head(t),44
        yield head(t)*.21,head(t),19
    if name=='Fault':
        if 8<=t<=12:
            yield bed-X*41,bed+X*156*phase(t,6,15),38
        if t>=13:
            for i in range(5):
                a,b,h=quake(t,i)
                if 0<=h<=4:yield a,b,36
    if name in forms:
        start=5 if name=='Knockout' else 3
        if start<=t<=start+(8 if name=='Knockout' else 6):
            yield jet(t-1,name),jet(t,name),60 if name=='Knockout' else 40
            if t<=start+2:yield X*9,knuckle(t,name),29
    if name=='Sabot' and t<=5:yield X*bore(t-1),X*bore(t),16
    if name=='Breach' and 4<=t<=13:
        if t<=6:yield -39*X,17*X,53
        for i in range(5):
            if length(pellet(t,i)-pellet(t-1,i))>.1:yield pellet(t-1,i),pellet(t,i),18
    if name=='Spring':
        if 5<=t<=15:yield source(t),crown(t),82
        for j in (-2,-1,1,2):
            if 0<t-(6+(j*7)%4)<12:yield stream(t-1,j),stream(t,j),18
    if name in ('Judgment','Decree'):
        for i in ([3] if name=='Decree' else range(3)):
            q,v,size,g,hit=blade(t,i)
            if hit-3<=g<=hit+3:
                yield q-v*size*.72,q,39 if i==3 else 27
                if g>=hit:yield q-X*58,q+X*58,36
        if name=='Decree':
            for i in (1,2):
                if 0<=t-i*15<=6:yield *fissure(t,i),32

def export():
    def vec(p):return f'new({p[0]:.4f}f,{p[1]:.4f}f)'
    out=Path(__file__).resolve().parents[2]/'Aftertides/Items/Armory/ImpactTracks.g.cs'
    text=['// Generated by Tools/Impact/blows.py. Local pixels.','using Microsoft.Xna.Framework;',
          '','namespace Aftertides;','','public sealed partial class WakeTrace','{']
    for name,(duration,_) in projects.items():
        if name in forms or name=='Forgefall':
            text.append(f'    static readonly Vector2[] {name}Pose = {{')
            for t in range(28 if name=='Forgefall' else 22):
                text.append('        '+vec(mallet(t) if name=='Forgefall' else fist(t,name))+',')
            text.append('    };')
        if name in ('Blast','Wellcast','Invoke'):continue
        text.append(f'    static readonly JetBar[][] {name}Path = {{')
        for t in range(duration):
            row=', '.join(f'new({vec(a)}, {vec(b)}, {w:.2f}f)' for a,b,w in contacts(name,t))
            text.append('        new JetBar[] { '+row+' },' if row else '        System.Array.Empty<JetBar>(),')
        text.append('    };')
    out.write_text('\n'.join(text+['}','']))
