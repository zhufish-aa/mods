"""10 • suspended sea. Units are pixels, local +X follows the joint.
A working profile has a pressure face, an underside, travelling caustics
and a broken film on the boundary. Animated models + native short droplets.
"""
from math import sin,cos,pi,tau,exp
import numpy as np
from artillery import tint,unit,fade,ramp,pigments
from mineral import material

pigments.update(abyss=ramp('081832 0e3664 0874a5 3bcfe3 eafffa'),
                sunlit=ramp('082747 0c678c 3dbbb7 9beade fbfff3'),
                brine=ramp('102142 305389 729dc3 b4e6f2 fffdef'),
                windward=ramp('552138 c16836 f7a840 ffe484 fffffe'))

def sat(x):return np.clip(x,0,1)
def pulse(x):return np.exp(-x*x)

def skin(m,origin,angle,length,diameter,profile,alpha,*,side=1,speed=1,swirl=.1,bow=0,seed=0,wake=0,lit=1):
    if min(length,diameter)<.29 or alpha<.012:return
    # Keep vertices on the caustic and on the two edges. A 12 px drop
    # does not need the same longitudinal sampling as a 150 px breaker.
    points=max(9,min(23,int(length/6+.5)+2))
    u=np.linspace(0,1,points)[:,None]
    v=np.array([[-1,-.85,-.57,-.33,-.08,.18,.49,.84,1]])
    age=m.t*speed+seed
    a,b=13*u-.83*age+1.3*v,31*u-1.77*age-1.94*v
    c=2.3*b-.14*age+.21*a
    edge=4*u*(1-u)
    wave=.55*np.sin(a)+.26*np.sin(b)+.19*np.cos(c)
    pad=np.interp(u,np.linspace(0,1,len(profile)),profile)
    thick=.5*diameter*pad*(1+swirl*v*v*wave)
    centre=diameter*edge*(bow+.031*np.sin(a))
    d=(v*thick+centre)*side
    s=length*(u+edge*(.03*wave-.04*v+.043*np.sin(a*.8)))
    if wake:
        # The lip keeps moving as the thinner film behind it is pulled
        # back into the flow. Deform both highlights with the same strain.
        s-=length*wake*(1-u)**2*(.11*wave+.12*v*v)
    dx,dy=cos(angle),sin(angle)
    x0,y0=origin
    x=x0+s*dx-d*dy
    y=y0+s*dy+d*dx
    trans=alpha*sat((1.08-np.abs(v))*6)*sat((.49+1.8*edge)+.13*wave)
    f=.4-.23*v+.11*wave+.23*pulse(4*(v+.47+.13*wave))+.108*np.sin(b*.63+v)
    if m.mode=='bare':
        m.layer('Pressure').grid(x,y,u,v,[173,196,208],trans)
        return
    m.layer('Pressure','Temper').grid(x,y,u+.19*v-age*.037,.5+.48*v,tint('abyss',f*lit),trans*.98)
    # One translucent searchlight through the lower body plus two
    # narrow, travelling caustics. Leave the bottom of the wave dark.
    sheet=sat(1-abs(v-.18*np.sin(a))*.87)*edge
    if diameter>19 and length>61:
        m.layer('Mineral','Patina').grid(x,y,u*.69+.15+.084*np.sin(.5*age+a),
            .866+.078*v+.018*wave,tint('brine',f+.28),sat(sheet*alpha*.67))
    band=pulse(4.63*(v+.5-.12*np.sin(a+.93)))+.61*pulse(6.5*(v-.19-.14*wave))
    albedo=sat(band*(.59+.23*wave+.28*np.sin(c*.42)))*sat(edge*3)
    m.layer('Undercurrent','Rill',2).grid(x,y,u-.056*age+.066*v,v*.39+.43+.08*wave,
        tint('sunlit',f+.15),albedo*alpha*.87)
    foam=sat((.75+.39*wave)*pulse(7*(v+.846))+.61*pulse(6*(v-.939)))
    m.layer('Vane','Temper',2).grid(x,y,u-.12*age,.49+.34*v,tint('brine',.77+.2*wave),foam*alpha*.88)
    if m.mode=='full' and lit>=.99 and diameter>26:
        m.light((x0+dx*length*.64,y0+dy*length*.64),diameter*1.36,.94,'azure',alpha*.16)

