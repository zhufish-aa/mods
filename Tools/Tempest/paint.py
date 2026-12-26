"""Materials, articulated models, native emitter sources and impact cuts."""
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
import acts as b

tones.update(
    coal=colors('180d20 382033 663544 ad5342 f59b59'),
    lava=colors('350b1f 8c111f e73213 ff8328 fff1aa'),
    spark=colors('86252b ee5008 ffa816 ffe585 fffff4'),
    mist=colors('132144 1e4873 328ccc 74d9fd f5fff4'),
    wind=colors('092a40 08676e 14a8a7 62f1e3 eafff8'),
    snow=colors('364db8 659cdf 98ddff d8fbff ffffff'),
    cobalt=colors('151950 3429aa 2e74fa 70e5ff f6ffff'),
    steel=colors('2b1848 43256c 775c95 9993dc dbc5fa'),
    shade=colors('240844 4e147d 9931ed dd87fa ffe7ff'),
    lilac=colors('5321b5 822ded bc7cff fad9ff fffffc'),
    moss=colors('042529 03513e 059153 8de031 ffff8e'),
    acid=colors('155526 23a746 74ea27 d5ff6e fffffa'),
    tooth=colors('965620 db8e33 fbc64d fff3b5 ffffff'))

def setup(out,mode):
    surface.setup(out,mode)
    (out/'Texture/Axe.png').unlink()
    subprocess.run(['node',str(Path(__file__).with_name('import.cjs')),str(out/'Texture')],check=True)

class Paint(surface.Paint):
    def rigid(self,label,texture,p,a,w,h,x=.5,y=.5,rgb=(255,255,255),alpha=1):
        u=np.array([[0,1]])
        v=u.T
        dx=(u-x)*w
        dy=(v-y)*h
        self.page(label,texture).grid(p[0]+cos(a)*dx-sin(a)*dy,p[1]+sin(a)*dx+cos(a)*dy,u,v,rgb,alpha)

    def viper(self,p,a,k,gape):
        # The UV distance down the spine is measured by arc length so scales
        # keep a uniform pitch as the bends run into the trailing section.
        lengths=np.r_[0,np.cumsum(np.linalg.norm(np.diff(k,axis=0),axis=1))]
        u=lengths[:,None]/lengths[-1]
        v=sample(5)[None,:]
        tangent=np.gradient(k,axis=0)
        s=np.stack([-tangent[:,1],tangent[:,0]],axis=1)/np.maximum(.01,np.linalg.norm(tangent,axis=1)[:,None])
        skin=k[:,None,:]+s[:,None,:]*((v-.51)*23)[:,:,None]
        self.page('Belly','Scales').grid(*skin.transpose(2,0,1),u,v)
        # The lower jaw hinges at the back of the mouth. The crown keeps
        # its volume and a separate compression runs up the neck on recoil.
        u=sample(18)[None,:]
        v=sample(15)[:,None]
        jaw=phase(u,.41,.85)*phase(v,.46,.93)*(1-gape)
        dx=(u-.106)*65+jaw*3
        dy=(v-.77)*43-jaw*14
        self.page('Fangs','Cobra').grid(p[0]+cos(a)*dx-sin(a)*dy,p[1]+sin(a)*dx+cos(a)*dy,u,v)

    def film(self,name,a,b,ink,alpha,edge=1,seed=0):
        # Secondary streamers only need one textured strip. Leave the
        # time-distorted material and plasma halo on the main cutting edge.
        if name in ('Curl','Cinder'):
            s=sample(len(a))
            n=gust(s,self.t,.37+seed)
            c=tones[ink]
            mid=along(a,b,.5+.23*n)
            k=np.stack([a,mid,b],axis=1)
            tint=c[[1,3,2]]
            self.page('Ridges','Strokes').grid(*k.transpose(2,0,1),unit(s+.062*n)[:,None],
                [.29,.373,.465] if name=='Curl' else [.54,.62,.7],tint,
                np.asarray(alpha)[...,None]*[.26,1,.53])
            self.page('Crest').strip(0,*mid.T,bulge(s)*(1.37+1.3*n),c[3],alpha)
            return
        super().film(name,a,b,ink,alpha,edge,seed)
        if name not in ('Slash','Frost','Fire','Squall'):return
        w=np.linalg.norm(b-a,axis=1)
        if max(w)<17:return
        u=sample(len(w))
        n=gust(u,self.t,.37+seed)
        k=along(a,b,.6+.24*n)
        self.page('Facet').strip(0,*k.T,np.minimum(2.9,.082*w)*unit(.47+.74*n),
                                tones[ink][4],np.asarray(alpha)*.93)

