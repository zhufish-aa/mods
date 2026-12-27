"""Watch and vault attacks. Each clip is in the local frame of an actual
joint, pressure source or scraping surface. Keep the collision silhouette
legible. Patina is local material only, never the moving profile.
"""
import numpy as np
from math import sin, cos, pi, exp, atan2
from artillery import unit, fade

from mineral import material
from powder import spall,wadding
from undertow import chalk,clapper,bay,reef

def nipper(m,t):
    # Follows the two bevels of the open pincer down to their locking stop.
    # Exact cutover to the closed sprite is on the sixth strike tick.
    q=unit(t/5)**2
    a=fade(t,4,6)
    for i,side in enumerate((-1,1)):
        # Width and pitch are read in the lowered, open frame. The lower
        # tine ends almost level with the hinge, well above the feet.
        root=(28+4*q,-4+side*2)
        end=(59-2*i-q*2,-6+side*(11.1-.9*q))
        d=np.array(end)-root
        length=np.linalg.norm(d)
        angle=atan2(d[1],d[0])
        m.shell('Pressure',root,angle,length,5.8+q*2,[.0,.72,1,.78,.54,.0],
                'heat',a*.82,rough=.105,bow=side*1.13,seed=i*5,hard=.03,heat=1.18)
        u=.22+.69*q
        lit=np.array(root)+d*u+np.array((0,side*4*u*(1-u)*3.6))
        m.chip('Splinter',lit,angle+side*(.33-.6*q),8+7*q,2.6,'gold',a,1.28)
    k=t-6
    if k<0:return
    m.chip('Core',(43,10),.32,24,7*fade(k,0,3),'gold',fade(k,0,4),1.23)
    for i,(angle,s,l) in enumerate(((-.65,4.7,8),(.36,6.8,6),(.78,2.7,8),(-1.23,2.8,6))):
        m.ember('Cinder',(46,11),(s*cos(angle),s*sin(angle)),k-i%2,l,2.65,.16,.13,'amber',.92,.084)
    m.light((46,10),26,.72,'heat',.48*fade(k,1,5))

def nacre(m,t):
    # Wet facets compact into the whelk's mouth, with the coldest reflected
    # region travelling from the throat towards the opening before the spit.
    p=(t/15)**1.48
    a=unit(t/5)*fade(t,14,16)
    m.shell('Pressure',(-14+p*7,0),0,14+p*9,10+9*p,
        [.21,.53,.96,.87,.65,.11],'slate',a*.85,rough=.23,heat=.88+p*.25,bow=-.13)
    material(m,(-13+p*6,0),0,14+9*p,15+5*p,0,'vapour',a,.54)
    for i,(x,y,th,w) in enumerate(((21,-6,-.23,4),(18,6,.41,3),(8,-10,-.89,3.2))):
        k=unit((t-2*i)/10)
        m.chip('Splinter',(x*(1-k**2),y*(1-k)),th+.4*k,3+w*k,w*k,'vapour',a*fade(k,.69,.99),.84+.26*k)
    m.chip('Core',(p*4,-1),0,13*p,7*p,'vapour',a*p,1.33)
    m.light((1,0),28,1,'azure',.57*p)

def sounding(m,t):
    # Cool air vents through the old bell's hammered metal throat. Foreshorten
    # the compressed plug while the second discharge follows along the bore.
    p=1-exp(-t*.78)
    a=fade(t,1,7)
    m.shell('Pressure',(t*1.89,0),-.015,11+24*p,16*a,[.63,1,.82,.71,.26,.0],
        'azure',a,heat=1.1,rough=.14)
    material(m,(t*1.7,0),-.015,10+21*p,18*a,2,'vapour',a*.87,.93)
    for i in range(2):
        z=t-3*i
        if z<0:continue
        r=1-exp(-z*.44)
        w=7+17*r
        h=fade(z,0,8)
        m.shell('Vane',(4+r*13,-w*.5),pi*.5,w,6.3*h,
            [.0,.36,.85,1,.78,.45,.0],'gold' if not i else 'vapour',h*.92,bow=-.61,rough=.09)
    m.light((8,0),29,.8,'azure',.47*a)
    m.ember('Splinter',(6,-3),(5.1,-1.7),t-1,8,2.9,.18,.21,'gold',1)
    m.ember('Splinter',(9,3),(6.4,2.7),t-2,8,2.3,.2,.14,'gold',1)

