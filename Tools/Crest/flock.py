"""One familiar per summon slot. Hinges use source art coordinates in rig.json.
The caller supplies the actor centre, pitch and facing every game tick. The
poses here animate the load, legs, wings and appendages about that centre.
"""
import json
from pathlib import Path
from functools import partial
from math import cos,sin,pi,tau,atan2
import numpy as np
from Stage import V, rot, side, unit, phase, key
from motion import O, X, Y, sample, bend, along, bulge
import boards
from boards import obj,run,point,facet,pigment
from spray import spray,drop

rigs=json.loads((Path(__file__).parent/'rig.json').read_text())

# Keep joint ordering independent of file order, e.g. the far leg is occluded
# by the belly and the near leg occludes the lower rim of the shell.
for rig in rigs.values():
    for bone in rig.get('parts',{}):
        boards.layer_order[bone]=5
for bone in ['Feet','Scissors','Belly','Earback','Hock','Covers','Legs','Glasswing','Runner',
             'Train','Talons','Tuft','Flukes','Feelers']:
    boards.layer_order[bone]=2
boards.layer_order['Belfry']=6

class Rig:
    def __init__(self,m,name,w,ink,p=O,r=0,sx=1,sy=1,opacity=1,dye=(255,255,255)):
        self.m,self.name,self.ink,self.r=m,name,ink,r
        data=rigs[name]
        self.x0,self.y0,x1,y1=data['box']
        self.j=V(*data['joint'])
        self.p=p
        self.d=rot(r)
        self.norm=V(x1-self.x0,y1-self.y0)
        self.pixel=w/self.norm[0]*V(sx,sy)
        self.bones=data.get('parts',{})
        self.opacity,self.dye=opacity,dye

    def world(self,x,y):
        delta=(V(x,y)-self.j)*self.pixel
        return self.p+self.d*delta[0]+side(self.d)*delta[1]

    def part(self,name=None,angle=0,sx=1,sy=1,*,ink=None,opacity=1,warp=None,grid=None,label=None):
        # A short low-weight section at the root keeps the joint seated. A
        # fast stroke can then foreshorten the distal wing independently.
        x,y=self.bones[name][:2] if name else self.j
        pivot=(V(x,y)-V(self.x0,self.y0))/self.norm
        size=self.norm*self.pixel
        def hinge(u,v,a,b):
            if warp is not None:a,b=warp(u,v,a,b)
            if not name:return a,b
            free=phase(np.hypot(a,b),1.15,7.6)
            tw=angle*free
            xx=a*(1+(sx-1)*free)
            yy=b*(1+(sy-1)*free)
            c,s=np.cos(tw),np.sin(tw)
            return c*xx-s*yy,s*xx+c*yy
        div=grid or ((9,8) if name else (2,2))
        obj(self.m,label or name or 'Coat',name or self.name,self.world(x,y),
            size[0],size[1],self.r,pivot,ink or self.ink,self.opacity*opacity,self.dye,hinge,div)

def beat(t,a,b,c,d):
    return phase(t,a,b)*(1-phase(t,c,d))


def bellcrab(m,t,idle=False):
    stamp=0 if idle else beat(t,5,11,18,22)+beat(t,21,26,34,39)
    foot=t*tau*(3/24 if idle else 8/42)
    rock=sin(foot)
    step=stamp*.97+.2
    # The heavy bell lags behind the two sets of stepping legs. The near
    # claw tucks first. Its mate snaps out for the return pass.
    tilt=0 if idle else .23*beat(t,3,9,14,21)-.19*beat(t,18,22,29,38)
    crab=Rig(m,'Bellbug',31.6,'rose',V(.55*rock,-1.26*step*abs(rock)),.034*rock)
    crab.part()
    crab.part('Feet',.41*rock*step,1+.11*rock,1-.18*max(0,cos(foot))*step)
    crab.part('Nipper',.28*cos(foot+.33)-.41*stamp,1+.11*stamp,1)
    crab.part('Pincer',-.17*cos(foot+.56)-.64*stamp,1,1+.21*stamp)
    crab.part('Belfry',-tilt+.078*sin(foot-.43),ink='brass')
    # A highlight catches the bell rim as it tips.
    shine=max(0,cos(foot-.45))**5
    m.glint(crab.world(321,196),-.33,10,2,'gilt',.65*shine)


