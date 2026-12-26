"""Cel-shaded, deforming Effekseer surfaces. Each pass can be hidden independently."""
from math import tau, cos, sin, atan2
import shutil
import numpy as np
from pathlib import Path
from Stage import V, Page, phase, unit, rot, side
from motion import sample, bulge, along, O, X, Y
import motion
from native import emitter

# Shadow, reflected light, body, hot edge, local glint.
def colors(s):
    return np.array([list(bytes.fromhex(c)) for c in s.split()])
tones={
    'ocean':colors('07194c 0e529b 0596ca 35e6ee defffc'),
    'foam':colors('164593 0fb5e2 60f0ea b6fff7 f4fffe'),
    'violet':colors('221044 402481 6952e7 bc93ff f4eeff'),
    'moon':colors('142583 1e74d9 29c6f5 72fffc edfffc'),
    'gold':colors('963044 e1641e ffa32b ffdf73 fffde7'),
    'sand':colors('501649 ae4933 e38b34 ffc34f fff2ae'),
    'ember':colors('570c44 b32329 f55818 ff9926 fff495'),
}

# The four local masks in Brushes.png. Sample inside the transparent gutters.
foam=(.063,.247)
current=(.316,.479)
tongue=(.523,.717)
dust=(.777,.961)
masks={'Foam':foam,'Breaker':foam,'Water':current,'Uplift':current,
       'Current':current,'Slipstream':current,'Gust':dust,'Wind':dust,
       'Flame':tongue,'HotGas':tongue,'Firetrail':tongue,'Pressure':current}
wet={'Water','Breaker','Shaft','Skylight','Gust','Current','Cutter','Flame','Firetrail'}
brilliant={'Foam','Shaft','Current','Cutter','HotGas','Firetrail','HotEdge','Arc'}
soft={'Slipstream','Uplift','Gust','Rain','Wind'}
solid={'Trace','Shaft','HotEdge'}

def setup(out,mode):
    import resvg_py
    src=Path(__file__).resolve().parent
    (out/'Texture').mkdir()
    (out/'Material').mkdir()
    if mode=='full':
        shutil.copyfile(src.parents[1]/'Aftertides/Assets/Spray/Grain.png',out/'Texture/Grain.png')
    for f in ('Glaze','Bias'):
        shutil.copyfile(src.parents[1]/'Aftertides/Assets/Ossuary'/(f+'.png'),out/'Texture'/(f+'.png'))
    shutil.copyfile(src.parent/'LavaFang/Rill.efkmat',out/'Material/Rill.efkmat')
    shutil.copyfile(src/'Brushes.png',out/'Texture/Brushes.png')
    images=[src.parent/'Overture/Plasma.svg']
    if mode=='full':images.append(src.parent/'Overture/Mote.svg')
    for atlas in images:
        (out/'Texture'/(atlas.stem+'.png')).write_bytes(resvg_py.svg_to_bytes(svg_path=str(atlas)))

def gust(u,t,k):
    # Moving notches grow at the shearing edge.
    return np.sin(14*u-.63*t+k)+.49*np.sin(27*u-t*.89+3*k)+.28*np.sin(50*u-t*1.17+k)

class Surface(Page):
    """0.098 px vertex precision, constant UV precision across all meshes.
    A binary grid also avoids storing random float mantissas in the pack."""
    def grid(self,x,y,u,v,c=(255,255,255),a=1):
        x=np.round(x*10.24)/10.24
        y=np.round(y*10.24)/10.24
        super().grid(x,y,np.round(np.asarray(u)*1024)/1024,np.round(np.asarray(v)*1024)/1024,c,a)

