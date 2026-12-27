"""Launch, displacement and break-up. All times are simulation frames at 60 Hz.
Local motion lives here. Translation comes from WakeTrace and WhaleArrow.
"""
from math import pi, tau, sin, cos, atan2
from functools import partial
import numpy as np
from Stage import V, rot, side, delta, ease, phase, unit, key
from motion import sample, along, bend, curve, bulge, O, X, Y
from boards import run, obj, facet, point, pigment


def drop(m,p,v,w,length,alpha,ink='surf',hot=False):
    if alpha < .01 or w < .32:return
    a=atan2(v[1],v[0])
    d=rot(a)
    # Rounded head and pinching neck. The offset highlight sits on the
    # falling side of a droplet and separates as it breaks off the lip.
    k=np.array([-.64,-.28,.01,.21,.36])
    radius=w*np.array([.04,.22,.44,.49,.07])
    path=p+d*length*k[:,None]
    xy=path[:,None]+side(d)*(radius[:,None]*[-1,-.29,.51,1])[...,None]
    c=pigment[ink]
    cols=c[[1,2,4,3]] if not hot else c[[1,3,4,4]]
    if m.bare:cols=c[3]
    m.page('Teeth').grid(*xy.transpose(2,0,1),0,0,cols,alpha)
    if hot:m.glare(p,length*1.8+5,w*3.7+3,a,ink,.26*alpha)


def spray(m,t,start,p,v,g,w,life,ink='surf',drag=.032,hot=False):
    h=t-start
    if h<0 or h>=life:return
    f=h/life
    age=h*(1-.5*h*drag)
    at=p+v*age+Y*(h*h*.5*g)
    vel=v*(1-h*drag)+Y*(h*g)
    drop(m,at,vel,w*(1-.44*f),w*(1.3-.28*f)+np.linalg.norm(vel)*.82,
        (1-ease((f-.54)/.46)),ink,hot)


def coin(m,t,p,w,theta,turn,fade):
    # In-plane spin followed by the foreshortening of a banking disk.
    c,s=cos(turn),sin(turn)
    def project(u,v,x,y):
        return c*x-s*y,(s*x+c*y)*(.33+.12*cos(.76*t))
    d=rot(theta)
    obj(m,'Core','Flake',p+side(d)*1.72,w,w*1.06,theta,ink='brass',
        tint=(178,111,72),warp=project,alpha=fade)
    obj(m,'Coat','Flake',p,w,w*1.06,theta,ink='nacre',warp=project,alpha=fade)
    rim=p+d*w*.32-side(d)*w*.10
    m.glint(rim,theta,13+8*sin(t),2,'gilt',fade*(.55+.44*cos(t*1.48)))
    m.glare(p,w*1.8,w*.82,theta,'sea',.34*fade)


def skipstone(m,t):
    u=sample(12)
    up=1-phase(t%8,1,6)
    z=.65+.35*sin(pi*(t%8)/8)
    n=unit(t*.7+.3)
    p=along(V(-41*n,6-11*up),O,u)
    p[:,1]+=np.sin(pi*u)*(-2+3.1*up)
    run(m,p,14*z*u**.78*bulge(u,.26),'sea',.83*u**.51,form='spray',seed=.33)
    coin(m,t,O,31+2*sin(1.23*t),.17*up-.09,-t*.6,1-phase(t,21,24))
    if t%8<4:
        h=t%8
        spray(m,h,0,V(-12,1),V(-7.2,3.3),.5,2,5)


