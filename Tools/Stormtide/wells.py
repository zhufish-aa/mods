"""11 • Water and iridescent nacre. Native Effekseer projects use a
longitudinal wave and an independent grazing reflection; no image cells.
The open side of the shell or well is local +X. Game units, 60 Hz.
"""
from math import cos,sin,pi,tau,exp
import numpy as np
from artillery import ramp,pigments,tint,unit,fade
from mineral import material

pigments.update(
    moonpool=ramp('090d28 213870 2d8f9e 64edda f1fff7'),
    fluorite=ramp('100f2e 3a296a 72459e c79cfc fff8eb'),
    saltglass=ramp('151134 373281 7775bc b6d3ff fffff8'))
def sat(x):return np.clip(x,0.,1.)
def bell(x):return np.exp(-x*x)

def pearl(m,t):
    # A compact, solid forward mass. The light shifts over its convex
    # surface; the dark crescent on its far side survives a bright sky.
    u=np.linspace(0,1,13)[:,None]
    v=np.array([[-1,-.87,-.59,-.27,.03,.34,.61,.89,1.]])
    r=2*u-1
    b=19*u+v*2-.91*t
    x=9*r
    y=v*8.5*np.sqrt(sat(1-r**2))*(1+.035*np.sin(b))
    look=np.sqrt(sat(1-r*r))*np.sqrt(sat(1-v*v))
    pale=.16+.35*look-.16*v+.08*np.sin(b+v*.44)
    rim=.69*bell((look-.34)*6.6)*sat(r-v)
    ink=tint('fluorite',pale+rim) if m.mode!='bare' else [168,175,203]
    m.layer('Pressure').grid(x,y,u,v,ink,sat(6*(1.13-abs(v))))
    if m.mode!='bare':
        gleam=bell((v+.47+.16*np.cos(4*u-.3*t))*4.33)*sat(2*u)
        m.layer('Undercurrent','Rill',2).grid(x,y,u-.043*t,.52+.39*v,
            tint('saltglass',.69+.31*look),gleam*.88)
    m.chip('Core',(3.7,-2+.62*sin(t*.61)),-.44,7,3.18,'saltglass',1)
    m.shell('Condensate',(-5,0),pi,27+3.3*sin(.85*t),9.6,
        [.73,1,.7,.42,.51,.21,.13,.0],'fluorite',.74,rough=.25,hard=.11)
    m.light((2,0),16,1.17,'fluorite',.45)

def spear(m,t):
    # A sharp mineral wedge. A fractured, retreating back and hot
    # leading point give it a different speed read than the round pearl.
    m.shell('Pressure',(-31,1),-.026,46,17.3,
        [.0,.41,.46,.73,.54,.83,1,.86,.73,.32,.04],'moonpool',.97,
        rough=.17,hard=-.118,heat=.99,tilt=.06,seed=1.66)
    m.chip('Core',(3,-2.3),.065,26,6.6,'moonpool',.97,1.26)
    for i in (-1,1):
        d=(t+2*i)%6
        m.ember('Splinter',(-6,i*5),(-7.5,i*.84),d,6,3.31,.02,.069,'saltglass',.8)
    m.light((6,-1),22,.58,'moonpool',.48)

