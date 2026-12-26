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
    Curl=2,BladeLip=3,Glaive=4,Depth=-5,Refraction=-4,Slip=-2,Specular=2,Aeration=3)
def setup(out,mode):
    art.setup(out,mode)
    subprocess.run(['node',str(Path(__file__).with_name('import.cjs')),str(out/'Texture')],check=True)

class Paint(Base):
    def liquid(self,l,r,alpha):
        # Split an incoming sheet into the lit rim, the transparent body
        # and the slower backwash. The refraction field is
        # sampled locally, with speed following the crest, then slipping.
        t=self.t
        u=sample(len(l))
        width=r-l
        v=phase(t,10,17)
        tear=phase(t,14,21)
        a=gust(u,t*.60,5)
        z=gust(u,t*.92,1.4)
        b=bulge(u,.71)*(.3+.7*v)
        l=l+width*(b*(.029*a+(.039+.082*tear)*z))[:,None]
        r=r+width*(b*(.045*a+.067*z))[:,None]
        def sheet(x):
            q=l[:,None,:]+(r-l)[:,None,:]*np.asarray(x)[...,None]
            return q[:,:,0],q[:,:,1]
        # Air cuts in from the turbulent flank only after the impulse.
        w=np.array([-.07,.012,.10,.24,.51,.79,.97,1.12])[None,:]
        hole=unit(1.24-tear*1.4-.37*w+.38*z[:,None]-.28*a[:,None]*np.cos(8*w))
        base=alpha[:,None]*hole*.92
        tint=np.array([(6,35,84),(7,124,168),(23,189,218),(14,139,177),(4,61,123),(3,98,135),(14,156,179),(9,107,182)])
        self.page('Depth').grid(*sheet(w),0,0,tint,base*[0,.73,.93,.97,.87,.76,.51,0])
        flow=.038+.48*(1-phase(t,10,22))+.45*u[:,None]
        texu=flow+.029*a[:,None]*b[:,None]+.035*(w-.42)*np.cos(5*u[:,None]-.32*t)
        texv=.04+.49*w+.032*z[:,None]*b[:,None]+.066*np.sin(8*u[:,None]-.45*t+3*w)
        self.page('Refraction','Refraction').grid(*sheet(w),unit(texu),unit(texv),
            (142,255,237),base*[0,.88,.99,.96,.96,.91,.71,0])
        # A secondary moving caustic crosses the darker layer at a different speed.
        ref=np.array([.65,.93,1.33,.73,.45,.69,.45,.35])
        aura=base*ref[None,:]*[0,.59,.41,.34,.53,.59,.73,0]
        self.page('Reflex','Refraction',2).grid(*sheet(w),unit(.31+.62*u[:,None]-.023*(t-10)+.026*z[:,None]),
            unit(.043+.52*(1-w)-.081*np.cos(8*u[:,None]-.47*t)),(68,255,188),aura)
        c=tones['surf']
        self.page('Slip','Rill').grid(*sheet([-.08,.12,.47,.64,1.05]),
            (u-.082*t+.027*a)[:,None],np.array([.08,.29,.51,.78,.91])+.042*z[:,None],
            c[[2,4,3,1,3]],alpha[:,None]*[0,.43,.34,.28,0])
        # A few folds catch the light across the face, each shearing
        # past the darker water behind it. Neither edge has a fixed outline.
        for i in range(3):
            wave=gust(.91*u,.75*t,i*2.4)
            crest=phase(t,8+i*2,21+i)
            envelope=np.exp(-((u-.22-.63*crest)/.31)**2)
            q=[.09,.47,.8][i]+.097*wave+.11*np.sin(6*u-.57*t+1.93*i)
            intensity=alpha*envelope*unit(.64+.47*gust(1.7*u,1.1*t,3*i))
            cross=q[:,None]+[-.31,-.08,.05,.25]
            self.page('Aeration','Brushes').grid(*sheet(cross),
                (.12+.59*u-.095*crest+.036*wave)[:,None],np.linspace(*art.foam,4),
                c[4],intensity[:,None]*[0,.98,.68,0])
        # Specular edges are short strokes on the forming and breaking
        # folds. Their highlights have different phase from the refraction.
        for i in range(3):
            w=[.035,.36,.93][i]+[.024,.155,.081][i]*np.sin(6*u-.6*t+3*i)+.026*z
            p=along(l,r,w)
            sheen=unit([.44,.19,.14][i]+.76*gust(u,.73*t,i+3.1))
            f=alpha*sheen*(1-tear*.72)
            self.page('Specular').strip(0,*p.T,(1.9+1.2*i)*b,c[4],f)
            if self.full and i<2:
                self.page('EdgeLight','Plasma',2).strip(5,*p.T,(18+11*i)*b,c[3],.64*f)
        # Foam runs off the leading pressure face in short clumps.
        s=.16+.59*u+.19*(1-v)+.02*z
        q=.016+.08*z[:,None]
        self.page('Aeration','Brushes').grid(*sheet(q+[-.51,.23]),s[:,None],art.foam,c[4],
            (alpha*unit(.85+.33*a))[:,None])
        self.page('Aeration','Brushes').grid(*sheet(.88+.12*a[:,None]+[-.2,.43]),(1-s)[:,None],art.foam,c[3],
            (alpha*unit(.58-.44*z))[:,None])

    def film(self,name,a,b,ink,alpha,edge=1,seed=0):
        if name=='Current':
            return self.liquid(a,b,alpha)
        if name not in ('EdgeWash','Prism'):
            return super().film(name,a,b,ink,alpha,edge,seed)
        c=tones[ink]
        t=self.t
        u=sample(len(a))
        w=bulge(u,.7)
        z=gust(u,t*.77,seed)
        n=gust(u*.73,t*.55,seed*2.48)
        q=gust(1.39*u,.86*t,seed+1.7)
        # Cavity grows on the trailing face. The leading silhouette follows
        # the real blade and is allowed to deviate only on the fluid layers.
        d=b-a
        a=a+d*(w*(.11*n+.07*z+.14*q))[:,None]
        def sheet(v):
            p=a[:,None,:]+(b-a)[:,None,:]*np.asarray(v)[...,None]
            return p[:,:,0],p[:,:,1]
        alpha=np.broadcast_to(alpha,u.shape)
        coverage=alpha*unit(.84+.24*n+.08*q)
        mask=alpha*unit(.74+.32*q+.14*z)
        ramp=[0,.13,.4,.74,.91,1]
        self.page('Sheet').grid(*sheet(ramp),0,0,c[[0,0,1,2,3,3]],
            coverage[:,None]*[0,.38,.79,.94,.83,.34])
        # Let the refraction get carried by the pressure, then slow down at
        # the crest. Neither the foam nor the white specular uses this UV.
        flow=(u*1.1-t*.089+seed+.053*z)
        v=np.array([.05,.24,.58,.81,.95])[None,:]+(.08*q)[:,None]
        self.page('Drift','Rill').grid(*sheet([-.22,.18,.49,.76,1.15]),
            flow[:,None],v,c[[0,1,2,3,2]],mask[:,None]*[0,.68,.87,.97,0])
        s=unit(u+w*(.017*q+.036*np.cos(7*u-.42*t+seed)))
        if seed%2:s=1-s
        row=art.tongue if ink=='forge' else art.dust
        self.page('Granulation','Brushes').grid(*sheet([-.16,1.04]),s[:,None],row,
            c[3],(.82*mask)[:,None])
        for j in range(2):
            band=.69+.24*j+(.19-.11*j)*np.sin(11*u-.5*t+j+seed)+.047*z
            k=along(a,b,band)
            power=unit(.52+q*.49+n*.23)
            self.page('BladeLip').strip(0,*k.T,(1.7+1.7*j)*power*w,c[j+3],alpha*.83)
        if self.full:
            self.page('Diffusion','Plasma',2).strip(5,*b.T,34*w,c[2],.34*mask)

