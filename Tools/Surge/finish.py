"""Surface response, local ImageGen masks, and world-space secondary motion."""
from math import sin,cos,pi
from pathlib import Path
import shutil
import numpy as np
from Stage import V,unit,phase,rot,side
from motion import along,bend,bulge,sample,X,Y,O
import actions as act
import fronts
import art
from art import tones,colors,gust,fracture,mist,shed
from native import emitter

tones.update(
    jade=colors('071531 094851 00a182 5bffca d4fff1'),
    mint=colors('013344 04ad85 73e79d c7ffae fcffeb'),
    steel=colors('120f36 302582 5162ee 8bdfff eefdff'),
    silver=colors('272275 5769c6 92ccff d9eaff fffaff'),
    frost=colors('071750 005cbc 19b0fe 70ecff ecffff'),
    ruby=colors('240925 6a0e26 d31929 ff6a1d ffe89e'),
    ash=colors('0d0920 341028 852230 fd4430 ffbd72'))
art.wet.add('Silk')
art.solid.add('Edge')
art.brilliant.update(['Silk','Edge'])

def setup(out,mode):
    art.setup(out,mode)
    shutil.copyfile(Path(__file__).with_name('Surface.png'),out/'Texture/Surface.png')

# White brush fibres, glass microfractures, pressure smoke and granular debris.
rows={'fibre':(.068,.254),'glass':(.313,.479),'smoke':(.519,.711),'grit':(.772,.942)}

