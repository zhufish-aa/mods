"""Motion at 60 Hz in game pixels, shared with server-side contact sampling."""
from math import pi,tau,sin,cos
from pathlib import Path
import numpy as np
import fronts
from Stage import V,rot,side,unit,phase
from motion import along,bend,curve,bulge,sample,X,Y,O

def angles(a):
    return np.stack([np.cos(a),np.sin(a)],axis=-1)

def blade(name,t):
    """The arm leads the pressure front. The return cut reverses at tick 11."""
    if name=='Moonbreak':
        if t<11:
            q=phase(t,-.65,9.4)
            return 1.28-2.92*q,117+145*(1-q)+54*sin(pi*q)
        q=phase(t,10.3,20.8)
        return -1.64+6.53*q,119+61*sin(pi*q)
    spin=name=='Whirl'
    q=phase(t,1.1,15.8 if spin else 13.1)
    a=(-2.86+6.22*q if spin else -1.36+2.83*q)-.21*phase(t,-1,2)+.21*q
    r=111+8*sin(pi*q) if spin else 117+(155 if name=='Flourish' else 101)*sin(pi*q)
    return a-.16*phase(t,16,21),r

def tip(name,t):
    a,r=blade(name,t)
    return rot(a)*r

def arc(m,t,name,start,end,life,ink,glint):
    if t<=start or t>=end+life:return
    s=sample(42)
    lo=max(start,t-life)
    hi=min(t,end)
    ages=lo+(hi-lo)*s
    a,r=np.asarray([blade(name,x) for x in ages]).T
    d=angles(a)
    intensity=phase(t,start,start+2.4)*(1-phase(t,end-1,end+life))
    energy=bulge(s,.6)*intensity
    # Leading segment hugs the actual sword, the back shears away from the hand.
    join=phase(s,.79,1)*intensity*(1-phase(t,end-1,end+1.1))
    breadth=(r-53)*(.27+.27*s)*energy+np.maximum(0,r-65)*join
    front=d*(r+2*np.sin(6*s-.6*t)*energy)[:,None]
    inner=front-d*breadth[:,None]
    m.film('Heavy' if name=='Moonbreak' else 'Blade',inner,front,ink,intensity*(.69+.31*s))
    m.flow('Edge',front,(6+4*s)*energy,glint,intensity)
    m.flow('Trace',front-2*d,2.8*energy,'silver',intensity)
    for i in range(2 if ink=='steel' else 3):
        q=front-d*(breadth*(.22+i*.22+.048*np.sin(s*10+.42*t+3*i)))[:,None]
        m.flow('Silk',q,energy*(7+3*cos(5*i)),ink,intensity*(.85-.13*i),i)
    if t<=end:
        # Light climbs the steel from its physical point to its cutting radius.
        axis=d[-1]
        stem=along(axis*(98 if ink=='steel' else 68),front[-1],s)
        m.flow('HotEdge',stem,bulge(s,.45)*6,glint,intensity)
        m.flare(front[-1],22*intensity,a[-1]+pi/2,glint)
    drift=front+d*(3+11*(1-s)+2*sin(.61*t))[:,None]
    m.flow('Trace',drift,1.65*energy,glint,intensity*bulge(s,.5)*unit(.58+.6*np.sin(10*s-t*.53)))

def cut(name):
    def animate(m,t):
        if name!='Moonbreak':
            arc(m,t,name,0,16 if name=='Whirl' else 13,5 if name=='Whirl' else 6.2,'jade','mint')
            return
        arc(m,t,name,0,10,4.7,'steel','silver')
        arc(m,t,name,10.3,20,3.15,'steel','silver')
    return animate

# Local base x, birth, height, horizontal lean, face half-width. A travelling
# break in the ground, a steeper second lift, then one splitting ice mass.
banks=[
    [(-82,0,38,21,12),(-55,1.3,81,55,17),(-22,2.2,99,69,16),(5,3.8,68,66,12)],
    [(-60,0,72,18,16),(-28,.9,133,42,24),(4,2.3,108,58,20),(34,3.8,73,54,17),(69,5,56,46,14)],
    [(-86,2.7,64,-32,14),(-53,1.3,126,-7,21),(-14,0,207,39,34),
     (11,.76,151,73,22),(46,2.4,103,80,18),(78,3.6,56,72,15)]]

