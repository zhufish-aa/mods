"""Breakwater. Authored at 60 Hz in game pixels. The camera never drives a hit."""
from math import pi,tau,sin,cos,atan2
from pathlib import Path
import numpy as np
from Stage import V,rot,side,key,phase,unit
from motion import X,Y,O,sample,along,bend,curve,bulge
from rush import norm,beam,shard

def line(m,k,w,c,f=1,j=0,layer='Plume'):
    if f>.003 and w>.16:
        m.flow(layer,k,w*bulge(sample(len(k)),.58),c,f,j)

# Sword, wrist, forward weight and knee flexion. Each final guard is also
# the next entry guard. The third attack takes the weight behind the head.
sword={
 'Lunge':[(0,-.36,-.15,.08,0),(6,.35,1.73,-.65,8),(8,.19,.77,-.29,6),
          (10,-.03,-.21,.87,4),(13,-.03,-.21,.87,4),(19,.21,.64,.52,5),(30,1.08,1.14,-.06,3)],
 'Ripcut':[(0,1.08,1.14,-.06,3),(4,1.66,1.73,-.42,9),(7,-.31,-.53,.67,0),
           (10,-2.18,-1.77,.18,-4),(13,-2.33,-1.85,-.36,-5),(16,-1.06,-.63,.16,-2),
           (18,.32,.51,.82,7),(19,.37,.53,.82,8),(22,1.39,1.34,.53,10),(31,.59,.88,.14,3)],
 'Headsman':[(0,.59,.88,.14,3),(7,-2.13,-1.79,-.52,-3),(12,-2.71,-2.05,-.76,-5),
             (14,-2.68,-2.06,-.71,-5),(16,-1.28,-.95,.19,-2),(18,.13,.38,.88,8),
             (20,.16,.42,.89,9),(23,1.33,1.21,.75,11),(26,1.51,1.36,.55,8),(33,-.36,-.15,.08,0)]}
glaive={
 'Skate':[(0,-.51,-.66,.04,0),(3,-2.21,-1.61,-.38,-2),(6,.11,.13,.73,5),
          (9,2.18,1.27,.43,8),(15,3.64,.86,.05,1),(23,4.98,-1.07,-.19,2)],
 'Castoff':[(0,-1.303,-1.07,-.19,2),(4,-2.28,-1.81,-.54,-3),(6,0,-.04,.71,2),
            (10,.36,.52,.43,3),(17,.14,.1,.15,0),(21,-.55,-.3,-.34,4),(23,-.94,-.6,-.43,7)],
 'Scissor':[(0,-.94,-.6,-.43,7),(3,-1.44,-1.29,-.68,6),(6,.17,.14,.59,3),
            (9,1.85,1.42,.26,8),(11,2.22,1.62,-.17,8),(15,-.18,-.22,.8,-1),
            (18,-2.29,-1.83,.15,-4),(23,-.51,-.66,.04,0)]}
others={
 'Estuary':[(0,-.19,.05,.14,2),(5,-1.39,-1.16,-.32,-4),(9,-.13,-.02,.61,4),
             (12,-.19,.11,.54,5),(17,-.87,-.54,-.26,-3),(22,-.19,.05,.14,2)],
 'Arbalest':[(0,.16,.86,.13,2),(4,0,.19,.39,0),(6,-.36,.91,-.54,2),
             (10,-.22,.96,-.21,4),(16,.13,.68,.21,3),(18,.16,.86,.13,2)],
 'Longdraw':[(0,.19,.68,-.03,2),(5,0,.05,.25,-1),(7,-.18,.19,-.44,2),
             (10,-.11,.28,-.16,3),(14,.19,.68,-.03,2)]}
stances=sword|glaive|others
def pose(n,t):
    a,h,l,y=[key(t,*[(p[0],p[i]) for p in stances[n]]) for i in range(1,5)]
    length=158 if n in sword else 55 if n in glaive else dict(Estuary=88,Arbalest=67,Longdraw=39)[n]
    return a,length+13*cos(h-a)+l*10*cos(a)+y*sin(a),h,l,y

def tip(n,t):
    a,r,*_=pose(n,t)
    return rot(a)*r

