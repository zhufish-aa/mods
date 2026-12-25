"""Belated Second. Original geometry and pixel art for Aftertides.
Run from any cwd. All model coordinates are +X forward, game Y down = Effekseer -Y.
A single render sheet is never sampled as the effect. Each volume/facet is a true
animated triangle strip or physically shaped chip, with independently timed nodes.
"""
from pathlib import Path
from struct import pack
from xml.etree import ElementTree as E
from PIL import Image, ImageDraw
import numpy as np
from numpy import sin, cos, pi
import random, math, subprocess, wave, shutil

ROOT=Path(__file__).resolve().parents[2]
OUT=ROOT/'Output/SandGlass'
ASSET=ROOT/'Aftertides/Assets/SandGlass'
for d in (OUT/'Model',OUT/'Texture',OUT/'Source',ASSET/'Audio'):
    d.mkdir(exist_ok=True,parents=True)

INDIGO=(24,20,45); DARK=(36,34,68); MID=(44,86,105)
BLUE=[(15,17,39),(34,40,77),(27,109,120),(53,204,185),(199,255,222),(96,219,204),(37,94,116)]
GOLD=[(27,19,42),(61,45,73),(135,82,69),(218,147,83),(255,221,142),(247,239,177),(173,111,79)]
IVORY=[(32,20,51),(82,51,83),(219,155,93),(255,236,185),(255,255,218),(235,226,172),(101,63,104)]

def unit(x):return np.clip(x,0,1)
def ramp(x):
    a=unit(x);return a*a*(3-2*a)
def mix(a,b,x):return a+(b-a)*x
def left_angle(f,past):
    a,b=(1.39,-1.23) if past else (1.18,-1.22)
    lead, peak=(12,17) if past else (4,9)
    if f<lead:return a if past else mix(.74,a,ramp(f/4))
    if f<=peak:return mix(a,b,ramp((f-lead)/5))
    return mix(b,-.54,ramp((f-peak)/(4 if past else 12)))

def rail(f,gold,s):
    u=unit((f-1)/9 if gold else (f-4)/6)
    q=u**1.18 if gold else 1-(1-u)**1.65
    x=256*(1-.5*q if gold else .5*q)
    y=-28*(1-u)-9*sin(u*pi) if gold else 24*(1-u)+14*sin(u*pi)
    h=(19 if gold else 24)*(.40+.60*sin(pi*(.16+.74*u)))
    return x+(-1 if gold else 1)*(10*(1-s*s)+s*(8 if gold else 5))*(1-u)+s*1.9,y+s*h

def tap(f,s):
    u=ramp((f-2)/6)
    return 18+103*u+12*(1-s*s)+s*4,20*(1-2*u)+s*(10+10*sin(u*pi))

def seam(s):return 128+17*s+4*sin(s*7.2),s*41-2*sin(s*5)

def grid(x,y,color,alpha,uv=None):
    x,y=np.broadcast_arrays(x,y)
    assert x.ndim==2 and min(x.shape)>=2
    n,m=x.shape
    v=np.zeros((n,m,15),'<f4')
    v[...,0]=x*.01;v[...,1]=-y*.01
    v[...,5]=v[...,6]=v[...,10]=1
    if uv:
        v[...,12],v[...,13]=uv
    else:
        v[...,12],v[...,13]=0,0
    c=v.view('u1')
    c[...,56:59]=np.rint(np.clip(color,0,255))
    c[...,59]=np.rint(unit(alpha)*255)
    ix=np.arange(n*m,dtype='<i4').reshape(n,m)[:-1,:-1].reshape(-1,1)+[0,m,m+1,0,m+1,1]
    return v.reshape(-1,15),ix.ravel()

def poly(p,rgb,a):
    # Convex facets or short strips triangulate exactly, no sprite fallback.
    n=len(p);v=np.zeros((n,15),'<f4');v[:,0]=np.array(p)[:,0]*.01;v[:,1]=np.array(p)[:,1]*-.01
    v[:,5]=v[:,6]=v[:,10]=1
    c=v.view('u1');c[:,56:59]=rgb;c[:,59]=np.rint(unit(a)*255)
    idx=np.array([(0,i,i+1) for i in range(1,n-1)],dtype='<i4').ravel()
    return v,idx

