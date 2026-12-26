"""Local pixels, +Y down. One simulation tick = one Effekseer frame."""
from pathlib import Path
from math import sin,cos,pi,tau
import numpy as np
from Stage import V,rot,side,key,delta,unit,phase
from motion import X,Y,O,sample,along,bend,curve,bulge
from rush import norm,beam,shard

def stroke(m,k,w,c,f=1,j=0,kind='Comb',taper=.65):
    if f>.002 and w>.1 and np.linalg.norm(k[-1]-k[0])>.45:
        m.flow(kind,k,w*bulge(sample(len(k)),taper),c,f,j)

def pose(n,t):
    # Angle, edge distance, arm, torso drive, knee compression.
    if n=='Arcbolt':
        a=key(t,(0,.08),(2,0),(4,-.21),(6,-.22),(10,.07),(12,.08))
        b=key(t,(0,.06),(2,.41),(4,-.63),(7,-.21),(11,.10))
        return a,89+13*b,a+.27,b,2*abs(b)
    if n in ('Resolve','Poise'):
        s=phase(t,0,35) if n=='Resolve' else 1
        a=1.01+1.5*s+.033*sin(t*pi/8)
        return a,106-7*s,a-.53,-.14-.38*s,6*s
    if n in ('Drawsteel','Snapcut'):
        short=n=='Snapcut'
        a=key(t,(0,2.48 if short else .71),(3,1.87),(5,1.49),(7,-.21),(9,-1.49),
              (11,-1.66),(15,-1.41),(20,-.78))
        b=key(t,(0,-.2),(4,-.49),(7,.69),(11,.42),(19,-.22))
        return a,107+14*b,a-.12,b,key(t,(0,1),(4,6),(8,-4),(16,1))
    if n=='Passado':
        a=key(t,(0,-.78),(4,.21),(6,0),(10,0),(14,-.09),(20,-1.72))
        b=key(t,(0,-.22),(4,-.74),(6,.92),(8,.94),(14,.27),(19,-.18))
        return a,102+28*b,a+.42-b*.45,b,3+2*b
    if n=='Hammerfall':
        a=key(t,(0,-1.72),(5,-2.39),(7,-1.87),(9,-.32),(10,.53),(13,1.03),(16,1.11),(20,.71))
        b=key(t,(0,-.18),(5,-.71),(9,.59),(10,.85),(13,.79),(20,-.20))
        return a,109+15*b,a+.22,b,key(t,(0,0),(5,-6),(11,8),(16,5),(20,1))
    a=key(t,(0,2.48),(2,1.82),(5,-.22),(7,-1.48),(10,-1.56),(15,-.92),(23,.71))
    b=key(t,(0,-.53),(3,-.24),(5,.84),(9,.48),(13,-.23),(20,-.15))
    return a,105+18*b,a-.21,b,key(t,(0,6),(5,0),(11,-2),(20,2))

def point(n,t):
    a,l,*_=pose(n,t)
    return rot(a)*l

def swipe(m,n,t,start,end,down=False):
    if t<start or t>=end+9:return
    f=(1-phase(t,end,end+8))*phase(t,start-1,start+2)
    # Blade samples define the outer cutting edge. At release the envelope
    # is shed tangentially, while the inside lip erodes from the hilt out.
    u=sample(36)
    z=np.linspace(max(start-1,t-6.7),min(end,t),len(u))
    if z[0]>=z[-1]:return
    tip=np.array([point(n,x) for x in z])
    h=np.maximum(0,t-z)
    tang=np.gradient(tip,axis=0)
    tang/=np.maximum(.1,np.linalg.norm(tang,axis=1))[:,None]
    tip+=tang*(2.7*h)[:,None]+tip*(.029*h)[:,None]
    if down:f*=1-phase(t,9,13)
    if n=='Chronocut':f*=1-phase(t,6,10)
    root=tip*(1-(.58 if down else .48)*bulge(u,.65)*(1-phase(h,1,8)))[:,None]
    w=key(t,(start,0),(start+3,1),(end,1),(end+7,.24))
    # Specularity moves with the last two poses. The older history is
    # semitransparent and cools well before the tip stops.
    live=1-phase(h,.3,5.8)
    m.film('Cutting',root,tip,'silver',f*w*(.29+.71*live),seed=2 if down else 5)
    m.flow('Razor',tip,(1.5+6*live)*bulge(u,.39),'silver',f*(.34+.66*live),1)
    p=tip*(1-.13*np.sin(phase(u,.04,.98)*pi))[:,None]
    stroke(m,p,2.1,'silver',f*.61,1,'Comb')
    m.flare(tip[-1],39*f*phase(end+2-t,0,4),delta(tip[-2],tip[-1]),'pearl')

