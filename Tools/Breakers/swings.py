"""Side view motion and contact geometry in local game pixels, y points down."""
from math import sin,cos,pi,tau
from pathlib import Path
import numpy as np
from Stage import V,rot,side,key,phase,unit,delta
from motion import X,Y,O,sample,along,bend,curve,bulge
from rush import beam,shard,norm

def wake(m,guide,t,start,span,w,ink,hot,kind='Fire',f=1,seed=0):
    if t<=start or f<=.005:return
    u=sample(27)
    k=np.stack([guide(a) for a in np.linspace(max(start,t-span),t,len(u))])
    if np.linalg.norm(np.ptp(k,axis=0))<1:return
    v=bulge(u,.54)*(.53+u)
    m.flow(kind,k,v*w,ink,f,seed)
    m.flow('Edge',k,v*w*.13,hot,.93*f)
    m.flare(k[-1],min(w,26)*f,delta(k[-3],k[-1]),hot)

def splinter(m,p,d,t,s,ink,glint,seed):
    if not 0<=t<12:return
    f=1-phase(t,3,12)
    end=p+d*(t+.23)*(1-.033*t)+Y*.46*t*t
    r=norm(d+Y*t*.9)
    shard(m,end,r,s*f,s*.44*f,ink,f,seed)
    beam(m,end-r*s*f,end,2.1*f,glint,f)

# Angles for the held item and wrist are independent. The radius is measured
# to the eyelet, heel of the scythe blade, point of the sword or top of the book.
def pose(name,t):
    if name=='Brimstone':
        a=key(t,(0,.34),(4,-2.14),(6,-1.08),(8,.02),(12,.26),(16,-.65),(19,-1.3),(24,.34))
        h=key(t,(0,.43),(4,-1.91),(7,-.11),(11,.37),(16,-1.13),(20,-.86),(24,.43))
        lean=key(t,(0,.07),(4,-.35),(8,.47),(12,.32),(18,-.31),(24,.07))
        dip=key(t,(0,1),(4,-1),(9,4),(16,1),(19,-2),(24,1))
        length=35
    elif name in hooks:
        i=hooks[name]
        a=key(t,*angles[i])
        h=a-.27*sin(a)+(.26 if i!=1 else -.31)*sin(t*.53)
        lean=key(t,(0,.04),(3,-.26 if i!=1 else .35),(7,.4 if i!=1 else -.27),(11,.21),(18,.04))
        dip=key(t,(0,0),(3,4),(7,-2 if i in (0,3) else 4),(11,3),(18,0))
        length=97
    elif name in swords:
        i=swords[name]
        a=key(t,*great[i])
        h=key(t,*wrists[i])
        lean=key(t,(0,(-.08,.4,-.2)[i]),(4,(-.32,.35,-.38)[i]),(8,(.43,-.2,.09)[i]),
                 (10,(.46,-.26,.55)[i]),(13,(.38,-.3,.48)[i]),(16,(.4,-.2,-.08)[i]))
        dip=key(t,(0,(0,4,-1)[i]),(5,1),(8,-2 if i==1 else 1),(11,(5,-1,6)[i]),(16,(4,-1,0)[i]))
        length=117
    else:
        a=key(t,(0,.24),(3,-.77),(6,-.41),(9,.08),(17,.24))
        h=a+.29
        lean=key(t,(0,.02),(4,-.21),(8,.27),(17,.02))
        dip=key(t,(0,1),(5,-2),(9,2),(17,1))
        length=18
    return a,length+13*cos(h-a)+lean*10*cos(a)+dip*sin(a),h,lean,dip

def socket(n,t):
    a,r,*_=pose(n,t)
    return rot(a)*r

# 45. The weight lags the wrist, breaks past it, and gets hauled back.
def ball(t):
    if t<5:return curve(V(74,11),V(13,29),V(-126,-47),V(-61,-124),phase(t,0,5))
    if t<10:return curve(V(-61,-124),V(56,-174),V(298,-27),V(316,14),unit((t-5)/5)**1.28)
    if t<13:return bend(V(316,14),V(327,6),V(307,-19),phase(t,10,13))
    if t<19:return curve(V(307,-19),V(265,38),V(80,-43),V(42,-101),phase(t,13,19))
    return bend(V(42,-101),V(141,-76),V(74,11),phase(t,19,24))

