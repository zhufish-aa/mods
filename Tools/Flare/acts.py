"""60 Hz. The sweep samples and the surfaces share the same local space, +y down."""
from math import pi,tau,sin,cos,atan2
from pathlib import Path
import numpy as np
from Stage import V,rot,side,key,phase,unit,delta
from motion import X,Y,O,sample,along,bend,curve,bulge
from rush import norm,beam,shard

def band(m,k,w,c,f,seed=0,layer='Plume'):
    if f>.004 and w>.1:
        m.flow(layer,k,w*bulge(sample(len(k)),.63),c,f,seed)

def pose(n,t):
    # Elbow leads the polearm. The wrist rolls the blade over on recovery.
    if n=='Drawtide':
        a=key(t,(0,.1),(4,1.41),(5,1.38),(7,0),(10,-1.99),(13,-2.41),(16,-2.28),(20,.1))
        h=key(t,(0,.42),(4,1.79),(7,-.26),(10,-1.69),(14,-1.86),(20,.42))
        lean=key(t,(0,.16),(4,-.36),(7,.62),(10,.33),(14,-.37),(20,.16))
        dip=key(t,(0,1),(5,8),(9,-4),(14,-1),(20,1))
        length=146
    elif n=='Moonfall':
        a=key(t,(0,.1),(5,-2.59),(7,-2.84),(9,-1.46),(11,.25),(12,.28),(15,1.22),(20,.1))
        h=key(t,(0,.42),(6,-2.01),(8,-1.42),(11,.57),(14,1.53),(20,.42))
        lean=key(t,(0,.16),(7,-.54),(11,.65),(15,.52),(20,.16))
        dip=key(t,(0,1),(7,-3),(11,7),(14,10),(20,1))
        length=146
    elif n=='Howitzer':
        a=key(t,(0,.13),(3,0),(5,-.41),(8,-.39),(14,.24),(18,.13))
        h=a+key(t,(0,.51),(3,.05),(6,1.17),(14,.72),(18,.51))
        lean=key(t,(0,.12),(3,.32),(5,-.54),(10,-.23),(15,.29),(18,.12))
        dip=key(t,(0,1),(3,0),(6,3),(14,4),(18,1))
        length=78
    elif n=='Prayer':
        a=key(t,(0,.05),(4,-1.36),(6,-.34),(10,-.54),(13,.07),(17,.05))
        h=a+.32
        lean=key(t,(0,.13),(4,-.33),(6,.37),(11,-.08),(13,.38),(17,.13))
        dip=key(t,(0,1),(4,-3),(7,1),(13,4),(17,1))
        length=66
    else:raise ValueError(n)
    return a,length+13*cos(h-a)+lean*10*cos(a)+dip*sin(a),h,lean,dip

def tip(n,t):
    a,r,*_=pose(n,t)
    return r*rot(a)

def blade(m,t,n):
    up=n=='Drawtide'
    start,peak,end=(4,7,11) if up else (7,11,15)
    p=tip(n,t)
    if t<peak:
        z=phase(t,-1,peak)
        m.flare(p,13+42*z,0,'pearl')
        if t<start:return
    w=phase(t,start-.7,peak+1)*(1-phase(t,end,end+5))
    if w<.01:return
    u=sample(31)
    # Sweep between measured points on blade and ferrule. Shrink the
    # history from its old end after the lantern-blue edge comes to rest.
    times=np.linspace(max(start,t-5.5),min(t,end),len(u))
    edge=np.array([tip(n,r) for r in times])
    reach=1+.34*w*bulge(u)
    line=edge*reach[:,None]
    thick=(.46+.38*(1-w)+.16*(1-u))
    inner=edge*thick[:,None]
    m.film('Plume',inner,line,'ink',w*unit(1.67*u),seed=4)
    m.flow('Comb',line,(14+24*w)*bulge(u),'glass',w,3)
    m.flow('Razor',line,6*bulge(u,.39),'pearl',w)
    for j in range(3):
        arc=edge*(reach-.34+.23*j+.047*np.sin(11*u-.89*t+j))[:,None]
        band(m,arc,41,'glass',w*.73,j,'Foam')
    m.flare(line[-1],w*60,pose(n,t)[0],'glass')

# A scudding horizontal cut reaches the end before the compressed wash
# tears open along its length. Keep the negative space below the cut.
def split(x):
    return np.stack([x,14-29*np.sin((x-96)/393)-.016*x],axis=-1)
def streak(t):
    return 161+178*max(0,min(t,5))
