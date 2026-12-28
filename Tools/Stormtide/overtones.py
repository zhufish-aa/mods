"""11–14. Deforming local pieces. In-game C# owns the moving joints,
size of the collision envelope, bank intervals, and direction of each cast."""
from math import sin, cos, pi, tau
import numpy as np
from artillery import tint, unit, fade
from cinders import fire
from hourglass import scale

def sat(x):return np.clip(x,0.,1.)
def gauss(q):return np.exp(-q*q)
def span(n):return np.linspace(0,1,n)
def ink(m,hue,v):return [195,211,218] if m.mode=='bare' else tint(hue,v)

def iris(m,t):
    # Separate front facets and back aperture. A short, asymmetric clench.
    phase=t*tau/32
    blink=(.5+.5*cos(phase))**6
    r=104-1.5*blink
    u=span(41)[None,:]*tau
    v=np.array([[.15,.41,.7,.89,.965,1,1.028]]).T
    x=r*v*np.cos(u)
    y=r*v*np.sin(u)*(1-.39*blink*(1-v))
    edge=.5+.5*np.sin(u*11-phase*3)
    m.layer('Underwing').grid(x,y,u,v,ink(m,'fluorite',.13+.27*v+.37*gauss((v-.96)*14)+.18*edge),.95)
    for i in range(14):
        a=tau*i/14
        h=sin(phase*2+i*2.2)
        m.chip('Splinter',((r+14+h*6)*cos(a),(r+14+h*6)*sin(a)),a+.17*h,13+8*h,6.6,'saltglass',.81)
    if m.mode!='bare':iridescence(m,t,r,blink)

def facet(m,t):
    # The bright channel spans the full distance. Moving facets run
    # away from the throat, refracting from lavender to cold mint.
    u=span(24)[:,None]
    v=np.array([[-1,-.84,-.65,-.3,-.09,.12,.35,.71,.88,1]])
    w=t*tau/24
    chime=np.sin(21*u+3*v-3*w)*.6+np.cos(38*u-2*v-5*w)*.4
    ridge=.14*np.sin(12*u-2*w)
    y=v*(21.2+1.5*chime)
    x=u*512
    skin=sat((1.1-abs(v))*7)
    f=gauss((v-ridge)*5)
    power=.3+.17*chime+.37*f+.25*gauss((abs(v)-.8)*12)
    m.layer('Pressure').grid(x,y,u,v,ink(m,'fluorite',power),skin*.97)
    if m.mode!='bare':dispersion(m,t,x,y,u,v,ridge,chime,w)

def sun(m,t):
    phase=t*tau/30
    h=span(41)[None,:]*tau
    v=np.array([[0,.43,.8,.91,.99,1.15]]).T
    hot=.61*np.sin(7*h-phase*2)+.39*np.cos(11*h+phase*3)
    r=v*(62+v**3*6*hot)
    m.layer('Underwing').grid(r*np.cos(h),r*np.sin(h),h,v,ink(m,'heat',.23+.24*v+.19*hot),sat(7*(1.14-v)))
    # Local updrafts break the silhouette independently of the hotter
    # interior. The roots stay on the moving crust, the ends shear back.
    for i in range(7):
        a=(t+4*i)%15
        ang=i*2.4+.16*cos(i+phase)+.15*sin(phase*2+i)
        life=sin(a*pi/15)
        r=53+5*sin(phase+3*ang)
        fire(m,(r*cos(ang),r*sin(ang)),ang+.48-.76*life,
             15+21*life,18+13*life,.83*life,i*1.6,1.34,True)
    if m.mode!='bare':photosphere(m,t,phase)