def kick(m,t,end=False):
    # The first bounce pushes a low sheet in the direction of flight.
    # A separate backwash begins a beat later. Uneven fingers along that
    # lip thin, break off and keep the local momentum of the water.
    u=sample(16)
    n=11 if end else 8
    f=unit((t+.25)/n)
    dim=1-phase(t,n-3,n+1)
    if dim>0:
        r=phase(t,-.9,n*.72)
        pos=V((4+9*r),-5-8*sin(pi*f))
        base=along(pos-X*(15+45*r),pos+X*(15+34*r),u)
        # A low outward-moving pressure ridge. Its lower edge stays near
        # the plane of impact as the lips on either side separate.
        base[:,1]+=4.2*np.cos(7*u-1.18*t)+6.3*bulge(u,.82)
        base[:,1]+=3.6*np.sin(11*u-.64*t)*r
        run(m,base,(12+6*r)*bulge(u,.74),'sea',dim,form='water',seed=2.3)
        if t>=2:
            foam=base[2:13].copy()
            foam[:,1]+=3.5*np.sin(12*u[2:13]-.77*t)-5.7
            run(m,foam,(10+5*r)*bulge(sample(len(foam)),.68),'surf',dim*r*.89,form='foam',seed=1.62)
        for j,delay,width,lift in [(1,0,26,32),(-1,1,18,19),(1,2,13,14)]:
            if t<delay:continue
            o=unit((t-delay)/n)
            g=phase(o,-.13,.93)
            d=1-phase(o,.53,.96)
            p0=V(3*j,-3)
            a=V(j*(9+lift*g*1.63),-4-lift*sin(o*pi))
            p=bend(p0,V(j*lift*g,-5-lift*.27),a,u)
            w=width*bulge(u**1.47,.64)*(1+.21*np.sin(13*u-t*.77))
            run(m,p,w,'sea' if not delay else 'surf',d*dim,form='water' if not delay else 'spray',seed=j*delay)
            k=unit((o-.21)*3)
            if k:
                q=p[4:]+V(0,-6*k)
                run(m,q,w[4:]*.65,'surf',k*d*.83,form='foam',seed=1.75+j)
    for turn,x,vx,vy,w,l in [(.5,8,7.6,-8.7,3.4,11),(2,21,5,-6.3,5,8),(2.9,17,9,-3,1.6,6),
                              (1.3,-6,-4.2,-7.4,3.8,8),(2,-8,-7,-4.1,1.9,6),(3.7,3,2.3,-4.8,2.5,6)]:
        spray(m,t,turn,V(x,-6),V(vx,vy),1.13,w,l,'surf' if x>0 else 'sea')
    m.glare(O,66,32,0,'sky',.41*(1-phase(t,0,6)))
    m.glint(V(1,-3),-.04,34,3.7,'surf',1-phase(t,1,5))


def crestpoint(t,sign):
    # Centre of the moving damage sample in WakeRefrain.
    f=unit(((t+14)/33-.42)/.58)
    return V(sign*(13+91*f),-137*sin(pi*f))


def displacement(m,age):
    # The upper crown is advected as a single sheet. Sections differ in
    # weight, launch time, terminal height and return, but the two outside
    # sections track the actual sweep. Gaps open first behind the left lip.
    u=sample(45)
    x=2*u-1
    fill=phase(age,-1.5,5.6)
    rise=phase(age,-1,7)
    swell=phase(age,6,13)
    fade=1-phase(age,11,18)
    edge=crestpoint(age,1)
    # The surface stays continuous as the crest overtakes the slower
    # core. Local pressure lifts a broad hump, then pinches the leading lip.
    a=x*edge[0]+(1-x*x)*(7+3.23*np.sin(9*u-age*.62))
    def pocket(at,r):
        return np.exp(-((u-at)/r)**2)
    lip=12.6*pocket(.123,.096)-13.8*pocket(.32,.105)+9.7*pocket(.456,.061)
    lip+=-16.3*pocket(.59+.041*sin(age*.41),.119)+24.1*pocket(.83,.116)
    jitter=2.87*np.sin(u*30-age*.65)+1.83*np.cos(u*52-age*.76)
    top=edge[1]+(1-x*x)*(-5+84*swell*(1-.63*x)-17*rise*(1-swell)*(1-x*x))
    top+=(lip+jitter)*fill*bulge(u,.26)
    # Reduce height non-uniformly as the water falls. Fade exposed holes
    # first. The inside of the sheet is darker, the raised rim is silver.
    top=np.minimum(-2,top)
    v=np.array([0,.08,.21,.34,.5,.64,.79,.88,.95,.978,1])[None,:]
    base=fill*(31+13*x)
    sag=phase(age,8,16)*(15+31*np.sin(7*u-.42))
    radius=np.maximum(4,12+base)
    p=x*radius
    lx=p[:,None]*(1-v)+a[:,None]*v
    lx+=v*(1-v)*(-x[:,None]*(edge[0]-17)*1.48+11*np.sin(5*x[:,None]-10*v-age*.5))
    lx+=v**4*(1-x[:,None]**2)*7.4*np.sin(8*u[:,None]-.4*age)*fill
    ly=(3+5*np.sin(13*u)*fill)[:,None]*(1-v)+top[:,None]*v+(v*(1-v))*(-35+sag[:,None])
    # A slower rotating eddy on the underside. No stirred-up pixels
    # beyond the narrow strip which peels off the translucent face.
    z=unit(.59+.34*np.sin(15*lx/124+8*v-.67*age)+.15*np.cos(29*u[:,None]-.8*age))
    integrity=unit(1-(abs(x)[:,None]**3)*.88)
    gap=phase(age,6+3*x[:,None],13+2*x[:,None])*(.54+v*.87)
    alpha=unit(integrity-gap+.69*(z-.25))*fade*phase(age,-.4,2.5)
    # Tear the decelerating surface into larger lobes. In particular break
    # the bottom away before the ballistic sheets upper-left and upper-right.
    holes=phase(age,6,12)*phase(.64-v,.08,.68)*(.7+.3*np.sin(u[:,None]*21+v*4.3+age*.31))
    alpha*=unit(1-1.32*holes)
    c=pigment['sea']
    if m.bare:
        m.page('Plane').grid(lx,ly,0,0,c[2],alpha)
    else:
        palette=c[[0,1,2,2,1,1,2,2,3,4,3]]
        m.page('Plane').grid(lx,ly,0,0,palette*(.68+.32*z[...,None]),
                         alpha*[.05,.73,.92,.95,.96,.91,.89,.89,.9,.98,.56])
        # Local compression at the top edge. Break a single highlight into
        # wide wet facets rather than lifting the whole column to white.
        s=u[:,None]+.042*np.cos(9*lx/97+.81*age+5*v)
        scroll=.06*lx/100+v-.057*age+.041*z
        m.page('Reflection','Rill').grid(lx,ly,.59*scroll,.1+.61*s,
              c[[1,1,2,3,2,2,3,3,4,4,3]],alpha*z*[0,.38,.55,.47,.48,.61,.46,.69,.77,.79,.46])
        m.page('Waterline','Drift').grid(lx,ly,unit(.24+.66*v+.075*np.sin(s*19-age*.82)),
                      .258+.228*unit(s),c[3],alpha*(.35+.45*z))
        m.page('Foam','Drift').grid(lx,ly,unit(.09+.83*s),
              .016+.224*unit(1-(1-v)*3.2+.14*z),c[4],alpha*(.58+.36*z)*unit((v-.63)*4))
        # Thin patches of entrained air turn turquoise below the lip.
        # Conserve a darker channel through the fast part of the surface.
        depth=unit(.51+.34*np.sin(21*s-5*v+.26*age)+.42*z)
        m.page('Waterline','Drift').grid(lx,ly,unit(.19+.67*s-.068*age+.037*z),
              .016+.221*unit(.92*v+.059*z),c[3],alpha*depth*bulge(v,.82)*.76)
        if m.full:
            m.glare(V(1,-55*rise),128,139,.05,'sea',.25*fade)
    # A pressure pulse rises and returns sooner on one side. Its
    # reflected surface breaks into bubbles on the last third of the run.
    k=unit((age-.5)/13)
    q=sample(19)
    col=bend(V(-11,4),V(-26,-88*rise),V(10+16*k,-26-117*sin(k*pi)),q)
    col[:,0]+=2*np.cos(14*q-age*.91)
    width=(17+23*fill)*bulge(q**.89,.57)
    run(m,col,width,'sea',.84*(1-phase(age,9,13)),form='water',seed=4.31)
    run(m,col+V(4,0),width*.53,'surf',.79*(1-phase(age,6,13)),form='foam',seed=-2.2)


