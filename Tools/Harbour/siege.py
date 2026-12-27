"""Breech, charge and airburst. The falling bomb lands before the fuse
starts. Combustion propagates through the seam; airborne fragments outrun
it. Particle origins are in world pixels, +X along the bore.
"""
from math import cos,sin,atan2,pi,exp
import numpy as np
from artillery import tint,unit,fade
from mineral import material
from powder import plume

def breech(m,t):
    # Compressed air gathering at the mouth of a single heavy tube.
    k=unit((t+.5)/23)
    m.shell('Pressure',(-9,0),0,12+7*k,10+7*k,[.35,.89,1,.65,.24,0],
        'heat',k*.89,heat=.43+k*.89,rough=.06,hard=.02)
    m.light((3,0),10+29*k*k,.88,'amber',k*.78)
    for i,(x,y,t0) in enumerate(((25,-14,1),(31,4,5),(14,17,11),(26,-8,13))):
        age=t-t0
        if not 0<age<9:continue
        f=1-(age/9)**1.81
        m.chip('Vane',(x*f,y*f),atan2(-y,-x),4+age*.88,2.6,'gold',1-f**2.2,1.2)
    m.chip('Core',(1,0),0,12+39*k**4,3.9*k,'gold',k,1.32)
    m.chip('Core',(1,0),1.4,24*k*k,4*k,'gold',k*k,1.4)

def longnine(m,t):
    # Stout pressure plug, then a long, faster inner flame. The pressure
    # wave vents through the muzzle brake perpendicular to the bore.
    a=fade(t,3,11)
    run=1-exp(-.72*t)
    length=51+81*run+1.83*t
    base=max(0,t-3)*3
    m.shell('Pressure',(base,0),0,length,52*a**.56,
        [.19,.78,1,.91,.72,.82,.38,.43,.11,.017],'heat',a*.98,
        rough=.29,hard=.064,bow=.06,dense=True,heat=.91)
    material(m,(base+1,0),0,length*.93,45*a,3,'amber',.97*a,1.55,bend=-.18)
    m.shell('Cinder',(base,0),0,length*.84,30*a**.8,
        [.31,.71,1,.72,.42,.41,.23,.06,0],'amber',a,heat=1.22,rough=.32,dense=True)
    m.shell('Core',(base,0),0,length*.72,16*a,
        [.86,1,.63,.38,.21,.15,.0],'gold',fade(t,1,7),hard=.04,heat=1.83,rough=.12)
    for j,s in enumerate((-1,1)):
        v=fade(t,1+j,7+j)
        m.shell('Cinder',(-4,s*4),s*1.48,21+22*run,(13-j*4)*v,
            [.62,1,.4,.22,.07],'amber',v,rough=.44,heat=1.13)
        m.ember('Splinter',(28,3*s),(12.1,s*(3.1+j)),t-j-2,10,3.1,.06,.097,'gold',.94)
        m.ember('Splinter',(31,4*s),(14.4,s*.96),t-j-4,11,3.3,.18,.115,'heat',.93)
        age=t-2-j
        if age>=0:
            expand=1-exp(-age*.135)
            plume(m,age,(1+age*1.28,s*(9+22*expand)),46+46*expand,18+29*expand,
                .87*fade(age,6,22),fade(age,1,9),.29+3.4*j)
    m.light((25,0),87,.92,'amber',.64*fade(t,1,8))
    m.light((42,0),101,.29,'gold',.37*fade(t,1,7))

def case(m,t):
    # The brass casing remains visible at x=0. Its trailing high pressure
    # seal heats up just before the timed rupture (simulation tick 13).
    k=unit(t/12)
    L=18+62*unit((t+.41)/5)
    m.shell('Pressure',(-6,0),pi,L,22,
        [.79,1,.57,.68,.3,.21,.04],'heat',.94,rough=.33,heat=.74+.51*k,dense=True)
    material(m,(-9,0),pi,.83*L,19,1,'heat',.81,1.35)
    m.chip('Core',(-19,-1),0,28,7,'gold',.87,1.33)
    for s in (-1,1):
        m.shell('Cinder',(-4,8*s),-s*.37,14,3.1,[.08,.93,1,.51,0],'gold',k,heat=1.36)
    m.light((1,0),22+k**2*13,.91,'amber',.27+.36*k)