def kickup(m,t):
    # Displacement is a low, granular spray at the feet, not another crab.
    u=sample(12)
    p=bend(V(0,11+4*sin(t*.92)),V(42,14),V(96,6),u)
    run(m,p,14*u**.65*(1+.32*np.sin(14*u-1.45*t)),'brass',.84*u**.4,form='dust')
    for j in range(3):
        h=(t+j*2)%7
        x=69-9*h-j*4
        facet(m,'Sparks',V(x,12-(3.7+j)*h+.82*h*h),h*.46+j,6.5-h*.62,3.1,
              'gilt' if j==1 else 'brass',1-phase(h,2,7),j)


def paperkite(m,t,idle=False):
    fold=0 if idle else beat(t,11,18,27,36)
    loft=0 if idle else beat(t,0,7,12,15)+beat(t,32,36,39,46)
    fly=t*tau/12
    # A paper hinge rotates back at the shoulder during the dive. Keep the
    # stiff leading edge long, unlike the flexible manta and owl wings.
    stroke=.5+.5*cos(fly)
    bird=Rig(m,'Origami',36.5,'paper',V(0,.86*sin(fly)*(1-fold)),.068*sin(fly-.4)*(1-fold))
    bird.part()
    bird.part('Paperwing',-.99*fold-.27*stroke*(1-fold)+.25*loft,
              1-.12*fold,1-.58*stroke*(1-fold)-.18*fold,ink='sky')
    bird.part('Belly',.57*fold-.35*sin(fly+.9)*(1-fold),1,.93-.35*fold)
    bird.part('Scissors',.31*fold+.15*sin(fly-.94),1+.09*fold,1-.51*fold,ink='sky')
    m.glint(bird.world(907,346),.22,12,2.1,'surf',fold*.76)


def paperwake(m,t):
    u=sample(13)
    f=.5+.5*cos(t*.61)
    p=bend(V(-1,3),V(61,5),V(97,-1),u)
    run(m,p,17*u**.77*(1+.14*np.cos(7*u-t)),'sky',.87*u**.44,form='blade',bevel=1)
    p=bend(V(19,9+4*f),V(53,8),V(91,0),u)
    run(m,p,4*bulge(u,.48),'paper',.94,form='edge',seed=1.3)
    for i in range(2):
        h=(t+i*4)%8
        facet(m,'Teeth',V(63-8*h,(-1)**i*(7+2*h)),.21*h-i,9-h*.71,4-.32*h,
              'paper',1-phase(h,2,8),i,True)


def ventling(m,t,idle=False):
    r=t if t<18 else t-18
    charge=0 if idle else beat(r,0,4,5,9)
    blow=0 if idle else beat(r,4,6,7,14)
    cycle=t*tau/(12 if idle else 23)
    snail=Rig(m,'Cinder',33,'hot',V(0,.33*cos(cycle)),.026*cos(cycle),1+.05*charge,1-.1*charge)
    def wave(u,v,x,y):
        return x+np.sin(9*u-cycle)*unit((v-.62)*4)*1.55,y+.65*np.cos(10*u-cycle)*unit((v-.69)*4)
    snail.part(warp=wave,grid=(12,6))
    snail.part('Feelers',.23*sin(cycle-.7)+.16*blow,1,1-.37*blow)
    snail.part('Vesicle',.13*sin(cycle-.55)-.24*charge+.2*blow,
               1+.06*blow,1-.06*charge+.1*blow,ink='lava')
    m.glare(snail.world(212,709),20,21,0,'lava',.22+.39*blow)
    m.glint(snail.world(205,630),-.03,13,2.7,'hot',.29+.67*blow)
    if idle or not blow:
        f=(t%(12 if idle else 11))/(12 if idle else 11)
        facet(m,'Sparks',snail.world(199,631)+V(-5*f,-11*f),f*2.6,3.5-2*f,2,
              'hot',sin(pi*f)*.91,1,True)


def livecoal(m,t):
    vel=beat(t,-1,4,8,15)
    obj(m,'Core','Core',O,15.8,15,-.62*t,ink='lava')
    u=sample(12)
    p=bend(V(-8-14*vel,4*sin(t)),V(-11,-4*cos(t)),V(1,0),u)
    run(m,p,14*bulge(u**1.28,.44),'lava',.93,form='fire')
    m.glint(V(4,-3),-.41,12,3.3,'hot',.83)
    m.glare(O,31,27,0,'hot',.47)


def clinker(m,t):
    f=t/5
    obj(m,'Coat','Cinderchip',V(-1,-f*2),12-5*f,10-7*f,1.24+.46*t,ink='lava',alpha=(1-f**1.4)*.87)
    facet(m,'Sparks',V(-1-6*f,-9*f),-1-.34*t,6-4*f,3-f,'hot',1-f,1,True)
    m.glare(O,21,14,0,'lava',.47*(1-f))


