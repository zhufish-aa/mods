"""Layered cutouts, advected brushwork and native Effekseer release emitters."""
from math import cos,sin,atan2,pi
from pathlib import Path
import subprocess
import numpy as np
from Stage import V,unit,phase,rot,side
from motion import sample,along,bulge,O,X,Y
import kinetic as act
import art
from art import colors,tones,fracture,gust,shed,mist
from native import emitter

tones.update(
    sky=colors('031537 024669 068797 20ebdc e1fffa'),
    cloud=colors('073660 148b99 60ddce a4feef f2ffff'),
    core=colors('080415 130626 210b42 5320a2 cd77ff'),
    orchid=colors('130527 351074 8428cd d470ff ffe1ff'),
    wine=colors('240421 6a001b b90535 ff3157 ffe0b1'),
    pink=colors('500d32 d72a49 ff4559 ffa181 fffbee'),
    fire=colors('2a051e 7a0f22 e02b0a ff7f08 ffe897'),
    lightning=colors('502944 c68329 ffbf12 fff69c ffffe9'),
    steel=colors('0b073b 142475 185fc3 51bfff d5ffff'),
    ivory=colors('66241e f67512 ffd448 fff696 fffefa'))

def setup(out,mode):
    art.setup(out,mode)
    (out/'Texture/Brushes.png').unlink()
    subprocess.run(['node',str(Path(__file__).with_name('channels.cjs')),str(out/'Texture')],check=True)

rows={'air':(.008,.241),'lava':(.258,.499),'ink':(.508,.734),'bolt':(.752,.997)}
groups={'Slip':'air','Gusts':'air','Spindrift':'ink','Scarlet':'air','Spume':'air',
        'Nebula':'ink','Voltage':'bolt','Lava':'lava','Plasma':'lava','Cinders':'ink'}

class Paint(art.Paint):
    def dagger(self,tip,d,u):
        # A solid knife is independent of its wake. The guard leads the red
        # cord through the turn. It disappears once it has cleared the dive.
        s=np.array([[-.977,.023]])
        v=np.array([[-.123],[.18]])
        p=tip+(s[...,None]*d+v[...,None]*side(d))*49
        self.page('Steel','Kunai').grid(*p.transpose(2,0,1),s+.977,(v+.123)/.303,
                                          (255,255,255),1-phase(u,.88,1))

    def brush(self,label,row,mid,half,u,c,alpha):
        p=np.stack([mid-half,mid+half],axis=1)
        self.page(label,'Veins').grid(p[:,:,0],p[:,:,1],unit(u)[:,None],
                                      rows[row],c,np.asarray(alpha)[...,None])

    def film(self,name,a,b,ink,alpha,edge=1,seed=0):
        t=self.t
        k=seed*2.13+len(name)*.42
        s=sample(len(a))
        c=tones[ink]
        v=.5*(b-a)*np.asarray(edge)[...,None]
        mid=(a+b)*.5
        width=2*np.linalg.norm(v,axis=1)
        r=gust(s,t,k)
        r2=gust(s,1.22*t,k+6.96)
        if name=='Thread':
            self.page('Razor').strip(0,*mid.T,width,c[4],alpha)
            if self.full:
                self.page('Radiance','Plasma',2).strip(5,*mid.T,width*4,c[2],.54*alpha)
            return
        if name in ('Umbra','Facet'):
            bands=[-1,-.89,-.24,.43,.92,1]
            tint=c[[3,1,0,0,1,3] if name=='Umbra' else [0,3,4,2,1,3]]
            p=mid[:,None,:]+v[:,None,:]*np.array(bands)[None,:,None]
            self.page(name).grid(p[:,:,0],p[:,:,1],0.,0.,tint,alpha)
            if name=='Umbra':
                self.brush('DarkGlass','ink',mid,v,s+.04*r,c[2],.54*alpha)
            return

        row=groups[name]
        smoke=name in ('Nebula','Cinders','Spindrift')
        hot=name in ('Lava','Plasma')
        electric=name=='Voltage'
        silk=name=='Scarlet'
        # Broad masses have an opaque shadow and transparent flanks.
        # Local grain travels faster than the silhouette erodes.
        shift=.08 if silk or hot else .19
        mid=mid+v*(r*shift)[:,None]
        v=v*(1+(.10 if hot or silk else .19)*r2)[:,None]
        cross=[-1.06,-.62,-.13,.38,1.11]
        if smoke:
            strength=unit(.53+.42*r+.1*r2)*(.59 if name=='Spindrift' else .77)
            weights=[0,.53,.94,.42,0]
            facets=[0,1,2,0,0]
        elif hot:
            strength=.93+.06*r
            weights=[0,.92,1,.96,0]
            facets=[1,2,3,2,1]
        else:
            strength=unit(.8+r*.19)
            weights=[0,.79,.94,.72,0]
            facets=[0,1,2,2,0]
        p=mid[:,None,:]+v[:,None,:]*np.array(cross)[None,:,None]
        self.page(name).grid(p[:,:,0],p[:,:,1],0.,0.,c[facets],
                            (alpha*strength)[:,None]*weights)
        u=s+.033*r+.067*np.sin(4*s-.57*t+k)
        self.brush('Veil',row,mid+v*(.31*r)[:,None],v*(1.75 if smoke or electric else 1.23),
                   u,c[3],alpha*(.91+.08*r2))
        if smoke or electric or hot:
            self.brush('Fissures','lava' if smoke else row,mid-v*(.27*r2)[:,None],
                        v*(.86 if hot else 1.22),1-s+.075*r2,c[4],alpha*unit(.58+.47*r))
        if name in ('Slip','Spindrift','Scarlet','Lava','Gusts','Nebula'):
            # UV phase is independent of the age of a trail sample. Rill's
            # time input and the Bias vector field modulate this second flow.
            p=mid[:,None,:]+v[:,None,:]*np.array([-1.29,-.44,.44,1.27])[None,:,None]
            pos=(s*(1+.18*cos(k))-.045*t+k+.024*r)[:,None]
            depth=np.array([.04,.34,.67,.95])[None,:]+.072*r2[:,None]
            self.page('Current','Rill').grid(p[:,:,0],p[:,:,1],pos,depth,c[[0,2,3,1]],
                                      np.asarray(alpha)[...,None]*[0,.85,.88,0])
        if not smoke:
            lip=mid+v*(.47+.27*r)[:,None]
            w=np.minimum(width*.14,2.5)*unit(.63+.66*r2)
            self.page('Filigree').strip(0,*lip.T,w,c[4],alpha*.97)
        if self.full and (electric or hot or silk or name=='Gusts'):
            self.page('Halo','Plasma',2).strip(5,*mid.T,width*(1.79 if hot else 2.4),
                            c[2],alpha*bulge(s)*(.42 if electric else .27))