def slipfire(m,t):
    # Surface material is stripped from the two shoulders of the core.
    # A denser wake stays close; detached embers coast farther on.
    q=unit((t+1)/6)
    for i,(z,reach,thick) in enumerate([(-.19,152,79),(.29,112,65),(-.75,93,27),(.69,116,34)]):
        h=.74*t+i*4
        wind=.89+.12*sin(.59*h)+.1*cos(.97*h)
        root=(-41+11*abs(z),z*56)
        fire(m,root,pi-z*.16+.063*sin(h),reach*wind,thick*(1+.11*cos(h*.51)),
             (.8-.09*i)*q,i*3.4,1.43)
    for i in range(8):
        age=(t+i*5)%14/14
        sign=(-1)**i
        y=sign*((32+4*i)*(1-age*.69)+4*sin(5*age+i))
        x=-22-age*(115+23*(i%4))
        m.chip('Splinter',(x,y),.18*sign,8+19*age,2+i%3,'flame',sin(age*pi)*q)
    m.light((-62,0),93,.55,'heat',.53*q)

def burst(m,t):
    q=unit(t/5)
    # Opposing, unequal tongues drag the photosphere into the explosion.
    # Project from the impact normal. Adjacent ruptures merge before
    # losing their hot centres; there is no periodic star of rays.
    a=span(65)[None,:]*tau
    v=span(10)[:,None]
    seams=.53*np.sin(3*a+.94)+.37*np.cos(8*a-t*.13)+.24*np.sin(13*a+t*.19)
    heat=.63*np.sin(5*a+3*v-.13*t)+.38*np.sin(17*a-2*v+.19*t)
    split=sat((t-1.5-1.8*seams)/12.)
    drift=1-(1-unit(t/14))**3
    front=51+drift*(57+27*seams+13*heat)
    r=front*(split+(1-split)*v)
    angle=a+.096*drift*np.sin(7*a-4*v)
    x=r*np.cos(angle)*(1+.18*drift)+13*drift
    y=r*np.sin(angle)
    age=unit(t/21)
    skin=sat((1.05-v)*7)*sat((1.2-split)*2)*sat((v+.11-.38*split)*6)
    coverage=sat(1.33+heat*.37+seams*.41-1.93*age)*skin
    white=gauss((v-.64+.16*heat)*4.7)
    m.layer('Underwing').grid(x,y,a,v,ink(m,'heat',.47+.27*seams+.2*heat+.37*white-.29*age),coverage)
    if m.mode!='bare':
        # Pull a changing part of the same hot crust across each break.
        mag=.21+.71*v+.08*heat
        phi=angle-.22*split
        plate(m,'Pressure',x,y,942+207*mag*np.cos(phi),302+207*mag*np.sin(phi),
              tint('amber',.94+.2*seams-.48*age),coverage)
        m.layer('Mineral','Temper',2).grid(x,y,phi*.53+.17*heat-.04*t,1-v,
              tint('heat',.75+.34*white+.3*seams),coverage*(.35+.54*white))
    for i in range(8):
        f=(t-i%3)/float(10+i%6)
        if f<0 or f>=1:continue
        angle=(.17,1.73,2.9,.5,3.4,4.9,5.94,2.23)[i]
        r=(1-(1-f)**3)*(115+51*sin(7*angle))
        m.chip('Splinter',(r*cos(angle),r*sin(angle)),angle,(1-f)*(48+23*cos(angle)),
               3+i%5,'amber',(1-f)**.63)
    m.light((0,0),188,1,'amber',.61*fade(t,3,15))
    if m.mode!='bare':eruption(m,t,q)

def fold(u,v,phase,side):
    # Shoulder, elbow, tip. Banking presents the two wings under different
    # angles. Their span, sweep and projected width respond out of phase.
    beat=phase+.31*side
    shoulder=np.sin(beat-1.05*v)
    bend=np.cos(beat-2.3*v+.42*u)
    tip=sat((v-.46)*1.88)
    bank=side*np.sin(phase-.57)*.19
    sweep=55+34*bend+16*shoulder
    x=(u-.63)*(137-21*tip*bend)-v*sweep-38*tip**2*(1-shoulder)
    y=side*(-8+v*(117+36*shoulder+15*bend)*(1+bank)-17*tip*tip*bend)
    return x,y

