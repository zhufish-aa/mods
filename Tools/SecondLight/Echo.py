from Flux import *
def angle(t,old):
    begin=12 if old else 4
    initial=1.39 if old else 1.18
    finish=-1.23 if old else -1.22
    if t<begin:return initial if old else .74+.44*phase(t,0,4)
    return key(t,(begin,initial),(begin+5,finish),(21,-.54))

def arc(m,t,old,lit):
    a=12 if old else 4
    r=100 if old else 83
    front=angle(min(t,a+5),old)
    if t<=a or t>=a+10:return
    deep,h,c=tone(old)
    life=over(t,a,a+2,a+5,a+9)
    u=np.linspace(0,1,56)
    theta=np.linspace(angle(max(a,t-5.4),old),front,len(u))
    w=life*sin(u*pi)**.64
    x,y=r*cos(theta),r*sin(theta)
    if not lit:
        v=np.linspace(0,1,10)[None,:]
        width=(38 if old else 48)*w*(1+.19*sin(27*u+t*.71)+.13*sin(13*u-t*.51))
        rho=r-v*width[:,None]
        shade=h[None,None,:]*(1-v[:,:,None]*.82)
        m.grid(rho*cos(theta[:,None]),rho*sin(theta[:,None]),.251+.248*v,
               .752+.244*(.5+.49*cos(u[:,None]*2.7+t*.28)),shade,w[:,None]*(1-v)**1.2)
        m.strip(6,x,y,22*w,deep,.79*life,t*.32)
        m.strip(5,x,y,6*w,h,life)
    else:
        m.strip(8,x,y,32*w,deep,.64*life)
        m.strip(4,x,y,9*w,h,life)
        m.strip(5,x,y,2*w,c,life)
        for i in range(3):
            d=r+(4+6*i)*sin(u*pi)*cos(4*u+i+.32*t)
            m.strip(15,d*cos(theta),d*sin(theta),1.52*w,c,.85*life)
        star(m,(x[-1],y[-1]),26,c,life,front)
        for j in range(12):
            at=(j*.618+t*.075)%1
            rad=r+at*(8+8*sin(13*j))
            b=theta[2+j*4]
            spark(m,rot(b)*rad,b-pi/2+.37,3+9*at,1.4,h,life*(1-at))
def arm(m,t):
    power=over(t,10,13,17,21)
    if not power:return
    a=angle(t,True)
    wrist=V(0,0)
    sh=V(-20,-8)
    elbow=joint(sh,wrist,14,12,1)
    for n,p,q in ((2,sh,elbow),(3,elbow,wrist)):
        m.card(n,p,13,np.linalg.norm(q-p)*1.25,delta(p,q)-pi/2,a=.85*power,pivot=(100,15))
    m.card(12,sh,14,15,a=.68*power)
    m.card(7,wrist,126,98,a,pivot=(39,100),c=sun,a=.88*power)
    m.card(11,wrist,10,10,a,a=power)
def old_dust(m,t):
    if t<7:return
    glow=over(t,7,10,13,17)
    m.card(2,(54,-3),66,8,-.31,honey,glow)
    star(m,(55,-3),12,honey,glow,.31)
    for i,(v,w,z,q,l,k) in enumerate(dust[:23]):
        f=(t-11-4*v)/6
        if not 0<f<1:continue
        u=2.0*w-1
        m.card(9,rot(u)*(75+32*z*f),6+l*6,3,u+f*4,sun if i%2 else honey,sin(f*pi))
def contact(m,t,which):
    h,b=(blue,ice) if which==0 else (golden,sun) if which==1 else (ice,sun)
    power=(1-unit(t/8))**2
    flare(m,(0,0),27 if which==2 else 32,h,b,power*.76,-.32)
    for j,(u,v,w,x,p,q) in enumerate(dust[:19 if which==2 else 12]):
        f=t/(5+v*5)
        if f>=1:continue
        a=2*pi*w
        r=4+u*28*(1-(1-f)**2)
        spark(m,rot(a)*r,a,1+(1-f)*11,1.3+x*1.8,b if j%3==0 else h,1-f)

def off(m,t):
    for j,(u,v,w,x,p,q) in enumerate(dust[:18]):
        f=t/15
        m.card(9,((u-.5)*34*(1-f),v*40-19-27*f),5+6*w,2.3,t*.28+j,honey,(1-f)**2)
def sweep(m,t,short):
    if not 2<t<15:return
    def swing(f):
        if short:return 1.38-2.46*phase(f,2,8)+.55*phase(f,9,16)
        return key(f,(0,2.40),(4,1.22),(9,-1.14),(24,-.44))
    u=np.linspace(0,1,49)
    a=np.linspace(swing(max(0,t-5)),swing(min(t,8 if short else 9)),len(u))
    w=over(t,2,5,9,14)*sin(pi*u)**.64
    x,y=74*cos(a),74*sin(a)
    m.strip(6,x,y,w*24,blue,.85*w,t*.31)
    m.strip(4,x,y,w*9,green,w)
    m.strip(5,x,y,w*2,ice,w)
