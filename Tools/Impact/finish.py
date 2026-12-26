"""Directional brush UVs, exposed metal, receding foam, refraction and breakaway debris."""
from math import cos,sin,pi,tau,atan2
from pathlib import Path
import subprocess
import numpy as np
from Stage import V,rot,side,unit,phase
from motion import sample,along,bulge,X,Y,O,bend
import art
from art import colors,tones,gust,mist,fracture,shed,spray
from native import emitter
import blows as b

tones.update(honey=colors('4d1826 90352a db7220 fbc83f fff6b0'),
             ivory=colors('713623 ab5228 ffaa44 fff299 fffff5'),
             stone=colors('160d21 432339 91502c e88c42 ffdb6f'),
             red=colors('310926 820c30 db1629 ff5031 ffe48a'),
             heat=colors('6f001c c70e16 ff6233 ffb048 fff9d4'),
             green=colors('051735 004359 008f84 51ffc2 daffce'),
             chalk=colors('0c4245 258f74 67e8a1 cdffb2 fffff5'),
             abyss=colors('081247 132676 0370c2 39caf9 ceffff'),
             surf=colors('073284 146fdb 33d2ff 96fffb f8ffff'),
             night=colors('0d0323 2f0b56 642ab1 be61ff f5d3ff'),
             edge=colors('41176b 7f1da2 d462fc f7b1ff fffbff'))

def setup(out,mode):
    art.setup(out,mode)
    (out/'Texture'/'Brushes.png').unlink()
    subprocess.run(['node',str(Path(__file__).with_name('channels.cjs')),str(out/'Texture')],check=True)

row={'Lava':0,'Weight':0,'Gold':0,'Crust':3,'Wake':0,'Heat':1,'Hot':0,'Slip':1,
     'Pool':2,'Wash':2,'Foam':2,'Shard':3,'Spirit':1}
class Paint(art.Paint):
    def prop(self,name,end,axis,size,ratio,tip,f):
        # A physical blade/gauntlet has a stable scale, the moving wake breaks away.
        if name=='Fist':
            # Let hot gas shine through the open cuff. The bright knuckles
            # remain solid and are the only part to reach the contact plane.
            s=np.array([[0,.18,.34,.55,.75,1.]])
            f=f*np.array([[0,.035,.18,.78,1,1.]])
        else:s=np.array([[0,1.]])
        v=np.array([[0.],[1.]])
        p=end+size*((s-tip)[...,None]*axis+(v-.5)[...,None]*side(axis)*ratio)
        self.page('Steel',name).grid(*p.transpose(2,0,1),s,v,(255,255,255),f)
    def film(self,name,a,b,ink,alpha,edge=1,seed=0):
        c=tones[ink]
        u=sample(len(a))
        mid=(a+b)*.5
        v=(b-a)*.5*np.asarray(edge)[...,None]
        t=self.t
        width=2*np.linalg.norm(v,axis=1)
        if max(width)<.16:return
        if name in ('Glint','Spec'):
            self.page('Incandescence' if name=='Glint' else 'Spec').strip(0,*mid.T,width,c[4],alpha)
            if self.full:self.page('Filaments','Plasma',2).strip(5,*mid.T,width*4,c[3],np.asarray(alpha)*.57)
            return
        if name=='Rock':
            p=mid[:,None,:]+v[:,None,:]*np.array([-1,-.64,.16,.89,1])[None,:,None]
            self.page('Flint').grid(p[:,:,0],p[:,:,1],0,0,c[[3,2,1,0,1]],alpha)
            return
        wet=name in ('Pool','Wash','Foam')
        hot=name in ('Gold','Heat','Hot','Shard','Lava')
        wisp=name in ('Spirit','Slip','Wake')
        hard=name=='Crust'
        k=seed*2.17+.41*len(name)
        r=gust(u,t*.87,k)
        r2=gust(u,t*1.11,k+17)
        mix=.13 if wet else .064 if hot else .19
        v*=1+mix*r2[:,None]
        y=mid+v*(mix*r)[:,None]
        if hard:
            bright=unit(.8+.2*r)
            cross=[-1,-.7,-.18,.62,1]
            band=[0,1,2,1,3]
            strength=[.86,1,1,1,.71]
        elif wet:
            bright=unit(.76+.22*r2)
            cross=[-1,-.65,-.16,.46,.88,1]
            band=[1,2,1,2,3,4]
            strength=[0,.85,.94,.98,.72,0]
        else:
            bright=unit(.67+.36*r) if wisp else unit(.83+.17*r)
            cross=[-1,-.41,.11,.68,1]
            band=[0,1,2,2,1] if not hot else [1,2,3,2,1]
            strength=[0,.41,.84,.42,0] if wisp else [0,.96,1,.81,0]
        p=y[:,None,:]+v[:,None,:]*np.array(cross)[None,:,None]
        self.page(name).grid(p[:,:,0],p[:,:,1],0,0,c[band],(bright*alpha)[:,None]*strength)
        # Ribbon cross sections compress towards the centre at high speed.
        # Keep material sampling within each brush's black gutter.
        uv=unit(u+.031*r+.085*np.sin(u*5-.42*t+k))
        z=row[name]
        brush=1.52 if wet or wisp else 1.13
        p=np.stack([y-v*brush,y+v*brush],axis=1)
        self.page('Fibre','Fibers').grid(p[:,:,0],p[:,:,1],uv[:,None],
              [(z+.012)*.25,(z+.96)*.25],c[4 if name=='Foam' else 3],(unit(.79+.24*r2)*alpha)[:,None])
        if name in ('Pool','Wash','Heat','Wake','Spirit','Weight','Slip'):
            # Rill uses two moving vector samples to displace the eroding edge.
            p=y[:,None,:]+v[:,None,:]*np.array([-1.21,-.41,.6,1.23])[None,:,None]
            scroll=u*(1.1+.32*cos(k))-.065*t+.039*r+k
            depth=np.array([.11,.39,.66,.92])[None,:]+r2[:,None]*.08
            self.page('Flow','Rill').grid(p[:,:,0],p[:,:,1],scroll[:,None],depth,c[[1,2,3,1]],
                                         np.asarray(alpha)[...,None]*[0,.78,.9,0])
        if not hard:
            lip=y+v*(.63+.19*r)[:,None]
            self.page('Crest').strip(0,*lip.T,np.minimum(2.5,width*.113)*unit(.62+.56*r2),c[4],np.asarray(alpha)*.83)
        if self.full and (hot or name in ('Spirit','Foam','Gold')):
            self.page('HotAir','Plasma',2).strip(5,*y.T,width*2.23,c[2],np.asarray(alpha)*bulge(u)*.32)