def well(m,t):
    # Local +X is the side that fires. Water wells up over the lip,
    # draws inward, then accelerates in the last six ticks. Keep the
    # middle translucent so the reflected iris is visible through it.
    wet=unit((t+1)/5)
    held=unit((t-3)/11)
    push=unit((t-18)/7)
    draw=exp(-((t-17)/2.95)**2)
    u=np.array([[0,.15,.38,.60,.76,.86,.93,.978,1]]).T
    v=np.linspace(-1,1,19)[None,:]
    cap=np.sqrt(sat(1-v*v))
    rip=.66*np.sin(7.7*v+.81*t-2*u)+.34*np.cos(10.7*v-.68*t-4*u)
    rise=4*wet+9*held-5*draw+13.6*push**1.63
    width=19+6*wet+2*draw-4.7*push
    front=5+cap*(rise+2.1*rip+1.4*v)
    x=-1+(front+1)*u
    y=width*v*(1-.09*u+.034*cap*rip)
    crest=bell((u-.93+.02*rip)*14)
    slope=.5+.5*np.sin(10*v+4*u-.47*t)
    lit=wet*(.69+.22*held+.09*push)
    edge=.36+.64*sat(1.25*abs(v)+u**3)
    a=lit*sat((1-abs(v))*6.5)*sat(3*u)*edge
    ink=.25+.26*u+.14*rip+.34*crest+.13*push+.07*slope
    color=tint('fluorite',ink) if m.mode!='bare' else [196,202,229]
    m.layer('Pressure').grid(x,y,u,v,color,a)
    if m.mode!='bare':
        facet=sat(.15+.47*slope+.27*rip+.34*u)
        m.layer('Mineral','Rill',2).grid(x,y,u*.74-t*.095,
            v*.58+.49+.1*rip,tint('saltglass',ink+.16),a*facet*.62)
        gloss=sat((.37+.63*slope)*crest)
        m.layer('Core','Flat',2).grid(x,y,u,v,tint('saltglass',ink+.08),
            a*gloss*(.43+.27*push))
    # Detached glints start at a shoulder of the moving surface. Avoid
    # drawing a shaft that might be mistaken for an already live jet.
    for j in range(5):
        age=(t+3.4*j)%15
        b=-.76+.38*j
        lip=5+max(0,rise-.9*age)*((1-b*b)**.5)
        energy=sin(age*pi/15)*lit
        origin=(lip+age*(.83+.058*age),b*(width-.39*age)+.89*cos(t*.51+j))
        m.chip('Splinter',origin,-b*.22,2+6.6*energy,1.7+1.5*energy,'saltglass',energy)
    m.light((6+rise*.47,0),18+5*push,2.06,'fluorite',lit*(.43+.18*push))

def plumb(m,t):
    # The hit test in Underwell.cs and the leading face of this
    # moving pressure column rise together. The first cross section
    # stays inside the well. The broken cap peels back after frame 18.
    q=unit((t+1)/13)
    length=345*q*(2-q)*unit((27-t)/10)
    if length<.5:return
    p=fade(t,17,27)
    u=np.linspace(0,1,39)[:,None]
    v=np.array([[-1,-.87,-.63,-.57,-.26,-.05,.22,.47,.74,.89,1]])
    height=sat((u-.71)*4.5)
    phase=length*u*.087-1.41*t+2.61*v
    ripple=.42*np.cos(phase)+.33*np.sin(phase*1.7+v*3)+.25*np.sin(3.85*phase)
    plane=.61*np.cos(7*v-.34*t+u*3)+.39*np.sin(13*v+.7*t-3.2*u)
    drag=(.08+.14*(1-p))*(v*v+.18*plane+.21*abs(v)*ripple)
    x=length*u*(1-sat(drag)*height)
    width=np.interp(u,[0,.05,.16,.35,.69,.81,.87,.96,1],
        [1.11,1.21,.91,.82,1,.87,1.17,.83,.21])
    y=(v*23*width*(1+.25*ripple*v*v)+3.24*plane*height)*(.32+.68*p)
    edge=sat((1.1-abs(v))*5)
    edge=edge*sat((1.03-u)*19)*(sat(1.23-.36*height+.43*height*ripple))
    bright=bell((v+.33+.18*plane)*4.7)
    ink=.34+.18*plane+.13*ripple-.11*v+.21*height+.23*bright
    col=tint('fluorite',ink) if m.mode!='bare' else [178,190,217]
    m.layer('Pressure').grid(x,y,u,v,col,edge*p*.95)
    if m.mode!='bare':
        # Vary direction and speed across the centre, leaving the dark
        # right side and the negative space just below the crest intact.
        sheen=sat(.38+.34*ripple+.5*bright-.17*plane+.31*height)
        m.layer('Mineral','Patina').grid(x,y,.131+.69*u+.073*plane,
            .366+.098*v+.017*ripple,tint('saltglass',ink+.21),edge*sheen*p*.67)
        thin=bell(7*(v-.57-.1*plane))+.61*bell(8*(v+.86+.12*ripple))
        foil=(bright*.55+sat(thin)+height*height*.65)*sat(.62+.43*plane+.34*ripple)
        m.layer('Undercurrent','Rill',2).grid(x,y,x/142-.097*t+.117*ripple,
            v*.49+.5+.16*plane,tint('moonpool',.82+.16*bright),p*edge*foil)
        m.layer('Vane','Temper',2).grid(x,y,u*1.23-.082*t,.56+.44*v,
            tint('fluorite',ink+.32),edge*p*sheen*bright*.35)
    for j in range(10):
        s=1 if j%2 else -1
        a=t-j*.86
        if a<0:continue
        onset=unit((1+j*.86)/13)
        origin=(min(length*.94,345*onset*(2-onset)*.81),s*(12+2.62*(j%4)))
        m.ember('Cinder',origin,(6.96+2.33*sin(j),s*(1.61+.83*(j%3))),a,14,
            4.91-j%3,.015,.067,'saltglass',.9*p,s*.17)
    m.light((length*.89,0),38,1.61,'fluorite',.47*p)

