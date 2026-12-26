"""Optical passes for the Shoal actions. An impact is its own world-space project."""
from math import sin,cos,pi,tau
from pathlib import Path
import subprocess
import numpy as np
from Stage import V,rot,side,phase,unit
from motion import X,Y,O,sample,along,bend,bulge
from native import emitter
from art import tones,colors,shed,mist,spray,gust
from rush import norm,beam,shard
from Tempest.paint import Paint as Base,layer_order as order
import art
import acts as b

layer_order=dict(order,Wake=-2,Strata=-3,Foil=0,Heart=5,Penumbra=2,Laminar=3,
    Limbs=3,Flight=5,Case=5,Bud=5,Far=2,Calf=5,Swift=5,Wing=6,Thread=1)
tones.update(violet=colors('100930 221361 6232bd c294ff ffeaff'),
    volt=colors('0d1054 2437bc 297df1 70ebff e9ffff'),
    leaf=colors('082423 0b4439 07996e 52f6b1 e3ffcc'),
    lime=colors('155643 14a567 82e887 d7ff9e fffed1'),
    coal=colors('2b1020 6d1824 cd331c f8791b ffeb91'),
    fire=colors('761823 cf360a fc7316 ffda56 fffce4'),
    smoke=colors('291421 62352c 9b5941 ca7951 f5a591'),
    spark=colors('9a3015 f55516 ffb728 ffeb86 fffff4'),
    petal=colors('431337 922061 ef4e91 ff9dc2 fff8de'),
    pollen=colors('923656 ed7160 ffba6b fff1bd fffffc'),
    tide=colors('03163d 084077 067ea0 15dcdf e2ffff'))

def setup(out,mode):
    art.setup(out,mode)
    subprocess.run(['node',str(Path(__file__).with_name('import.cjs')),str(out/'Texture')],check=True)

