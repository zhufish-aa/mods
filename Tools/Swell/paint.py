"""Swell / Effekseer. A swept blade, collapsing rail current, articulated familiars."""
from math import sin,cos,pi,tau
import subprocess
from pathlib import Path
import numpy as np
from Stage import V,rot,side,unit,phase
from motion import X,Y,O,sample,along,bend,bulge
from native import emitter
from rush import norm,beam,shard
from art import tones,colors,shed,gust
from Tempest.paint import Paint as Base,layer_order as order
import art
import acts as b

layer_order=dict(order,Depth=-4,VaporBody=-4,VaporRim=-3,Suspension=-3,Refraction=-2,
                 Cathode=-2,Tunnel=-1,Fringe=3,Specular=5,Slivers=-1,Stratus=-3,MillScale=0,
                 Alloy=-3,Slip=-2,Engraving=-1,Scurf=0,Wash=1,Spine=3,
                 Rear=1,Silk=2,Lamp=4,Vanes=5,Engine=5,Knuckle=6,Hood=6)
tones.update(
    silver=colors('171b40 374b92 6888da beddff fdfcff'),
    wine=colors('200c25 671533 c52639 ff822e ffe9a7'),
    brass=colors('2b0d22 92152b f35015 ffb739 fffbe0'),
    sun=colors('873716 f69826 ffcd46 ffe98b fffef1'),
    pearl=colors('15153c 46429b 749ffe b7e5ff fffaff'),
    ion=colors('080f43 182db6 2577f1 3cf2ff eeffff'),
    fire=colors('4d123a a82133 f05120 ffbe3c fffbd4'),
    honey=colors('501638 aa341c ff8d14 ffd049 fffaca'),
    lagoon=colors('072149 0d5898 12bbe8 71edf9 ebffff'))

def setup(out,mode):
    art.setup(out,mode)
    subprocess.run(['node',str(Path(__file__).with_name('import.cjs')),str(out/'Texture')],check=True)

