"""Side-view movement in game pixels. Local +x is the live attack direction.
A longitudinal mesh for each travelling mass, with separately timed planes."""
from math import pi,sin,cos
from functools import partial
import numpy as np
from Stage import V,Page,phase,key,rot,side
from flock import Rig

class Frame:
    def __init__(self,mode,t):
        self.pages={}
        self.bare=mode=='bare'
        self.full=mode=='full'
        self.t=t

    def page(self,label,mat='Flat',blend=1):
        return self.pages.setdefault((label,mat,blend),Page())

    @staticmethod
    def depth(label):
        return {'Train':-1,'Talons':-1,'Crown':2,'Underlight':-2,'Pressure':-1,
                'Face':1,'Cut':2,'Edge':3,'Facet':4,'Hot':5,'Flash':6}.get(label,0)

    def section(self,name,origin,angle,x,y,radius,colors,alpha,material='Flat',blend=1,uv=None):
        d=rot(angle)
        if self.bare:
            colors=[colors[len(colors)//2]]*2
            material='Flat'
        u=np.linspace(0,1,len(x))[:,None]
        v=np.linspace(-1,1,len(colors))[None,:]
        y=np.asarray(y)[...,None]+np.asarray(radius)[...,None]*v
        pos=origin+np.asarray(x)[:,None,None]*d+y[...,None]*side(d)
        # Only emit the visible interval of each glint, including one
        # transparent row either side for clean interpolation.
        opacity=np.broadcast_to(np.asarray(alpha),(len(x),))
        active=np.flatnonzero(opacity>.001)
        if not active.size:return
        part=slice(max(0,int(active[0])-1),int(active[-1])+2)
        u=u if uv is None else uv
        self.page(name,material,blend).grid(*pos[part].transpose(2,0,1),u[part],1-v*v*.68,
                np.asarray(colors),opacity[part,None])

O=V(0,0)
def water(m,t):
    # The first active cross section is 44 px deep at t5. The leading edge
    # goes through the mark on t6 and tops out 148 px above it on t11.
    end=key(t,(3,0),(4,19),(5,44),(6,75),(7,110),(8,145),(9,175),
             (10,197),(11,205),(14,216),(20,236),(23,243))
    if t<6:
        r=key(t,(0,16),(3,44),(4,39),(6,0))
        m.section('Compression',V(0,53),0,np.array([-r,-r*.4,0,r*.5,r]),0,
                  np.array([0,3,4,3,0]),[(14,69,127),(88,219,255),(37,148,228)],.84)
    if t<4 or t>=21:return
    # Release the root first. The last portion continues up independently.
    start=key(t,(0,0),(12,0),(14,28),(16,123),(21,243))
    size=key(t,(4,9),(6,28),(8,34),(12,30),(15,25),(19,14),(22,0))
    u=np.linspace(0,1,72)
    x=start+(end-start)*u
    y=1.2*np.sin(4.8*u+.52*t)+2.2*u-1.1
    width=size*np.interp(u,[0,.05,.21,.42,.65,.82,.94,1],[.68,.92,1,.90,.81,.78,.69,.53])
    width*=1-phase(u,.81,1)*(.89-.41*phase(t,6,10))
    alpha=(1-phase(t,12,20))*phase(t,3,5)
    origin=V(0,57)
    if m.bare:
        m.section('Body',origin,-pi/2,x,y,width,[(48,183,246)],alpha)
        return
    jet(m,t,origin,x,y,width,alpha)

def idle(m,t):
    a=2*pi*t/24
    q=Rig(m,"Court",36.2,"rose",V(0,.85*cos(a*2)),.053*sin(a*2))
    q.part()
    q.part("Train",.12*sin(a-.3),1,1+.1*sin(a),ink="rosebud")
    q.part("Talons",.12*cos(a*2),ink="gilt")
    q.part("Crown",.12*sin(a*2-1))

def beak(m,t):
    # The body coils, leads with its head, then the crest and short tail settle.
    def pose(age):
        return key(age,(-5,0),(-1,-.61),(1,1),(2,.96),(5,-.31),(10,0))
    p=pose(t-5)+1.14*pose(t-21)
    delay=pose(t-7)+pose(t-23)
    tilt=.22*p-.08*delay
    q=Rig(m,'Court',36.2,'rose',V(4.5*p,.68*sin(t*.29)+1.35*p),tilt,1+.065*p,1-.07*p)
    q.part()
    q.part('Train',.27*delay-.16*p+.08*sin(t*.35),1+.10*p,1-.25*p,ink='rosebud')
    q.part('Talons',-.47*p+.12*delay,1,1-.28*p,ink='gilt')
    q.part('Crown',.32*delay-.22*p)

def strike(m,t,heavy):
    # Local x=100 is the *current* gameplay tip, never the end of a canned trail.
    s=1.39 if heavy else 1
    begin=key(t,(0,0),(2,2),(4,22),(7,67),(10,81),(14,92))
    end=100
    radius=s*key(t,(0,6.1),(1,9.6),(2,8.5),(5,5.7),(8,2.7),(14,.8))
    a=key(t,(0,.93),(2,1),(5,.84),(8,.46),(14,.11))
    u=np.linspace(0,1,29)
    x=begin+(end-begin)*u
    w=radius*np.interp(u,[0,.22,.56,.72,.89,1],[0,.43,.80,1,.46,0])
    y=np.zeros_like(x)
    if m.bare:
        m.section('Body',O,0,x,y,w,[(255,60,65)],a)
        return
    dart(m,t,O,x,y,w,a,heavy)

def last(m,t,heavy):
    u=np.linspace(0,1,9)
    m.section('Cut',O,0,87+u*13,0,(1.2-t*.24)*np.sin(u*pi),[(255,66,40)],.47*(1-t/4))

def command(m,t):
    u=np.linspace(0,1,21)
    x=-(1-u)*(40+8*phase(t,0,4))+3
    w=8.5*np.interp(u,[0,.35,.79,1],[0,.55,1,0])
    if m.bare:m.section('Body',O,0,x,0,w,[(255,91,29)],1)
    else:dart(m,t,O,x,np.zeros_like(x),w,1,True)

def staff(m,t):
    u=np.linspace(0,1,15)
    k=key(t,(0,.3),(3,.87),(4,.68),(5,1),(8,.13))
    m.section('Focus',O,0,(u-.61)*(13+9*k),0,np.sin(u*pi)*3.2*k,
              [(31,117,250),(198,247,255),(72,191,251)],k)
    if not m.bare:focus(m,t,k)

def hit(m,t,blue):
    if m.bare:
        r=key(t,(0,12),(1,19),(3,8),(5,0))
        if r>0:m.section('Contact',O,0,np.linspace(-r,r,5),0,np.array([0,.76,1,.76,0])*r,[(255,255,238)],1)
        return
    impact(m,t,blue)

projects={
 'Impact':{'Spring':(30,water),'Wellcast':(9,staff),'SplashHit':(13,partial(hit,blue=True))},
 'Crest':{'Strut':(24,idle),'Rosebird':(43,beak),'Eyelet':(11,partial(strike,heavy=False)),
          'Pennon':(15,partial(strike,heavy=True)),'Heartpin':(25,command),
          'Bendback':(4,partial(last,heavy=False)),'Furl':(4,partial(last,heavy=True)),
          'Rouge':(10,partial(hit,blue=False))}
}

# Surface lighting. A band of vertices travels over the mass while the
# geometry erodes independently. No UV in these layers samples a picture.
def stops(spec):
    return np.array([tuple(bytes.fromhex(color)) for color in spec.split()])

def pulse(m,name,p,angle,length,hue,amplitude,alpha=1):
    # A short tapered glint with a hot centre and dark shoulders.
    u=np.linspace(-1,1,19)
    width=amplitude*(1-np.abs(u))**1.6
    alpha=alpha*(1-u*u)
    m.section(name,p,angle,u*length*.5,0,width,hue,alpha,
              blend=2 if name in ('Flash','Hot') else 1)

def light(m,p,angle,length,width,color,power):
    if not m.full or power<.01 or min(width,length)<.65:return
    u=np.linspace(-1,1,15)[:,None]
    v=np.linspace(-1,1,13)[None,:]
    q=(u*u+v*v)
    a=np.maximum(0,1-q)**3*power
    d=rot(angle)
    pts=p+(u*length)[...,None]*d+(v*width)[...,None]*side(d)
    m.page('Underlight','Flat',2).grid(*pts.transpose(2,0,1),u,v,color,a)

def jet(m,t,o,x,y,w,a):
    angle=-.5*pi
    n=len(x)
    u=np.linspace(0,1,n)
    # Each slice spans the thickness of the jet. Dark lower edges refract
    # background light, the sunward side catches a much narrower white glint.
    axis=rot(angle)
    f=2*pi*(u*1.05-t*.106)
    q=2*pi*(u*2.4-t*.232)
    v=np.linspace(-1,1,29)[None,:]
    fold=np.sin(q[:,None]+v*2.4)+.54*np.cos(f[:,None]*4.2+v*4.7)
    taper=phase(t,10,18)
    fracture=.63*np.sin(q*2.11+.9)+.37*np.sin(q*3.17+1.4)
    l=w*(.91+.085*np.sin(f+.85)+.054*fracture)
    r=w*(.90+.064*np.cos(q)+.085*np.sin(f-.4)-.05*fracture)
    mid=y+(r-l)*.5
    span=(l+r)*.5
    shear=(.17*np.sin(f*1.55+t*.31)+.035*fracture)
    # Depth-dependent delay at the head, not a rounded projectile cap.
    along=x[:,None]-(6+14*phase(t,5,10))*(v*.84+v*v*.47)*u[:,None]**2
    along+=((3.1+5*taper)*np.sin(v*6+u[:,None]*3-t*.69)+2.7*np.cos(v*17+t*.53))*u[:,None]**3
    along+=v*(9*taper+3)*np.sin(f[:,None]+t*.11)
    across=mid[:,None]+span[:,None]*(v+(.096*fold+shear[:,None]*.36)*(1-v*v))
    p=o+along[...,None]*axis+across[...,None]*side(axis)
    alpha=a*phase(u[:,None],-.05,.12)*(1-phase(u[:,None],.89,1.001))*(1-phase(abs(v),.78,1.02))
    # Chips in the leading plane reveal the background before the
    # trailing columns vanish. Do not cut them on one horizontal line.
    crown=.05*np.sin(v*6.4-t*.59)+.028*np.cos(v*13.2-t*.89)+.031*fold
    alpha*=1-phase(u[:,None]+crown*phase(t,6,10),.84,1.03)
    fatigue=(.45*np.sin(19*u[:,None]+6*v+1.3*t)+.16*np.sin(37*u[:,None]-16*v-2.4*t))
    alpha*=1-taper*phase(.43*fold+v*.22+fatigue,-.59,.44)
    tint=stops('052752 035c99 1ebede 0c87b5 05488b 075495 157fc4 25cddd 88f8fc 3de2f4 1aa9d2 0664af 095299 0794b8 52edff 0d689d 082b5a')
    ink=np.array([np.interp(v.ravel(),np.linspace(-1,1,len(tint)),channel) for channel in tint.T]).T[None,:,:]
    # Advection in material coordinates. Moving, broken light planes are
    # strongest at changes of density, not uniformly across the stream.
    d=u[:,None]
    a1=12.7*v+3.7*fold+1.35*np.sin(21*d-2.4*t+v*9)
    a2=7.5*v-10.2*d+1.4*t+.47*np.sin(12*v-f[:,None])
    caustic=.46*np.sin(a1)+.28*np.sin(a2)+.17*np.cos(3.21*a2+.72*a1)
    cap=phase(caustic,.14,.74)*(.6+.4*np.cos(v*4.21+d*8.6-t*.36))
    # A high-pressure plane races up the centre. It fractures into
    # shorter facets at the head and leaves a thin translucent film.
    wave=d-.132*(t-5)+.061*fold-.14*v
    pane=phase(caustic+.36*np.sin(18*d-1.75*t+6*v),.16,.74)
    surge=(1-phase(abs(wave),.12,.50))*phase(t,4,7)
    inner=.71+.19*caustic+.26*cap+.24*surge
    # Changes of pressure turn a broad transparent face into short
    # blue-green windows. The front runs up ahead of the slower column.
    glancing=.5+.5*np.sin(8*v+3*fold+19*d-1.58*t)
    frontLight=phase(d+.045*fold,.56,.91)*phase(t,5,8)
    ink=ink*.44+np.array([6,118,173])*.56
    ink=ink+np.array([21,36,41])*glancing[...,None]
    ink+=np.array([60,76,61])*frontLight[...,None]
    ink=ink+np.array([54,107,93])*((.55+.72*surge)*pane*(1-v*v))[...,None]
    # Narrow, intermittent caustic ridges on the working face; die out
    # as soon as the leading sheet thins. No particles outside the jet.
    crease=(1-phase(abs(caustic+.21*np.sin(33*d-3.1*t+v*4)-.44),.025,.21))
    ink+=np.array([106,116,106])*(crease*glancing*phase(t,4,7)*(1-taper))[...,None]
    ink=ink*inner[...,None]+np.array([36,112,105])*cap[...,None]
    m.page('Body','Depth').grid(*p.transpose(2,0,1),u[:,None]+.081*fold+.11*v,
                        .67+.3*fold,ink,alpha*.89)
    # Waves of compression zip independently toward the tip. Each occupies
    # only part of the face and breaks cleanly before the next one.
    for j,(rate,off,bias,scale) in enumerate(((.106,.33,-.56,.19),(.146,.13,.31,.28),(.178,.74,-.08,.18),(.096,.81,.68,.13))):
        z=((t*rate+off)%1.52)-.26
        d=(u-z)/(.31 if j!=1 else .46)
        power=np.maximum(0.,1-np.abs(d))**.9
        if power.max()<.06:continue
        lean=.17*np.sin(q*.55+j*3)+.09*np.cos(q*1.27+j)
        offset=mid+span*(bias+lean-.16*d)
        sheen=scale*.99*span*power*(1+.19*np.sin(3*f-j))
        ramp=stops('0a88c0 4aecfc c6fffc 74fafa 1699c5') if j!=1 else stops('075893 10a9da 79eff6 1fc1d6 0f6099')
        m.section('Face',o,angle,x,offset,sheen,ramp,a*.50*power*(1-taper*.8),
                  'Depth',uv=u[:,None]+.09*np.cos(d[:,None]*4.5))
    # Needle core breaks through, followed a beat later by its slower face.
    beam=a*(1-phase(t,9,13))
    hot=beam*(.68+.27*np.sin(f+1.05))*phase(u,0,.19)*(1-phase(u,.88,.98))
    thrust=key(t,(4,0),(6,10),(8,15),(11,9),(15,0))
    front=x+thrust*(u**2)
    core=mid-.08*span+.058*span*np.sin(f*2.4)
    m.section('Cut',o,angle,front,core,(w*.146+1.4)*(.75+.19*np.cos(f*4))*(1-u**4)*phase(u,0,.24),
              stops('0c9ec9 3cdfee a0ffff eaffff b6feff 44ebff 0d7fd0'),hot)
    # Paired pressure boundaries: irregular short polished cuts at the
    # density front, held apart by negative space. No winding curves.
    for i in range(14):
        age=t-(i%7)
        s=((age*(.106+.012*(i%3))+.371*i)%1.23)-.10
        z=(u-s)/(.097+.068*(.5+.5*sin(i*1.07)))
        mask=np.maximum(0,1-np.abs(z))
        if mask.max()<.08:continue
        bias=sin(i*14.21+1)*.89
        movement=.063*np.sin(13*u+.8*i-1.11*t)
        pos=mid+span*(bias+z*(.07+.047*cos(17*i))+movement)
        env=a*phase(u,0,.15)*(1-taper*.76)
        hue=stops('0499c9 8deef9 f3ffff 49e5fe 19709e') if i%3 else stops('0a4e98 0c89b3 24d7eb 0a4e98')
        m.section('Facet',o,angle,x,pos,mask*(2.35+i%4*1.13)*(.67+fracture*.2),hue,env*mask*.92)
    # Short highlights at actual plane breaks. No long filaments, rotating
    # objects, radial splatter or light rings.
    for j in range(3):
        z=(.13+t*(.121+.011*j)+j*.37)%1.33
        sideSign=(-1,1,-1)[j]
        layer=np.maximum(0,1-np.abs(u-z)/.185)
        offset=mid+span*sideSign*(.81+.058*np.sin(q+j))
        m.section('Edge',o,angle,x,offset,layer*(1.32+1.61*layer),
                   stops('35d7f2 e2fffe 70f6ff'),a*layer)
    c=o+axis*(front[int(n*.62)])
    light(m,c,angle,(x[-1]-x[0])*.66,59,(8,148,222),.23*a)
    light(m,o+axis*front[-8],angle,25,15,(64,217,255),.3*beam)
    # Accelerated flow stays axial as material separates on release.
    for j in range(2):
        age=t-(6+j*3)
        if not 0<age<10:continue
        sgn=(-1,1)[j]
        z=22+age*18+5*j
        h=(1-phase(age,4,10))*a
        origin=o+axis*z+side(axis)*sgn*(23+j*3-1.1*age)
        pulse(m,'Edge',origin,angle,14+4*j,stops('05699f 91faff 0788bd'),1.2,h*.62)

def focus(m,t,k):
    light(m,O,0,31,19,(31,181,240),.38*k)
    u=np.linspace(0,1,11)
    span=key(t,(0,3),(3,14),(5,34),(8,0))
    m.section('Cut',O,0,(u-.31)*span,0,np.sin(pi*u)*k*1.76,stops('0db3e8 daffff 4ee3ff'),k)

def dart(m,t,o,x,y,w,a,heavy):
    u=np.linspace(0,1,len(x))
    # A single glowing edge running out of a dark red body. The second
    # stroke is heavier and keeps its gold edge two ticks longer.
    v=np.linspace(-1,1,13)[None,:]
    f=13*u[:,None]-t*2.17
    bend=np.sin(1.1*f+v*3.9)+.37*np.sin(f*2.45-v*6.9)
    profile=1+.065*bend
    edge=y[:,None]+(w[:,None]*v)*profile
    rank=1-phase(t,2,9) if len(x)==29 else .85
    shape=phase(u,0,.19)[:,None]*(1-phase(abs(v),.78,1.01))
    mask=a*shape*(.9+.1*bend)
    prism=stops('590922 931123 e82616 ff761a ffc243 fff8b5 fff8c0 ffa02d ff4f0e df1320 940920 600419 3b0b21')
    if not heavy:prism=stops('490922 920619 d92a26 fb5735 ff9921 fff09d fff9c7 f1582b dd1a1a bb0a26 700922 620c26 570514')
    m.page('Body','Tempering').grid(x[:,None],edge,u[:,None]-.085*bend,1-abs(v)*.5,prism[None,:,:]*(.83+.16*bend[...,None]),mask)
    glint=np.maximum(0,1-np.abs(u-.60-.09*sin(1.63*t))/.43)
    m.section('Cut',o,0,x,y-.095*w,w*(.10+.058*glint),stops('ffc450 fffce1 fffde2 ffd967'),a*(.76+.24*glint))
    for i in (-1,1):
        t0=(t*(.22+i*.03)+.59+i*.17)%1.56-.08
        k=np.maximum(0,1-np.abs(u-t0)/.27)
        m.section('Facet',o,0,x,y+w*i*(.70+.12*np.sin(7*u+t)),
                  np.minimum(w*.26,1.5)*k,stops('cb3026 ffdb6a f45618'),k*.86*a)
    # Fleeting brighter cuts confined to the width of the jab.
    for i in range(6):
        z=((t*(.19+.033*i)+.38*i)%1.4)-.17
        area=np.maximum(0,1-np.abs(u-z)/.21)
        shift=(.33+.1*(i%3))*(-1 if i%2 else 1)-.23*(u-.5)
        m.section('Facet',o,0,x,y+w*shift,.19*w*area,
                  stops('f9480a ffe183 f4821b') if i%2 else stops('811013 f42e0c b0110c'),area*a*.84)
    d=x[-1]-x[0]
    light(m,o+V(x[0]+.67*d,0),0,.59*d,np.max(w)*1.97,(244,27,8),.36*a)
    light(m,o+V(x[0]+.8*d,-1),0,.31*d,10,(255,153,32),.45*a*rank)

def impact(m,t,blue):
    # Arrival should read as a single hard stop, then an afterimage moving
    # in the direction of force. Only called from the logged NPC contact.
    shade=(28,183,255) if blue else (255,54,16)
    narrow=stops('12b1db 65edfe ffffff dfffff 16b6ed') if blue else stops('ed2415 ffa632 fff8da ffe388 f6461b')
    k=key(t,(0,.84),(1,1),(2,.77),(4,.23),(8,0))
    r=(21 if blue else 16)*k
    a=key(t,(0,1),(2,.98),(4,.4),(7,0))
    light(m,O,0,r*2.9,r*2.2,shade,.79*k)
    light(m,O,0,r*1.86,r*1.52,(171,253,255) if blue else (255,173,45),.65*a)
    if t<7:
        # One wafer of compressed air, exposed only on impact. The body
        # moves through it, and the brightest point is gone by tick three.
        u=np.linspace(-1,1,22)
        size=(1.3 if blue else .91)*key(t,(0,16),(1,40),(3,34),(6,8))
        offset=k*(2*np.sin(3*u-.3*t)+2.9*u)
        bevel=k*(1-abs(u)**.52)*(4.9+.76*np.sin(18.3*u+.46*t))
        m.section('Flash',O,pi*.5+.38,size*u,offset,bevel,
                  stops('89847d fff8d6 fefafa 695e53'),a*(1-u*u),blend=2)
        for i in range(3 if blue else 2):
            d=(-1 if i%2 else 1)
            age=t-i*.43
            if not 0<=age<=5:continue
            amp=1-phase(age,1,5)
            z=V((.28+age*.50)*r*.55,(i*2.9+1.1)*d)
            pulse(m,'Hot',z,.083*d,(1.3+.39*i)*r,
                  stops('9e764d fff6ba ffffff fff7df b79265'),1.98*amp,amp)
    for i in range(2 if blue else 1):
        age=t-i*.67
        if age<0 or age>=7:continue
        # These are very short shear marks on the outgoing side, not rays.
        h=(1-phase(age,0,7))
        u=np.linspace(0,1,11)
        advance=(6+i*3)+(20+6*i)*phase(age,0,8)
        length=key(age,(0,6),(2,23-i*3),(7,1))
        pos=V(advance,(-1 if i%2 else 1)*(5+i*3.4))
        m.section('Cut',pos,0,length*(u-.71),0,(1.77-i*.28)*h*np.sin(u*pi),narrow,h*.82)