def stroke(x,y,thick,palette,alpha,t=0.,phase=0.,cuts=0.):
    x=np.asarray(x);y=np.asarray(y)
    dx,dy=np.gradient(x),np.gradient(y)
    h=np.asarray(thick)/np.maximum(2*np.hypot(dx,dy),.001)
    s=np.linspace(0,1,len(x)); z=np.linspace(-1,1,len(palette))[None,:]
    dx,dy=dx[:,None],dy[:,None]
    h=np.broadcast_to(h,x.shape)[:,None]
    xs=x[:,None]-dy*h*z
    ys=y[:,None]+dx*h*z
    # Layered translucent material: mottled oblique planes slide through the mesh.
    # Edge remains sharp when emissive nodes are disabled.
    grooves=(.88+.11*cos(2*pi*(s[:,None]*3.3+.31*z+t*.102+phase)))
    emb=(.083+.074*cos(27*s[:,None]+15*z-t*.51+phase))
    color=np.array(palette)[None,:,:]*(grooves+emb)[...,None]
    alpha=np.broadcast_to(alpha,x.shape)[:,None]*np.array([0,.88,.94,.96,.98,.70,0] if len(palette)==7 else [0,.92,1,.79,0] if len(palette)==5 else [0,1,0])[None,:]
    if cuts:
        # Tail notches advance independently of the movement of the blade front.
        shard=cos(41*s-t*.72)+.54*cos(69*s+t*.43+phase)
        alpha*=1-(unit((.53-s)*2*cuts)*unit((shard-.33)*1.25))[:,None]
    return grid(xs,ys,color,alpha,(s[:,None],.46*z+.50))

def line(a,b,w,col,opacity):
    ax,ay=a;bx,by=b;dx=bx-ax;dy=by-ay
    rr=w/(2*max(math.hypot(dx,dy),.001));p=(dy*rr,-dx*rr)
    return poly([a,(ax+dx*.25+p[0],ay+dy*.25+p[1]),b,(ax+dx*.68-p[0],ay+dy*.68-p[1])],col,opacity)

def chip(x,y,ang,r,long,colors,alpha):
    c,s=math.cos(ang),math.sin(ang)
    a=(x+c*r*long,y+s*r*long); b=(x-s*r*.54-c*r*.48,y+c*r*.54-s*r*.48)
    d=(x+s*r*.85-c*r*.64,y-c*r*.85-s*r*.64);e=(x-c*r*.8,y-s*r*.8)
    return [poly([a,b,e],colors[0],alpha*.96),poly([a,e,d],colors[1],alpha*.82)]

def needle(x,y,angle,n=1.,ghost=.9,gold=False):
    c,s=math.cos(angle),math.sin(angle)
    def rot(x1,y1):return x+n*(x1*c-y1*s),y+n*(x1*s+y1*c)
    def patch(points,rgb,a=1.):return poly([rot(a,b) for a,b in points],rgb,ghost*a)
    yield patch([(-13,-2),(-9,-3),(64,-2),(77,.8),(64,2),(-12,2.5)],(30,26,48))
    yield patch([(6,0),(25,-5),(58,-4.6),(77,.8),(54,.7),(19,1)],(208,156,91) if gold else (51,149,159))
    yield patch([(19,-1),(31,-4.7),(52,-4.7),(77,.8),(53,-2.1)],(255,224,150) if gold else (158,233,213),.92)
    yield patch([(-8,-2),(6,-1),(5,1),(-10,2)],(139,98,70),.92)
    yield patch([(2,-4),(7,-4.5),(12,-1),(9,3),(7,2),(8,-.3)],(229,177,100),.84)
    yield patch([(3,1),(5,4),(4,6),(1,5)],(229,177,100),.78)

def fan(f,past):
    lead,peak,end=(12,17,21) if past else (4,9,14)
    if f<=lead or f>=end:return
    tf=min(f,peak)
    span=min(tf-lead,(2.65 if past else 3.15)+(f-peak)*.21)
    q=np.linspace(0,1,44)
    angles=left_angle(max(lead,tf-span),past)+q*(left_angle(tf,past)-left_angle(max(lead,tf-span),past))
    co,si=cos(angles),sin(angles)
    fading=1-ramp((f-peak)/(end-peak))
    u=ramp((f-lead)/2.6)
    r=(100 if past else 83) - (1-q)**2*(8 if past else 10)
    fac=(.12+.88*(sin(pi*q)**.74))*u*fading
    width=(8.7 if past else 18)*fac*(.88+.13*cos(q*7+f*.7))
    yield stroke((r-width*.37)*co,(r-width*.37)*si,width,GOLD if past else BLUE,
                 fading*(.88+.12*u)*ramp(q*5),f,.19 if past else .71,.72)
    # A brittle inside lamella opens as the trailing layer falls behind.
    for j in range(2):
        k=(q>(.05+j*.13))&(q<(.67+j*.04))
        if k.sum()<3:continue
        dist=r[k]-width[k]*(.95+(.21+j*.37)*(1-q[k]))-2-j*3.4
        fine=1.1+2.8*sin(pi*np.linspace(0,1,k.sum()))**.76
        colors=[(28,27,54),GOLD[2] if past else BLUE[2],GOLD[4] if past else BLUE[4],
                GOLD[3] if past else BLUE[3],INDIGO]
        yield stroke(dist*co[k],dist*si[k],fine,colors,fading*.8*ramp((f-lead-j*.5)/3),f,j)

