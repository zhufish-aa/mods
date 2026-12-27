"""The bell ionises a measured shaft of air. The eel compresses a cone
of water at the mouth, then pushes the whole pressure front forwards.
+X is always the jaw, +Y points into the rock or deck.
"""
from math import exp, sin, cos, pi
import numpy as np
from artillery import fade,unit,tint
from mineral import material

def bolt(m,t,path,w,a,branch=False):
    # The ionized blue channel, negative outer edge and white filament
    # occupy the same unbroken strip. Build each joint in the local normal
    # of that segment: even nearly horizontal branches have a real width.
    if a<.009:return
    path=np.asarray(path,float)
    u=np.linspace(0,1,len(path))[:,None]
    v=np.array([[-1.,-.8,-.55,-.27,0,.28,.53,.76,1.]])
    leading=np.diff(path,axis=0)
    tangent=leading/np.linalg.norm(leading,axis=1,keepdims=True).clip(.001)
    axis=np.vstack((tangent[0],tangent[1:]+tangent[:-1],tangent[-1]))
    axis/=np.linalg.norm(axis,axis=1,keepdims=True).clip(.001)
    nx=-axis[:,1:2];ny=axis[:,0:1]
    x,y=path[:,0:1],path[:,1:2]
    ridge=.87+.17*np.sin(u*38+t*.68)+.1*np.cos(u*107-t*.94)
    taper=(1-u)**.66 if branch else .75+u*.33+.43*u**9
    temper=w*ridge*taper
    # A branch stops conducting from its tip. Fade the last section,
    # keeping enough width that it doesn't turn into a row of pixels.
    if branch:temper=np.maximum(temper,2.55)
    for name,ratio,palette,opacity in (
        ('Underwing',1,'slate',.67),('Pressure',.65,'azure',.91),('Core',.235,'vapour',1)):
        if branch and name=='Underwing':continue
        if branch:ratio=.39 if name=='Core' else .90
        delta=temper*v*ratio
        heat=(.16+.38*ridge+.52*(1-abs(v))) if name!='Core' else 1.21-abs(v)*.21
        if name=='Underwing':heat-=.35
        col=tint(palette,heat) if m.mode!='bare' else [194,213,232]
        alpha=opacity*a*np.clip((1-abs(v))*1.74,0,1)
        if branch:alpha=alpha*np.clip((1-u)*1.7,0,1)**.69*(.66 if name=='Core' else .74)
        m.layer(name).grid(x+nx*delta,y+ny*delta,u,v,col,alpha)
    if m.mode=='full' and not branch:
        delta=temper*v*2.75
        m.layer('Air','Flat',2).grid(x+nx*delta,y+ny*delta,u,v,[72,134,255],
            .28*a*(1-v*v)**3)