def palm(m,t):
    # The stone is already overhead. Only a small film of water lifts
    # from the fingers. It sheds two beads before the downward push.
    u=sample(12)
    lift=phase(t,-1,4)
    peel=phase(t,3,8)
    dim=1-phase(t,4,8)
    root=V(4+5*lift,-1-15*peel)
    tip=V(13+4*peel+3*lift,-6-13*lift-7*peel)
    path=bend(root,root+V(8+1.4*sin(1.6*t),-1-6*lift),tip,u)
    w=(9.2+1.7*cos(t*1.3))*bulge(u**.79,.42)*(1-.84*peel)
    run(m,path,w,'sea',.89*dim,form='water',seed=1.37)
    if dim>.01:
        run(m,path+V(.6,-.1),w*(.38+.18*u),'surf',.96*dim,form='foam',seed=.41)
        m.glint(path[5],-.16,16,2.75,'nacre',dim*.65)
        m.glare(path[5],31,24,0,'sea',.36*dim)
    spray(m,t,3,V(14,-15),V(2.6,-4.14),.93,2.7,7,'surf')
    spray(m,t,4,V(11,-12),V(-1.7,-3.74),1.14,2.1,6,'surf')


def plummet(m,t):
    # U is the same 0..1 clock as Refrain. The stone falls at the cursor,
    # independent of the facing and the direction of the cast.
    f=t/33
    dropage=ease(f/.45)
    u=sample(15)
    if f<.53:
        height=181*(1-dropage)
        p=V(0,-height)
        path=along(p-Y*(20+54*sin(dropage*pi)),p,u)
        run(m,path,23*u**.53*(1+.086*np.sin(t+9*u)),'nacre',
            (1-phase(t,14,17))*u**.4,form='water')
        coin(m,t,p,37,1.18+.6*dropage,.55*t,1-phase(t,14,17))
    if t<14:return
    age=t-14
    if age<10:kick(m,age)
    if age<18:displacement(m,age)
    for j in (-1,1):
        edge=crestpoint(age,j)
        a=unit((age-5)/11)
        strength=phase(age,1.5,5)*(1-phase(age,11+j,18+j))
        # A fast strip fronts the second arc. The decelerating surface
        # slips away below it before the very last drops are released.
        v=crestpoint(age+.13,j)-edge
        d=rot(atan2(v[1],v[0]))
        strip=bend(edge+V(-j*(10+6*a),12*(1-a)),edge-d*9,edge,u)
        w=(7+1.9*j)*bulge(u**1.46,.34)*(1+.19*np.sin(12*u-.74*age))
        run(m,strip,w,'sea',strength*(1-phase(age,7+j,11+j)),form='spray',seed=3.7*j)
        drop(m,edge,d,5.5+1.31*j,7+np.linalg.norm(v),strength,'surf')
        # Follow the edge, then separate on a ballistic trajectory. Each
        # group of droplets comes off a specific crest tear, not a spray box.
        for i in range(4):
            start=3.1+i*1.82+.47*j
            bud=crestpoint(start,j)
            vel=(crestpoint(start+.05,j)-bud)*20
            fling=vel*(.63-.1*i)+V(j*(1.7+1.84*cos(j+i*2.84)),-2.4+1.02*j)
            spray(m,age,start,bud,fling,1.76,4.73-1.66*cos(2.71*i+.92*j),
                  10.4-i*.39,'sea' if i%3==0 else 'surf')
        # The sides are still travelling and can still hit after the
        # pressure column loses cohesion. Follow the receding samples all
        # the way to water level. Break them up into separate wet patches.
        k=phase(age,7+.7*j,11+.7*j)*(1-.76*phase(age,15+j,20))
        if k>0:
            q=sample(16)
            # The left side separates early. Entrain more water down
            # the right-hand side, and let it fall behind the leading drop.
            drag=phase(age,8-j,14+j)
            r=.29+.5*drag-.067*j
            seg=r+(1-r)*q
            p=bend(O,V(0,-117),edge,seg)
            p[:,1]+=bulge(q,.65)*drag*(4+3.7*j+3.5*np.sin(9*q+age*.63))
            weight=unit(.58+.34*np.cos(8*q-age*.82+j)+.4*q-drag*.36)
            run(m,p,(9+3*j+7*weight)*bulge(q**1.41,.64),'sea',
                k*weight*(1-.5*drag),form='spray',seed=3.52*j)
            drop(m,edge-v,v,6.3-2.75*drag,10+np.linalg.norm(v),k,'surf')
            # Foam flecks inherit velocity from the receding front. Their
            # different birth times, weight and air drag break the symmetry.
            for i in (0,1,2):
                start=9.3+2.34*i+.64*j
                bud=crestpoint(start,j)
                speed=(crestpoint(start+.1,j)-bud)*10
                vel=speed*(.7+.07*j)+V(-j*(3.7+2.4*cos(j+i*2.49)),2.4+2.2*i)
                spray(m,age,start,bud,vel,1.69,3.31+1.36*cos(i*2.6-j),8.3-i*.8,
                    'sea' if i==1 else 'surf',.028)
    if 8<age<17:
        # The low backwash flattens as the upper sheet breaks on descent.
        u=sample(24)
        s=phase(age,8,17)
        d=1-phase(age,11,17)
        p=along(V(-24-44*s,2),V(52+21*s,4),u)
        w=np.cos(10*u-.71*age)+.53*np.sin(19*u-.84*age)
        p[:,1]+=w*(1.3+3.6*d)-4*s-3
        run(m,p,(9+9*d)*bulge(u,.38),'sea',unit(.44+.47*w)*d*phase(age,8,11),
            form='spray',seed=.78)
    for i,(start,pos,vel,w) in enumerate([
        (4,(6,-98),(-3.6,-16.2),5),(5,(8,-122),(.34,-14.8),6.2),
        (5,(3,-106),(-6.7,-10),2.9),(6,(14,-171),(2.9,-11.3),4.1),
        (8,(9,-165),(.81,-5.2),6.3),(9,(-8,-126),(-4.9,-8.1),3.6)]):
        spray(m,age,start,V(*pos),V(*vel),2.22,w,11.3-i*.41,'surf' if i%2 else 'sea')