def cast(m,t):
    u=sample(37)
    a=socket('Brimstone',t)
    p=ball(t)
    d=p-a
    tension=key(t,(0,.4),(4,1),(9,.02),(11,.07),(14,.6),(17,.15),(20,.85),(24,.4))
    k=bend(a,(p+a)*.5+V(24*cos(t*.5),sin(.39*t+.32)*38+46)*tension,p,u)
    # Links follow the changing arc length and alternate between edge and broadside.
    dist=np.r_[0,np.cumsum(np.linalg.norm(np.diff(k,axis=0),axis=1))]
    steps=max(3,round(dist[-1]/12))
    links=np.stack([np.interp(sample(steps+1)*dist[-1],dist,k[:,i]) for i in range(2)],axis=1)
    for i,(b,c) in enumerate(zip(links,links[1:])):
        v=norm(c-b)
        n=side(v)*(1 if i%2==0 else 2.45)
        for s in (-1,1):
            q=b-v*1.6
            r=c+v*1.6
            track=np.stack([q,q+v*2+n*s,r-v*2+n*s,r])
            m.flow('Link',track,2.3,'iron',1)
            m.flow('Link',track-Y*.74,.85,'dawn' if 6<t<16 else 'bone',.91 if s==-1 else .41)
    if 3<t<22:
        f=phase(t,3,8)*(1-phase(t,17,22))
        wake(m,ball,t,3,3.9,55,'heat','dawn',f=f)
        for j in (-1,1):
            wake(m,lambda s:ball(s)+rot(.62*s)*22*j,t,3,2.6,15,'heat','bone',f=f)
    if hasattr(m,'sprite'):m.sprite('Weight','Ball',p,t*.58,61,61)
    else:beam(m,p-X*30,p+X*30,50,'iron',1,'Shard')
    m.flare(p+rot(.58*t)*19,15,t*.58,'heat')
    g=t-10
    if 0<=g<11:
        base=ball(10)+Y*17
        m.burst(base,g,'dawn',47)
        for j in range(8):
            v=rot(-.13-.375*j)*V(18,15)*(1+.38*sin(j*6.8))
            splinter(m,base,v,g-.38*(j%3),18+9*sin(j),'iron','dawn',j)
            wake(m,lambda z:base+v*z*(1-.071*z)+Y*z*z*.5,min(g,6),0,3.7,18,'heat','dawn',f=1-phase(g,3,8),seed=j)

# 57. Sweep the outside bevel from socket to point. Upstroke, backhand,
# running reaper cut, or a thrown polearm rotating around the steel collar.
hooks={'Hooklift':0,'Rend':1,'Reaping':2,'Bloodwheel':3}
angles=[
 [(0,.08),(3,.78),(5,.43),(6,-.55),(8,-1.91),(11,-2.37),(18,-1.96)],
 [(0,-1.96),(3,-2.53),(5,-1.56),(8,.28),(11,.67),(18,.39)],
 [(0,.39),(3,.91),(6,-.24),(8,-1.53),(12,-4.42),(15,-6.2),(18,.08-tau)],
 [(0,.08),(3,-1.40),(6,-.11),(14,.15),(18,.08)]]
def sickle(t,i):
    if i==3 and 4<=t<=16:
        s=(t-4)/12
        p=along(socket('Bloodwheel',4),socket('Bloodwheel',16),s)+V(245*sin(pi*s),-34*sin(tau*s))
        return p,angles[3][0][1]+key(t,(4,pose('Bloodwheel',4)[0]-.08),(16,pose('Bloodwheel',16)[0]-.08))+2*tau*s
    a,r,*_=pose(list(hooks)[i],t)
    return rot(a)*r,a

def claw(t,i,z=1.):
    p,a=sickle(t,i)
    local=bend(V(6,0),V(16,47),V(-38,69),z)
    return p+rot(a)*local[0]+side(rot(a))*local[1]

