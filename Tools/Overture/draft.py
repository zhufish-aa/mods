from score import *

def pilot(m,t):
    d,n,y,w=sweep(t)
    m.card(0,n*y,474,w,t>=18 and pi/2 or 0,(91,200,248))
def cams(m,t):
    for j,p,a,g,axis in gear(t):
        for k in range(6):
            v=a+k*pi/3
            m.card(0,p+rot(v)*30,26,13,v,(250,164,73))
            m.card(0,p+rot(v+pi/6)*23,15,28,v+pi/6,(86,149,171))
def beams(m,t):
    portico.cut(m,t)
def baton(m,t):
    a,r=choir(t)
    m.card(0,rot(a)*r*.5,r,19,a,(253,179,85))
def cantata(m,t):
    a,r=choir(t)
    for k in range(-2,3):
        b=a+k*.48
        m.card(0,rot(b)*r*.5,r,13,b,(202,139,255))
    u=np.linspace(-1.38,1.38,24)
    m.strip(0,127*np.cos(u),127*np.sin(u),14,(239,175,88),1)
def pipe(m,t):
    m.card(0,(635,0),1270,12,0,(131,236,242))
def part(draw):
    return [('Motion','Block','body',draw)]
projects={'MeridianWake':(44,part(pilot)),'Escapement':(44,part(cams)),'CloudGate':(23,part(beams)),
          'Downbeat':(24,part(baton)),'Cadenza':(24,part(cantata)),'ReedJet':(37,part(pipe))}
