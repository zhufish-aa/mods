from Stage import *
from functools import lru_cache
# Local coordinates for the same duelist at two instants, pivot on the waterline.
@lru_cache(None)
def pose(t,gold):
    load=phase(t,-62,-17)
    push=phase(t,0 if gold else 3,8 if gold else 10)
    rest=phase(t,15 if gold else 18,49)
    bound=push-rest
    lean=8+5*load+5*bound-11*rest
    hip=V(-6-7*load+22*bound+7*rest,3+8*load+4*bound-9*rest+sin(.135*t)*.66)
    collar=hip+V(lean,-np.sqrt(29**2-lean**2))
    shoulder=collar+V(0,2)
    if gold:
        wrist=key(t,(-70,V(26,11)),(-35,V(11,6)),(-16,V(-13,-13)),(-1,V(-16,-13)),
                  (3,V(2,-23)),(7,V(29,-8)),(11,V(25,9)),(26,V(13,18)))
        theta=key(t,(-70,.33),(-39,-.51),(-22,-1.72),(-8,-2.71),(0,-2.82),
                  (4,-1.65),(9,.54),(12,.77),(26,.27))
    else:
        wrist=key(t,(-70,V(23,16)),(-47,V(20,18)),(-21,V(-10,19)),(-1,V(-12,18)),
                  (4,V(7,24)),(8,V(27,11)),(12,V(22,-14)),(17,V(20,-17)),(36,V(24,6)),(54,V(23,14)))
        theta=key(t,(-70,.31),(-47,1.31),(-19,3.17),(-2,3.36),(4,1.96),(8,-.08),(12,-1.13),(16,-1.24),(37,-.32),(54,.31))
    hand=shoulder+wrist
    length=69-27*abs(sin(theta))**4*(sin(theta)>0)
    return hip,collar,shoulder,hand,theta,length,load,bound

def pt(t,gold,d):
    _,_,_,p,a,h,_,_=pose(t,gold)
    q=p+rot(a)*h*d
    return V((q[0]-128)*(-1 if gold else 1),q[1])

def future(t):return phase(t,-53,-24)*(1-phase(t,12,30))
def actor(m,t,gold,stance=None,feet=None):
    hip,neck,sh,hand,theta,length,load,drive=pose(t,gold) if stance is None else stance
    if gold and (t<=-53 or t>=30):return
    wind=phase(t,2,9)*(1-phase(t,10,37))
    tint=np.array([255,255,255])
    back=(173,169,191) if not gold else (207,177,165)
    def limb(n,p,q,w,brightness=tint):
        m.card(n,p,w,np.linalg.norm(q-p)*1.235,delta(p,q)-pi/2,brightness,1,(100,17))
    def cloth(n,start,span,rise,wave,angle,width,brightness=tint):
        u=np.linspace(0,1,17)
        x=start[0]-span*u+wave*.19*sin(6*u+angle)*u
        y=start[1]+rise*u+wave*sin(5*u+angle)*u+sin(2*u)*4
        m.strip(n,x,y,width*(.66+.34*sin(pi*u)),brightness,1)
    s=t*.122
    backfoot=V(-36-6*load-8*drive,49)
    frontfoot=V(22+7*load+17*drive,49)
    for j,ankle in enumerate((backfoot,frontfoot)):
        if feet:ankle=ankle+feet[j]
        root_hip=hip+V(j*6-4,0)
        knee=joint(root_hip,ankle,30,27,-1)
        limb(4,root_hip,knee,28 if j else 26,back if not j else tint)
        limb(5,knee,ankle,17 if j else 16,back if not j else tint)
        m.card(6,ankle,20,17,.03 if j else .19,back if not j else tint,1,(72,79))
    # A free counterbalancing arm opens on the lunge.
    palm=sh+V(17-42*drive+6*load,12-6*load+2*drive)
    elbow=joint(sh,palm,15,14,1)
    limb(2,sh,elbow,14,back);limb(3,elbow,palm,11,back)
    m.card(11,palm,10,10,.07,back)
    cloth(10,hip+V(2,-1),34+15*load+14*wind,34-20*wind,6,1.7-s,25,back)
    cloth(10,hip+V(4,-2),48+12*load+18*wind,17-17*wind,8,.5-s,25)
    cloth(9,hip+V(3,-2),55+14*wind,16-19*wind,6,1-s,7)
    m.card(1,hip,34,42,delta(hip,neck)+pi/2,tint,1,(94,154))
    head=neck+V(2,-2)
    angle=.04+.15*load+.24*drive
    tie=head+V(-10,-13)
    cloth(8,tie,41+11*wind+7*load,-6-11*wind,7,1.8-s,17)
    cloth(9,tie,61+21*wind,-5-8*wind,10,2.0-s,5.4)
    cloth(9,neck,55+18*wind+13*load,4-17*wind,10,1-s,14)
    cloth(9,neck,67+24*wind,12-24*wind,9,.3-s,5)
    m.card(0,head,27,27,angle,tint,1,(98,145))
    # Keep a continuous elbow solution through the arc.
    elbow=joint(sh,hand,16,15,-1 if gold else 1)
    limb(2,sh,elbow,15)
    m.card(12,sh,17,18,delta(neck,hip)-pi/2)
    limb(3,elbow,hand,12.6)
    m.card(7,hand,length*200/158,96,theta,tint,1,(39,100))
    m.card(11,hand,10.5,10.5,theta-.5)
    # An assembly wave runs from the wrist into the cloak. Reverse it after convergence.
    for i,raw in enumerate(m.v):
        z=np.frombuffer(raw,dtype='<f4').copy().reshape(-1,15)
        if gold:
            tx=z[:,0]*100;ty=-z[:,1]*100
            edge=.40+.25*sin(ty*.11+tx*.08)+.21*sin(.18*tx)+.14*cos(ty*.25)
            a=phase(t+edge*11,-48,-27)*(1-phase(t-edge*9,10,22))
            z[:,0]+=(1-a)*(.07+edge*.21)*np.sign(-t)
            z.view('u1')[:,59]=np.rint(248*a)
        z[:,0]=(z[:,0]-1.28)*(-1 if gold else 1)
        m.v[i]=z.tobytes()