def rift(m,t):
    f=1-phase(t,10,18)
    u=sample(33)
    end=streak(t)
    base=split(142+u*(end-142))
    if t<10:
        z=1-phase(t,5,10)
        band(m,base,62,'ink',z,3)
        band(m,base,16,'glass',z,1,'Comb')
        band(m,base,5,'pearl',z,0,'Razor')
        p=split(end)
        d=phase(t,-.2,2)
        k=bend(p+V(-137,-59)*d,p+V(59,1)*d,p+V(-74,32)*d,u)
        band(m,k,29,'glass',z,3,'Comb')
        band(m,k,6,'pearl',z,0,'Razor')
        m.flare(p,98*z,0,'pearl')
    if t<5:return
    # A single asymmetric ridge. Disturbances travel forward at half the
    # speed of the initial incision. Cut two holes where the lip thins out.
    u=sample(57)
    z=phase(t,4.6,10)
    retreat=phase(t,10,18)
    x0=134+813*retreat
    x1=218+908*phase(t,4,13)
    x=x0+(x1-x0)*u
    foot=split(x)
    peak=.18+.49*phase(t,5,14)
    load=np.exp(-((u-peak)/.25)**2)
    size=bulge(u,.52)*(.38+load*.83+.15*np.sin(15*u-.64*t))
    size*=1-.62*phase(t,7,12)*np.exp(-((u-.36)/.048)**2)
    height=size*z*(1-retreat*.48)
    lip=foot+np.stack([height*(148+41*np.sin(u*11-.43*t)),height*(-184+16*np.sin(u*17-.68*t))],axis=-1)
    m.film('Plume',foot+Y*14,lip,'ink',bulge(u)*f,seed=2)
    m.flow('Comb',lip,(27+27*load)*bulge(u),'glass',f*.88,1)
    m.flow('Foam',lip,89*bulge(u),'pearl',f*.92,4)
    # A bright point travels on the loaded crest; the lip breaks off behind it.
    centre=int(np.argmax(height))
    if z>.1:
        a=lip[centre]
        b=lip[min(centre+3,len(lip)-1)]
        m.flare(a,54*z*f,atan2(*(b-a)[::-1]),'pearl')
        band(m,lip[max(0,centre-9):centre+4],7*z,'pearl',f,1,'Razor')
    band(m,foot,38*z,'glass',f*.71,3,'Comb')
    band(m,foot,6*z,'pearl',f,3,'Razor')
    for j in [5,14,19,31,37,48]:
        a=foot[j]
        b=lip[j]
        h=height[j]
        k=curve(a,a+V(114,-15)*h,b+V(-97,24)*h,b+V(68,-34)*h,u[::3])
        band(m,k,58*h,'glass',f*.96,j,'Foam')
        if j!=19:band(m,k,7*h,'pearl',f,j,'Razor')
        wake=bend(a-X*38*h,a+Y*29*h,a+V(139,9)*h,u[::3])
        band(m,wake,43*h,'glass',f,j,'Foam')
    m.flare(foot[np.argmax(load)],72*f,0,'glass')

def fall(t):
    return key(t,(0,-312),(2,-234),(4,37),(6,111),(9,119))
def verdict(m,t):
    # A giant descending pressure blade. After the stop the wake overtakes
    # the foot on both sides and throws a skirt of chips back up.
    u=sample(31)
    d=rot(1.15)
    e=side(d)
    p=d*fall(t)
    z=phase(t,-1,4)
    f=1-phase(t,5,13)
    tail=d*(-390+488*phase(t,5,13))
    k=along(tail,p,u)
    b=k+e*(bulge(u)*71*z*f)[:,None]
    m.film('Plume',b,k,'ink',bulge(u)*f,seed=1)
    band(m,k,72*z,'glass',f,5,'Comb')
    band(m,k,13*z,'pearl',f,4,'Razor')
    band(m,b,98*z,'glass',f,2,'Foam')
    m.flare(p,109*f,1.15,'pearl')
    if t>=4:
        for j in range(5):
            v=1 if j%2 else -1
            h=phase(t,3+.49*j,8+.49*j)
            r=V(196*v,-75-j*26)*h
            q=V(19,48+73*phase(t,5,12))
            k=curve(q,q+V(144*v,-50)*h,q+1.3*r+X*35,q+r+X*(j-2)*49*h,u)
            band(m,k,101*h,'ink',f,j)
            band(m,k,86*h,'glass',f,j,'Foam')
            band(m,k,9*h,'pearl',f*.83,j,'Comb')