class Paint(art.Paint):
    def texture(self,label,row,a,b,uv,tint,alpha):
        p=np.stack([a,b],axis=1)
        self.page(label,'Surface').grid(p[:,:,0],p[:,:,1],np.clip(uv,0,1)[:,None],
                                       rows[row],tint,np.asarray(alpha)[...,None])

    def film(self,name,a,b,ink,alpha,edge=1,seed=0):
        t=self.t
        s=sample(len(a))
        k=seed*3.2
        colour=tones[ink]
        r=gust(s,t,k)
        if name=='Trace' and len(a)>15:
            # Keep the original sampling of long arcs all the way to the edge.
            mid=(a+b)*.5
            width=np.linalg.norm(b-a,axis=1)
            self.page('Filament').strip(0,*mid.T,width,colour[4],alpha)
            if self.full:self.page('FilamentLight','Plasma',2).strip(5,*mid.T,6,colour[2],.36*alpha)
            return
        if name in ('Heavy','Surge'):
            # The greatsword pares off a ragged, heavy sheet of compressed air.
            # Indented underside and intermittent frost leave the tip exposed.
            width=b-a
            pulse=unit(.71+.51*r)
            aa=a+width*(.28*pulse)[:,None]
            bands=np.array([0,.37,.54,.84,.94,1.])
            p=aa[:,None,:]+(b-aa)[:,None,:]*bands[None,:,None]
            c=colour[[0,0,1,2,3,4]]
            self.page(name).grid(p[:,:,0],p[:,:,1],0.,0.,c*(.89+.12*r[:,None,None]),
                                    np.asarray(alpha)[...,None]*[0,.67,.9,.97,1,.81])
            self.texture('Streak','smoke',aa-width*.45,b+width*.13,s+.024*r,
                         colour[3],alpha*(.59+.23*r))
            self.texture('Streak','grit',aa-width*.65,b+width*.13,1-s+.07*r,
                         colour[4],alpha*(.76+.24*r))
            self.texture('Sheen','fibre',aa+width*.34,b+width*.14,s+.08*r,
                         colour[4],alpha*(.53+.4*r))
            p=b[:,None,:]-width[:,None,:]*np.array([.85,.58,.19,0])[None,:,None]
            self.page('Flow','Rill').grid(p[:,:,0],p[:,:,1],(.87*s-.06*t)[:,None],
                np.array([.11,.37,.69,.93])[None,:]+.04*r[:,None],colour[[0,1,3,4]],
                np.asarray(alpha)[...,None]*[0,.75,.94,.1])
            return
        if name in ('Blade','WindSlice'):
            # The edge stays sharp. The translucent underside erodes first.
            mid=(a+b)*.5
            v=(b-a)*np.asarray(edge)[...,None]
            b=mid+v*.5
            a=mid-v*(.5+.12*r[:,None])
            grid=np.array([0,.21,.57,.79,.92,1.])
            p=a[:,None,:]+(b-a)[:,None,:]*grid[None,:,None]
            light=colour[[0,0,1,2,3,4]]
            weight=(.88+.085*r)[:,None,None]
            self.page(name).grid(p[:,:,0],p[:,:,1],0.,0.,light*weight,
                np.asarray(alpha)[...,None]*[0,.57,.81,.94,.98,.78])
            u=s+.062*np.sin(9*s-.42*t)+.021*r
            self.texture('CutFibres','fibre',a,b+v*.12,u,colour[3],.92*alpha)
            self.texture('DryEdge','fibre',a+v*.38,b+v*.08,1-s+.03*r,colour[4],
                         alpha*unit(.48+.45*r))
            # The moving material occupies the middle of the blade, leaving
            # its edge and the opaque character entirely readable.
            p=mid[:,None,:]+v[:,None,:]*np.array([-.49,-.12,.26,.49])[None,:,None]
            self.page('Flow','Rill').grid(p[:,:,0],p[:,:,1],(u-.051*t)[:,None],
                    np.array([.06,.33,.66,.87])[None,:]+.055*r[:,None],colour[[0,1,3,2]],
                    np.asarray(alpha)[...,None]*[0,.92,.87,0])
            return
        if name in ('ShadowFacet','GlassFacet'):
            dark=name=='ShadowFacet'
            # Rotating internal reflection. The long face goes from midnight
            # blue at the foot to glacier cyan, picked out with a white edge.
            uv=s+.026*np.sin(14*s-.52*t+k)
            v=b-a
            tint=colour[[0,1,1,2,3]] if dark else colour[[4,3,2,1,4]]
            p=a[:,None,:]+v[:,None,:]*np.array([0,.1,.26,.84,1])[None,:,None]
            shear=.55+.48*s+.22*np.sin(s*9-.71*t+k)
            self.page(name).grid(p[:,:,0],p[:,:,1],0.,0.,tint*shear[:,None,None],alpha*.98)
            self.texture('Refraction','glass',a,b,uv,colour[4],alpha*(.48 if dark else .94))
            self.texture('Rime','grit',a-v*.23,b+v*.21,1-uv,colour[4],alpha*unit(1.4-1.92*s))
            # Split the glass into oblique planes. Each white seam breaks
            # from a moving point on the crystal rather than a fixed card.
            if not dark:
                for j in (0,1,2):
                    index=int(2+j*4+1.4*sin(k*7+j+.1))
                    end=min(len(s)-1,index+4)
                    top=a[index]+v[index]*.31
                    sliver=np.stack([top,b[index+1],a[end]])
                    shade=np.stack([top,b[index+1],b[end]])
                    f=np.stack([sliver,shade],axis=1)
                    light=.28+.24*sin(j*4+t*.63+k)
                    self.page('IceVeins').grid(f[:,:,0],f[:,:,1],0.,0.,colour[[4,1]],alpha*light)
                    self.page('IceVeins').strip(0,*sliver.T,[0,1.4,0],colour[4],alpha*.8)
            split=(t*.126+k*.35)%1.54-.22
            shine=unit(1-np.abs(s-split)*6)*alpha
            self.page('IceGlint').strip(0,*((a+b)*.5).T,2.7*shine,colour[4],shine)
            return
        super().film(name,a,b,ink,alpha,edge,seed)
        if name in ('Flame','Cutter','Wind','Gust','Slipstream','Silk'):
            row='fibre' if name in ('Cutter','Silk') else 'smoke'
            q=b-a
            self.texture('Striation' if row=='fibre' else 'Vapour',row,
                         a-q*.21,b+q*.27,s+.052*r,colour[3],alpha*(.61 if row=='fibre' else .53))
        if name=='Edge' and self.full:
            self.page('RimLight','Plasma',2).strip(1,*((a+b)*.5).T,16,colour[3],
                                                  .61*alpha*bulge(s))

hits={'JadeChips':'mint','FrostChips':'frost','MoonDust':'steel','Percussion':'gold','Carbon':'ruby'}
def contact(name,ink):
    def play(m,t):
        power=1-phase(t,1,10)
        m.burst(O,t,ink,33)
        u=sample(9)
        for j in range(7):
            phi=(1.4*sin(j*7.83) if j<5 else pi+sin(7*j)) + (.31 if name=='MoonDust' else 0.)
            v=rot(phi)*(5+3.8*sin(16*j))
            start=v*max(0,t-1.49)
            p=v*(t+1)
            if name in ('Carbon','FrostChips'):p+=Y*(.23*t*t)
            m.flow('Trace',along(start,p,u),3.4*bulge(u),'silver' if j%3==0 else ink,power)
        if name in ('JadeChips','MoonDust'):
            d=rot(.37 if name=='JadeChips' else -.59)
            m.flow('Trace',along(-d*36,d*65,u),2.6*bulge(u),ink,1-phase(t,1,5))
    return play
