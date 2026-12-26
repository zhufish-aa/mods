"""Local attack space in game pixels. +X toward the target, +Y down, 60 ticks/s."""
from math import pi,cos,sin,tau
from pathlib import Path
import numpy as np
from Stage import V,rot,side,key,phase,unit,delta
from motion import X,Y,O,sample,along,bend,curve,bulge
from rush import norm,beam,shard

def stroke(m,k,width,ink,hot,alpha=1,kind='Fire',seed=0):
    if alpha<.002:return
    u=sample(len(k))
    w=width*bulge(u,.52)*(.48+u)
    m.flow(kind,k,w,ink,alpha,seed)
    m.flow('Edge',k,w*.126,hot,alpha*.94)

def fling(m,p,v,h,l,ink,i,gravity=.63):
    if not 0<=h<10:return
    f=1-phase(h,3,10)
    q=p+v*(h+.17)*(1-.033*h)+Y*gravity*h*h
    d=norm(v+2*Y*gravity*h)
    shard(m,q,d,l*f,l*.48*f,ink,f,i)
    if i%2==0:beam(m,q-d*l*f,q,1.7*f,'spark' if ink=='coal' else 'snow',f)

# 33. Scrape the underside, lever it up, brace for a thrust and shoulder the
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

def wave(m,t,i):
    end=(26,22,27)[i]
    u=sample(34)
    q=crest(t,i,u)
    r=phase(t,-1,5)
    decay=phase(t,end-6,end-1)
    f=(1-decay)*(.71+.29*r)
    nose=crest(t,i,.5)
    # The edge stays continuous while a second, darker sheet tears open
    # from the back, rolling through the centre of the stroke.
    sharp=bulge(u,.69)
    bias=(u-.5)*(2 if i==0 else -1.7)
    reach=(.25+.75*r)*(109 if i==0 else 175 if i==1 else 146)
    depth=sharp*(1+.24*bias+.15*np.sin(10*u-.49*t)+.052*np.sin(32*u+.94*t))
    back=q-X*(depth*reach)[:,None]
    back+=Y*((.5-u)*sharp*reach*.58*(1+np.sin(8*u+.43*t)))[:,None]
    if f>0:
        m.film('Slash',back,q,'lava',f*bulge(u,.32))
        m.flow('Soot',along(q,back,.85),39*sharp,'coal',f*.83)
        m.flow('Fire',along(q,back,.27),(32+16*r)*sharp,'lava',f,3*i)
        m.flow('Edge',q,(6+3*r)*bulge(u,.41),'spark',f)
        m.flow('Edge',along(q,back,.15),3.5*sharp,'snow',f*.89)
        # Slipstream strips peel from actual locations on the bevel.
        for j in range(4 if i!=2 else 5):
            age=(t*.096+j*.256)%1
            size=bulge(age,.71)
            s=sample(15)
            sign=1 if j%2 else -1
            z=.49+sign*(.14+.31*age)
            angle=-1 if i==2 else 1
            slip=crest(t,i,z)
            wind=(131+173*sin(j*5.36+age*1.9)**2)*(.21+.79*r)
            tip=slip-X*wind+Y*(cos(j*4.7)*31-23*angle)
            end=crest(t,i,z-sign*(.21+.06*size))
            k=curve(tip,along(tip,slip,.49)+Y*(43*sign),slip-X*(r*58),end,s)
            m.flow('Cinder',k,bulge(s,.8)*(27+17*cos(j)**2)*size,'lava',f*size*.97,j)
            if j%2==0:m.flow('Edge',k,bulge(s)*3.2*size,'spark',f*size*.91)
        # A white-hot chip races along the edge, then separates at the tip.
        spot=crest(t,i,.77-.6*((t*.095)%1) if i==0 else .25+.57*((t*.078)%1))
        m.flare(spot,63*f,delta(O,spot),'spark')
        if i==1:
            q=nose+X*13
            k=along(nose-X*(327*r+92),q,u)
            m.flow('Steel',k,bulge(u)*31,'spark',f)
            m.flow('Edge',k,bulge(u)*7,'snow',f)
            m.flare(q,59*f,0,'spark')
        if i==2:
            k=curve(nose+V(-364*r,128*r),nose+V(-185*r,137*r),nose+V(-51*r,130*r),crest(t,i,.73),u)
            m.flow('Cinder',k,bulge(u)*41,'lava',f)
            m.flow('Edge',k,bulge(u)*6,'spark',f)
    for j in range(34):
        launch=j*.56
        h=t-launch
        if not 0<=h<10:continue
        z=.08+.84*((j*.619)%1)
        p=crest(launch,i,z)
        vel=(p-crest(launch-.25,i,z))*.76+V(-4,(-1)**j*(3+9*sin(28*j)**2))
        fling(m,p,vel,h,14+29*cos(19.74*j)**2,'spark' if j%4==0 else 'lava',j,.45)