def present_forge(f):
    if 1<=f<=5:
        ang=left_angle(f,False);c,s=cos(ang),sin(ang)
        a=(c*(63+f),s*(63+f));b=(c*(78+f),s*(78+f))
        yield line(a,b,2.4,BLUE[4],.35+.085*f)
    yield from fan(f,False)

def ghost(f,release=False,past=False):
    # Joint driven body. Sleeves carry the sword through independently moving elbow/hand shapes.
    x0=0.
    if past:
        if not(12<=f<=21):return
        r=ramp((f-12)/1.6); fade=(1-ramp((f-18)/3.25))*r
        angle=left_angle(f,True)
        shoulder=(-14+2*sin((f-12)*.72),-9)
        elbow=(-5-3*cos(angle),2+7*sin(angle*.7))
        hand=(1,0)
        yield line(shoulder,elbow,10.5,GOLD[2],fade*.84)
        yield line(shoulder,elbow,4.3,GOLD[4],fade*.64)
        yield line(elbow,hand,7.5,GOLD[3],fade*.85)
        yield line((hand[0]-1,hand[1]+2),(hand[0]+5,hand[1]-1),5,GOLD[4],fade*.82)
        yield from needle(hand[0],hand[1],angle,1.1,fade,True)
        return
    reveal=1 if release else ramp((f-12)/22)
    if not release and f<13:return
    life=(1-ramp((f-10)/13)) if release else 1
    beat=(ramp((f-1)/5) if release else ramp((f-19)/22))
    shoulder=(-4-5*beat,-9+2*beat)
    face=(shoulder[0]-3*beat,-22+4*beat)
    elbow=(-15-6*sin(beat*pi*.95),-4-10*sin(beat*pi*.8))
    hand=(-15-17*beat,1-17*beat)
    aft=4*sin(f*.43+.2)
    nr=life*(.72+.28*reveal)
    if reveal>.59:
        cloak_alpha=nr*ramp((reveal-.60)/.40)*(1-ramp((f-12)/6) if release else 1)
        yield poly([(shoulder[0]+6,-10),(shoulder[0]-3,1),(-9-beat*4,11),(-5+aft,13),(1+aft,9),(7+aft*.6,7)],GOLD[1],.67*cloak_alpha)
        yield line((-1+aft,7),(-12-aft*.25,17+3*beat),5,GOLD[3],.42*cloak_alpha)
        yield line((6+aft,5),(3+aft,13-2*beat),4,GOLD[2],.67*cloak_alpha)
    if reveal>.29:
        body_alpha=nr*ramp((reveal-.28)/.35)*(1-ramp((f-14)/6) if release else 1)
        yield poly([(shoulder[0]-9,shoulder[1]+2),(shoulder[0]+5,shoulder[1]-4),(3,3),
                     (0,10),(-12,8)],(60,43,67),.91*body_alpha)
        yield line((shoulder[0]-8,shoulder[1]+2),(shoulder[0]+5,shoulder[1]-4),5,GOLD[3],.90*body_alpha)
        yield poly([(face[0]-7,face[1]+2),(face[0]-3,face[1]-5),(face[0]+3,face[1]-3),
                    (face[0]+6,face[1]+1),(face[0]+3,face[1]+7),(face[0]-4,face[1]+6)],(110,70,74),.88*body_alpha)
        yield line((face[0]-8,face[1]+.75),(face[0]-2,face[1]-2.5),2.1,GOLD[4],body_alpha*.83)
        yield line((face[0]+1,face[1]-4.3),(face[0]+6,face[1]+1),1.8,GOLD[3],body_alpha*.66)
    hand_alpha=nr*(1-ramp((f-18)/5) if release else ramp(reveal/.31))
    yield line(shoulder,elbow,9.8,GOLD[2],.88*hand_alpha)
    yield line(elbow,hand,8.5,GOLD[3],.87*hand_alpha)
    yield line(elbow,hand,3.8,GOLD[4],.51*hand_alpha)
    angle=(mix(1.19,-2.93,ramp((f-1)/5)) if release else mix(2.92,1.19,beat))
    yield from needle(*hand,angle,(.7+.3*ramp(reveal/.30))*.83,hand_alpha,True)
    if release and 11<=f<=23:
        for j in range(4):
            u=ramp((f-11-j*.52)/(9+j*.6))
            y=(j-2.1)*9+3*sin(7*u+j)
            a=(-7-j*3-17*u,y)
            yield line(a,(a[0]-4-12*u,y+5*u),max(.75,2-1.6*u),GOLD[4] if j%2 else GOLD[3],
                       .69*life*sin(pi*u)**.68)

def notch(f,shift=0.):
    if not (7<=f<=17):return
    s=np.linspace(-1,1,26)
    fade=ramp((f-7)/2)*(1-ramp((f-14)/3))
    yield stroke(39+s*13,4+s*9+sin(s*7)*2,3.8*(1-abs(s))**.42,
                 [INDIGO,DARK,(65,48,85)],fade*.89,f,0)
    if 9<=f<=14:
        yield line((39+3*shift,-.8),(44+3*shift,1.8),2.6,GOLD[4],fade*.81)