def thermal(m,t):
    # Warm updraft over the window. No hard edge and no closed symbols.
    f=fade(t,6,22)
    m.light((4,0),17,1.19,'windward',.31*f)
    for j in range(6):
        age=t-j*1.07
        if age<0:continue
        s=5.4*age+.046*age**2
        sign=(-1)**j
        k=fade(age,3,15)
        at=(s,sign*(5+j*3.41+.46*age))
        m.chip('Core',at,sign*.076,8+age*.47,2.75,'windward',k*.72,1.16)
        m.ember('Splinter',(4,sign*(8+3*j)),(8+.36*j,.55*sign),age,15,
            2.62,.012,.053,'windward',.98)

def swell(m,t):
    # Local X follows the forehead. Water splits *around* the mass of
    # the head and is shed into the air behind its two contact edges.
    f=.73+.14*sin(t*.5)
    u=np.linspace(0,1,18)[:,None]
    v=np.array([[-1,-.83,-.47,-.03,.34,.68,.95,1]])
    for i in (-1,1):
        b=1.02*t+3.5*i
        height=1.45*np.sin(26*u-b+2*v)
        x=19-82*u**1.92+v*(5+8*u)+height*u
        y=i*(3+(34+height)*np.sin(1.49*u)-v*(6+2*u)*u)
        pressure=sat(.46+.21*height+.18*np.sin(12*u-.42*b)-.22*v)
        foam=sat((1-abs(v))*2.1)*sat(5*(1-u))
        ink=tint('abyss',.27+pressure) if m.mode!='bare' else [197,213,213]
        m.layer('Pressure','Temper').grid(x,y,u-.09*t,v*.44+.5,ink,foam*f)
        if m.mode!='bare':
            m.layer('Undercurrent','Rill',2).grid(x,y,u-.04*t,v*.43+.51,
                tint('sunlit',pressure+.19),foam*pressure*.69)
        for j in range(3):
            age=(t+j*3+i)%7
            m.ember('Cinder',(-21-j*8,i*31),(-8.6+j,i*(.7+1.4*j)),age,7,3.28,.09,.065,'brine',.74)
    m.light((14,0),22,1.45,'sunlit',.27)
def brume(m,t):
    # A short shear perpendicular to the launch, never another projectile.
    for i in (-1,1):
        a=fade(t,1,8)
        width=(1-exp(-.49*(t+1)))*34+7
        material(m,(1,6*i),i*1.27,width,17*a,1,'brine',.71*a,.83,bend=.31*i,liquid=True)
        for j in range(4):
            m.ember('Cinder',(0,4*i),(3.89+j*.31,i*(6.47-j)),t-.5*j,9-j%2,3.23,.063,.13,'sunlit',.83)
    m.light((1,1),24,1.24,'brine',.58*fade(t,1,7))

def keel(m,t):
    k=fade(t,1,13)
    skin(m,(0,1),-.12,53+38*(1-exp(-.4*t)),k*18,
         [.14,.86,1,.72,.84,.45,.4,0],.89*k,wake=.7,bow=-.21,swirl=.37)
    for j in range(5):
        m.ember('Cinder',(0,j-1),(7.92-1.1*j,-.16-1.34*j),t-j%3,12,.61+j*.74,.116,.056,'brine',.93)

def spray(m,t):
    # Projectile's bright nose sits on the actual collision centre.
    w=sin(t*tau/14)
    skin(m,(-35,0),0,43,16,[0,.32,.46,.39,.61,.87,1,.79,.05],
          .97,side=1 if w>0 else -1,swirl=.17,bow=.072*w,lit=1.13,wake=1)
    m.chip('Core',(0,-2),.028*w,13,7,'sunlit',1,1.28)
    m.chip('Core',(3,2),.19,9,3,'brine',1,1.02)
    m.light((1,0),16,1,'azure',.66)
    m.ember('Cinder',(-12,1),(-3.5,.6),t%7,7,2.43,.01,.091,'brine',1)