def stab(m,t):
    # A single forward step compresses the air then sends two peeled
    # tongues back down the sides of the steel.
    if t<4 or t>16:return
    x=key(t,(4,87),(6,169),(7,219),(9,248),(16,280))
    f=phase(t,4,6)*(1-phase(t,9,16))
    end=V(x,0)
    u=sample(25)
    start=V(50+142*phase(t,8,16),0)
    tip=end+X*6
    k=along(start,tip,u)
    m.flow('Shear',k,20*bulge(u,.45)*(1.28-u), 'silver',f*.78,2)
    for i in range(3):
        d=(-1)**i
        lag=phase(t,5+i%2,12+i%3)
        a=end-X*(11+9*i)+V(-25,d*(6+4*sin(i)))
        b=a+V(-92-17*sin(2*i)-42*lag,d*lag*(12+9*i))
        q=bend(b,a+V(-49,d*(7+9*lag)),a,u)
        stroke(m,q,8 if i<2 else 4,'silver',f*(1-.6*lag),i,'Comb')
    beam(m,start,end,10,'silver',f,'Comb')
    beam(m,start,end+X*16,3,'pearl',f,'Razor')
    m.flare(end,49*f,0,'pearl')

def surge(h,u):
    # The top of the wave outruns its foot, then curls down. It is
    # emitted by the overhead cut and carries on after the blade stops.
    s=phase(h,0,4)
    front=104+43*h-1.12*h*h
    a=V(front-50-143*s,-108-56*s+6*h)
    b=V(front+16+29*s,-73-48*s)
    c=V(front+39,47+45*s)
    d=V(front-112-27*s,128-3*h)
    return curve(a,b,c,d,u)

def wave(m,h):
    u=sample(42)
    k=surge(h,u)
    f=phase(h,-1,2)*(1-phase(h,9,16))
    if f<=0:return
    v=bulge(u,.73)
    back=k.copy()
    # Broad reach, narrow travelling specular. The detached edge keeps
    # the orientation of the cut, then its base peels into the slipstream.
    fold=.21*np.sin(7*u-.44*h)+.13*np.cos(13*u-.47*h)
    back[:,0]-=v*(39+55*phase(h,0,5))*(1-.28*u+fold)
    back[:,1]+=v*18*np.sin(8*u-.47*h)
    focus=.23+.53*phase(h,1,10)
    press=np.exp(-((u-focus)/.22)**2)
    m.film('Curl',back,k,'silver',f*(.43+.57*press),seed=4)
    crest=bulge(u,.44)*(.31+.69*press)
    m.flow('Razor',k,10*crest,'silver',f,3)
    # Mist detaches near the travelling highlight. Each point drifts
    # briefly along the edge tangent and carries a fraction of the
    # original travel speed. It never draws straight bars across the arc.
    for i in (0,1):
        v=sample(27)
        r=.16+.12*i+.52*v
        lag=(1.1+2.1*i+.81*np.sin(8*r-h*.46+i))*phase(h,0,5)
        z=np.maximum(0,h-lag)
        history=np.array([surge(t,a) for t,a in zip(z,r)])
        tangent=np.gradient(history,axis=0)
        tangent/=np.maximum(.2,np.linalg.norm(tangent,axis=1))[:,None]
        history+=tangent*(lag*(4.2-7*i))[:,None]
        history+=X*(lag*(16-1.12*h))[:,None]
        peel=bulge(v,.63)
        density=f*phase(h,0,4)*(1-phase(h,7+i,14))*(.78-.31*i)
        m.flow('Slipstream',history,(37+9*i)*peel,'silver',density,i+1)
    # The sharp ridge cracks away briefly where it is turning fastest.
    a=unit(focus+.23-.42*u)
    rind=surge(h,a)-X*((7+6*np.cos(7*a-.49*h))*bulge(u,.53))[:,None]
    stroke(m,rind,3.8,'silver',f*.76,2,'Comb')
    q=surge(h,focus)
    m.flare(q,31*f,-1.12,'silver')