# The accelerating steel drags a layer of superheated air. The outside
# remains sharp as the pressure falls behind it and the inner layer tears.
windows={'Ripcut':[(4,10),(13,22)],'Headsman':[(14,23)],'Skate':[(3,9)],'Scissor':[(3,9),(11,18)]}
def steel(m,t,n):
    large=n in sword
    heavy=n=='Headsman'
    dark,bright=('forge','sun') if large else ('reef','mint')
    for i,(start,end) in enumerate(windows[n]):
        if t<start-1 or t>end+6:continue
        f=phase(t,start-1,start+2)*(1-phase(t,end,end+5.6))
        if f<.01:continue
        u=sample(33)
        # A moving window over the actual blade, never a rotating baked arc.
        at=np.linspace(max(start-1,t-(7 if heavy else 5.7)),min(t,end),len(u))
        outer=np.array([tip(n,v) for v in at])
        z=bulge(u,.58)*f
        tension=(.25 if heavy else .11) if large else (.66 if n=='Skate' else 1.02)
        forward=outer*(1+tension*z)[:,None]
        inner=outer*(1-z*(.64 if heavy else .48))[:,None]
        m.film('EdgeWash',inner,forward,dark,f*unit(2*u+.03),seed=4*i)
        line(m,forward,31 if large else 19,bright,f,i,'Comb')
        line(m,forward,5.4 if heavy else 3.3,bright,f,i,'Razor')
        for j in (0,1):
            path=along(inner,forward,.23+.47*j+.11*np.sin(14*u-t*.74+j))
            line(m,path,61 if large else 29,bright if j else dark,f*.93,2+j,'Foam')
        if large:
            k=along(inner,forward,.62-.37*np.cos(u*5.1+.46*t))
            line(m,k,5,bright,.62*f,1,'Razor')
        m.flare(forward[-1],f*(67 if large else 38),pose(n,t)[0],bright)
    if heavy and t<=17:
        # Heat travels along the fuller and pools at the tip before the fall.
        p=tip(n,t)
        v=phase(t,2,14)
        q=p*(.2+.79*v)
        w=v*(1-phase(t,14,18))
        beam(m,.21*p,q,19*w,'forge',w,'Comb')
        beam(m,.21*p,q,3*w,'sun',w,'Razor')
        m.flare(q,w*82,pose(n,t)[0],'sun')

def spear(t):return V(key(t,(6,60),(8,143),(10,292),(12,300),(17,349)), -6)
def lunge(m,t):
    f=phase(t,5.5,10)*(1-phase(t,12,20))
    if f<.01:
        if t<8:m.flare(tip('Lunge',t),t*5,0,'sun')
        return
    p=spear(t)
    root=V(32+165*phase(t,12,20),7)
    u=sample(19)
    for j in [-1,1]:
        q=bend(root+V(-8,j*13),p*.81+Y*(j*15*f),p,u)
        line(m,q,39*f,'forge',f,j)
        line(m,q,13*f,'sun',f,j,'Foam')
        line(m,q,3*f,'sun',f,j,'Razor')
    beam(m,root,p,43*f,'forge',f,'Comb')
    beam(m,root,p+X*14,6*f,'sun',f,'Razor')
    m.flare(p,63*f,0,'sun')

# Detached, pitched sword pressure. The upper tip overtakes a lagging
# lower tip. Its rear shears into separate tongues as the wave travels.
def crest(t,u):
    d=key(t,(0,169),(2,242),(6,578),(12,1040),(16,1220))
    size=key(t,(0,.55),(3,1),(7,1.13),(12,1),(17,.61))
    swing=key(t,(0,-.8),(3,.12),(9,.36),(17,.79))
    return curve(V(d-195*size-89*swing,-190*size),V(d-9,-139*size),
                 V(d+44,42*size),V(d-136*size+79*swing,189*size),u)