def fluke(m,t):
    k=fade(t,4,21)
    f=1-exp(-.41*t)
    for i in (-1,1):
        angle=i*(1.89-.21*f)
        length=(55+92*f)*(.89 if i==1 else 1)
        skin(m,(3,i*3),angle,length,(37+22*f)*k,
             [.21,.75,.67,1,.84,.67,.84,.47,.61,.19,.02],
             k,side=-i,swirl=.53,bow=.23*i,seed=i*2,wake=.35)
        skin(m,(-3,i*14),i*(2.19+.08*i),length*.59,(27+9*f)*k,
             [.76,.98,.68,.33,.41,.21,.01],k*.77,side=-i,swirl=.37,bow=.18*i,seed=i,wake=.35)
        for j in range(8):
            age=t-(j%4)
            v=6.17+1.36*j
            col='sunlit' if j%3 else 'brine'
            m.ember('Splinter',(1,7*i),(-1.4-j%5*2.19,v*i),age,16+j%7,7.17-j%4*1.32,.41,.078,col,1,.17*i)
            m.ember('Cinder',(-3,i*11),(-5.4-j%3*2.41,.81*v*i),age-1,19,2.81,.074,.058,'brine',.83)
    m.light((-3,0),34,2.41,'vapour',.66*fade(t,1,12))
    k=fade(t,2,8)
    m.chip('Core',(1,0),pi*.5,56+75*f,17*k,'sunlit',k,1.44)
def rush(m,t):
    f=sin(t*tau/14)
    skin(m,(-76,9),-.16,92,39,[.0,.43,.38,.57,.69,1,.91,.39,0],1,
        speed=.88,bow=-.124+.041*f,wake=.94,swirl=.25)
    skin(m,(-58,12),.01,71,18,[0,.26,.18,.74,1,.68,.09],.72,swirl=.34,seed=3)
    m.chip('Vane',(1,-4),-.38,25,7,'vapour',.97,1.16)
    for j in range(5):
        m.ember('Splinter',(-4,-7),(-5.6-j*.93,-2.81-j%3), (t+3*j)%14,13,
                4.83-j*.45,.39,.043,'brine',.92)

def intake(m,t):
    # Suction, all drips finish between the two jaws.
    f=fade(t,17,24)
    for j in range(8):
        age=t-(j%5)*2
        if age<0:continue
        u=unit(age/(11+j%4))
        alpha=sin(pi*u)
        sign=(-1)**j
        h=(1-u*u)
        length=(68.+17*(j%4))*h
        y=(13+j*4.07)*sign*h
        x=length*.71
        angle=pi+sign*(.19+.05*j)
        m.chip('Vane',(x,y),angle,4+14*alpha,3.26+j%2,'brine',alpha*.94,1.13)
        if j%3==1:material(m,(x+6,y),angle,21*alpha,11*alpha,1,'sunlit',alpha*.83,1,liquid=True)
    q=unit((t+1)/14)*f
    skin(m,(-14,0),0,11+29*q,26*q,[.09,.69,.93,1,.84,.66,.21,.03],q,speed=-1.18,lit=1.32)
    m.light((5,0),36*q,.99,'sunlit',.74*q)
def spout(m,t):
    # The heavy pressure slug curls no trails around the player. Two
    # layers advect inside the core and thin independently at the stern.
    a=sin(t*tau/14)
    skin(m,(-91,0),0,115,37,
         [.0,.16,.32,.29,.47,.52,.86,.81,1,.83,.31,.02],
         1,wake=.86,bow=.053*a,swirl=.26,lit=1.14)
    skin(m,(-51,1),0,67,22,[0,.39,.81,.93,.88,.51,.01],.85,
         seed=7,swirl=.19,bow=-a*.11,lit=1.32)
    for side in (1,-1):
        for j in (0,1,2):
            age=(t+3*j+side)%7
            m.ember('Cinder',(-16,side*11),(-8-j,side*(1.84+j*.59)),
                    age,7,4.16,.04,.039,'brine',.83)
    m.chip('Core',(1,-4),-.11,28,11,'sunlit',.86,1.24)
    m.light((1,0),44,.73,'azure',.38)
def breaker(m,t):
    f=1-exp(-.37*t)
    a=fade(t,4,16)
    for side in (1,-1):
        direction=side*(2.24+.29*side)
        skin(m,(-5,0),direction,(38+46*f)*(1+.13*side),41*a,
            [.33,.92,1,.53,.84,.31,.22,.04],a,bow=.19*side,swirl=.39,seed=side*5)
        for j in range(5):
            v=7.68+2.7*sin(j)
            m.ember('Splinter',(-11,side*j*2),(-v,side*(1.53+j*2.39)),t-j%3,20,
                 7-.68*j,.31,.062,'sunlit',1,-side*.18)
            m.ember('Cinder',(-4,j*1.7),(-v*.83,side*6.8),t-j,16-j%2,
                 3.48,.11,.061,'brine',.87)
    m.chip('Core',(-6,2),pi/2,44+38*f,19*a,'brine',fade(t,1,6),1.24)
    m.light((-8,-2),44,1.13,'vapour',a*.68)