def wings(m,t):
    phase=t*tau/28
    # A short heavy breastbone leads. The paired membranes flex about
    # their roots with progressively more lag toward the trailing tip.
    for s in (-1,1):
        u=span(15)[None,:]
        v=span(12)[:,None]
        x,y=fold(u,v,phase,s)
        if m.mode=='bare':
            m.layer('Underwing').grid(x,y,u,v, [135,173,199],.83*sat((1-u-v)*10+.46))
        else:
            membrane(m,t,u,v,x,y,phase,s)
    scale(m,(-4,0),0,167,68,'auric',1,t,.52)
    for sign in (-1,1):
        # Shoulder ridges join the membranes to the leading keel.
        m.chip('Core',(-22,sign*19),-sign*.22,96,11,'auric',.84)
        m.chip('Vane',(35,sign*8),sign*.1,32,4.6,'saltglass',.99)
    m.light((21,0),80,.76,'gold',.24)
    for i in range(5):
        f=(t+5*i)%14/14
        m.chip('Splinter',(-55-f*145,(-1)**i*(14+9*i-f*16)),.07*cos(i),6+30*f,4.3,'gold',sin(pi*f))

def choir(m,t):
    phase=t*tau/32
    # One mesh per resonator. +X points towards the players.
    for i in range(7):
        index=i-3
        n=abs(index)
        attack=(.5+.5*cos(phase-.71*n))**4
        flare=7*attack
        # The central pipe seats first. Fire on local frame six, then
        # kick each barrel back into its individual socket.
        piston=(.5+.5*cos(phase-2.14-.31*n))**9
        lip=-n*24-7+flare+12*attack-31*piston
        tube=179+lip+4*n
        u=span(11)[:,None]
        v=span(6)[None,:]
        # Roll into a shadowed ferrule so that the plate cannot end
        # in a straight crop across seven adjacent bells.
        foot=sat((u-.70)*3.34)
        x=lip-u*tube-12*foot*(1-(2*v-1)**2)
        y=39*index+(v-.5)*(38+8*np.exp(-u*16)-15*foot)
        if m.mode=='bare':
            m.layer('Pressure').grid(x,y,u,v,[180,186,201],.87)
        else:
            pipe(m,t,i,u,v,x,y,attack,lip)
        m.light((lip,index*39),52,.75,'brassrim',.18+.38*attack)
        # Hot compressed air just inside the bell. Offset the valve and
        # throat in the same local frame even at maximum extension.
        if m.mode!='bare':
            m.shell('Core',(lip-11,index*39),0,17+26*attack,9+10*attack,
                    [.47,1,.55,.11],'brassrim',.45+.55*attack,rough=.16,heat=1.19)
            m.chip('Vane',(lip+2,index*39),pi/2,22+16*attack,5,'brassrim',.83)
            m.light((lip,index*39),73,.51,'amber',.57*attack)

def note(m,t):
    # Match the bowed collision surface in ChoirBank.Point.
    f=t*tau/20
    v=span(25)[:,None]*2-1
    u=np.array([[-1,-.72,-.36,.04,.27,.67,.92,1]])
    cut=np.cos(v*14-f*2)*.6+np.sin(v*9+f)*.4
    cap=np.sqrt(sat((1-v*v)*3.2))
    x=-43*v*v+cap*(16*u+3*cut*(1-u)*.5)
    y=v*(129+7*u)
    lit=.55+.22*cut+.26*u+.24*gauss((u-.18)*4)
    m.layer('Pressure').grid(x,y,u,v,ink(m,'nickel',lit),sat((1.06-abs(v))*8))
    if m.mode!='bare':harmonics(m,t,u,v,x,y,cut)

overtones={
    'DeepIris':(32,iris),
    'Facet':(24,facet),
    'RedSun':(30,sun),
    'Slipfire':(28,slipfire),
    'Wildfire':(22,burst,('Spall',1,(22,0),(3.4,0),7,.18,'ffd083',3.8,13,5,True)),
    'Ghostwing':(28,wings),
    'Choir':(32,choir),
    'Cantus':(20,note),
}