def sunblade(m,t):
    u=sample(45)
    f=1-phase(t,10,17)
    q=crest(t,u)
    z=bulge(u,.85)
    pulse=.75+.45*phase(t,0,4)
    thick=(135+25*np.sin(9*u-.53*t)+13*np.sin(21*u-.97*t))*z*f*pulse
    back=q-np.stack((thick,thick*(.47-.92*u)),axis=-1)
    m.film('EdgeWash',back,q,'forge',f*bulge(u,.29),seed=3)
    line(m,q,35,'sun',f,3,'Comb')
    line(m,q,6,'sun',f,1,'Razor')
    # Pull flame back from the compression front. Break it inside the
    # moving boundary so that it never turns into a second set of blades.
    for j in (0,1,2):
        heat=.26+.24*j+.135*np.sin(8*u-.8*t+j*1.7)
        k=along(back,q,heat)
        line(m,k,75-5*j,'forge',.75*f,j,'Foam')
        if j==2:line(m,k,15,'sun',.86*f,1,'Comb')
    for j,s in enumerate([.18,.27,.34,.39,.53,.56,.71,.81]):
        i=int(s*(len(u)-1))
        depth=thick[i]*phase(t,-2,3)
        v=V(-1,.62*(s-.57)+.084*sin(7*j))
        k=curve(q[i]+v*depth*(1+.35*sin(4*j-.57*t)),q[i]+v*depth*.68+Y*29*sin(j),
                q[i]+V(-23,7*cos(t*.4+j)),q[i],u[::2])
        line(m,k,52,'forge',f*.71,j,'Foam')
        if j in (2,5):line(m,k,14,'sun',.69*f,j,'Foam')
    light=crest(t,.31+.39*phase(t,1,12))
    m.flare(light,91*f,1.1,'sun')

# The flight is a flattened loop, with unequal outbound and inbound paths.
# The renderer and collision endpoints both receive the live catch offset.
def hub(t):
    p=unit(t/15)
    return V(25+393*sin(pi*p)**1.26,-56*sin(tau*p)+16*sin(pi*p))
def wheel(m,t):
    if t>15:return
    p=hub(t)
    a=t*((4*pi-.55)/15)
    u=sample(25)
    for j in (0,1):
        def blade_at(s):
            return hub(s)+rot(((4*pi-.55)/15)*s+pi*j)*49
        trail=np.array([blade_at(s) for s in np.linspace(max(0,t-2.52),t,len(u))])
        line(m,trail,29,'reef',.9,j)
        line(m,trail,10,'mint',.91,j,'Comb')
        line(m,trail,3.3,'mint',1,j,'Razor')
        m.flare(trail[-1],27,a,'mint')
    k=np.array([hub(s) for s in np.linspace(max(0,t-3.8),t,len(u))])
    line(m,k,34,'reef',.58,3,'Foam')
    if hasattr(m,'rigid'):m.rigid('Glaive','Falx',p,a,108,21)
    else:beam(m,p-rot(a)*52,p+rot(a)*52,12,'mint')
def hand(m,t,n):
    p=tip(n,t)
    a=pose(n,t)[0]
    if n=='Castoff':
        if t<6 or t>20:m.flare(p,26,a,'mint')
        return
    if n=='Estuary':
        w=phase(t,-1,6)*(1-phase(t,9,16))
        for j in (-1,1):
            k=bend(p-rot(a+j*.25)*76,p-rot(a+j*.9)*32,p,sample(13))
            line(m,k,19,'surf',w,j,'Foam')
        m.flare(p,54*w,a,'surf')
        return
    if n=='Arbalest':
        z=phase(t,3,5)*(1-phase(t,5,10))
        for j in (-1,1):
            k=bend(p-V(26,0),p+V(13,32*j),p+V(67,j*21),sample(13))
            line(m,k,27,'fern',z,j,'Foam')
        m.flare(p,53*z,0,'citron')
        return
    # A drawn arrow is guided by the shaft, with the shaft released at t=5.
    v=phase(t,-1,5)
    f=1-phase(t,5,8)
    back=p-rot(a)*(39+41*v)
    beam(m,back,p,7,'violet',f,'Comb')
    beam(m,back,p,2,'quartz',f,'Razor')
    for j in (-1,1):
        beam(m,back,p+rot(a)*(-39)+side(rot(a))*j*43,2,'quartz',v*f,'Razor')
    m.flare(p,47*v*f,a,'quartz')

# Shared with the previously shipped contact samples.
def tide(t,j):
    v=phase(t+(1 if j<0 else 0),-.5,10)
    return V(j*(217-222*v),23-62*sin(pi*v))
def spout(t,u):
    h=phase(t,8,16)
    g=phase(t,17,31)
    neck=V(-18*h,45-221*h+117*g)
    foot=V(0,61-141*g)
    q=curve(foot,V(29*h,28-87*h),neck+V(-27,89),neck,u)
    q[:,0]+=np.sin(u*7.7-.48*t)*10*h
    return q