def hold(m,n,t):
    p=point(n,t)
    v=phase(t,0,36) if n=='Resolve' else 1
    d=norm(p)
    for i in range(4):
        cycle=(t/16+i*.273)%1
        q=p*(.23+.73*cycle)
        across=side(d)*(-1)**i
        end=q+across*3
        tip=end+across*(2+3*i)+d*(21+8*sin(t*.35+i))
        k=bend(tip,end+across*8,end,sample(16))
        stroke(m,k,6,'brass',(.19+.81*v)*sin(cycle*pi),i,'Furnace')
    beam(m,p*.38,p*.98,12,'wine',v*.87,'Comb')
    beam(m,p*.3,p,4,'sun',v,'Comb')
    m.flare(p,14+v*14+10*sin(t*pi/8)**2,-.79,'sun')

def timeedge(t):
    a=phase(t,1,9)
    b=phase(t,3,9)
    return V(256-128*a,-58*(1-a)),V(65+63*b,9*(1-b))

def cleave(m,t):
    if t<10:swipe(m,'Chronocut',t,2,7)
    u=sample(25)
    if 1<=t<11:
        a,b=timeedge(t)
        f=phase(t,0,2)*(1-phase(t,7,10))
        for i,(p,c) in enumerate([(a,'silver'),(b,'brass')]):
            d=rot(1.2 if i else -1.32)
            q=bend(p-d*87,p+V(23 if i else -21,0),p+d*81,u)
            stroke(m,q,19,c,.73*f,i,'Shear')
            stroke(m,q,4,'pearl',f,i,'Razor')
    # At the meeting point time arrests, then the bright slit fractures.
    if t<9:return
    f=1-phase(t,12,21)
    s=phase(t,8,12)
    p=X*128
    d=rot(-1.16)
    k=along(p-d*(46+99*s),p+d*(61+115*s),u)
    stroke(m,k,23,'brass',f*.83,3,'Furnace')
    stroke(m,k,6,'pearl',f,2,'Razor')
    m.flare(p,61*f*(1-phase(t,11,15)),-1.16,'sun')
    for i in range(5):
        axis=rot(1.34+i*2.399)
        r=(56+62*sin(i)**2)*s
        q=bend(p,p+axis*r*.72+side(axis)*12,p+axis*r,u)
        if i%3==1:stroke(m,q,6,'brass',f*(1-s*.78),i,'Comb')
        shard(m,q[-1],axis,17*f,7*f,'sun',f,i)

def dart(t):
    return V(94+64*t+1.55*t*t,0)

def gun(m,t):
    p=point('Arcbolt',t)
    f=phase(t,0,2)*(1-phase(t,2,7))
    if f<=0:return
    # The two vents open at different pressures. The plume stays at
    # the rim as the stock recoils, while the bolt keeps going.
    for i in (-1,1):
        start=p+V(-6,3*i)
        k=curve(start,start+V(40,-i*2),start+V(33,21*i),start+V(26+8*i,38*i),sample(18))
        stroke(m,k,23,'ion',f,i,'VapourJet')
    beam(m,p-X*6,p+X*80,6*f,'moon',f,'Razor')
    m.flare(p,39*f,0,'moon')

