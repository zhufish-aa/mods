"""Kinetic beats for the watch and the four vault keepers. The collision effects
have +X pointing away from the surface. Dashes use +X along the attack vector.
Local positions in game pixels. No run-time image sequence or bitmap quads.
"""
from math import exp, cos, sin, pi
import numpy as np
from artillery import fade, unit, tint


def shatter(m,t):
    # Hard mineral fracture. The facet number comes from a pre-existing
    # fracture line crossing the arriving piece, not a scatter emitter.
    q=fade(t,0,4)
    m.chip('Core',(1,0),-.27,17,12*q,'vapour',q,1.11)
    for i,(dy,depth,velocity,side,turn,life) in enumerate((
        (0,10,4.8,-2.1,-.43,11), (-2,8,2.1,-4.6,.29,15), (2,6,3.1,3.5,.25,12),
        (4,4,1.1,5.7,-.38,8), (-4,3,.72,-3,-.17,10))):
        s=t-(i>1)-(i>3)
        if s<0:continue
        age=1-exp(-s*.25)
        half=(1-s/life)*depth
        x=1+age*velocity*4.3-.11*s*s
        y=dy+age*side*4.55
        # Separate faces turn edge-on and catch daylight on the far side.
        roll=turn*s
        a=fade(s,life*.57,life)
        m.chip('Splinter',(x,y),-.29+i*1.12+roll,depth*.51+half*.8,
               (1.2+half*.84)*(.19+.81*abs(cos(roll))), 'slate',a,
               .5+.73*max(0,cos(roll+i*.57)))
        if i<2:
            m.ember('Cinder',(x,y),(velocity*.7,side*.73),s-2,8,2.1,.09,.1,'vapour',.93)
    m.light((1,-1),30,.8,'vapour',q*.41)


def tiller(m,t):
    # Heavy contact. A short, flat compression region is forced along the
    # actual floor. Grit from the lip follows separate ballistic arcs.
    a=fade(t,1,6)
    arm=6+27*(1-exp(-t*.92))
    m.shell('Core',(1,-arm*.88),pi*.5,arm*1.9,7*a**.45,
            [0,.43,.65,1,.48,.2,0],'amber',a,rough=.26,hard=.07,heat=1.06,bow=-.25)
    for i,(offset,speed,w,life,y) in enumerate((
            (-6,-4.6,19,13,1.6),(8,4.1,23,16,2.9),(3,1.6,14,9,3.4),(-4,-2,13,11,3.2))):
        s=t-(i>1)*2
        if s<0:continue
        r=(1-exp(-s*.24))
        edge=offset+r*speed*5.4
        side=1 if speed>0 else -1
        h=fade(s,life*.31,life)
        length=w*(.7+r*.66)
        height=w*(.39+.44*r)
        m.shell('Condensate',(2+y*r*4,edge-side*length*.56),side*1.46,
            length,height,[0,.64,1,.79,.92,.46,0],'rust',h*.87,heat=.78,bow=-side*.66,
            rough=.33,hard=.13,seed=i*13,tilt=side*.74,dark=.18*r,dense=True)
    for i,(x,y,v,side,life,w) in enumerate(((2,-7,4,-4.1,13,5),(1,12,3.4,5.1,15,4.5),
           (1,-11,1.8,-6.3,10,3.4),(4,18,2.8,6,12,2),(0,2,5,-1.1,17,2.9),(2,-7,3.9,-4.5,8,2.1))):
        s=t-i%3
        if not 0<=s<life:continue
        d=(1-exp(-s*.077))/.077
        h=x+v*d-.15*s*s
        m.chip('Splinter',(h,y+side*d),i*2.2+(.21-.09*i)*s,1.6*w,w,
            'gold' if i>=3 else 'iron',fade(s,life-5,life)*unit(h/2),1.19-s*.056)
    m.light((3,1),31,1.39,'amber',a*.36)


def snuff(m,t):
    # Emerald fire collapses *in* at the seam. The incandescent seed dies
    # before the heavier green smoke, then the remaining edges flake off.
    a=fade(t,0,5)
    pressure=1-exp(-t*1.14)
    m.chip('Core',(1,0),0,13+12*pressure,9*a,'lime',a,1.25)
    f=unit(t/11)
    length=7+pressure*24
    # One compact plume which burns through from the inside, not three
    # radial jets. After the seam dies, individual flakes lose heat.
    m.shell('Pressure',(f*length*.8,-.7),-.13,length*fade(t,1,11),
            (6+14*pressure)*fade(t,3,13),[.51,.82,1,.73,.86,.49,.13],
            'fire',fade(f,.21,1),bow=.24,tilt=-.06,heat=1.24-.3*f,
            hard=.03,rough=.47,run=.16,dense=True)
    for i,(delay,x,y,w) in enumerate(((2,8,-5,4.6),(3,6,4,3.3),(5,17,-6,2.9))):
        m.ember('Splinter',(x,y),(3.5-i*.51,y*.21),t-delay,9+i,w,.04,.16,'lime',.88,.31)
    m.light((2,0),28,1.21,'fire',fade(t,1,8)*.39)