# Pressure travels up the same line as the second hit. Only the lip and
# the water torn off it continue beyond the last damaging sample.
def crest_point(t):
    neck=spout(min(t,18),sample(5))[-1]
    h=max(0,t-16)
    return neck+V(-1.38*h,-41*phase(t,10,16)-min(14,h*4)+1.07*max(0,h-4)**2)

def jet_edges(t,u):
    v=phase(t,11,16)
    nose=crest_point(t)
    release=phase(t,18,24)
    base=V(2,56-49*release)
    k=curve(base,along(base,nose,.3)+X*29*v,
            along(base,nose,.68)-X*13*v,nose,u)
    # The rising front swells just before it breaks. Pressure drains
    # from the bottom first and the leading edge outruns the sides.
    load=.56*phase(t,9,12)+.44*v
    slide=phase(t,11,18)
    throat=phase(u,-.08,.28)*phase(1-u,-.03,.24)
    pulse=np.exp(-((u-.32-.48*slide)/.217)**2)
    w=(23+14*u+12*pulse+18*(1-u)**5)*load
    w*=.21+.79*throat
    l=k-X*(w*(.91+.13*np.sin(9*u-.49*t)))[:,None]
    r=k+X*(w*(.97+.15*np.sin(8*u-.44*t)))[:,None]
    l[:,1]+=26*u**4*load
    r[:,1]+=14*u**4*load
    return l,r

def offshoot(t,i,s):
    # Slide water off each flank, retaining the vertical velocity.
    start,sign,idx,travel,reach,life=[
        (10,-1,3,12,63,8),(11,1,4,19,40,9),(13,-1,14,16,21,8),
        (13,1,13,12,57,7),(15,-1,20,12,46,8),(16,1,20,9,38,7)][i]
    age=t-start
    if age<0 or age>=life:return None
    l,r=jet_edges(t,sample(33))
    side=l if sign<0 else r
    v=phase(age,-1,life-3)
    g=phase(age,life-4,life)
    stem=side[idx]
    p=side[idx+travel]+V(sign*reach*v,-16*v+42*g)
    k=bend(stem,along(stem,p,.44)+V(-sign*11,-21*v),p,s*(v-g*.23)+.23*g)
    return k,v*(1-g)

def geyser(m,t):
    # A very short pressure front marks the incoming contacts. Almost
    # horizontal, so the eye reads the vertical impulse as the main act.
    for j in (-1,1):
        f=phase(t,-.6,3)*(1-phase(t,7,10))
        if f<=.002:continue
        u=sample(13)
        tip=tide(t,j)+Y*14
        width=(42+71*phase(t,0,6))*(1-phase(t,7,10))
        k=curve(tip+V(j*width,25+7*j),tip+V(j*width*.48,21),
                tip+V(j*width*.31,-17),tip,u)
        line(m,k,39,'deep',f,j,'Foam')
        line(m,k+Y*(11*bulge(u,.77))[:,None],15,'surf',f,j,'Uplift')
        line(m,k,13,'surf',f,j,'Comb')
        line(m,k,2.2,'spray',.82*f,j,'Razor')
        m.flare(tip,18*f,0,'surf')
    if not 8<=t<24:return
    seat=phase(t,7,10)*(1-phase(t,15,21))
    if seat>.01:
        u=sample(17)
        for j in (-1,1):
            w=21+(72 if j==-1 else 54)*phase(t,9,17)
            # Water pushed away from the foot peels into two low sprays.
            tip=V(j*w,51-13*sin(j+t*.48))
            q=bend(V(-9*j,34),V(j*12,59),tip,u)
            line(m,q,38,'deep',seat,5+j,'Foam')
            line(m,q,18,'surf',seat,6+j,'Comb')
            rush=phase(t,9,16)*(1-phase(t,13,17))
            k=bend(V(0,47),V(j*28,28),V(w*.94*j,26+j*19),u)
            line(m,k,29,'surf',rush,7-j,'Foam')
        m.flare(V(0,43),56*seat,0,'surf')
    if t<10:return
    u=sample(33)
    l,r=jet_edges(t,u)
    stop=phase(t,16,22)
    a=(1-stop)*phase(t,9,11)
    alive=a*phase(u,.76*stop-.016,.76*stop+.11)*phase(1-u,-.015,.13)
    m.film('Current',l,r,'deep',alive,seed=2)
    # Foam on the accelerating, forward edge, not a line around the outline.
    q=along(l,r,.29+.18*np.sin(6*u-t*.49))
    m.flow('Uplift',q,(17+13*u)*bulge(u,.65),'surf',alive*.81,4)
    m.flow('Uplift',r,44*bulge(u,.39),'deep',alive*.62,3)
    for i in range(6):
        result=offshoot(t,i,sample(13))
        if not result:continue
        k,f=result
        line(m,k,34 if i in (0,3) else 25,'surf',.92*f,i,'Foam')
        line(m,k,7,'spray',.88*f,i,'Comb')
    # The front widens under pressure. It shears apart before the upper
    # spray starts to fall and leaves no thick, stationary cap.
    front=phase(t,11,14)*(1-phase(t,16,20))
    if front>.003:
        for j,offset in ((-1,11),(1,31)):
            stem=along(l[18],r[18],.48+j*.2)
            p=crest_point(t)+V(j*offset,-12+6*j)
            q=bend(stem,along(stem,p,.78)-X*18,p,sample(17))
            line(m,q,45,'surf',front,5+j,'Foam')
    # The faster strands outrun the rising lip, then detach at the foot.
    for i in range(len(jets)):
        k,f=streamer(t,i,sample(13))
        if f<.002:continue
        line(m,k,33 if i%2 else 19,'surf',f,i+11,'Foam')
        line(m,k,7 if i%2 else 4,'spray',.77*f,i+14,'Comb')

