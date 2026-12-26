"""Editable material passes and detached emissions for Rush."""
from pathlib import Path
import subprocess
from math import sin,cos
import numpy as np
from Stage import V,rot,side,phase,unit
from motion import X,Y,O,sample,along,bulge
import art
from art import colors,tones,gust,mist,shed,fracture
from native import emitter
import rush as b

tones.update(
    scarlet=colors('320922 87112c db1728 ff6633 fff0b2'),
    silk=colors('9d1838 f44b32 ffad67 fff1bf fffdef'),
    copper=colors('3e1830 932329 f05c19 ffb932 fff8a9'),
    sun=colors('a32622 f36d21 ffd952 ffffbb fffff4'),
    jade=colors('052131 054644 048563 37e5a0 defee8'),
    sea=colors('08504b 0da680 60edbd afffdc f2fff7'),
    ash=colors('201825 39243a 624451 a56a56 fbbc86'),
    iris=colors('210b55 4817aa 8e37e2 d799ff ffdffc'),
    bolt=colors('6929bb a568fa e4bdff fffaff ffffff'),
    ice=colors('164bc1 24a2f8 6defef a0f8ff f6ffff'),
    cold=colors('081d5b 0c428e 0c7cd3 41dfff d7ffff'),
    metal=colors('0f121e 38425a 8691ac e1effe fff9e4'),
    white=colors('53c5ff 8dffff bdf3ff f3fffe ffffff'))
rows={'Slash':(.11,.196),'Steel':(.11,.196),'Squall':(.29,.465),'Mist':(.29,.465),
      'Fire':(.54,.70),'Soot':(.54,.70),'Frost':(.78,.94)}

def setup(out,mode):
    art.setup(out,mode)
    (out/'Texture/Brushes.png').unlink()
    subprocess.run(['node',str(Path(__file__).with_name('import.cjs')),str(out/'Texture')],check=True)

