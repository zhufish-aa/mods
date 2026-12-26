"""Shoal: gameplay-space curves in local pixels, +y down. Sampled at 60 Hz."""
from math import pi,tau,sin,cos,atan2
from pathlib import Path
import numpy as np
from Stage import V,rot,side,phase,unit,key,delta
from motion import X,Y,O,sample,along,bend,curve,bulge
from rush import norm

def band(m,k,w,c,f=1,j=0,kind='Plume'):
    if f>.003 and w>.1:
        m.flow(kind,k,w*bulge(sample(len(k)),.58),c,f,j)

def pose(n,t):
    if n=='Twinfall':
        a=key(t,(0,-.47),(3,-1.16),(5,-.12),(7,-.38),(10,-.96),(12,0),(19,0),(22,-.85),(25,-.47))
        lean=key(t,(0,0),(3,-.38),(5,.43),(10,-.16),(12,.48),(14,-.84),(18,-.44),(20,-.14),(25,0))
        return a,77+lean*7,a+.12,lean,3*lean
    if n=='Longspur':
        s=phase(t,0,5)
        recoil=phase(t,5,7)*(1-phase(t,7,14))
        return 0,69,.43*(1-s)-.44*recoil,.36*s-.63*recoil-.24*phase(t,13,20),s-recoil*3
    a=key(t,(0,.09),(2,0),(4,-.39),(6,-.33),(11,.1),(13,.09))
    lean=key(t,(0,.05),(2,.31),(4,-.43),(8,-.16),(13,.05))
    return a,83+lean*18,a+.22,lean,3*abs(lean)

def tip(n,t):
    a,r,*_=pose(n,t)
    return rot(a)*r

# A fast pilot star and a short channeled plasma blast. All longitudinal
# distances are sampled once for both the live collision and the meshes.
def pilot(h):
    start=tip('Twinfall',5)
    return start+V(49*h+2.3*h*h,-9*sin(pi*phase(h,0,5))-start[1]*phase(h,0,5))

def reach(h):
    return key(h,(0,86),(1,184),(2,392),(3,608),(4,761),(7,804),(13,848))

def socket(m,t,j):
    p=tip('Twinfall',t+7*j)
    h=t-5
    f=phase(t,0,5)*(1-phase(h,0,3))
    if f<=.01:return
    # The two wisps fold into the crystal before the arm straightens.
    for i in [-1,1]:
        d=rot(-.51+.93*i-.19*t)
        l=(23+25*j)*(1-.68*f)
        k=bend(p+d*l,p+side(d)*(12+17*j),p,sample(16))
        band(m,k,10+7*j,'violet',f,i,'Foam')
    m.flare(p,(38+40*j)*f,0,'volt')

def ignition(m,t):
    socket(m,t,0)
    h=t-5
    if h<=0 or h>10:return
    p=pilot(h)
    u=sample(19)
    k=np.array([pilot(z) for z in np.linspace(max(0,h-2.9),h,19)])
    f=1-phase(h,6,10)
    s=phase(h,-1,3)
    band(m,k,21*s,'violet',f,1,'Plume')
    band(m,k,4*s,'volt',f,1,'Razor')
    # The pinprick leaves a broken, very narrow plume.
    for i in [-1,1]:
        q=k.copy()
        q[:,1]+=i*s*(6+7*np.sin(u*6-.38*t+i))*(1-u**4)
        band(m,q,11,'volt',f,i,'Foam')
    m.flare(p,41*f,.03,'volt')
    band(m,np.linspace(p-X*43*s,p+X*11,9),10*s,'moon',f,4,'Comb')