# Time of separation, lateral reach, vertical lead, and the point where
# each thin stream separates from the bulk of the jet.
jets=((11,-57,-15,14),(12,-16,22,18),(14,-78,-30,15),
      (13,19,8,17),(15,73,-35,13),(14,47,31,22),(16,-26,17,20))

def streamer(t,i,u):
    when,x,y,idx=jets[i]
    h=t-when
    f=phase(h,0,3)*(1-phase(h,3,6+i%3))
    if f<=0:return None,0.
    l,r=jet_edges(t,sample(33))
    stem=along(l[idx],r[idx],.21 if x<0 else .72)
    lip=crest_point(t)
    tip=lip+V(x*phase(h,0,6),-y*phase(h,0,4)+2.37*max(0,h-3)**2)
    lead=phase(h,0,3)
    tail=phase(h,2,7)
    k=bend(stem,along(stem,tip,.53)+V(-.22*x-13,-21),
           tip,lead*(u+(1-u)*tail))
    return k,f

def bolt(t):return V(84+66*t,0)
def dart(t,j):
    k=max(0,t-4)
    return bolt(4)+V((62-7*abs(j))*k,j*(12*k+21*phase(k,0,3)))
def flechette(m,t):
    u=sample(19)
    if t<=6:
        p=bolt(min(t,4))
        f=1-phase(t,4,7)
        for j in [-1,1]:
            q=curve(V(64,j*3),p*.47+V(0,j*37),p+V(-79,-j*37),p,u)
            line(m,q,38,'fern',.94*f,j)
            line(m,q,16,'citron',f,j,'Foam')
        beam(m,p-X*138,p,25*f,'fern',f,'Comb')
        shaft=norm(V(1,0))
        shard(m,p,shaft,71,28,'fern',f)
        beam(m,p-X*97,p,4,'citron',f,'Razor')
        m.flare(p,53*f,0,'citron')
    if t<4:return
    f=1-phase(t,13,18)
    for j in (-1,1,0):
        p=dart(t,j)
        d=norm(p-dart(t-.7,j)) if t>4 else X
        q=np.array([dart(h,j) for h in np.linspace(max(4,t-3.4),t,len(u))])
        line(m,q,22,'fern',f,j)
        line(m,q,19,'citron',.73*f,j,'Foam')
        line(m,q,2.5,'citron',f,j,'Razor')
        shard(m,p,d,52 if j==0 else 34,16,'citron',f,j)
        m.flare(p,29*f,0,'citron')
    for j in range(6):
        v=rot(j*.56-1.41)*(8+13*cos(5*j)**2)
        h=t-4
        q=bolt(4)+v*h+Y*.57*h*h
        shard(m,q,rot(j+.67*t),23,9,'fern',1-phase(t,7,13),j)

