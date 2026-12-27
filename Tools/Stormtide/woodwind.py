"""14 • The Drowned Fugue. A brass instrument and compressed gas under
water. World-space points and timings belong to the arm, not the light.
Local +X always follows the valve or the momentum of a pellet.
"""
from math import sin,cos,pi,exp
import numpy as np
from artillery import ramp,pigments,tint,unit,fade

pigments.update(
    jade=ramp('0b192c 054451 0a9899 5ff7d7 ecffef'),
    garnet=ramp('2a0922 790e34 d92343 ff663d fff2ca'),
    rose=ramp('310b30 881340 f24d55 ffc483 fffdeb'),
    brassrim=ramp('251427 692b26 bf6c32 ffcc77 ffffe7'),
    nickel=ramp('112342 265c76 629991 a2f6df fffff3'))

def saturate(x):return np.clip(x,0,1)
def roll(x):return np.exp(-x*x)
def ink(m,hue,y):
    return [177,198,209] if m.mode=='bare' else tint(hue,y)

def slug(m,t):
    # A fluted, flat-ended flechette with an asymmetric gold shoulder.
    # The spine is deliberately three pixels wide at normal camera scale.
    u=np.array([0,.11,.24,.33,.5,.67,.77,.85,.94,1.])[:,None]
    v=np.array([[-1,-.85,-.53,-.28,0,.43,.76,1.]])
    phi=.45*t+u*5.36
    y=7.2*v*np.interp(u,[0,.19,.36,.68,.84,1],[.15,.46,.84,1,.82,.09])
    x=24*(u-.56)+.85*(1-v*v)*np.sin(3.14*u)
    band=roll((v+.26+.13*np.cos(phi))*4.4)
    rim=roll((u-.34-.095*v)*16)
    a=saturate(4.2*(1.135-abs(v)))*saturate(6.9*u+.23)
    level=.38+.41*u-.16*v+.33*band-.15*rim
    m.layer('Mineral').grid(x,y,u,v,ink(m,'jade',level),a)
    if m.mode!='bare':
        m.layer('Vane','Temper',2).grid(x,y,u-.13+1.5*(t//9),1-v*v,
            tint('brassrim',.47+.57*band),a*saturate(1.4*rim+.51*band))
    m.chip('Core',(2,-1.8),-.063,11,2.4,'nickel',.79,1.31)
    m.shell('Condensate',(-4,0),pi,27+2.7*sin(t*.62),8.8,
        [.82,.94,.61,.21,.0],'jade',.71,heat=.89,hard=.043,rough=.21)
    m.light((2,0),17.4,.82,'jade',.31)

def ruby(m,t):
    # A slower drop has a round nose and a bright caustic THROUGH the
    # red heel. The two velocities read by proportion, even in grey.
    u=np.array([0,.065,.133,.24,.41,.59,.7,.83,.935,1])[:,None]
    v=np.array([[-1,-.88,-.64,-.31,.03,.27,.64,.91,1.]])
    b=.37*t
    y=7.3*v*np.sqrt(np.clip(4*u*(1-u),0,1))
    x=(u-.5)*15.1-.83*v*v*(1-u)
    centre=roll(((u-.57)*4.8)**2+((v+.09)*1.61)**2)
    shine=roll(5*(v+.51+.32*(u-.52)+.09*sin(b)))
    hot=roll((u-.30-.18*v-.06*np.cos(b+2*v))*9)
    level=.27+.24*u+.39*centre+.247*hot+.37*shine-.1*v
    a=saturate(3.9*(1.21-abs(v)))
    m.layer('Mineral').grid(x,y,u,v,ink(m,'garnet',level),a)
    if m.mode!='bare':
        m.layer('Undercurrent','Temper',2).grid(x,y,u+1.5*(t//9),1-v*v,
            tint('rose',.84+.28*shine),a*(.47*shine+.39*centre+.29*hot))
    m.chip('Core',(1,-1),-.14+.15*sin(b),7.8,5.2,'rose',.93,1.46)
    m.shell('Pressure',(-4,0),pi,17.2+sin(b)*2.75,12,[.91,.77,.51,.09,0],
        'garnet',.71,heat=.81,rough=.19)
    m.light((1,0),18,.96,'garnet',.42)

def piston(m,t):
    # The game advances and then vents the two ends independently.
    # Model X [0,520] and Y [-24,24] always map to the real sweep.
    u=np.r_[0,.003,.008,.013,np.linspace(.02,.96,50),.971,.982,.991,.996,1.][:,None]
    v=np.array([[-1,-.95,-.84,-.71,-.42,-.3,-.18,.01,.19,.32,.49,.66,.86,.94,1.]])
    wave=2*pi*(u*3.7-t*.247)
    phase=wave+1.26*v+.38*np.cos(11*u-4*v-.34*t)
    froth=.61*np.sin(phase)+.27*np.sin(phase*2.13+v*3)+.12*np.sin(phase*3.37+v*5.3)
    thrust=roll((1-u)*18)
    gate=saturate(np.minimum(u,1-u)*36)
    edge=(1-.012*froth*gate)*np.interp(u,[0,.037,.11,.72,.91,.97,1],[.23,.96,.93,.94,.92,.91,.79])
    x=520*u+gate*(1.94*v+2.1*froth)-(6+4*froth)*v**2*u**16
    y=24*(v*edge+(.051+.037*v)*gate*froth*(1-v*v))
    line=roll(7.3*(v+.35+.066*froth))
    shock=roll((u-.894-.028*v)*15)
    centre=roll((v-.011-.065*froth)*2.27)
    light=.276+.46*centre+.16*froth+.21*line-.13*v+.1*shock
    a=saturate((1.08-abs(v))*6.8)*saturate(.88+.23*centre+.13*froth)*fade(t,15,19)
    a*=saturate((1-u)*128)*saturate(u*92)
    m.layer('Pressure').grid(x,y,u,v,ink(m,'jade',light),a)
    if m.mode!='bare':
        inner=saturate(line+.74*centre+.28*froth-.36+.45*shock)
        m.layer('Undercurrent','Rill',2).grid(x,y,4*u-.22*t+.071*froth,.54+.46*v,
            tint('jade',.51+.55*centre+.21*line),a*inner)
        m.layer('Core','Temper',2).grid(x,y,u*2.2+1.45*(t//9)-.24,.43+.52*centre,
            tint('nickel',.92+.15*line),a*saturate(.69*line+.22*thrust+.45*shock-.17))
    # Small shears separate from the pressure crest. Empty air between
    # them is intentional, especially over a second row of missiles.
    for s in (-1,1):
        for i in range(4):
            k=(t+2*i+s*3)%9
            u0=(.057+.213*i+.018*k+.04*s)%1
            m.chip('Splinter',(520*u0,(23.3+k*.94)*s),.126*s,
                   14+12*(1-k/9),3.8-k*.24,'nickel',.81*fade(k,2,9),1.16)
    m.light((477,0),31,.78,'jade',.27*fade(t,12,18))

def headwind(m,t):
    # The solver supplies the centre and the radius of the leading cap
    # independently from the length of the air column. Strain propagates
    # across the cylindrical shoulder and falls away on its trailing side.
    u=np.array([-.99,-.9,-.76,-.51,-.19,.02,.2,.35,.58,.76,.91,.98,1])[:,None]
    v=np.array([[-1,-.94,-.85,-.68,-.51,-.38,-.13,.08,.27,.53,.67,.83,.94,1.]])
    wake=np.sin(6.41*u+2.1*v-t*.72)*.6+np.cos(11.2*u-4.7*v-t*.46)*.4
    shoulder=np.sqrt(saturate(1-np.maximum(u,0)**2))
    x=24*u*(1+.65*saturate(-u))+(1-u*u)*(wake*1.22-v*1.86)
    y=23.2*shoulder*(v*(.95+.045*wake)+.085*wake*(1-v*v))
    rim=roll((u-.59+.34*v**2+.085*wake)*5.9)
    glint=roll((v+.26+.16*wake)*3.72)
    wake_core=roll((v-.056+.081*wake)*2.01)
    a=saturate((1.05-abs(v))*7.2)*saturate((1+u)*1.37)*saturate((1-u)*19)*fade(t,13,18)
    k=.21+.36*glint+.13*wake+.28*rim+.29*wake_core-.16*v
    m.layer('Pressure').grid(x,y,u,v,ink(m,'jade',k),a)
    if m.mode!='bare':
        m.layer('Undercurrent','Rill',2).grid(x,y,
            .67*u-.246*t+.11*wake,.49+.46*v,
            tint('jade',.83+.19*glint),a*saturate(.41*glint+.61*rim+.17*wake))
        m.layer('Core','Temper',2).grid(x,y,
            u*.87+.29+1.5*(t//9),.4+.59*wake_core,
            tint('nickel',.89+.19*rim),a*saturate(.38*glint+.57*rim+.19*wake-.081))
    m.light((6,0),30,.97,'jade',.28*fade(t,10,17))


def plume(m,root,axis,age,life,span,height,hue,force,skew=0,exhaust=False):
    # A compressible jet, broadest just past the throat. A train of
    # compression maxima moves through the jet and tears off its lee side.
    if age<0 or age>=life:return
    t=age+.55
    q=t/life
    reach=span*(1-exp(-t*.71))
    k=force*fade(q,.23,1)**.82
    u=np.linspace(0,1,16)[:,None]
    v=np.array([[-1,-.85,-.59,-.26,.08,.43,.64,.91,1.]])
    z=13.71*u-.88*t+skew
    a=.61*np.sin(z+v)+.29*np.cos(z*1.91-v*1.64)+.1*np.cos(3.12*z+v)
    relief=np.interp(u,[0,.12,.37,.61,.89,1],[.61,.96,.89,.59,.28,.04])
    peak=saturate(1-q*.93+.14*a)
    edge=(1-abs(v)**3)
    tear=saturate(5.1*(1-u-.31*q+.131*a))
    cross=.078*np.cos(z*.67)+.142*a
    x=reach*(u+(.064*edge+.029*a)*(4*u*(1-u))+.065*a*u**3)
    y=height*.5*(v*relief*(1+.26*a)+cross*(.48+u))*peak**.61
    px=root[0]+cos(axis)*x-sin(axis)*y
    py=root[1]+sin(axis)*x+cos(axis)*y
    vein=roll((v+.27+.14*a)*3.6)
    alpha=k*saturate(.16+u*12)*saturate((1.12-abs(v))*4.3)*saturate(1.2-u*.64+.27*a)*tear
    depth=.33+.47*peak-.51*u+.19*a+.24*vein-.16*v
    m.layer('Pressure').grid(px,py,u,v,ink(m,hue,depth),alpha)
    if m.mode=='bare':return
    glow=alpha*saturate(.73*vein+.163+.27*a-.37*u)
    m.layer('Undercurrent','Rill',2).grid(px,py,1.42*u-.14*t+.14*cross,.53+.45*v,
        tint(hue,.72+.27*peak),glow)
    if exhaust:
        m.layer('Core','Temper',2).grid(px,py,1.74*u+.22*v+1.5*(m.t//9),1-v*v,
            tint('nickel',.56+.38*vein+.09*peak),glow*peak*.73)

def socket(m,x0,y0,w,h,angle,hue,opacity,age):
    # A lens of compressed gas. Round off the two sides of the
    # shoulder where the blast touches metal. The centre is dense,
    # but its edge and turbulent tail lose light independently.
    if opacity<=.01:return
    u=np.linspace(-1,1,16)[:,None]
    v=np.linspace(-1,1,12)[None,:]
    bulge=np.sqrt(saturate(1-u*u))
    bias=.27*np.cos(8.4*u+5.1*v-.75*age)+.13*np.sin(13.5*u-3*v-.42*age)
    xc=w*.5*(u+.108*bias*bulge)
    yc=h*.5*bulge*(v+.26*bias)
    r=saturate(1-(u*u+v*v*bulge**2))
    k=opacity*(r**.63)
    x=x0+xc*cos(angle)-yc*sin(angle)
    y=y0+xc*sin(angle)+yc*cos(angle)
    m.layer('Pressure').grid(x,y,u,v,ink(m,hue,.18+.67*r+.24*bias-.12*v),k)
    if m.mode=='bare':return
    m.layer('Undercurrent','Rill',2).grid(x,y,.5*u+.5-age*.19+.11*bias,.5+.46*v,
        tint(hue,.32+.65*r),k*saturate(.62*r+.47*bias))

def vent(m,t):
    k=fade(t,2,10)
    # Back pressure fills the short distance travelled by the horn in
    # recoil. The departing column handles the rest of the muzzle energy.
    socket(m,-8-.84*t,0,48+4*t,44*fade(t,1,12),0,'jade',.88*k,t)
    socket(m,18+t,-1,81,29,0,'nickel',.83*fade(t,1,6),t+6)
    for s in (-1,1):
        for i in range(4):
            m.ember('Splinter',(-3,9*s),(12.5-4.3*i,s*(4.4+.98*i)),t-i%2,12+i,
                3.7,.08,.088,'brassrim' if i==0 else 'jade',.93,.017*s)
    m.light((5,0),54,.86,'jade',.44*k)

def tongue(m,t):
    # Each burst spans three Terraria ticks. Keep the flash close to
    # its own muzzle, with no independent free-flying sparks.
    k=fade(t,1,6)
    plume(m,(0,0),-.003,t,7,51,23,'jade',.94)
    m.chip('Core',(11,0),-.06,39,10*k,'nickel',k,1.31)
    m.light((1,0),27,.81,'jade',.38*k)

def sforzando(m,t):
    k=fade(t,1,9)
    plume(m,(0,0),.027,t,11,65,39,'garnet',.91,.7)
    for s in (-1,1):
        m.chip('Core',(11,s*4),s*.32,46,7*k,'rose',k,1.32)
        m.ember('Splinter',(0,s*2),(6.2,7.14*s),t-1,9,3,.07,.127,'brassrim',.71,.09*s)
    m.light((3,0),42,1.1,'garnet',.6*k)

def splinter(m,t):
    # The force comes from one side of the stopped jet. The cool
    # pressure cone rebounds first; a few much slower brass plates
    # go on falling after the light is gone.
    k=fade(t,1,8)
    socket(m,1+.84*t,-1,64+2*t,62*k**.38,.03,'jade',.98*k,t)
    socket(m,-10-2*t,3,69,24*k**.23,-.12,'nickel',.91*k,t+2)
    for s in (-1,1):
        n=t-int(s<0)
        for j in range(5):
            f=n-j%3
            speed=11+2.7*cos(j*7+.29*s)-.44*j
            theta=.47+j*.52+.16*s
            v=(speed*cos(theta),s*speed*sin(theta))
            m.ember('Splinter',(5-j*3,s*(j+4)),v,f,15+2*j,3.5+(j%2)*1.27,
                    .24,.052,'brassrim' if j%2==0 else 'nickel',1,s*.116)
        m.ember('Mineral',(-8,s*13),(5+s*2,-1+s*5.13),n-2,
                27,12,.39,.04,'brassrim',1,-.201*s)
        m.ember('Mineral',(-3,s*3),(-3.51+s*.8,-3+s*4.63),n-3,
                23,8,.35,.032,'brassrim',1,.25*s)
    m.light((2,0),69,.92,'jade',.62*k)

def spent(m,t):
    for s in (-1,1):
        k=fade(t,0,9)
        plume(m,(4,s*3),s*1.4,t-int(s<0),8,37,19,'brassrim',.62,s)
        for i in range(3):
            m.ember('Splinter',(1,s*4),(-1+i*2.7,(3.6+i*1.7)*s),t-i,13+i*2,4,
                .14,.11,'brassrim',.84,s*.21)
    m.light((0,0),32,.78,'brassrim',.41*k)

def backfire(m,t):
    # Only a local blow-out at the valve. No screen wash on success.
    a=fade(t,1,9)
    socket(m,8,1,46,31,-.11,'brassrim',.89*a,t)
    for i in range(7):
        s=1 if i%2 else -1
        m.ember('Splinter',(6,s*3),(13.1-1.8*i,s*(4.3+1.08*i)),t-i%3,19+i,4.7,
            .24,.067,'brassrim' if i%3 else 'rose',.83,.071*s)
    plume(m,(6,2),.129,t,15,88,43,'garnet',.84,3)
    m.light((4,-1),46,.97,'rose',.5*a)

def intake(m,t):
    # Air being drawn into the actual bell. The changing direction
    # remains visible without connecting the cannon to the character.
    q=unit((t+1)/41)
    for s in (-1,1):
        for j in range(2):
            k=(t+8*j+3*s+17)%17
            d=1-k/17.
            near=(6+113*d**.86,s*(6+26*d*d*(.73+.21*j)))
            a=sin(k*pi/17)
            m.chip('Splinter',near,.48*d*s,5+11*a,2.75+q,'nickel',.78*a,1.16)
    m.light((0,0),24+10*q,.91,'jade',.35*q+.11*q*sin(t*.56))

def bow(m,t):
    # Two separate jets at the clamping weights. Nothing bridges the
    # middle, not even the smallest particle of the preparation.
    k=fade(t,2,11)
    plume(m,(4,0),.012,t,12,85,34,'brassrim',1,.6,True)
    for s in (-1,1):
        for j in range(3):
            m.ember('Splinter',(2,s*12),(-13.7+j*3.66,s*(3.72+j)),t-j,
                13+j,5,.13,.041,'brassrim',.91,s*.062)
    m.chip('Core',(13,0),0,72,13*k,'nickel',k,1.34)
    m.light((1,0),51,.94,'brassrim',.48*k)

def ram(m,t):
    # Tapered compression sleeve on the pressure side of the rushing
    # piston. Keep length behind the head so the corridor stays honest.
    q=unit((t+1)/4)
    u=np.linspace(0,1,21)[:,None]
    v=np.array([[-1,-.89,-.62,-.2,.03,.42,.72,.87,1.]])
    fluting=17*u-t*.74+2.37*v
    n=.57*np.sin(fluting)+.31*np.sin(fluting*1.94-2*v)+.12*np.sin(fluting*2.44)
    wave=np.interp(u,[0,.07,.19,.35,.61,.84,1],[0,.73,1,.83,.55,.38,.0])
    x=22-q*(u+.052*n*u**2+.073*v*u*(1-u))*145
    y=26*v*wave*(1-.28*u*n)+8.7*u+3*n
    rib=roll(5*(v-.72-.087*n))
    shade=.59+.19*n+.26*rib+.16*v-.54*u
    a=saturate((1.13-abs(v))*5)*saturate(1.4-1.39*u+.16*n)
    m.layer('Pressure').grid(x,y,u,v,ink(m,'brassrim',shade),a*.84)
    if m.mode!='bare':
        m.layer('Undercurrent','Rill',2).grid(x,y,u*1.52-.104*t,.54+.43*v,
             tint('jade',.48+.39*rib+.16*n),a*saturate(1.1*rib+.24*n+.35-u))
    for j in range(3):
        k=(j*3+t)%10
        m.ember('Splinter',(0,18),(-13-2*j,1+.72*j),k,10,3.77,.04,.046,'brassrim',.84)
    m.light((6,1),32,.81,'brassrim',.31*q)

def seal(m,t):
    k=fade(t,1,8)
    plume(m,(6,2),-.023,t,9,68,43,'jade',.89,2,True)
    for s in (-1,1):
        for i in range(4):
            m.ember('Splinter',(1,s*13),(11.2-5.4*i,s*(3.2+1.1*i)),t-i%2,13+i,
                    4.9,.09,.069,'brassrim',.98,s*.026)
    m.chip('Core',(11,0),.057,99*unit((t+1)/4),17*k,'nickel',k,1.26)
    m.light((10,0),48,1,'jade',.55*k)

def final(m,t):
    # The short, sharp accent on the conducting wrist is deliberately
    # offset from the sustained lower-pressure replies in the gallery.
    q=unit((t+1)/4)
    k=fade(t,1,8)
    plume(m,(0,0),.026,t,12,71,37,'garnet',.96)
    m.chip('Core',(6,0),.03,76*q,13*k,'rose',k,1.36)
    for j in range(5):
        f=t-j%2
        m.ember('Splinter',(-3*j,3),(5.7+j*.43,4.4-2.2*j),f,13+j,
                3.9,.071,.068,'brassrim',.93,.04)
    m.light((0,0),47,.91,'rose',.51*k)

orchestra={
    'Reed':(29,slug),
    'Ruby':(29,ruby),
    'Vent':(19,vent,('Exhaust',0,(1,1),(5,0),5.1,.15,'ffde8c',3.5,11,3,True)),
    'Tongue':(8,tongue),
    'Piston':(19,piston),
    'Headwind':(19,headwind),
    'SplinterStop':(32,splinter,('Metal',1,(7,0),(3,-2),8.2,.25,'ffdf9d',4.4,22,6,True)),
    'Backfire':(27,backfire,('Pins',1,(4,-1),(2,-1),4.8,.23,'ffab77',3.6,13,3)),
    'WickAir':(47,intake),
    'Sforzando':(13,sforzando),
    'CopperSeal':(18,seal,('Contact',1,(2,1),(3,0),5.7,.13,'ffcd83',3.5,11,3,True)),
    'PipeDust':(21,spent,('Valve',1,(1,0),(2.7,-.2),4,.14,'ffd49d',3.1,14,3)),
    'PressureDrop':(34,ram),
    'BowStroke':(19,bow,('Bite',0,(3,0),(-6,-1),3.6,.08,'ffc389',3.1,12,3,True)),
    'Carillon':(19,final,('Discharge',1,(4,0),(4,-1),4.7,.13,'fff3dc',2.8,11,2))
}
