"""Short-range contact, in the hurt player's plane. No emitted hazard.
Local axis is the relative velocity between collision partners or, for
a blunt impact, the normal of the struck armour. Coordinates in pixels."""
from math import sin,cos,exp,pi,atan2
from mineral import material
from artillery import unit,fade

def dent(m,t):
    # The broad side of the armour flattens for two ticks. Both lips
    # shear along it before some of the rim flakes away. Strong asymmetry
    # from the start prevents an extra starburst over the victim.
    k=1-exp(-t*.91)
    a=fade(t,1,5)
    m.shell('Pressure',(-3,-7-k*10),1.26,14+20*k,12*a**.45,
            [.03,.39,.86,1,.51,.26,.0],'iron',a*.95,heat=1.14,bow=-.31,rough=.12)
    m.shell('Core',(-4,0),-.08,11+9*k,8*a,
        [.01,.87,1,.39,.16,0],'gold',fade(t,0,4),heat=1.33,bow=-.28,rough=.15)
    material(m,(-3,-6-5*k),1.34,10+17*k,15*a,0,'gold',a*.91,1.1)
    for i,(delay,y,vx,vy,life,w) in enumerate((
            (0,-1,4.2,-4,8,3.1),(1,-4,2.7,-6.6,9,2.3),
            (1,2,5.6,2.35,9,2.7),(2,-2,2,-3.1,12,3.9),(3,4,1.2,3.7,9,2.6))):
        s=t-delay
        if not 0<=s<life:continue
        d=(1-exp(-s*.16))/.16
        h=.5+vx*d
        w*=1-.41*s/life
        turn=(.21*i-.24)*s
        m.chip('Splinter',(h,y+vy*d),atan2(vy,vx)+turn,w+vx*exp(-s*.14),w,
            'iron' if i==3 else 'amber',fade(s,.39*life,life),1.2-.47*s/life)
    m.light((2,-.8),21,1.22,'gold',.36*a)

def point(m,t):
    # A thin bright edge folds into the blade. Keep the cast in front
    # of the hilt short; the wake itself is the separate Thrust project.
    z=1-exp(-t*.87)
    a=fade(t,.7,5)
    start=-9+z*8
    m.shell('Core',(start,-.4),.023,20+z*22,7.1*a**.69,
        [0,.87,1,.59,.23,.11,.0],'lime',a,heat=1.3,hard=.08,bow=.13,rough=.09)
    # Glint on the near lip, carried through the contact, then it dies
    # away. Two pieces of gold trim fall with different inertia.
    m.chip('Vane',(1+12*z,-1),-.8+z*.12,20-6*z,4*a,'gold',a,1.3)
    for i,(vx,vy,spin,l) in enumerate(((5.3,-3.1,-.31,10),(2.9,2.7,.26,11))):
        m.ember('Splinter',(3,2*i-1),(vx,vy),t-i,l,3.4,.09,.114,'gold',.98,spin)
    if t>=1:
        m.ember('Splinter',(4,0),(8,-1.2),t-1,7,2.4,.04,.057,'lime',.96,.025)
    m.light((3,0),22,.68,'lime',.36*a)

def fang(m,t):
    # The upper jaw presses first, the lower one catches up. Highlights
    # end at the two contact patches. Air escapes only out of the back.
    for i,side in enumerate((-1,1)):
        s=t-i
        if s<0:continue
        a=fade(s,1,6)
        k=1-exp(-s*.88)
        p=(-4+9*k,side*(9-7*k))
        angle=-side*.69
        m.shell('Pressure',p,angle,12+4*k,7*a,[0,.76,1,.33,.11,.0],
                'slate',a,heat=1.23,hard=-.22,bow=-.3*side,rough=.2)
        m.chip('Core',(p[0]+3,p[1]-3*side),angle,12-k*4,3.6*a,'vapour',a,1.28)
        material(m,p,angle,13,9*a,2,'vapour',a,.89)
    for i,(vx,vy,w) in enumerate(((3.17,2.64,2.93),(3.4,-2,2.6),(-1.8,-2.9,2.34))):
        m.ember('Splinter',(2,0),(vx,vy),t-i-1,9+i,w,0,.148,'slate',.88,.21)
    m.light((4,0),20,.98,'slate',.4*fade(t,1,6))

contacts={'Dent':(14,dent),'Point':(13,point),'Fang':(15,fang)}