class Paint(art.Paint):
    def axe(self,p,a):
        u,v=np.array([[0.,1.]]),np.array([[0.],[1.]])
        x=(u*1024-686)*.098
        y=(v*413-160)*.098
        self.page('Beryl','Axe').grid(p[0]+cos(a)*x-sin(a)*y,p[1]+sin(a)*x+cos(a)*y,u,v)

    def film(self,name,a,b,ink,alpha,edge=1,seed=0):
        limit={'Slash':25,'Steel':19,'Edge':23,'Corona':23,'Fire':13,'Frost':14,'Squall':22}.get(name,12)
        if len(a)>limit:
            ids=np.rint(np.linspace(0,len(a)-1,limit)).astype(int)
            a,b=a[ids],b[ids]
            if np.ndim(alpha):alpha=alpha[ids]
        s=sample(len(a))
        t=self.t
        k=seed*1.827+len(name)*.29
        n=gust(s,t,k)
        c=tones[ink]
        mid=(a+b)*.5
        half=(b-a)*.5
        alpha=np.broadcast_to(alpha,len(s))
        if not np.any(alpha>.002):return
        w=np.linalg.norm(half,axis=1)
        if name=='Edge':
            self.page('Keen').strip(0,*mid.T,w*2,c[3],alpha)
            if self.full:
                self.page('Diffusion','Plasma',2).strip(5,*mid.T,4+w*5,c[1],.52*alpha)
            return
        if name in ('Fire','Soot','Squall','Mist','Frost'):
            mid=mid+half*(.24*n[:,None])
            half=half*(1+.21*gust(s,t,k+5.7)[:,None])
        if name in ('Squall','Mist','Soot','Fire','Frost'):
            alpha=alpha*(.44+.55*unit(.71+.69*gust(s,t,k+1.2)))
        cross,coverage,idx=([-1.08,-.66,0,.63,1.1],[0,.65,1,.81,0],[0,1,2,3,2])
        if name=='Shard':
            cross,coverage,idx=([-1,-.61,.21,.26,1],[.88,1,1,1,1],[0,2,1,4,2])
        elif name=='Slash':
            cross,coverage,idx=([-1,-.28,.45,.91,1],[0,.31,.75,1,1],[0,1,2,3,4])
        elif name in ('Corona','Steel'):
            cross,coverage,idx=([-1,-.36,.04,.31,1],[0,.7,1,.87,0],[0,2,3,2,1])
        elif name in ('Soot','Mist'):
            cross,coverage,idx=([-1.4,-.55,.4,1.19],[0,.93,.85,0],[0,1,2,1])
        def row(x):
            q=mid[:,None,:]+half[:,None,:]*np.array(x)[None,:,None]
            return q[:,:,0],q[:,:,1]
        tint=c[idx] if name in ('Shard','Slash') else c[idx]*(.92+.12*n[:,None,None])
        self.page(name).grid(*row(cross),0,0,tint,alpha[:,None]*coverage)
        if name in ('Slash','Steel','Squall','Fire','Frost'):
            u=s*.78-.046*t+k+.018*n
            v=np.array([.09,.33,.69,.9])[None,:]+(.061*np.sin(s*10+k-t*.42))[:,None]
            self.page('Slip','Rill').grid(*row([-1.19,-.53,.57,1.25]),u[:,None],v,
                       c[[1,2,3,2]],alpha[:,None]*[0,.72,.89,0])
        if name in rows:
            u=unit(s+.033*n+.06*np.sin(5*s-.34*t+k))
            shade=2 if name=='Soot' else 3 if name=='Mist' else 4
            self.page('Ridges','Strokes').grid(*row([-1.53,1.38]),u[:,None],rows[name],
                       c[shade],alpha[:,None]*(.56 if name in ('Soot','Fire') else .88))
        if name in ('Fire','Squall','Steel','Frost','Shard'):
            lip=mid+half*(.59+.18*n[:,None])
            width=np.minimum(w*.24,2.1)*unit(.39+.51*gust(s,t*1.16,k+.93))
            self.page('Crest').strip(0,*lip.T,width,c[4],alpha)
        if self.full and name in ('Corona','Fire','Steel','Frost','Squall'):
            self.page('Incandescence','Plasma',2).strip(5,*mid.T,w*2.93,c[2],.24*alpha)

