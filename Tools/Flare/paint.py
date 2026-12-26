"""Surface and joint deformation. The shared Rill brush works in local UVs."""
from math import cos,sin
import subprocess
from pathlib import Path
import numpy as np
from Stage import V,rot,side,phase,unit
from motion import X,Y,O,sample,along,bend,curve,bulge
from native import emitter
from art import tones,colors,shed,mist,gust
from rush import beam,shard,norm
import surface
from Tempest.paint import Paint as Brush,layer_order as base_order
import acts as b

layer_order=dict(base_order,Hide=3,Fin=4,Foreleg=4,Haunch=5,Mane=6,Moray=6,Paw=7,Round=7,
                 HotLip=3,HardContact=8)
tones.update(
    ink=colors('060d20 0b2353 13528d 64c3ef bbfaff'),
    glass=colors('07133c 2a62ab 66b7e6 aaeafa f8ffff'),
    pearl=colors('294476 679ddb a8eafa f1fafa ffffff'),
    soot=colors('100b19 482337 82503c b48159 ffb638'),
    brass=colors('361226 941d0a f75b19 ffbb4b ffedba'),
    fire=colors('b43711 ff7419 ffbe34 fff4ba fffff4'),
    amber=colors('4e1423 ba4517 e79933 ffd673 fff6d0'),
    light=colors('cd5117 ff9527 ffe34f fffacf ffffff'),
    night=colors('0b0a48 171282 3531d2 4077ff 85dcff'),
    arc=colors('101250 4332dc 407bff 4de0ff c7ffff'),
    spark=colors('184efb 19b0ff 83f3ff e8fffe ffffff'),
    jade=colors('081527 0e4341 17a57a 45dd98 ddff9d'),
    leaf=colors('005345 0ab677 58e998 a4ffcb fffddd'),
    china=colors('c15521 ff9c29 fdd55c fff1a2 fffff7'))

def setup(out,mode):
    surface.setup(out,mode)
    (out/'Texture/Axe.png').unlink()
    subprocess.run(['node',str(Path(__file__).with_name('import.cjs')),str(out/'Texture')],check=True)

class Paint(Brush):
    def piece(self,name,p,a,w,h,x,y,color=(255,255,255),layer=None):
        if name not in ('Haunch','Moray','Mane'):
            return self.rigid(layer or name,name,p,a,w,h,x,y,color)
        # The tail follows the pelvis, the long mane and fins lag behind
        # the pivot. Protect the jaw silhouette by pinning the front.
        u,v=sample(19)[None,:],sample(9)[:,None]
        drift=(1-phase(u,.04,.58))**2*.31
        dx=(u-x)*w
        dy=(v-y)*h+drift*(5 if name!='Haunch' else 11)*np.sin(9*u-.36*self.t)
        if name=='Haunch':
            dy+=phase(v,.47,1)*np.cos(.51*self.t-u*4)*1.9
        self.page(name,name).grid(p[0]+cos(a)*dx-sin(a)*dy,p[1]+cos(a)*dy+sin(a)*dx,u,v)
    def skin(self,k):
        d=np.gradient(k,axis=0)
        n=np.column_stack((-d[:,1],d[:,0]))/np.maximum(.01,np.linalg.norm(d,axis=1)[:,None])
        u=sample(len(k))[:,None]
        v=sample(5)[None,:]
        grid=k[:,None,:]+n[:,None,:]*((v-.5)*7.5)[:,:,None]
        self.page('Hide','EelTail').grid(*grid.transpose(2,0,1),u,v)
    def film(self,name,a,bottom,ink,alpha,edge=1,seed=0):
        super().film(name,a,bottom,ink,alpha,edge,seed)
        if name!='Plume' or ink not in ('ink','amber','night','jade'):return
        # Offset the cold underside from its white edge. The pitch varies
        # with the surface stretch, with directed breakup near the tip.
        u=sample(len(a))
        v=sample(5)
        c=tones[ink]
        s=gust(u,self.t*.54,seed)
        t=self.t
        mid=along(a,bottom,.52)
        n=bottom-a
        grid=mid[:,None,:]+n[:,None,:]*(v-.5)[None,:,None]*1.41
        k=(1.87*u-.081*t+seed+.039*s)[:,None]
        self.page('HotLip','Rill').grid(*grid.transpose(2,0,1),k,
            (v+.09*np.sin(u*11-t*.67)[:,None]),c[[0,1,3,4,2]],
            (np.asarray(alpha)*unit(.72+.33*s))[:,None]*[0,.56,.73,.64,0])


