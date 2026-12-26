"""Dawnbreaker. One extrusion per live fissure, in local game pixels at 60 Hz."""
import numpy as np
from Stage import V,phase,unit
from motion import sample,bulge

def plane(root,tip,u):
    return root+(tip-root)*np.asarray(u)[...,None]

def swing(m,t,i,start,tip):
    g=t-start
    if g<0:
        p=tip(t)
        m.flare(p,12+13*phase(g,-4,-1),np.arctan2(p[1],p[0]),'dawn')
    if not -4<g<5.5:return
    # The heel of the wake catches up with the steel during the hit stop.
    s=sample(39)
    times=np.linspace(max(start-4,t-3.9),min(t,start+2),len(s))
    blade=np.stack([tip(x) for x in times])
    width=(.71 if i==2 else .61)*(.12+.88*phase(s,0,.6))
    a=blade*(1-width[:,None])
    power=(1-phase(g,.62,4.25))*phase(g,-4,-1)
    if hasattr(m,'sprite'):sweep_material(m,i,g,s,a,blade,power)
    else:m.film('Swing',a,blade,'dawn',power*phase(s,0,.36))
    m.flare(tip(t),21*power,0,'bone')

def break_ground(m,i,j,p,q,h):
    # The position and age are sampled from the same fissure as the hit test.
    if not 0<=h<7:return
    strength=phase(h,-.45,.72)*(1-phase(h,3.35+.27*np.sin(j*3.73),5.84))
    lift=phase(h,-.6,3.35)
    # Burn down towards the foot, never release a hovering intact blade.
    tip=p+(q-p)*(1-.19*phase(h,4.35,5.89))
    width=(29,24,46)[i]*(1+.095*np.sin(i+4.2*j))*(.16+.84*lift**.7)
    width*=1-.62*phase(h,3.35+.27*np.sin(j*3.73),5.84)
    ground(m,p,h)
    if strength>.002:blade(m,i,j,p,tip,width,h,strength)
    if m.full:
        # Capture the velocity of this particular front, then shed.
        shatter(m,i,j,p,(q-p)/max(lift,.001),h)

def ground(m,p,h):
    u=sample(21)
    flash=phase(h,-.35,.41)*(1-phase(h,.58,3.45))
    linger=1-phase(h,3,6.6)
    dx=(u-.53)*(42+22*phase(h,-.2,1.7))*(.68+.32*linger)
    ridge=np.interp(u,[0,.19,.42,.6,.75,1],[0,-1.1,1.3,-1,.48,0])
    y=p[1]+ridge
    x=p[0]+dx
    w=bulge(u,.63)*(5*linger+9*flash)
    if hasattr(m,'sprite'):root_material(m,p,x,y,w,flash,linger)
    else:m.page('Scar').strip(0,x,y,w,(255,225,139),linger)

def blade(m,i,j,p,tip,w,h,f):
    u=sample(39)
    d=tip-p
    d=d/max(1,np.linalg.norm(d))
    n=V(-d[1],d[0])
    # A long straight bright cutting plane, and a heavier, sheared back.
    spine=plane(p,tip,u)
    # The edge is driven by the contact. The trailing amber side streams
    # away from the rising facet and has a shorter, fractured silhouette.
    shoulder=.37+.082*np.sin(3*j-i)+.093*phase(h,1.1,3.9)
    left=np.interp(u,[0,.2,shoulder,.73,.87,1],[.24,.44,.60,.276,.118,0])
    z=u-.113*h+.092*j
    left*=1+.056*np.sin(13*z)+.054*np.sin(25*z+j)
    # A single break in the trailing silhouette moves up with the impulse.
    notch=shoulder+.082+.108*phase(h,1.4,3.85)
    left-=.18*np.maximum(0,1-np.abs(u-notch)/.063)
    right=np.interp(u,[0,.19,.7,.91,1],[.102,.229,.186,.058,0])
    bow=.022*np.sin(2.7*j+1.8*i)*bulge(u,1.2)
    spine+=n*(w*bow)[:,None]
    lower=spine-n*(w*left)[:,None]
    upper=spine+n*(w*right)[:,None]
    if hasattr(m,'sprite'):blade_material(m,i,j,p,tip,lower,upper,h,u,f)
    else:m.film('Edge',lower,upper,'dawn',f*np.ones_like(u))

def mesh(a,b,v):
    return (a[:,None,:]+(b-a)[:,None,:]*v[...,None]).transpose(2,0,1)