def sword(m,t,i):
    n=great[i]
    tip=point(n,t)
    u=sample(34)
    strike=[8,8,12][i]
    g=t-strike
    if g<=1:
        a=phase(t,-1,strike)
        q=tip*(.33+.68*a)
        m.flare(q,15+19*a,delta(O,q),'spark')
        beam(m,q*.6,q,15*a,'lava',a,'Fire')
        if i==0:
            for j in range(7):
                p=point(n,j)*.88
                fling(m,p,V(-6-6*cos(j)**2,-3-3*sin(j)**2),t-j,11,'lava',j,.43)
    if -3<g<7:
        f=1-phase(g,1.1,7)
        samples=np.linspace(max(strike-3.8,t-5),min(t,strike+(1 if i==2 else 4)),len(u))
        rim=np.stack([point(n,s) for s in samples])
        # The incandescent edge grows from the moving steel, with the
        # release side attached all the way through the follow-through.
        outer=rim*(1.03+.39*bulge(u)*phase(g,-3,1))[:,None]
        inner=.18+.67*(1-u)**2
        m.film('Slash',rim*inner[:,None],outer,'lava',f*bulge(u,.37))
        m.flow('Soot',rim*.73,54*bulge(u),'coal',f*.82)
        stroke(m,outer*.93,49 if i!=2 else 61,'lava','spark',f,'Fire')
        m.flow('Edge',outer,6*bulge(u,.58),'spark',f)
        m.flare(rim[-1],44*f,delta(O,tip),'spark')
    if i==2 and g>=0:
        contact=point(n,strike)
        m.burst(contact,g,'lava',98)
        for j in range(13):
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
    for j in range(3):
        q,d,g=needle(t,j)
        if g<(-5 if j==0 else -9) or g>8:continue
        p=point('Serac',t)
        h=phase(g,-5 if j==0 else -9,-1.5)
        k=bend(p,p+V(14,(-33,33,10)[j]),q,u)
        if g<=0:stroke(m,k,13,'cobalt','snow',bulge(h),'Frost',j)
        q=along(p,q,h)
        f=h*(1-phase(g,4.7,6.5))
        w=(1.06 if j!=2 else 1.36)*f
        a=delta(O,d)
        tail=q-d*81*w
        if g>0:
            back=needle(t-min(2.4,g),j)[0]-d*46
            k=bend(back,along(back,q,.52),q,u)
            stroke(m,k,30*w,'cobalt','snow',f,'Frost',j)
            for s in (-1,1):
                fin=bend(q,q-41*d+side(d)*s*14*w,back+side(d)*s*(18+7*cos(j))*w,u)
                stroke(m,fin[::-1],9*w,'mist','snow',f,'Frost',s)
        if w>.02:
            if hasattr(m,'rigid'):m.rigid('Crystal','Icicle',q,a,89*w,25*w,1,.51)
            else:shard(m,q,d,84*w,25*w,'cobalt',1)
            beam(m,tail+side(d)*5*w,q,3*w,'snow',.76)
            m.flare(q,22*w,a,'snow')
        for i in range(5):
            z=g-i*.93
            v=V(-3-4*sin(i)**2,(-1)**i*(4+3*cos(j+.6*i)))
            pos=needle(t-z,j)[0]-d*38
            fling(m,pos,v,z,11+4*cos(i),'cobalt',i,.28)
    m.flare(point('Serac',t),15*(1-phase(t,17,22)),0,'snow')

# 39. The staff expels a short gust. A moving funnel forms from air swept
# up from below the casting point. Far and near faces turn at different rates.
def breath(m,t):
    u=sample(17)
    p=point('Zephyr',t)
    q=phase(t,4,10)
    f=1-phase(t,8,15)
    for s in (-1,1):
        a=p+V(-62,41*s)
        k=curve(a,p-X*22+Y*42*s,p+V(34,s*7),p+X*90*q,u)
        stroke(m,k,16,'wind','snow',f*phase(t,-1,4),'Squall',s)
    m.flare(p,35*f*phase(t,-2,6),0,'snow')