hits={'Nick':'glass','Wildfire':'brass','Sunburst':'light','Jadebreak':'jade','Ampere':'arc'}
def impact(name):
    def hit(m,t):
        u=sample(17)
        ink=hits[name]
        f=1-phase(t,1,9)
        v=phase(t,-1,4)
        snap=1-phase(t,-.5,3)
        small=name in ('Jadebreak','Ampere')
        m.flare(O,(73*snap+61*f)*(.28 if small else 1),0,ink)
        if name=='Nick':
            d=rot(-.31)
            k=along(-d*(71+71*v),d*(86+115*v),u)
            beam(m,k[0],k[-1],17*snap,'pearl',f,'Razor')
            for j in (-1,1):
                lip=k+side(d)*((11+34*v)*bulge(u)*j)[:,None]
                b.band(m,lip,56*f,'ink',f,j,'Foam')
                b.band(m,lip,8*f,'glass',f,j,'Comb')
        elif name=='Wildfire':
            # Commit the dark outer billows before the leading wall of
            # fire. The flash collapses while the gas continues to expand.
            for j in range(9):
                h=t-.56*(j%5)
                if h<0:continue
                a=j*2.34-1
                d=rot(a)
                z=phase(h,-2,9)
                g=1-phase(h,4,15)
                q=d*(21+63*cos(7*j)**2)*z+V(6,-3)*h
                x=side(d)*(59*z)
                k=curve(q-x*.73,q-x*.33+d*47*z,q+x+d*24*z,q*.78+x,u)
                b.band(m,k,145*z,'soot',g,j,'Smoke')
                b.band(m,k,99*z,'brass',g*(1-phase(h,3,12)),j,'Plume')
                b.band(m,k,66*z,'fire',g*f,j,'Foam')
                if j%2==0:beam(m,q*.33,q*1.68,16*f,'fire',f,'Comb')
                m.flare(q*.7,54*f,a,'brass')
            for j in (-1,0,1):
                end=V(131+45*v,42*j)*phase(t,-1,5)
                k=bend(-X*46*f,end*.54+Y*(24*j-12),end,u)
                b.band(m,k,73*f,'brass',f,j,'Plume')
                b.band(m,k,33*f,'fire',f,j,'Comb')
            m.flare(X*42*v,101*f,0,'fire')
        elif name=='Jadebreak':
            for j in range(4):
                d=rot(-1.08+j*.67)
                q=d*(16+12*cos(j)**2)*v+Y*.22*t*t
                shard(m,q,d,(9+3*cos(2*j)**2)*f,6*f,'leaf' if j%3 else 'china',f,j)
        elif name=='Sunburst':
            for s in [-1,1]:
                k=bend(-X*21,X*56+Y*52*s,X*33+Y*s*(39+114*v),u)
                b.band(m,k,63,'amber',f,s,'Foam')
                b.band(m,k,14*f,'light',f,s,'Comb')
                beam(m,O,Y*s*(35+133*v),6*f,'light',snap,'Razor')
        else:
            for i in (-1,1):
                q=V(12,17*i)*v
                b.band(m,b.arcpath(O,q,t,i),2.7*f,'arc',f,i,'Razor')
            beam(m,-X*14,X*25,3,'spark',snap,'Razor')
    return hit
contacts={n:(17 if n=='Wildfire' else 11,impact(n)) for n in hits}

def sources(n):
    if n in hits and n not in ('Jadebreak','Ampere'):
        for j,a in enumerate((-.91,.45,2.63)):
            yield j,O,rot(a)*(16 if n=='Wildfire' else 10),hits[n],.46
    if n in ('Drawtide','Moonfall'):
        for t in range(6 if n=='Drawtide' else 9,11 if n=='Drawtide' else 14):
            p=b.tip(n,t)
            yield t,p,(p-b.tip(n,t-.42))*.34,'glass',.52
    if n=='Rift':
        for j in range(9):
            p=b.split(160.+107*j)
            yield 6+int(j*.72),p,V(15+3*cos(j),-15-19*sin(j*4)**2),'glass',1.25
    if n=='Verdict':
        for j in (-1,1):yield 4,V(15,41),V(j*19,-13),'pearl',.89
    if n=='Howitzer':
        for j in (-1,1):yield 3,b.tip(n,3),V(21,9*j),'fire',.53
    if n=='Warhead':
        for t in (1,4,6,9,12):yield t,b.slug(t),V(13,3*cos(7*t)),'brass',.44
    if n=='Prayer':yield 4,b.tip(n,4),V(4,-12),'amber',.34
    if n=='Helios':
        for i,t in enumerate(b.strikes):
            for j in (-1,1):yield t,b.shaft(i,0)[1],V((9+i*3)*j,-8-4*i),'light',.93

def particles(n):
    return [emitter(f'{c} spindrift {j}',int(t),p,d,2.7,g,tones[c][3],8,3,j%2==0)
        for j,(t,p,d,c,g) in enumerate(sources(n)) if j%2==0]

def details(n,m,t):
    for j,(when,p,d,c,g) in enumerate(sources(n)):
        h=t-when
        if not 0<=h<12:continue
        shed(m,h,p,d,c,5,823+j,g,10,6,1)
        if n=='Warhead':mist(m,h,p,d*.59,'soot',j,87,10,-.53,.64)
        if n in ('Rift','Verdict','Helios','Howitzer'):
            mist(m,h,p,d*.51,c,j,82,10,-.19,.42)
        if n in hits:
            mist(m,h,p,d*.51,c,j,111 if n=='Wildfire' else 66,10,-.13,.53)
            shed(m,h,p,d*1.7,c,6,417+j,g*1.4,9,9,.88)
    if n in hits and n not in ('Jadebreak','Ampere'):
        f=1-phase(t,0,6)
        m.page('ReflectedLight','Plasma',2).card(1,O,269,181,0,tones[hits[n]][2],.56*f)
        if n=='Wildfire':
            for i in range(6):
                d=rot(3.67*i)*(25+9*cos(i*1.2))
                h=t-i*.53
                if h>=0:
                    mist(m,h,O,d*.52,'soot',i,127,14,-.65,.81)
                    shed(m,h,O,d,'fire',6,901+i,1.65,14,12,.92)