def wind(s,sign):
    return sign*np.stack((126*(s-.5)+31*np.sin(s*tau),264*(s-.5)),axis=-1)


def crosswind(m,t):
    for j,sign in enumerate((1,-1)):
        age=t-j*14
        n=13+2*j
        if age<0 or age>n+2:continue
        s=unit(age/13)
        head=ease(s/(.78 if j else .95))
        tail=max(0.,head-.51+.35*phase(age/n,.77,1))
        last=1-phase(age,n-2,n+1)
        u=sample(26)
        at=wind(head,sign)
        theta=delta(wind(head-.002,sign),wind(head+.002,sign))
        if head<.02:
            m.glint(at,theta,19,3,'sky',1)
            continue
        p=wind(tail+(head-tail)*u,sign)
        pressure=sin(pi*head)
        span=(16+9*j+14*pressure)*unit(5*head)
        c=.23*age+.46*j
        # Tilt the side planes away from the centre of the cut. Wind
        # tears off the low-pressure side only, not the leading edge.
        wide=span*bulge(u**1.74,.52)*(.83+.18*np.cos(6*u-c))
        run(m,p,wide,'air' if j else 'sky',last,form='blade',seed=.52+c,bevel=sign)
        nose=rot(theta)
        step=side(nose)
        shoulder=wind(max(tail,head-.18),sign)
        q=sample(13)
        for side_id in (-1,1):
            span2=(7+17*pressure)*(1 if side_id==1 else .84)
            lip=shoulder+step*side_id*span2
            path=bend(lip,shoulder,at,q)
            run(m,path,(8+10*pressure)*bulge(q,.56),'sky' if j else 'air',
                last*(.63 if side_id<0 else .94),form='blade',seed=c+side_id,bevel=side_id)
        m.glint(at,theta,25,4,'sky',.7*last)
        m.glare(at-nose*6,52,34,theta,'air',.4*last)
        for k in range(6):
            birth=2+1.21*k
            h=age-birth
            if not 0<h<5.5:continue
            v=ease((birth/13)/(.78 if j else .95))
            p0=wind(v,sign)
            a=delta(wind(v-.003,sign),wind(v+.003,sign))
            d=rot(a)
            fly=side(d)*(-1 if k%2 else 1)
            at=p0+d*h*(9.2-1.1*h)+fly*(9+4*h)
            facet(m,'Teeth',at,a+.36*sin(2*k),14-1.4*h,2.9,'sky',1-phase(h,1,5.5),k,True)