def rail(m,t):
    if t==0 or t>=16:return
    head=dart(t)
    f=1-phase(t,11,16)
    u=sample(50)
    start=dart(max(0,t-4.7))
    p=along(start,head,u)
    # An evacuated dark channel trailing a compressed, white hot core.
    # A single loose arc jumps the gap in the rail. Its smaller branch
    # springs from a bend on that same arc.
    stroke(m,p,23,'ion',f*.96,2,'Channel')
    shaft=along(head-X*min(174,61*t),head,u)
    m.flow("Razor",shaft,8.7*bulge(u,.42)*u,'pearl',f,0)
    d=bulge(u,.38)*(1-u**2)
    y=d*(-11+19*np.sin(11*u-.84*t)+4.2*np.sin(47*u+.89*t)+3.2*np.cos(102*u-.83*t))
    arc=p+Y*y[:,None]
    stroke(m,arc,3.5,'ion',f,2,'Comb')
    stroke(m,arc,1.54,'moon',f,1,'Razor')
    j=19+t%9
    hook=arc[j]+V(-24,-13)
    branch=bend(arc[j],hook,hook+V(-45,5),u)+Y*(bulge(u)*np.sin(35*u+t)*3.3)[:,None]
    stroke(m,branch,1.7,'ion',f*.84,1,'Razor')
    m.flare(head-X*10,26*f,0,'pearl')
    shard(m,head+X*10,X,45,8,'moon',f)

def moth(t):
    z=t*tau/37
    return V(-77-34*cos(z),-73+25*sin(z+.47)-37*phase(t,7,12)*(1-phase(t,12,22))),.19+.38*sin(z+.37)

def seed(t):
    p=moth(10)[0]+V(-8,8)
    return bend(p,p+V(13,104),V(15,12),phase(t,10,18))

def honey(m,t,idle=False):
    p,a=(O,.05*sin(t*pi/8)) if idle else moth(t)
    if hasattr(m,'moth'):m.moth(p,a,idle)
    else:
        beam(m,p-X*13,p+X*15,17,'sun')
        for j in (-1,1):
            beam(m,p,p+rot(-2.4+j*.74*cos(t*tau/(8 if idle else 7.4)))*19,10,'brass')
    if idle:return
    s=phase(t,4,10)*(1-phase(t,10,13))
    m.flare(p+V(-7,6),22*s,.21,'sun')
    if 10<t<24:
        q=seed(t)
        v=np.linspace(max(10,t-5),min(18,t),18)
        f=1-phase(t,17,23)
        if t<22:
            k=np.array([seed(h) for h in v])
            stroke(m,k,16,'honey',f,1,'Pollen')
            stroke(m,k,1.5,'sun',f*.85,1,'Razor')
        m.flare(q,15*f,.53,'sun')
        if t<19:shard(m,q,norm(q-seed(t-1)),15,11,'sun',f)

def drive(t):
    s=key(t,(0,0),(6,-18),(9,-24),(12,41),(14,53),(19,29),(29,-4),(38,0))
    return V(-106+s,-29-12*cos(t*tau/38)+18*phase(t,9,15)*(1-phase(t,16,23))),.12*cos(t*tau/38)

def fist(t):
    p,a=drive(t)
    return p+V(key(t,(0,17),(7,10),(10,19),(13,71),(15,74),(22,11),(38,17)),
               key(t,(0,13),(6,4),(11,14),(15,7),(20,21),(28,15),(38,13)))

def punch(m,t,idle=False):
    p,a=(O,.16*cos(t*pi/16)) if idle else drive(t)
    q=p+V(15,13+2*sin(t*pi/8)) if idle else fist(t)
    d=norm(q-p)
    if hasattr(m,'piston'):m.piston(p,a,q)
    else:
        beam(m,p-X*16,p+X*14,25,'brass')
        beam(m,p,q,7,'pearl')
        beam(m,q-X*15,q+X*13,19,'sun')
    if idle:return
    # The cylinder vents as it unlocks, again as the piston retracts.
    for i in (-1,1):
        age=t-(9 if i<0 else 16)
        if not 0<age<13:continue
        root=drive(t-age)[0]*.38+p*.62+V(-9,i*6)
        u=sample(17)
        g=phase(age,0,7)
        k=bend(root+V(-age,-age),root+V(-33*g,-27*g*i),root+V(-64*g,-age*3-7*i),u)
        stroke(m,k,17+age*1.5,'pearl',.74*(1-phase(age,2,10)),i,'VapourJet')
    f=phase(t,7,11)*(1-phase(t,14,20))
    if f>0:
        for i in [-1,1]:
            k=bend(p-X*13,p+V(-26,5*i),p+V(-44-9*i,6*i)*f-X*13,sample(14))
            stroke(m,k,10,'fire',f,i,'Slag')
        m.flare(p-X*13,19*f,0,'sun')
    if 10<t<17:
        k=np.array([fist(s) for s in np.linspace(t-2,t,14)])
        for i in (-1,1):
            stroke(m,k+Y*8*i,7,'brass',f,i,'Comb')

