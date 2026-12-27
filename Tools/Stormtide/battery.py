"""07 • A rifled solid shot, a second bore for grapeshot and a short blast
of dirty steam. No chain, bomb, boat or complete attack is texture animation.
"""
from math import sin,cos,pi,exp
import numpy as np
from artillery import ramp,pigments,fade,unit,tint
from mineral import material

pigments.update(powder=ramp('100f1a 312132 773b2b d17833 ffc862'),
                gunmetal=ramp('0b121d 1d2437 434060 8c9aaa cffff4'),
                pistons=ramp('09152a 13465c 137b89 64ffe6 fffff0'),
                brass=ramp('1f101e 693621 bc6624 f3b656 fffacc'))

def gas(m,t,size,reach,salt=0,hot=False):
    # Two pressure rises and the lower density volume between them.
    # Advect the exposed corner, then disperse it across the direction of fire.
    growth=1-exp(-.25*t)
    tail=fade(t,5,19)
    if tail<=0:return
    u=np.linspace(0,1,19)[:,None]
    v=np.array([[-1,-.88,-.59,-.31,-.01,.27,.49,.76,.92,1]])
    ripple=11.4*u+2.93*v-.74*t+salt
    wobble=.6*np.sin(ripple)+.27*np.sin(2.2*ripple+v*4-salt)+.12*np.cos(43*u-8*v-t*.43)
    h=np.interp(u,[0,.05,.17,.33,.51,.69,.84,1],[.21,.51,.83,.61,.81,.95,.86,0])
    h=h*(.79+.24*growth)*(.96+.33*wobble)
    x=reach*((.13+.83*growth)*(u+.31*u*(1-u)*(1-v*v+.47*wobble))+.17*(1-tail)-.04)
    y=size*(v*h+.054*wobble+.11*u*np.sin(6.1*u-salt))
    shade=(.19+.46*(1-v*v)+.17*wobble-.09*v+.091*np.cos(5*ripple-u))*(.68+.31*tail)
    opacity=np.clip(1.3*(1.21-v*v)*tail,.05,1)*tail
    ink='powder' if hot else 'gunmetal'
    c=[132,152,171] if m.mode=='bare' else tint(ink,shade)
    m.layer('Pressure').grid(x,y,u,v,c,opacity*.91)
    material(m,(2+reach*(1-tail)*.13,-1),-.06,reach*growth*.87,size*1.69,3,ink,.87*tail,.64,phase=salt)
    if m.mode!='bare':
        lit=np.clip((1.10-v*v)*(.38+.6*wobble+.11*np.sin(ripple*3)),0,1)
        m.layer('Undercurrent','Rill',2).grid(x,y,.72*u-.073*t,.5+.4*v+.06*wobble,
            tint('heat' if hot else 'pistons',.37+.44*lit),.3*opacity*lit)

def shot(m,t):
    age=2*pi*t/14
    pulse=sin(age)
    # The dark core of the round stays on the measured swept disk.
    m.shell('Underwing',(-59+6*pulse,1),-.01,52,19,
        [0,.2,.06,.21,.69,.51,.88,1,.45,.09],'pistons',.78,
        hard=.03,rough=.25,heat=.94,seed=.6,bow=.11,dense=True)
    m.shell('Pressure',(-19,0),0,31,23,[.63,.81,.97,1,.84,.64,.08],
        'gunmetal',1,heat=.92,hard=-.04,rough=.012,dense=True)
    material(m,(-17,-2),0,26,18,0,'pistons',.83,.74)
    m.chip('Vane',(-7,-6+2*pulse),-.12,26,6,'brass',1,1.19)
    m.chip('Core',(-3,1),-.08,31,9,'pistons',1,1.29)
    m.light((0,1),27,1.13,'pistons',.62)
    for j in range(2):
        m.ember('Cinder',(-12,5-j*11),(-4.62,.8-1.7*j),(t+j*3)%8,8,4,.062,.065,'vapour',.96)
def grape(m,t):
    m.shell('Underwing',(-28,1),-.025,33,14,[0,.25,.39,.74,1,.58,0],
            'powder',1,heat=1.12,hard=.08,bow=-.09,rough=.12)
    m.chip('Core',(-1,0),-.03,18,12,'brass',1,1.15)
    m.chip('Core',(1,-2),0,11,4,'gold',1,1.35)
    m.light((1,-1),18,1.33,'amber',.58)
    m.ember('Splinter',(-5,0),(-4.19,.73),t%8,8,2,.11,.06,'amber',1)