def jetstream(m,t):
    f=phase(t,10,22)
    u=sample(25)
    p=along(V(100*f**1.4,0),V(100,0),u)
    burst=1-phase(t,0,7)
    p[:,1]=np.sin(10*u-1.49*t)*bulge(u)*(.7+1.6*f)
    width=(16+10*burst)*(.38+.63*bulge(u,.44))*(1-f**2)
    run(m,p,width,'sky',(1-f)*(.93+.07*np.sin(18*u-t)),form='air',seed=.3)
    if t<12:
        run(m,p,3.8+2.8*bulge(u,.5),'surf',1-phase(t,3,12),form='glass',seed=1.56)
    for j in (-1,1):
        start=2+j
        if t>start:
            e=phase(t,start,17)
            pos=V(52+41*e,j*(8+18*e))
            point(m,pos,-.065*j,23*(1-e),1.5,'air',.91*(1-e))


def windward(m,t):
    # A low-pressure gust compressed at the front. The two contacting
    # arcs set its width, but the light belongs to a single advancing face.
    n=phase(t,11,22)
    z=1-n
    u=sample(22)
    step=1-phase(t,0,8)
    nose=V(35+27*n,0)
    if z>.01:
        p=along(V(-46+92*n,0),nose,u)
        p[:,1]+=1.92*np.sin(7*u-.72*t)*bulge(u,.73)
        w=(44+8*step)*bulge(u**1.65,.56)*(.92+.11*np.sin(9*u-.88*t))
        run(m,p,w,'air',z**1.37,form='air',seed=-1.7)
        run(m,p+V(3,2),w*.62,'sky',z**1.12,form='air',seed=1.65)
        run(m,p+V(5,0),w*.19,'surf',z,form='glass',seed=2.42)
    # A narrow oblique plane peels off the windward face. Let the
    # pressure fall asymmetrically without a second mirrored outline.
    a=-1.85+2.21*u
    p=np.column_stack((35*np.cos(a)-13*(1-u)**1.7+26*n,23*np.sin(a)-n*(26-17*u)))
    w=9*bulge(u,.59)*z
    run(m,p,w,'sky',z*.92,form='edge',bevel=-1,seed=.34)
    if t<13:
        p=bend(V(-21,18), V(13,23),nose+V(-1,3),u)
        run(m,p,14*bulge(u**.89,.48),'nacre',.87*(1-phase(t,7,13)),form='air',seed=5.71)
    if t<15:
        h=1-phase(t,9,15)
        m.glare(V(18,0),71,42,0,'sky',.43*h)
        m.glint(V(27,0),-.025,54,6,'surf',.97*h)
    # Short, broken shoulders float out after the end of the damaging
    # sweep. They keep the direction of travel but shed their width.
    for j in (-1,1):
        h=((t+3*j)%8)/8
        v=V(23-44*h+72*n,j*(16+8*h+34*n))
        facet(m,'Teeth',v,j*-.21,(18-11*h)*z,2.9,'surf',sin(h*pi)*z,j,True)