class Paint:
    def __init__(self,t,mode):
        self.t=t
        self.full=mode=='full'
        self.pages={}

    def page(self,name,texture='Flat',blend=1):
        return self.pages.setdefault((name,texture,blend),Surface())

    def flow(self,name,p,width,ink,alpha,seed=0):
        v=np.gradient(p,axis=0)
        n=np.stack((-v[:,1],v[:,0]),axis=-1)
        scale=np.maximum(.001,np.linalg.norm(v,axis=1))
        half=n*(.5*np.asarray(width)/scale)[:,None]
        self.film(name,p-half,p+half,ink,alpha,seed=seed)

    def droplet(self,pts,p,d,width,length,f):
        c=tones['ocean']
        self.page('Drops').grid(*pts.transpose(2,0,1),0,0,c[[2,3,2,2,3,4]],f*np.array([.4,.87,.95,.91,.96,.5]))
        if width>2.5:
            self.page('Glint','Plasma').card(1,p-Y*.16*width,width*1.2,width,0,c[4],f*.93)

    def jet(self,name,a,b,alpha,seed):
        # The pressure core is one continuous translucent volume. Texture
        # coordinates travel with the stream, independently of the silhouette.
        t=self.t
        v=sample(11)[None,:]
        u=sample(len(a))[:,None]
        stem=name=='Bore'
        p=(a+b)*.5
        h=(b-a)*.5
        clock=min(t,17)-.89*max(0,t-18)
        dist=p[:,0:1]
        r=gust(.0041*dist,.53*clock,seed)
        z=dist*.095-clock*1.31+seed*5.31
        offset=.039*r+.034*np.sin(z+3*v)
        radius=(1+.058*np.sin(z*.73)+.057*r) if stem else (1+.25*r)
        skin=p[:,None,:]+h[:,None,:]*((2*v-1)*radius+offset)[...,None]
        c=tones['ocean']
        strength=alpha*bulge(u,.22)
        if stem:
            # Clear dark water sits under the broken, lit surface.
            tint=c[[2,2,2,1,2,2,3,2,2,2,2]]
            self.page('WaterBody').grid(*skin.transpose(2,0,1),0,0,tint,
                strength*[0,.86,.95,.96,.96,1,.97,.98,.9,.79,0])
        else:
            strength=strength*unit(.6+.37*r+.24*np.sin(6*v+z))
        x=dist*.006-.071*clock+.32*seed+.13*np.sin(v*4.6+z*.39)
        y=.03+.94*v+.056*r
        self.page('Flow','Rill').grid(*skin.transpose(2,0,1),x,y,
            c[[2,3,2,2,3,3,3,3,2,2,3]],strength*[0,.66,.91,.98,.97,.99,.9,.82,.74,.63,0])
        row=current if stem else foam
        tx=np.clip(u+.063*r+.093*np.sin(.24*z+v*3),.002,.998)
        ty=row[0]+(row[1]-row[0])*unit(v+.046*np.sin(z+v*3))
        self.page('Whitewater','Brushes').grid(*skin.transpose(2,0,1),tx,ty,
            c[3 if stem else 4],strength*(.64 if stem else 1.22))
        if stem:
            # Light only the compressed patches. No persistent outline.
            q=unit(.52+.37*r-.22*np.cos(4*v+z))
            foam_v=foam[0]+(foam[1]-foam[0])*v
            self.page('Bubbles','Brushes').grid(*skin.transpose(2,0,1),1-tx,foam_v,
                 c[4],strength*q*.55)
        if self.full and stem:
            width=np.linalg.norm(h,axis=1)
            for i in range(4,len(a)-2,7):
                self.page('Bounce','Plasma',2).card(1,p[i],105,5*width[i],0,c[2],.29*alpha)

    def film(self,name,a,b,ink,alpha,edge=1,seed=0):
        if name in ('Bore','Aeration'):
            return self.jet(name,a,b,alpha,seed)
        # Follow long primary silhouettes more closely than short, broken edges.
        cap=36 if name in ('Water','Breaker','HotEdge') else 21 if name in wet or name in masks else 12
        if len(a)>cap:
            sample_ids=np.rint(np.linspace(0,len(a)-1,cap)).astype(int)
            a,b=a[sample_ids],b[sample_ids]
            if np.ndim(edge):edge=edge[sample_ids]
            if np.ndim(alpha):alpha=alpha[sample_ids]
        s=sample(len(a))
        t=self.t
        k=seed*1.97+len(name)*.43
        r=gust(s,t,k)
        v=b-a
        mid=(a+b)*.5
        half=v*.5*np.asarray(edge)[...,None]
        value=tones[ink]
        quiet=name in soft
        if name=='Trace':
            self.page('Filament').strip(0,*mid.T,np.linalg.norm(half,axis=1)*2,value[4],alpha)
            if self.full:
                self.page('FilamentLight','Plasma',2).strip(5,*mid.T,6.6,value[3],.43*np.asarray(alpha))
            return
        if name not in solid and name!='Skylight':
            mid=mid+half*(r[:,None]*.21)
            half*=1.08+.22*gust(s,t,k+3.17)[:,None]
        if quiet:
            alpha*=.58+.37*np.sin(8*s+k-.44*t)
        if name in ('Firetrail','Flame','Uplift','Gust'):
            # Only the actual fast-moving part is continuous. Undercut the returning edge.
            depth=unit(.55+.68*gust(s,t,k+.39))
            alpha=alpha*(.26+.74*depth)
        if name in ('Uplift','Slipstream','Rain'):
            alpha=alpha*bulge(s,.43)
        if name in solid:
            cross=[-1,-.59,.15,.79,1]
            opacity=[1,1,1,1,1]
        elif quiet:
            cross=[-1,-.38,.52,1]
            opacity=[0,.75,.88,0]
            value=value[[0,1,2,3]]
        else:
            cross=[-1.11,-.63,.11,.69,1.02]
            opacity=[0,.73,.95,.82,.01]
        p=mid[:,None,:]+half[:,None,:]*np.array(cross)[None,:,None]
        tint=(.88+.05*np.round(2*r[:,None,None]))*value if name not in solid else value
        self.page(name).grid(p[:,:,0],p[:,:,1],0.,0.,tint,np.asarray(alpha)[...,None]*opacity)
        if name in wet:
            # Rill uses UV + local time + the RG distortion field of Bias.png.
            # Vertex UV also travels with each front and with its local shear.
            q=mid[:,None,:]+half[:,None,:]*np.array([-1.38,-.46,.41,1.27])[None,:,None]
            u=(s*(.88+.18*sin(k))-.038*t+k+.021*r)[:,None]
            v=np.array([.04,.35,.56,.94])[None,:]+.06*np.sin(s*9+k-.51*t)[:,None]
            self.page('Shear','Rill').grid(q[:,:,0],q[:,:,1],u,v,tones[ink][[1,3,4,2]],
                np.asarray(alpha)[...,None]*[.01,.85,1,.02])
        if name in masks:
            # Shear the local texture through the mesh. Its alpha only modulates
            # a highlight, never the silhouette or the animation of the surface.
            row=masks[name]
            offset=.59 if row==foam else .1
            lip=mid+half*(offset+.32*r[:,None])
            q=lip[:,None,:]+half[:,None,:]*np.array([-1.45,1.45])[None,:,None]
            u=np.clip(s+.075*np.sin(5*s-t*.57+k)+.035*r,0,1)
            light={foam:1.,current:.66,tongue:.8,dust:.92}[row]
            self.page('SurfaceDetail','Brushes').grid(q[:,:,0],q[:,:,1],u[:,None],row,
                tones[ink][4 if row in (dust,foam) else 3],np.asarray(alpha)[...,None]*light)
        if name in brilliant:
            # Small discontinuous highlights follow a material ridge.
            q=mid+half*(.47+.29*r[:,None])
            w=np.minimum(2.6,np.linalg.norm(half,axis=1)*.38)
            w*=unit(.66+.58*gust(s,t*1.21,k+.87))
            self.page('CutLight').strip(0,*q.T,w,tones[ink][4],np.asarray(alpha)*.98)
            if self.full:
                q=mid+half*.32
                self.page('Scatter','Plasma',2).strip(5,*q.T,4+4*w,tones[ink][2],.22*bulge(s))
        if name=='Shaft':
            self.page('WhiteCore').strip(0,*mid.T,2.2+1.4*np.sin(9*s-.5*t),tones[ink][4],bulge(s,.36)*.96*np.asarray(alpha))

    def flare(self,p,size,a,ink):
        if size<.5:return
        c=tones[ink]
        self.page('Flash','Plasma').card(1,p,size*.94,size*.66,a,c[4],.98)
        if self.full:
            light=self.page('Light','Plasma',2)
            light.card(1,p,size*2.4,size*1.58,a,c[2],.59)
            light.card(5,p,size*1.58,size*.17,a,c[4],.77)

    def burst(self,p,age,ink,size):
        if age<0 or age>10:return
        a=phase(age,-1,2)*(1-phase(age,2,10))
        self.flare(p,size*a,0,ink)
        if self.full:
            self.page('Light','Plasma',2).card(1,p,size*2.88,size*2.18,0,tones[ink][2],a*.46)