def thunder(m,t):
    # Layered stepped discharge. The top of the column opens inside a
    # cold patch of air. The return stroke follows the foothold precisely.
    a=[.93,1,.79,.35,.84,.67,.51,.36,.22,.13,.05][min(10,t)]*fade(t,8,11)
    if a>0:
        # A fresh jitter of a few pixels during the restrike, pinned at the
        # two terminals. Keep adjacent Y values monotonic through turns.
        spine=np.array([(2,-343),(-3,-335),(-3,-326),(9,-310),(5,-296),
            (-6,-281),(-5,-278),(-13,-266),(-11,-262),(3,-250),(4,-245),
            (-2,-228),(9,-208),(6,-204),(9,-197),(-6,-174),(-2,-167),(-5,-162),
            (5,-149),(7,-125),(0,-116),(4,-113),(-6,-96),(-6,-90),(-12,-83),
            (-4,-71),(-5,-64),(8,-50),(3,-42),(6,-35),(-2,-22),(1,-17),(0,0)],float)
        u=np.linspace(0,1,len(spine))
        spine[:,0]+=np.sin(47.2*u+1.41*t)*(2.7+6*np.sin(11*u+t*.38)**2)*np.sin(pi*u)
        bolt(m,t,spine,6+3*a,a)
        for j,(idx,d,dy) in enumerate(((7,-49,49),(12,58,75),(18,-34,59),(25,39,28))):
            if t>4 and j%2 or t<2 and j==2:continue
            rng=np.random.default_rng(61+41*j+t//4)
            u=np.linspace(0,1,12)
            dev=rng.normal(0,5,len(u));dev[0]=0
            x=spine[idx,0]+d*u+dev
            y=spine[idx,1]+dy*u
            bolt(m,t,np.column_stack((x,y)),3.6,.89*a,True)
            if j==1 and t<4:
                bolt(m,t,[(x[5],y[5]),(x[5]+12,y[5]+5),(x[5]+15,y[5]+17),
                     (x[5]+25,y[5]+24)],2.2,.74*a,True)
    # Light condenses at the head and the floor rather than illuminating
    # 360px of air evenly. The bottom opens on the very first active tick.
    for side in (-1,1):
        m.shell('Cinder',(0,-341),.06 if side>0 else pi-.21,27+17*a,19*a,
            [.83,1,.63,.48,.28,.02],'azure',a,heat=1.12,rough=.26)
        m.shell('Pressure',(0,-4),-pi*.5+side*.66,22+21*a,24*a,
            [.87,1,.78,.33,.42,.018],'azure',a,heat=1.24,rough=.37)
        m.chip('Core',(20*side,-5),-.09*side,51*a,7*a,'vapour',a,1.43)
    material(m,(1,-5),-1.51,60,39*a,2,'vapour',.82*a,1.4)
    m.light((0,-339),72,.59,'azure',a*.75)
    m.light((0,-8),78,.72,'azure',a*.84)
    m.chip('Vane',(0,-19),-1.54,49*a,8*a,'vapour',a,1.43)
    for j in range(8):
        side=(-1)**j
        m.ember('Splinter',(side*4,-6),(side*(1.5+j*.77),-9+1.1*j),t-(4 if j>3 else 0),10+j,2.69,.44,.136,'vapour',.95)

def ram(m,t):
    # The front of a pursuing eel parts the water at its skull. Two short
    # fans travel down the flanks at different rates, never meet behind it.
    lift=min(1,.37+t*.44)*fade(t,11,22)
    x=64
    for j,s in enumerate((1,-1)):
        length=(36+71*unit((t+.6)/5)-j*24)*lift
        m.shell('Underwing',(x,s*4),pi-.26*s,length,(17-2*j)*lift,
            [.21,.75,.92,.56,.62,.38,.18,.03],'slate',.74*lift,
            rough=.26,bow=-.96*s,heat=.96,tilt=.15*s,hard=.11*s,dense=True)
        material(m,(x-9,s*14),pi-.21*s,length*.82,14*lift,3,'azure',.73*lift,.79,
            phase=j*1.86,bend=-s*.97,liquid=True)
        m.chip('Core',(x-5,s*11),-s*.91,23*lift,4.5*lift,'vapour',lift*.9,1.23)
        for k in range(3):
            m.ember('Splinter',(x-12,s*17),(-12-2*k,s*3.7),t-(k*5+j*3),7,
                    4.5,.04,.02,'slate',.9,.22*s)
    m.light((x-1,0),27,1.35,'vapour',lift*.38)

def vent(m,t):
    shove=1-exp(-.62*t)
    a=fade(t,2,10)
    m.shell('Pressure',(0,1),0,21+43*shove,22*a**.67,
        [.53,.76,1,.82,.43,.28,0],'slate',a,rough=.26,hard=-.1,bow=.19)
    material(m,(1,0),0,31+28*shove,21*a,3,'azure',a,1.73,liquid=True)
    m.chip('Core',(14,0),0,49*a,6*a,'vapour',a,1.42)
    for j in range(5):
        s=(-1)**j
        m.ember('Splinter',(7,s*3),(3+j*.7,s*(1+j*.32)),t-j%3,7+j,
                3.6-j*.26,.045,.089,'vapour',.86,.15)
    m.light((3,0),28,1.25,'azure',.45*a)

def spindrift(m,t):
    # Fast head, slower internal flow. A tear in the tail travels back
    # through the water every few ticks, then a new pocket forms inside.
    a=unit(.46+t*.21)
    phase=t*.91
    length=(75+9*sin(phase*.5)+6*cos(phase*1.17))*a
    m.shell('Underwing',(10,0),pi,length,24*a,
        [.02,.84,1,.82,.59,.51,.34,.29,.22,.06,.0],
        'slate',.91*a,rough=.26,hard=.081,heat=.84,tilt=.03*sin(phase*.77),dense=True)
    material(m,(7,0),pi,length*.94,22*a,3,'azure',a,1.52,liquid=True)
    m.shell('Vane',(8,1),pi,length*.77,9*a,
        [.14,1,.73,.83,.44,.5,.04],'vapour',.96*a,rough=.28,
        tilt=.13*sin(phase),bow=.12*cos(phase),heat=1.15)
    m.chip('Core',(-.5,-1),.02,24*a,10,'vapour',1,1.29)
    m.light((0,0),29,.89,'azure',.44*a)
    for j in range(2):
        k=(t+j*4)%8
        m.ember('Splinter',(-8,(-1)**j*5),(-7,(-1)**j*1.5),k,8,3.4,.01,.095,'vapour',.85,.14)

currents={'Thunder':(20,thunder),'Ram':(22,ram),'Vent':(14,vent),'Spindrift':(45,spindrift)}