def vane(m,t):
    u=sample(12)
    k=phase(t,-1,5)
    for j in (-1,1):
        p=bend(V(-21,6*j),V(2,j*1.6),V(12+13*k,0),u)
        run(m,p,(7+5*k)*bulge(u),'sky',1-phase(t,1,8),form='air',seed=j)
    m.glint(O,.36,37,4,'sky',1-phase(t,0,7))
    m.glare(O,46,33,0,'sky',.45*(1-phase(t,2,10)))


def kindling(m,t):
    e=phase(t,-1,3)
    u=sample(13)
    for j in (-1,0,1):
        reach=(79-abs(j)*34)*(.48+.52*e)
        tip=rot(.46*j)*reach
        pull=phase(t,2,8+j)
        if pull>=1:continue
        p=bend(tip*pull,tip*(.47+pull*.58)+V(0,j*3),tip,u)
        run(m,p,(21+6*cos(1.3*t+j))*(1-pull)*bulge(u,.46),
            'hot' if j==0 else 'lava',1-pull,form='fire',seed=.84*j)
    for i,a in enumerate((-.39,-.18,.05,.31,.42)):
        spray(m,t,i%3,O,rot(a)*(14-1.47*i),.37,2.35-i*.24,7+i*.72,'hot',.083,True)
    m.glint(V(8,0),-.11,62,9,'hot',1-phase(t,0,5))
    m.glare(O,109,51,0,'hot',.68*(1-phase(t,1,5)))
    m.residue(V(11+2.4*t,1-1.44*t),t,57,26,'smoke',.42*(1-phase(t,3,13)))


def pumice(m,t):
    obj(m,'Core','Core',O,29,25,.43*t,ink='lava')
    m.glint(V(-1,1),-.67+.43*t,23,2,'hot',.73+.22*sin(t*.94))
    m.glare(O,48,39,0,'lava',.47)


def ashtrail(m,t):
    u=sample(14)
    p=along(O,V(96,0),u)
    p[:,1]=-4*(1-u)+1.4*np.cos(9*u-1.37*t)
    run(m,p,(19+7*np.cos(7*u-.56*t))*u**.58,'smoke',u**.32*.91,form='soot')
    run(m,p,14*u**.72,'lava',u**.6,form='fire')
    m.glare(V(84,0),46,25,0,'hot',.4)


def eject(j,f):
    return np.stack((j*48*f, -f*(1-f)*(472-73*abs(j))),axis=-1)


