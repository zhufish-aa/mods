"""Surface passes, articulated meshes, detached sparks and on-contact projects."""
from math import sin,cos
from pathlib import Path
import subprocess
import numpy as np
from Stage import V,rot,side,phase,unit
from motion import X,Y,O,sample,along,bend,bulge
from native import emitter
from art import tones,colors,shed,mist,fracture,gust
from rush import norm,beam,shard
import surface
import swings as b

tones.update(
    iron=colors('110e1e 3c2730 593d38 c27948 f6deab'),
    heat=colors('451329 9d2318 f14a0c ffa127 fff1b7'),
    wine=colors('29072c 730b32 cb0937 fc3650 ffd4a2'),
    blood=colors('530525 c70a2d fe3e52 ff8c7b fff3cd'),
    dawn=colors('501e28 b85b14 f9ab27 ffe485 fffbe7'),
    bone=colors('93592f d48a36 ffdfa1 fff5cd fffffa'),
    feather=colors('082339 106f89 17bfb9 7cfefa fcfff5'),
    gale=colors('09263b 0e586d 0a9697 59e1d9 fffdde'),
    star=colors('351076 8521c2 da42ef f990ff ffeaff'),
    night=colors('151048 4423a6 5b36d9 9669f9 dccaff'),
    snow=colors('343c9b 7269f3 9fcafa c3ebff ffffff'))

def setup(out,mode):
    surface.setup(out,mode)
    (out/'Texture/Axe.png').unlink()
    subprocess.run(['node',str(Path(__file__).with_name('import.cjs')),str(out/'Texture')],check=True)

class Paint(surface.Paint):
    def sprite(self,label,texture,p,a,width,height,x=.5,y=.5):
        u=np.array([[0,1]])
        v=u.T
        dx=(u-x)*width
        dy=(v-y)*height
        self.page(label,texture).grid(p[0]+cos(a)*dx-sin(a)*dy,p[1]+sin(a)*dx+cos(a)*dy,u,v)

    def bird(self,p,a,stroke,facing):
        # A folded elbow sweeps the primaries back. The feather tips reverse
        # one phase behind the wing root. A second, shorter wing sits behind it.
        u=sample(11)[None,:]
        v=sample(7)[:,None]
        for far in (True,False):
            reach=(.83 if far else 1.)*(.78+.22*abs(stroke))
            s=stroke+(.12 if far else 0)
            elbow=phase(abs(s),0,.76)
            dx=(u-.83)*65*reach+(v-.82)*(14*elbow-10)+(5 if far else 0)
            dy=(v-.82)*52*s-(1-u)*(2+6*elbow)+5*np.sin(self.t*.7+u*3)*(1-u)**2
            if far:dy=dy-8-6*elbow
            q=self.page('FarWing' if far else 'Primaries','Wing')
            q.grid(p[0]+facing*(cos(a)*dx-sin(a)*dy),p[1]+sin(a)*dx+cos(a)*dy,u,v,
                   (191,148,139) if far else (255,255,255))
            if far:self.sprite('Hawk','Bird',p,a*facing,79*facing,23.7,.58,.55)

    def film(self,name,a,b,ink,alpha,edge=1,seed=0):
        if name=='Link':
            self.page('Chain').grid(*np.stack([a,b],axis=1).transpose(2,0,1),0.,0.,tones[ink][2 if ink=='iron' else 3],alpha)
            return
        super().film(name,a,b,ink,alpha,edge,seed)
        if name not in ('Steel','Fire','Frost','Slash'):return
        w=np.linalg.norm(b-a,axis=1)
        if max(w)<24:return
        u=sample(len(w))
        # Broken grain travels from root to tip on the changing cross section.
        n=gust(u,self.t,seed+.38)
        fac=unit(.32+n*.8)
        k=along(a,b,.68+.18*n)
        self.page('Glints').strip(0,*k.T,np.minimum(2.9,.089*w)*fac,tones[ink][4],np.asarray(alpha)*.83)