def fountain(m,t):
    # Exactly the same height function as BoreJet.Step. Clip by scaling
    # this axial span in the engine, never by hiding the actual hit.
    q=unit((t+1)/10)
    h=(1-(1-q)**2)*unit((22-t)/8)
    f=fade(t,14,24)
    limit=h*211
    if limit>1:
        u=np.linspace(0,1,34)[:,None]
        v=np.array([[-1,-.9,-.71,-.53,-.27,.03,.36,.61,.77,.94,1]])
        r=u*22-1.49*t+2.51*v
        mist=.54*np.sin(r)+.24*np.cos(2.19*r+1.76*v)+.22*np.sin(3.7*r-.25*t)
        rise=sat((u-.61)*2.53)
        erosion=rise*(.033+.041*np.sin(7*v+t*.91))
        width=np.interp(u,[0,.064,.12,.2,.42,.68,.83,.94,.985,1],
            [1.34,1.23,1.07,.92,.81,.99,1.24,1.15,.79,.24])
        x=limit*u*(1-erosion)
        y=21*(.46+.54*f)*width*v*(1+(.24+.37*rise)*mist)+2.14*u*np.sin(21*u-t+v)
        ice=.54+.22*mist+.16*np.cos(9*v+.5*t)-.12*v+.19*rise
        e=f*sat(5*(1.12-abs(v)))*sat(23*(1.025-u))
        ink=tint('abyss',ice) if m.mode!='bare' else [189,201,216]
        m.layer('Pressure').grid(x,y,u,v,ink,.94*e)
        if m.mode!='bare':
            m.layer('Mineral','Patina').grid(x,y,.083+u*.77,.85+.08*v+.032*mist,
                tint('brine',ice+.11),e*.68)
            caustic=sat((.88-.5*v+.37*mist)*pulse(4.1*(v+.41+.13*mist))+.58*rise+.31*mist)
            m.layer('Undercurrent','Rill',2).grid(x,y,1.18*u-.093*t,.45+.42*v+.11*mist,
                tint('sunlit',.73+.16*mist),e*caustic*.76)
            rim=sat(3*(abs(v)-.58)+rise)
            m.layer('Vane','Temper',2).grid(x,y,.82*u-.16*t,.47+.48*v,
                tint('brine',ice+.18),rim*e*.5)
        m.light((.9*limit,0),34,.97,'sunlit',.54*f)
    for j in range(9):
        age=t-j*.72
        if age<0:continue
        s=unit((j*.72+1)/10)
        origin=(211*(1-(1-s)**2)*.79,(-1)**j*11)
        m.ember('Splinter',origin,(5.6+1.7*cos(j),(-1)**j*(2.08+.8*(j%4))),age,15+j%3,
                 5.1-j%3,.06,.077,'brine',.91,.16)
def vapour(m,t):
    f=1-exp(-.36*t)
    k=fade(t,2,13)
    for i in (-1,1):
        skin(m,(1,i*4),i*.35,24+48*f,21*k,
            [.28,.74,.67,.93,.53,.47,.21,.01],k*.92,bow=.31*i,swirl=.54,side=i,seed=i*3)
        for j in range(4):
            m.ember('Cinder',(9,i*4),(4.31+j*1.84,i*(2*1.36+j)),t-j%3,12,
                4.17-j*.67,.13,.071,'brine',1)
    m.light((9,0),21,1.67,'sunlit',.56*k)

altitude={
 'Thermal':(23,thermal),
 'Swell':(24,swell),
 'Brume':(12,brume,('Mist',1,(-2,-1),(4.7,0),3.52,.12,'ade9ff',2.96,8,4)),
 'Keel':(16,keel),
 'Needlefish':(29,spray),
 'Fluke':(26,fluke,('Spindrift',1,(0,0),(-6.62,0),7.5,.23,'d7f3ff',4.2,18,7)),
 'Undertow':(29,rush),
 'Intake':(25,intake),
 'Spout':(29,spout),
 'Breaker':(23,breaker,('Shards',1,(0,0),(-5.66,1),4.5,.15,'e2fffd',3.42,14,4,True)),
 'Sluice':(25,fountain),
 'Vapour':(17,vapour)
}