def blast(m,t,heavy):
    f=1-exp(-.68*t)
    a=fade(t,1,8 if heavy else 6)
    gas(m,max(.1,t-1),24 if heavy else 32,83 if heavy else 61,1 if heavy else 5,True)
    # Shoulder of the expanding gas is still inside the visible muzzle
    # when the pressure spine accelerates away from the shot.
    w=22 if heavy else 31
    ink='pistons' if heavy else 'amber'
    m.shell('Vane',(-7,0),.08,16+f*(86 if heavy else 47),w*a*1.7,
           [.2,.56,.99,.86,1,.48,.14,0],ink,.98*a,hard=-.09,bow=-.06,heat=1.32,rough=.29,dense=True)
    m.chip('Core',(13+f*16,-1),-.04,27+f*(95 if heavy else 64),19*a,'gold',a,1.57)
    m.light((11,0),48,1.3,ink,a*.93)
    for j in range(7):
        u=j%3
        ang=(j-3)*(.186 if heavy else .314)
        mag=10+3*sin(j*9.1)
        m.ember('Cinder',(5,-4+j),(mag*cos(ang),mag*sin(ang)),t-u,11,3.9,.17,.075,'amber',1)
def lug(m,t):blast(m,t,True)
def scatter(m,t):blast(m,t,False)

def slip(m,t):
    gas(m,t,18,102,4)
    a=fade(t,4,12)
    m.shell('Vane',(-12,0),0,39+34*unit(t/8),18*a,[.83,1,.53,.69,.42,.0],
        'pistons',a,rough=.26,hard=-.11,bow=.14,heat=1.19,dense=True)
    m.chip('Core',(13,-2),-.08,36,9*a,'vapour',a,1.18)
    m.light((6,2),32,1.14,'pistons',a*.71)
    for j in range(3):
        m.ember('Splinter',(2,3*j),(8+j,-2+j*2),t-j*1.4,11,4,.23,.12,'vapour',1)
def part(m,t,scale=1):
    # Work-hardened chips thrown at the clang, then larger tumbling
    # fragments from the side rails, on a different clock from the flash.
    a=fade(t,1,8)
    m.light((0,0),44*scale,1.31,'brass',a)
    m.chip('Core',(4,-2),-.06,(38+t*4)*scale,27*a*scale,'gold',a,1.23)
    for j,(dx,dy) in enumerate([(-6,-3),(4,6.5),(3,-7),(7,4.3),(6,-3),(-4,4),(11,1)]):
        i=t-(j%3)
        m.ember('Vane',(dx,dy),(.7*dx*scale,dy*.81*scale),i,15,(4+j%4)*1.7*scale,.37,.096,'brass',1,-.31+.13*j)
        m.ember('Cinder',(0,j-2),(dx*scale,dy*scale),i+.6,12,3,.21,.041,'amber',1)
def drop(m,t):part(m,t,.51)
def hit(m,t):
    gas(m,t,27,63,4)
    part(m,t,.94)
def depth(m,t):
    gas(m,t,47,79,7,True)
    f=fade(t,2,10)
    m.shell('Vane',(-12,0),0,32+45*(1-exp(-.43*t)),74*f,[0,.51,.91,.88,1,.79,.33,0],
        'heat',f,rough=.25,hard=.04,bow=-.11,heat=1.17,dense=True)
    m.chip('Core',(17,2),0,64,37*f,'gold',f,1.27)
    m.light((19,1),68,.93,'amber',.86*f)
    for j in range(7):
        i=t-j%3
        vx=6.1+2.38*cos(j*3.72)
        vy=(j-3)*2.61
        m.ember('Cinder',(6,j-4),(vx,vy),i,14,7,-.12,.08,'brass',1,.22-j*.061)
        m.ember('Splinter',(0,3),(vx*1.34,vy*.8),i-.44,12,4,0,.056,'amber',1)
hardware={
    'Lug':(20,lug,('Burning grit',0,(8,0),(7.3,.2),1.9,.14,'9ef6ed',6,11,3,True)),
    'Penetrate':(20,hit,('Shavings',1,(0,-2),(-2,-.73),2.6,.21,'f8c945',7,12,3,False)),
    'Crimp':(18,part,('Sheared rivets',1,(1,-2),(3.1,-1.21),2.84,.36,'ffcc76',6,14,3,True)),
    'CoalDust':(20,slip),
    'Scattershot':(20,scatter),
    'Grape':(29,grape),
    'HotShell':(29,shot),
    'RivetCloud':(21,depth,('Flash',2,(2,0),(5.4,1),3.17,.08,'ffe273',7,14,4,True)),
    'Lanyard':(16,drop)
}
