from Moon import lake,water,mist,mirrored
from Echo import *
start,end=-82,60

def place(m,d):
    for i,raw in enumerate(m.v):
        z=np.frombuffer(raw,dtype='<f4').copy().reshape(-1,15)
        z[:,0]+=d[0]*.01;z[:,1]-=d[1]*.01
        m.v[i]=z.tobytes()

def at(fn,anchor):
    def sample(m,t):
        fn(m,t)
        place(m,anchor(t))
    return sample

def weave(m,t,g):
    gather(m,t,g)
    place(m,pt(t,g,.32 if g else .06))

def strokes(m,t,light):
    for g in (True,False):strike(m,t,g,light)
def crossing(m,t,light):
    for g in (True,False):wave(m,t,g,light)

layers=[
('AzureWheel','Brush',1,-64,9,at(lambda m,t:spiral(m,t,False,False),lambda t:(-128,0))),
('AmberWheel','Brush',1,-51,9,at(lambda m,t:spiral(m,t,True,False),lambda t:(128,0))),
('Arrival','Brush',2,-56,33,at(arrival,lambda t:(128,0))),
('Near','Today',1,start,end,lambda m,t:actor(m,t,False)),
('Far','Tomorrow',1,-53,31,lambda m,t:actor(m,t,True)),
('AzureSilk','Brush',2,-64,9,at(lambda m,t:spiral(m,t,False,True),lambda t:(-128,0))),
('AmberSilk','Brush',2,-51,9,at(lambda m,t:spiral(m,t,True,True),lambda t:(128,0))),
('Fold','Brush',2,-39,6,thread),
('Wellspring','Brush',2,-60,4,lambda m,t:weave(m,t,False)),
('Omen','Brush',2,-52,4,lambda m,t:weave(m,t,True)),
('ArmSweep','Brush',1,0,18,lambda m,t:strokes(m,t,False)),
('Fuse','Brush',1,0,18,lambda m,t:crossing(m,t,False)),
('Edge','Brush',2,0,18,lambda m,t:strokes(m,t,True)),
('Crest','Brush',2,0,18,lambda m,t:crossing(m,t,True)),
('Split','Brush',1,8,25,lambda m,t:fracture(m,t,False)),
('Nick','Brush',2,8,25,lambda m,t:fracture(m,t,True)),
('Rewind','Brush',2,8,26,reverse)]
for name,tex,b,a,z,draw in layers:
    bake(name,range(a,z),draw)
items=[(name,tex,b,a-start,z-a) for name,tex,b,a,z,draw in layers]
project('SecondLight',end-start,items)
project('Ink',end-start,[line for line in items if line[2]==1])



# A stationary memory and a moving duelist. The two grips coincide on tick 5.
def step(t):return V(97-30*phase(t,7,16)+30*phase(t,21,40),0)
def pose_left(t):
    drive=over(t,3,8,9,21)
    hip=V(-6+10*drive,4+6*drive+sin(.16*t))
    neck=hip+V(7+8*drive,-28+4*drive)
    sh=neck+V(0,2)
    wrist=sh+V(22+4*drive,11-19*phase(t,4,10)+19*phase(t,13,27))
    theta=angle(np.clip(t,0,21),False)-.43*(1-phase(t,-7,0))+.85*phase(t,21,31)
    return hip,neck,sh,wrist,theta,69,0,drive
def hand(t):return pose_left(t)[3]+step(t)-V(128,0)
def past(t):return hand(5)
def hero(m,t):
    shift=step(t)[0]-97
    feet=[]
    for i in (0,1):
        f=phase(t,6+i*5,12+i*5)
        r=phase(t,29-i*8,40-i*8)
        feet.append(V(30*(r-f)-shift,-10*(sin(f*pi)+sin(r*pi))))
    actor(m,t,False,pose_left(t),feet)
    place(m,step(t))

left=[
('Duelist','Today',1,-14,44,hero),
('Draw','Brush',1,1,14,at(lambda m,t:arc(m,t,False,False),hand)),
('Lift','Brush',2,1,14,at(lambda m,t:arc(m,t,False,True),hand)),
('Token','Brush',2,7,22,at(old_dust,past)),
('OldWrist','Tomorrow',1,10,22,at(arm,past)),
('Repeat','Brush',1,11,22,at(lambda m,t:arc(m,t,True,False),past)),
('Gilding','Brush',2,11,22,at(lambda m,t:arc(m,t,True,True),past))]
for name,tex,b,a,z,draw in left:bake(name,range(a,z),draw)
left_items=[(name,tex,b,a+14,z-a) for name,tex,b,a,z,draw in left]
project('Echo',58,left_items)
project('EchoInk',58,[line for line in left_items if line[2]==1])
lake()
def lightpool(m,t):
    for g in (False,True):
        deep,h,b=tone(g)
        main=over(t,-60 if not g else -48,-23,5,24)
        m.card(0,(128 if g else -128,61),156,36,0,deep,.32*main)
        m.card(0,(128 if g else -128,89),37,156,0,h,.14*main)
    m.card(0,(0,58),146,58,0,ice,.56*over(t,7,11,12,23))
    m.card(2,(0,60),222,6,-.01,sun,.74*over(t,8,12,13,26))
def stage(name,times,figures,shots):
    background=[]
    for tag,tex,b,draw in [('Lake','Lake',1,water),('Flecks','Brush',2,mist)]+figures:
        layer=name+tag
        bake(layer,times,draw)
        background.append((layer,tex,b,0,len(times)))
    project(name,len(times),background+shots)
stage('Crossing',range(start,end),[
    ('Reflection','Today',1,lambda m,t:mirrored(m,t,lambda p,k:actor(p,k,False))),
    ('Trace','Tomorrow',1,lambda m,t:mirrored(m,t,lambda p,k:actor(p,k,True))),
    ('Gleam','Brush',2,lightpool)],items)
stage('Delay',range(-14,44),[('Reflection','Today',1,lambda m,t:mirrored(m,t,hero))],left_items)