def reaper(m,t,i):
    u=sample(29)
    p,a=sickle(t,i)
    alpha=phase(t,1,5)*(1-phase(t,14 if i>=2 else 9,19 if i>=2 else 14))
    if i==3 and 4<=t<16:
        if hasattr(m,'sprite'):
            m.sprite('Haft','Hook',p,a,158,89,.891,.198)
        else:beam(m,p-134*rot(a),p,7,'iron',1,'Shard')
    if t>2 and alpha>.01:
        lo=max(2,t-(2.3 if i==3 else 3.25))
        times=np.linspace(lo,t,len(u))
        edge=np.stack([claw(s,i,.43) for s in times])
        tip=np.stack([claw(s,i) for s in times])
        m.film('Slash',edge,tip,'wine',alpha*bulge(u,.44))
        m.flow('Steel',tip,(14+17*u)*bulge(u),'wine',alpha)
        m.flow('Edge',tip,4*bulge(u),'blood',alpha)
        m.flow('Fire',edge,18*bulge(u),'wine',.83*alpha)
        m.flow('Edge',edge,2.4*bulge(u),'bone',.8*alpha)
        m.flow('Edge',np.stack([claw(t,i,s) for s in u]),3.3*bulge(u),'bone',alpha)
        m.flare(claw(t,i),25*alpha,a,'blood')
    if i==2:
        for j in range(3):
            g=t-7-j*1.5
            if g<=0:continue
            p=V(134+j*65,28-j*7)
            def cut(s):return bend(p,p+V(92,-41),p+V(33,-158+24*j),phase(s,0,5))
            f=1-phase(g,4,8)
            wake(m,cut,g,0,4.3,44-5*j,'wine','blood',f=f,seed=j)
            wake(m,lambda z:cut(z)+V(-8,5),g,0,3.6,9,'blood','bone',f=f)

# 65. Shoulder draw, low parry into a counter, then a full overhead break.
swords={'Sunfall':0,'Sunsurge':1,'Daystar':2}
great=[
 [(0,-.94),(4,-2.18),(7,-.42),(8,.16),(9,.17),(12,.56),(16,.59)],
 [(0,.59),(3,.88),(6,-.08),(8,-1.16),(11,-1.96),(16,-1.89)],
 [(0,-1.89),(5,-2.67),(7,-2.38),(10,.09),(11,.11),(14,.39),(16,-.94)]]
wrists=[
 [(0,-.39),(4,-1.86),(6,-.63),(8,.45),(12,.92),(16,1.03)],
 [(0,1.03),(3,.43),(6,-.74),(9,-1.48),(16,-1.39)],
 [(0,-1.39),(5,-1.99),(7,-1.09),(10,.63),(13,.76),(16,-.39)]]
start=[8,6,10]
def fissure(t,i,j):
    g=t-start[i]-1.14*j
    p=V(113+53*j,23-3*sin(3*j))
    length=(89,62,144)[i]*(.93+.18*cos(j*4.2))
    v=V(48+18*sin(4.73*j),-length)
    return p,p+v*phase(g,-.6,3.35),g