hits={'Scoria':'lava','Riposte':'shade','Venom':'moss','Gust':'wind','Splinterice':'cobalt'}
def contact(name):
    def draw(m,t):
        ink=hits[name]
        f=1-phase(t,1,9)
        m.burst(O,t,ink,45 if name=='Scoria' else 28)
        if name=='Riposte':
            beam(m,-X*33*f,X*72*phase(t,-2,3),10*f,'shade',1,'Steel')
            beam(m,-X*33*f,X*72*phase(t,-2,3),3*f,'lilac',1)
        for j in range(9):
            v=rot(-1.93+.46*j+.25*sin(6*j))*(8+7*cos(j*5.8)**2)
            p=v*(t+.2)*(1-.045*t)+Y*.27*t*t
            if name=='Gust':
                u=sample(12)
                s=phase(t,-2,4)*u+phase(t,3,10)*(1-u)
                k=bend(O,v*3+side(v)*2,v*5,s)
                m.flow('Squall',k,11*f*bulge(u),'wind',f,j)
            if name=='Venom':
                beam(m,p-v*.69,p,(4+j%4)*f,'acid',f,'Squall',j)
                m.flare(p,7*f,0,'tooth')
            if name in ('Scoria','Splinterice'):
                b.fling(m,O,v,t,14+11*cos(j)**2,'coal' if name=='Scoria' else 'cobalt',j,.52)
            if name=='Riposte':shard(m,p,norm(v),18*f,4*f,'lilac',f,j)
    return draw
contacts={name:(12,contact(name)) for name in hits}

def events(n):
    if n in hits:yield 0,O,V(8,-1),hits[n],.55
    elif n in b.great:
        g=[8,8,12][b.great.index(n)]
        for t in range(g-3,g+2):
            p=b.point(n,t)
            yield t,p,(p-b.point(n,t-.36))*.35,'spark',.55
    elif n in b.waves:
        i=b.waves.index(n)
        for j in range(7):
            t=2+j*3
            z=.52+.33*sin(2.4*j)
            p=b.crest(t,i,z)
            yield t,p,(p-b.crest(t-.3,i,z))*.51+V(0,4*cos(j*2.2)),'lava',.22
    elif n=='Revenant':
        for t in (8,10,12,25,27,29):
            p,a=b.rapier(t)
            yield t,p,.28*(p-b.rapier(t-1)[0]),'shade',.32
    elif n=='Sidewinder':
        for t in (10,12,14,16):
            p,a,_=b.viper(t)
            yield t,p+rot(a)*41,.33*(p-b.viper(t-1)[0]),'acid',.46
    elif n=='Maelstrom':
        for j in range(8):
            t=4+j*2
            s=.33+.29*sin(j*.61)
            p=b.whirl(t,s)
            yield t,p,(p-b.whirl(t-.37,s-.01))*.56-Y*7,'wind',-.27
    elif n=='Serac':
        for j in range(3):
            for t in (5+6*j,7+6*j):
                p,d,_=b.needle(t,j)
                yield t,p,d*8,'snow',.24
    elif n=='Zephyr':yield 6,b.point(n,6),V(9,-4),'wind',-.15

def particles(n):
    return [emitter(f'{ink} fragments {i}',t,p,v,2.6,g,tones[ink][3],8,3,i%3==0)
            for i,(t,p,v,ink,g) in enumerate(events(n)) if i%2==0]

def details(n,m,t):
    for i,(tick,p,v,ink,g) in enumerate(events(n)):
        age=t-tick
        shed(m,age,p,v,ink,4,731+i,g,10,4 if n in hits else 3,1)
        if n in b.great:
            mist(m,age,p,v*.29,'coal',i,83,10,-.27,.77)
            mist(m,age,p,v*.41,'lava',i+7,55,7,-.32,.51)
        if n in ('Revenant','Maelstrom','Serac','Sidewinder'):
            mist(m,age,p,v*.39,ink if ink!='snow' else 'cobalt',i,69,10,-.38,.51)
    if n in hits:fracture(m,O,t,hits[n],-.47,.96 if n=='Scoria' else .63)
