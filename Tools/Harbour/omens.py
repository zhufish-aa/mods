"""Warnings are part of the moving material. Their units and pivot match
the hazard. No screen-space guide lines, rings or fabricated aim point.
"""
import numpy as np
from math import sin,cos,pi,exp
from artillery import unit,fade,tint

def incision(m,t):
    # The open trough closes behind the departing blade. Specular light
    # travels towards the return cut. Dark borders against both day and fog.
    u=np.linspace(0,1,53)[:,None]
    v=np.array([[-1.,-.72,-.51,-.12,.04,.29,.55,.82,1.]])
    speed=t/33
    x=320*u
    flow=np.sin(x*.089-.78*t+v*3)+.47*np.sin(x*.26-.53*t+v*1.23)
    bevel=1-abs(v)
    end=np.minimum(1.,(1-abs(2*u-1))*6)**.47
    shimmer=np.exp(-((u-(1.19*speed-.09))/.19)**2)
    shrink=1+2.9*exp(-t*.19)+1.34*speed**2
    w=(1.82+.44*flow)*shrink
    y=v*(w+1.1)*end+.22*flow
    shade=.09+.44*bevel+.34*speed**2*bevel+.12*flow+.28*shimmer
    hue=tint('fire',shade) if m.mode!='bare' else [141,179,181]
    a=.77*end*np.clip(.54+bevel*.81+.21*flow,0,1)
    m.layer('Pressure','Temper').grid(x,y,u*2.7-.07*t,v,hue,a)
    u2=u**.94
    band=.8+shimmer*.63+.67*speed**2
    m.layer('Core').grid(x,band*v*end,u2,v,[198,255,229],
        np.clip(.16+shimmer*.69+.53*speed**2+flow*.13,0,.89)*end*bevel)
    # Little facets fall out of the groove. They are short and local:
    # even slow playback should not reveal any background thread work.
    for i,x0 in enumerate((283,224,151,78,28)):
        q=t-i*4
        if not 0<=q<10:continue
        m.chip('Vane',(x0+q*1.5,(-1)**i*(3+q*1.27)),.15*(q-3)*(-1)**i,
               (10-i)*fade(q,3,10),2.2,'lime',fade(q,1,10)*.84)
    m.light((speed*320,0),27,.42,'lime',.31*speed)

def leader(m,t):
    # Two ionisation fronts before the bell discharges. A controllable
    # lower footprint, rising beads and a descending stepped leader. Keep
    # the middle dark to leave the actor readable through a double toll.
    k=t/36
    spark=.16+.52*k*k
    for side in (-1,1):
        x=side*(14-7*k)
        m.shell('Underwing',(x,-1),-pi/2-.045*side,13+24*k,6+2*k,
                [.73,1,.68,.3,.1,.0],'azure',.55+.29*k,rough=.38,hard=.08*side)
        m.chip('Cinder',(side*7,-3),-.22*side,20,5,'vapour',.68+.32*k,1.13)
    # Ground contact at full contrast inside the 20px damaging core.
    m.light((0,-4),25+17*k,.61,'azure',.49+.27*k)
    m.shell('Pressure',(1,-358),pi/2,38+93*k*k,16+9*k,
        [0,.72,.93,.66,.35,.22,0],'slate',.65+.31*k,rough=.39,hard=.13,heat=.85,dense=True)
    for i in range(12):
        age=(t+5*i)%19
        x=(1-k*.7)*8*sin(i*2.61+age*.068)
        y=-((i*30+age*1.66+age*k*3.2)%350)-6
        m.chip('Splinter',(x,y),1.6+.03*sin(i),6+7*k,.92+1.57*k,
               'vapour',(.42+.57*k)*fade(age,13,20)*unit((age+1)*.42),1.34)
    m.light((0,-335),52,1.4,'azure',spark)
    # Air is charged over the whole path. The edge is broken and narrowing.
    u=np.linspace(0,1,43)[:,None]
    v=np.linspace(-1,1,7)[None,:]
    front=unit((t-21)/14)
    wave=np.sin(u*39-t*.42)+.43*np.sin(u*71-t*1.04+v*2)
    x=(1.7+wave)*(1-k)+v*(9+6*wave)*(1.19-.51*k)
    edge=np.minimum(1,5.1*np.minimum(u,1-u))
    opacity=np.clip((.36+k*.42+.24*wave)*(1-abs(v))*(.48+.39*front),0,1)*edge
    m.layer('Pressure','Temper').grid(x,-360*u,u*2-t*.047,v,
        tint('azure',.18+.63*(1-abs(v))+.16*wave),opacity)
    if t>=23:
        # A single feeder from above. Deliberately stop short of the deck
        # during the safe frames so the real strike has a clear onset.
        p=np.linspace(0,1,17)[:,None]
        y=-350+p*front*246
        x=4*np.sin(p*24+t*.41)+2*np.sin(p*49)
        width=(.46+.95*front)*v
        m.layer('Vane').grid(x+width,y,p,v,[170,234,255],
            (1-abs(v))*front*.86)

omens={'Leader':(36,leader),'Incision':(33,incision)}