def whirl(t,s,lane=0):
    spin=lane*tau/3+t*.75-11.87*s+.26*np.sin(t*.42+s*5.4)
    radius=(11+79*unit(s)**1.8+7*np.sin(8*s+t*.47))*phase(t,-1,7)
    rise=phase(t,1,10)
    roll=phase(t,18,27)
    spine=(-29+58*phase(t,4,20))*(1-s*.58)+15*sin(t*.31)*s+15*np.sin(4*s+t*.3)
    v=38-205*s*rise-89*roll
    return np.stack((spine+radius*np.cos(spin),v+10*radius/90*np.sin(spin)),axis=-1)
def funnel(m,t):
    u=sample(37)
    f=phase(t,0,5)*(1-phase(t,18,27))
    if f<.005:return
    # The funnel walls pull apart at the top, with intermittent short
    # wind blades turning in front. Break the corkscrew before it closes.
    for lane in range(3):
        s=u*(1-.18*phase(t,17,26))+.18*phase(t,17,26)
        k=whirl(t,s,lane)
        z=bulge(u,.53)
        if lane!=1:m.flow('Mist',k,(27+23*u)*z,'mist',.78*f,lane)
        m.flow('Squall',k,(17+14*u)*z,'wind',.76*f,lane)
        m.flow('Edge',k,3.2*z,'snow',f*(.51+.42*np.sin(u*6+t*.55+lane*2)))
    u=sample(14)
    for j in range(7):
        h=(t*.076+j*.153)%1
        size=bulge(h,.61)
        s=h+(.126+.16*h)*(u-.45)
        k=whirl(t,s,2*j+.57-.89*u)
        stroke(m,k,(14+17*h)*size,'wind' if j%3 else 'mist','snow',f*size,'Curl',j)
    for j in range(9):
        h=((t+j*2.61)%14)/14
        p=whirl(t,h,j*.53)
        v=p-whirl(t-.26,h-.02,j*.53)
        shard(m,p,norm(v),(8+j%4*2)*f*bulge(h),5*f,'tooth' if j%4==0 else 'snow',f*bulge(h),j)
    m.flare(whirl(t,.19),32*f,1.4,'wind')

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
    if not idle:
        for start,end in [(6,13),(23,29)]:
            f=phase(t,start-2,start+3)*(1-phase(t,end,end+6))
            if f<=0:continue
            u=sample(24)
            times=np.linspace(max(start-1,t-4.3),min(t,end+1),len(u))
            trail=np.stack([rapier(s)[0] for s in times])
            stroke(m,trail,36,'shade','lilac',f,'Fire',end)
            for j in [-1,1]:
                k=trail+side(d)*(j*(18+5*np.sin(6*u+.96*t))*bulge(u))[:,None]
                stroke(m,k,12,'shade','lilac',f,'Frost',j)
            if hasattr(m,'rigid'):
                for j in [2,1]:
                    e,b=rapier(t-.69*j)
                    m.rigid('Echo','Wraith',e,b,120,33,.5,.5,(162,90,245),.39*f/j)
        if 14<=t<22:
            z=np.linspace(max(14,t-2.5),t,18)
            edge=np.stack([q+rot(b)*61 for q,b in (rapier(v) for v in z)])
            stroke(m,edge,17,'shade','lilac',bulge((t-14)/8),'Steel')
    if hasattr(m,'rigid'):m.rigid('Guard','Wraith',p,a,122,34)
    else:shard(m,tip,d,122,24,'steel',1)
    k=tip-d*85
    beam(m,k,tip,3.3,'lilac',.74)
    m.flare(k,20+5*sin(t*.39),a,'lilac')
    m.flare(tip,13+13*sum(phase(t,start-3,start)*(1-phase(t,start+6,start+10)) for start in (6,23)),a,'shade')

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
    k=coils(t,idle,sample(37))
    d=rot(a)
    if not idle:
        f=phase(t,6,11)*(1-phase(t,16,23))
        stroke(m,k,24,'moss','acid',f,'Squall')
        if 8<t<22:
            z=np.linspace(max(8,t-5),t,23)
            for j in (-1,1):
                b=np.stack([q+rot(b)*44+side(rot(b))*j*(6+v*11) for q,b,v in (viper(s) for s in z)])
                stroke(m,b,18,'moss','acid',f,'Fire',j)
    if hasattr(m,'viper'):m.viper(p,a,k,gape)
    else:
        m.flow('Spine',k,sample(len(k))**.62*22,'moss',1)
        for j in (-1,1):
            beam(m,p,p+d*55+side(d)*j*(6+10*gape),15,'acid',1,'Shard')
    m.flare(p+d*36-side(d)*12,9+8*gape,a,'tooth')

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
