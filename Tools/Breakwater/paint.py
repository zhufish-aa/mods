"""Surface-local flow. The white edge, dark backing and breaking foam are
separate editor layers. No damage flash is started by a release timeline."""
from math import sin,cos,pi
from pathlib import Path
import subprocess
import numpy as np
from Stage import V,rot,phase,unit,side
from motion import X,Y,O,sample,along,bend,curve,bulge
from art import colors,tones,gust,shed,spray,mist
from native import emitter
from rush import beam,shard,norm
from Tempest.paint import Paint as Base,layer_order as order
import art
import acts as b

tones.update(
    forge=colors('230e20 73202a d34819 ff9e39 fff9b2'),
    sun=colors('b42c18 ee5b0a ffb12c fff39a fffffa'),
    reef=colors('081635 123667 067e8a 1cedbc b7ffdf'),
    mint=colors('057897 0fad98 31e4ad bdffda f4ffff'),
    deep=colors('031036 102d79 0967a9 22d9eb affff4'),
    surf=colors('052f78 027ec4 0fbdea 7bf4f6 e2fff7'),
    spray=colors('0451a2 2dbecb 8eebf7 d4fffe ffffff'),
    fern=colors('081e28 13593e 37a955 a0f660 ffeeaf'),
    citron=colors('7a662b d3a53b f1eb74 f7ffc4 fffff3'),
    violet=colors('140b44 421689 8237d6 d086fa ffdaff'),
    quartz=colors('4221aa 9052e3 c88eff f7d8ff fffaff'))
layer_order=dict(order,Sheet=-4,Undertone=-3,Drift=-2,Barbs=1,Granulation=2,
    Curl=2,BladeLip=3,Glaive=4,Bubbles=4)
def setup(out,mode):
    art.setup(out,mode)
    subprocess.run(['node',str(Path(__file__).with_name('import.cjs')),str(out/'Texture')],check=True)

class Paint(Base):
    def film(self,name,a,b,ink,alpha,edge=1,seed=0):
        if name not in ('EdgeWash','Prism','Current'):
            return super().film(name,a,b,ink,alpha,edge,seed)
        water=name=='Current'
        glass=name=='Prism'
        c=tones[ink]
        t=self.t
        u=sample(len(a))
        w=bulge(u,.7)
        z=gust(u,t*.77,seed)
        n=gust(u*.73,t*.55,seed*2.48)
        q=gust(1.39*u,.86*t,seed+1.7)
        shear=phase(t,11,19) if water else 1.
        # Cavity grows on the trailing face. The leading silhouette follows
        # the real blade and is allowed to deviate only on the fluid layers.
        d=b-a
        a=a+d*(w*(.11*n+.07*z+.14*shear*q))[:,None]
        if water:
            a=a+d*(w*(-.06*n-.08*shear*q))[:,None]
            b=b+d*(w*(.06*z+.065*q))[:,None]
        def sheet(v):
            p=a[:,None,:]+(b-a)[:,None,:]*np.asarray(v)[...,None]
            return p[:,:,0],p[:,:,1]
        alpha=np.broadcast_to(alpha,u.shape)
        coverage=alpha*unit(.84+.24*n+.08*q)
        mask=alpha*unit(.74+.32*q+.14*z)
        ramp=[0,.13,.4,.74,.91,1]
        self.page('Sheet').grid(*sheet(ramp),0,0,c[[0,0,1,2,3,3]],
            coverage[:,None]*([0,.48,.91,.91,.74,0] if water else [0,.38,.79,.94,.83,.34]))
        # Let the refraction get carried by the pressure, then slow down at
        # the crest. Neither the foam nor the white specular uses this UV.
        flow=(u*(1.43 if water else 1.1)-t*(.064 if water else .089)+seed+.053*z)
        v=np.array([.05,.24,.58,.81,.95])[None,:]+(.08*q)[:,None]
        self.page('Drift','Rill').grid(*sheet([-.22,.18,.49,.76,1.15]),
            flow[:,None],v,c[[0,1,2,3,2]],mask[:,None]*[0,.68,.87,.97,0])
        s=unit(u+w*(.017*q+.036*np.cos(7*u-.42*t+seed)))
        if seed%2:s=1-s
        row=art.current if water else art.tongue if ink=='forge' else art.dust
        self.page('Granulation','Brushes').grid(*sheet([-.16,1.04]),s[:,None],row,
            c[3],(.82*mask)[:,None])
        if water:
            self.page('Bubbles','Brushes').grid(*sheet([.33,1.32]),(1-s)[:,None],art.foam,
                c[4],(alpha*unit(.43+.47*q))[:,None])
        for j in range(2):
            band=.69+.24*j+(.19-.11*j)*np.sin(11*u-.5*t+j+seed)+.047*z
            k=along(a,b,band)
            power=unit(.52+q*.49+n*.23)
            self.page('BladeLip').strip(0,*k.T,(1.7+1.7*j)*power*w,c[j+3],alpha*.83)
        if self.full:
            self.page('Diffusion','Plasma',2).strip(5,*b.T,(49 if water else 34)*w,c[2],.34*mask)

