"""Reaping. The leading edge uses the game's sweep parameter. Everything
behind it is visual geometry, in local game pixels and 60 Hz ticks."""
from pathlib import Path
import shutil
import numpy as np
from Stage import V, phase, unit
from motion import bend, bulge, sample

def launch(j):
    return 7+1.5*j

def controls(j):
    p=V(134+j*65,28-j*7)
    return p,p+V(92,-41),p+V(33,-158+24*j)

def edge(j,r):
    return bend(*controls(j),r)

def cut(j,g,u):
    # A rising point, a heel left behind, then the heel detaches. Keep the
    # original tip on the exact contact track, including its eased start.
    heel=.75*phase(g,5.05,8.4)
    r=heel+(phase(g,0,5)-heel)*u
    lip=edge(j,r)
    a,b,c=controls(j)
    velocity=(b-a)+(c-2*b+a)*r[...,None]
    tangent=velocity/np.linalg.norm(velocity,axis=-1,keepdims=True)
    normal=np.stack([-tangent[...,1],tangent[...,0]*.56],axis=-1)
    thick=(32-3.5*j)*phase(g,.16,3.44-.24*j)*(1-.57*phase(g,4.8,8.1))
    width=thick*bulge(u,1.67)*(.56+.87*u)*(1+.065*np.sin(u*9+j*2))
    return lip,tangent,normal,width,r

def surface(front,delta,f):
    return (front[:,None,:]-delta[:,None,:]*f[...,None]).transpose(2,0,1)

def tooth(u,centre,left,right):
    return unit(1-np.maximum((centre-u)/left,(u-centre)/right))

def trail(m,j,g):
    # Disconnected plates left by earlier positions on the cutting face.
    for i,(birth,span) in enumerate(((2.35,4.4),(3.1,4.9),(4.4,4.0))):
        h=g-birth
        if not 0<h<span:continue
        k=h/span
        s=sample(12)
        a=.23+.19*i+.04*np.sin(j*3+i)
        u=a+(.32-.15*k)*(s-.47)
        e,d,n,w,_=cut(j,birth,u)
        centre=e-n*(w*(.60+.22*s)+1.7*h)[:,None]+d*(h*(1.3+s))[:,None]
        width=(4.7+2*i)*bulge(s,.86)*(1-k**2)
        xy=surface(centre,n*width[:,None],np.array([[-.4,.32,.53]]))
        m.page('Wake').grid(*xy,0,0,[(70,3,26),(192,6,36),(255,33,45)],
                            ((1-k*k)*bulge(s)*(1-phase(m.t,16,18)))[:,None]*[.11,.62,.93])

def blade(m,j,g):
    u=sample(57)
    lip,d,n,w,r=cut(j,g,u)
    pulse=phase(g,0,.94)*(1-phase(g,5.43,8.15))
    # Advect actual notches and spurs along the inner contour. The hard
    # front has its own vertex rail and never receives this deformation.
    rip=u-.057*g-.22*j
    breaks=np.mod(rip,.41)
    rag=(.16*tooth(breaks,.094,.015,.098)-.12*tooth(breaks,.205,.027,.075)
         +.08*tooth(breaks,.253,.018,.08)-.08*tooth(breaks,.31,.017,.073))
    loss=phase(g,4.89,8.32)
    v=np.array([[0,.064,.173,.25,.36,.57,.68,.85,.96,1.]])
    depth=v+rag[:,None]*v**4
    xy=surface(lip,n*w[:,None],depth)
    xy-=d.T[:,:,None]*(w*rag*1.34)[None,:,None]*v**3
    # The broken rear face disappears first. Vary erosion along the
    # actual cutting face so the final bright core splits into pieces.
    burn=.13*np.sin(27*r+g+j)+.11*np.sin(16*r-g*.8)+.055*np.sin(63*r+j)
    mask=phase(1.22-.65*v-loss*(1.44+burn[:,None]*2),0,.22)
    a=pulse*mask*unit(w[:,None]*1.35)
    if hasattr(m,'sprite'):
        facets(m,j,g,u,r,v,xy,a)
    else:
        m.page('Mass').grid(*xy,0,0,(193,31,49),a)
    # The edge varies in physical width, independently of blade thickness.
    heat=tooth(u,.62+.17*np.sin(g*.69+j),.38,.26)
    hot=phase(g,.2,1.6)*(1-phase(g,5.52,7.99))
    # At 1:1 a subpixel bevel turns into a dotted line on unfiltered
    # backbuffers. Taper the final two samples, fading the last pixel.
    radius=(1.65+1.17*heat+.69*bulge(u))*phase(bulge(u,1),0,.09)
    edge_alpha=hot*phase(1.21-loss*(1.68+burn*2.5),0,.23)
    bevel=surface(lip,n*radius[:,None],np.array([[-.23,.08,.58,1.19]]))
    m.page('HonedEdge').grid(*bevel,0,0,[(251,81,40),(255,255,237),(255,218,173),(255,62,21)],
                            (edge_alpha*(.75+.25*heat)*phase(bulge(u,1),0,.18))[:,None]*[.32,1,1,.05])
    if m.full:light(m,g,lip,d,hot,heat)