hits={'Crush':'honey','Smash':'red','Ruin':'heat','ExitWound':'chalk','SplashHit':'surf','Sever':'edge'}
def contact(name,ink):
    # Project forward along the actual damaging segment. Shards short of
    # the impact travel back towards the player, outflow passes the target.
    def draw(m,t):
        f=1-phase(t,1,8)
        size=1.37 if name in ('Ruin','Crush') else .89
        u=sample(15)
        m.burst(O,t,ink,33*size)
        if name in ('Smash','Ruin'):
            # A compressed white-hot fleck at contact, with torn chips ejected
            # mostly forwards. Clear the fist silhouette within four ticks.
            for j in range(10 if name=='Ruin' else 6):
                a=t-.29*(j%3)
                if not 0<=a<7:continue
                v=rot(1.31*sin(j*4.713+.69)+(.46 if j==2 else 0))
                d=8.5+6.8*sin(31*j+1.19)
                end=v*d*size*(.7+a*(1-.043*a))+Y*.26*a*a
                alpha=1-phase(a,1,6.6)
                b.chip(m,end,rot(j*3.9+.46*a),size*(12+4*sin(j))*alpha,'heat',alpha,j)
                b.beam(m,end-v*13*size*alpha,end,5*alpha,'ivory',alpha,'Spec')
        elif name=='Crush':
            for j in range(7):
                v=rot(1.78*sin(31*j+.7))
                p=v*(13+9*cos(24*j))*(t+.8)+Y*t*t*.48
                b.chip(m,p,rot(j*.72+t*.43),21*f,'stone',f,j)
                b.beam(m,p*.29,p,6*f,'ivory',f,'Gold')
        elif name=='ExitWound':
            for j in (-1,1):
                v=rot(j*.82)
                b.beam(m,-v*28,v*72,11*f,'chalk',f,'Hot')
            b.beam(m,-X*15,X*132,3*f,'chalk',f)
        elif name=='SplashHit':
            for i in range(4):
                e=rot(-1.2+i*.82)*(56+21*sin(i*8))*phase(t,-2,6)
                m.flow('Foam',bend(e*(1-f),e*.6-Y*17,e,u),15*f*bulge(u),ink,f,i)
        else:
            v=rot(-1.07)
            b.beam(m,-59*v,89*v,15*f,'night',f,'Shard')
            b.beam(m,-72*v,96*v,3*f,'edge',f)
    return draw
contacts={name:(12,contact(name,c)) for name,c in hits.items()}