hits=dict(Cleave='sun',Grind='mint',Foamshock='surf',Splitwood='citron',Starcrack='quartz')
def hit(name):
    def action(m,t):
        c=hits[name]
        f=1-phase(t,1,8)
        v=phase(t,-1,4)
        snap=1-phase(t,0,3)
        u=sample(15)
        m.flare(O,83*snap+43*f,0,c)
        if name=='Cleave':
            d=rot(-.41)
            beam(m,-d*73*v,d*156*v,16*f,'forge',f,'Comb')
            beam(m,-d*58*v,d*145*v,6*f,'sun',f,'Razor')
            for i in range(6):
                e=rot((i*2.413)%6.28)
                p=e*(64+54*sin(i*2.3)**2)*v
                k=bend(O,p*.44+side(e)*19,p,u)
                b.line(m,k,39,'forge',f,i,'Foam')
                beam(m,p*.27,p,4*f,'sun',f,'Razor')
        elif name=='Grind':
            for j in [-1,1]:
                k=bend(-X*46,X*37,V(77,53*j)*v,u)
                b.line(m,k,23,'mint',f,j,'Foam')
            beam(m,V(-50,42),V(89,-75),3.1*f,c,f,'Razor')
        elif name=='Foamshock':
            for j in [-1,1]:
                p=V(11,89*j)*v
                k=bend(V(-34,-14*j),V(39,23*j),p,u)
                b.line(m,k,48,'surf',f,j,'Foam')
                b.line(m,k,16,'spray',f,j,'Comb')
        elif name=='Splitwood':
            for i in range(6):
                d=rot(i*.55-1.24)
                q=d*(18+53*sin(i*5)**2)*v
                shard(m,q,d,29*f,9*f,'fern' if i%2 else 'citron',f,i)
        else:
            # The front bevel ruptures into cold hard chips on the exit side.
            for j in range(8):
                d=rot(2.39*j)
                p=d*(48+39*cos(j*1.4)**2)*(1-(1-phase(t,-2,9))**3)+X*v*35
                shard(m,p,rot(.19*t+j*1.9),37*f,16*f,'violet' if j%2 else 'quartz',f,j)
            beam(m,-X*66,X*146,5*f,c,f,'Razor')
    return action
contacts={n:(12,hit(n)) for n in hits}

def sources(n):
    if n in hits:
        for i,a in enumerate((-.83,.69,2.89)):
            yield i,O,rot(a)*(15 if n in ('Cleave','Starcrack') else 8),hits[n],.62
    elif n in b.windows:
        for start,end in b.windows[n]:
            for t in range(start+2,end,2):
                p=b.tip(n,t)
                yield t,p,(p-b.tip(n,t-.51))*.28,'sun' if n in b.sword else 'mint',.6
    elif n=='Lunge':
        for t in (9,11):yield t,b.spear(t),V(14,-5 if t==9 else 6),'sun',.64
    elif n=='Sunblade':
        for j in range(12):
            t=j+1
            s=.5+.392*sin(2.37*j)
            p=b.crest(t,s)
            yield t,p,(p-b.crest(t-1,s))*.18+Y*(s-.5)*27,'sun',.38
    elif n=='Wheelride':
        for t in (2,5,7,9,12):
            yield t,b.hub(t),(b.hub(t)-b.hub(t-1))*.21,'mint',.27
    elif n=='Geyser':
        for j in [-1,1]:
            for t in (4,6,8):
                yield t,b.tide(t,j),.45*(b.tide(t,j)-b.tide(t-1,j))+V(0,-9),'surf',1.33
            for i in range(6):
                t=10+i*2+(j==1)
                p=b.spout(t,sample(9))[-1]
                d=p-b.spout(t-1,sample(9))[-1]
                yield t,p+X*j*23,d*.32+V(j*(9+9*cos(i*4)**2),-8+6*sin(i)),'spray',2.31
    elif n=='Flechette':
        for j in [-1,0,1]:yield 4,b.bolt(4),V(14,j*11),'citron',.49
    elif n=='Prism':
        for t in (2,4,6,8,10):
            yield t,b.arrow(t)-X*54,V(18,-9 if t%4 else 9),'quartz',.35
    elif n in ('Arbalest','Longdraw'):
        t=4 if n=='Arbalest' else 5
        yield t,b.tip(n,t),V(11,-4),'citron' if t==4 else 'quartz',.41
def particles(n):
    return [emitter(f'{c} breakaway {i}',t,p,d,3,g,tones[c][3],8,3,i%4==0)
            for i,(t,p,d,c,g) in enumerate(sources(n)) if i%2==0]

def details(n,m,t):
    for i,(when,p,d,c,g) in enumerate(sources(n)):
        h=t-when
        if not 0<=h<13:continue
        if n=='Geyser':
            spray(m,h,p,d,c,i+671,g)
            mist(m,h,p,d*.47,'surf',i,82,11,1.25,.58)
        else:
            shed(m,h,p,d,c,5,432+i,g,10,6,.91)
        if n=='Sunblade':
            mist(m,h,p,d*.55,'forge',i,87,10,-.32,.55)
        if n in hits:
            mist(m,h,p,d*.44,'forge' if n=='Cleave' else c,i,88,9,.08,.58)
            shed(m,h,p,d*1.31,c,6,813+i,.83,10,10,.94)
    if n in hits:
        m.page('ReflectedLight','Plasma',2).card(1,O,244,156,0,tones[hits[n]][2],.52*(1-phase(t,0,6)))