def starwake(m,t):
    socket(m,t,1)
    h=t-5
    if h<0:return
    # A concentrated jet rolls open behind the leading pressure front.
    # The source pinches shut before the far end breaks up.
    p=tip('Twinfall',t+7)
    l=reach(h)
    release=phase(h,7,12)
    start=along(p,V(l-16,0),release)
    q=V(l,0)
    u=sample(43)
    f=1-phase(h,7,12)
    if f<=0:return
    if h==0:
        m.flare(p,65,0,'volt')
        return
    k=along(start,q,u)
    x=k[:,0]
    power=phase(h,0,3)*(1-.27*phase(h,4,7))
    plume=phase(u,0,.14)**.42
    horn=(1-phase(u,.85,1))**.53
    swell=1+.32*np.sin((x-113*h)*.021)+.11*np.sin((x-74*h)*.067)
    width=(7+plume*horn*power*(47+18*np.cos(u*3.8)))*swell
    m.flow('Spout',k,width,'volt',f,2)
    # Detached sheets convect at different speeds. The first broad
    # filament lifts off at the muzzle, short hot strips chase the tip.
    for i in range(9):
        side=(-1)**i
        delay=(i*.631+h*(.13+.025*cos(i*21)))%1
        right=l-43-delay*min(680,l-62)
        span=71+84*(.5+.5*sin(i*17+h*.24))
        left=max(start[0],right-span)
        if right-left<4:continue
        a=sample(17)
        amp=side*power*(14+23*abs(sin(3*i+.81)))*sin(pi*delay)**.44
        strip=bend(V(left,amp*1.42),V(.46*left+.54*right,amp*1.06),V(right,amp*.18),a)
        strip[:,1]+=np.sin(6*a+h-i)*5*power
        band(m,strip,27,'violet' if i%3 else 'volt',f*.87,i,'Foam')
        if i%2==0:band(m,strip,2.7,'moon',f*.84,i,'Razor')
    # Very short leading cap and high-energy central shaft.
    for i in [-1,1]:
        r=power*(31+8*cos(h*.99+i))
        edge=bend(q+V(-104*power,i*r),q+V(-11,i*r*1.36),q+X*5,sample(17))
        band(m,edge,21,'volt',f,i,'Comb')
    m.flare(q,63*f,0,'moon')
    m.flare(start,(78+19*sin(.9*t))*f,0,'volt')
    if 1<=h<=7:
        for i in (-1,1):
            strip=bend(start+X*6,start+V(43,37*i),start+V(77+6*h,i*(29+14*sin(h*.57+i))),sample(15))
            band(m,strip,25,'volt',power*f,i,'Foam')

# Arrow flex and string release share the nock. The wings diverge after
# release, bank through the target line and continue along the same tangent.
def arrow(t,j):
    age=max(0,t)
    x=64+age*(68 if j==0 else 50)
    y=j*89*sin(pi*phase(age,0,6.6))*(.85+.15*phase(age,0,3))
    return V(x,y)
def direction(t,j):
    return delta(arrow(t,j),arrow(t+.2,j))

def bow(m,t):
    load=phase(t,0,4)*(1-phase(t,4,5))
    kick=sin((t-5)*1.84)*np.exp(-max(t-5,0)*.32) if t>=5 else 0
    center=V(17+5*phase(t,0,4)-4*phase(t,5,7),1-4*phase(t,5,9))
    # Curved bow limbs, raised grip, two separate halves of the string.
    u=sample(33)[:,None]
    s=sample(7)[None,:]
    x=(s-.735)*16-(9*load-3*kick)*(2*u-1)**2
    y=(.5-u)*(110-10*load+3*kick)
    if hasattr(m,'part'):
        m.page('Limbs','Yew').grid(center[0]+x,center[1]+y,u,s)
    else:
        m.page('Bow').strip(0,center[0]+x[:,4]-9*(2*u[:,0]-1)**2,
                             center[1]+y[:,0],6,(120,174,85),1)
    nock=center+V(-11-17*load+6*kick,0)
    for j in (-1,1):
        end=center+V(-11-9*load+3*kick,j*(51-5*load+kick))
        k=bend(end,along(nock,end,.47)+X*3*kick,nock,sample(9))
        m.page('Thread').strip(0,*k.T,1.28,(253,242,188),.91)
    if t<5:
        shaft(m,nock+V(70,0),0)
        m.flare(nock+V(62,0),25*load,0,'leaf')
    else:
        f=1-phase(t,6,12)
        for sign in (-1,1):
            k=bend(center+X*8,V(69,sign*43),V(127,sign*47),sample(15))
            band(m,k,24,'leaf',f,sign,'Foam')
        m.flare(center+X*26,37*f,0,'lime')

def shaft(m,p,a):
    if hasattr(m,'part'):
        m.part('Flight',p,a,75,8.5,.978,.5)
    else:
        m.page('Shaft').strip(0,*np.linspace(p-rot(a)*71,p,6).T,4,(249,220,166),1)