def charge_omen(f):
    if f<=0:return
    show=ramp(f/10)
    jig=.20*sin(f*.87)
    yield line((-1,4+3*jig),(-21*show,-7*show),3.7,INDIGO,.92*show)
    yield line((-2,4+3*jig),(-17*show,-4.4*show),1.8,GOLD[4],.91*show)
    if f>=13:yield from ghost(f if f<48 else 43+(f-48)%12*.21)
    if 47<=f<=48:
        yield line((-8,2),(-24,-6),2.0,IVORY[5],.76)

def align(f):
    if not (29<=f<48):return
    k=ramp((f-29)/17)
    for j in range(6):
        h=17*cos(j*2.4+.9)*(1-k)*(.8+.2*sin(f*.23+j));s=(j-2.5)
        x=128+s*(21-16*k);a=4+4*(1-k)
        yield line((x-a,h-4),(x+a,h+1),.95+1.4*(1-k),GOLD[3] if j%3 else BLUE[3],.53*ramp((f-29)/4)*(.39+.61*k))

def abort(f):
    if f>8:return
    k=1-ramp(f/8)
    for i in range(3):
        yield line((-7-i*4,2-i*2),(-2-i*2,-3-i*2),1.6,GOLD[3],k*(.41-i*.09))

def wing(f,gold=False,short=False):
    a,b=(2,8) if short else (1,10) if gold else (4,10)
    end=14 if short else 13
    if f<=a or f>end:return
    s=np.linspace(-1,1,39)
    fun=tap if short else lambda u,v:rail(u,gold,v)
    n=min(f,b)
    x,y=fun(n,s)
    u=ramp((f-a)/(1.6 if gold else 2.7))
    residual=(1-ramp((f-b)/(end-b)))
    thickness=(6+.64*max(0,b-f))*(.27+.73*(1-s*s)**.64)*u*residual
    hue=GOLD if gold else BLUE
    sign=-1 if gold else 1
    # Fractured nacre face bonded to the leading edge. The swept span tapers into
    # two differently sized tails, rather than drawing three independent neon wires.
    z=np.linspace(0,1,7)[None,:]
    belly=(1-s*s)**(.66 if gold else .40)
    taper=(.61+.24*sin(s*3.2-f*.38)+.13*cos(s*7.1+f*.21))
    length=(20 if gold else 32)*taper*belly*(.80+.20*u)
    if short:length*=.63
    wave=(3.1 if gold else 5.7)*sin(s[:,None]*pi)*z**1.52
    xx=x[:,None]-sign*length[:,None]*z
    yy=y[:,None]+wave+z**1.65*(6+4*sin(s[:,None]*5.3+f*.57))*(-1 if gold else 1)
    rgba=np.array([hue[4],hue[3],hue[2],hue[2],hue[1],hue[0],hue[0]])[None,:,:]
    brightness=.85+.15*cos(s[:,None]*11 + z*9.3-f*.70)
    opacity=residual*np.array([.67,.90,.96,.78,.63,.57,0])[None,:]*ramp((1-abs(s[:,None]))*6)*u
    erosion=1-unit(z*.79+cos(s[:,None]*24+f*.62)*.21-.56)*unit((s[:,None]+.91)*2.1)*1.4
    yield grid(xx,yy,rgba*brightness[...,None],opacity*erosion,
               (s[:,None]*.5+.5+(f*.021 if gold else -f*.027),z))
    yield stroke(x,y,thickness+1,hue,residual*(.93-(.17 if gold else .09)*abs(s)),f,.4 if gold else .87,.43)
    # Three bands peel away with different lag/thickness so the two blades have unequal tails.
    for j in range(2 if gold else 3):
        m=np.linspace(.05,.92,29)
        lag=min(n-a,1.4+j*.53)
        xx,yy=fun(n-m*lag,sin(pi*(.2+.72*m)+j*.62)*(j*.41+.11))
        xx-=sign*(4+3*j)*m
        yy+=(-1 if gold else 1)*(3+j*2.4)*m
        size=(7.9-j*1.75)*sin(pi*m)**.62*u*(.92+.09*sin(8*m+j-.3*f))
        trail=[INDIGO,hue[1],hue[2],hue[3],hue[4],hue[3],hue[2]]
        yield stroke(xx,yy,size,trail,.86*residual*(1-.41*m),f,j*.44,.86)
    # Sub-pixel silver runs on the leading, not trailing face.
    for offset in (-.53,.37):
        select=(s>offset-.19)&(s<offset+.24)
        yield stroke(x[select]+1.8*sign,y[select],1.88*np.sqrt(max(.001,residual)),
                     [hue[2],hue[4],hue[5]],residual*.91,f,.2)