def bell(t):
    z=t*tau/42
    return V(-57*cos(z-.91),-95+24*sin(z)-41*phase(t,11,15)*(1-phase(t,15,27))),.18*cos(z-.8)

def spout(t):
    p=bell(12)[0]+Y*9
    return bend(p,p*.61+X*15,V(-7,52),unit((t-12)/7)**1.38)

def jelly(m,t,idle=False):
    p,a=(O,.12*sin(t*pi/16)) if idle else bell(t)
    s=key(t,(0,0),(10,1),(14,-1),(24,.3),(42,0)) if not idle else .47*sin(t*pi/8)
    if hasattr(m,'bell'):m.bell(p,a,s,idle)
    else:
        beam(m,p-X*(19+5*s),p+X*(19+5*s),24-4*s,'moon')
        for j in (-1,0,1):
            beam(m,p+X*j*8,p+V(j*15+5*sin(t*.41),31),4,'ion')
    if idle:return
    # Fill the bell up from its skirt, then expel the heavy drop.
    if 5<t<14:
        v=phase(t,5,11)*(1-phase(t,11,14))
        for i in (-1,1):
            k=bend(p+V(i*20,23),p+V(i*17,4),p+Y*11,sample(16))
            stroke(m,k,11,'lagoon',v*.73,i,'Dew')
    if 12<t<24:
        u=sample(33)
        f=phase(t,12,15)*(1-phase(t,17,24))
        k=np.array([spout(z) for z in np.linspace(max(12,t-6.2),min(19,t),len(u))])
        k+=X*(np.sin(6*u-.5*t)*bulge(u)*8)[:,None]
        m.flow('Dew',k,(10+32*u*u)*bulge(u,.52),'lagoon',f,1)
        m.flare(k[-1],15*f,.96,'foam')

def crest(t,u):
    # Spread along the impact plane, then steal the foot's momentum
    # to throw a crest back over the incoming column.
    g=phase(t,-1,5)
    h=phase(t,1,9)
    fall=phase(t,8,19)
    return curve(V(-53*g,9*g),V(18*g,55*g-33*h),
        V(101*g-6*h,17*g-39*h),V(42*g-25*h,-63*h+58*fall),u)+Y*(24*fall)+X*(11*fall)

def splash(m,t):
    u=sample(35)
    f=phase(t,-1,3)*(1-phase(t,8,19))
    p=crest(t,u)
    k=phase(t,0,6)
    d=phase(t,1,9)
    w=bulge(u,.66)*(22+24*k)*(1+.28*np.sin(10*u-.47*t))
    m.flow('Tide',p,w,'lagoon',f,1)
    for i in range(2):
        foot=p[9+4*i]
        tip=foot+V(-k*(66-i*19),-(29+12*i)*k-8*d+1.8*t)
        q=bend(foot,foot+V(-47*k,9*i),tip,u)
        stroke(m,q,21-10*i,'lagoon',f*(1-.42*d),i+1,'Dew')
    # Spray tears off the lip with the local velocity and separates
    # into thinning strata as the crest settles.
    if 3<t<17:
        for j in (0,2):
            a=t-j
            if a<3:continue
            k=.53+.13*j
            z=crest(a,k)
            v=z-crest(a-1,k)
            edge=crest(a,k+.11)
            dr=V(11-4*j,-7-j)*d+v
            fan=bend(z,edge+dr*.77,edge+dr*1.63+Y*(a*.49),u)
            stroke(m,fan,11-j*3,'lagoon',.79*f,j+3,'Dew')
        q=bend(p[29],p[31]+V(-3,-22*d),p[-1]+V(-26*d,13*d),u)
        stroke(m,q,9,'lagoon',f*.75,3,'Dew')
    if t<6:m.flare(O,29*(1-phase(t,1,6)),.1,'foam')