hits=dict(Cleave='sun',Grind='mint',Foamshock='surf',Splitwood='citron',Starcrack='quartz')
def hit(name):
    def action(m,t):
        c=hits[name]
        f=1-phase(t,1,8)
        v=phase(t,-1,4)
        snap=1-phase(t,0,3)
        u=sample(15)
        m.flare(O,(83*snap+43*f)*(.6 if name=='Foamshock' else 1),0,c)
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
            # The game turns local +x upwards at the actual contact.
            for i,j in enumerate((-1,1)):
                p=V(31+i*19,j*(45-i*8))*v
                k=bend(O,V(31,-4*j)*v,p,u)
                b.line(m,k,21,'surf',f,i,'Foam')
                b.line(m,k,7,'spray',f,i,'Comb')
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
    if n=='Foamshock':
        for i in (0,1,2):
            yield i,O,V(8+i*3,(-1)**i*(9-i*2)),'spray',.86
    elif n in hits:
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
            for t in (5,7):
                p=b.tide(t,j)
                yield t,p+Y*14,.23*(p-b.tide(t-1,j))+V(0,-4),'surf',1.37
        for i,t in enumerate((13,14,15,16,18,19)):
            p=b.offshoot(t,i,sample(13))[0][-1]
            last=b.offshoot(t-1,i,sample(13))[0][-1]
            yield t,p,(p-last)*.45+V((-1)**(i+1)*3,-5),'spray',1.84
        for i,(when,x,_,_) in enumerate(b.jets):
            t=when+3
            p=b.streamer(t,i,sample(13))[0][-1]
            v=p-b.streamer(t-1,i,sample(13))[0][-1]
            # The air slows the thinnest tips before they become drops.
            yield t,p,V(v[0]*.44+x*.076,max(-8,v[1]*.39)),'spray',1.46
        for j in (-1,1):
            yield 11,V(j*15,45),V(j*10,-9),'surf',2.34
            for t in (12,14,16):
                idx=8+t%5
                flank=int(j>0)
                p=b.jet_edges(t,sample(33))[flank][idx]
                v=p-b.jet_edges(t-1,sample(33))[flank][idx]
                yield t,p,v*.7+V(6*j,-9),'surf',1.69
    elif n=='Flechette':
        for j in [-1,0,1]:yield 4,b.bolt(4),V(14,j*11),'citron',.49
    elif n=='Prism':
        for t in (2,4,6,8,10):
            yield t,b.arrow(t)-X*54,V(18,-9 if t%4 else 9),'quartz',.35
    elif n in ('Arbalest','Longdraw'):
        t=4 if n=='Arbalest' else 5
        yield t,b.tip(n,t),V(11,-4),'citron' if t==4 else 'quartz',.41