def wingflight(m,t):
    for j in (-1,1,0):
        age=t-(1 if j else 0)
        if age<0:continue
        u=sample(21)
        k=np.array([arrow(z,j) for z in np.maximum(0,age-(2.65 if j else 2.85)*(1-u))])
        q=arrow(age,j)
        f=1-phase(age,12 if not j else 16,16 if not j else 20)
        if age:
            band(m,k,27 if j else 37,'leaf',.92*f,j,'Slip')
            band(m,k,9,'lime' if j else 'sun',f,j,'Comb')
            band(m,k,1.66,'lime',.77*f,j,'Razor')
        if f>.45:
            shaft(m,q,direction(age,j))
            m.flare(q-rot(direction(age,j))*12,(19 if j else 32)*f,direction(age,j),'lime')
        if j and 2<=age<=8:
            # The feather wake springs off at the turn.
            d=phase(age,2,6)
            p=arrow(3,j)
            c=bend(p-X*54,p+V(37,23*j),p+V(124,35*j),u*d)
            band(m,c,16,'lime',1-phase(age,4,8),j,'Foam')

# A high pressure gas jet, incandescent tracer and tumbling casing. The
# cloth of smoke and the breech follow the recoil on different clocks.
def chamber(m,t):
    h=t-2
    if h<0:return
    p=tip('Redline',2)
    u=sample(17)
    f=1-phase(h,1,5)
    v=phase(h,-2,2)
    # Residual gas climbs with the barrel at the lip. The detached
    # front of the plume stays on the original firing line.
    q=tip('Redline',t)
    throat=q-p
    def pressure(end,guide):
        return bend(q,guide+throat*.28,end,u)
    k=pressure(p+V(140*v,-7*h),p+V(41,-4))
    band(m,k,54,'coal',f,1,'Pressure')
    band(m,k,29,'fire',f,2,'Comb')
    for i in range(5):
        sign=(-1)**i
        d=rot(sign*(.24+.14*i))
        k=pressure(p+d*(94-10*i)*v-X*h,p+d*44*v)
        band(m,k,18,'fire',f,i,'Foam')
        band(m,k,2,'spark',.72*f,i,'Razor')
    m.flare(q+rot(pose('Redline',t)[0])*6,76*f,pose('Redline',t)[0],'fire')
    z=phase(h,0,11)
    k=bend(q,q+V(44,1),q+V(42+42*z,-51*z),u)
    band(m,k,28,'smoke',.65*phase(h,0,3)*(1-phase(h,3,11)),8,'Smoke')
    casing=V(37-6*h,-8-10*h+.96*h*h)
    if hasattr(m,'part'):m.part('Case',casing,.72*h,10,5,.5,.5)
    else:m.page('Eject').card(0,casing,10,5,.72*h,(210,133,54))

def slug(t):
    return tip('Redline',2)+V(115*t,0)
def tracer(m,t):
    if t==0:return
    p=slug(t)
    u=sample(26)
    f=1-phase(t,9,12)
    body=p-X*(min(t,2.1)*112*(1-u))[:,None]
    band(m,body,30,'coal',f,2,'Pressure')
    band(m,body,14,'fire',f,0,'Slip')
    band(m,body,3.3,'spark',f,1,'Razor')
    for i in [-1,1]:
        q=bend(p-X*53,p+V(-54,i*18),p+V(-124,i*19),u)
        band(m,q,14,'ember',f,i,'Foam')
    m.flare(p,51*f,0,'fire')

# Companion paths are relative to the current mark. Matching end poses
# avoid a reset jump on the next independent attack cycle.
def bird(t):
    x=key(t,(0,-102),(5,-129),(9,-82),(17,-112),(21,-72),(29,-124),(36,-102))
    y=key(t,(0,-49),(6,-68),(10,-56),(18,-15),(22,-11),(32,-46),(36,-49))
    p=V(x,y)
    return p,delta(p,O)

def seed(t,j):
    trigger=7+12*j
    p,a=bird(trigger)
    start=p+rot(a)*23
    s=phase(t-trigger,0,6)
    return bend(start,start+V(57,(-1 if j==0 else 1)*41),V(23,13-26*j),np.array([s]))[0]

def humming(m,t,idle=False):
    p,a=(O,.12*cos(t*.21)) if idle else bird(t)
    if hasattr(m,'avatar'):m.avatar('Swift',p,a)
    else:band(m,np.linspace(p-29*rot(a),p+21*rot(a),11),19,'leaf')
    if idle:return
    for j in (0,1):
        h=t-7-j*12
        f=phase(h,-2,1)*(1-phase(h,6,9))
        if f<=0:continue
        m.flare(p+rot(a)*21,23*(1-phase(h,0,3)),a,'pollen')
        if h<=0:continue
        k=np.array([seed(z,j) for z in np.linspace(max(t-h,t-3),t,12)])
        band(m,k,13,'petal',f,j,'Slip')
        band(m,k,3,'pollen',f,j,'Comb')
        if hasattr(m,'part') and h<=6:
            m.part('Bud',k[-1],delta(k[-2],k[-1]),20,7,.95,.5)
        m.flare(k[-1],17*f,0,'pollen')