def firewake(m,t):
    u=sample(15)
    p=along(V(4,4),V(100,0),u)
    p[:,1]+=np.sin(8*u+t*.9)*bulge(u)*3
    run(m,p,(21+3*np.cos(16*u-t))*u**.71,'lava',.87*u**.35,form='fire')
    run(m,p,6*bulge(u**1.54,.44),'hot',.71,form='fire',seed=2)
    m.glare(V(89,0),39,28,0,'lava',.32)


def snowfoot(m,t,idle=False):
    coil=rise=land=dive=0
    if not idle:
        coil=beat(t,0,5,5,9)
        rise=beat(t,5,10,14,20)
        dive=beat(t,15,21,23,25)
        land=beat(t,23,25,26,34)
    ear=sin(t*tau/(12 if idle else 13))
    twitch=(beat(t,9,11,12,15)-beat(t,13,15,16,18)) if idle else 0
    rabbit=Rig(m,'Alpine',34.6,'ice',V(0,-.64*ear),.033*ear-.23*rise+.29*dive)
    rabbit.part()
    rabbit.part('Ear',.12*ear+.19*rise-.26*dive-.11*coil+.36*land-.41*twitch,ink='iris')
    rabbit.part('Earback',.07*cos(t*.58)-.29*dive+.38*land-.24*twitch)
    rabbit.part('Hock',.41*rise-.82*dive-.65*land+.23*coil,1+.14*rise,1-.18*coil-.22*land)
    rabbit.part('Paws',-.7*rise+.54*dive+.25*land+.05*ear,1-.15*land,1+.18*dive)


def froststamp(m,t):
    def thrust(n,dt):
        t=unit(n/dt)
        return 1 if t==1 else 1-2**(-10*t)
    f=1-phase(t,5,9)
    for i,(mid,end,length,w) in enumerate(((V(-29,-3),V(-60,-41),49,20),(V(14,-29),V(41,-23),30,15))):
        a=thrust(t+1-i,10-i)
        if a<.02:continue
        u=sample(12)
        v=a*u
        p=bend(O,mid,end,v)
        run(m,p,(w+1)*a*bulge(u,.46),'ice',.81*f,form='ice',seed=i+1)
        theta=atan2(p[-1,1],p[-1,0])
        obj(m,'Teeth','Splinter',p[-1],w*a,length*a,theta+1.24,(.72,.08),'ice',f)
        m.glint(p[-1],theta,23,3,'ice',.87*f)
        m.glare(p[-1]*.67,48,22,theta,'ice',.29*f)


def snowdust(m,t):
    for i,(vx,vy,s) in enumerate([(-7,-4,5),(-4,-7,4.4),(-2,-4,3),(2,-6,4.7),(7,-3,3.9),(5,-5,2.4)]):
        h=t-i%2
        if h<0:continue
        p=V(vx*h*(1-.024*h),vy*h+.48*h*h)
        facet(m,'Sparks',p,(i-h)*.6,s*1.4,s,'ice',1-phase(h,4,11),i,i%2==1)
    m.glint(O,.04,54,3.61,'ice',.81*(1-phase(t,1,5)))
    m.glare(O,76,31,0,'nacre',.43*(1-phase(t,0,7)))


def snowrush(m,t):
    u=sample(11)
    p=along(V(1,0),V(97,0),u)
    run(m,p,18*u**.65,'ice',.77*u**.33,form='ice')
    for i in range(2):
        h=(t+4*i)%8
        facet(m,'Teeth',V(61-7*h,(1-2*i)*(4+1.6*h)),h*.55+i,8-h*.68,4-h*.24,
              'ice',1-phase(h,2,8),i,True)


def amberwing(m,t,idle=False):
    local=t if t<18 else t-18
    load=0 if idle else beat(local,-1,3,3,5)
    push=0 if idle else beat(local,3,5,7,11)
    cycle=t*tau/4
    beetle=Rig(m,'Scarab',32.5,'solar',V(-1.1*load+1.46*push,.71*cos(cycle*.5)),.27*load-.19*push)
    beetle.part()
    beetle.part('Legs',-.23*cos(cycle*.5)-.26*load+.37*push,1,1-.16*load,ink='brass')
    beetle.part('Covers',-.44+.42*sin(cycle-.87),1,.76+.21*cos(cycle))
    beetle.part('Goldwing',-.56+.48*sin(cycle),1.06,.7+.24*sin(cycle),ink='gilt')
    m.glint(beetle.world(361,1220),.41,13,2,'gilt',push*.93)