def clap(m,t):
    # Pressure runs away from the point of contact in two low, actively
    # fracturing fronts. Keep the far edge hot as the heel falls apart.
    # X points into the stone. No opaque face extends under its surface.
    age=unit((t+1)/20)
    length=43+119*(1-exp(-.265*t))
    k=fade(t,5,20)
    if k<.005:return
    for s in (1,-1):
        u=np.linspace(.67*age**1.43,1,21)[:,None]
        v=np.array([[0,.08,.24,.44,.6,.75,.93,1]])
        phase=21*u-1.04*t+v*2.71+s*2
        diff=.58*np.sin(phase)+.27*np.sin(phase*2.16)+.15*np.cos(3.15*phase+v)
        co=sat(1-abs(v-.33)*2)
        wedge=np.interp(u,[0,.1,.32,.49,.64,.76,.85,.963,1],
              [.75,1,.58,.78,.41,.6,.39,.14,0])
        wedge*=1.12-.15*s
        x=1.72-31*k**.7*wedge*(v+.28*v**3*diff)-8*k*bell((u-.81)*12)*v
        y=s*length*(u+v*.036*diff-.12*v*v*(1-u))
        shade=.34+.38*v+.21*diff-.09*co
        opacity=k*sat(9*(u-.67*age**1.43))*sat(4*(1.13-v))
        ink=tint('fluorite',shade) if m.mode!='bare' else [173,178,186]
        m.layer('Pressure').grid(x,y,u,v,ink,.96*opacity)
        if m.mode!='bare':
            m.layer('Mineral','Patina').grid(x,y,u+.057*diff,.13+.09*(v-.45),
                tint('saltglass',shade+.17),opacity*.65)
            m.layer('Undercurrent','Rill',2).grid(x,y,.931*u-.077*t,v+.04*diff,
                tint('moonpool',shade+.31),opacity*sat(co*.4+.64*v+.27*diff))
            m.layer('Core','Temper',2).grid(x,y,1.12*u-.13*t,v,
                tint('fluorite',.84+.16*v),opacity*sat((v-.76)*5)*(.49+.41*diff))
        for j in range(6):
            agej=t-j%3
            m.ember('Splinter',(-9,6*s),(-2.4-j*1.61,s*(17.7-j*1.64)),agej,14+j,
                7.8-j*.66,.012,.113,'saltglass',.86,s*.24)
    m.light((-9,0),39,2.27,'saltglass',.71*fade(t,1,13))

def receive(m,t):
    m.shell('Pressure',(10,0),pi,30+46*unit(t/12),17,
       [.16,1,.86,.63,.39,.31,.08,0],'moonpool',.92,rough=.16,heat=1.19)
    m.chip('Core',(3,0),0,24,7,'moonpool',.96,1.31)
    m.light((2,0),28,.73,'moonpool',.58)

def fracture(m,t):
    for j in range(13):
        theta=2.4*j+.33
        speed=8+.79*(j*5%9)
        move=(cos(theta)*speed,sin(theta)*speed*.77)
        age=t-j%4
        m.ember('Splinter',(2*move[0],2*move[1]),move,age,16+j%7,
                8+2*cos(4*j),.21,.14,'moonpool' if j%3 else 'saltglass',1,.17*(-1)**j)
    k=fade(t,2,8)
    m.chip('Core',(0,0),-.24,81+6*t,14*k,'moonpool',k,1.29)
    m.light((3,0),47,1.16,'moonpool',.75*fade(t,2,12))

def prism(m,t):
    k=fade(t,1,9)
    for s in (-1,1):
        where=(0,4*s)
        direction=.85*s
        m.shell('Pressure',where,direction,29+23*(1-exp(-.4*t)),17*k,
            [.17,.62,1,.51,.67,.19,.12,.0],'moonpool' if s>0 else 'fluorite',k,rough=.23,bow=.31*s)
        for j in range(3):
            m.ember('Cinder',(0,6*s),(6.4+1.1*j,s*(5.61-1.53*j)),t-j%2,11,
                 3.7-j*.45,.05,.079,'saltglass',.96)
    m.chip('Vane',(11,1),0,38,8*k,'saltglass',k,1.17)
    m.light((5,0),29,1.6,'moonpool',.56*k)