def events(name):
    # Tick, origin, inherited local velocity, palette and gravity.
    if name in hits:
        for j in (-1,1):
            yield 0,O,V(7,5*j),hits[name],.42
    elif name=='Forgefall':
        for h in (5,6,7):
            yield h,b.head(h),.17*(b.head(h)-b.head(h-1)),'ivory',.32
    elif name=='Fault':
        for i in (-1,1):
            yield 8,b.bed,V(i*7,-9),'honey',1
        for i in range(5):
            h=14+i
            _,p,_=b.quake(h,i)
            yield h,p,(p-b.quake(h-1,i)[1])*.17,'ivory',.83
    elif name in b.forms:
        start=5 if name=='Knockout' else 3
        for h in range(start+1,start+7):
            p=b.jet(h,name)
            d=(p-b.jet(h-1,name))*.16
            yield h,p,d+side(b.norm(d))*(4 if h%2 else -4),'heat',.28
    elif name=='Sabot' or name=='Blast':
        yield 0,O,X*10,'chalk',.12
        if name=='Sabot':
            for i in (1,2,3):
                yield i,X*b.bore(i),V(14,2*sin(i*5)),'green',0
    elif name=='Breach':
        for i in range(5):
            yield 8,b.pellet(8,i),(b.pellet(8,i)-b.pellet(7,i))*.41,'chalk',.17
    elif name=='Spring':
        for j in (-3,-2,-1,1,2,3):
            h=10+(7*j)%4
            p=b.stream(h,j)
            yield h,p,(p-b.stream(h-1,j))*.61,'surf',1.21
        for h in (6,8,10):
            yield h,b.crown(h),.32*(b.crown(h)-b.crown(h-1)),'abyss',1.29
    elif name in ('Judgment','Decree'):
        for i in range(3):
            h=(6+15*i) if name=='Judgment' else (8 if not i else 15*i)
            for j in (-1,1):
                yield h,V(2,32),V(9*j,-6-2*i),'edge',.62
    elif name in ('Invoke','Wellcast'):
        yield 0,O,V(4,0),'edge' if name=='Invoke' else 'surf',.13

def particles(name):
    result=[]
    for i,(h,p,v,ink,g) in enumerate(events(name)):
        if i>1 and i%2==1 and name!='Spring':continue
        result.append(emitter(f'{ink} release {i}',h,p,v,2.7,g,tones[ink][3],8,3,
                              name in ('Spring','Smash','Ruin','Crush') and i%3==0))
    return result

def details(name,m,t):
    for j,(h,p,v,ink,g) in enumerate(events(name)):
        age=t-h
        if age<0 or age>12:continue
        if name in ('Fault','Forgefall','Crush'):
            shed(m,age,p,v,ink,2,437+j,g,7,3.2,.64)
            continue
        shed(m,age,p,v,ink,5,437+j,g,10,4.8 if name in hits else 3.1,.94)
        if name in ('Spring','SplashHit'):
            spray(m,age,p,v,ink,j,g)
        if name in ('Judgment','Decree','Breach','Spring','Knockout'):
            mist(m,age,p,v*.54,dict(Fault='stone',Judgment='night',Decree='night',
                 Spring='surf',Breach='green',Knockout='red')[name],j,59,11,g*.26,.58 if name=='Fault' else .33)
    if name in hits:
        fracture(m,O,t,hits[name],-.13,1.17 if name in ('Ruin','Crush') else .78)
    elif name=='Fault':
        fracture(m,b.bed,t-8,'ivory',1.22,.68)
        for i in range(5):
            age=t-13-i
            p=b.quake(t,i)[0]
            mist(m,age,p,V(5,-2),'stone',i+3,98,10,.16,.68)
            mist(m,age,p,V(7,-4),'honey',i+7,82,10,.19,.64)
            shed(m,age,p,V(6,-9),'honey',2,593+i,1.36,9,3.6,.65)
    elif name in b.forms:
        start=5 if name=='Knockout' else 3
        for i in range(4):
            h=start+2+i
            p=b.jet(h,name)
            d=(p-b.jet(h-1,name))*.15
            for j in (-1,1):
                v=d+side(b.norm(d))*j*(5+2*sin(i*4))
                mist(m,t-h,p,v,'red',j+i*7,68,10,.12,.56)
                shed(m,t-h,p,v,'heat',3,309+i+j,.9,9,3.7,1.13)
    elif name in ('Sabot','Blast'):
        for i in range(4):
            mist(m,t-i,O,V(4+1.8*i,-1-i*.4),'green',5+i,54,11,-.11,.32)
        fracture(m,X*7,t,'chalk',.08,.64)
    elif name=='Spring':
        for j in (-1,1):
            mist(m,t-8,b.source(t),V(j*5,-1),'surf',9+j,86,13,-.12,.61)
            for h in (8,10,12):
                pos=b.crown(h)
                d=(pos-b.crown(h-1))*.29+V(j*(9+.8*(10-h)),-5.2)
                shed(m,t-h,pos,d,'surf',7,940+h+j,1.9,12,5.7,1.43)
                mist(m,t-h,pos,d*.48,'surf',13+h+j,57,11,1.3,.61)
            for h in (6,8,11):
                spray(m,t-h,b.crown(h),V(6*j,-6+h*.2),'surf',h+j,1.27)
    elif name in ('Judgment','Decree'):
        for h in ([6,21,36] if name=='Judgment' else [8,15,30]):
            a=t-h
            if not 0<=a<12:continue
            p=V(3,38)
            fracture(m,p,a,'night',1.31,1.36 if name=='Decree' else .85)
            for j in range(9):
                v=V(11*sin(71*j+.8),-6-6*cos(31*j+.9))
                b.chip(m,p+v*a+Y*.41*a*a,rot(j+.3*a),15*(1-phase(a,2,10)),'night',.93,j)