def sunstone(m,t):
    # Rotation has a slower release than the reflection moving on its face.
    f=1-phase(t,14,19)
    w=25.4*(1+.12*(1-phase(t,1,6)))
    p=V(-1,-2)
    obj(m,'Coat','Topaz',p,w,w,.29*t+.062*t**1.5,ink='solar',alpha=f)
    a=sin(.59*t)
    q=p+V(7*a,-5-2.2*cos(.59*t))
    m.glint(q,-.38,12+7*max(0,a),3,'gilt',f*.84)
    m.glare(p,44,41,0,'solar',f*.36)
    if t<14:
        facet(m,'Teeth',p+V(-11,6),.53*t,6,3.5,'solar',.76,3,True)


def amberwake(m,t):
    u=sample(13)
    p=bend(V(0,12),V(58,7),V(92,2),u)
    run(m,p,19*bulge(u**1.56,.69),'solar',.79*u**.52,form='glass')
    for i in range(3):
        h=(t+i*2)%7
        x=73-h*8
        facet(m,'Bristles',V(x,9-h*(3+i)+.83*h*h),.32*i+h*.37,9-h*.87,4-.23*h,
              'solar' if i==1 else 'gilt',1-phase(h,2,7),i,i%2==1)


projects={}
def actor(active,idle,frames,draw):
    projects[active]=(frames,draw)
    projects[idle]=(24,partial(draw,idle=True))

actor('Bellcrab','Tinker',42,bellcrab)
actor('Paperkite','Flutter',48,paperkite)
actor('Ventling','Smoulder',46,ventling)
actor('Snowfoot','Sniff',39,snowfoot)
actor('Amberwing','Drone',44,amberwing)
projects.update(Kickup=(36,kickup), Paperwake=(32,paperwake), Livecoal=(20,livecoal),
                Clinker=(5,clinker), Firewake=(27,firewake), Froststamp=(10,froststamp),
                Snowdust=(12,snowdust), Snowrush=(26,snowrush),
                Sunstone=(26,sunstone), Amberwake=(26,amberwake))


def glidefin(m,t,idle=False):
    local=t if t<15 else t-15
    flit=0 if idle else beat(local,1,4,5,10)
    ray=0 if idle else beat(local,3,7,10,15)
    swim=t*tau/(12 if idle else 19)
    def undulate(u,v,x,y):
        z=unit((.54-u)*2.1)
        return x+z*np.sin(6*u-swim)*1.6, y+z*np.sin(8*u-swim)*3.7+2.6*unit(v-.42)*cos(swim)
    fish=Rig(m,'Manta',38.4,'iris',V(-flit,cos(swim)*.62),-.14*flit+.08*ray)
    fish.part(warp=undulate,grid=(14,7))
    fish.part('Glasswing',.29*sin(swim-.4)-.31*flit,1,1-.26*sin(swim)+.24*ray,ink='nacre')
    fish.part('Flipper',-.54*sin(swim)+.29*ray,1,1+.24*cos(swim)-.22*flit,ink='ice')
    m.glint(fish.world(903,1352),.67,14,3,'surf',ray*.93)
    m.glare(fish.world(889,1390),25,16,.35,'iris',ray*.47)


def refraction(m,t,bounce=False):
    # A subtle curve for the short throw. The reflected segment has a flatter
    # surface, opposite polish and different spectrum after changing medium.
    u=sample(17)
    p=along(O,X*100,u)
    p[:,1]=np.sin(u*pi)*(.85 if bounce else 3.8)
    z=11.5+2.1*sin(.87*t)
    v=bulge(u,.36)
    run(m,p,z*(.57+.45*v),'iris' if bounce else 'nacre',.91,form='prism',seed=bounce+.25)
    m.glint(p[-1],0,18,3,'ice' if bounce else 'surf',.77)
    m.glare(p[6],96,21,.02,'iris' if bounce else 'air',.21)
    # Short caustic travelling inside the lens rather than a long auxiliary ray.
    b=((t%5)/5)
    point(m,V(17+61*b,3*sin(pi*b)),0,24,2.6,'ice' if bounce else 'surf',.94)


def hinge(m,t):
    h=1-phase(t,2,8)
    a=t*.083
    p=V(-2*t*.35,2.3*sin(a*5))
    obj(m,'Coat','Splinter',p,10*h,23,-.87+a,ink='ice',alpha=h)
    m.glint(p,.21,32,4,'ice',h*.97)
    m.glare(p,37,32,0,'iris',h*.39)
    for j in (-1,1):
        facet(m,'Teeth',p+V(1+t*1.84,j*t*2.13),a+j*.75,8*h,3*h,'iris',h,j,True)