def particles(n):
    nodes=[]
    water=n in ('Geyser','Foamshock')
    for i,(t,p,d,c,g) in enumerate(sources(n)):
        if i%2:continue
        node=emitter(f'{c} breakaway {i}',t,p,d,3,g,tones[c][3],8,3,i%4==0 and not water)
        if water:
            for scale in node.findall('ScalingValues/Fixed/Scale/*'):
                scale.text='.066'
        nodes.append(node)
    return nodes

def details(n,m,t):
    for i,(when,p,d,c,g) in enumerate(sources(n)):
        h=t-when
        if not 0<=h<13:continue
        if n in ('Geyser','Foamshock'):
            spray(m,h,p,d,c,i+671,g)
            if i>=4:
                # Whitewater where the jet tears at the crest, dark
                # translucent droplets with a tiny highlight on one side.
                z=h/9
                size=phase(h,-1,1)*(1-phase(h,2,9))
                q=p+d*h*(.71-.19*z)+Y*.5*g*h*h
                if size>0:
                    art.flake(m,6,q,rot(i*.42),48,31,tones['spray'][3],size*.61)
                    for j in range(4):
                        a=rot(i*7+3*j)
                        drift=d*.72+a*(3+j)+Y*g*h
                        direction=norm(drift)
                        k=p+(d*.72+a*(3+j))*h+Y*.5*g*h**2
                        radius=(2.7+1.93*cos(i+j))*size**.48
                        long=radius*(1.46+.16*np.linalg.norm(drift))
                        art.flake(m,0,k,direction,long,radius*2.2,tones['deep'][3],size)
                        art.flake(m,0,k-X*radius*.36,direction,long*.69,radius*.77,tones['spray'][4],size)
            if n=='Foamshock':
                shed(m,h,p,d*.67,c,3,215+i,g,6,4,.49)
            continue
        else:
            shed(m,h,p,d,c,5,432+i,g,10,6,.91)
        if n=='Sunblade':
            mist(m,h,p,d*.55,'forge',i,87,10,-.32,.55)
        if n in hits:
            mist(m,h,p,d*.44,'forge' if n=='Cleave' else c,i,88,9,.08,.58)
            shed(m,h,p,d*1.31,c,6,813+i,.83,10,10,.94)
    if n in hits:
        w,h=(137,89) if n=='Foamshock' else (244,156)
        m.page('ReflectedLight','Plasma',2).card(1,O,w,h,0,tones[hits[n]][2],.52*(1-phase(t,0,6)))