class Paint(Base):
    def moth(self,p,a,idle):
        beat=self.t*tau/(8 if idle else 7.4)
        d=rot(a)
        self.rigid('Lamp','Lamp',p,a,26,20,.52,.54)
        # Wing root pivots on the thorax. Lag the outer span through the
        # downstroke and turn the far wing before the near wing.
        for i in (0,1):
            v=sample(6)[:,None]
            u=sample(13)[None,:]
            z=beat+.79*i
            beta=a+1.51+.83*cos(z)+.31*i
            dx=-(u-.04)*(21-5*sin(z))
            dy=(v-.96)*(12+6*cos(z)) + 3*u*u*sin(z-.87)
            base=p+d*(2+2*i)-side(d)*2
            self.page('Rear' if i else 'Vanes','Vanes').grid(
                base[0]+dx*cos(beta)-dy*sin(beta),base[1]+dx*sin(beta)+dy*cos(beta),
                u,v,(151,106,72) if i else (255,255,255))
        self.flare(p-d*9+Y*3,8+2*sin(beat),0,'honey')

    def piston(self,p,a,q):
        left,right=p+Y*6,q-X*7
        d=norm(right-left)
        length=np.linalg.norm(right-left)
        self.rigid('Engine','Engine',p,a,29,26,.52,.5)
        # Each section slides out of its parent. The piston ends behind
        # the knuckle, never in front of the silhouette.
        for i,(frac,w,c) in enumerate(((1,5,'pearl'),(.68,8,'brass'),(.4,10,'brass'))):
            mid=left+d*(length*frac)
            v=side(d)*w*.5
            k=along(left,mid,sample(4))
            zy=k[:,None,:]+v*np.array([-1,-.52,.16,.58,1])[None,:,None]
            color=np.array([[23,12,25],[97,66,56],[222,143,66],[255,224,155],[51,27,28]]) if i else tones[c]
            self.page('Ram').grid(*zy.transpose(2,0,1),0,0,color[[0,3,2,1,0]],1)
            rim=np.linspace(mid-d*3,mid+d,3)[:,None,:]+v*np.array([-1.23,-.6,.12,.9,1.23])[None,:,None]
            self.page('Ram').grid(*rim.transpose(2,0,1),0,0,[(14,8,22),(255,204,112),(109,65,47),(53,29,33),(23,12,24)],1)
        self.rigid('Knuckle','Knuckle',q,a*.82,30,16,.55,.56)

    def bell(self,p,a,s,idle):
        u=sample(19)[None,:]
        v=sample(8)[:,None]
        z=self.t*tau/(32 if idle else 42)
        # Contract the rim first. Tentacles are carried by the rim but
        # their tips follow the previous phase of the pulse.
        width=36+8*s
        dx=(u-.5)*width*(.91+.15*v)
        dy=(v-.5)*(22-6*s)+v*v*np.sin(9*u+2*z)*1.1
        self.page('Hood','Hood').grid(p[0]+cos(a)*dx-sin(a)*dy,p[1]+sin(a)*dx+cos(a)*dy,u,v)
        for i in (-1,0,1):
            root=p+V(i*width*.27,5)
            x=root[0]+u*(7*i+5*np.sin(6*u-2*z+i)+6*sin(z))
            y=root[1]+u*(29-6*abs(i)+4*np.cos(2*z-u*3+i))+(v-.5)*2
            x=x-(v-.5)*(8-2*u)
            self.page('Silk','Silk').grid(x,y,u,v,(171,209,255) if i==0 else (255,255,255))

    def scatter(self,p,width,tint,power):
        # A strip spanning a radius of curvature folds its own UVs back
        # on themselves. Diffuse at samples of the spine in world space
        # so reflected light can never turn into a fan of bright triangles.
        if not self.full:return
        density=np.broadcast_to(power,width.shape)
        for k in np.linspace(1,len(p)-2,min(6,len(p)-2)).astype(int):
            if density[k]<.008 or width[k]<3:continue
            size=width[k]
            self.page('Diffusion','Plasma',2).card(1,p[k],size,size,0,tint,density[k])

    def drop(self,p,pts,d,r,stretch,f):
        # Glossy beads have a blue shadow, a refracted foot and one sun glint.
        c=tones['lagoon']
        light=np.array([.6,.9,1,.98,.95,.89,.49])
        self.page('Drops').grid(*pts.transpose(2,0,1),0,0,c[[2,3,2,1,2,3,3]],light*f)
        if r>1.15:
            self.page('BeadGlint','Plasma').card(1,p-V(.27,.37)*r,1.65*r,1.54*r,0,c[4],f)

    def liquid(self,name,a,bottom,ink,alpha,seed):
        # Lightweight deformed skins. The thickness pass absorbs the scene,
        # the opposite UV flow only catches on the moving folds. No outline.
        t=self.t
        u=sample(len(a))
        v=sample(9)[None,:]
        c=tones[ink]
        p=(a+bottom)*.5
        h=bottom-p
        z=seed*1.76
        fog=name=='VapourJet'
        water=name in ('Jet','Splash')
        arc=name=='Channel'
        amber=name=='Pollen'
        n=gust(.63*u,.83*t,z)
        r=gust(.93*u,.67*t,1.2+z)
        width=np.linalg.norm(h,axis=1)
        f=np.broadcast_to(alpha,u.shape)*bulge(u,.35)
        if max(f)<.003:return
        def skin(label,row,spread,offset,tint,power,speed,rev=False):
            # Distinct flow and scale on the two sides of the same fold.
            y=2*v-1
            jitter=.06*np.sin(7*u[:,None]+3*v-t*.52+row*3)
            w=(spread*(1+.11*n+.085*r))[:,None]
            grid=p[:,None,:]+h[:,None,:]*(w*(y+jitter)+offset+(.12*n)[:,None])[...,None]
            x=.175+.65*u+.115*cos(t*speed+z+row)+.031*r
            x=np.clip(x[:,None]+.073*y*jitter+.04*np.sin(v*6+u[:,None]*10-speed*t),.003,.997)
            tex=np.clip(v+.052*n[:,None]+jitter,.012,.985)
            if rev:tex=1-tex
            self.page(label,'Fluids').grid(*grid.transpose(2,0,1),1-x if rev else x,(row+tex)/4,tint,
                (f*power)[:,None]*[0,.64,.91,1,1,1,.95,.72,0])
        if fog:
            skin('VaporBody',3,1.54,0,c[[0,1,2,2,2,2,1,1,0]],.91,.23)
            skin('VaporRim',3,1.24,.04,c[4],(.52+.19*r),.19,True)
            return
        if water:
            # A transparent centre with two different transmission bands.
            # Keep the brightest values on the compressed front of the jet.
            jet=name=='Jet'
            front=unit((u-.38)*1.9) if jet else .54
            self.page('Volume').grid(*(p[:,None,:]+h[:,None,:]*(2*v-1)[...,None]).transpose(2,0,1),
                0,0,c[[2,3,2,1,1,1,2,3,2]],f[:,None]*[0,.83,.95,.84,.7,.82,.9,.76,0])
            skin('Depth',0,1.25,0,c[[1,1,2,2,2,1,1,2,1]],1.15,.24)
            skin('Suspension',0,.95,-.13,c[[2,2,3,3,3,2,2,2,1]],1.12,.35,True)
            skin('Refraction',1,1.07,.04,c[[2,3,3,4,3,3,3,3,2]],.62+.58*front,.26)
            skin('Fringe',1,1.1,.02,c[4],unit(.45+.27*r+.49*front),.47,True)
        elif amber:
            skin('Depth',0,1.47,.04,c[1],1.0,.18)
            skin('Suspension',0,.94,.19,c[[1,1,2,2,3,3,3,2,1]],1.62,.22,True)
            skin('Fringe',2,1.21,0,c[4],unit(.59+.4*r),.27)
        elif arc:
            skin('Depth',2,1.88,0,c[1],.85,.36)
            skin('Cathode',2,1.6,-.18,c[[1,2,3,2,1,1,2,3,2]],1.55,.56,True)
            self.page('Tunnel').strip(0,*p.T,width*.66,c[0],f*.87)
            skin('Fringe',2,1.1,0,c[3],unit(.39+.27*n+.33*r),.56)
        else:
            skin('Depth',0,1.23,0,c[1],1.22,.21)
            skin('Slivers',2,1.21,0,c[[0,1,2,1,2,2,3,2,0]],1.41,.35)
            skin('Fringe',2,1.35,-.11,c[3],unit(.61+.37*r),.28,True)
        if not water or name=='Jet':self.scatter(p,(3 if water else 5)*width,c[2],f*(.18 if water else .22))

    def film(self,name,a,bottom,ink,alpha,edge=1,seed=0):
        if name=='Slipstream':
            # The detached pressure wave has its own pale mist behind it.
            u=sample(len(a))
            v=sample(7)[None,:]
            frame=.19*self.t+seed
            x=.12+.7*u+.10*cos(frame)
            y=(3+.08+.84*v+.04*gust(u,self.t*.46,seed)[:,None])/4
            q=a[:,None,:]+(bottom-a)[:,None,:]*v[...,None]
            self.page('Stratus','Fluids').grid(*q.transpose(2,0,1),x[:,None],y,
                 tones[ink][3],(alpha*bulge(u,.43))[:,None]*[0,.39,.77,1,.86,.49,0])
            return
        if name in ('Jet','Splash','Channel','Pollen','VapourJet','Slag'):
            return self.liquid(name,a,bottom,ink,alpha,seed)
        if name not in ('Cutting','Curl','Shear','Furnace','Foamwall'):
            return super().film(name,a,bottom,ink,alpha,edge,seed)
        t=self.t
        u=sample(len(a))
        v=sample(8)[None,:]
        f=np.broadcast_to(alpha,u.shape)
        c=tones[ink]
        s=seed*1.39
        flow=gust(u,.89*t,s)
        wind=gust(.76*u,.68*t,s+1.7)
        swept=name in ('Cutting','Curl')
        wet=name=='Foamwall'
        p=along(a,bottom,.5)
        h=(bottom-a)*.5
        # Keep the hard cutting edge registered to the sampled blade.
        # The trailing surface is free to shred. The wall of spray has
        # no polished side and breaks in both directions.
        if swept:
            p-=h*(.15*flow+.12*wind)[:,None]
            h=bottom-p
        else:
            p+=h*(.13*flow)[:,None]
            h*=(1+.16*wind+.095*flow)[:,None]
        def layer(label,mat,across,x,y,tint,opacity,blend=1):
            mesh=p[:,None,:]+h[:,None,:]*np.asarray(across)[...,None]
            self.page(label,mat,blend).grid(mesh[:,:,0],mesh[:,:,1],x,y,tint,opacity)
        hot=unit(.7+.28*flow+.26*wind)
        def trace(label,mat,row,w,velocity,tint,strength,shift=0,flip=False):
            z=.203+.166*cos(velocity*t+row+s)
            x=(z+.59*u+.029*flow)[:,None]+.032*np.sin(v*7+u[:,None]*9-velocity*t)
            y=(row+.066+.872*v+.044*wind[:,None])/4
            y=np.clip(y,(row+.012)/4,(row+.988)/4)
            offset=(2*v-1)*w+shift+(.13*flow)[:,None]
            layer(label,mat,offset,1-x if flip else x,y,tint,(f*strength*bulge(u,.32))[:,None])
        if swept:
            # Only a fine band around the reflected ridge is opaque.
            # Over most of its width this surface can transmit the scene.
            cross=[-1.13,-.81,-.34,.14,.58,.81,.95,1.02]
            density=f*bulge(u,.45)*(.57+.42*hot)
            layer('Alloy','Flat',cross,0,0,c[[0,1,1,2,2,3,4,2]],
                  density[:,None]*[0,.03,.09,.16,.36,.68,.97,0])
            layer('Slip','Rill',cross,(u*1.1-.043*t+wind*.04)[:,None],v*.84+.08+.059*flow[:,None],
                  c[[0,1,1,2,2,3,3,4]],density[:,None]*[0,.13,.27,.47,.66,.82,.89,0])
            trace('Undercurrent','Fluids',3,1.41,.16,c[2],.48,-.22,True)
            trace('MillScale','Fluids',2,1.02,.31,c[3],.69,.21)
            trace('Wash','Veins',0,.52,.34,c[4],hot*.81,.54)
            self.page('Spine').strip(0,*bottom.T,2.3*bulge(u,.34),c[4],f*unit(.56+.47*flow))
        else:
            opacity=(f*(.59+.41*hot))[:,None]
            cross=[-1.16,-.88,-.49,-.1,.21,.57,.85,1.14]
            layer('Alloy','Flat',cross,0,0,c[[0,1,1,2,2,1,0,0]],
                  opacity*[0,.28,.65,.87,.79,.59,.35,0])
            layer('Slip','Rill',cross,(u*1.6-t*.086+.05*wind)[:,None],v*.83+.08+.041*flow[:,None],
                  c[[1,2,3,2,3,3,2,0]],opacity*[0,.36,.87,.91,.93,.85,.4,0])
            trace('Scurf','Drift',0 if wet else 1 if name=='Furnace' else 2,1.83,.44,c[3],1.13)
            trace('Engraving','Fibers',2 if wet else 0,1.24,.59,c[3],.97,.24,True)
            trace('Scurf','Drift',3,2.03,.39,c[4],hot,-.12,True)
            if ink=='ion':trace('Wash','Veins',3,2.45,.58,c[4],1.09)
            if wet:trace('Wash','Veins',1,1.53,.48,c[4],1.07)
        self.scatter(p,3.8*np.linalg.norm(h,axis=1),c[2],.21*f*hot)