def glassrush(m,t):
    u=sample(13)
    p=bend(O,V(41,7),V(100,-1),u)
    run(m,p,21*bulge(u**1.46,.63),'iris',u**.28,form='prism',seed=1.6)
    phase0=t*.9
    for i in (0,1):
        h=(t+4*i)%8
        p=V(88-9*h,(1-2*i)*(7+h*1.43))
        facet(m,'Bristles',p,.4*sin(phase0+i),21-h,6-h*.42,'nacre',1-phase(h,3,8),i,True)


def secondpaw(m,t,idle=False):
    # The return is a real reverse step through stored positions. The fox
    # keeps facing forward. Its two feet and tail counterbalance the brake.
    if idle:
        run=stop=0
        cycle=t*tau/24
    else:
        run=beat(t,1,6,15,18)-beat(t,20,24,33,39)
        stop=beat(t,14,17,19,23)+beat(t,32,37,38,44)
        cycle=(t if t<19 else 38-t)*tau/6
    stride=sin(cycle)*(.05+.91*abs(run))
    load=abs(cos(cycle))*run
    fox=Rig(m,'Vixen',39.5,'brass',V(.9*run,1.41*stop-.62*abs(load)),.24*stop-.14*run)
    fox.part()
    def tail(u,v,x,y):
        free=phase(-x,1,14)
        return x+free*np.sin(cycle*.5-v*3.1)*1.68, y+3.1*free*np.sin(cycle*.5+5.4*u)
    fox.part('Brush',.22*run-.44*stop-.08*cos(cycle*.5),1+.07*run,1-.14*run,
             warp=tail,ink='gilt',grid=(12,10))
    fox.part('Runner',stride*.76+.41*stop,1+.18*stride,1-.14*abs(stride))
    fox.part('Reach',-stride*.88-.55*run-.41*stop,1+.19*run,1-.07*load)
    m.glint(fox.world(389,360),-.22,14,2,'clock',.15+.74*abs(run))


def fleet(m,t,returning=False):
    u=sample(12)
    if not returning:
        p=bend(V(0,7),V(37,12),V(96,-1),u)
        run(m,p,(13+5*sin(1.2*t))*u**.68,'brass',u**.43*.85,form='fur')
        for i in range(2):
            b=(t+4*i)%8
            point(m,V(77-8*b,5*(-1 if i else 1)+b*.88),-.08,14-1.7*b,2,'gilt',1-phase(b,2,8))
        return
    # Cool afterimage condenses from the old path as time reverses.
    p=bend(V(4,-4),V(66,-8),V(98,1),u)
    run(m,p,22*bulge(u**.87,.64),'clock',.84*(1-.49*u),form='glass')
    for i in (0,1,2):
        h=(t+3*i)%9
        p=V(16+8*h,(i-1)*(12-h))
        facet(m,'Teeth',p,.5-.057*h,9,3.6,'clock',sin(pi*h/9),i,True)


def footfall(m,t):
    # Low clods thrown by the foot in the launch direction, then left behind.
    for n in range(3):
        h=t-(n%2)
        if h<0:continue
        p=V(-h*(1.73+1.45*n),-h*(2+n)+.47*h*h)
        facet(m,'Teeth',p,-.24*n+h*.11,7-.52*h,3.5,'brass',1-phase(h,1,8),n,n==1)
    m.glint(O,.06,21,3,'gilt',.55*(1-phase(t,0,5)))


def rosebird(m,t,idle=False):
    spread=0 if idle else beat(t,3,14,21,35)
    settle=0 if idle else beat(t,12,17,20,26)
    cycle=t*tau/(24 if idle else 43)
    bird=Rig(m,'Court',36.2,'rose',V(-1.3*spread,.91*cos(cycle*2)),-.09*spread+.11*settle)
    bird.part()
    def fan(u,v,x,y):
        a=phase(-x,0,17)
        return x-.71*a*spread,y+(.97*np.cos(cycle-2*u)-2.1*settle)*a
    bird.part('Train',.55*spread+.1*sin(cycle-.12),1+.06*spread,1+.31*spread,warp=fan,
              grid=(11,9),ink='rosebud')
    bird.part('Talons',-.21*spread+.16*cos(cycle*2),1,1-.24*spread,ink='gilt')
    bird.part('Crown',.19*spread+.12*sin(cycle*2-1)-.31*settle)
    m.glint(bird.world(915,184),-.1,12,2.3,'gilt',.82*spread)


