"""Material passes, local specular response and confirmed hits. Distances in
game pixels. All coordinates are sections of the live deformed mesh. These
UVs sample small masks, never an image of a projectile, splash or attack.
"""
from pathlib import Path
from math import cos,sin,pi,atan2
import json,struct,subprocess
import numpy as np
import art
from Stage import V,side,rot,phase,unit
from motion import sample,along,bend,O,X,Y,bulge
from boards import pigment,layer_order,facet,point,run,obj
from spray import spray,drop,eject,wind
from native import emitter

here=Path(__file__).resolve().parent
layer_order.update(Reflection=3.05,Porcelain=3.1,Waterline=3.2,Brushwork=3.22,
                   Heat=3.24,Foam=3.32,Daub=3.34,Inlay=3.41,Edge=3.5,
                   Pollen=3.6,Lens=3.7,Flare=7.4,Flash=8.9,Light=10.3,Tangent=10.6)


def enamel(path):
    """Retune the editable Rill graph, including the cached generic shader.
    Local time in seconds. Stretch the noise axially. A tighter cross ripple
    shortens the life of a specular facet without shaking the outside lip.
    """
    content=path.read_bytes()
    if content[:4]!=b'EFKM':raise ValueError('Expected an Effekseer material')
    parts={}
    i=16
    while i<len(content):
        label,size=struct.unpack_from('<4sI',content,i)
        i+=8
        parts[label]=content[i:i+size]
        i+=size
    graph=json.loads(parts[b'DATA'].rstrip(b'\0'))
    code=parts[b'GENE'][4:].decode()
    for ident,old,x,y in [(3664,'0.86,0.77',1.43,.83),(3828,'-0.14364,0.07',-.47,.23),
                          (4033,'0.019,0.023',.062,.085),(4115,'-0.084,0.0',-.27,.046)]:
        node,=[n for n in graph['Nodes'] if n['GUID']==ident]
        assert node['Type'] in ['Constant2','Panner']
        node['Props'][0].update(Value1=x,Value2=y)
        assert code.count('('+old+')')==1
        code=code.replace('('+old+')',f'({x},{y})')
    parts[b'GENE']=struct.pack('<I',len(code))+code.encode()
    parts[b'DATA']=json.dumps(graph,separators=(',',':')).encode()
    # Unique material ID for this pack. Do not change the shared graph on disk.
    with path.open('wb') as out:
        out.write(content[:8]+b'crestV01')
        for label,block in parts.items():
            out.write(struct.pack('<4sI',label,len(block))+block)


def setup(out,mode):
    art.setup(out,mode)
    enamel(out/'Material/Rill.efkmat')
    if mode=='full':(out/'Texture/Grain.png').unlink()
    subprocess.run(['node',here/'import.cjs',out/'Texture'],check=True)


def wave(u,t,k):
    return (.69*np.sin(11.3*u-.69*t+k)+.33*np.cos(22.6*u-1.3*t+1.9*k)
            +.19*np.sin(41.5*u-1.67*t+k*.44))


def grid(sheet,p,u,v,tint,alpha):
    sheet.grid(*p.transpose(2,0,1),u,v,tint,alpha)