contacts={k:(12,contact(k,c)) for k,c in hits.items()}

# Motion sampled at the point of release, shared by the native emitters and
# the larger, faceted fragments that spin off their parents.
swords={'Jade':13,'Flourish':13,'Whirl':16,'Moonbreak':20}

def cut_events(name):
    for h in range(3,swords[name],2):
        if name=='Moonbreak' and 9<=h<13:continue
        p=act.tip(name,h)
        v=(p-act.tip(name,h-1))*.103
        yield h,p,v

def ice_events(name):
    instant=name=='Shatter'
    for start in ([0] if instant else [0,17,34]):
        for h in range(14):
            for base,p,w,age,k in act.volley(start+h,instant):
                # Crossing each of these ages once makes emission follow
                # the uneven rise and break times of individual spires.
                if 1<=age<2:yield start+h,base,(p-base)*.119,k,False
                if 8<=age<9:yield start+h,p,(p-base)*.018,k,True

def wind_events(name):
    if name=='Gale':
        for h in range(1,12,2):
            k=[3,13,23][h%3]
            p=fronts.gale(h)[k]
            yield h,p,(p-fronts.gale(h-1)[k])*.29,'mint'
    else:
        for h in (1,2,4,6,8):
            for back in (False,True):
                k=5+h%4
                p=fronts.breaker(h,back)[k]
                v=(p-fronts.breaker(h-1,back)[k])*.29
                yield h,p,v-Y*3.4,'silver'

def spray_front(name,m,t):
    for h,p,v,ink in wind_events(name):
        u=t-h
        if not 0<=u<9:continue
        shed(m,u,p,v,ink,6,901+h,.5,8,3.,1)
        grit(m,p+v*u,v,ink,2,u)
        if name=='Gale':
            mist(m,u,p,v*.56,'jade',h,36,8,-.07,.65)
        else:
            mist(m,u,p,v*.57,'steel',h,72,9,.37,.86)
            mist(m,u,p,v*.46,'moon',h+13,44,8,.48,.65)
            if h in (2,4,6):
                shed(m,u,p,V(v[0],-3),'moon',5,328+h,.54,8,6.1,.86)
                fracture(m,p,u,'silver',0,.52)

def particles(name):
    out=[]
    def emit(event,h,p,v,ink,n=3,spread=2.1,g=.2,life=8,ribbon=False):
        node=emitter(event+str(len(out)+1),h,p,v,spread,g,tuple(tones[ink][3]),life,n,ribbon)
        for scale in node.findall('ScalingValues/Fixed/Scale/*'):
            scale.text='.069' if ink in ('silver','mint','gold') else '.086'
        out.append(node)
    if name in hits:
        for i in (-1,1):
            emit('Impact',0,O,V(4,i*3.7),hits[name],4,3.3,.32,8,i==1)
    elif name in ('Gale','Rumble'):
        for h,p,v,ink in wind_events(name):
            emit('Shave',h,p,v,ink,3,2.7,.28,6,h==2)
    elif name in swords:
        for h,p,v in cut_events(name):
            emit('Cut',h,p,v,'silver' if name=='Moonbreak' else 'mint',3,2.2,.25,7,h in (5,15))
    elif name in ('Shatter','Glacier'):
        for h,p,v,k,broken in ice_events(name):
            if broken:
                emit('Chip',h,p,v+X*k*1.53,'frost',3,2.7,.67,8,k==0)
            elif k==0:emit('Split',h,p,v,'silver',6,4.5,.28,9)
    elif name=='Meteor':
        for h in (6,9,12,15):
            emit('Ablate',h,act.stone(h),.21*(act.stone(h)-act.stone(h-1)),'ruby',3,4.1,-.36,8)
        for i in [-5,-4,-2,0,1,3,6]:
            p=act.fire_tip(22,i)
            emit('Ignition',22,p,(p-act.fire_tip(21,i))*.33,'ember',4,3.8,.45,15,i in (3,-4))
    elif name in ('Frostcast','Firecast'):
        emit('Focus',1,O,V(3,-1),'frost' if name=='Frostcast' else 'gold',5,2.8,.08,8)
    elif name=='Breech':
        emit('Blast',0,O,V(11,-2),'gold',6,3.6,.17,9,True)
    else:
        for h in range(17 if name=='Rebound' else 2,32,4):
            emit('Peel',h,O,V(2,-.6),'gold',3,2.1,.15,6)
    return out

