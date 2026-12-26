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

# Separate depth from birth time. Vapour can't obscure the actual edge or
# the serpent's jaw, including on the first frame of a new attack.
layer_order=dict(Vapour=-5,Droplets=-4,Underside=-3,Undercurrent=-2,
    ReflectedLight=-1,Diffusion=1,Split=1,Ember=2,EdgeLight=3,Belly=4,Fangs=5,
    Guard=5,Crystal=5,Light=6,Flash=7,Snap=8,Spray=9)

tones.update(
    coal=colors('180d20 382033 663544 ad5342 f59b59'),
    lava=colors('300d21 901e26 e5490d ff9e39 fff5c6'),
    spark=colors('992120 f66215 ff9936 ffe59d fffffa'),
    mist=colors('132144 1e4873 328ccc 74d9fd f5fff4'),
    wind=colors('092a40 08676e 14a8a7 62f1e3 eafff8'),
    snow=colors('364db8 659cdf 98ddff d8fbff ffffff'),
    cobalt=colors('151950 3429aa 2e74fa 70e5ff f6ffff'),
    steel=colors('2b1848 43256c 775c95 9993dc dbc5fa'),
    shade=colors('180e35 452081 7a47da c194ff f9f3ff'),
    lilac=colors('5321b5 822ded bc7cff fad9ff fffffc'),
    moss=colors('032327 036158 09ad62 81f671 ffffba'),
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

    def flow(self,name,p,width,ink,alpha,seed=0):
        # A nearly stopped or turning edge cannot support a wide band.
        # Limit local thickness to the distance covered and remove cusps
        # before expanding the strip along its normals.
        if name in ('Comb','Foam','IceDust','Smoke'):
            arc=np.linalg.norm(np.gradient(p,axis=0),axis=1)
            if arc.sum()<2:return
            width=np.minimum(width,arc*len(p)*.49)
        super().flow(name,p,width,ink,alpha,seed)

    def film(self,name,a,b,ink,alpha,edge=1,seed=0):
        if name=='Split':
            self.page('Split').grid(*np.stack([a,b],axis=1).transpose(2,0,1),0,0,
                                    tones[ink][0],np.asarray(alpha)[:,None])
            return
        if name not in ('Plume','Comb','Foam','IceDust','Razor','Smoke'):
            return super().film(name,a,b,ink,alpha,edge,seed)
        s=sample(len(a))
        c=tones[ink]
        t=self.t
        alpha=np.broadcast_to(alpha,s.shape)
        if max(alpha)<.003:return
        j=seed*2.17
        n=gust(.64*s,t*.73,j)
        r=gust(.73*s,t*.65,j+.81)
        mid=along(a,b,.5)
        half=(b-a)*.5
        if name=='Razor':
            # A cut is legible on the cool side, but only the compressed
            # ridges burn white. Avoid parallel, constant-width outlines.
            w=2*np.linalg.norm(half,axis=1)
            z=unit(.67+.32*r)
            q=mid+half*(.32*n[:,None])
            self.page('Ember').strip(0,*q.T,w*(1.25+.47*n),c[3],alpha*z)
            self.page('EdgeLight').strip(0,*q.T,w*(.43+.19*r),c[4],alpha)
            if self.full:
                self.page('Diffusion','Plasma',2).strip(1,*q.T,8+w*5,c[2],alpha*.51)
            return
        # Coarser displacement carries the fluid. The smaller notches move
        # faster than the mesh. The hot edge tears through both.
        mid+=half*(n*.14)[:,None]
        half*=np.maximum(.22,1+.13*r+.05*np.sin(26*s-.69*t+j))[:,None]
        def sheet(cross):
            p=mid[:,None,:]+half[:,None,:]*np.array(cross)[None,:,None]
            return p[:,:,0],p[:,:,1]
        def mask(layer,texture,row,w,tint,power,reverse=False):
            stretch=.037*np.sin(6*s-.41*t+j)+.005*n
            uv=unit(s+stretch*bulge(s))
            if reverse:uv=1-uv
            self.page(layer,texture).grid(*sheet([-w,w]),uv[:,None],
                [.25*row+.006,.25*row+.242],tint,(alpha*power)[:,None])
        if name=='Smoke':
            mask('Vapour','Veins',2,1.39,c[1],.96)
        elif name in ('Foam','IceDust'):
            # Spray is not a filled gradient. Its droplets race ahead of
            # the veil. Crop two independent local masks along the section.
            ice=name=='IceDust'
            mask('Shreds','Fibers',3 if ice else 2,1.07,c[3],unit(.76+.28*n),seed%2)
            if not ice:
                mask('SprayLight','Veins',0,1.08,c[3],unit(.44+.19*r),True)
        else:
            hot=name=='Comb'
            a=alpha*unit(.78+.26*r)
            self.page('Underside').grid(*sheet([-1.03,-.59,.18,.63,1.11]),0,0,
                c[[0,1,2,3,0]],a[:,None]*[0,.47,.85,.63,0])
            # The Rill material advects its distortion map in local time.
            # Scroll lengthwise while sliding UVs inward at the tear.
            k=(s*1.34-.046*t+.035*n+j)[:,None]
            v=np.array([.09,.35,.61,.94])+(.064*r)[:,None]
            self.page('Undercurrent','Rill').grid(*sheet([-1.28,-.4,.35,1.19]),k,v,
                c[[1,2,3,1]],alpha[:,None]*[0,.75,.84,0])
            mask('Breakers','Veins',0 if hot else 1,1.36,c[3],.99)
            mask('Flecks','Fibers',0 if hot else 1,1.19,c[4],unit(.35+.23*n))

hits={'Scoria':'lava','Riposte':'shade','Venom':'moss','Gust':'wind','Splinterice':'cobalt'}
def contact(name):
    """The local x-axis is the direction of this particular collision.
    Only a confirmed hit can start this project. Do not time it to a dummy.
    """
    def draw(m,t):
        ink=hits[name]
        u=sample(13)
        h=phase(t,-1,3)
        f=1-phase(t,1,9)
        fast=1-phase(t,0,3.5)
        # Thin contact flash first. The debris and the pressure front have
        # longer, separate lives. Clamp the area of every repeated flash.
        weight={'Scoria':1.38,'Gust':.81,'Venom':.95,'Riposte':1.07,'Splinterice':1.08}[name]
        m.flare(O,weight*(39*f+57*fast),0,ink)
        if name=='Riposte':
            # A momentary incision along the actual incoming blade. A dark
            # negative and two pale splinter fans spring back from the slit.
            k=along(-X*(48+65*h),X*(41+97*h),u)
            m.flow('Razor',k,bulge(u)*12*fast,'lilac',fast)
            for s in [-1,1]:
                lip=k+Y*s*(8+21*h)*bulge(u)[:,None]
                m.film('Plume',lip,k,'steel',bulge(u)*f,seed=s)
                b.wake(m,lip,29,'lilac',f,s,'Foam')
        if name=='Scoria':
            # Bright forward splash and a lower, slower cloud of cinder.
            for j in range(4):
                a=(-.67,-.25,.11,.92)[j]
                v=rot(a)
                start=t-.36*j
                if start<0:continue
                z=phase(start,-1,6)
                tip=v*(33+z*(137 if j==1 else 62+29*sin(j)**2))+Y*.48*start**2
                k=bend(-v*9,v*63-side(v)*9,tip,u)
                b.wake(m,k,(36+72*z),'coal',f,j,'Smoke')
                b.wake(m,k,(51+39*z),'lava',f,j,'Foam')
                if j==1:
                    b.wake(m,k,19*f,'spark',f,j)
        if name=='Gust':
            # Air peels off both sides of the rising pressure front.
            for s in (-1,1):
                z=phase(t,-1,7)
                k=along(-X*8,V(113,s*91)*z,u)
                k+=Y*s*bulge(u)[:,None]*42*z
                b.wake(m,k,52,'wind',f,s,'Foam')
                b.wake(m,k,12,'snow',f,s)
        if name=='Venom':
            # A pair of curving sheets burst apart and then perforate.
            for s in (-1,1):
                p=O+Y*s*8
                k=bend(p,p+V(47,84*s)*h,p+V(119,38*s)*phase(t,-1,7),u)
                b.wake(m,k,72,'moss',f,s,'Foam')
                b.wake(m,k,27*f,'acid',f,s)
        for j in range(13):
            age=t-(j%5)*.49
            if age<0:continue
            v=rot(1.59*sin(j*2.16)+(.13 if j%4 else 2.6))*(8+13*cos(j*1.36)**2)
            d=norm(v)
            p=v*(age+.45)*(1-.044*age)+Y*.41*age*age
            z=1-phase(age,2,10)
            if name=='Venom':
                beam(m,p-v*(.57+z),p,(5+j%5)*z,'acid',z,'Razor',j)
                m.flare(p,12*z,0,'tooth')
            if name=='Scoria':
                b.fling(m,O,v,age,13+24*cos(j)**2,'coal' if j%3 else 'spark',j,.79)
            if name=='Splinterice':
                # Facets grow out of the wound then eject. The frozen
                # vapour carries through instead of popping out of existence.
                tip=p+v*1.7*phase(age,-1,3)
                size=phase(age,-1,2)*z
                if j%3==0:
                    b.wake(m,along(O,tip,u),54*size,'snow',z,j,'IceDust')
                shard(m,tip,d,(43+37*cos(j)**2)*size,17*size,'cobalt',z,j)
                beam(m,tip-v*3*size,tip,3.2*size,'snow',z)
            if name=='Riposte':
                shard(m,p,d,29*z,5*z,'lilac',z,j)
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
            mist(m,age,p,v*.29,'coal',i,63,9,-.27,.23)
            mist(m,age,p,v*.41,'lava',i+7,53,7,-.32,.39)
        if n in ('Revenant','Maelstrom','Serac','Sidewinder'):
            mist(m,age,p,v*.39,ink if ink!='snow' else 'cobalt',i,49,9,-.38,.26)
    if n in hits:
        ink=hits[n]
        weight=1.12 if n=='Scoria' else .79
        fracture(m,O,t,ink,-.29,weight)
        # The first few ticks light the impact neighbourhood only. Old
        # clouds drift away with the hit velocity, independent of the caster.
        c=tones[ink]
        power=1-phase(t,0,6)
        light=m.page('ReflectedLight','Plasma',2)
        light.card(1,O,343*weight,228*weight,0,c[2],.48*power)
        if n in ('Scoria','Splinterice'):
            # A tight shower opens behind the point of impact. It dies
            # before the next repeated hit and catches the light at offset.
            for j in range(3):
                at=t-j*.79
                v=(V(14,-9),V(21,3),V(-7,5))[j]
                hot='spark' if n=='Scoria' else 'snow'
                shed(m,at,O,v*weight,hot,8,911+j,1.1,9,10,.83)
                mist(m,at,O,v*.63,ink,j+4,121*weight,10,.22,.71)
        for j in range(4):
            v=rot(1.29*sin(j*8.3))*(8+7*cos(j*1.6)**2)
            mist(m,t-j*.44,O,v,'coal' if n=='Scoria' else ink,31+j,91*weight,11,.39,.32)
    if n in b.waves:
        i=b.waves.index(n)
        for j in range(1,t+1):
            if t-j>=10:continue
            z=.49+.32*sin(.65*j+i)
            p=b.windage(j,i,z)
            v=(p-b.windage(j-.36,i,z))*.52
            tangent=norm(p-b.windage(j,i,z-.03))
            v+=tangent*(7+9*cos(j*3.31)**2)
            shed(m,t-j,p,v,'spark',4,117+j,.57,10,8,.93)
            mist(m,t-j,p,v*.64,'lava',j,67,9,-.31,.22)
            # Hot dust keeps the speed of the working end, while heavier
            # pieces lag into the cavity and fall out of the plume.
            z=.51+.24*sin(.41*j)
            crest=b.windage(j,i,z)
            drift=norm(crest-b.windage(j,i,z-.018))
            v=(crest-b.windage(j-.36,i,z))*.61+drift*24
            shed(m,t-j,crest,v,'spark',5,301+j,.65,8,9,.88)
            if j>=3 and t-j<7:
                z=.13+.068*sin(j*2.4)
                p=b.windage(j,i,z)
                v=(p-b.windage(j-.27,i,z))*.82
                v-=norm(p-b.windage(j,i,z-.018))*10
                shed(m,t-j,p,v,'lava',5,504+j,.27,7,6,.73)