hits={'Clang':'heat','Drain':'blood','Rayburst':'dawn','Stardrop':'star','Talon':'feather'}
def contact(name):
    def draw(m,t):
        ink=hits[name]
        f=1-phase(t,1,9)
        m.burst(O,t,ink,38 if name in ('Clang','Rayburst') else 28)
        if name=='Drain':
            v=rot(-1.18)
            beam(m,-v*41*f,v*49*phase(t,-1,3),13*f,'wine',f,'Steel')
            beam(m,-v*36*f,v*49*phase(t,-1,3),3*f,'bone',f)
        if name=='Rayburst':
            v=rot(.22)
            beam(m,-v*55*f,v*77*phase(t,-1,3),7*f,'bone',f)
        for j in range(8):
            v=rot(1.15*sin(4.571*j)-.54)*(6+7*sin(1.83*j)**2)
            p=v*(t+.38)*(1-.045*t)+Y*.36*t*t
            if name=='Clang':
                b.splinter(m,O,v,t,16,'iron','dawn',j)
            elif name=='Stardrop':
                shard(m,p,norm(v),18*f,7*f,'snow',f,j)
            elif name=='Talon':
                beam(m,p-v*1.6,p,5*f,'feather',f,'Squall')
            else:
                beam(m,p-v*2,p,4*f,ink,f,'Steel')
    return draw
contacts={name:(12,contact(name)) for name in hits}

def events(name):
    if name in hits:
        yield 0,O,V(8,-2),hits[name],.56
    if name=='Brimstone':
        for t in (6,8,10,13,15,17):
            yield t,b.ball(t),.15*(b.ball(t)-b.ball(t-1)),'heat',.61
        for j in range(4):yield 10,b.ball(10),rot(-2.95+j*.87)*12,'dawn',.83
    if name in b.hooks:
        i=b.hooks[name]
        for t in range(4,16 if i>=2 else 10,2):
            p=b.claw(t,i)
            yield t,p,(p-b.claw(t-.38,i))*.25,'blood',.48
    if name in b.swords:
        i=b.swords[name]
        for j in range([4,3,6][i]):
            t=b.start[i]+1+j
            p,q,g=b.fissure(t,i,j)
            yield t,p,(q-p)*.24,'dawn',.84
            yield t+2,b.fissure(t+2,i,j)[1],V(6,-7),'bone',.56
    if name in ('Bolide','Starfall'):
        for j in ([0] if name=='Bolide' else [0,-1,1]):
            for t in (3,6,8,10):
                p,_,d,_=b.comet(t+abs(j)*2,j)
                yield t+abs(j)*2,p,d*(3 if t<9 else -6),'star',.39
    if name=='Folio':yield 3,O,V(1,-7),'star',0
    if name=='Stooping':
        for t in (8,10,12,14,22,24,26,28):
            yield t,b.fly(t),.2*(b.fly(t)-b.fly(t-1)),'feather',.13

def particles(name):
    return [emitter(f'{ink} spray {j}',t,p,v,2.8,g,tones[ink][3],8,3,j%4==0)
            for j,(t,p,v,ink,g) in enumerate(events(name)) if j%2==0]
def details(name,m,t):
    for j,(k,p,v,ink,g) in enumerate(events(name)):
        h=t-k
        shed(m,h,p,v,ink,4,77+j,g,11,4 if name in hits else 3,1)
        if name=='Brimstone':
            mist(m,h,p,v*.35,'iron',j,76,11,-.3,.81)
            mist(m,h,p,v*.33,'heat',j+6,57,7,-.35,.64)
        if name in ('Starfall','Bolide'):
            mist(m,h,p,v*.42,'night',j,67,11,-.27,.54)
        if name in b.swords and ink=='dawn':
            mist(m,h,p,v*.28,'dawn',j,61,9,-.26,.39)
        if name in b.hooks:
            mist(m,h,p,v*.35,'wine',j,44,8,-.37,.39)
    if name in hits:fracture(m,O,t,hits[name],-.22,1 if name!='Talon' else .57)
    if name in ('Starfall','Bolide'):
        for j in ([0] if name=='Bolide' else [0,-1,1]):
            _,p,_,h=b.comet(t,j)
            if h>=0:fracture(m,p,h,'star',-.46,.83)