def draw(m,t):
    for j in range(3):
        g=t-launch(j)
        if 0<g<9:
            trail(m,j,g)
            if g<8.4:blade(m,j,g)
        if 2<g<9.5 and t<18:peel(m,j,g)

def material(out):
    shutil.copyfile(Path(__file__).with_name('Garnet.efkmat'),out/'Material/Garnet.efkmat')

def facets(m,j,g,u,r,v,xy,a):
    # Scalloped back, an unlit wine-coloured hollow and two slanted
    # fracture planes. Stroke alpha is confined to the moving surface.
    hot=phase(g,.25,2.85)*(1-phase(g,4.94,7.1))
    q=u[:,None]
    k=r[:,None]+.09*j
    z=k-.045*g+.035*np.sin(k*11-g*.43+v*4.5)
    fault=.41+.15*np.sin(10*z+.8)+.091*np.sin(19*z+2.4)+.048*np.sin(31*z)
    plane=phase(v-fault,-.05,.014)*phase(fault+.25-v,.01,.22)
    facet=np.array([[255,122,62],[255,48,32],[248,12,31],[201,3,33],[124,5,22],
                    [82,2,23],[124,3,33],[67,2,24],[172,7,26],[208,12,34]])
    c=facet+plane[...,None]*[94,7,1]
    transmission=1-.30*plane+.08*np.sin(z*23+v*4)
    m.page('GarnetBody').grid(*xy,0,0,c,a*transmission*[.8,1,1,.99,.93,.99,.94,.95,.78,.29])
    # Each diagonal plane has a crisp lip and a broad shadow. Break the
    # planes into unequal lengths, drifting outwards from the bevel.
    for i,(root,span,depth) in enumerate(((.09,.47,.27),(.45,.38,.37),(.27,.52,.61))):
        t=sample(17)
        s=root+span*t+.081*np.sin(.65*g+1.5*i+j)
        ridge=depth+(.42-.62*t if i==2 else .34-.53*t)
        strength=bulge(t,.9)*(1.27-.63*t)
        w=ridge[:,None]+strength[:,None]*[.12,.036,0,-.023,-.049]
        coords=[np.interp(s,u,row[:,0])[:,None]+w*(
            np.interp(s,u,row[:,5])-np.interp(s,u,row[:,0]))[:,None]/v[0,5] for row in xy]
        c=[(55,2,21),(128,3,22),(254,19,19),(255,76,28),(247,17,31)]
        if i==2:c=[(47,2,20),(63,2,22),(153,4,25),(238,15,26),(134,4,21)]
        alpha=np.interp(s,u,a[:,5])*bulge(t,.35)*(.43+.57*hot)
        m.page('SplitFaces').grid(*coords,0,0,c,alpha[:,None]*[0,.91,1,.86,0])
    # The material pans a two-channel distortion map across a second flow
    # map at a different speed. Squaring the sampled alpha keeps quiet
    # regions dark. Its noise has no influence on the silhouette.
    m.page('Capillaries','Garnet',2).grid(*xy,
        .93*k-.023*g+.063*v,.15+.62*v+.12*np.sin(8*z+1.3*v),
        (255,88,46),a*bulge(v,.76)*(.18+.37*hot))
    # The source is a small part of a greyscale brush atlas, never a blade.
    # Advect along the arc, changing the angle of the grain at each facet.
    m.page('Cleavage','Strokes',2).grid(*xy,
        .16+.52*q+.085*j-.037*(g-3)+.032*v,
        .918-.099*v+.013*np.sin(9*z+1.5*v),
        (255,68,43),a*bulge(v,.52)*(.17+.42*hot)*(.71+.29*np.sin(17*z)))
    m.page('Refraction','Strokes').grid(*xy,
        .05+.59*q+.03*j+.019*g,.794+.14*v+.012*np.sin(23*z),
        (49,1,19),a*plane*.51)