class Paint(art.Paint):
    bare=False
    def page(self,name,texture='Flat',blend=1):
        # The model writer keys by node name, not the texture path.
        if not hasattr(self,'linked'):self.linked={}
        mat=(texture,blend)
        assert self.linked.setdefault(name,mat)==mat,(name,mat,self.linked)
        return super().page(name,texture,blend)

    def glare(self,p,w,h,angle,ink,alpha):
        if not self.full or alpha<.005 or min(w,h)<.2:return
        self.page('Atmosphere','Plasma',2).card(1,p,w*1.32,h*1.32,angle,pigment[ink][2],alpha*.84)

    def scatter(self,p,h,color,strength,spread):
        # Never extrude a luminous strip along a projectile near its apex:
        # the two normals swap sides there, and additive faces self-intersect.
        # Integrate along a few arc-length intervals instead. Short, reversing
        # jets share one small light budget even at the point of impact.
        dist=np.r_[0,np.cumsum(np.linalg.norm(np.diff(p,axis=0),axis=1))]
        radius=np.linalg.norm(h,axis=1)
        if dist[-1]<.5 or radius.max()<.3:return
        n=int(np.clip(np.ceil(dist[-1]/max(22,3.3*radius.max())),1,5))
        gap=dist[-1]/n
        soft=self.page('Soft','Plasma',2)
        for j in range(n):
            lo,hi=gap*j,gap*(j+1)
            ids=np.flatnonzero((dist>=lo)&(dist<=hi))
            if not len(ids):continue
            centre=ids[np.argmax(radius[ids]*(.2+strength[ids]))]
            tint=strength[centre]
            if tint<.012:continue
            a,b=p[ids[0]],p[ids[-1]]
            axis=b-a
            r=spread*radius[centre]
            long=max(r*.9,min(gap*2.13,r+1.33*gap))
            short=min(r,1.45*gap+9)
            # Cap energy when several sections of the same stroke bunch up.
            power=tint*min(1,gap/max(6,r*.49))
            soft.card(1,.52*p[centre]+.24*(a+b),long,short,atan2(axis[1],axis[0]),color,power)

    def glint(self,p,angle,w,h,ink,alpha):
        if min(w,h)<.22 or alpha<.01:return
        c=pigment[ink]
        # Most of the luminance stays in the thin front plane. A shorter
        # soft reflection can be muted independently for the material pass.
        self.page('Flash','Plasma').card(5,p,w,h*1.66,angle,c[4],alpha)
        if self.full:
            self.page('Light','Plasma',2).card(1,p,w*1.27,h*4.2,angle,c[3],.63*alpha)
            self.page('Light','Plasma',2).card(1,p,w*.42,h*3,angle,c[4],alpha*.53)

    def residue(self,p,t,w,h,ink,alpha):
        if alpha<=.01:return
        u=sample(11)[:,None]
        v=sample(7)[None,:]
        r=wave(u,t*.43,.58)
        x=(u-.5)*w
        y=(v-.5+.084*r)*h
        tint=pigment[ink][[3,2,2,1,0,0,1]]
        self.page('Scum','Veins').grid(p[0]+x,p[1]+y,unit(.14+.71*u+.07*r+.05*v),
            .515+.226*v,tint,alpha*bulge(u,.49)*bulge(v,.38))

    def wash(self,label,p,half,ink,k,t,alpha,*,texture='Drift',band=0,weight=1,
             tone=4,scale=1,shift=0,slip=.065,reverse=False):
        # Map a local paint stroke into distorted mesh coordinates. Push
        # pigments down the spine in a different phase to the material.
        u=sample(len(p))[:,None]
        v=sample(5)[None,:]
        r=wave(u,t,k)
        g=unit(.84+.27*wave(u,t+.48,k+1.46))
        offset=(.13*r+shift)+(2*v-1)*scale
        xy=p[:,None]+half[:,None]*offset[...,None]
        tx=unit(.09+.82*u+slip*np.sin(6.2*u-.79*t+k+v*1.76)+.034*r)
        ty=unit(v+.048*np.cos(15.2*u-.69*t+3.8*v+.9*k))
        grid(self.page(label,texture),xy,1-tx if reverse else tx,.25*band+.008+.234*ty,
             pigment[ink][tone],weight*alpha*g*bulge(v,.21))

    def sheet(self,label,p,half,ink,alpha,form,seed,t,bevel):
        # One low-frequency displacement shared by the silhouette and pigment,
        # then smaller, faster relative motion inside this irregular boundary.
        c=pigment[ink]
        z=seed*1.934+len(ink)*.98
        u=sample(len(p))[:,None]
        intensity=np.broadcast_to(np.asarray(alpha),(len(p),))[:,None]
        if form in ('water','spray','foam'):
            self.surf(p,half,ink,z,t,intensity,form)
        elif form in ('fire','soot','dust'):
            self.furnace(p,half,ink,z,t,intensity,form)
        elif form in ('blade','air','fur','silk','edge'):
            self.wind(p,half,ink,z,t,intensity,form,bevel)
        elif form in ('ice','glass','prism','lamp'):
            self.solid(p,half,ink,z,t,intensity,form)
        else:raise ValueError(form)

    def surf(self,p,h,ink,k,t,a,form):
        c=pigment[ink]
        u=sample(len(p))[:,None]
        layer=form=='foam'
        s=t*(1.2 if layer else .83)
        r=wave(u,s,k)
        q=wave(u,s+.61,k+2.91)
        thick=unit(.74+.53*q+.14*r)
        # Advect the core, break only the less dense margins. Torn tops
        # retain opaque undersides, so they read against a bright scene too.
        h=h*(1+.16*r+.11*q)
        p=p+h*(r*.16+.06*q)
        if not layer:
            v=np.array([[0,.13,.27,.49,.68,.79,.95,1]])
            xy=p[:,None]+h[:,None]*((2*v-1)*(.97+.065*q))[...,None]
            fade=a*(.21+.73*thick) if form=='spray' else a*(.62+.36*thick)
            slope=unit(.87+.17*r+.13*q)[:,:,None]
            grid(self.page('Plane'),xy,0,0,c[[1,1,2,1,2,2,3,2]]*slope,
                 fade*[.04,.76,.95,.94,.96,.93,.87,.06])
            # The custom Effekseer graph adds local time and an independent
            # two-channel noise displacement on top of the deformed mesh UVs.
            ax=u*.93-.061*t+.07*q+.32*k+.06*np.sin(5.8*v+.81*r)
            ay=.047+.86*v+.062*r+.064*np.sin(u*11.8-1.1*t+4.72*v)
            grid(self.page('Reflection','Rill'),xy,ax,ay,
                 c[[2,2,3,2,2,3,4,3]],a*[0,.33,.48,.39,.34,.56,.53,0])
            self.wash('Waterline',p,h,ink,k,t,a,texture='Drift',band=1,weight=.59,tone=3,
                      scale=1.28,shift=-.06,slip=.091)
        self.wash('Foam',p,h,ink,k+.17,s*1.18,a,band=0,weight=.88 if layer else .55,
                  scale=1.14 if layer else .89,shift=.16 if layer else .34,reverse=k<0)
        if layer or form=='spray':
            self.wash('Daub',p,h,ink,k+1.27,s,a,texture='Fibers',band=2,
                      weight=.67 if layer else .29,tone=3,scale=1.28,shift=-.16,slip=.13)
        if self.full and form=='water':
            self.scatter(p,h,c[2],a[:,0]*thick[:,0]*.37,4.74)

    def furnace(self,p,h,ink,k,t,a,form):
        u=sample(len(p))[:,None]
        c=pigment[ink]
        r=wave(u,t,k)
        q=wave(u,.61*t,k*1.58+.86)
        if form in ('soot','dust'):
            self.wash('Scum',p,h,ink,k,t,a,texture='Veins',band=2,weight=1.4,
                      tone=1 if form=='soot' else 2,scale=1.42)
            self.wash('Brushwork',p,h,ink,k+3.6,t*.81,a,band=3,weight=1.38,tone=3,scale=1.12)
            return
        p=p+h*(.16*r-.11*q)
        v=np.array([[0,.09,.27,.39,.52,.72,.87,1]])
        # Volcanic crust, interrupted incandescent pockets and hot gas.
        size=(1+.27*r+.17*q)
        depth=unit(.55+.63*q+.28*r+u*.22)
        flame=unit(.23+.46*wave(u+v*.12,t*1.33,k-.3)+.54*u)
        xy=p[:,None]+h[:,None]*((v*2-1)*size+.15*q)[...,None]
        tint=c[[0,1,2,2,3,2,1,1]]*(.72+.27*flame)[...,None]
        grid(self.page('Plane'),xy,0,0,tint,a*(.36+.62*depth)*[0,.53,.96,.98,.98,.89,.44,0])
        grid(self.page('Reflection','Rill'),xy,u+v*.085-.074*t+k+.14*r,
             v*.9+.02+.079*q,c[[1,2,3,4,3,2,3,1]],a*flame*[0,.38,.58,.65,.83,.64,.42,0])
        self.wash('Heat',p,h*size,ink,k,t,a,texture='Brushes',band=2,tone=3,
                  weight=.91,scale=1.23,shift=-.13,reverse=True)
        self.wash('Daub',p,h*size,ink,k+.39,t*1.16,a*(.51+.48*depth),texture='Fibers',
                  band=0,tone=4,weight=.66,scale=.68,shift=.18,slip=.112,reverse=True)
        if self.full:
            self.scatter(p,h,c[2],a[:,0]*depth[:,0]*.47,5.24)

    def wind(self,p,h,ink,k,t,a,form,bevel):
        c=pigment[ink]
        u=sample(len(p))[:,None]
        r=wave(u,t*.81,k)
        q=wave(u,t*1.23,k+.91)
        # A compressed leading plane and a chipped trailing face. Only one
        # side moves enough to change the silhouette, keeping the cut clean.
        flip=-1 if bevel<0 else 1
        knife=form in ('blade','edge')
        v=np.array([[0,.13,.34,.67,.79,.91,.98,1]])
        bite=unit(.55+.6*r+.17*q)
        s=(2*v-1)*(1+.043*q)+(1-v)*(.36*r-.17*q)
        xy=p[:,None]+h[:,None]*(s*flip)[...,None]
        light=unit(.81+.23*r+.18*q)
        cut=[0,.51,.77,.95,.95,1,.99,.54] if knife else [0,.28,.68,.84,.83,.62,.32,0]
        grid(self.page('Plane'),xy,0,0,c[[0,1,1,2,2,3,3,2]]*light[...,None],
             a*cut*unit(.2+bite*.82+v*.76))
        if form in ('air','blade'):
            grid(self.page('Reflection','Rill'),xy,
                 .12+.96*u-t*.082+.14*r*(1-v)+.21*k,.08+.81*v+.063*q,
                 c[[1,2,3,2,3,4,3,2]],a*[0,.42,.68,.82,.94,.75,.75,0])
        self.wash('Daub',p,h*flip,ink,k,t,a,texture='Fibers',band=0 if knife else 3,
                  weight=.97 if knife else .53,tone=3,scale=1.42,shift=-.15,reverse=True)
        if form in ('air','blade','silk'):
            self.wash('Brushwork',p,h*flip,ink,k*.91,t,a,band=3,weight=.92,
                      tone=4,scale=1.48,shift=.22,slip=.11)
        if knife:
            lip=p+h*flip*(.89+.041*q)
            width=np.minimum(2.24,np.linalg.norm(h,axis=1)*.42)*(.64+light[:,0]*.49)
            self.page('Edge').strip(0,*lip.T,width,c[4],a[:,0]*(.34+.66*light[:,0]))
            if self.full:
                self.page('Tangent','Plasma',2).strip(5,*lip.T,width*6,c[3],
                    .52*a[:,0]*light[:,0])
        if self.full:
            self.scatter(p,h,c[2],a[:,0]*.44,4.87)

    def solid(self,p,h,ink,k,t,a,form):
        u=sample(len(p))[:,None]
        c=pigment[ink]
        r=wave(u,t,k)
        z=unit(.71+.42*wave(u,.87*t,k+1.7))
        if form=='lamp':
            v=np.array([[0,.11,.32,.56,.83,1]])
            xy=p[:,None]+h[:,None]*(v*2-1)[...,None]
            grid(self.page('Lens'),xy,0,0,c[[1,2,3,4,3,1]],
                 a*[0,.27,.72,.98,.54,0])
            self.wash('Inlay',p,h,ink,k,t,a,texture='Drift',band=3,tone=4,weight=1.16,scale=.84)
            if self.full:
                self.page('Soft','Plasma',2).strip(1,*p.T,np.linalg.norm(h,axis=1)*5.3,c[2],a[:,0]*.71)
            return
        v=np.array([[0,.12,.36,.45,.55,.83,.97,1]])
        band=unit(.46+.38*r+.37*wave(u,t+.1,k+3.3))
        size=1+(.26 if form=='ice' else .052)*r
        xy=p[:,None]+h[:,None]*((v*2-1)*size)[...,None]
        grid(self.page('Plane'),xy,0,0,c[[1,2,2,4,4,2,3,2]],
             a*(.76+.22*band)*[.04,.81,.91,1,1,.93,.79,.04])
        self.wash('Daub',p,h,ink,k,t,a,texture='Fibers',band=3,tone=4,weight=1.18,scale=1.16)
        if form=='prism':
            edge=p+h*(.62-.17*r)
            self.page('Edge').strip(0,*edge.T,1.75*z[:,0],c[3],a[:,0])
        elif form=='ice':
            self.wash('Waterline',p,h,ink,-k,t,a,texture='Drift',band=3,
                      tone=4,weight=1.35,scale=1.52,reverse=True)
        if self.full:
            self.scatter(p,h,c[2],a[:,0]*(.44+.18*z[:,0]),4.95)