def arrow(t):return V(55+97*t,0)
def prism(m,t):
    p=arrow(min(t,10))
    u=sample(31)
    f=1-phase(t,9,15)
    v=phase(t,-.5,3)
    tail=max(28,p[0]-488*f)
    spine=along(X*tail,p,u)
    line(m,spine,39,'violet',f,1)
    line(m,spine,9,'quartz',f,1,'Razor')
    for j in [-1,1]:
        # Gas rolls away from the two bevels. Only the core does damage.
        z=(36+17*np.sin(u*9-.83*t+j))*v*bulge(u)
        fin=spine+Y*(j*z)[:,None]
        m.film('Prism',spine,fin,'violet',f*bulge(u,.54),seed=j)
        line(m,fin,31,'quartz',.87*f,j,'Foam')
        ridge=bend(p+V(-127,j*61)*v,p+V(-94,-j*7)*v,p,u)
        line(m,ridge,17,'violet',f,j,'Comb')
        line(m,ridge,3,'quartz',f,j,'Razor')
        strand=curve(p-V(364*v,0),p+V(-210,-j*53)*v,p+V(-88,j*73)*v,p,u)
        line(m,strand,4,'quartz',.85*f,j,'Razor')
    shard(m,p+X*8,X,120,37,'violet',f)
    beam(m,p-X*145,p+X*13,6*f,'quartz',f,'Razor')
    m.flare(p-X*21,69*f,0,'quartz')

projects={'Lunge':(24,lunge),'Ripcut':(29,lambda m,t:steel(m,t,'Ripcut')),
 'Headsman':(30,lambda m,t:steel(m,t,'Headsman')),'Sunblade':(18,sunblade),
 'Skate':(17,lambda m,t:steel(m,t,'Skate')),'Wheelride':(16,wheel),
 'Scissor':(24,lambda m,t:steel(m,t,'Scissor')),'Geyser':(33,geyser),
 'Flechette':(18,flechette),'Prism':(15,prism)}
for name,length in [('Castoff',24),('Estuary',19),('Arbalest',13),('Longdraw',10)]:
    projects[name]=(length,lambda m,t,n=name:hand(m,t,n))
def contacts(n,t):
    if n in windows:
        for start,end in windows[n]:
            if start<t<=end:
                for s in np.linspace(t-1,t,6):
                    p=tip(n,s)
                    yield p*.12,p*(1.73 if n=='Scissor' else 1.52 if n=='Skate' else 1.08),22
    if n=='Lunge' and 8<=t<=12:yield X*17,spear(t),25
    if n=='Sunblade' and t<=12:
        for s in np.linspace(0,1,12):
            yield crest(max(0,t-1),s)-X*15,crest(t,s),37
    if n=='Wheelride':
        yield hub(max(t-1,0)),hub(t),82
    if n=='Geyser':
        if 3<=t<=9:
            for j in (-1,1):yield tide(t,j)+Y*46,tide(t-1,j)-Y*17,61
        if 10<=t<=18:
            v=spout(t,sample(9))
            for a,b in zip(v[:-1],v[1:]):yield a,b,90
    if n=='Flechette':
        if t<=4:yield bolt(t-1) if t else V(30,0),bolt(t),19
        if 4<t<=14:
            for j in (-1,0,1):yield dart(t-1,j),dart(t,j),16
    if n=='Prism' and t<=10:yield arrow(t-1) if t else V(21,0),arrow(t),32

def export():
    def vec(p):return f'new({p[0]:.3f}f,{p[1]:.3f}f)'
    dest=Path(__file__).resolve().parents[2]/'Aftertides/Items/Armory/BreakwaterTracks.g.cs'
    text=['// Generated from Tools/Breakwater/acts.py. Local pixels at 60 Hz.',
          'using Microsoft.Xna.Framework;','','namespace Aftertides;','','public sealed partial class WakeTrace','{']
    for n,(duration,_) in projects.items():
        if n in stances:
            text.append(f'    static readonly StrokeKey[] {n}Keys = {{')
            for t in range(34 if n in sword else 24 if n in glaive else dict(Estuary=23,Arbalest=19,Longdraw=15)[n]):
                text.append('        new('+', '.join(f'{a:.5f}f' for a in pose(n,t))+'),')
            text.append('    };')
        text.append(f'    static readonly JetBar[][] {n}Path = {{')
        for t in range(duration):
            row=', '.join(f'new({vec(a)}, {vec(b)}, {w:.2f}f)' for a,b,w in contacts(n,t))
            text.append('        new JetBar[] { '+row+' },' if row else '        System.Array.Empty<JetBar>(),')
        text.append('    };')
    dest.write_text('\n'.join(text+['}','']))