def rupture(m,t):
    # Airborne shells cannot kick up a floor. A compact transient is
    # torn off the leading third instead. The opening is in the direction
    # of travel. The damaging pearls have their own separate launch.
    k=fade(t,2,12)
    high=fade(t,1,7)
    for s in (1,-1):
        distance=12+63*(1-exp(-.32*(t+1)))
        depth=21+7*(s>0)
        r=unit((t+1)/16)
        u=np.linspace(.62*r,1,14)[:,None]
        v=np.array([[-1,-.81,-.48,-.19,.21,.41,.64,.88,1]])
        wave=17*u-.79*t+2.1*v+3*s
        grain=.22*np.sin(wave)+.25*np.sin(2.18*wave)
        span=np.interp(u,[0,.21,.41,.66,.79,1],[.6,.82,1,.57,.36,0])
        x=24-44*u*u+depth*span*v*k*(1+.31*grain)
        y=s*(u*distance+5+grain*3.9)
        ink=.43+.28*v+.33*grain+.12*bell((v-.61)*6)
        value=tint('fluorite',ink) if m.mode!='bare' else [169,173,179]
        density=k*sat((1.17-abs(v))*3.3)*sat((.67-r+u)*3.3)
        if k>.006:
            m.layer('Pressure').grid(x,y,u,v,value,density*.83)
            if m.mode!='bare':
                m.layer('Undercurrent','Rill',2).grid(x,y,.97*u-.065*t,.48+.4*v,
                   tint('moonpool',ink+.22),sat(.58+.63*grain+.39*v)*density)
        for j in range(5):
            m.ember('Cinder',(11-j*4,s*(14+j*4)),(2.2-2.49*j,s*(9.2-.7*j)),t-j%3,
                9+j,5.6-j*.48,.009,.076,'saltglass',.88,.15*s)
    m.chip('Core',(18,0),1.48,74+7*t,12*high,'saltglass',high,1.25)
    m.light((11,0),39,1.46,'moonpool',k*.69)

def drift(m,t):
    # Behind the LIVE shell at its actual position. Each section sweeps
    # off a shoulder. The turn and speed of the plunge drive its heading
    # and world length. No scratch marks left at the launch point.
    z=unit((t+1)/4)
    for s in (-1,1):
        u=np.linspace(0,1,17)[:,None]
        v=np.array([[-1,-.87,-.63,-.26,.01,.31,.72,1]])
        phase=15*u+4*s-1.22*t+1.24*v
        wave=.62*np.sin(phase)+.24*np.sin(2.17*phase)+.14*np.sin(phase*4)
        width=np.interp(u,[0,.26,.44,.6,.79,1],[.43,1,.86,.65,.38,0])
        x=21-(124+8*s)*u*z+5*(1-u)*wave
        y=s*(36+28*np.sin(2.45*u)+13*width*v*(1+.36*wave))
        ink=.36+.25*v+.26*wave+.16*(1-u)
        color=tint('fluorite',ink) if m.mode!='bare' else [170,196,209]
        alpha=sat((1-u)*2.8)*sat((1.12-abs(v))*6)*z
        m.layer('Pressure').grid(x,y,u,v,color,alpha*.85)
        if m.mode!='bare':
            m.layer('Mineral','Patina').grid(x,y,.17+.71*u,.61+.1*v,tint('saltglass',ink+.19),alpha*.61)
            m.layer('Undercurrent','Rill',2).grid(x,y,.96*u-.099*t,.44+.42*v,
                tint('moonpool',ink+.28),sat(.34+.37*v+.31*wave)*alpha)
        for j in range(5):
            age=(t+2*j+3*s)%10
            m.ember('Cinder',(-25,s*(58+2*j)),(-9.41-j,.55*s*j),age,9,2.73+(j%3),
                    .02,.077,'saltglass',.8*z)

refraction={
    'Nacre':(29,pearl),
    'Stalactite':(29,spear),
    'Wellhead':(27,well),
    'Plumb':(30,plumb,('Foam',1,(4,0),(7,.05),2.3,.06,'a7c7fa',2.64,15,3)),
    'Clap':(23,clap,('Mineral chips',0,(-8,0),(-4,0),4.5,.14,'e5d4ff',3.15,13,4,True)),
    'Return':(16,receive),
    'Fissure':(26,fracture,('Scales',2,(0,0),(8,0),6.4,.06,'b5fff1',3.7,13,5,True)),
    'Prism':(13,prism),
    'Drift':(32,drift),
    'Rupture':(18,rupture)
}