def fumarole(m,t):
    # Variable rate set in CrestCast: two sub-samples per nominal tick,
    # exactly 48 sub-samples between fracture and the last damage sample.
    f=t/48
    age=t*.5
    u=sample(12)
    for j in (2,-1,-2,1,0):
        roof=eject(j,f)
        body=1-phase(f,.88,1.04)
        core=j==0
        amp=(.78,1.09,1.35,.72,.92)[j+2]
        w=(13.7+2.7*core)*amp*(.94+.06*cos(7*f+j))
        # The swept collision is the straight chord from f-.23 to f.
        # A jet of orange metal overtakes a slower veil of black carbon.
        duration=.21+.025*cos(j*2)+.037*sin(22*f+j*3)
        at=max(0.,f-duration)
        if f>0:
            p=eject(j,at+(f-at)*u)
            p[:,0]+=np.sin(pi*u)*((1.9+1.4*sin(12*f+j*3))+3.54*phase(f,.33,.54))
            scale=min(1,np.linalg.norm(p[-1]-p[0])/29)+.12
            radius=w*(.12+.8*bulge(u**1.67,.47))*(1+.17*np.sin(10*u-age+j*1.6))
            run(m,p,radius*(1.24 if core else .98)*scale**.44,'lava',
                body*(.17+.83*u**.63),form='fire',seed=1.27*j,clock=age)
            if f>.24:
                # The hot gas rises even after the projectile starts to fall.
                p=bend(roof+V(-6+4*cos(j+age*.85),-18*amp),roof+V(-8,-5),roof+Y*2,u)
                run(m,p,amp*(7+4*sin(age*1.38+j))*bulge(u**1.79,.51),
                    'hot' if core else 'lava',body*.89,form='fire',seed=2*j+.7,clock=age)
            h=age-(7.8+j*1.19)
            if 0<h<10:
                birth=(age-h)/24
                o=eject(j,birth)
                vel=(eject(j,birth+.038)-o)*.73
                facet(m,'Sparks',o+vel*h+V((j*.81+cos(j*2))*h,h*h*.38),h*.48+j,
                      7.8-h*.51,3.6,'hot' if j%2 else 'smoke',1-phase(h,3,10),j,True)
        chipangle=.39*age+j*(2.8-1.66*f)
        obj(m,'Coat','Cinderchip',roof,w*1.12,w,chipangle,
            ink='smoke',alpha=body*phase(age,-1,3))
        m.glint(roof,chipangle-.72,w*.85,w*.17,'hot',body*(.79+.2*sin(age+2*j)))
        m.glare(roof,w*2.8,w*2.1,chipangle,'lava',body*.47)
        if age<10 and abs(j)<2:
            o=phase(age,-.3,6+.87*j)
            bud=eject(j,o*(.17-.04*j))+V(12*j,1+10*j)
            corep=bend(V(j*3,2),bud*.45+V(j*13,-7),bud,u)
            pressure=phase(age,-.5,3)**.39
            run(m,corep,(33-6.3*abs(j))*pressure*bulge(u,.61)*(1+.18*np.sin(13*u-j-age)),
                'hot' if core else 'lava',1-phase(age,3,10-abs(j)),form='fire',seed=j+.3,clock=age)
        if j and age>1:
            spray(m,age,2+abs(j),eject(j,.09),V(3.43*j,-6.7-2*cos(j)),.84,2.8,13-abs(j),'hot',.029,True)
    m.glare(V(0,-8),110,69,0,'hot',.58*(1-phase(age,1,8)))
    m.glint(V(0,-3),.049,89,6.7,'hot',.88*(1-phase(age,1,5)))
    m.residue(V(0,-9-2.9*age),age,81,52,'smoke',.73*(1-phase(age,4,15)))


projects={
    'Skipstone':(24,skipstone),'Ripple':(12,kick),'Surf':(15,partial(kick,end=True)),
    'Plummet':(34,plummet),'Palm':(11,palm),'Vane':(10,vane),'Crosswind':(30,crosswind),
    'Jetstream':(23,jetstream),'Windward':(23,windward),
    'Kindling':(13,kindling),'Pumice':(14,pumice),'Ashtrail':(14,ashtrail),'Fumarole':(49,fumarole)
}