def shrapnel(m,t):
    # Outgoing rays share the five actual pellet directions. Do not draw
    # decorative streaks across the open spaces between their lanes.
    a=fade(t,1,7)
    r=1-exp(-.68*t)
    plume(m,t,(-14+1.4*t,0),34+48*r,24+46*r,.87*fade(t,4,16),fade(t,1,6),2.4)
    m.shell('Pressure',(-12,0),0,27+34*r,29+27*r,[.04,.72,1,.89,.29,0],
        'heat',a,heat=.98,hard=.19,rough=.34)
    for j in range(-2,3):
        theta=j*.245
        vel=12.7-abs(j)*1.6
        length=(t+.85)*vel
        m.shell('Cinder',(1.43*t,0),theta,length,8.9*a,
            [.81,1,.65,.74,.22,.01],'amber',a*.98,rough=.17,heat=1.26)
        m.chip('Core',(.74*length*cos(theta),.74*length*sin(theta)),theta,
            length*.63,4.3*a,'gold',a,1.49)
    for j in range(6):
        s=(-1)**j
        m.ember('Splinter',(-1,s*3),(-6.5+1.9*j,s*(3.7+2*sin(j*1.2))),
             t-j%3,13+j,5.5-j*.53,.21,.104,'iron',.98,s*.28)
    m.light((8,0),65,.96,'amber',.76*a)
    m.light((9,1),21,2.66,'gold',.43*fade(t,0,5))

def fuse(m,t):
    # The hot seam of a landed charge, handled in the upward-facing frame.
    k=(t+1)/16
    m.chip('Underwing',(1,0),pi/2,22,9.8,'iron',1,.76)
    m.shell('Pressure',(0.3,0),pi*.05,9+5*k,12,[.88,1,.83,.41,.05],
            'amber',.6+.4*k,rough=.23,heat=1.24)
    m.chip('Core',(5,0),pi/2,29*k*k,3.4,'gold',k,1.31)
    for j in range(4):
        m.ember('Splinter',(4,1),(2+j*.59,(-1)**j*2.64),t-j*3,6+j//2,2.5,-.015,.101,'amber',.89)
    m.light((2,0),24,.92,'heat',k*.7)

def keg(m,t):
    # Confined blast. Hot feet fan against the planks. As they cool the
    # buoyant soot overtakes them and tears away in two uneven lobes.
    a=fade(t,4,13)
    lift=1-exp(-t*.7)
    for j,s in enumerate((-1,1)):
        q=t-j*2
        if q>=0:
            rise=1-exp(-q*.16)
            plume(m,q,(-28+10*s*rise,-17-30*rise-.58*q),56+22*rise,33+32*rise,
                  fade(q,5,21)*.87,fade(q,3,13),2.14+2.6*j)
        m.shell('Pressure',(6*s,-3),-pi*.5+.41*s,32+31*lift,33*a**.7,
            [.69,1,.91,.5,.72,.27,.01],'heat',a,rough=.45,hard=s*.08,heat=.97,dense=True)
        m.shell('Vane',(0,-3),-.17 if s>0 else pi+.17,25+27*lift,11*fade(t,2,9),
            [.43,1,.7,.3,.15,.0],'amber',a,rough=.26,heat=1.31)
        for i in range(3):
            m.ember('Splinter',(2*s,-6),((1+i*2.18)*s,-9.2+i*2.2),
                t-i-j,13+i,3.1,.52,.066,'iron' if i==1 else 'gold',.95,.23*s)
    m.shell('Cinder',(1,-3),-pi/2,33+41*lift,39*a,
        [.73,.93,1,.76,.46,.31,.1,.0],'amber',a,heat=1.24,rough=.34,seed=2,dense=True)
    material(m,(-1,-4),-1.52,68,48*a,1,'heat',a*.84,1.38)
    m.chip('Core',(1,-18),-1.49,41*a,24*a,'gold',fade(t,1,7),1.53)
    m.light((0,-22),65,1.07,'amber',.78*fade(t,0,7))

def tracer(m,t):
    # A hot skirt hugging the aft hemisphere, swept away by airspeed.
    # The iron stays readable. Pellets and the heavier battery use the
    # same material at the scale of the projectile that emitted them.
    k=fade(t,36,43)
    L=41+4.1*sin(t*1.27)+2.6*sin(t*.73)
    m.shell('Pressure',(-5,0),pi,L,10.5,[.83,1,.76,.51,.3,.1,0],
            'heat',.85*k,heat=1.02,bow=.042*sin(t),rough=.31,hard=.05)
    m.shell('Cinder',(-5,0),pi,L*.77,6,[.89,1,.71,.28,.07,0],
            'amber',k,heat=1.29,rough=.23)
    m.chip('Core',(-8,0),pi,13+1.7*cos(t*.63),4.5,'gold',.89*k,1.45)
    m.light((-7,0),18,.7,'amber',k*.38)
    for j in (-1,1):
        age=(t+2*j+2)%7
        if age<=t:
            m.ember('Splinter',(-6,3*j),(-6.1,.62*j),age,7,1.8,.024,
                    .019,'gold',.71*k,-.02*j)

guns={'Tracer':(43,tracer),'Breech':(23,breech),'LongNine':(26,longnine),'Case':(13,case),
      'Shrapnel':(18,shrapnel),'Fuse':(16,fuse),'PowderKeg':(24,keg)}