def thrust(m,t):
    # Locked to the attacking captain's centre, behind the moving point.
    # A tight impulse at release, a fast tangential shear, then a subdivided
    # seam retracting toward the guard. No persistent damage volume.
    run=1-exp(-t*.87)
    a=fade(t,5,12)
    span=(28+65*run)*a
    m.shell('Underwing',(-4-span,0),.02,span,21*a,
            [.0,.17,.39,.66,.71,1,.73,.27,.03],'fire',a*.77,rough=.28,
            heat=.88,hard=.11,bow=.16,tilt=.05,seed=12,dense=True)
    m.shell('Pressure',(-11-span*.72,3),0,span*.75,5*a,
            [.0,.35,.77,1,.63,.34,.02],'lime',a*.72,rough=.33,
            heat=1.02,hard=.03,bow=.07,tilt=-.31,seed=1)
    # Keep the silhouette and head unobstructed. The cutlass flash lives
    # only around the steel and fades faster than the supporting wake.
    core=fade(t,1,6)
    m.chip('Core',(24,0),-.08,36+20*run,5*core,'gold',core,1.23)
    m.chip('Splinter',(37,0),-.94,15*core,3*core,'lime',core,1.35)
    m.light((27,0),26,.88,'lime',core*.42)


def breakaway(m,t):
    # Release bubbles from the gill and the trailing flank. The thin
    # interface catches light at grazing incidence, with a quiet centre.
    kick=1-exp(-t*.78)
    m.shell('Condensate',(-57-18*kick,1),-.04,34+kick*20,19+kick*14,
            [.03,.52,.85,.87,1,.73,.39,.12],'slate',fade(t,0,6)*.27,
            heat=.99,rough=.46,hard=.1,tilt=.08,seed=5)
    for i,(start,x,y,dx,dy,radius,life) in enumerate((
        (0,-36,6,-5.1,1.1,4.8,12),(2,-42,-8,-5.2,-1.34,3.3,14),
        (1,-51,-3,-4.1,-.3,3.8,15),(3,-49,6,-5.35,.47,2.1,13),
        (4,-55,-2,-6.2,-.89,2.3,9),(0,-22,6,-4.9,.46,3,9),
        (1,-17,-9,-3.65,-1.42,2.7,9),(2,-30,-4,-5.1,-.74,2.1,12))):
        age=t-start
        if not 0<=age<life:continue
        distance=(1-exp(-age*.19))/.19
        x0=x+dx*distance
        y0=y+dy*distance+.11*dy*age+.62*sin(age*.73+i)
        growth=.54+.58*unit(age*.55)
        rx=radius*growth*(1.11+.17*cos(age*1.21+i))
        ry=radius*growth*(.95-.14*cos(age*1.21+i))
        a=fade(age,life-5,life)
        u=np.array([[.01],[.53],[.83],[1.]])
        theta=np.linspace(-pi,pi,11)[None,:]
        x1=rx*u*np.cos(theta)
        y1=ry*u*np.sin(theta)
        reflection=np.maximum(0,np.cos(theta+1.15+sin(age*.42)*.21))**5
        rim=np.array([[.08],[.2],[.66],[.16]])
        shine=.28+u*.33+reflection*.48
        col=tint('vapour',shine) if m.mode!='bare' else [208,223,239]
        m.layer('Splinter').grid(x0+x1,y0+y1,u,theta,col,a*(rim+reflection*.42))
        if radius>2.8:
            m.chip('Cinder',(x0+rx*.28,y0-ry*.48),.37,rx*.99,ry*.56,'vapour',a*.94,1.24)


def lock(m,t):
    # The reflected glint is confined to the lid, even when looting a pile
    # of nearby crates. Broken fasteners stay close and cool very quickly.
    s=unit(t/7)
    hot=fade(t,2,10)
    m.chip('Core',(0,-1),0,(15+21*s)*hot,4.3*hot,'gold',hot,1.2)
    m.shell('Pressure',(-15,-1),0,30,(6+5*s)*hot,
        [0,.39,.72,1,.76,.33,.0],'gold',hot*.86,heat=1.18,rough=.31,
        bow=-.34,hard=.06)
    for i,(delay,x,dx,dy,life,size) in enumerate(((0,0,-.3,-3.3,19,4.1),(1,6,.97,-3.1,15,3.2),
                (4,-3,-1.53,-2.3,12,2.7),(4,3,2,-1.7,9,2.2))):
        f=t-delay
        if not 0<=f<life:continue
        a=fade(f,life-6,life)
        x0=x+dx*(1-exp(-f*.12))/.12
        y0=-2+dy*f+.112*f*f
        w=abs(cos(i+f*.51))*.72+.28
        m.chip('Splinter',(x0,y0),-1.23-.048*f,size*1.45,size*w,'gold',a,.84+.47*w)
    m.light((0,-3),31,.72,'gold',.4*fade(t,2,14))


enemies={
    'Shatter':(16,shatter),'Tiller':(18,tiller),'Snuff':(17,snuff),
    'Thrust':(13,thrust),'Breakaway':(17,breakaway),'Catch':(20,lock)
}