def fissure(f):
    if not (9<=f<=22):return
    r=np.linspace(-1,1,69)
    u=ramp((f-9)/2)
    remain=1-ramp((f-12)/10)
    s=r*(.27+.73*u)*(.90+.10*remain)
    x,y=seam(s)
    wobble=(1-abs(r))**.55
    yield stroke(x,y,(5+10*u*remain)*wobble*(.8+.20*sin(s*34)**2),
                 [(27,23,54),INDIGO,(14,15,35),(20,17,42),DARK],.97*remain,f,.54,.39)
    if f>=11:
        cycle=np.clip((f-11)/5,0,1)
        pulse=(.45+.55*cos((r-cycle*1.6)*10-f*.22)**2)*(.4+.60*u)
        yield stroke(x+2+1.7*sin(r*20+f*.12),y,2.8*wobble*pulse,GOLD,
                     .90*remain*ramp((1-abs(r))*5),f,.33,.78)
        if 12<=f<=14:
            yield line((114,7),(145,-11),2.9,IVORY[4],(1-(f-12)*.32)*.7)

def white(f):
    if not(11<=f<=15):return
    r=np.linspace(-1,1,51)
    r=r*(.35+.65*min(1,(f-10)/2))
    x,y=seam(r)
    gain=[.82,1,.48,.24,.07][f-11]
    pulses=ramp((1-abs(r))*5)*(.25+.75*cos((r+1)*4-f*.8)**2)
    yield stroke(x+1.7+1.6*cos(r*17+f*.11),y,(3.65+4.5*gain)*(1-abs(r))**.71,
                 IVORY,gain*pulses,f,.29,.50)
    yield line((119,-6),(137,2),4.8,IVORY[4],gain*.74)
    yield line((130,-12),(128,10),1.5,IVORY[5],gain*.9)

def grain(t,past=False):
    for j in range(6 if past else 14):
        f=(12+j%4 if past else 10+j%5)
        life=6+(j*5)%8
        age=t-f
        if age<0 or age>=life:continue
        u=age/life
        rnd=random.Random(719+j*13)
        seed=rnd.uniform(-.9,.9)
        face=rnd.uniform(-.6,.6)
        if past:
            angle=left_angle(15+j%3,True)
            ax,ay=cos(angle)*(79+j*2),sin(angle)*(79+j*2)
            x=ax+j*.21+5*u*cos(angle+.9)
            y=ay+11*u*sin(angle+.9)
            scale=rnd.uniform(1.15,2.25)*(1-u*.5)
        else:
            ax,ay=seam(seed)
            bend=(1 if j%2 else -1)*rnd.uniform(11,59)
            # Ballistic outstroke, then pulls back via short independent curved paths.
            peak=.32+(j%4)*.042
            outward=(1-(1-unit(u/peak))**1.55) if u<peak else 1-ramp((u-peak)/(1-peak))
            x=ax+bend*outward
            y=ay+(rnd.uniform(-20,20)+.19*bend)*outward+u*(1-u)*7*face
            scale=rnd.uniform(1.25,3.5)*(.55+.45*sin(pi*u)**.62)
            angle=math.atan2(y-ay,x-ax)+j*.14+(2.8 if u>=peak else .2)*u
            if age>=2 and u>peak and j%2==0:
                yield line((x+bend*.13,y+face*4),(x,y),max(.8,scale*.24),BLUE[4] if j%3==0 else GOLD[4],.61*(1-u))
        colors=(GOLD[4],GOLD[2]) if j%3 else (BLUE[4],BLUE[2])
        yield from chip(x,y,angle,scale,2.8 if j%4==0 else 1.6,colors,.84*(1-u**1.8))

def hit(t,hue):
    u=(t-1)/10.
    for j in range(7):
        a=(j*((5**.5-1)*pi)+.66*sin(j*5))
        r=(6+5*(j%3))*(1-(1-unit(u))**2)
        alpha=(1-unit(u))**1.5
        x=r*cos(a);y=r*sin(a)
        yield from chip(x,y,a,1.0+(j%3)*.46,3.4-.81*u,(hue[4],hue[2]),alpha)
    if t<=3:
        yield line((-5,3.6),(6,-2.5),4.4,hue[4],1-(t-1)*.26)