def cannon(m,t):
    p=tip('Howitzer',3)
    age=t-3
    if age<0:
        m.flare(tip('Howitzer',t),27,0,'brass')
        return
    if age>=14:return
    u=sample(21)
    f=1-phase(age,1,10)
    z=phase(age,-1,3)
    for i in range(6):
        s=(-1)**i
        v=rot(s*(.33+.28*i))
        start=p+v*age*5
        end=p+v*(69+26*cos(21*i))*z+V(8,-2)*age
        k=curve(start,start+X*61*z,end+X*24*z,end,u)
        band(m,k,92*z,'soot',1-phase(age,2,14),i,'Smoke')
        band(m,k,54*z,'brass',f,i,'Foam')
    beam(m,p,p+X*(76+146*z),65*(1-phase(age,0,5)),'fire',1,'Comb')
    m.flare(p,117*f,0,'fire')

def slug(t):return tip('Howitzer',3)+X*(68*t+16)
def sabot(m,t):
    u=sample(21)
    p=slug(t)
    g=1-phase(t,14,17)
    for i in range(3):
        v=np.minimum(u*5,t+.1)
        k=p-X*(68*v[:,None])+Y*((.7+i)*v*np.sin(1.37*v+i*1.7-t)*4)[:,None]
        band(m,k,34+12*i,'soot',g*.89,i,'Smoke')
        band(m,k,15+8*i,'brass',g*.82,i,'Foam')
    length=min(255,68*(t+.5))
    beam(m,p-X*length,p,33,'brass',g,'Comb')
    for s in (1,-1):
        k=bend(p+X*6,p-X*7+Y*28*s,p-X*134+Y*34*s,u)
        band(m,k,21,'brass',g,s,'Foam')
        band(m,k,4,'fire',g,s,'Razor')
    beam(m,p-X*length*.76,p,4,'light',g,'Razor')
    if hasattr(m,'piece'):m.piece('Round',p,0,47,15,.92,.5)
    else:beam(m,p-X*45,p,15,'brass')
    m.flare(p-X*15,51*g,0,'fire')

def prayer(m,t):
    p=tip('Prayer',t)
    s=sample(19)
    g=1-phase(t,7,15)
    q=np.array([tip('Prayer',r) for r in np.linspace(max(0,t-3),t,len(s))])
    band(m,q,23,'amber',g)
    m.flare(p,61*g,0,'light')
    for j in range(3):
        z=phase(t,j,j+5)
        k=bend(p,p-V(46,16)*z,p+V(51+j*24,-109-23*j)*z,s)
        band(m,k,14*z,'light',g*.77,j,'Comb')

# The side lances angle in first. The third ray swells at its foot, splits
# the air and drains up its axis. Foot coordinates are in world gravity.
strikes=(5,9,13)
def shaft(i,t):
    d=rot([1.31,1.09,1.39][i])
    p=V([-22,38,6][i],29)
    return p-d*558,p-d*(525*(1-phase(t,-3,0)))
def sun(m,t):
    u=sample(27)
    for i,when in enumerate(strikes):
        h=t-when
        if not -3<=h<12:continue
        a,b=shaft(i,h)
        w=[35,47,122][i]
        f=1-phase(h,1,5 if i<2 else 8)
        z=phase(h,-3,1)
        d=norm(b-a)
        e=side(d)
        tail=along(a,b,.94*phase(h,1,8))
        k=along(tail,b,u)
        swelling=.53+.59*u**1.9+.19*np.sin(15*u-1.24*t)
        m.flow('Plume',k,w*swelling*bulge(u,.23),'amber',f,2*i)
        band(m,k,w*.33,'light',f,i,'Comb')
        band(m,k,11 if i==2 else 6,'light',f,i,'Razor')
        for j in (1,-1):
            peel=k+e*(j*w*(.11+.20*z)*(.52+.38*u+.24*np.sin(9*u-h+j)))[:,None]
            band(m,peel,w*.91,'amber',f*.84,i+j,'Foam')
            if j<0:band(m,peel,5,'light',f*.65,j,'Razor')
        m.flare(b,w*f*1.63,1.5,'light')
        if h>=0:
            g=1-phase(h,2,12)
            for j in range(6 if i==2 else 3):
                v=rot(-.28-2.43*((j*3+1)%7)/6.)
                r=(68+32*sin(j)**2)*phase(h,-1,7)*(1.81 if i==2 else 1)
                end=b+v*r+Y*1.48*h*h
                q=bend(b,b+v*r*.86-Y*25,end,u)
                band(m,q,w*.63,'amber',g,j,'Foam')
                beam(m,end-v*r*.49,end,8*g,'light',g,'Razor')