hits={'Tinsel':'brass','Ionspall':'ion','Cinderpop':'honey','Clangor':'fire','Splume':'lagoon'}

def hit(n):
    def draw(m,t):
        c=hits[n]
        f=1-phase(t,1,7)
        s=phase(t,-1,4)
        u=sample(14)
        if n=='Tinsel':
            d=rot(-.84)
            beam(m,-d*71*s,d*82*s,11*f,c,f,'Comb')
            beam(m,-d*58*s,d*89*s,3*f,'sun',f,'Razor')
            for i in range(4):
                q=rot(i*1.62-.68)
                p=q*(36+44*sin(i*3.52)**2)*s+X*21*s
                shard(m,p,q,29*f,6,c,f,i)
        if n=='Ionspall':
            for i,d in enumerate((V(.46,-1),V(1,.58),V(.17,.74))):
                p=d*(44+i*10)*s+X*18*s
                q=along(O,p,u)+side(d)*(np.sin(u*17.7+t)*bulge(u)*6)[:,None]
                b.stroke(m,q,6,c,f,i,'Comb')
                b.stroke(m,q,1.4,'pearl',f,i,'Razor')
            beam(m,-X*45,X*86,4*f,c,f,'Razor')
        if n=='Cinderpop':
            # Two billows of amber pollen on the same rising updraft.
            for i in (-1,1):
                g=phase(t,-1,6)
                start=V(-15*g,5*g-1.2*t)
                end=V((19+19*i)*g,(-31+12*i)*g-1.4*t)
                k=bend(start,start+V(55*g,21*g*i),end,u)
                b.stroke(m,k,27-7*i,'honey',.87*(1-phase(t,3,12)),i,'Pollen')
        if n=='Clangor':
            for i in range(4):
                d=rot(-.86+.55*i)
                v=d*(29+47*sin(i*3.65)**2)*s
                shard(m,v,d,29*f,4.7,c,f,i)
                beam(m,v*.37,v,2*f,'sun',f,'Comb')
            k=bend(V(25,-39)*s,V(-11,-8)*s,V(22,27)*s,u)
            b.stroke(m,k,28,'pearl',f,0,'VapourJet')
        m.flare(O,dict(Tinsel=54,Ionspall=39,Cinderpop=24,Clangor=36)[n]*f,
                -.84 if n=='Tinsel' else 0,c)
    return draw

