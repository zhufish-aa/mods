"""Three distinct, straight shooting weapons. Pixel units in a moving local
basis. Emit meshes, not images. The game owns trajectory, impact and lifetime.
Each routine runs at design rate (60 Hz). +X is always the bore direction."""
from math import cos, sin, exp, pi, atan2, sqrt
import numpy as np
from Stage import Page

def ramp(s):
    return np.array([list(bytes.fromhex(c)) for c in s.split()],float)
pigments={key:ramp(val) for key,val in {
    'heat':'451523 b02912 f6680d ffb532 fffcca',
    'amber':'743120 c35318 f9982d ffdb69 fffff0',
    'iron':'191526 492635 894038 f49b44 fffebe',
    'azure':'0d2768 104896 0b93db 52dafd f4fffb',
    'vapour':'23416c 427bb6 78c9f1 b0f8ff ffffff',
    'slate':'13293d 265073 418eac 62edef ccfffc',
    'fire':'071c36 07424a 00876d 18df94 edffb1',
    'lime':'113641 0e766a 1eb287 73f99d ffffda',
    'gold':'6a2720 c75117 ffa823 ffe173 ffffee',
    'rust':'19192a 362d37 583e40 a16544 ffb760'
}.items()}
def unit(x):return min(1.,max(0.,x))
def fade(t,start,stop):return unit((stop-t)/(stop-start))
def tint(name,x):
    f=np.clip(x*4,0,4)
    i=f.astype(int).clip(0,3)
    a=pigments[name]
    return a[i]+(a[i+1]-a[i])*(f-i)[...,None]