# The lion tucks its paws, overshoots the attack height, then braces and
# rebounds. Claws and mane rotate on independent shoulder and neck joints.
def lion(t,idle=False):
    if idle:return V(0,1.8*sin(t*pi/16)),.065*cos(t*pi/16),.27*sin(t*pi/16)+.81
    p=V(key(t,(0,-154),(7,-182),(13,-119),(18,-55),(22,-48),(27,-92),(35,-154)),
        key(t,(0,-42),(7,-21),(13,-152),(14,-150),(18,-29),(20,-23),(25,-74),(35,-42)))
    a=key(t,(0,.09),(7,.29),(11,-.61),(14,.16),(17,.9),(20,.36),(23,.09),(31,-.16),(35,.09))
    h=key(t,(0,.79),(8,1.56),(13,-.62),(15,-.57),(18,.51),(19,.54),(23,1.29),(35,.79))
    return p*V(.41,.42),a,h

def paw(t):
    p,a,h=lion(t)
    return p+Y*2+rot(h)*19

def pounce(m,t,idle):
    p,a,h=lion(t,idle)
    u=sample(22)
    if not idle:
        if 7<t<24:
            k=np.array([lion(x)[0] for x in np.linspace(max(7,t-6),min(t,19),len(u))])
            f=1-phase(t,17,24)
            band(m,k,19,'jade',f*.54)
            band(m,k,13,'leaf',f*.56,7,'Foam')
        if 13<t<23:
            k=np.array([paw(x) for x in np.linspace(max(12,t-6),min(19,t),len(u))])
            # A single claw stroke; a few flecks only detach on actual contact.
            band(m,k,8,'jade',1-phase(t,18,23),0,'Comb')
            band(m,k,2.6,'china',1-phase(t,18,22),0,'Razor')
    if hasattr(m,'piece'):
        m.piece('Foreleg',p+V(1,.5),h-.51+.17*cos(t*.41),20,8,.16,.5,(139,158,168))
        m.piece('Haunch',p,a,32,14,.91,.43)
        m.piece('Mane',p+rot(a)*2-Y*3,.49*a-.07,29,21,.43,.6)
        m.piece('Foreleg',p+Y*2,h,22,8,.15,.5,layer='Paw')
    else:
        beam(m,p-rot(a)*27,p+rot(a)*5,15,'jade')
        beam(m,p-rot(a)*6-Y*4,p+rot(a)*17-Y*5,17,'china')
        beam(m,p,p+rot(h)*19,7,'leaf')
    m.flare(p+rot(a*.5)*10-Y*7,5,0,'china')

def moray(t,idle=False):
    if idle:return V(0,2*sin(t*pi/16)),.12*cos(t*pi/16)
    # Duck under the target and lash back over it. Two discharge points
    # at different heights. The tail continues down during the recoil.
    return V(.53,.51)*V(key(t,(0,-132),(7,-181),(12,-88),(16,-110),(23,-72),(29,-168),(37,-113),(42,-132)),
             key(t,(0,5),(8,78),(14,61),(19,-43),(23,-98),(30,-138),(38,-87),(42,5))),\
           key(t,(0,-.13),(7,-.42),(12,-.51),(17,-.96),(23,.83),(27,.9),(37,.47),(42,-.13))

def spine(t,idle=False):
    p,a=moray(t,idle)
    q=p-rot(a)*3.1
    k=[q]
    for r in range(1,33):
        u=r/32
        wave=(.43 if idle else .69)*sin(t*tau/(32 if idle else 21.5)-u*7.5)
        b=a*(1-u)+wave+.45*sin(pi*u)
        k.append(k[-1]-rot(b)*1.19)
    return np.array(k[::-1])