def eyelet(m,t,outer=False):
    # Root stays at the shoulder. The sweep supplies both live end points.
    # The upper barb flexes through zero at maximum spread (second phase
    # starts at sample 12). Keep the leading face of the vane in view.
    flex=5.48
    if outer:
        flex=3.32-5.87*phase(t,1,9)+5.87*phase(t,12,23)
    def quill(u,v,x,y):
        q=np.sin(pi*u)
        return x,y+q*(flex+.78*np.sin(t*.96-u*4.61))+np.sin(11*u-t*1.63)*np.abs(v-.5)*2*q
    obj(m,'Coat','Quill',O,102,21,0,(.009,.5),'rose',warp=quill,div=(17,6))
    if not m.bare:
        # A catch of reflected light travels up the barbs and concentrates
        # on the eye. Keep both the dark side of the quill and its notches.
        s=phase((t+2*outer)%10,0,8)
        shaft=.12+.69*s
        x=100*shaft
        y=sin(pi*shaft)*(flex+.78*sin(t*.96-shaft*4.61))
        m.glint(V(x,y),.12*cos(shaft*pi)-.09,13+9*s,2.49,'rosebud',.81*sin(pi*s))
    spec=unit(.12+.88*cos(t*.67))
    y=sin(.84*pi)*flex
    m.glint(V(84,y),-.19,14+12*spec,2.8,'gilt',.53+.44*spec)
    m.glare(V(77,y),43,26,0,'rose',.2+.15*spec)


def bendback(m,t):
    # Unlit, spring-loaded vanes bridge the two strikes. The target and
    # hit volumes are inactive here. A dull facet separates at the bend.
    z=(.92,.76,.69,.75,.91)[t]
    def recoil(u,v,x,y):
        q=np.sin(pi*u)
        return x*z-1.5*q,y*(.82+.17*z)+q*(4.6+4*sin(.73*t))+u*u*4.52*sin(1.11*t)
    obj(m,'Coat','Quill',O,102,21,0,(.009,.5),'rose',alpha=.8*z,
        warp=recoil,div=(14,6),tint=(228,187,187))
    facet(m,'Teeth',V(74+4.67*t,1+t*(t+.86)*.73),.56*t,7-t,3.5,'rose',.75-.12*t,2,t==0)


def furl(m,t):
    # Compress the outside eye along the shaft. The flexible tip lags by
    # half a beat. A small barb tumbles free over the old, inactive lane.
    z=(.87,.56,.29,.07)[t]
    def warp(u,v,x,y):
        q=np.sin(pi*u)
        return x*z+.7*q,y*(.64+.36*z)+q*(4+3*t)+u*u*3.21*t
    obj(m,'Coat','Quill',O,102,21,0,(.009,.5),'rose',alpha=z*.91,
        warp=warp,div=(13,5),tint=(218,169,164))
    facet(m,'Teeth',V(81+3.33*t,2+t*(t+.93)),.68*t,7-t,3.5,'rose',z*.77,2,t==0)


def heartpin(m,t):
    def ripple(u,v,x,y):
        return x,y+unit((.75-u)*1.64)*np.sin(u*6-t*.89)*4.2
    obj(m,'Coat','Quill',O,51,14,0,(.77,.5),'rose',warp=ripple,div=(10,4))
    p=bend(V(-43,4*sin(t*.54)),V(-14,3),V(10,0),sample(12))
    run(m,p,9*bulge(sample(12),.48),'rosebud',.78,form='silk')
    m.glint(O,.14,22,3,'gilt',.76)
    m.glare(O,42,32,0,'rose',.43)
    h=t%5
    facet(m,'Teeth',V(-13-5.21*h,8+1.49*h),-.25,9-h,3,'rose',1-phase(h,1,5),1,True)


def owlglass(m,t,idle=False):
    s=t if t<16 else t-16
    lit=0 if idle else beat(s,1,4,13 if t<16 else 16,16 if t<16 else 19)
    beatwing=t*tau/(12 if idle else 10)
    owl=Rig(m,'Beacon',32.3,'brass',V(0,.65*cos(beatwing)),-.06*lit)
    owl.part()
    owl.part('Tuft',.18*cos(beatwing-.87),1,1-.2*lit)
    owl.part('Mantle',.45*sin(beatwing)+.16*lit,1+.09*lit,1-.1*cos(beatwing),ink='light')
    # Eyepiece is on the inner edge. Light starts at the true wick, not
    # the centre of the wing or a fixed point relative to a moving target.
    m.glint(owl.world(395,764),-.14,14,3,'solar',lit*.84)
    m.glare(owl.world(395,764),20,18,0,'gilt',lit*.44)