class Plates:
    def __init__(self,mode,t):
        self.mode=mode
        self.t=t
        self.pages={}

    def layer(self,label,mat='Flat',blend=1):
        return self.pages.setdefault((label,mat if self.mode!='bare' else 'Flat',blend),Page())

    def shell(self,label,base,angle,length,width,profile,ink,alpha,*,bow=0,hard=.12,
              run=.12,rough=.07,heat=.85,tilt=0,seed=0,taper=.0,dark=0,dense=False):
        """A moving cross-section with separate upper/lower shear, not a card.
        Sampled outer skin is shared with the inside, so no bright seams."""
        if alpha<.014 or length<.55 or width<.4:return
        dx,dy=cos(angle),sin(angle)
        u=np.linspace(0,1,17 if dense else 10)[:,None]
        v=np.array([[-1,-.79,-.43,-.12,.18,.46,.8,1.]])
        age=self.t+seed
        ridge=1-v*v
        phase=u*14-age*.97
        heights=np.interp(u,np.linspace(0,1,len(profile)),profile)
        pressure=np.sin(phase+v*1.1)*.67+np.sin(phase*1.77+v*1.4+seed)*.33
        ripple=(1-u)*u*4
        y=(v*heights*(1+rough*(.19+u)*pressure)+bow*ripple+tilt*u)*width*.5
        # Translate the shear boundary through the mass faster than the skin.
        x=(u+(hard*v+.035*pressure)*ripple+ridge*taper*u**3)*length
        if self.mode=='bare':
            level=197 if 'Core' not in label else 248
            c=[level-26,level-8,level]
            a=alpha*np.clip((1.08-np.abs(v))*5,0,1)
        else:
            # Light is local to compressed material. A dark underside remains
            # visible in a blue sky as well as on a ship at night.
            film=.78*np.sin(phase*.69+v*3.12)+.22*np.sin(phase*1.64-v*3+seed)
            middle=1-np.abs(v+.11-.115*np.sin(phase*.67))
            shine=(.12+.84*np.maximum(middle,0)**.72+.13*film+.11*pressure-.15*v
                      +.1*np.sin(u*6.28)) * heat
            c=tint(ink,shine-dark)
            a=alpha*np.clip((1.07-np.abs(v))*6,0,1)*np.clip(1-.25*u+.125*film,.35,1.)
        x0,y0=base
        self.layer(label,'Temper').grid(x0+dx*x-dy*y,y0+dy*x+dx*y,
            u+v*run+.19+1.5*(self.t//9), np.maximum(.0,ridge),c,a)

    def chip(self,label,at,theta,length,w,ink,a,level=1):
        """Four-sided shard with a folded bright face and a dark heel."""
        if w<.3 or a<.012 or length<.42:return
        u=np.array([[0,.31,.51,1.0],[0,.19,.68,1.0],[0,.29,.58,1.0]])
        v=np.array([[0,-.33,-.49,0],[0,-.1,.01,0],[0,.39,.26,0]])
        x,y=length*(u-.5),w*v
        dx,dy=cos(theta),sin(theta)
        c=tint(ink,(u*.24+np.array([[.56],[.88],[.32]]))*level) if self.mode!='bare' else [215,235,245]
        self.layer(label).grid(at[0]+dx*x-dy*y,at[1]+dy*x+dx*y,u,v,c,a)

    def ember(self,key,src,vel,age,life,w,g,drag,col,a,spin=0):
        if not 0<=age<life:return
        vx,vy=vel
        factor=exp(-age*drag)
        s=(1-factor)/drag
        angle=atan2(vy*factor+g*age,vx*factor)+spin*age
        at=(src[0]+s*vx,src[1]+s*vy+g*age*age*.5)
        f=age/life
        size=(1-.46*f)*w
        self.chip(key,at,angle,size+sqrt(vx*vx+vy*vy)*factor*1.11,size,col,
            a*fade(f,.42,1),1-.45*f)

    def light(self,center,radius,ratio,c,alpha):
        if self.mode!='full' or alpha<.02 or radius<1:return
        x=np.linspace(-1,1,10)[None,:]
        y=np.linspace(-1,1,8)[:,None]
        falloff=np.maximum(1-x*x-y*y,0)**3
        self.layer('Air','Flat',2).grid(center[0]+x*radius,center[1]+y*ratio*radius,
            x,y,pigments[c][3],alpha*falloff)
        # A little concentrated bloom only at the pressure source.

def blackpowder(m,t):
    # The priming flash is cut off sharply at the metal socket.
    a=fade(t,1,7)
    L=13+25*(1-exp(-1.35*t))+t*1.1
    m.shell('Pressure',(max(0,t-2)*4,0),-.04,L,16*a**.55,[.32,.83,1,.65,.43,.01],
            'heat',a,bow=.14,hard=-.11,rough=.29,heat=1,dense=True)
    m.shell('Core',(0,0),0,L*.75,8,[.37,1,.6,.36,0],'amber',fade(t,1,4),heat=1.37,hard=.05)
    for sign in (1,-1):
        k=t-(sign>0)
        if k<0:continue
        m.ember('Splinter',(11,sign*2),(7.1+sign,2.4*sign),k,8+sign,2.7,.13,.112,'amber',1)
    m.ember('Splinter',(9,0),(4.4,-3.4),t-2,10,2.4,.23,.154,'heat',.87,.02)
    m.light((9,0),31,.68,'heat',.46*a)

def ember(m,t):
    # A chemical flare. Carbonising tail breaks into two short pieces.
    flicker=sin(t*.86)
    length=min(11+t*14.2,46+3*flicker+3*cos(t*.54))
    m.shell('Cinder',(-4,0),pi,length,8+1.2*flicker,[.54,1,.77,.45,.38,.03],'heat',
        .87,bow=.12,hard=.02,rough=.32,seed=2,dense=True)
    m.shell('Core',(4,0),pi,16+flicker*2,7.4,[0,1,.77,.37,.01],'amber',1.,heat=1.26,rough=.1)
    for i in range(max(0,t//4-1),t//4+1):
        z=t-4*i
        d=-1 if i%2 else 1
        m.ember('Splinter',(-9,d*2),(-10,1.4*d),z,7,2.36,.14,.07,'amber',.92)
    m.light((-4,0),23+2*flicker,.74,'heat',.31)

def chip(m,t):
    # The strike sends three hot flecks through, two split back.
    m.shell('Core',(-8,0),0,32+t*5,13,[0,.81,1,.47,0],'amber',fade(t,0,5),heat=1.17)
    m.light((0,0),33,.84,'amber',fade(t,0,6)*.53)
    for i,(x,y) in enumerate(((8.1,-3.1),(5.7,1.2),(3,6),(-2.5,-4),(-5,1.8))):
        m.ember('Splinter',(x*.48,y*.5),(x,y),t-i%3,11+i,3.1-i*.22,.19,.12,
                'amber' if i%2 else 'heat',1,.03 if i%2==0 else 0)

def gas(m,t):
    # Gas exits from two opposing ports and condenses behind the dart.
    a=fade(t,0,6)
    for s in (-1,1):
        u=t-(s>0)
        if u<0:continue
        x=1+1.7*u
        y=(1.2+u*.92)*s
        m.shell('Condensate',(x,y),s*(.37+.018*u),15+u*1.2,8+u*.44,[.34,1,.83,.5,.06],
            'vapour',.7*a,tilt=.18*s,rough=.14,hard=.15*s,heat=1.1,seed=s)
        m.ember('Splinter',(7,2*s),(6.1,3.8*s),u-1,7,2.2,.04,.083,'vapour',1)
    m.shell('Core',(1+max(0,t-2)*4,0),0,57+2*t,12,[.47,.82,1,.57,.37,0],
        'azure',fade(t,1,5),rough=.07,heat=1.18)
    m.light((11,0),39,.49,'vapour',a*.38)

def slipstream(m,t):
    # The physical bolt owns the point, so the slipstream stops at the vane.
    reach=min(18+24*t,111+5*sin(.58*t))
    m.shell('Underwing',(-21,.7),pi,reach,9.3,[.51,1,.69,.27,0],
        'azure',.78,hard=.014,rough=.08,tilt=-.18,heat=.99,dense=True)
    m.shell('Core',(-28,0),pi,reach*.84,3.6,[.82,.97,.5,.12,0],
        'vapour',.94,hard=.017,heat=1.19,rough=.09,seed=2)
    for s in (1,-1):
        u=(t+4*(s==1))%7
        x=-29-u*11.3
        if -x>reach+18: continue
        m.chip('Vane',(x,s*(2.7+u*.82)),pi-.047*s,17+u*1.25,2.3,'vapour',.94*fade(u,2,7))
    m.light((-24,0),33,.37,'azure',.31)

def pierce(m,t):
    # The point passes completely through the entry face in one tick. Keep
    # the fracture on that axis and let a handful of hot chips lift off.
    a=fade(t,1,6)
    m.shell('Pressure',(-13+t*4,0),-.02,44+33*(1-exp(-.78*t)),18*a**.66,
        [.08,.88,1,.44,.28,.04],'azure',a,heat=1.16,hard=.15,rough=.13,dense=True)
    m.shell('Core',(-8+t*7,0),0,31+53*(1-exp(-1.65*t)),8*a**.5,
        [.08,.93,.72,.29,.05,0],'vapour',a,heat=1.32,hard=-.01,seed=2)
    for x,y,u,v,delay,life,width in ((-3,2,-2.1,-3,0,6,2.1),(9,-3,10,-2.8,0,10,2.8),
            (13,1,6.4,4.8,1,8,2.3),(17,-2,5.3,-4.3,2,7,1.9)):
        m.ember('Splinter',(x,y),(u,v),t-delay,life,width,.14,.067,'vapour',.97)
    m.light((6,0),36,.84,'vapour',fade(t,0,6)*.67)

def salvo(m,t):
    # Heavy magic chamber. The leading slug leaves the bore before the
    # slower expanding exhaust, which falls inward as the pressure drops.
    a=fade(t,3,12)
    x=max(0,t-2)*3
    length=19+54*(1-exp(-t*.91))
    m.shell('Pressure',(x,0),0,length,36*a**.7,[.36,.77,.87,1,.62,.36,.02],
        'fire',a,rough=.34,heat=1.17,bow=-.12,hard=.12,dense=True)
    for s in (1,-1):
        k=t-(s<0)
        if k<0:continue
        # Keep the propellant inside the escaping pressure cone. Let the
        # upper edge dissipate first rather than sprouting two side prongs.
        m.shell('Cinder',(x+4,s*2),s*(.103+.04*(s<0)),length*(.59+.14*s),10,
            [.21,.83,1,.46,.0],'lime',.64*fade(k,1,7+s),hard=-.08*s,rough=.22,seed=2+s)
        m.ember('Splinter',(7,s*4),(8.8-2*s,s*3.1),k-1,12,3,.143,.108,'gold',.87)
    m.shell('Core',(x*.4,0),0,length*.78,14,[.5,.89,1,.57,.23,0],
        'lime',fade(t,1,7),heat=1.37,rough=.06)
    m.light((16,0),58,.78,'lime',.49*a)

def furnace(m,t):
    pulse=sin(t*.69)
    back=min(25+16.6*t,62+6*pulse)
    m.shell('Pressure',(-3,0),pi,back,22+pulse*3,[.52,.93,1,.64,.51,.22,.01],
        'fire',.93,rough=.26,bow=.1*sin(t*.54),hard=.08,dense=True)
    m.shell('Core',(-7,0),pi,28+pulse*3,11,[.67,1,.73,.48,0],
        'lime',.92,rough=.23,heat=1.15)
    for d in (-1,1):
        k=(t+(d<0)*3)%6
        if t<k:continue
        m.ember('Cinder',(-11,d*5),(-9.4,d*1.45),k,6,3.2,0,.035,'lime',.94)
    m.light((-7,0),29,.85,'fire',.44)

def breach(m,t):
    # Energy deposited on the forward side, a dense impact sheet that
    # hollows unevenly with material leaving at five pressure discontinuities.
    # The damaging front is a 74px radius, independent of the decaying sparks.
    # A foreshortened smoke and pressure volume. The tangent field is
    # carried by a moving fracture in the left face. Shear is in local XY,
    # so there is no rotating outline or radial array of petals.
    if t<16:
        u=np.linspace(0,1,37)[:,None]
        v=np.linspace(-1,1,27)[None,:]
        advance=1-exp(-t*.64)
        sweep=t*(1-.46*u)
        noise=(.48*np.sin(18*u+6*v-sweep*.66)+.29*np.sin(9*u-12*v+sweep*.72)
             +.16*np.sin(45*u+13*v-sweep*.86)+.07*np.sin(21*v-61*u+t))
        a=1.1*u-.56+.21*(1+v)*noise
        b=v-.16*np.sin(u*6-1.3)-noise*.22
        size=np.sqrt(a*a*3+b*b+.001)
        soft=1.07-size
        back=(1.22-u)*(.98-.13*t)
        density=np.clip((soft+.09*noise)*5,0,1)*np.clip((back+noise*.27+(u-.42)*.46)*3,0,1)
        gouge=np.clip((.85+1.15*size-.27*t-.36*noise)*2.4,0,1)
        x=-14-advance*15+(38+61*advance)*u + 7.7*noise+1.25*t
        # The flow separates along the long side of the breach. The
        # narrowing cross-section avoids a horizontal cap at the tips.
        pinch=.31+.69*np.sin(np.pi*u)**.53
        y=(12+44*advance)*v*pinch-4*u+.36*t-8*noise*pinch+4*np.sin(u*6+v*2)*advance
        ridge=np.clip(1-np.abs(.44-size+noise*.11)*9,0,1)
        hot=1.14-size*.98+.25*noise-.046*t+.13*np.sin(22*u+4*v-t*.69)+.23*ridge
        colour=tint('fire',hot) if m.mode!='bare' else [181,207,218]
        # The increasing forward drag causes the green shell to fracture
        # long before the low-velocity casing fragments have fallen.
        edges=np.clip((1-np.abs(v))*6,0,1)*np.clip(np.minimum(1-u,u)*10,0,1)
        m.layer('Pressure','Temper').grid(x,y,u+.19+1.5*(t//9)+noise*.23,
            np.clip(1-size,0,1),colour,density*gouge*edges*fade(t,4,12))
    k=fade(t,1,6)
    m.shell('Core',(-11+4*t,0),-.04,24+31*(1-exp(-t*.95)),19*k**.57,
        [.15,1,.84,.29,.01],'lime',k,hard=.09,heat=1.24)
    m.chip('Splinter',(18+t*7,-2),-.023,49+4*t,4.8,'gold',fade(t,0,5))
    for i,(angle,delay,speed,life,w) in enumerate((
            (-1.13,0,13,10,4),(.77,0,11,13,3.3),(1.61,2,9,15,2.4),
            (-2.59,1,9,12,3.1),(2.32,0,10,12,3),(-.47,2,13,10,4))):
        z=t-delay
        if z<0:continue
        d=speed*3.45*(1-exp(-z*.4))
        x=7+cos(angle)*d
        y=sin(angle)*d
        m.ember('Splinter',(x,y),(2+cos(angle)*speed*.52,sin(angle)*speed*.54),
                z,life,w,.21,.12,'gold' if i%3==0 else 'lime',1.,.015)
        m.ember('Cinder',(10+cos(angle)*29,sin(angle)*29),
                (3+cos(angle)*5,sin(angle)*5),z-3,14+i%4,2.7,.26,.10,
                'gold' if i%3==0 else 'lime',.94,.045)
    m.light((7,0),73,.89,'lime',fade(t,1,8)*.34)

projects={
    'Blackpowder':(14,blackpowder),'Ember':(49,ember),'Chip':(18,chip),
    'Gas':(13,gas),'Slipstream':(44,slipstream),'Pierce':(17,pierce),
    'Salvo':(17,salvo),'Furnace':(50,furnace),'Breach':(26,breach)
}
layers=['Air','Condensate','Underwing','Pressure','Mineral','Undercurrent','Cinder','Core','Vane','Splinter']