# A single grey plate supplies local detail, never timing or movement.
# Vertex colours here are lighting, not an opacity swap on an afterimage.
def plate(m,name,x,y,px,py,c,a,blend=1):
    m.layer(name,'Overtones',blend).grid(x,y,px/1254,py/1254,c,a)

def iridescence(m,t,r,blink):
    phase=t*tau/32
    u=tau*span(41)[None,:]
    d=np.array([0,.17,.39,.58,.79,.93,1.0,1.06])[:,None]
    shape=np.sin(5*u+2*phase)
    a=u+.094*(1-d)*np.cos(2*phase+3*u)
    x=r*d*np.cos(a)
    # The socket stays round where the refracted beams attach. The pupil
    # follows the moving glint while the inner iris contracts across it.
    x+=19*np.sin(phase)*(1-d)**2
    y=r*d*np.sin(a)*(1-.58*blink*sat(1.04-d*d))
    uv=d*(1+.31*(1-d)*blink)
    spec=gauss(np.sin(u+phase*.5)*4)
    edge=gauss((d-.86-.08*shape)*9)
    shade=184+33*shape+45*edge+65*spec
    c=np.stack([shade*.96,shade,shade*1.13],axis=2)
    plate(m,'Pressure',x,y,311+226*uv*np.cos(u)*(1+.96*blink*(1-d)**3),304+226*uv*np.sin(u),c,.99)
    m.layer('Vane','Temper',2).grid(x,y,u*.86+1.5*(t//9),1-d,
        tint('moonpool',.57+.31*edge+.1*shape),(.21*edge+.86*spec)*d**1.45)
    m.light((0,0),196,1,'fluorite',.47)
    for s in [-1,1]:
        # Hot points run on the iris, their rays pointing off the facet.
        a=phase+pi*.45*s
        at=(r*.83*cos(a),r*.83*sin(a)*(1-.18*blink))
        m.light(at,57,.68,'saltglass',.62)
        m.chip('Core',at,a,20,8,'saltglass',.9)

def dispersion(m,t,x,y,u,v,ridge,chime,phase):
    halo=gauss((v-ridge)*3.9)
    flux=.5+.5*np.sin(23*u-4*phase+.96*chime)
    m.layer('Mineral','Rill',2).grid(x,y,u*2.27-t*.122,v*.63+.51+.07*chime,
        tint('saltglass',.48+.27*chime+.38*halo),(.58+.33*flux)*sat(2.4-2*abs(v)))
    m.layer('Vane','Temper',2).grid(x,y,u*1.61+v*.1+1.5*(t//9),1-v*v,
        tint('fluorite',.63+.28*flux),.68*halo+.27*flux)
    m.layer('Core','Flat',2).grid(x,y,u,v,tint('saltglass',.61+.22*flux+.15*chime),halo*(.54+.23*flux))
    for i in range(8):
        d=(t+i*2.36)%12/12
        s=(-1)**i
        m.chip('Splinter',(d*491,s*(18+13*d)+2*cos(t+i)),s*.04,6+d*22,
            2.7,'saltglass',.98*sin(d*pi))
    m.light((240,0),428,.16,'fluorite',.44)

def photosphere(m,t,phase):
    a=span(39)[None,:]*tau
    v=np.array([0,.16,.37,.58,.78,.91,1.,1.12,1.28])[:,None]
    # Different speeds at the core and surface. Rock plates part, the new
    # magma is exposed and the cooler rim is dragged in behind the flare.
    k=.37*np.sin(2*phase-a*3)+.25*np.cos(phase+v*7+a*6)
    rad=v*(61+6*k+v**2*(2.9*np.sin(5*a-3*phase)+1.8*np.sin(11*a+phase)))
    theta=a+.052*np.sin(phase-v*6+a*4)
    x=rad*np.cos(theta)
    y=rad*np.sin(theta)-4*k
    phi=a+.34*np.sin(phase+v*3.6)+.11*np.sin(3*a+2*phase)
    # Layer two distinct fields of convection behind the torn crust.
    # The fast, bright upwelling is visible only between the cooler plates.
    ridge=np.sin(3*a+phase+8*v)*.64+.36*np.cos(7*a-phase*2-9*v)
    pore=sat(.42+1.73*ridge-1.18*v)
    level=gauss((v-.76+.1*k)*6)
    rad2=v*(.91-.1*k)
    plate(m,'Pressure',x,y,940+194*rad2*np.cos(a-phase),304+194*rad2*np.sin(a-phase),
          tint('amber',.69+.32*ridge+.24*level),sat((1.24-v)*5))
    slag=v*(1+.12*(1-v)*np.cos(7*a-2*phase))
    shade=204+62*k+58*level
    col=np.stack([shade*1.26,shade*.96,shade*.82],axis=2)
    plate(m,'Mineral',x,y,942+211*slag*np.cos(phi),302+211*slag*np.sin(phi),col,sat((1.23-v)*6)*(1-pore))
    cross=sat(.41+.35*np.cos(a*7-3*phase)+.49*k)
    m.layer('Cinder','Rill',2).grid(x,y,phi*.47+phase*.18,v+phase*.21+.08*k,
        tint('heat',.53+.26*cross+.29*level),sat(4-3.4*v)*(.17+.72*level*cross))
    m.light((0,-12),146,1,'heat',.56)
    for i in range(6):
        u=(t+3*i)%15/15
        a=tau*i/6+.44*u
        m.chip('Splinter',((53+28*u)*cos(a),(53+22*u)*sin(a)-16*u),
            a-.19,2+10*u,3.2,'amber',sin(pi*u))

def eruption(m,t,q):
    # Radial combustion, bright fracture peak on tick 3. The impulse
    # outruns the dark flakes, leaving the centre empty behind it.
    a=span(43)[None,:]*tau
    v=span(7)[:,None]
    w=np.sin(a*7+t*.4)+.43*np.sin(a*13-t*.2)
    outer=60+52*(1-(1-q)**3)+t*3.7+6*w
    p=unit(t/15)
    r=outer*(p+(1-p)*v)
    x=r*np.cos(a)
    y=r*np.sin(a)
    k=gauss((v-.87)*8)
    m.layer('Cinder','Rill',2).grid(x,y,a*.36+v*.19,v+.24*w-t*.09,
        tint('heat',.55+.36*k+.25*w),fade(t,4,16)*sat(.63+.32*w))
    m.layer('Core','Flat',2).grid(x,y,a,v,tint('amber',.59+.16*w+.41*k),
        (1-p)*(.23+.33*k+.18*w)*fade(t,3,12))
    for i in range(11):
        ang=2.4*i
        d=8+i%5
        m.ember('Splinter',(48*cos(ang),48*sin(ang)),(d*cos(ang),d*sin(ang)),t-i%4,
            15,6,.19,.06,'iron',1,.18)

def membrane(m,t,u,v,x,y,phase,s):
    # Keep the exposed leading edge taut while the ribs behind it bank
    # in sequence. UVs measured from the bottom (wing root) upwards.
    bend=np.sin(1.4*u-4*v+phase)
    ridge=gauss((u+v-.94+.08*bend)*5.5)
    lit=181+62*bend+84*ridge
    color=np.stack([lit*1.1,lit,lit*1.05],axis=2)
    drift=v*(1-v)*np.cos(3*phase-9*v+4*u)
    sample=32+561*u+36*drift
    plate(m,'Underwing',x,y,sample,1210-540*v+45*drift,color,.94)
    plate(m,'Mineral',x,y,sample,1210-540*v+45*drift,[255,214,154],.11+.48*ridge,2)
    # Laminar compression along the real forward fold, including its tip.
    a=span(15)[:,None]
    b=np.array([[-1.,-.63,-.1,.54,1.]])
    edge,py=fold(.974-.941*a,a,phase,s)
    px=edge+b*(8+4*np.sin(phase+2*a))*(1-a*.87)
    m.layer('Vane','Temper',2).grid(px,py,a+.36*b+1.5*(t//9),1-b*b,
        tint('auric',.65+.4*gauss(b*3)),(1-b*b)*sat(4-3.6*a))
    for j in range(3):
        m.shell('Condensate',(-72-j*23,s*(9+17*j)),pi-.11*s,120-22*j,18-4*j,
            [.91,.78,.36,.04],'marcasite',.56,rough=.22,seed=j)

def pipe(m,t,i,u,v,x,y,attack,lip):
    # Seven pipes, seven separate throats. The flared rims have different
    # offsets from the shafts on the source plate. Do not stretch neighbours.
    left=[691,746,795,876,966,1041,1097]
    right=[793,858,917,1006,1086,1136,1192]
    centres=[734,797,861,942,1024,1088,1149]
    top=[842,785,721,662,720,785,841]
    toe=[1190,1195,1205,1215,1202,1195,1190]
    r=centres[i]
    flare=sat((.29-u)*4)
    ax=r+(left[i]-r)*flare-30*(1-flare)
    bx=r+(right[i]-r)*flare+30*(1-flare)
    glare=gauss((u-1.24+(t/32-.085*abs(i-3))%1*1.6)*7)
    c=157+79*attack+89*glare+38*(1-u)-71*sat((u-.59)*2.7)
    plate(m,'Pressure',x,y,ax+(bx-ax)*v,top[i]+(toe[i]-top[i])*u,
          np.concatenate([c*1.14,c,c*.93],axis=1)[:,None,:],sat((1-u)*6))
    m.layer('Mineral','Flat',2).grid(x,y,u,v,tint('brassrim',.52+.33*attack+v*.1),
        (glare*.65*sat(9*v*(1-v))+.37*attack*gauss(10*u))*sat(6*(1-u)))
    # A rolled reflection around the end of the return sleeve.
    q=span(9)[None,:]
    radius=1-(2*q-1)**2
    length=span(6)[:,None]
    ex=x[-3,0]-length*16-5*radius
    ey=39*(i-3)+(q-.5)*32
    level=.22+.54*radius+.18*np.sin(length*8)+.19*attack
    m.layer('Cinder').grid(ex,ey,length,q,tint('brassrim',level),
        sat((1-length)*3)*sat(5*radius))
    m.light((lip,39*(i-3)),22,.62,'amber',attack*.81)

def harmonics(m,t,u,v,x,y,cut):
    q=t*tau/20
    # Refraction moves around the pressure front; the outward moving
    # edge and the two dissipating, broken echoes travel independently.
    edge=gauss((u-.39-.11*cut)*5)
    cap=sat(6*(1-v*v))
    m.layer('Vane','Flat',2).grid(x,y,u,v,[255,250,233],edge*.95*cap)
    # Each throat sheds a short, faceted pulse. They meet at the same
    # bowed front. Ends lose depth and narrow into a hot travelling edge.
    for j in range(-3,4):
        b=j*.302
        w=.5+.5*cos(q*2-.82*j)
        l=40+33*w-abs(j)*4
        ang=pi-b*.29
        x0=-43*b*b
        y0=b*122
        m.shell('Condensate',(x0,y0),ang,l+33,52-abs(j)*5,
                [1,.88,.44,.09],'slate',.73,rough=.18,heat=.7,seed=3*j)
        m.shell('Mineral',(x0+4,y0),ang,l,31-abs(j)*3,
                [.63,1,.46,.31,.02],'vapour',.9,rough=.14,heat=1.04,seed=j)
        m.chip('Core',(x0+9,y0),ang-.12*b,19+33*w,5.3,'vapour',.94)
    flow=sat(.39+.56*np.sin(14*v+q*2)+.26*cut)
    m.layer('Cinder','Rill',2).grid(x,y,v*.71+.1*cut-t*.165,u*.51+.43,
        tint('vapour',.48+.33*flow),(.38+flow*.61)*sat(1-u*u)*cap)
    for i in range(10):
        f=(t+3*i)%10/10
        h=i*.2-.9
        m.chip('Splinter',(-39*h*h-113*f,h*143),-h*.22,4+f*27,3.4,'vapour',sin(f*pi))
    m.light((-15,0),102,1.98,'vapour',.36)