def sword(m,t,i):
    n=list(swords)[i]
    g=t-start[i]
    u=sample(29)
    tip=socket(n,t)
    if g<0:
        a=phase(t,0,start[i]-1)
        q=tip*(.3+.7*a)
        m.flare(q,13+22*a,pose(n,t)[0],'dawn')
        beam(m,q*.44,q,13*a,'dawn',1,'Steel')
        if i==2:
            for j in (-1,1):
                k=curve(tip*.25,tip*.23+Y*j*32,tip*.95+X*22,q,u)
                m.flow('Steel',k,13*bulge(u),'dawn',a,j)
    if -4<g<6:
        s=np.linspace(max(start[i]-4,t-3.6),min(t,start[i]+3),len(u))
        blade=np.stack([socket(n,x) for x in s])
        f=1-phase(g,1,6)
        m.film('Slash',blade*(.24+.5*(1-u)**2)[:,None],blade*1.015,'dawn',bulge(u,.36)*f)
        m.flow('Steel',blade*.93,31*bulge(u,.45),'dawn',f)
        m.flow('Edge',blade,5.5*bulge(u),'bone',f)
        m.flare(tip,34*f,pose(n,t)[0],'bone')
    if g<0:return
    count=(4,3,6)[i]
    # A hard pressure front drives successive sheaves of light out of the cut.
    front=V(102+count*55*unit(g/(count*1.14+2)),21)
    fade=1-phase(g,count*1.14,count*1.14+4)
    beam(m,V(75,22),front,33*fade,'dawn',fade,'Fire')
    beam(m,V(75,22),front,6*fade,'bone',fade)
    for j in range(count):
        p,q,h=fissure(t,i,j)
        if not -.5<h<9:continue
        r=norm(q-p)
        f=1-phase(h,2.75,8)
        mid=along(q,p,f)
        k=bend(mid,(q+mid)*.5-X*5,q,u)
        w=bulge(u,.73)*(1.3-u)*((46,27,61)[i]+11*cos(j))
        m.flow('Steel',k,w,'dawn',f,j)
        m.flow('Edge',k+X*4,5*bulge(u),'bone',f)
        if i==2:
            # Split the heavy final thrust into one leading crest with a
            # thinner sheared-off lip. Leave gaps between successive eruptions.
            edge=k-X*(w*.47)[:,None]-Y*(10*u)[:,None]
            m.flow('Fire',edge,w*.44,'heat',f,j)
            m.flow('Steel',edge,4*bulge(u),'bone',f)
            splinter(m,p,V(10+6*cos(j),-19-7*sin(j)),h-.3,23,'dawn','bone',j)
        shard(m,q,r,45*f,11*f,'bone',f,j)
        m.flare(p,29*f,-.7,'dawn')
        for l in (-1,1):
            splinter(m,p,V(4+7*l,-8-4*cos(2*j+l)),h,14,'dawn','bone',j)
    m.flare(front,38*fade,.1,'dawn')

# 55. A slanted, accelerating comet. Outer streams lag the hard head, collapse
# along its flight vector and scatter obliquely when it reaches the cursor.
def comet(t,j):
    age=t-9-abs(j)*2.25+.62*j
    # The outside two cross behind the centre one, with slightly offset arrivals.
    base=V(83*j,4*abs(j))
    a=V(-124,-205) if not j else V(147,-171) if j<0 else V(0,-227)
    b=V(-192,-172) if not j else V(107,-74) if j<0 else V(-18,-128)
    c=base+V(-35 if not j else -79*j,-56)
    s=unit((age+9)/9)**1.48
    direction=norm((b-a)*(1-s)**2+2*(c-b)*s*(1-s)+(base-c)*s*s)
    return curve(a,b,c,base,s),base,direction,age
def sky(m,t,storm):
    u=sample(27)
    for j in ([0,1,-1] if storm else [0]):
        head,p,d,h=comet(t,j)
        if h< -8:continue
        n=side(d)
        size=1 if j==0 else .63
        f=phase(h,-8,-4)*(1-phase(h,0,4))
        if f>0:
            k=np.stack([comet(s,j)[0] for s in np.linspace(max(t-4.45,1.),t,len(u))])
            w=(13+43*u)*bulge(u,.4)*size
            m.flow('Frost',k,w,'star',f,j)
            m.flow('Edge',k,8*bulge(u),'snow',f)
            for i in (-1,1):
                s=(np.sin(8*u-t*.75+j)*9+19)*bulge(u)+8*u
                r=k+n*(i*s*size)[:,None]
                m.flow('Fire',r,w*.4,'night' if i<0 else 'star',f,5+j+i)
                m.flow('Edge',r,2.6*bulge(u),'star',f)
            shard(m,head+8*d,d,52*size,25*size,'snow',f,j)
            m.flare(head,37*f,delta(O,d),'snow')
        if h<0:continue
        m.burst(p,h,'star',49*size)
        for i in range(7 if not j else 4):
            v=rot(-2.95+(.51 if not j else .89)*i+j*.06)*V(18,24)*(1+.37*sin(i*3.8))
            # Collapse into curving splinters. Each splash starts at the actual
            # contact and sheds its tail before the next volley reaches it.
            span=phase(h,-.1,5)
            tail=phase(h,2.2,8)
            end=p+v*(3.9 if not j else 2.9)+Y*28
            k=curve(p,p+v*.58-d*17,p+2.67*v-d*12,end,tail+(span-tail)*u)
            a=1-phase(h,3,10)
            m.flow('Frost',k,17*size*a*bulge(u),'night' if i%2 else 'star',a,i)
            m.flow('Edge',k,2.8*bulge(u),'star',a)
            splinter(m,p,v,h-.26*(i%3),17*size,'star','snow',i)
        a=1-phase(h,1,7)
        for l in (-1,1):
            k=bend(p,p+V(l*40,-11),p+V(l*88,3),u)
            m.flow('Frost',k,14*size*bulge(u),'night',a)
        m.flare(p,a*47*size,delta(O,d),'snow')