def gill(m,t):
    # A narrow band transmitted through the gill plates. Read direction by
    # the light travelling up the spine. Tip lives on the physical jaw.
    u=t/17
    p=unit((u-.04)/.9)
    glow=unit(t/4)
    x=35*p-27
    a=glow*fade(t,13,18)
    m.shell('Pressure',(x,0),-.11,39+7*p,14,[0,.48,.77,1,.49,.27,0],
        'slate',a*.69,rough=.14,heat=1.15,bow=.07)
    material(m,(x,0),-.11,40,21,2,'vapour',a,1.13,liquid=True)
    m.chip('Core',(30+28*p,-3),-.065,9+7*p,4.5,'gold',p*fade(t,16,18),1.23)
    m.light((24+28*p,-4),24,.93,'slate',.47*p)

def skid(m,t):
    # Iron against wood: trailing shavings are emitted from the contact
    # patch, not from the mast or from the player.
    a=fade(t,2,8)
    m.shell('Core',(-16,0),0,25,4.2,[.1,.5,.77,1,.2,0],'amber',a,heat=1.15,bow=-.22)
    material(m,(-14,-1),pi+.18,31,11,1,'rust',a*.76,.64)
    for i,(delay,vx,vy,size) in enumerate(((0,-6,-1.5,3),(1,-5,-3.4,4),(3,-7,-2.5,2),
                                          (4,-4,-1.8,5),(5,-8,-1.1,2))):
        m.ember('Splinter',(-3+delay*1.8,-2),(vx,vy),t-delay,8+i,size,.265,.091,
                'iron' if i%2 else 'gold',.98,-.1*i)
    m.light((-8,0),27,.53,'amber',.31*a)

def hurl(m,t):
    # The salvager lobs a cold, solid weight. Splinters give way behind it
    # while the casting mechanism shudders back into its frame.
    t1=max(0,t-1)
    a=fade(t,2,10)
    s=(1-exp(-t1*.45))
    m.chip('Core',(2,0),-.1,18,9,'gold',fade(t,0,4),1.25)
    m.shell('Condensate',(1+3*s,0),-.12,15+19*s,19*a**.56,
        [.34,.89,1,.82,.17,0],'rust',a*.67,heat=.61,rough=.33)
    material(m,(3+6*s,-2),-.12,12+23*s,24,1,'iron',a,.79,bend=.26)
    for i,(x,y,vx,vy,w) in enumerate(((1,6,2.4,3,4),(1,-6,3.8,-2,3.6),
                                   (6,3,4.5,1,3),(2,6,-.4,2.4,2.4))):
        m.ember('Splinter',(x,y),(vx,vy),t-i,9+i,w,.17,.138,'amber' if i%2 else 'iron',.96,.4*i)
    m.light((2,0),24,1,'gold',.48*fade(t,1,5))

def broadside(m,t):
    # Big bore. The heavy plug leaves first. Unburned powder, wadding and
    # the darker recoil smoke decelerate at completely different rates.
    a=fade(t,1,7)
    p=1-exp(-t*.88)
    x=1.8*max(t-2,0)-2
    length=22+42*p-x*.53
    m.shell('Pressure',(x,.2),-.015,length,28*a**.53,
            [.36,.61,.89,.97,1,.77,.36,0],'heat',a,rough=.32,hard=-.07,heat=1.1,dense=True)
    material(m,(x+2,1),0,length*.91,25,3,'amber',a,.71,bend=-.13)
    m.shell('Core',(x,0),.014,length*.82,15*a,[.55,.82,1,.43,.18,0],'gold',
        fade(t,1,5),rough=.17,run=.32,heat=1.3)
    wadding(m,t)
    # Secondary burn in the narrow bore survives the breech recoil for
    # three ticks, so the surge cannot detach from its source prematurely.
    if t<5:
        m.shell('Core',(-4,.31),.02,20+t*2,10*fade(t,1,5),
              [.39,.77,1,.69,.26,.0],'amber',fade(t,0,5),heat=1.16,rough=.21)
    for i,(s,x,y,z,d) in enumerate(((1,6.8,2.98,13,3),(2,9.7,-2.2,9,2.5),
            (0,7.8,-1.3,11,3.7),(3,5.6,2.1,14,3.2),(4,4.6,-2.5,12,2.3))):
        m.ember('Splinter',(s*5+2,y),(x,y),t-s,z,d,.15,.14,'iron' if i==2 else 'gold',1,.029)
    m.light((9,0),40,.77,'amber',.41*fade(t,1,7))