def baked(name,count,fn):
    with (OUT/'Model'/(name+'.efkmodel')).open('wb') as dest:
        dest.write(pack('<ifii',5,1.,1,count))
        for f in range(1,count+1):
            vertices=[];faces=[];base=0
            for v,ix in fn(f):
                vertices.append(v);faces.append(ix+base);base+=len(v)
            if not base:
                v,ix=poly([(0,0),(.01,0),(0,.01)],(0,0,0),0)
                vertices=[v];faces=[ix];base=3
            ix_data=np.concatenate(faces).astype('<i4')
            assert len(ix_data)%3==0 and base<32767
            dest.write(pack('<i',base)+np.concatenate(vertices).tobytes()+pack('<i',len(ix_data)//3)+ix_data.tobytes())

def layer_group(name,count,items):
    for label,g,blend,origin,delay in items:
        if g is not None:baked(label,count-delay,g)
    project(name,count,[(n,count-d,b,xy,d) for n,g,b,xy,d in items])

def project(name,count,descs,layers="all"):
    doc=E.Element('EffekseerProject')
    root=E.SubElement(doc,'Root')
    E.SubElement(root,'Name').text='Belated Second'
    children=E.SubElement(root,'Children')
    for label,life,blend,origin,delay in descs:
        # Optional sampled UV material is authored by a node named PhaseStreak.
        mat='<ColorTexture>Texture/PhaseStreak.png</ColorTexture>' if 'PhaseStreak' in label else ''
        trans=f'<LocationValues><Fixed><Location><X>{origin[0]/100}</X><Y>{-origin[1]/100}</Y></Location></Fixed></LocationValues>' if any(origin) else ''
        children.append(E.fromstring(f"""<Node><Name>{label}</Name><IsRendered>{'False' if layers=='ink' and blend==2 else 'True'}</IsRendered>
        <CommonValues><Life><Center>{life}</Center><Max>{life}</Max><Min>{life}</Min></Life>
        <Generation><GenerationTimeOffset><Center>{delay}</Center><Min>{delay}</Min><Max>{delay}</Max></GenerationTimeOffset></Generation></CommonValues>
        {trans}<RendererCommonValues><ZTest>False</ZTest><ZWrite>False</ZWrite>{mat}<AlphaBlend>{blend}</AlphaBlend></RendererCommonValues>
        <DrawingValues><Type>5</Type><Model><Model>Model/{label}.efkmodel</Model><Culling>2</Culling></Model></DrawingValues><Children/></Node>"""))
    for k,v in dict(ToolVersion='1.80.8',Version=3,StartFrame=0,EndFrame=count,IsLoop=True).items():
        E.SubElement(doc,k).text=str(v)
    E.indent(doc)
    E.ElementTree(doc).write(OUT/(name+'.efkproj'),encoding='utf-8',xml_declaration=True)

def prism(name,count,*items):
    desc=[(label,count,blend,(0,0),0) for label,cb,blend in items]
    for n,cb,b in items:baked(n,count,cb)
    project(name,count,desc)
    # Authored color/UV/geometry, not anything rasterized. Runtime uses the same model
    # streams and blend order; native output won't get brightness-matched by a global patch.
    streams=[]
    for n,_,mode in items:
        with (OUT/'Model'/(n+'.efkmodel')).open('rb') as f:
            f.read(16); frames=[]
            for t in range(count):
                nv=int.from_bytes(f.read(4),'little')
                vv=np.frombuffer(f.read(60*nv),'<f4').reshape(nv,15)
                nf=int.from_bytes(f.read(4),'little')
                ii=np.frombuffer(f.read(12*nf),'<i4')
                frames.append((vv,ii))
        streams.append((n,mode,frames))
    with (ROOT/'Aftertides/Assets/Ossuary'/('SG_'+name+'.mesh')).open('wb') as o:
        o.write(pack('<ii',-2,count))
        for f in range(count):
            for blend in (1,2):
                base=0;vertices=[];indices=[]
                for n,m,frames in streams:
                    if m!=blend:continue
                    v,ix=frames[f]
                    raw=np.empty((len(v),6),'<i2')
                    raw[:,:2]=np.rint(v[:,:2]*[800,-800])
                    raw[:,2:4]=-32768
                    raw.view('u1')[:,8:]=v.view('u1')[:,56:]
                    if blend==2:
                        q=raw.view('u1')[:,11]
                        q[:]=np.rint(np.sqrt(q.astype(float)*255))
                    vertices.append(raw.tobytes());indices.append((ix+base).astype('<u2').tobytes());base+=len(v)
                assert base<32768
                idx=b''.join(indices)
                o.write(pack('<ii',base,len(idx)//2)+b''.join(vertices)+idx)
    return desc

def hold(f):
    a=mix(.10,2.40,ramp(f/43))
    yield from needle(-6,0,a,.89,.96,False)

def short_held(f):
    a=mix(1.38,-1.08,ramp((f-2)/6))+.55*ramp((f-9)/7)
    yield from needle(-6,0,a,.89,.95,False)

def full_held(f):
    a=(mix(2.40,1.22,ramp(f/4)) if f<=4 else mix(1.22,-1.14,ramp((f-4)/5))+.70*ramp((f-12)/12))
    yield from needle(-6,0,a,.89,.95,False)

def icon():
    """Pixel-paint tool coordinates define the socket and point, not a simple lit blade polygon."""
    im=Image.new('RGBA',(80,80))
    d=ImageDraw.Draw(im)
    def q(poly,col):d.polygon(poly,fill=col)
    q([(5,72),(9,67),(14,65),(17,60),(16,56),(19,53),(22,56),(30,51),(58,17),
       (74,5),(73,11),(66,25),(53,42),(32,57),(25,59),(22,62),(20,68),(12,75),(8,75)],'#11172b')
    q([(14,67),(21,59),(29,54),(51,29),(65,15),(71,10),(67,23),(50,42),(31,55),(22,61),(16,68)],'#26344d')
    # Blue translucent wedge, chased nickel back, discontinuous razor highlights.
    q([(30,50),(50,28),(65,15),(74,5),(68,22),(53,40),(39,48),(30,55)],'#327a88')
    q([(33,49),(54,27),(66,18),(72,7),(66,23),(53,37),(43,43)],'#37b0b4')
    q([(41,46),(48,38),(58,32),(64,24),(70,12),(65,24),(57,40)],'#97e2d2')
    q([(50,38),(60,26),(70,11),(73,7),(67,19),(62,28)],'#deffe6')
    q([(24,55),(37,42),(57,21),(67,13),(61,20),(54,28),(38,46)],'#95aac1')
    q([(26,55),(36,44),(54,26),(59,23),(46,40),(38,47),(30,53)],'#3e586d')
    q([(30,52),(41,42),(41,44),(34,51)],'#172a44')
    q([(39,45),(52,32),(53,34),(45,42)],'#396b7c')
    q([(61,27),(65,21),(67,17),(66,21),(63,26)],'#bff9dc')
    for a,b,c in [((39,44),(43,40),'#898490'),((44,40),(49,34),'#638fa1'),
                  ((48,34),(50,32),'#c2dccc'),((54,31),(57,27),'#64a9b3'),((59,23),(60,21),'#d8edcf'),
                  ((55,34),(56,33),'#d9f4da'),((37,49),(38,48),'#b0dec9')]:
        d.line([a,b],fill=c)
    q([(6,71),(10,67),(17,61),(23,57),(25,59),(18,67),(12,73),(8,74)],'#564351')
    q([(8,70),(10,68),(14,66),(13,69),(9,72)],'#b77d59')
    for i in range(4):
        x=10+i*2;y=69-i*2;d.line([(x,y),(x+3,y+1)],fill='#9b705d')
        d.point((x+2,y+1),fill='#bf947b')
    q([(17,56),(18,53),(22,53),(25,55),(28,53),(30,54),(28,57),(23,59),
       (23,64),(20,66),(18,65),(20,62),(19,59)],'#694757')
    q([(16,56),(18,53),(21,54),(24,56),(28,53),(29,55),(25,58),(22,58),
       (21,63),(19,64),(19,61)],'#b79161')
    d.line([(17,55),(20,54),(22,56)],fill='#f2d28e',width=1)
    d.point((27,55),fill='#fff1aa')
    im.save(ASSET/'Needle.png')
    weight=Image.new('RGBA',(9,13));g=ImageDraw.Draw(weight)
    g.polygon([(2,0),(5,0),(6,4),(8,6),(7,10),(5,12),(2,11),(0,8),(1,5)], fill='#302437')
    g.polygon([(3,1),(4,1),(5,5),(7,6),(6,10),(4,11),(1,8),(3,5)], fill='#946941')
    g.polygon([(3,1),(4,1),(4,7),(6,6),(6,8),(4,10),(2,8),(3,5)],fill='#d3a967')
    g.line([(3,5),(2,8),(3,8),(3,6)],fill='#f1de9b')
    g.point((4,4),fill='#643e4b')
    weight.save(ASSET/'Ballast.png')
    # Same designed item scaled for inventory. Move the solid brass counterweight into the icon,
    # keep it an independent hinged asset on the held sword.
    im.alpha_composite(weight,(19,60))
    im=im.resize((48,48),Image.Resampling.LANCZOS)
    im.save(ROOT/'Aftertides/Assets/Gear/SandGlass.png')
    shutil.copy2(ASSET/'Needle.png',OUT/'Texture/Needle.png')
    shutil.copy2(ASSET/'Ballast.png',OUT/'Texture/Ballast.png')
    im.save(OUT/'Texture/Inventory.png')

def sound():
    enc=shutil.which('ffmpeg')
    if not enc:raise RuntimeError('ffmpeg required for the game OGG sounds')
    sam=48000
    rng=np.random.default_rng(12360)
    def metallic(t,tones,decay):
        return sum(g*np.sin(2*pi*(h*t))*np.exp(-t*d*decay) for h,g,d in tones)
    def shoo(t,a,scale,phase):
        noise=rng.normal(0,1,t.shape)
        x=np.convolve(noise,[.06,.22,.44,.22,.06],mode='same')
        motion=np.sin(2*pi*(880*t+1510*t*t+phase))*.21+np.sin(2*pi*(411*t+430*t*t))*np.sin(2*pi*t*217)*.13
        return (x*.48+motion)*np.exp(-((t-a)/scale)**2)
    for name,life in [('Stroke',.22),('Recall',.275),('Catch',.17),('Fold',.23),('Touch',.155)]:
        t=np.arange(round(life*sam))/sam
        if name=='Stroke':s=shoo(t,.047,.031,0)+metallic(t,[(742,.11,2),(1880,.16,1),(3065,.095,1.5)],37)
        elif name=='Recall':
            s=shoo(t,.090,.044,.66)[::-1]*.64+shoo(t,.105,.022,0)*.72
            s+=metallic(np.maximum(t-.07,0),[(638,.17,2),(1346,.14,1),(2321,.11,1.78)],28)*(t>.07)
        elif name=='Catch':s=metallic(t,[(1144,.25,1.2),(2431,.22,2),(3675,.09,1),(5010,.11,3)],41)
        elif name=='Touch':s=metallic(t,[(540,.25,1.4),(1271,.17,1),(2464,.10,1.7)],41)+shoo(t,.014,.012,.3)*.54
        else:
            s=metallic(t,[(138,.27,2.7),(485,.21,1.20),(1196,.15,1),(3347,.16,1.9)],23)+shoo(t,.016,.011,0)*.92
        s*=np.minimum(1,t/.0023)*np.minimum(1,(life-t)/.025)
        s*=.62/max(1.e-8,np.max(np.abs(s)))
        wav=OUT/'Source'/(name+'.wav')
        with wave.open(str(wav),'wb') as w:
            w.setnchannels(1);w.setsampwidth(2);w.setframerate(sam)
            w.writeframes(np.rint(s*32766).astype('<i2').tobytes())
        subprocess.run([enc,'-v','error','-y','-i',str(wav),'-c:a','libvorbis','-q:a','5',str(ASSET/'Audio'/(name+'.ogg'))],check=True)

def make():
    icon();sound()
    present=prism("Present",21,("01_Cyan_Flexible_Bevel",present_forge,1))
    past=prism("Past",21,("03_Gold_Hand_And_Seam",lambda f: ghost(f,past=True),1),
        ("04_Past_Twin_Split",lambda f:fan(f,True),1),("02_Indigo_Held_Notch",notch,1))
    pg=prism("PastGrain",21,("05_Past_Metal_Grains",lambda f:grain(f,True),2))
    charge=prism("Omen",59,("06_Future_Arm_Coat_Wrist",charge_omen,1))
    align_models=prism("Align",59,("07_Narrowing_Time_Dashes",align,1))
    prism("Abort",16,("08_Incomplete_Rip",abort,1))
    prism("Tap",16,("09_Near_Unborrowed_Cut",lambda f:wing(f,short=True),1))
    cross=prism("Cross",24,("10_Gold_Advancing_Lip",lambda f:wing(f,True),1),
        ("11_Cyan_Crossing_Lip",wing,1),("12_Indigo_Spatial_Seam",fissure,1))
    future=prism("Future",24,("13_Future_Detachment",lambda f:ghost(f,release=True),1))
    luma=prism("White",24,("14_White_Travelling_Edge",white,2))
    rewind=prism("Rewind",24,("15_Independent_Rewinding_Shards",grain,2))
    for key,col in [('TapBlue',BLUE),('TapGold',GOLD),('TapWhite',IVORY)]:
        prism(key,11,(key+'_Contact_Only',lambda f,c=col:hit(f,c),1))
    # Human-editable node hierarchy, with independently movable/time-offset branches.
    baked("00_Present_Physical_Needle",21,lambda f:needle(-8,0,left_angle(f,False),.94,.95))
    baked("00_Held_Physical_Needle",48,hold)
    baked("00_Cross_Physical_Needle",24,full_held)
    p=present+past+pg+[("00_Present_Physical_Needle",21,1,(0,0),0)]
    c=cross+luma+rewind+[("13_Future_Detachment",24,1,(256,0),0),("00_Cross_Physical_Needle",24,1,(0,0),0)]
    for spec,child in [('Belated-Primary',p),('Belated-Primary-NoGlow',p),('Belated-Cross-Release',c),('Belated-Cross-Release-NoGlow',c)]:
        project(spec,21 if 'Primary' in spec else 24,child,'ink' if 'NoGlow' in spec else 'all')
    stage=[("00_Held_Physical_Needle",48,1,(0,0),0),("06_Future_Arm_Coat_Wrist",48,1,(256,0),0),
        ("07_Narrowing_Time_Dashes",48,1,(0,0),0)]+[(a,b,m,xy,d+48) for a,b,m,xy,d in c]
    project('Belated-Charge-And-Cross',72,stage)
    project('Belated-Charge-And-Cross-NoGlow',72,stage,'ink')
    print('Generated original held/inventory sprites, 5 OGG cues, native editable animation layers and gameplay meshes.')

if __name__=='__main__':make()