class Paint(Base):
    def part(self,name,p,a,w,h,x,y):
        self.rigid(name,name,p,a,w,h,x,y)

    def avatar(self,name,p,a):
        u=sample(21)[None,:]
        v=sample(6)[:,None]
        x=u-.54
        y=v-.5
        t=self.t
        if name=='Swift':
            # Wrist leads, primary feathers lag through the reversal. The
            # far wing passes behind the body and has its own projection.
            wave=t*tau/4
            for i in (0,1):
                beat=wave+.83*i
                ang=a+.62+.86*cos(beat)
                w=25-6*sin(beat+.4)
                dx=(u-.93)*w
                dy=(v-.44)*13*(.43+.56*abs(cos(beat)))+3*(1-u)**2*sin(beat)
                joint=p+rot(a)*5-side(rot(a))*2
                self.page('Far' if i else 'Wing','Wing').grid(
                    joint[0]+cos(ang)*dx-sin(ang)*dy,joint[1]+sin(ang)*dx+cos(ang)*dy,
                    u,v,(146,174,191) if i else (255,255,255))
            dx=x*48
            dy=y*14+3*(1-phase(u,.03,.54))*np.cos(t*pi/8+u*7)
        else:
            # The peduncle drives the flukes with a short lag, leaving the
            # skull rigid. In a turn the leading fin rolls with the torso.
            s=1-phase(u,.03,.7)
            dx=x*59+2*s*np.cos(2*u-t*pi/4)
            dy=y*22+8*s*np.sin(5*u-t*pi/4)
            dy+=1.8*phase(v,.5,1)*np.cos(t*pi/8+u*4)
        self.page(name,name).grid(p[0]+cos(a)*dx-sin(a)*dy,p[1]+sin(a)*dx+cos(a)*dy,u,v)

    def flow(self,name,p,width,ink,alpha,seed=0):
        # Projected width cannot exceed the space between the two ends
        # of a just-born strip. Short strips would fold back on themselves.
        if name in ('Pressure','Slip','Froth','Spout'):
            distance=np.linalg.norm(np.diff(p,axis=0),axis=1).sum()
            if distance<1:return
            width=np.minimum(width,max(1,distance*(.76 if name=='Froth' else .55)))
        super().flow(name,p,width,ink,alpha,seed)

    def film(self,name,a,bottom,ink,alpha,edge=1,seed=0):
        # Sample the pressure front, luminous fluid and suspended droplets
        # at different speeds. Density is attached to the moving mesh.
        if name not in ('Slip','Pressure','Spout','Froth'):
            return super().film(name,a,bottom,ink,alpha,edge,seed)
        u=sample(len(a))
        p=.5*(a+bottom)
        h=.5*(bottom-a)
        t=self.t
        flow=gust(u,.83*t,seed+.38)
        wind=gust(u*.76,t*.57,seed+2.41)
        a=np.broadcast_to(alpha,u.shape)
        c=tones[ink]
        jet=name=='Spout'
        fire=name=='Pressure'
        wet=name=='Froth'
        # A pulse in the core travels faster than the outer shear.
        p+=h*(flow*(.073 if jet else .17))[:,None]
        h*=(1+flow*.095+wind*.074)[:,None]
        axis=sample(7)
        def layer(label,material,offset,uv,vt,color,opacity):
            xyz=p[:,None,:]+h[:,None,:]*np.asarray(offset)[...,None]
            self.page(label,material).grid(xyz[:,:,0],xyz[:,:,1],uv,vt,color,opacity)
        strength=a*unit(.68+.29*flow+.23*wind)
        def eddy(row,k,speed,width,tint,op,flip=1):
            # Different moving windows on the four local texture strips.
            # No wrapping across adjacent masks or seam across the plume.
            at=.21+.156*sin(speed*t+1.8*seed+k)
            x=unit(at+.57*u+.033*flow+.022*np.sin(24*u-.6*t+k))
            v=np.linspace(.055,.945,6)[None,:]
            if flip<0:v=1-v
            r=wind[:,None]*.14+flow[:,None]*.18
            off=(v*2-1)*width+r
            uv=x[:,None]+.019*np.sin((v+.21)*7+2*u[:,None]+.51*t+seed)
            vv=(row+v+.033*np.sin(13*u+.46*t+k)[:,None])/4
            fade=phase(u,0,.14)*(1-phase(u,.91,1))
            layer('Foil','Drift',off,np.clip(uv,.006,.994),vv,tint,(fade*a*op)[:,None])
        # Low-opacity pigment behind the actual material. The bevel does
        # not draw an outline. Break up its value with local velocity.
        off=[-1.25,-.72,-.35,0,.35,.72,1.25]
        layer('Strata','Flat',off,0,0,c[[0,1,2,2,1,1,0]],
            strength[:,None]*[0,.24,.46,.74,.55,.26,0])
        layer('Wake','Rill',off,(u*1.64+.038*wind-.087*t)[:,None],
            .08+axis[None,:]*.84+flow[:,None]*.067,
            c[[1,2,2,3,3,2,1]],a[:,None]*[0,.46,.73,.92,.64,.3,0])
        if jet:
            # The hot centre is much narrower than the shredded skin.
            # Filaments outside it trace cool shadow and warm refraction.
            eddy(2,1,.39,2.44,tones['violet'][3],.92)
            eddy(1,2,.53,1.75,c[3],1.2,-1)
            eddy(0,0,.31,1.41,c[4],unit(.38+.32*wind))
            eddy(3,4,.57,2.34,c[3],.94,-1)
            w=np.linalg.norm(h,axis=1)
            core=p.copy()
            core[:,1]+=wind*1.9+flow*.6
            # Optical depth rises in the shear, falls out as hot gas
            # separates. Preserve dark pockets even at the crest.
            pulse=unit(.52+.36*wind+.24*flow)
            z=(.97+w*.115)*(.91+.18*flow)
            depth=a*unit(.72+.26*wind)
            glow=np.array([-2.7,-1.5,-.66,0,.77,1.82,3.1])
            strip=core[:,None,:]+Y*(glow[None,:]*z[:,None])[...,None]
            self.page('Penumbra').grid(strip[:,:,0],strip[:,:,1],0,0,
                c[[1,2,3,4,3,2,1]],depth[:,None]*[0,.41,.81,.96,.86,.36,0])
            # Fold a moving window of plasma back through the core.
            layer('Laminar','Drift',np.linspace(-.85,.88,7),
                (.14+.73*u+.088*np.sin(.72*t+5*u))[:,None],
                .26+axis[None,:]*.224+.007*flow[:,None],c[[2,3,4,4,3,3,2]],
                a[:,None]*[0,.58,.91,.85,.72,.43,0])
            self.page('Heart').strip(0,*core.T,z*(.36+.59*pulse),c[4],a*unit(.42+.73*pulse))
        else:
            row=0 if wet else 1 if fire else 2
            eddy(row,1,.39,1.98,c[3],1.21)
            eddy(2 if wet or fire else 1,2,.47,1.39,c[3],.95,-1)
            eddy(3,3,.53,1.89,c[4],unit(.73+.35*flow))
            if wet or fire:
                eddy(row,4,.32,1.36,c[4],unit(.44+.28*wind),-1)
        if self.full:
            z=np.linalg.norm(h,axis=1)
            self.page('Diffusion','Plasma',2).strip(5,*p.T,5.4*z,c[2],.31*strength)