def grit(m,p,velocity,ink,size,age):
    # Sample a short section of the grit row, then pull it apart as it cools.
    u=sample(7)
    n=side(velocity)*.54
    q=along(p-velocity*1.3,p+velocity*4.5,u)
    f=(1-phase(age,2,10))*bulge(u,.46)
    w=n*(size*(1+.14*age)*f[:,None])
    m.texture('Dust','grit',q-w,q+w,u,tones[ink][3],f)

def blade_flecks(name,m,t):
    heavy=name=='Moonbreak'
    ink='silver' if heavy else 'mint'
    for h,p,v in cut_events(name):
        age=t-h
        if not 0<=age<10:continue
        shed(m,age,p,v,ink,5,213+h,.37,9,3,.88)
        grit(m,p+v*age*.7,v,ink,1.6,age)
        if h in (5,7,15):
            mist(m,age,p,v*.46,'steel' if heavy else 'jade',h,42,8,.03,.47)

def debris(m,h,p,v,i,ink,life,w,gravity):
    if h<0 or h>=life:return
    q=p+v*h+Y*(.5*gravity*h*h)
    spin=rot(.64*i+h*(.36+.15*cos(12*i)))
    fade=1-phase(h,life*.39,life)
    size=w*fade*(.68+.24*sin(h*.65+i))
    axis=spin*size
    n=side(axis)*(.2 if ink=='frost' else .43)
    a=np.array([q-axis,q+n,q+axis*.62])
    b=np.array([q-axis,q-n*1.57,q+axis*.62])
    c=tones[ink]
    page=m.page('Debris')
    points=np.stack([a,.43*a+.57*b,b],axis=1)
    page.grid(points[:,:,0],points[:,:,1],0.,0.,c[[0,2,4]],fade)
    if h<3 and ink!='frost':m.page('Glitter','Plasma',2).card(1,q,w*2,w*2,0,c[3],.42*fade)