def colour(values):
    return np.array([tuple(bytes.fromhex(v)) for v in values.split()],float)

def sweep_material(m,i,g,s,heel,blade,power):
    # Tight amber-to-ivory turn at the actual tip. Keep the guard dark.
    v=np.array([[0,.15,.33,.54,.71,.82,.91,.965,.986,1]])
    u=s[:,None]
    xy=mesh(heel,blade,v)
    a=power*phase(u,0,.53)**.8
    tone=colour('482340 743322 9d551b bb6a18 e79020 ffbb36 ffd677 fff1ab fffff0 fff8bd')
    m.page('Cleave').grid(*xy,0,0,tone,a*[0,.04,.11,.19,.32,.55,.65,.87,1,.56])
    x=.17+.56*u-.047*g
    m.page('Polish','Strokes',2).grid(*xy,x,.906-.106*v+.03*u,
        (244,162,63),a*bulge(v,.5)*.46)
    m.page('Goldflow','Rill',2).grid(*xy,x*1.36,.64*v+.21-.11*u,
        (255,187,95),a*v*.28)
    if m.full:
        m.page('Wick').strip(0,*blade.T,2.3*bulge(s,.63),(255,242,173),power*bulge(s,.48))
        m.page('RadiantAir','Plasma',2).grid(*xy,.25+.25*u,.11+.10*(v-1),
            (235,131,12),a*v**3*.21)

def root_material(m,p,x,y,w,flash,linger):
    # Small compressed wedges at each strike. The hot core follows the
    # breaking point instead of drawing a line across the whole attack.
    u=sample(len(x))
    colourA=colour('a13c14 e49022 fff3b0 fffff3 f6941a 68281b')
    q=np.array([[-.88,-.51,-.15,.08,.38,.77]])
    m.page('Bed').grid(x[:,None],y[:,None]+w[:,None]*q,0,0,colourA,
        (bulge(u,.68)*linger)[:,None]*[.09,.66,1,.95,.74,0])
    if m.full:
        m.page('Uplight','Plasma',2).card(1,p+V(4,-10),80,44,-1.18,(255,136,25),linger*.45)
        m.page('Whitebreak','Plasma',2).card(2,p,53,31,-.05,(255,244,162),flash*.87)
        m.page('Flashover','Plasma',2).card(1,p,91,32,0,(255,130,22),.8*flash+.26*linger)
        m.page('Foot','Plasma',2).card(1,p-V(0,4),42,23,-.14,(255,223,116),.94*flash)