def orca(t):
    # Wind up under the target, leap, roll through the apex and swim back.
    if t<10:
        u=phase(t,0,10)
        return V(-92-30*u,-59+120*u),key(t,(0,.36),(4,1.64),(10,.07))
    if t<26:
        u=phase(t,10,26)
        p=curve(V(-122,61),V(-37,99),V(17,-126),V(109,-95),np.array([u]))[0]
        return p,key(t,(10,.07),(16,-1.01),(20,-.85),(26,.44))
    u=phase(t,26,48)
    p=curve(V(109,-95),V(177,37),V(-189,-173),V(-92,-59),np.array([u]))[0]
    return p,key(t,(26,.44),(30,1.39),(33,3.42),(42,3.92),(45,5.48),(48,tau+.36))

def breach(m,t,idle=False):
    p,a=(O,.16*sin(t*pi/16)) if idle else orca(t)
    if hasattr(m,'avatar'):m.avatar('Calf',p,a)
    else:band(m,np.linspace(p-33*rot(a),p+26*rot(a),13),25,'tide')
    if idle:return
    f=phase(t,9,14)*(1-phase(t,21,28))
    if f>.001:
        u=sample(21)
        k=np.array([orca(z)[0] for z in np.linspace(max(10,t-4.3),t,21)])
        band(m,k,41,'tide',f*.88,3,'Froth')
        for i in (-1,1):
            q=k+side(rot(a))*(i*13*bulge(u,.54))[:,None]
            band(m,q,13,'foam',f*.87,i,'Foam')
        m.flare(p+rot(a)*19,21*f,a,'foam')

projects=dict(Twinfall=(26,ignition),Starwake=(19,starwake),Longspur=(21,bow),Pinion=(22,wingflight),
              Redline=(14,chamber),Slug=(13,tracer),Needlewing=(36,humming),
              Hover=(32,lambda m,t:humming(m,t,True)),Porpoise=(48,breach),
              Sounding=(32,lambda m,t:breach(m,t,True)))

def contacts(n,t):
    if n=='Twinfall' and 6<=t<=11:
        yield pilot(t-6),pilot(t-5),21
    if n=='Starwake' and 6<=t<=12:
        yield tip('Twinfall',t+7),V(reach(t-5),0),32 if t>6 else 20
    if n=='Pinion':
        for j in (-1,1,0):
            h=t-abs(j)
            if 1<=h<=(16 if j else 12):yield arrow(h-1,j),arrow(h,j),12 if j else 16
    if n=='Slug' and 1<=t<=9:yield slug(t-1),slug(t),16
    if n=='Needlewing':
        for j in (0,1):
            if 1<=t-7-j*12<=6:yield seed(t-1,j),seed(t,j),12
    if n=='Porpoise' and 14<=t<=23:
        a,b=(orca(z) for z in (t-1,t))
        yield a[0]-rot(a[1])*13,b[0]+rot(b[1])*19,25

def export():
    def vec(p):return f'new({p[0]:.4f}f,{p[1]:.4f}f)'
    dest=Path(__file__).resolve().parents[2]/'Aftertides/Items/Armory/ShoalTracks.g.cs'
    text=['// Generated from Tools/Shoal/acts.py. Local pixels, one sample per logic tick.',
          'using Microsoft.Xna.Framework;','','namespace Aftertides;','']
    waves=('Starwake','Pinion','Slug')
    for kind,names in [('WakeTrace',['Twinfall','Starwake','Longspur','Pinion','Redline','Slug']),('WakeFriend',['Needlewing','Porpoise'])]:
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
                    text.append('        '+vec((bird if n=='Needlewing' else orca)(t)[0])+',')
            if n not in waves:text+=['    };']
            text.append(f'    static readonly JetBar[][] {n}Path = {{')
            for t in range(duration):
                row=', '.join(f'new({vec(a)}, {vec(b)}, {w:.2f}f)' for a,b,w in contacts(n,t))
                text.append('        new JetBar[] { '+row+' },' if row else '        System.Array.Empty<JetBar>(),')
            text.append('    };')
        text+=['}','']
    dest.write_text('\n'.join(text))