def lamplight(m,t):
    u=sample(23)
    path=along(O,V(100,0),u)
    f=phase(t,-1,3)
    width=6+u*15+1.7*np.sin(6*u-t*.92)
    rim=1-phase(u,.68+.05*sin(.84*t),1.012)
    run(m,path,width,'light',(.78+.18*f)*(1-.13*u)*rim,form='lamp')
    # Golden glass: focus a warm centre inside the cone and let the edge
    # fall off before the real end stop, instead of a square cap.
    focal=unit(.5+np.cos(9*u-.74*t)*.37)
    run(m,path,3.6+1.6*focal,'gilt',rim*(.71+.26*focal)*(.79+.16*f),
        form='lamp',seed=1.31)
    # Floating grains only exist in the swept cone. No wall penetration
    # by a long glow beyond the tip.
    for i in range(3):
        q=(t*.052+i*.4)%1
        p=V(7+89*q,sin(i*8+q*3.9)*(2+4*q))
        point(m,p,-.04,4.5,1.67,'gilt',.85*sin(pi*q))
    m.glint(V(3,0),0,13,3.5,'gilt',.87)
    m.glare(V(19,0),44,28,0,'light',.26)


def glassdust(m,t):
    for i in range(3):
        h=t-i%2
        if h>=0:
            p=V(h*(2.7+i),h*(2.1-2.71*i)+.31*h*h)
            facet(m,'Teeth',p,-.27*i+h*.32,6-.43*h,2.8,'gilt',1-phase(h,2,9),i,True)
    m.glint(O,.83,17,3,'light',.73*(1-phase(t,0,4)))
    m.glare(O,24,21,0,'gilt',.34*(1-phase(t,0,6)))


actor('Glidefin','Driftfin',38,glidefin)
actor('Secondpaw','Loiter',46,secondpaw)
actor('Rosebird','Strut',43,rosebird)
actor('Owlglass','Hoot',40,owlglass)
projects.update(
    Incident=(18,refraction), Reflected=(18,partial(refraction,bounce=True)),
    Hinge=(8,hinge), Glassrush=(25,glassrush), Fleet=(25,fleet),
    Rewind=(25,partial(fleet,returning=True)), Footfall=(9,footfall),
    Eyelet=(21,eyelet), Pennon=(27,partial(eyelet,outer=True)),
    Bendback=(5,bendback), Furl=(4,furl), Heartpin=(25,heartpin),
    Lamplight=(24,lamplight), Glassdust=(10,glassdust))


def swimming(m,day,t,p,w,alpha,*,speed=1,theta=0):
    # The foremost scales hold their volume while the forked tail bends
    # from its root. Upper and lower lobes fan on opposite sides of a beat.
    if alpha<=.002:return
    name='Dawn' if day else 'Dusk'
    a=t*tau/12*(1 if day else -1)+(.12 if day else 2.2)
    def flit(u,v,x,y):
        tail=phase(1-u,.4,.97)
        flow=np.sin(7.4*u-a)
        return x+tail*(1-np.cos(5*u-a))*1.68,y+tail*(4.5*speed*flow+y*.27*np.sin(a-3*u))
    fish=Rig(m,name,w,'solar' if day else 'air',p,theta,opacity=alpha)
    fish.part(warp=flit,grid=(13,6),label=name)
    m.glint(p+V(3,-2),-.23,10,1.93,'gilt' if day else 'surf',(.28+.19*cos(a))*alpha)


def twinfin(m,t,idle=False):
    gold=blue=1
    h=t*tau/(24 if idle else 37)
    if not idle:
        # The gold side breaks away at frame 5, the blue side at frame
        # 21. Reform one at a time after the far end of their crossing.
        gold=1-beat(t,1,4,14,19)
        blue=1-beat(t,17,20,32,36)
    swimming(m,False,t,V(-4*gold,8*gold+1.36*sin(h)),25.8,blue,speed=.71,theta=.13*cos(h))
    swimming(m,True,t,V(7*blue,-6*blue-1.27*sin(h)),26.8,gold,speed=.76,theta=-.15*sin(h))


def flyingfin(m,t,day):
    h=1-phase(t,8 if day else 10,11 if day else 13)
    swimming(m,day,t*1.6,O,32.8,.94*h,theta=.03*sin(t))
    m.glare(O,42,23,0,'solar' if day else 'air',.28*h)
    if t>=7:
        for j in (-1,1):
            p=V(-7-(1-h)*9,j*(3+(1-h)*6))
            drop(m,p,X,2.8,10,h,'gilt' if day else 'surf')