def arcpath(a,b,t,j):
    d=norm(b-a)
    u=sample(17)
    # Hold the coarse channels, refresh the short corona every other frame.
    v=bulge(u)*(4*np.sin(8*u+j+t*.24)+2.7*np.sin(41*u-j+t//2*4)+1*np.sin(23*u+t))
    return along(a,b,u)+side(d)*v[:,None]

def bolt(m,a,b,t,f,j,width):
    k=arcpath(a,b,t,j)
    band(m,k,width,'arc',f,j,'Comb')
    band(m,k,width*.23,'spark',f,j,'Razor')

def charge(m,t,idle):
    p,a=moray(t,idle)
    k=spine(t,idle)
    q=p+rot(a)*10
    u=sample(len(k))
    if not idle:
        for j,when in enumerate((11,25)):
            h=t-when
            if not -7<=h<8:continue
            f=1-phase(h,1,5)
            gain=phase(h,-5,0)
            band(m,k,3.2*gain,'spark',f*.6,4,'Comb')
            if h>=0:
                d=norm(O-q)
                end=d*(10+8*phase(h,0,2))
                band(m,bend(q,O,end,u),13*f,'night',f,j)
                bolt(m,q,end,h,f,j,9*f)
            m.flare(q,19*gain*f,a,'arc')
    band(m,k,10,'night',.69)
    if hasattr(m,'piece'):
        m.skin(k)
        m.piece('Moray',p,a,34,12,.64,.55)
    else:
        m.flow('Body',k,1.5+5*u,'arc',1)
        beam(m,p-rot(a)*12,q,10,'spark')
    m.flare(q-rot(a)*3-side(rot(a))*2,5,a,'spark')

projects=dict(Drawtide=(21,lambda m,t:blade(m,t,'Drawtide')),Rift=(18,rift),
    Moonfall=(21,lambda m,t:blade(m,t,'Moonfall')),Verdict=(14,verdict),
    Howitzer=(18,cannon),Warhead=(18,sabot),Helios=(25,sun),Prayer=(16,prayer),
    Pounce=(36,lambda m,t:pounce(m,t,False)),Crouch=(32,lambda m,t:pounce(m,t,True)),
    Disrupt=(43,lambda m,t:charge(m,t,False)),Glide=(32,lambda m,t:charge(m,t,True)))

def contacts(n,t):
    if n in ('Drawtide','Moonfall'):
        if (5<=t<=10 if n=='Drawtide' else 8<=t<=12):
            for a in np.linspace(t-1,t,6):
                p=tip(n,a)
                yield p*.16,p,22
    if n=='Rift':
        if t<=5:yield split(streak(max(0,t-1)))-X*8,split(streak(t)),33
        if 6<=t<=13:
            # The second, wider wash opens in the same direction as the
            # fast incision. Nobody outside the ridge can be hit by mist.
            x0=134+813*phase(t,10,18)
            x1=218+908*phase(t,4,13)
            for x in np.linspace(x0,x1,max(2,int((x1-x0)/38))):
                p=split(x)
                yield p+Y*10,p+V(52,-73)*phase(t,5,10),45
    if n=='Verdict' and 2<=t<=8:
        d=rot(1.15)
        if t<6:yield d*fall(t-1),d*fall(t),61
        else:
            for sign in [-1,1]:
                yield V(0,39),V(sign*177*phase(t,4,9),-37),64
    if n=='Warhead' and t<=15:yield slug(t-1) if t else tip('Howitzer',3),slug(t),21
    if n=='Helios':
        for i,k in enumerate(strikes):
            if t==k:yield *shaft(i,0),[36,48,85][i]
    if n=='Pounce':
        if 15<=t<=19:yield paw(t-1),paw(t),14
    if n=='Disrupt' and t in (11,12,25,26):
        p,a=moray(t)
        q=p+rot(a)*10
        yield q,-norm(q)*15,11

def export():
    def vec(p):return f'new({p[0]:.4f}f,{p[1]:.4f}f)'
    dest=Path(__file__).resolve().parents[2]/'Aftertides/Items/Armory/FlareTracks.g.cs'
    text=['// Generated from Tools/Flare/acts.py. Local pixels, one sample per logic tick.',
          'using Microsoft.Xna.Framework;','','namespace Aftertides;','']
    waves=('Rift','Verdict','Warhead','Helios')
    for kind,names in [('WakeTrace',['Drawtide','Moonfall','Rift','Verdict','Howitzer','Warhead','Prayer','Helios']),('WakeFriend',['Pounce','Disrupt'])]:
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
                    text.append('        '+vec((lion if n=='Pounce' else moray)(t)[0])+',')
            if n not in waves:text+=['    };']
            text.append(f'    static readonly JetBar[][] {n}Path = {{')
            for t in range(duration):
                row=', '.join(f'new({vec(a)}, {vec(b)}, {w:.2f}f)' for a,b,w in contacts(n,t))
                text.append('        new JetBar[] { '+row+' },' if row else '        System.Array.Empty<JetBar>(),')
            text.append('    };')
        text+=['}','']
    dest.write_text('\n'.join(text))