def impact(ink,k):
    def hit(m,t):
        m.burst(O,t,ink,28)
        for j in range(5):
            a=tau*(.07+k*.125+.22*j)+.27*sin(j*8)
            v=rot(a)*(3.6+2.7*cos(3*j+k))
            p=v*(t+.9)+Y*t*t*.14
            tail=p-v*min(t+1,3.2)
            m.flow('Shards',along(tail,p,sample(7)),(4+2*sin(j))*bulge(sample(7)),ink,1-phase(t,3+j%3,11),j)
    return hit

impacts={'Cinders':'ember','Rain':'moon','Silica':'sand','Spindrift':'moon','SaltSpray':'foam'}
contacts={k:(12,impact(c,i)) for i,(k,c) in enumerate(impacts.items()) if k!='SaltSpray'}

def particles(name):
    # Native PVA emitters sample the event position and its incoming velocity.
    # Afterglow children keep the world transform at birth.
    nodes=[]
    def emit(label,t,pos,v,ink,n=3,spread=1.8,g=.34,life=9,tail=False):
        node=emitter(label,t,pos,v,spread,g,tuple(tones[ink][3]),life,n,tail)
        # A short specular head sits inside the softer native sprite.
        for scale in node.findall('ScalingValues/Fixed/Scale/*'):
            scale.text='.065' if ink in ('gold','sand') else '.088'
        nodes.append(node)
    if name=='SaltSpray':
        for j in (-1,1):
            emit('Spray'+str(j),1,O,V(4,j*3.4),'foam',4,2.1,.64,7)
    elif name in impacts:
        for j in range(3):
            emit('Chip'+str(j),j//2,O,rot(.4+2.19*j)*3.9,impacts[name],3,2.1,.36,8,j==0)
    if name=='Tidewall':
        for t in (2,5,8,11,14,17,19,23,27,30):
            p,v=motion.spray_source(t,t%2)
            emit('Spray'+str(t),t,p,v*.72,'foam',3,2.5,.67,8)
    elif name in ('Sandshot','Volley'):
        emit('Exhaust',0,O,V(6,-1),'gold',6,3,.38,9)
        for j,p in enumerate(motion.pellets(4 if name=='Sandshot' else 13)):
            emit('Tracer'+str(j),4,p,p*.036,'sand',3,1.8,.25,7,j==1)
    elif name=='Thunder':
        for j in range(3):
            end=motion.lightning(j)[-1]
            for k in (-1,1):
                emit('Arc'+str(3*j+k+1),3+10*j,end,V(5*k,-6),'moon',4,3,.81,10,j==1)
    elif name in ('Frostfire','EmberLance'):
        for t in range(1,12,3):
            p=motion.lance(t)
            emit('Trail'+str(t),t,p,V(7,-.65),'moon' if name=='Frostfire' else 'gold',4,2.5,.24,8,t==7)
    elif name=='Fireball':
        for t in range(0,12,2):
            emit('Heat'+str(t),t,O,V(-1.4,-1.6),'ember',4,2.3,-.21,9,t==4)
    elif name=='Inferno':
        for j in range(9):
            p=motion.plume(5,j)*82
            emit('Cinder'+str(j),3+j%4,p,p*.11+V(0,-2.3),'gold',4,3,.19,11,j==6)
    elif name=='FlameJet':
        for t in range(0,25,3):
            p=V(.72*motion.fire_length(t),-9)
            emit('Plume'+str(t),t,p,V(6,-2.5),'ember',4,3.4,-.24,9,t in (6,15))
    return nodes


def shed(m,age,base,wind,ink,n,seed,g=.31,life=11,scatter=2.4,size=1):
    """Directional flecks. Sample the surface ONCE at detachment.
    Larger drops inherit more of the front; only gravity acts after release."""
    if age<0 or age>=life:return
    rng=np.random.default_rng(seed)
    c=tones[ink]
    chips=m.page('Spray','Plasma')
    for j in range(n):
        a,v,d,k=rng.random(4)
        h=age+.28
        delta=wind*(.6+.5*d)+rot(a*tau)*scatter*(.55+v)
        loc=base+delta*h+Y*.5*g*h*h
        u=delta+Y*h*g
        w=(2.4+3.1*k)*size
        length=w*(1.07+np.linalg.norm(u)*.33)
        fade=1-phase(h,life*(.19+.27*d),life*(.72+.28*v))
        if fade<=0:continue
        phi=atan2(u[1],u[0])
        chips.card(5,loc,length,w*2.6,phi,c[2 if j%3 else 3],fade)
        chips.card(5,loc-u*.13,length*.81,w*1.5,phi,c[4],fade*.89)


def flake(m,cell,p,axis,w,h,tint,alpha):
    """One small local clump of visible spray or vapour from the game's Grain sheet."""
    u,v=np.array([[0.,1.]]),np.array([[0.],[1.]])
    dx=(u-.5)*w
    dy=(v-.5)*h
    q=p+dx[...,None]*axis+dy[...,None]*side(axis)
    m.page('Droplets','Grain').grid(q[:,:,0],q[:,:,1],(cell%6+.035+.93*u)/6,
                                    (cell//6+.035+.93*v)/4,tint,alpha)

def mist(m,age,start,velocity,ink,seed,span,life=11,g=0.,power=.78):
    if age<0 or age>=life:return
    a=age/life
    scale=span*(.42+1.23*a)
    p=start+velocity*age*(1-.24*a)+Y*(.5*g*age*age)
    angle=seed*1.47+.17*age*cos(seed*3)
    alpha=phase(age,-1,2)*(1-phase(age,life*.19,life))*power
    c=tones[ink]
    flake(m,21,p,rot(angle),scale*1.24,scale,c[1],alpha)
    flake(m,6,p-Y*scale*.1,rot(angle+.29),scale,scale*.74,c[3],alpha*.94)

def spray(m,age,base,wind,ink,seed,gravity=.68):
    if age<0 or age>11:return
    c=tones[ink]
    for j in range(4):
        k=j*17+seed
        v=wind*(.6+.5*sin(k*6.24))+rot(k*2.47)*(1.4+2*sin(k*.63))
        p=base+v*age+Y*.5*gravity*age**2
        speed=v+Y*age*gravity
        direction=speed/max(.01,np.linalg.norm(speed))
        pressure=1-phase(age,4,11)
        radius=(1.6+1.1*sin(5.31*k))*pressure
        flake(m,0,p,direction,3.7*radius,1.86*radius,c[3],pressure)

def streaks(m,head,t,ink,r):
    # Fast, stretched slivers leave the moving front, each with a slightly
    # different phase and drag. Only a small section of the wake is specular.
    c=tones[ink]
    line=m.page('Reflections','Plasma',2)
    amp=phase(t,-1,3)
    for i in range(12):
        h=(i*.307+t*(.13+.05*cos(i*38)))%1.
        u=sample(6)
        y=sin(i*36+.62)*r*(.5+.55*h)
        x=(r*.56+126*h)*amp
        p=head+V(-x,y)
        w=(13+39*abs(cos(i*42.7)))*amp
        tail=p+V(-w,(3*sin(i*2.8)-2.2)*h)
        q=along(tail,p,u)
        fade=.76*bulge(h,.64)
        line.strip(5,*q.T,(3+5*abs(sin(i*4)))*bulge(u,.49),c[4],fade*u)
        if i%3==0:line.card(1,p,19,7,0,c[3],.68*fade)
    line.card(1,head-X*8,46,r*2.1,0,c[3],.58)
    line.card(5,head-X*(r+.13*r*sin(t)),r*3.5,5,0,c[4],.83)

def fracture(m,p,t,ink,angle=0,scale=1):
    # The contact seam is brief. Hot chips continue beyond it and slow down.
    if t<0 or t>10:return
    c=tones[ink]
    flash=m.page('Snap','Plasma',2)
    pressure=1-phase(t,0,3)
    if pressure:
        flash.card(1,p,89*scale,69*scale,angle,c[4],pressure*.83)
        flash.card(5,p,171*scale,7.2*scale,angle-.37,c[4],pressure)
    for i in range(9):
        age=t-(i%4)*.58
        if age<0:continue
        heading=angle+1.12*sin(i*69.63)+(3.14 if i%3==1 else 0)
        drag=1-phase(age,1,9-i%3)
        if drag<=0:continue
        v=rot(heading)*(9+7*sin(12*i+.38))*scale
        at=p+v*(.7+age*(1-.053*age))+Y*.19*age*age
        flash.card(5,at,(5+1.8*np.linalg.norm(v))*drag,5+4*drag,heading,c[4],drag)
        flash.card(1,at,13,9,heading,c[3],drag*.55)

def details(name,m,t):
    if name=='Tidewall':
        # Short aerated spray, never a second copy of the travelling front.
        for i in range(max(1,t-7),min(33,t+1)):
            p,v=motion.spray_source(i,i%2)
            spray(m,t-i,p,v*.74,'foam',53+i,.75)
    elif name=='SaltSpray':
        for j in (-1,1):
            spray(m,t,O,V(5,4.4*j),'foam',42+j,.71)
    elif name in ('Sandshot','Volley'):
        delay=0 if name=='Sandshot' else 9
        fracture(m,X*19,t,'gold',.12,.62)
        for i in range(max(t-11,0),min(t+1,9)):
            if i<4:
                v=V(7,-1)
                mist(m,t-i,O+V(16,0),v,'sand',i,38,11,-.19,.8)
                shed(m,t-i,O,v,'gold',9,551+i,.28,11,4,.76)
            for j,p in enumerate(motion.pellets(i+delay)):
                v=p/(1+i)*.23
                shed(m,t-i,p,v,'gold',4,420+8*i+j,.45,8,2.71,.86)
                if i%3==0:mist(m,t-i,p,v*.44,'sand',i*6+j,16,7,-.09,.56)
        for j,p in enumerate(motion.pellets(t+delay) if t<9 else []):
            v=p/(1+t)
            m.page('Tracer','Plasma',2).card(5,p-v*.5,63,6,atan2(v[1],v[0]),tones['gold'][3],.84)
            flake(m,0,p,v/np.linalg.norm(v),18,6,tones['gold'][4],.91)
    elif name=='Thunder':
        for j in range(3):
            age=t-j*10
            if age<0 or age>15:continue
            p=motion.lightning(j)
            amp=phase(age,1,3)*(1-phase(age,4,10))
            m.page('Corona','Plasma',2).strip(5,*p.T,42,tones['violet'][2],.75*amp)
            m.page('ArcLight','Plasma',2).card(1,p[-1],152,77,0,tones['violet'][3],amp*.68)
            if age<3:continue
            fracture(m,p[-1],age-3,'violet',-1.48)
            for k in (-1,1):
                v=V(k*5,-4.5)
                mist(m,age-3,p[-1],v,'violet',42+j+k,49,11,.68)
                shed(m,age-3,p[-1],v,'foam',14,500+j*3+k,.69,12,5.4)
                spray(m,age-3,p[-1],v,'moon',621+j*3+k)
            for l in (3,7,12,17):
                shed(m,age-3,p[l],V(3*sin(l),3),'moon',4,47+j*4+l,.35,7,2.9,.89)
    elif name in ('Frostfire','EmberLance'):
        ice=name=='Frostfire'
        ink='moon' if ice else 'ember'
        if t<12:streaks(m,motion.lance(t),t,ink,24)
        fracture(m,motion.lance(11),t-11,ink,.12,.74)
        for i in range(max(0,t-10),min(12,t+1)):
            p=motion.lance(i)
            c='moon' if ice else 'ember'
            v=V(5,-.56)
            shed(m,t-i,p,v,c,6,828+i,.34,9,3.33)
            if ice:
                spray(m,t-i,p,v,c,i,.29)
                mist(m,t-i,p,v,c,i,20,7,.13)
            else:
                mist(m,t-i,p,v,c,i,39,8,-.35)
            if i==11:
                shed(m,t-i,p,v*.45,c,16,i,.68,9,6.1,1.14)
        if ice and t<12:
            head=motion.lance(t)
            for i in range(4):
                q=head-V(17+i*19,7*sin(i*3))
                flake(m,2,q,X,36-i*4,13-i*2,tones['foam'][4],.81)
    elif name=='Fireball':
        streaks(m,O,t,'ember',32)
        # Local heat rolls back off the front while native embers stay at their emission points.
        for i in range(7):
            origin=V(-9,12*sin((t-i)*1.63))
            mist(m,i,origin,V(-6,-1.8),'ember',t-i,32,9,-.26,.97)
            shed(m,i,origin,V(-8,-1),'gold',5,990+t-i,-.18,8,3.1)
        m.page('LuminousGas','Plasma',2).card(1,V(-11,0),78,72,0,tones['ember'][2],.68)
    elif name=='Inferno':
        fracture(m,O,t-1,'gold',-.22,1.58)
        for i in range(19):
            point=motion.plume(6,i)*64
            v=rot(i*2.4+.7)*(4.31+2.7*sin(i*6.71))-V(0,2)
            mist(m,t-1-i%4,point,v,'ember',i,71+18*sin(i),13,-.14,1.12)
            shed(m,t-i%4,point,v*1.53,'gold',6,1031+i,.29,14,4.1)
            if t<=15:
                loc=motion.plume(t,i)*104
                mist(m,t-i%4,loc,v*.4,'gold',101+i,43,10,-.25,.74)
        m.page('Heat','Plasma',2).card(1,O,205,168,0,tones['ember'][2],
              .78*phase(t,0,3)*(1-phase(t,4,13)))
    elif name=='FlameJet':
        for i in range(max(t-11,0),min(t+1,26)):
            p=V(motion.fire_length(i)*.74,22*sin(i*1.41)-14)
            v=V(8,-2.7)
            mist(m,t-i,p,v,'ember',i,55,9,-.36,.83)
            shed(m,t-i,p,v,'gold',7,881+i,-.26,11,4.21)
        if t>=28:return
        for i in range(6):
            f=(.13*t+i*.16)%1
            p=V(f*motion.fire_length(t),22*f*sin(i*3+t*.26))
            mist(m,6*f,p,V(2,-.8),'ember',5*i,34+34*f,9,-.41,.96)
    elif name in impacts:
        fracture(m,O,t,impacts[name],.1,.91)
        shed(m,t,O,V(0,-2),impacts[name],12,135,.52,10,4.9)