projects=dict(Drawsteel=(21,lambda m,t:swipe(m,'Drawsteel',t,4,9)),
              Passado=(21,stab),Hammerfall=(21,lambda m,t:swipe(m,'Hammerfall',t,6,11,True)),
              Riftwave=(16,wave),Resolve=(48,lambda m,t:hold(m,'Resolve',t)),
              Poise=(16,lambda m,t:hold(m,'Poise',t)),
              Snapcut=(16,lambda m,t:swipe(m,'Snapcut',t,4,9)),
              Chronocut=(24,cleave),Arcbolt=(13,gun),Railshot=(16,rail),
              Honeyspark=(37,honey),Firefly=(32,lambda m,t:honey(m,t,True)),
              Pilejack=(38,punch),Scuttle=(32,lambda m,t:punch(m,t,True)),
              Medusa=(42,jelly),Float=(32,lambda m,t:jelly(m,t,True)),
              Splume=(19,splash))

def contacts(n,t):
    windows={'Drawsteel':(4,9),'Snapcut':(4,9),'Hammerfall':(6,11),'Chronocut':(2,7)}
    if n in windows and windows[n][0]<=t<=windows[n][1]:
        # Close gaps during the fastest portion of the swing.
        for z in np.linspace(t-1,t,6):
            q=point(n,z)
            yield q*.12,q,18
    if n=='Passado' and 5<=t<=10:
        yield X*16,X*key(t,(4,87),(6,169),(7,219),(9,248),(16,280)),19
    if n=='Riftwave' and t<=11:
        for a,b in zip(surge(t,sample(10))[1:-1],surge(t,sample(10))[2:-1]):
            yield a,b,37
    if n=='Chronocut':
        if 1<=t<=9:
            for p in timeedge(t):yield p-Y*54,p+Y*54,18
        if 10<=t<=12:yield V(96,74),V(164,-82),37
    if n=='Railshot' and 1<=t<=12:yield dart(t-1),dart(t)+X*8,15
    if n=='Honeyspark' and 11<=t<=18:yield seed(t-1),seed(t),16
    if n=='Pilejack' and 11<=t<=15:yield fist(t-1),fist(t)+X*11,21
    if n=='Medusa' and 13<=t<=19:yield spout(t-1),spout(t),23

def export():
    def vec(p):return f'new({p[0]:.4f}f,{p[1]:.4f}f)'
    dest=Path(__file__).resolve().parents[2]/'Aftertides/Items/Armory/SwellTracks.g.cs'
    text=['// Generated from Tools/Swell/acts.py. Local pixels, one sample per logic tick.',
          'using Microsoft.Xna.Framework;','','namespace Aftertides;','']
    waves=('Riftwave','Railshot')
    for kind,names in [('BelatedStroke',list(projects)[:8]),('WakeTrace',['Arcbolt','Railshot']),('WakeFriend',['Honeyspark','Pilejack','Medusa'])]:
        text+=['public sealed partial class '+kind,'{']
        for n in names:
            duration=projects[n][0]
            if kind!='WakeFriend' and n not in waves:
                text.append(f'    static readonly StrokeKey[] {n}Keys = {{')
                for t in range(duration):
                    text.append('        new('+', '.join(f'{a:.5f}f' for a in pose(n,t))+'),')
            elif kind=='WakeFriend':
                text.append(f'    static readonly Vector2[] {n}Body = {{')
                for t in range(duration):
                    text.append('        '+vec({'Honeyspark':moth,'Pilejack':drive,'Medusa':bell}[n](t)[0])+',')
            if n not in waves:text+=['    };']
            text.append(f'    static readonly JetBar[][] {n}Path = {{')
            for t in range(duration):
                row=', '.join(f'new({vec(a)}, {vec(b)}, {w:.2f}f)' for a,b,w in contacts(n,t))
                text.append('        new JetBar[] { '+row+' },' if row else '        System.Array.Empty<JetBar>(),')
            text.append('    };')
        text+=['}','']
    dest.write_text('\n'.join(text))