def riffle(m,t):
    # Paper turns across the spine before a wisp escapes the pages.
    u=sample(11)
    for j in range(3):
        s=phase(t,j*1.27,5+j*1.3)
        k=bend(O,V(-6,-14),rot(-2.9*s-.14)*22,u)
        m.flow('Edge',k,1.4*bulge(u),'bone',bulge(s))
    for j in (-1,1):
        def ray(a):return bend(O,V(56*j,-23),V(10,-106),phase(a,1,11))
        wake(m,ray,t,1,5,12,'star','snow','Frost',1-phase(t,5,11))

# 68. Two real contacts per flight. Bank into the return, then regain altitude.
def fly(t):
    if t<5:return bend(V(-151,-91),V(-181,-142),V(-129,-115),phase(t,0,5))
    if t<14:return curve(V(-129,-115),V(-68,-75),V(23,51),V(132,24),unit((t-5)/9)**1.28)
    if t<20:return curve(V(132,24),V(202,9),V(163,-126),V(92,-88),phase(t,14,20))
    if t<29:return curve(V(92,-88),V(29,-26),V(-47,70),V(-159,6),unit((t-20)/9)**1.19)
    return curve(V(-159,6),V(-210,-27),V(-196,-84),V(-151,-91),phase(t,29,35))

def hawk(m,t,idle):
    p=O-Y*(6*sin(t*pi/12)) if idle else fly(t)
    left=not idle and 17<=t<32
    v=V(-1 if left else 1,0)
    if idle:
        pitch=-.08+.12*cos(t*pi/12)
        wing=sin(t*pi/6)
    else:
        pitch=key(t,(0,-.08),(4,.45),(8,.86),(13,-.01),(16,-1.05),(17,-1.14),
                  (20,.62),(22,.96),(26,.17),(30,-.94),(32,-.54),(35,-.08))
        wing=key(t,(0,0),(2,-.72),(5,1),(9,.05),(11,.07),(14,.9),(17,-.82),
                 (20,1),(23,.08),(26,.18),(29,.99),(31,-.74),(34,.7),(35,0))
    if not idle:
        for start,end in [(4,14),(19,29)]:
            f=phase(t,start,start+4)*(1-phase(t,end-1,end+4))
            if f<=0:continue
            wake(m,fly,t,start,4.45,38,'gale','feather','Squall',f)
            for j in (-1,1):
                def path(s):return fly(s)+Y*j*(12+5*cos(s*.61))
                wake(m,path,t,start,3.25,13,'heat','dawn','Fire',f,j)
            if start+6<=t<end+4:
                for j in range(3):
                    g=t-start-6-j*.42
                    if g<0:continue
                    r=V(1 if start==4 else -1,1)
                    k=bend(V(-54,-50+15*j),V(-4,16*j),V(61,20+14*j),sample(13)*phase(g,-.3,3))*r
                    m.flow('Steel',k,10*bulge(sample(13)),'heat',1-phase(g,2,6),j)
                    m.flow('Edge',k,3.4*bulge(sample(13)),'bone',1-phase(g,2,6))
    if hasattr(m,'bird'):m.bird(p,pitch,wing,v[0])
    else:
        a=rot(pitch)*V(v[0],1)
        beam(m,p-31*a,p+23*a,17,'heat',1,'Shard')
        for j in (-1,1):
            beam(m,p,p-a*32+V(j*10,-36*wing),15,'feather',1,'Shard')