def pilot(m,t):
    # Only the palm stays hot. A compressed, ragged emerald ember is taken
    # over by the actual flying shot at release. No magic circle.
    f=t/15
    a=unit(t/4)
    w=(6+f*12)*(1+.076*sin(t))
    m.shell('Pressure',(-6,-.6),-.08,w,w,[0,.64,.99,.97,.69,.43,0],
            'fire',a*.89,heat=.82+f*.23,rough=.32,bow=.06,seed=5)
    material(m,(-6,-.8),-.08,w,w,3,'lime',a*.94,1,bend=.19,liquid=True)
    m.chip('Core',(1+f*4,-1),-.07,w*.67,w*.34,'lime',f*.97,1.15)
    m.light((2,0),24,.91,'fire',.49*f)

def revenant(m,t):
    # A small, dense leading coal inside a larger envelope of green gas.
    # The front remains at the hurtbox. The neck and shed material move
    # backwards at different rates and do not mirror each other.
    f=t*.64
    swell=sin(f)+.36*sin(.37*f+1.5)
    a=unit(.64+t*.29)*fade(t,125,130)
    reach=16+(1-exp(-t*.46))*(18+2.4*swell+1.2*cos(.41*f))
    # Cold edge. Full outline only at the leading shoulder. Preserve the
    # notches across the lee side even when highlights are disabled.
    m.shell('Underwing',(7,.0),pi,reach,14+.62*swell,
            [.08,.76,.99,.91,.67,.72,.38,.43,.23,.03],
            'fire',a*.94,bow=.105*sin(f*.49),rough=.29,heat=.82,hard=.008,seed=8,dense=True)
    # Two short-lived rolls of fuel separate from the shoulder, not jets.
    # Their local momentum carries them through the rind as it thins.
    for i,(side,period,phase) in enumerate(((1,9.2,0),(-1,7.3,4))):
        k=((t+phase)%period)/period
        x=1-19*k
        y=(2.08+3.36*k-1.6*k*k)*side
        l=(6+4*sin(pi*k)+1.6*swell)*unit((t+1)/4)
        h=sin(pi*k)**.87
        m.shell('Pressure',(x,y),pi-side*(.18-.29*k),l,5.1*h,
                [.04,.86,.91,.48,.27,0],'lime' if i==0 else 'fire',
                a*h*.82,rough=.27,heat=.86-.19*k,seed=i*9)
    material(m,(5,-.2),pi,reach-2,13.4,3,'lime',a*.92,.89,bend=.17*sin(.73*f),liquid=True)
    # The neck is broad enough to cross the physical projectile on the
    # player shot plane. A small, offset high point reads as motion.
    m.shell('Core',(6.66,-.34),pi,19+2.52*sin(.94*f),9.6+.69*swell,
            [.11,.83,1,.84,.69,.49,.3,.0],'lime',a,rough=.21,heat=1.12,bow=.085)
    m.chip('Vane',(2+.5*swell,-.73+.54*sin(f)),.11*sin(f*.42),10+.76*swell,
           4.5+.66*sin(1.38*f),'lime',a*.87,1.21)
    m.light((1.7,-.27),16,.85,'lime',a*.28)

attacks={'Chalk':(18,chalk),'Clapper':(32,clapper),'Bay':(10,bay),'Reef':(19,reef),
    'Nipper':(15,nipper),'Nacre':(16,nacre),'Sounding':(13,sounding),
    'Gill':(18,gill),'Skid':(17,skid),'Hurl':(16,hurl),'Broadside':(22,broadside),'Spall':(22,spall),
    'Pilot':(16,pilot),'Revenant':(130,revenant)}