def blade_material(m,i,j,p,tip,lower,upper,h,u,f):
    s=u[:,None]
    v=np.array([[0,.052,.19,.31,.42,.58,.656,.71,.79,.89,.954,1.]])
    # The warm rear face breaks up in the slipstream. The front facet
    # stays straight. Advect refraction through it towards the point.
    z=11*s-h*1.41+1.63*j
    a=phase(h,.1,2.55)
    lag=.035*np.sin(z)+.027*np.sin(z*2.3+j)+.022*np.sin(42*s-h*2.4)
    skew=a*bulge(s,.45)*lag
    straight=.12+.04*np.sin(i+3.57*j)
    edge=plane(p,tip,u)+straight*(upper-plane(p,tip,u))
    base=np.linalg.norm(upper-lower,axis=1)
    part=(np.linalg.norm(edge-lower,axis=1)/np.maximum(.001,base))[:,None]
    span=np.where(v<.69,v*part/.69,part+(v-.69)*(1-part)/.31)
    span+=skew*(1-v)**3-.34*skew*bulge(v)
    xy=mesh(lower,upper,span)
    flow=.31+.49*s-.036*h+.034*np.sin(2.1*j)
    front=.59+.071*np.sin(z*.64-.7)+.037*np.sin(13*s-.83*h)
    cut=phase(v-front,-.088,-.013)*phase(front+.096-v,-.016,.057)
    # A light streak advances along a darker, angular bevel.
    crest=phase(1-np.abs(s-(h*.31-.218)),.47,.96)
    age=phase(h,3.59,5.73)
    mask=phase(1.3-.35*s-age*(1.62+lag*3.1)-.18*(1-v),0,.19)
    alpha=f*mask*phase(1-s,-.026,.037)
    c=colour('972409 e34307 b63408 793017 653421 b86b13 ffd952 fffbdc ffb62c b3631b e6ad48 fff6ba')
    if i!=2:
        c[:5]=colour('ac6b12 e59b21 b97815 a1631c dd9b28')
    tint=c+cut[...,None]*[48,51,52]+(crest*cut)[...,None]*[24,63,103]
    face=alpha*[.02,.31,.62,.49,.39,.73,.98,1,.78,.40,.53,.06]
    breather=phase(h,.71,2.46)*(1-phase(h,2.79,4.65))
    face*=.82+.18*breather
    rip=phase(.44-v,.0,.42)
    hole=unit(.84*np.sin(23*s-.97*h+j*4+3*v)+.38*np.sin(58*s-2*h+v*6))
    face*=1-.8*hole*rip
    m.page('Sunsteel').grid(*xy,0,0,tint,face)
    m.page('Quartz','Strokes').grid(*xy,flow-.027*v,
        .926-.133*v+.01*np.sin(z+3*v),(255,210,103),
        alpha*(.62+.3*crest)*bulge(v,.62))
    m.page('Conduction','Rill',2).grid(*xy,flow*1.38-.043*h,
        .047+.89*v+.044*np.sin(9*s-.38*h),(255,146,56),
        alpha*(.17+.32*crest)*bulge(v,.78))
    m.page('Spine','Strokes',2).grid(*xy,.23+.59*s-.028*h,
        .103+.083*v+.014*np.sin(z*.52),(249,181,80),
        alpha*(.14+.52*crest)*bulge(v,.83))
    # A very thin layer of transmitted light on the shadow side.
    m.page('Penumbra','Strokes').grid(*xy,
        .052+.56*s+.053*j-.014*h,.909-.098*v+.022*np.sin(z*.55+2.6*v),
        (255,110 if i==2 else 171,29),alpha*rip*.85)
    # One unbroken, nearly white core travels down the ground line with
    # the break. Its highlight races upward while the rear peels away.
    height=.45+.44*np.sin(1.14*h-1.9)
    focus=np.maximum(0,1-np.abs(u-height)*3.1)**1.3
    width=(1.66+2.52*breather+1.28*focus)*bulge(u,.54)
    ridge=plane(p,tip,u)
    m.page('DawnEdge').strip(0,*ridge.T,width,(255,255,221),alpha[:,7]*(.8+.2*breather))
    if m.full:
        g=phase(h,.44,1.8)*(1-phase(h,3.1,4.65))
        k=plane(p,tip,min(.92,max(.12,.31*h-.21)))
        m.page('Gleam','Plasma',2).card(1,k,44,32,-1,(255,200,93),g*.91)
        m.page('Spark','Plasma',2).card(2,k,46,11,-.46,(255,246,187),g*.75)
        n=upper-lower
        m.page('HotFacet','Plasma',2).grid(*mesh(lower-.44*n,upper+.55*n,v),
            .263+.216*s,.014+.202*v,(255,151,33),alpha*(.18+.21*crest))
        m.page('Breaklight','Plasma',2).card(1,tip,27,30,-1.1,(255,205,102),
            .42*phase(h,.5,2.2)*(1-phase(h,2.3,3.7)))

def shatter(m,i,j,p,axis,h):
    # Two chips near the foot and one higher spark share the launch tangent.
    r=axis/np.linalg.norm(axis)
    n=V(-r[1],r[0])
    for k,(birth,life) in enumerate(((.34,3.4),(1.19,4.4),(2.14,3.86))):
        t=h-birth
        if not 0<t<life:continue
        seed=j*3.71+i+k*11
        w=1.5+.6*np.sin(seed*4)
        offset=(.02,.18,.83)[k]
        origin=p+axis*(phase(birth,-.6,3.35)*offset)
        v=axis*(.055+.115*phase(birth,.1,2.1))+n*(8.8*np.sin(seed)+(-4,1,1)[k])
        a=V(0,1.22)
        end=origin+v*t*(1-.046*t)+a*.5*t*t
        d=v*(1-.092*t)+a*t
        length=np.linalg.norm(d)
        q=d/max(1,length)
        size=min(21,length*(1.25+.41*np.sin(seed)))*phase(t,0,.65)
        fade=1-phase(t,.49,life)
        st=np.array([0,.45,.8,1])
        path=end+np.outer(st-1,q)*size*(.36+.64*fade)
        m.page('Spit').strip(0,*path.T,w*bulge(st,.5),
            (255,251,203) if k==2 else (255,177,61),fade*bulge(st,.33))
        if k!=2:
            m.page('SpitLight','Plasma',2).card(1,end,9,5,np.arctan2(*q[::-1]),(255,176,54),.49*fade)