contacts={n:(14 if n=='Cinderpop' else 12,hit(n)) for n in hits if n!='Splume'}

def sources(n):
    if n=='Splume':
        for vx,vy,t,r in b.spray_impulses:
            yield t,V(4 if vx>0 else -4,1),V(vx,vy)*.82,'foam',1.1
        return
    if n in hits:
        for j in range(4 if n in ('Tinsel','Ionspall') else 3):
            a=-1.39+j*1.03 if n in ('Ionspall','Clangor') else j*2.38+.46
            v=rot(a)*(10 if n in ('Tinsel','Ionspall') else 6)
            if n=='Cinderpop':v=V(4*cos(j*2),-4+j*.6)
            yield j%2,O,v,hits[n],.58
    if n in ('Drawsteel','Snapcut','Hammerfall','Chronocut'):
        for t in ([8,9,10,11] if n=='Hammerfall' else [4,5,6] if n=='Chronocut' else [6,7,8]):
            p=b.point(n,t)
            yield t,p,(p-b.point(n,t-1))*.105,'silver',.57
    if n=='Riftwave':
        for h in (2,4,5,7,9):
            u=.23+.53*phase(h,1,10)
            p=b.surge(h,u)
            velocity=p-b.surge(h-1,u)
            tangent=norm(b.surge(h,u+.02)-p)
            yield h,p,.32*velocity+tangent*(7*(-1)**h),'silver',.41
    if n=='Passado':
        for i in (-1,1):yield 7,V(168,0),V(-11,7*i),'pearl',.45
    if n=='Arcbolt':
        for i in (-1,1):yield 2,b.point(n,2),V(6,7*i),'ion',.54
    if n=='Railshot':
        for t in (1,2,4,5,7,9):yield t,b.dart(t)-X*39,V(15,6*sin(4.25*t)),'moon',.35
    if n=='Honeyspark':
        for t in (12,14,16):yield t,b.seed(t),(b.seed(t)-b.seed(t-1))*.21,'honey',.38
    if n=='Pilejack':
        for t in (10,12,14):yield t,b.drive(t)[0]-X*14,V(-6,-2),'fire',.32
    if n=='Medusa':
        for t in (14,16,18):yield t,b.spout(t),V(4*sin(t),4),'foam',.46