hits={'JetDust':'cloud','Bloodsilk':'pink','Slag':'gold','UmbraDust':'orchid','Spark':'lightning'}

def impact(name,ink):
    def emit(m,t):
        f=1-phase(t,1,8)
        m.burst(O,t,ink,29 if name!='Slag' else 37)
        if name=='Spark':
            for i in (-1,1):
                act.discharge(m,O,V(32,47*i)*phase(t,-2,5),t,i+2,f,11)
        elif name=='Bloodsilk':
            d=rot(-.61)
            act.line(m,'Scarlet',-24*d,62*d,13*f,'wine',f)
            act.line(m,'Thread',-29*d,67*d,3*f,ink,f)
        elif name=='UmbraDust':
            for j in range(4):
                d=rot(j*1.57+t*.21)
                act.line(m,'Nebula',O,50*f*d,12*f,ink,f,11,j)
        else:
            for j in (-1,1):
                d=V(33+5*j,j*51)*phase(t,-2,7)
                act.line(m,'Lava' if name=='Slag' else 'Gusts',-.17*d,d,14*f,ink,f,11,j)
    return emit

contacts={name:(12,impact(name,c)) for name,c in hits.items()}

def events(name):
    # Time, release position, inherited velocity, ink, gravity. Detached
    # material is never reprojected onto the next sample of the moving edge.
    if name in ('Squall','Shear'):
        for h in range(1,20,2):
            p=V(act.shaft(h)-17,0)
            yield h,p,V(8,-3 if h%4==1 else 3),'cloud',.09
            if name=='Shear' and h>4:
                i=1 if h%4==1 else -1
                yield h,act.split(h,i),.22*(act.split(h,i)-act.split(h-1,i)),'sky',.14
    elif name=='Twister':
        for h in range(3,17):
            u=.23+(h%5)*.145
            p=act.curl(h,u,h%4)
            v=p-act.curl(h-1,u-.04,h%4)
            yield h,p,v*.29-Y*2,'cloud',.29
    elif name=='Sunjet':
        for h in range(1,14):
            start,end,_=act.jet(h)
            p=V(start+(end-start)*(.5+.39*cos(h*7.34)),(1 if h%2 else -1)*(17+6*sin(h*4.71)))
            yield h,p,V(12+3*cos(h),.39*p[1]),'gold',.48
    elif name=='Daybreak':
        for i in range(-6,7):
            h=11+abs(i)%4
            p=act.flare_tip(h,i)
            yield h,p,(p-act.flare_tip(h-1,i))*.36,'gold',.68
    elif name=='Collapse':
        for i in range(9):
            h=4+i%5
            p=act.pull(h,.47,i)
            yield h,p,(p-act.pull(h-1,.47,i))*.43,'orchid',0
        for j in (-1,1):
            yield 13,O,rot(-.34)*j*12,'orchid',.14
    elif name in ('Scissors','Downpour'):
        rain=name=='Downpour'
        for i in act.knives(rain):
            for h in ([10+i,16+i] if rain else [6,9,13]):
                p=act.knife(h,i,rain)
                yield h,p,(p-act.knife(h-1,i,rain))*.27,'pink',.46
    elif name in ('Jab','Uppercut','Overload'):
        for h in range(3,10):
            v=act.shock(h,name)-act.shock(h-1,name)
            yield h,act.shock(h,name),v*.23,'lightning',.24
        if name=='Overload':
            for i in range(4):
                a,b=act.fork(10,i)
                yield 10,b,(b-a)*.09,'lightning',.38
    elif name in hits:
        yield 0,O,X*6,hits[name],.47
    elif name in ('Nock','Primer','Gravity'):
        yield 1,O,X*(-3 if name=='Gravity' else 6),dict(Nock='sky',Primer='gold',Gravity='orchid')[name],.09