def crosscurrent(m,t,day):
    u=sample(13)
    if day:
        p=bend(V(0,-5),V(52,9),V(95,0),u)
        run(m,p,(17+4*np.cos(12*u+t*.76))*u**.86,'solar',u**.47*.84,form='prism',seed=1)
        point(m,V(48,6+cos(t)),.045,17,2,'gilt',.69)
    else:
        p=bend(V(-1,0),V(62,-12),V(92,1),u)
        run(m,p,18.7*bulge(u**1.67,.57),'air',u**.42*.81,form='water',seed=2)
        p[:,1]+=6*bulge(u,.53)
        run(m,p,6*bulge(u,.62),'surf',.66,form='foam',seed=2.9)
    for j in range(2):
        h=(t+3*j)%7
        drop(m,V(74-9*h,(1 if j else -1)*(3+h)),X,3.3-.29*h,9-.71*h,
             1-phase(h,2,7),'gilt' if day else 'surf')


def bluecalf(m,t):
    # A tail kick travels from the peduncle to the tips. The little flipper
    # opposes the heave of the back for the second half of each beat.
    f=t*tau/12
    angle=sin(f)
    def lift(x,y):
        return phase(-x,1.2,19)*2.96*angle
    def swim(u,v,x,y):
        return x+phase(-x,4,18)*1.3*cos(f),y+lift(x,y)
    calf=Rig(m,'Cantor',38.7,'whale',V(0,-.65*sin(f+.16)),.05*sin(f))
    calf.part(warp=swim,grid=(12,7))
    # Inherit the same displacement at the fluke root; rotate just the
    # flexible lobes around the moving joint.
    delta=calf.world(612,758)-calf.p
    move=V(phase(-delta[0],4,18)*1.3*cos(f),lift(*delta))
    calf.p=calf.p+move
    calf.part('Flukes',-.5*sin(f-.94),1+.08*cos(f),.85+.26*cos(f-.57),ink='nacre')
    calf.p=calf.p-move
    calf.part('Pectoral',.52*cos(f-.43),1,.9+.24*angle,ink='gilt')
    m.glint(calf.world(846,732),-.12,13,1.6,'gilt',.18+.44*max(0,cos(f))**4)


def skim(m,t,command=False):
    u=sample(16)
    p=bend(V(0,4*sin(.81*t)),V(53,7),V(96,-1),u)
    p[:,1]+=2.4*np.sin(9*u+t*.82)*bulge(u)
    run(m,p,(22+4*command)*u**.64,'whale',.24+.58*u,form='water',seed=.32)
    if command:
        q=bend(V(14,-7),V(47,2),V(91,1),u)
        run(m,q,7.4*bulge(u**1.5,.48),'gilt',.72,form='glass',seed=1.9)
    else:
        run(m,p-Y*4,7.1*bulge(u,.53),'nacre',.58,form='foam',seed=1.64)
    for j in range(3 if command else 2):
        h=(t+j*3)%9
        drop(m,V(73-8*h,(1 if j==1 else -1)*(5+1.37*h)+.14*h*h),X,3.4-.28*h,
             7-.31*h,1-phase(h,2,9),'gilt' if command and j==2 else 'surf')


def echo(m,t):
    g=phase(t,1,11)*(1-phase(t,26,31))
    for j in (-1,1):
        q=((t+5*j)%16)/16
        p=V(0,j*(19-14*q))
        drop(m,p,-Y*j,4.6,10,sin(pi*q)*g,'gilt',True)
    m.glint(O,-.1,23,3,'gilt',.86*g)
    m.glare(O,31,34,0,'nacre',.31*g)


def blowhole(m,t):
    f=phase(t,-1,6)
    fall=phase(t,5,13)
    u=sample(13)
    p=along(V(0,-12*fall),V(4,-7-54*f+43*fall),u)
    p[:,0]+=2.81*np.sin(6*u-t*.61)*bulge(u,.71)
    g=1-fall
    run(m,p,(16-6*fall)*bulge(u,.53),'nacre',g,form='water',seed=1.78)
    run(m,p+X*3,7*bulge(u,.55),'surf',.81*g,form='foam',seed=.51)
    for j in (-1,1):
        for i in range(3):
            spray(m,t,i*1.2,V(2,-8-i*6),V(j*(2.3+.65*i),-9+i*1.1+j*.94),.92,
                  4.6-i*.64,12-i*.62,'surf' if i!=1 else 'gilt')
    m.glare(V(0,-15),30,68,0,'whale',g*.36)


actor('Twinfin','Shoalmates',37,twinfin)
projects.update(
    Brightfin=(11,partial(flyingfin,day=True)), Darkfin=(13,partial(flyingfin,day=False)),
    Daycurrent=(30,partial(crosscurrent,day=True)), Nightcurrent=(30,partial(crosscurrent,day=False)),
    Bluecalf=(24,bluecalf), Skim=(22,skim), Sunwash=(22,partial(skim,command=True)),
    Echo=(33,echo), Blowhole=(16,blowhole))