def particles(n):
    if n not in ('Drawsteel','Hammerfall','Riftwave','Railshot','Medusa','Honeyspark','Splume'):return []
    nodes=[emitter(f'{c} flecks {j}',t,p,v,2,g,tones[c][3],8,2,False)
        for j,(t,p,v,c,g) in enumerate(sources(n)) if j%2==0]
    if n in ('Medusa','Splume'):
        for node in nodes:
            for scale in node.findall('ScalingValues/Fixed/Scale/*'):
                scale.text='.045'
    return nodes

def details(n,m,t):
    for i,(at,p,v,c,g) in enumerate(sources(n)):
        h=t-at
        if not 0<=h<=10:continue
        if n in ('Medusa','Splume'):continue
        little=n in ('Honeyspark','Pilejack','Cinderpop','Clangor')
        shed(m,h,p,v,c,2 if little else 3,741+i,g,9,2.4 if little else 4,.65 if little else .86)
    if n in hits:
        c=tones[hits[n]]
        strength=1-phase(t,1,5 if n=='Splume' else 9)
        light=m.page('ReflectedLight','Plasma',2)
        # A broad, faint bounce beneath the concentrated glint. There is no
        # hard ellipse or stamped floor in mid-air.
        light.card(1,O,165,128,0,c[2],.26*strength)
        light.card(1,Y*24,231,91,0,c[2],.18*strength)