def light(m,g,lip,d,hot,heat):
    # Local red light follows the energy maximum instead of blooming the
    # full arc. A second glint blinks once at the accelerating point.
    for i,flash in [(heat.argmax(),.77*hot),(-3,phase(g,.2,1.3)*(1-phase(g,2.8,4.8)))]:
        p=lip[i]
        ang=np.arctan2(d[i,1],d[i,0])
        m.page('HotAir','Plasma',2).card(1,p,68,36,ang,(208,3,16),.51*flash)
        m.page('Incandescence','Plasma',2).card(1,p,25,9,ang,(255,151,71),.88*flash)

def shear(j,birth,where):
    where=np.asarray(where)
    e,d,n,w,_=cut(j,birth,where)
    prev=cut(j,birth-.45,where)[0]
    return e-.86*n*w, (e-prev)*.41-n*3.9+d*2.7

def peel(m,j,g):
    # Small planes leave the inner face at two different speeds. Each one
    # inherits the local velocity at separation, not an arbitrary spread.
    for i,(birth,where,life,size) in enumerate(((2.5,.64,3.5,2.2),(3.6,.39,4,3.6),
             (4.1,.80,3.5,1.3),(5,.53,4.5,3.9),(5.7,.27,3.1,1.8),(6,.69,3.4,1.7))):
        h=g-birth
        if not 0<h<life:continue
        f=h/life
        fade=(1-phase(f,.23,1))*(1-phase(m.t,16,18))
        p,v=shear(j,birth,where+.048*np.sin(3*j+i))
        p+=v*h*(1.16-.28*f)
        v/=max(1,np.linalg.norm(v))
        n=V(-v[1],v[0])
        s=np.array([0,.43,.69,1])
        q=p+v*(s-.53)[:,None]*(6+size*3.5)*(1-.48*f)
        xy=surface(q,n*size*np.array([0,.88,.66,0])[:,None],np.array([[-.54,.23,.45]]))
        colour=[(99,3,22),(247,15,33),(255,139,61)] if i!=2 else [(217,37,29),(255,250,213),(255,155,96)]
        m.page('Spall').grid(*xy,0,0,colour,fade*(.87+.12*np.sin(i*4+j)))

def particles():
    from native import emitter
    # Short native Ribbon histories at the shear plane, one per wave.
    for j in range(3):
        birth=3 if j!=1 else 3.5
        p,v=shear(j,birth,.77)
        node=emitter('Cut spark '+str(j+1),launch(j)+birth,p,v,.46,.32,(255,174,100),5,1,True)
        ribbon=node.find('Children/Node/DrawingValues/Ribbon')
        ribbon.find('Position_Fixed_L').text='-0.051'
        ribbon.find('Position_Fixed_R').text='0.051'
        node.find('Children/Node/DrawingValues/ColorAll/Fixed/A').text='112'
        yield node