# Bow grip (512,1289), tips (105,1414) and (922,1414) in the source image.
# Flex the limbs around the riser. The string pulls through the nock, with
# two progressively smaller overshoots after each loose.
def treble(m,t,home=False):
    if home:
        release=18
        load=phase(t,0,17)
        age=t
    else:
        release=min(11,3+4*(t//4))
        age=t-release+3
        load=phase(age,-1,2)
    easeback=phase(t,release-1,release)
    pull=(25 if home else 17)*load*(1-easeback)
    h=max(0,t-release)
    recoil=sin(2.2*h+1.47)*np.exp(-.48*h)*easeback*4.4
    stretch=pull-recoil
    def bendbow(u,v,x,y):
        radius=unit(np.abs(x)/33.6)
        flex=stretch*.26*radius**2.4
        return x*(1-.005*stretch*radius),y+flex
    obj(m,'Coat','Bow',O,80,18,pi/2,(.502,.53),'nacre',
        warp=bendbow,div=(23,9))
    nock=V(-6.45-stretch,0)
    for sign in (-1,1):
        end=V(-6.45-stretch*.26,sign*33.6*(1-.005*stretch))
        u=sample(5)
        p=along(nock,end,u)
        v=side((end-nock)/np.linalg.norm(end-nock))
        p+=v*(np.sin(pi*u)*recoil*.39)[:,None]
        xy=p[:,None,:]+np.array([-.54,0,.54])[None,:,None]*v
        m.page('String').grid(*xy.transpose(2,0,1),0,0,pigment['gilt'][[1,4,3]],.69)
    if t<release:
        tip=nock+V(49,0)
        obj(m,'Core','Shuttle',nock,49,9.5,0,(.03,.5),'nacre',min(1,(age+1)*.6))
        m.glint(tip,0,9+14*load,3,'gilt',.89*load)
        m.glare(tip,18+24*load,19,0,'nacre',.41*load)
    if t>=release and h<4:
        m.glint(V(-7,0),0,37,4,'nacre',1-phase(h,0,4))
    if home and t<20:
        u=sample(11)
        for s in (-1,1):
            a=V(-18,s*37)
            q=V(6,s*15)
            dest=V(9-pull*.67,0)
            path=bend(a,q,dest,u)
            run(m,path,5*bulge(u),'gilt',load*(1-phase(t,16,20)),form='air',seed=s)


def shuttle(m,t,back=False):
    bright='gilt' if back else 'nacre'
    # The brass head remains a rigid insert. Feather barbs vibrate out of
    # phase about the shaft as a broken caustic passes over the bevel.
    def flutter(u,v,x,y):
        f=unit(1-u/.29)**1.25
        return x,y+f*np.sin(11*u-1.3*t)*(1.4 if back else .94)
    # Open is the first damaging chord, which begins at the archer's
    # centre. Pass the grip under the shaft as it clears the string.
    offset=0 if back else 26*(1-phase(t,-.55,4.1))
    at=V(offset,0)
    obj(m,'Coat','Shuttle',at,65,12.2,0,(.77,.5),'gilt',warp=flutter,div=(9,3))
    u=sample(12)
    p=at+along(V(-34,0),V(14,0),u)
    tip=unit(.31+.85*cos(.46*t))
    run(m,p,(5.1+tip*1.67)*bulge(u,.52),bright,.82,form='glass',seed=.25)
    # The bevel is an asymmetric wedge with a polished leading point,
    # fixed to the physical arrowhead all the way through the turn.
    brighttip=at+V(3,-.69)
    facet(m,'Bristles',brighttip,-.026,24,6.2+2.3*tip,bright,.94,1.4,True)
    point(m,brighttip+V(4,-1.4),.11,14+tip*6,2.15,'gilt' if back else 'surf',.91)
    m.glint(brighttip,.04,23+15*tip,3.47,bright,.93)
    m.glare(brighttip,51,31,0,bright,.52+.24*tip)


def comet(m,t,back=False):
    u=sample(16)
    p=along(O,V(100,0),u)
    taper=u**.63*(1-.65*phase(u,.77,1))
    d=1.72*np.sin(9*u-t*.82)*bulge(u,.48)
    p[:,1]=d
    wide=(21 if back else 22)*taper
    run(m,p,wide,'gilt' if back else 'nacre',.43+u*.53,form='glass' if back else 'water',seed=1.58)
    if not back:
        caustic=p[3:].copy()
        v=sample(len(caustic))
        caustic[:,1]+=bulge(v,.72)*(-3.3+1.41*np.sin(7*v-.87*t))
        run(m,caustic,8.6*bulge(v**1.6,.81),'surf',.88*v**.33,form='foam',seed=1.03)
        m.glare(V(71,0),61,25,0,'sea',.43)
    if back:
        a=p+np.column_stack((np.zeros_like(u),-6.4*bulge(u,.68)))
        run(m,a,5.2*bulge(u,.64),'light',.84*u**.72,form='blade',bevel=1)
    for i in range(2):
        f=((t+i*3)%6)/6
        point(m,V(68-52*f,(1 if i else -1)*(4+6*f)),0,8-3*f,1.5,'gilt' if back else 'surf',1-f)


def moor(m,t):
    f=phase(t,-1,6)
    g=1-phase(t,26,30)
    h=(.72+.28*cos(.42*t))*g*f
    # Compact gold knot marking the turn point. The two halves stay
    # separated until tension is released.
    for j in (-1,1):
        p=V(-3+j*(1+6*(1-f)),j*(2+2*phase(t,16,25)))
        facet(m,'Coat',p,pi*.29*j,14,5,'gilt',h,j,True)
    m.glint(O,0,37,3.8,'gilt',h)
    m.glare(O,56,29,0,'gilt',.31*h)


def stitch(m,t):
    u=sample(9)
    for j in (-1,1):
        m0=phase(t,-1,6)
        p=along(V(1,0),V(22+21*m0,13*j*m0),u)
        run(m,p,8*bulge(u),'gilt',1-phase(t,0,8),form='glass',seed=2.91*j)
    m.glare(O,72,43,0,'gilt',.44*(1-phase(t,0,7)))
    m.glint(O,.05,47,3,'light',1-phase(t,0,5))


def flecks(m,t):
    for j in range(4):
        h=t-1*(j%2)
        if 0<=h<11:
            s=(-1 if j%2 else 1)
            a=.22*s+.17*cos(j*3.8)
            p=V(-14-j*5,s*2)+rot(a)*(h*(5+j*.95)*(1-h*.05))
            facet(m,'Bristles',p,a+h*.092*s,13-h,2.8,'nacre',1-phase(h,0,10),j,j%2==0)


projects.update(Trebled=(21,treble), Backdraw=(37,partial(treble,home=True)),
    Shuttle=(39,shuttle), Gilt=(23,partial(shuttle,back=True)),
    Undertint=(46,comet), Comet=(31,partial(comet,back=True)),
    Mooring=(30,moor), Stitch=(9,stitch), Flecks=(12,flecks))
