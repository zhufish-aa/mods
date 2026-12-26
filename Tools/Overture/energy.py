"""Thin sections of emissive fluid. Each strip has its own moving front,
shear and break-up, in game pixels. No silhouette is stored in a texture.
"""
from math import atan2, cos, sin, pi, tau
import numpy as np
from Stage import V, rot, side, unit, phase

frost=(114,247,255)
honey=(255,180,47)
cream=(255,248,188)
lavender=(183,137,255)
peach=(255,92,142)
sky=(77,155,255)
mint=(84,255,193)
fire=(255,81,18)

# Shadow, deep refraction, scatter, hot lip, fleck and back rim.
tides={
    'aurora':[(28,6,76),(58,23,154),(114,77,211),(41,183,234),(152,255,241),(52,191,254),(14,17,99)],
    'plume':[(73,5,44),(170,21,22),(246,62,8),(255,152,20),(255,250,160),(255,143,23),(115,17,7)],
    'flare':[(99,7,40),(173,23,75),(247,66,93),(255,137,53),(255,248,144),(252,94,47),(150,12,52)],
    'jade':[(4,33,100),(10,92,122),(7,162,148),(66,219,171),(214,255,200),(72,224,198),(5,78,132)],
    'lilac':[(39,9,94),(49,30,156),(98,65,221),(207,116,252),(255,215,244),(249,105,199),(89,25,115)],
    'coral':[(69,9,81),(150,23,126),(231,61,161),(251,140,142),(255,246,162),(255,146,122),(155,36,151)],
    'abyss':[(16,14,77),(15,44,115),(33,95,186),(20,191,231),(175,255,254),(36,201,255),(26,49,147)]
}
def layer(name,draw,role='body',flow=False):
    return name,'Rill' if flow else 'Plasma',role,draw

def polar(a,r):
    return np.stack((r*np.cos(a),r*np.sin(a)),axis=-1)
def warp(s,t):
    return np.sin(15*s-1.3*t)+.59*np.sin(31*s-2.18*t+1.7)+.3*np.sin(73*s-t*.8)+.18*np.cos(104*s+t)

def sheet(m,path,radius,palette,strength=1,flow=None):
    # Negative width reverses the hot lip without reversing the axial flow.
    path=np.asarray(path)
    dx,dy=np.gradient(path,axis=0).T
    k=np.asarray(radius)/np.maximum(.00001,np.hypot(dx,dy))
    rim=np.array([-1,-.69,-.3,.05,.2,.35,.60])
    alpha=np.array([0,.49,.83,.98,1,.82,0])
    if flow is None:
        u=v=.125
    else:
        # UV advection and erosion in Rill's local-time shader.
        rim=np.array([-1.25,-.7,-.47,-.21,.06,.40,.73])
        alpha=np.array([0,.81,1,1,1,.81,.05])
        u=np.linspace(0,1,len(path))[:,None]*flow[0]+flow[1]
        v=np.array([.01,.23,.36,.51,.61,.76,.97])
    x=path[:,0,None]-(dy*k)[:,None]*rim
    y=path[:,1,None]+(dx*k)[:,None]*rim
    c=tides[palette] if isinstance(palette,str) else palette
    m.grid(x,y,u,v,c,alpha*np.asarray(strength)[...,None])

def vein(m,path,width,c,strength=1):
    path=np.asarray(path)
    dx,dy=np.gradient(path,axis=0).T
    k=np.asarray(width)*.5/np.maximum(.000001,np.hypot(dx,dy))
    rim=np.array([-1.,0.,1.])
    m.grid(path[:,0,None]-(dy*k)[:,None]*rim,path[:,1,None]+(dx*k)[:,None]*rim,
           .125,.125,c,np.asarray(strength)[...,None]*[.02,1,.04])

def thread(m,p,q,w,c,f=1):
    d=q-p
    m.card(5,(q+p)*.5,np.linalg.norm(d),w,atan2(d[1],d[0]),c,f)

def mist(m,p,w,h,c,a=1,angle=0):
    m.card(1,p,w,h,angle,c,a)

def burn(m,p,size,c,angle=0,alpha=1):
    mist(m,p,size*1.45,size*1.45,c,.61*alpha)
    m.card(2,p,size,size*.48,angle,c,alpha)
    m.card(2,p,size*.51,size*.51,angle,cream,alpha)

def embers(m,t,origin,seed,aim,spread,color,count,scale=1,g=.28,life=14):
    # Sample one impulse for each spark. After ejection only gravity and
    # drag act on it, regardless of what the emitting surface does.
    import random
    rng=random.Random(seed)
    for i in range(count):
        age=t-rng.uniform(-.4,1.8)
        angle=aim+rng.uniform(-spread,spread)
        speed=rng.uniform(2.6,11)*scale
        dt=rng.uniform(.55,1.23)*life
        size=rng.uniform(1.8,4.8)*scale
        if age<0 or age>=dt:continue
        u=age/dt
        r=speed*age*(1-.41*u)
        v=rot(angle)*speed*(1-.82*u)+V(0,g*age)
        p=origin+rot(angle)*(r+3)+V(0,g*age**2*.5)
        m.card(3,p,np.linalg.norm(v)*(1.9+i%3),size*(1-.43*u),atan2(v[1],v[0]),color,1-u**2)
        if i%4==1:mist(m,p,size*3,size*3,color,.59*(1-u))