def particles(name):
    nodes=[]
    for j,(h,p,v,ink,g) in enumerate(events(name)):
        if j%2 and name not in hits:continue
        life=7 if name!='Daybreak' else 10
        nodes.append(emitter(f'{ink} {h:02} / {j}',h,p,v,2.73,g,tones[ink][3],life,3,j%4==0 and name!='Collapse'))
    return nodes

def details(name,m,t):
    for j,(h,p,v,ink,g) in enumerate(events(name)):
        a=t-h
        if not 0<=a<11:continue
        shed(m,a,p,v,ink,6 if name in hits else 4,350+j,g,10,3.2,.9)
        if name in ('Twister','Daybreak','Collapse','Sunjet','Gravity'):
            shade=dict(Twister='sky',Daybreak='fire',Collapse='core',Sunjet='fire',Gravity='orchid')[name]
            mist(m,a,p,v*.63,shade,j,73 if name=='Daybreak' else 47,11,g*.23,.32 if name=='Sunjet' else .55)
    if name in hits:
        fracture(m,O,t,hits[name],-.5 if name=='Bloodsilk' else .16,.77)
    if name=='Daybreak':
        fracture(m,O,t-9,'gold',-1.51,1.22)
        for j in (-1,1):
            mist(m,t-10,X*17*j,V(8*j,-1),'fire',47+j,68,12,-.23,.75)
            shed(m,t-11,V(14*j,0),V(j*10,-6),'gold',9,119+j,1.22,13,5.63)
        for i in range(6):
            a=t-10-i%3
            if 0<=a<14:
                p=V(13*sin(11*i),3)
                v=V(6.6*sin(9.17*i+2),-4.1-5.7*abs(sin(i*4)))
                art.flake(m,5,p+v*a+Y*.54*a*a,rot(i+a*.49),16,12,tones['fire'][0],1-phase(a,8,14))
    if name=='Collapse':
        for i in range(12):
            h=10+i%4
            if t<h:continue
            p=rot(i*2.4)*8
            mist(m,t-h,p,p*.89,'orchid' if i%3==1 else 'core',i,50,10,0,.67)
    if name in ('Squall','Shear','Sunjet','Gravity'):
        ink=dict(Squall='sky',Shear='sky',Sunjet='fire',Gravity='orchid')[name]
        shed(m,t,O,V(6,0),ink,10,210,.23,9,4.18)