hits={'Bloodsteel':'silk','Splinter':'sea','ArcBurn':'bolt','Spall':'sun','Rimebreak':'ice'}
def strike(name):
    def hit(m,t):
        ink=hits[name]
        f=1-phase(t,1,9)
        m.burst(O,t,ink,32 if name!='Spall' else 23)
        if name=='Bloodsteel':
            v=rot(-.64)
            b.beam(m,-42*v*f,96*v*phase(t,-1,3),12*f,'scarlet',f,'Steel')
            b.beam(m,-42*v*f,96*v*phase(t,-1,3),4*f,'silk',f)
        for j in range(7):
            v=rot(-.48+1.12*sin(j*4.56))*(5+6*sin(j*5.83)**2)
            p=v*(t+.71)*(1-.037*t)+Y*.43*t*t
            if name=='ArcBurn':
                if j%2==0:b.arc(m,b.wire(p*.19,p,8,37*j+t//2,6),6,f,j)
            elif name in ('Splinter','Rimebreak'):
                b.shard(m,p,b.norm(v+Y*t*.9),f*(12+11*cos(j)**2),7*f,'jade' if name=='Splinter' else 'ice',f,j)
            else:
                b.beam(m,p-v*1.92,p,3.6*f,ink,f)
    return hit
contacts={name:(12,strike(name)) for name in hits}

def events(name):
    if name in hits:
        yield 0,O,V(7,-3),hits[name],.46
    elif name in b.forms:
        i=b.forms[name]
        release=b.release[i]
        for t in (release-1,release+1,release+3):
            p=b.blade(t,i)
            yield t,p,.18*(p-b.blade(t-1,i)),'silk',.42
        if i==3:
            for j in range(4):
                t=10+j
                _,p,_=b.tear(t,j)
                yield t,p,(p-b.tear(t-1,j)[1])*.19,'copper',.67
        else:
            for t in (release+2,release+4,release+6):
                p=b.cutPoint(t,i)
                yield t,p,.22*(p-b.cutPoint(t-1,i)),'silk',.32
    elif name=='Tomahawk':
        for t in range(5,24,3):
            yield t,b.tooth(t),(b.tooth(t)-b.tooth(t-.5))*.35,'sea',.28
    elif name=='Discharge':
        for t in (2,4,5):yield t,b.spark(t),V(6,-4),'bolt',.74
    elif name=='Fulmination':
        for j in range(4):yield 6+j%2,O,rot(j*1.87)*9,'bolt',.28
    elif name=='Capacitor':yield 1,O,X*5,'iris',0
    elif name=='Exhaust':
        yield 0,-X*87,-X*8,'sun',.4
        yield 1,O,X*7,'copper',.19
    elif name in ('Booster','Battery'):
        for i in ([-1,0,1] if name=='Battery' else [0]):
            for t in (3,7,10):yield t,b.missile(t,i)-X*21,V(-9,-i*3),'sun',.16
    elif name=='Detonation':
        for j in range(9):
            t=3+j%4
            p,v,_=b.lobe(t,j)
            yield t,p,(p-b.lobe(t-1,j)[0])*.82,'sun',.96
    elif name in ('Hailshot','Whiteout'):
        for t in range(5,16,2):
            j=t%5-2 if name=='Whiteout' and t>6 else 0
            p=b.arrow(t,j)
            yield t,p,(p-b.arrow(t-1,j))*.18,'ice',.48
    elif name=='Bowstring':yield 4,O,X*7,'ice',.3

def particles(name):
    return [emitter(f'{ink} flecks {i}',tick,p,v,2.9,g,tones[ink][3],8,3,i%3==0)
            for i,(tick,p,v,ink,g) in enumerate(events(name)) if i%2==0]

def details(name,m,t):
    for i,(tick,p,v,ink,g) in enumerate(events(name)):
        age=t-tick
        shed(m,age,p,v,ink,5,913+i,g,11,4.6 if name in hits else 3.7,1)
        if name in ('Detonation','Exhaust'):
            mist(m,age-3,p,v*.38,'ash',i,87,12,-.31,.57)
            mist(m,age,p,v*.36,'copper',i+4,62,6,-.17,.39)
        if name in ('PyreCut','Tomahawk','Whiteout'):
            mist(m,age,p,v*.47,dict(PyreCut='scarlet',Tomahawk='jade',Whiteout='cold')[name],i,48,8,-.31,.35)
    if name in hits:
        fracture(m,O,t,hits[name],-.38,.96 if name!='Spall' else .56)
    if name=='Discharge' and 2<=t<=12:
        k=b.wire(O,b.spark(t),23,27+t//2,11)
        for i in (4,10,18):
            v=k[i+1]-k[i]
            intensity=(1-phase(t,7,12))*(.74+.25*cos(t*1.3+i))
            m.page('Ion','Plasma',2).card(1,k[i],62,39,np.arctan2(v[1],v[0]),tones['iris'][2],intensity*.61)
    if name=='Detonation':
        fracture(m,O,t,'sun',-.18,1.68)
        for j in range(6):
            mist(m,t-3-j%3,O,rot(1.3*j)*9,'copper',j,116,9,-.29,.29)
            hot=phase(t,-1,3)*(1-phase(t,4,9))
            p=b.lobe(t,j)[0]*.67
            m.page('Pressure','Plasma',2).card(1,p,109,88,j*1.3,tones['copper'][3],hot*.53)