projects={'Brimstone':(25,cast),
    **{n:(19,lambda m,t,i=i:reaper(m,t,i)) for n,i in hooks.items()},
    **{n:(23,lambda m,t,i=i:sword(m,t,i)) for n,i in swords.items()},
    'Bolide':(23,lambda m,t:sky(m,t,False)),'Starfall':(26,lambda m,t:sky(m,t,True)),
    'Folio':(12,riffle),'Stooping':(35,lambda m,t:hawk(m,t,False)),
    'Soaring':(24,lambda m,t:hawk(m,t,True))}

def collisions(n,t):
    if n=='Brimstone':
        if 5<=t<=19 and t!=13:
            yield ball(t-1),ball(t),56
            if 10<=t<=12:
                p=ball(10)
                yield p-X*42,p+X*43,58
    if n in hooks:
        i=hooks[n]
        if 5<=t<=(16 if i>=2 else 10):
            for s in np.linspace(t-1,t,7):
                a=claw(s,i,0)
                b=claw(s,i,.53)
                yield a,b,24
                yield b,claw(s,i),25
                # Catch the inner half of the swing too, without giving the
                # empty center of a thrown scythe a full disk of contact.
                if i!=3:yield a*.27,a,16
        if i==2:
            for j in range(3):
                g=t-7-j*1.5
                if 0<g<=5:
                    p=V(134+j*65,28-j*7)
                    yield p,bend(p,p+V(92,-41),p+V(33,-158+24*j),phase(g,0,5)),29
    if n in swords:
        i=swords[n]
        if start[i]-2<=t<=start[i]+2:
            for s in np.linspace(t-1,t,5):
                q=socket(n,s)
                yield q*.12,q,24
        for j in range((4,3,6)[i]):
            p,q,h=fissure(t,i,j)
            if 0<=h<5:yield p,q,34
    if n in ('Starfall','Bolide'):
        for j in ([0] if n=='Bolide' else [0,-1,1]):
            p,v,d,g=comet(t,j)
            if -8<g<=0:yield comet(t-1,j)[0],p,31
            if 0<=g<6:
                r=22+43*phase(g,0,4)
                yield v-r*X*.55,v+r*X*.55,r*1.54

def export():
    def vec(p):return f'new({p[0]:.4f}f,{p[1]:.4f}f)'
    out=Path(__file__).resolve().parents[2]/'Aftertides/Items/Armory/BreakerTracks.g.cs'
    text=['// Generated by Tools/Breakers/swings.py. Local pixels.','using Microsoft.Xna.Framework;',
          '','namespace Aftertides;','','public sealed partial class WakeTrace','{']
    for name,(duration,_) in projects.items():
        if name in ('Stooping','Soaring'):continue
        if name not in ('Bolide','Starfall'):
            text.append(f'    static readonly StrokeKey[] {name}Keys = {{')
            for t in range(max(duration,18)):
                text.append('        new('+', '.join(f'{a:.5f}f' for a in pose(name,t))+'),')
            text.append('    };')
        if name=='Folio':continue
        text.append(f'    static readonly JetBar[][] {name}Path = {{')
        for t in range(duration):
            row=', '.join(f'new({vec(a)}, {vec(b)}, {w:.2f}f)' for a,b,w in collisions(name,t))
            text.append('        new JetBar[] { '+row+' },' if row else '        System.Array.Empty<JetBar>(),')
        text.append('    };')
    text+=['}','','public sealed partial class WakeFriend','{','    static readonly Vector2[] FlightPath = {']
    for i in range(35):text.append('        '+vec(fly(i))+',')
    out.write_text('\n'.join(text+['    };','}','']))