def volley(t,instant):
    bank=2 if instant else min(2,t//17)
    local=t if instant else t-bank*17
    for j,(x,delay,height,lean,width) in enumerate(banks[bank]):
        k=j-2
        age=local-delay*(.56 if instant else 1.)
        if age<0:continue
        rise=1-(1-unit((age+.14)/(4 if instant else 5.7)))**2.41
        collapse=phase(age,7.56,12.2)
        if collapse>=1:continue
        root=V(x,29+5*sin(j*8.53+bank))
        # The ridge bends forward in the last part of the rise. On fracture
        # the cap detaches and only a slanting stump survives underneath.
        reach=rise*(1-.81*collapse)
        top=root+V(lean*(.61+.39*rise)+22*collapse,-height)*reach
        w=width*(.21+.79*rise)*(1-collapse)
        yield root,top,w,age,k

def crystal(m,root,top,w,age,k):
    if w<.2:return
    axis=top-root
    normal=side(axis)/max(.01,np.linalg.norm(axis))
    u=sample(17)
    # A short shoulder and a long, chipped, tapering face. The two
    # reflective planes have different ridges and independently lit tips.
    p=along(root,top,u)
    span=w*np.minimum(.96+.39*u,1.59*(1-u)**.77)
    lip=span*(1+.19*np.sin(u*16+k*6)*bulge(u))
    left=p-normal*lip[:,None]
    right=p+normal*(span*(.83+.17*cos(7*k)))[:,None]
    ridge=p+normal*(span*(-.35+.61*u+.18*cos(7*k)))[:,None]
    a=1-phase(age,8,12)
    m.film('ShadowFacet',left,ridge,'steel',a,seed=k)
    m.film('GlassFacet',ridge,right,'frost',a,seed=k)
    m.flow('Trace',ridge,2*bulge(u,.4),'silver',.89*a)
    m.flow('Trace',right,2.4*bulge(u),'frost',a)
    # Raised, broken-off subsidiary facet beside the base.
    spur=along(root-normal*w*.85,root+axis*.56-normal*w*1.46,u)
    m.film('GlassFacet',spur-normal*(span*.44)[:,None],spur,'moon',a,seed=k+3)
    m.flare(top,12*bulge(unit(age/9)),0,'frost')

def ice(instant):
    def animate(m,t):
        bank=2 if instant else min(2,t//17)
        age=t if instant else t-17*bank
        u=sample(27)
        opening=phase(age,-1,5)
        fade=1-phase(age,7,16)
        # A crack runs ahead of the growing ice bank.
        front=V(-79+(183+40*bank)*phase(age,-2,8),24)
        crack=along(V(-112,28),front,u)
        crack[:,1]+=5*np.sin(15*u+bank)+2*np.sin(45*u)
        m.flow('Slipstream',crack,38*bulge(u),'moon',fade)
        m.flow('Trace',crack,2.4*bulge(u),'silver',fade*unit(.49+.47*np.sin(18*u-age*.4)))
        m.flare(front,25*fade,0,'frost')
        for root,top,w,h,k in volley(t,instant):
            crystal(m,root,top,w,h,k)
        # The frost bed crumbles locally. Each sliver starts under its own
        # crystal, with ambient pressure skimming past and then lifting it.
        for root,top,w,h,k in volley(t,instant):
            if w<1:continue
            j=-1 if k<0 else 1
            spread=phase(h,-1,6)
            t0=V(14*j,6)*spread
            base=root+t0
            peak=base+.31*(top-root)+V((25+3*sin(k*4))*j*spread,6)
            g=1-phase(h,5,11)
            spur=along(base,peak,u)
            m.flow('Silk',spur,(w+2)*bulge(u,.36),'frost',g*.77,k)
            # Tall seams catch light at different times during the break.
            if h>3:
                q=phase(h,3,8)
                v=top-root
                a=root+q*v*.38
                b=root+v*(.5+.44*q)
                path=bend(a,a+v*.43+V(w*1.6,4),b,u)
                m.flow('Trace',path,1.8*bulge(u,.5),'silver',g*.86)
        for i in (-1,1):
            a=V(-35 if i<0 else 11,24)
            b=a+V(i*(60+26*bank)*opening,-6)
            trail=along(a,b,u)
            trail[:,1]+=np.sin(13*u+age*.7+i)*8*u
            m.flow('Wind',trail,32*bulge(u),'moon',fade*.8,i)
        m.burst(V(-12,19),age-2,'frost',51)
    return animate

# The meteor travels into a fixed point. The impact reaches its peak only
# after the falling head disappears. Local +X is the direction of travel.
def stone(t):
    return V(-137,-249)*(1-phase(t,3,18)**1.62)

def fire_tip(t,i):
    age=t-18-.48*(i%4)
    a=-pi/2+i*.24+.14*sin(3.6*i+.37*age)
    r=(148-7*abs(i)+28*sin(8.3*i))*phase(age,-1,8+abs(i)*.6)
    return rot(a)*r+V(0,14-.093*max(0,age)**2)

def meteor(m,t):
    u=sample(23)
    if t<=18:
        # The first damage window stays on the ground inside the rising heat.
        size=24+53*phase(t,0,18)
        for i in range(5):
            x=sin(5*i+.2)*size
            p=curve(V(x*1.2,13),V(x*.76,-9),V(x*.27,-33),V(.09*x,-size*(.43+.34*cos(.34*t+i))),u)
            m.flow('Flame',p,(13+11*cos(i))*bulge(u),'ruby',.78,i)
        m.burst(O,t-10,'ruby',28)
    if 3<=t<=18:
        head=stone(t)
        axis=V(.482,.876)
        n=side(axis)
        for i in range(5):
            tail=head-axis*(49+128*phase(t,3,14)+26*sin(7*i))
            p=curve(tail+n*(12*sin(.61*t+i)+16*(i-2)),tail+axis*38,head+n*(16*(i-2)),head,u)
            m.flow('Flame',p,(43+17*cos(4.1*i))*bulge(u),'ruby' if i!=2 else 'gold',phase(t,2,7),i)
        m.flow('Shaft',along(head-63*axis,head,u),29*bulge(u,.7),'ember',phase(t,3,7))
        m.flare(head-axis*12,40*phase(t,3,7),1.1,'gold')
    if t<18:return
    age=t-18
    m.burst(O,age,'gold',104)
    for i in range(-6,7):
        h=age-.48*(i%4)
        if h<0:continue
        tip=fire_tip(t,i)
        start=fire_tip(max(18,t-8),i)*.68
        k=V(16*sin(7*i+t*.44),-9*cos(3*i+h*.52))
        p=curve(start,start+V(11*i,2)+k,tip-k*1.3,tip,u)
        m.flow('Flame',p,(33+19*cos(i*5))*bulge(u,.53),'ember' if i%3==0 else 'ruby',
               1-phase(h,8,20),i)
    for j in [-1,1]:
        end=V(149*j*phase(age,-1,7),9)
        p=bend(V(0,15),end*.74+V(0,-17*sin(.61*age)),end,u)
        m.flow('Gust',p,32*bulge(u),'ember',1-phase(age,4,14),j)
        m.flow('Trace',p,3*bulge(u),'gold',1-phase(age,4,10),j)

def bore(m,t):
    u=sample(16)
    for j in [-1,0,1]:
        end=V((115 if not j else 73)*(1-.68*phase(t,2,9)),j*(9+t*3))
        p=bend(O,end*.48+Y*j*7,end,u)
        m.flow('Gust',p,(29 if not j else 14)*bulge(u),'gold',1-phase(t,2,9),j)
        m.flow('Trace',p,2.8*bulge(u),'silver',1-phase(t,0,5),j)
    m.flare(X*12,49*(1-phase(t,0,7)),0,'gold')

def rail_phase(t,back):
    if back:return 1-phase(t,16,32)
    return 1-(1-unit((t+1)/17))**1.38

def shot(back):
    def animate(m,t):
        u=sample(21)
        if back and t<17:
            # Energy closes along the firing line before reversing direction.
            length=24+101*phase(t,0,16)
            p=along(V(-length,0),V(length,0),u)
            m.flow('Cutter',p,(13+4*sin(t*.48))*bulge(u),'sand',1.)
            m.flow('Trace',p,2*bulge(u),'silver',1.)
            for i in (-1,1):
                front=X*i*length
                width=8+12*phase(t,1,12)
                start=front+V(-i*12,-width)
                end=front+V(-i*12,width)
                m.flow('Gust',bend(start,front+X*i*16,end,u),5*bulge(u),'gold',1,i)
            m.burst(O,t-9,'gold',43)
            return
        age=t-(17 if back else 0)
        a=1-phase(age,13,20)
        if not back:
            a=max(a,phase(t,18,23)*(1-phase(t,28,37)))
            m.burst(O,t-17,'gold',63)
        # A short dense nose tears filaments out of the longer, slower wake.
        tail=-X*(147 if back else 119)*phase(age,-1,6)
        p=along(tail,O,u)
        m.flow('Cutter',p,19*bulge(u,.72),'sand',.97*a)
        for i in (-1,1):
            q=p.copy()
            q[:,1]+=i*(12+4*sin(i+.64*age))*np.sin(5*u+.53*age+i*.8)*(1-u)
            m.flow('Slipstream',q,11*bulge(u),'gold',.84*a,i)
        m.flow('Trace',p,3.5*bulge(u,.38),'silver',a)
        if (not back and t<17) or back:
            length=196*(rail_phase(t,back) if not back else 1-rail_phase(t,back))
            trail=along(V(-length,0),O,u)
            trail[:,1]=4*np.sin(7*u-.53*t)*(1-u)
            m.flow('Wind',trail,14*bulge(u),'sand',a*.71)
            m.flow('Trace',trail,1.7*bulge(u),'gold',a*.8)
        m.flare(V(-6,0),24*a,0,'gold')
    return animate

def cast(cold):
    def animate(m,t):
        ink='frost' if cold else 'ruby'
        light='silver' if cold else 'gold'
        m.burst(O,t,ink,25)
        u=sample(11)
        for j in [-1,0,1]:
            start=V(0,j*4)
            p=phase(t,-2,7)
            end=V((37-14*abs(j))*p,17*j*p-(0 if cold else .16*t*t))
            control=end*.4+V(3,j*(3+4*cos(.51*t+j)))
            path=bend(start,control,end,u)
            alpha=1-phase(t,2,10)
            m.flow('Slipstream' if cold else 'Flame',path,14*bulge(u),ink,alpha,j)
            m.flow('Trace',path,1.6*bulge(u),light,alpha)
    return animate

projects={'Gale':(15,fronts.wind),'Rumble':(11,fronts.quake),
    'Frostcast':(12,cast(True)),'Firecast':(12,cast(False)),
    'Jade':(22,cut('Jade')),'Flourish':(22,cut('Flourish')),'Whirl':(22,cut('Whirl')),
    'Moonbreak':(24,cut('Moonbreak')),'Glacier':(57,ice(False)),'Shatter':(24,ice(True)),
    'Meteor':(46,meteor),'Longshot':(38,shot(False)),'Rebound':(38,shot(True)),'Breech':(12,bore)}

def write_tracks():
    out=Path(__file__).resolve().parents[2]/'Aftertides/Items/Armory/SurgeTracks.g.cs'
    def point(p):
        return f'new({p[0]:.4f}f,{p[1]:.4f}f)'
    def vector_table(label,pairs):
        return f'    static readonly Vector2[] {label} = {{\n'+',\n'.join(
            '        '+', '.join(point(x) for x in pairs[i:i+4])
            for i in range(0,len(pairs),4))+'\n    };\n'
    text="""// Generated from Tools/Surge/actions.py. Angle in radians, distance in pixels.
using Microsoft.Xna.Framework;
namespace Aftertides;
public sealed partial class WakeTrace
{
"""
    for name in ('Jade','Flourish','Whirl','Moonbreak'):
        text+=vector_table(name+'Edge',[blade(name,t) for t in range(projects[name][0])])
    text+=vector_table('RailTravel',[(rail_phase(t,False),rail_phase(t,True)) for t in range(38)])
    for instant in [False,True]:
        name='Shatter' if instant else 'Glacier'
        text+='    static readonly (Vector2 Base, Vector2 Tip, float Width)[][] '+name+'Teeth = {\n'
        for t in range(projects[name][0]):
            text+='        new (Vector2,Vector2,float)[] {'
            for a,b,w,age,k in volley(t,instant):
                if age>=11 or w<1 or (instant and t>12):continue
                text+='\n            ('+point(a)+', '+point(b)+f', {w*1.42:.3f}f),'
            text+=' },\n'
        text+='    };\n'
    for key,rows in (
        ('WaveEdge',[np.concatenate([fronts.breaker(t,b)[0:25:3] for b in (False,True)]) for t in range(10)]),
        ('GaleEdge',[fronts.gale(t)[2:26:2] for t in range(13)]),
        ('FlameTips',[[fire_tip(t,i) for i in range(-6,7,2)] for t in range(18,34)])):
        text+='    static readonly Vector2[][] '+key+' = {\n'
        for row in rows:
            text+='        new Vector2[] { '+', '.join(point(v) for v in row)+' },\n'
        text+='    };\n'
    out.write_text(text+'}\n')