def ice_chips(name,m,t):
    for h,p,v,k,broken in ice_events(name):
        age=t-h
        if not 0<=age<13:continue
        if broken:
            # A large shard pitches forward off the peak. Smaller transparent
            # chips follow the velocity of its fracture plane before falling.
            delta=v+V(3+k*1.51,-1)
            shed(m,age,p,delta,'silver',5,400+h+k,1.4,10,4.6,.88)
            for j in range(5):
                n=k*13.4+j*7.41+h
                vel=delta*.61+V(6.2*sin(3*n)+k,2.6*cos(n)-.7)
                base=p+V(9*cos(n),9*j)
                debris(m,age,base,vel,n,'frost',12-j,18+9*sin(n),1.59)
            if k==0:
                fracture(m,p,age,'frost',-.45,.79)
                mist(m,age,p+Y*21,v*.24,'frost',h+9,91,10,.88,.7)
            mist(m,age,p,v*.25,'moon',h+k,42,9,.59,.69)
        else:
            wind=v*.44+V(3+1.9*k,-1.3)
            for j in (-1,1):
                debris(m,age,p,wind+V(j*4,-2.6),7*h+3*j,'frost',10,12,1.2)
            mist(m,age,p,wind,'frost',k,63+6*abs(k),12,.63,.81)
            shed(m,age,p,wind,'silver',6,203+k+h,.46,10,4.4,.76)
            grit(m,p+wind*age,wind,'silver',3,age)
            if k==0:fracture(m,p,age,'frost',-.95,.79)
    # Frozen dust fans out under the moving pressure ridge.
    for h in range(max(0,t-9),t+1):
        # The last five frames are recovery, never a fourth release.
        bank=2 if name=='Shatter' else min(2,h//17)
        a=h if name=='Shatter' else h-17*bank
        if a not in (2,4,6,8):continue
        p=V(-79+(183+40*bank)*phase(a,-2,8),24)
        mist(m,t-h,p,V(4,-4),'moon',h+5,52,9,.31,.66)
        shed(m,t-h,p,V(5,-6),'frost',4,198+h,.82,9,3.,1)

def fallout(m,t):
    for h in range(6,18,2):
        p=act.stone(h)
        v=(p-act.stone(h-1))*.29
        age=t-h
        if not 0<=age<12:continue
        shed(m,age,p,v,'ember',5,609+h,.09,10,5.2,1.2)
        mist(m,age,p,v*.44,'ash',h,72,10,-.44,.78)
        grit(m,p+v*age,v,'gold',4,age)
    if t<18:return
    a=t-18
    fracture(m,O,a,'gold',.34,1.48)
    for i in range(-6,7):
        h=20+abs(i)%5
        p=act.fire_tip(h,i)
        vel=(p-act.fire_tip(h-1,i))*.36
        age=t-h
        if not 0<=age<20:continue
        shed(m,age,p,vel,'gold' if i%2 else 'ruby',5,236+i,.63,14,3.6,1.2)
        debris(m,age,p,vel+V(sin(i)*3,-3.2),i,'ash',18,13+6*cos(i*6.7),1.21)
        mist(m,age,p,vel*.32,'ash' if i%2 else 'ruby',i,73,17,-.08,.78)
        if i%2==0:
            grit(m,p+vel*age*.83,vel,'gold',2.7,age)
    for j in (-1,1):
        mist(m,a-4,V(72*j,8),V(7*j,-.8),'ash',j,80,17,-.16,.94)
        shed(m,a-2,V(j*63,2),V(j*10,-3),'gold',7,735+j,.62,14,3.9)

def rifle(name,m,t):
    if name=='Breech':
        for j in (-1,1):
            v=V(9,2*j)
            shed(m,t,O,v,'gold',7,442+j,.32,10,3.5)
            mist(m,t-1,X*36,V(4,2*j-.96),'sand',j,51,11,-.46,.7)
            grit(m,X*17+v*t*.63,v,'gold',2,t)
        return
    reverse=name=='Rebound'
    if reverse and t<17:
        r=24+101*phase(t,0,16)
        for j in (-1,1):
            p=X*(j*r)
            m.flare(p,17,.32,'gold')
            for h in (3,7,11):
                base=X*j*(24+101*phase(h,0,16))
                shed(m,t-h,base,V(j*4,-.3),'gold',4,98+h+j,.17,7,2.4)
        return
    age=t-(17 if reverse else 0)
    if not reverse:fracture(m,O,t-16,'gold',.17,.98)
    for h in range(1,32,3):
        a=age-h
        if not 0<=a<9:continue
        # Strip metal from the travelling nose, leaving it in the wake.
        v=V(-10,1.62*cos(13*h))
        shed(m,a,O,v,'gold',4,980+h,.11,8,2.6,.8)
        mist(m,a,O,v,'sand',h,31,8,-.23,.73)
        grit(m,v*a,v,'gold',1.35,a)

def details(name,m,t):
    if name in swords:blade_flecks(name,m,t)
    elif name in ('Glacier','Shatter'):ice_chips(name,m,t)
    elif name in ('Gale','Rumble'):spray_front(name,m,t)
    elif name=='Meteor':fallout(m,t)
    elif name in ('Frostcast','Firecast'):
        ink='frost' if name=='Frostcast' else 'ember'
        shed(m,t,O,V(2.6,-.8),ink,6,905,.04,10,2.8,.73)
        mist(m,t,O,V(1.5,-.3),ink,55,28,10,-.23)
    elif name in hits:
        ink=hits[name]
        phi={'JadeChips':.31,'MoonDust':-.63,'FrostChips':-1.21,'Percussion':0,'Carbon':-1.76}[name]
        fracture(m,O,t,ink,phi,1 if name=='Percussion' else .7)
        if name in ('Carbon','FrostChips'):
            for i in range(6):
                v=V(5*sin(i*4),-4-5*cos(8*i))
                debris(m,t,O,v,i,'ash' if name=='Carbon' else 'frost',11,11,.93)
        elif name=='Percussion':
            mist(m,t,O,V(3,-1),'sand',23,56)
            shed(m,t,O,V(10,-1),'gold',9,945,.22,9,3.9)
        else:
            shed(m,t,O,rot(phi)*6,ink,8,56,.33,10,3.1)
    else:rifle(name,m,t)