hits={'AstralBurst':'volt','Barb':'lime','HotChip':'fire','Dew':'pollen','Brine':'foam'}
def hit(name):
    def draw(m,t):
        c=hits[name]
        v=phase(t,-1,4)
        f=1-phase(t,1,8)
        u=sample(13)
        if name=='AstralBurst':
            for i in range(6):
                d=rot(i*2.44+.95)
                p=d*v*(51+39*abs(sin(i*1.94)))+X*19*v
                k=bend(O,p*.52+side(d)*6*v,p,u)
                b.band(m,k,19,'volt',f,i,'Foam')
                b.band(m,k,3.1,'moon',f,i,'Razor')
                if i%2:shard(m,p,d,12*f,3,'volt',f,i)
            m.flare(O,83*f,-.39,'moon')
        elif name=='Barb':
            for i in range(6):
                d=rot(-1.05+i*.41)
                p=d*(34+52*sin(i*15.8)**2)*v
                shard(m,p,d,(25+14*sin(i))*f,8,'leaf',f,i)
                beam(m,p*.23,p,3*f,c,f,'Razor',i)
            m.flare(O,53*f,.09,c)
        elif name=='HotChip':
            for i in range(7):
                d=rot(i*2.54+.2)
                p=d*(42+26*sin(i*13.2))*v+X*24*v
                b.band(m,bend(O,p*.4+side(d)*9*v,p,u),28,'coal',f,i,'Pressure')
                b.band(m,bend(O,p*.4+side(d)*8*v,p+d*21*v,u),6,'fire',f,i,'Comb')
                if i%2:beam(m,p*.61,p+d*18*v,2.5,'spark',f,'Razor',i)
            m.flare(O,87*f,0,c)
        elif name=='Brine':
            for i in [-1,1]:
                k=bend(O,V(37,-5*i)*v,V(26,i*40)*v,u)
                b.band(m,k,21,c,f,i,'Foam')
            m.flare(O,55*f,.33,c)
        else:
            for i in range(4):
                d=rot(i*1.48+.22)
                shard(m,d*v*32,d,19*f,7,'petal',f,i)
            m.flare(O,47*f,.19,c)
    return draw
contacts={n:(12,hit(n)) for n in hits}

def sources(n):
    if n in hits:
        for i in range(2 if n in ('Dew','Brine') else 4):
            a=(i*2.42+.41) if n not in ('Barb','HotChip') else (-1.17+.71*i)
            yield i%2,O,rot(a)*(5 if n=='Dew' else 11),hits[n],.55
    if n=='Twinfall':
        for h in range(1,7):
            q=b.pilot(h)
            d=q-b.pilot(h-1)
            yield h+5,q-X*14,d*.11+Y*(4*(-1)**h),'volt',.58
    if n=='Starwake':
        for h in range(1,8):
            q=V(b.reach(h),0)
            yield h+5,q-X*33,V(14,(-1)**h*8),'moon',.45
            yield h+5,b.tip('Twinfall',12+h),V(16,(-1)**h*3),'volt',.21
    if n=='Pinion':
        for i in [-1,1]:
            for t in (3,5,7):
                p=b.arrow(t,i)
                yield t+1,p-25*rot(b.direction(t,i)),(p-b.arrow(t-1,i))*.17,'lime',.51
    if n=='Redline':
        for t in (2,3,5):
            yield t,b.tip(n,t),V(8,-4 if t!=3 else 3),'spark',.42
    if n=='Slug':
        for t in (1,2,3,5,6,8):
            yield t,b.slug(t)-X*27,V(16,3.1*sin(4*t)),'fire',.36
    if n=='Needlewing':
        for j in (0,1):yield 10+12*j,b.seed(10+12*j,j),V(4,j*4-2),'pollen',.42
    if n=='Porpoise':
        for t in (14,16,18,20,22):
            p,a=b.orca(t)
            yield t,p-17*rot(a),(p-b.orca(t-1)[0])*.41,'foam',1.4

def particles(n):
    return [emitter(f'{c} release {i}',t,p,d,2,g,tones[c][3],7,2,False)
            for i,(t,p,d,c,g) in enumerate(sources(n)) if i%2==0]

def details(n,m,t):
    for i,(when,p,d,c,g) in enumerate(sources(n)):
        h=t-when
        if not 0<=h<11:continue
        if n in ('Brine','Porpoise'):
            spray(m,h,p,d,c,i+500,g)
        else:
            small=n in ('Needlewing','Dew')
            shed(m,h,p,d,c,3 if small else 5,260+i,g,9,2 if small else 5,.56 if small else .88)
        if n in ('HotChip','Redline'):
            mist(m,h,p,d*.64,'coal',i,92 if n=='HotChip' else 54,10,-.58,.72)
        if n=='AstralBurst':
            mist(m,h,p,d*.7,'volt',i,94,9,-.31,.75)
        if n=='HotChip':
            shed(m,h,p,d*.78,'spark',3,80+i,.58,7,5,.74)
        if n=='Starwake':
            mist(m,h,p,d*.94,'violet',i,74,7,-.55,.71)
        if n=='Pinion':
            mist(m,h,p,d*.54,'leaf',i,47,8,-.2,.56)
        if n=='Slug':
            mist(m,h,p,d*.43,'smoke',i,57,7,-.36,.48)
    if n in hits and n not in ('Dew','Brine'):
        m.page('ReflectedLight','Plasma',2).card(1,O,205,139,0,tones[hits[n]][2],.48*(1-phase(t,0,5)))