def details(name,m,t):
    """B pass only: brief highlights on moving facets, independent of the
    primary material. Don't add a universal flash to every familiar.
    """
    if name=='Plummet' and 14<=t<=27:
        from spray import crestpoint
        age=t-14
        g=phase(age,.6,4)*(1-phase(age,7,13))
        for j in (-1,1):
            p=crestpoint(age,j)
            v=p-crestpoint(age-.1,j)
            a=atan2(v[1],v[0])
            m.glint(p-rot(a)*3,a,11,2.7,'surf',(.47-.18*j)*g)
        m.glint(V(1,-8),.09,67,7,'surf',1-phase(age,0,5))
    elif name in ('Ripple','Surf'):
        g=phase(t,-.5,2)*(1-phase(t,3,8))
        m.glare(V(5,-8),64,23,-.08,'sea',g*.34)
        # Thin droplets from the lip of the forward-moving sheet.
        spray(m,t,2,V(21,-14),V(7.2,-3.5),.93,3.1,8,'surf',.053,True)
        spray(m,t,3,V(31,-21),V(3.1,-6.8),1.22,1.8,7,'surf')
    elif name=='Fumarole':
        # A brighter face opens up briefly as each rock turns. Confine
        # this to the falling half so the main detonation has dark breaks.
        for j in range(-2,3):
            h=t-16-j*2
            if 0<h<23:
                p=eject(j,t/48)
                k=sin(pi*h/23)**2*(.53+.47*cos(.57*t+1.4*j))
                m.glint(p+V(2,-1),.32*t+1.6*j,17,3.5,'hot',.85*k)
                m.glare(p+V(2,-3),34,26,.2,'lava',.41*k)
    elif name=='Crosswind':
        i=int(t>=14)
        age=t-14*i
        f=phase(age,0,13*(.78 if i else .95))
        p=wind(f,1-2*i)
        z=sin(f*pi)**.67
        m.glare(p,59,38,1.31,'air',z*.32)
        m.glint(p,1.39,35,4,'surf',z*.86)
    elif name in ('Trebled','Backdraw'):
        offset=18 if name=='Backdraw' else min(11,3+4*(t//4))
        h=t-offset
        if 0<=h<4:
            m.glint(V(10+6*h,0),-.021,32,3.63,'gilt',1-phase(h,0,4))
    elif name=='Gilt':
        m.glare(V(-16,1),58,19,0,'gilt',.22+.16*cos(.68*t))
    elif name=='Snowfoot' and 17<t<25:
        # A little powder slips off the feet as they extend.
        h=t-18
        m.glare(V(2,12),27,15,0,'ice',.27*phase(h,0,5))
    elif name=='Froststamp':
        # Spall from the split in the footing, never the rabbit's head.
        g=1-phase(t,2,8)
        m.residue(V(-7-1.88*t,-8-t),t,43,27,'nacre',.44*g)
    elif name=='Livecoal':
        h=t%9
        spray(m,h,1,V(-3,0),V(-2.3,-3.6),.18,2.8,7,'hot',.035,True)
    elif name=='Heartpin':
        h=t%7
        drop(m,V(-12-4*h,-4-h*.73),X,2.36,7.3,1-phase(h,0,6),'rosebud')
    elif name=='Dewbreak':
        spray(m,t,1,V(4,1),V(5.56,-2.23),.72,3.2,8,'surf',.021,True)
    elif name=='Keen':
        m.glare(V(11+t,1),69,24,-.09,'gilt',.43*(1-phase(t,.6,5)))
    elif name=='Aircut':
        m.glare(V(11,0),53,32,0,'sky',.37*(1-phase(t,1,6)))
    elif name=='Meltstrike':
        m.glint(V(4,-2),-1.18,34,5.9,'hot',.88*(1-phase(t,.5,4)))
    elif name=='Rouge':
        m.glare(V(8,0),37,14,-.19,'rose',.34*(1-phase(t,0,6)))


def particles(name):
    # The child ribbon is deliberately shorter than the ballistic head.
    # Native PVA emitters are detached on birth, including when the owning
    # projectile is killed between two consecutive render updates.
    from spray import crestpoint
    nodes=[]
    def release(label,t,p,v,ink,scatter=.9,g=.4,life=7,n=2,wake=False):
        node=emitter(label,t,p,v,scatter,g,tuple(pigment[ink][3]),life,n,wake)
        for size in node.findall('ScalingValues/Fixed/Scale/*'):
            size.text='.064' if wake else '.079'
        # Only the first two frames of a particularly fast mote get
        # a ribbon. No detached circles or long stationary trails.
        for pos in node.findall('.//Ribbon/Position_Fixed_L'):pos.text='-0.082'
        for pos in node.findall('.//Ribbon/Position_Fixed_R'):pos.text='0.082'
        for life_node in node.findall('./Children/Node/CommonValues/Life/*'):life_node.text='3'
        for fade in node.findall('./Children/Node/RendererCommonValues/FadeOut/Frame'):fade.text='3'
        nodes.append(node)
    if name=='Plummet':
        for i,(t,j) in enumerate([(4,1),(6,-1),(9,1)]):
            p=crestpoint(t,j)
            v=(p-crestpoint(t-.25,j))*1.72
            release('Whitewater'+str(i),14+t,p,v,'surf',1.68,1.13,8,3)
    elif name in ('Ripple','Surf'):
        release('Spatter',2,V(18,-11),V(5.35,-5.5),'surf',1.76,1.41,6,3)
    elif name=='Crosswind':
        for i in (0,1):
            for step in (3,7):
                sign=1-2*i
                def p(h):return wind(phase(h,0,13*(.78 if i else .95)),sign)
                v=(p(step)-p(step-.72))*.31
                release('Shear'+str(step+14*i),step+14*i,p(step),v+X*sign*1.77,
                        'sky' if i==0 else 'air',2.9,.13,5,2)
    elif name=='Kindling':
        release('Char',1,V(9,0),V(9,-2.34),'hot',3.61,.73,8,4,True)
    elif name=='Fumarole':
        release('Ignition',2,V(1,-7),V(-3.6,-6.3),'hot',3.12,.57,12,3,True)
        for j,t in [(-1,7),(2,13),(0,16),(1,23)]:
            p=eject(j,t/48)
            v=p-eject(j,(t-1)/48)
            release('Cinder'+str(t),t,p,v*.8,'lava',1.86,.41,12,2)
    elif name in ('Stitch','Vane','Flecks'):
        release('Shed',1,O,V(4,-.2),'gilt' if name=='Stitch' else 'nacre',2.92,.02,6,3)
    elif name=='Keen':
        release('Flight',0,O,V(8,-1.33),'gilt',2.63,.18,7,3,True)
        release('Splinter',1,V(6,-2),V(3,-4.7),'nacre',1.77,.68,8,2)
    elif name=='Aircut':
        release('Spall',0,O,V(7,1),'sky',3.44,.01,6,3,True)
    elif name=='Dewbreak':
        release('Spindrift',0,O,V(3.8,-5.3),'surf',3.47,.69,8,4)
    elif name=='Meltstrike':
        release('Flashover',0,O,V(6,-2.6),'hot',3.42,.61,9,3,True)
        release('Spall',1,O,V(-4,-4),'lava',2.59,.83,10,2)
    elif name=='Snowdust':
        release('Powder',1,V(-4,-5),V(-5,-4.41),'ice',1.61,.81,8,3)
    elif name=='Blowhole':
        release('Salt',3,V(1,-24),V(1.2,-6),'surf',2.31,1.21,10,4)
    elif name=='Hinge':
        release('Soften',1,O,V(0,2.78),'iris',2.63,.2,6,2)
    elif name in ('Chime','Chaff','Coalburst','Hoarfrost','Honeycomb','Prismchip',
                  'Ticktock','Rouge','Flint','Bubbles','Soundwave'):
        ink,v={
            'Chime':('brass',(3.4,-3.8)), 'Chaff':('paper',(5,-1.6)),
            'Coalburst':('hot',(1.4,-3.4)), 'Hoarfrost':('ice',(-1,4.9)),
            'Honeycomb':('solar',(3.3,-2)), 'Prismchip':('iris',(4,1.8)),
            'Ticktock':('clock',(4.6,-1)), 'Rouge':('rosebud',(3.2,-2.65)),
            'Flint':('light',(-1.1,-2.44)), 'Bubbles':('surf',(2.2,-3.91)),
            'Soundwave':('surf',(4.3,-2.81))}[name]
        release('Fracture',1,V(2,0),V(*v),ink,2.61,.33,6,2)
    return nodes
