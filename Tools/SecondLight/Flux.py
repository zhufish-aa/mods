"""Cyan travels up from the low side. The high, gold wave starts three ticks earlier."""
from Dance import *
blue=np.array([38,202,255])
green=np.array([63,255,212])
ice=np.array([213,255,250])
golden=np.array([255,141,34])
honey=np.array([255,204,76])
sun=np.array([255,248,192])
void=np.array([18,10,44])
def tone(g):return (golden,honey,sun) if g else (blue,green,ice)
def star(m,p,r,c,a,theta=0):
    m.card(0,p,2.6*r,2.6*r,0,c,.42*a)
    m.card(1,p,2*r,1.9*r,theta,c,a)
def flare(m,p,w,c,b,power,tilt):
    m.card(0,p,w*1.12,w*.88,0,c,power*.78)
    m.card(2,p,w*2.5,w*.15,tilt,c,power*.86)
    m.card(2,p,w*1.06,w*.09,tilt-1.27,b,power*.86)
    m.card(1,p,w*1.12,w*1.06,tilt+.29,b,power)
    m.card(11,p,w*.43,w*.43,0,b,power)
def spark(m,p,theta,long,width,c,a):
    m.card(3,p,long,width,theta,c,a)
def over(t,a,b,c,d):
    return phase(t,a,b)*(1-phase(t,c,d))
def mirror(m,g):
    if not g:return
    for i,raw in enumerate(m.v):
        v=np.frombuffer(raw,'<f4').copy().reshape(-1,15)
        v[:,0]*=-1
        m.v[i]=v.tobytes()

# Segments of the same broken dial lean together around a moving centre.
def spiral(m,t,g,lit):
    deep,h,white=tone(g)
    k=t+64-(13 if g else 0)
    f=phase(k,1,32)
    coal=phase(t,-31,-16)
    alive=over(k,0,11,63 if not g else 47,76 if not g else 61)
    if t>0:alive=1-phase(t,0,9)
    breathe=1-.39*phase(t,-17,-9)
    pull=phase(t,-28,-16)
    q=np.linspace(0,1,37)
    for j in range(3):
        phi=k*.067+.00115*min(k,46)**2+j*2.12
        u=q*(4.45+.62*j)
        a=phi+u+.52*sin(phase(t,-30,-15)*pi)+.27*j
        R=(32+46*f+6*cos(phi*.47+j)-16*pull)*(1-.33*q**4)
        x=R*cos(a)
        y=8+(16+13*(1-f))*sin(a)+x*(.38*cos(.041*k+j*1.9)*(1-pull)-.31*pull)+7*sin(2*a+j)+7*j-18*q*q
        fac=sin(pi*q)**.7*(.42+.58*q)*(.68+.32*sin(a+.42))*phase(k-j*4,0,10)*alive*breathe
        if not lit:
            path=1.8*q+j+.14*t
            m.strip(6,x,y,(10+9*q)*fac,deep,fac*.87,path[0])
            m.strip(7,x*1.04,y+4*fac,(17+15*q)*fac,h,.64*fac,-.11*t)
            continue
        m.strip(8,x,y,23*fac,deep,.56*fac)
        m.strip(4,x,y,5.8*fac+1,h,fac*1.7)
        m.strip(5,x,y-1.4*fac,1.26*fac+.16,white,fac*1.4)
        m.strip(15,x*(.98-.049*sin(2*a)),y+3.3*cos(a*1.5+j),1.13,deep,fac*.97)
        for n in range(3,36,3):
            v=fac[n]
            spark(m,(x[n]*1.08,y[n]-4),np.arctan2(y[n+1]-y[n],x[n+1]-x[n]),2+v*5,1.36,white,.94*v)
    if lit:
        for j in range(2):
            a=q*4.91+j*pi-.085*t
            r=60+12*j-12*pull
            x,y=r*cos(a),55+r*.134*sin(a)
            m.strip(4,x,y,3.6,h,sin(q*pi)**.75*alive*breathe*(.68+.28*cos(q*23+j)))
        m.card(0,(0,55),178,30,0,h,alive*.66*breathe)
    mirror(m,g)

rng=np.random.default_rng(166)
dust=rng.random((68,6))
def gather(m,t,g):
    deep,h,b=tone(g)
    # A few loose flecks are lifted first. The remaining ones accelerate into the grip.
    for i,(u,v,w,c,d,p) in enumerate(dust):
        if g and i%3==0:continue
        end=-38+26*u
        age=(t-end)/(17+20*v)+1
        if not 0<age<1:continue
        pull=1-age**2.1
        a=2*pi*w+.79*age
        x=(88*cos(a)+14*sin(age*4+p*5))*pull
        y=(-12-c*80+24*sin(a))*pull
        fade=over(age,0,.18,.82,1)*(.72+.28*sin(t*.33+p*5))
        m.card(0,(x,y),17+12*d,17+12*d,0,deep,fade*.68)
        spark(m,(x,y),np.arctan2(y,x),3+12*age**3,1.1+1.5*d,b,fade)
        if i%4==1:star(m,(x,y),7+11*d,b,fade,p+.016*t)
    pulse=over(t,-23,-16,-15,-8)
    charge=phase(t,-55,-20)
    flare(m,(0,0),20+24*charge+68*pulse,h,b,(.50+.48*pulse)*charge,-.11)
    mirror(m,g)

def arrival(m,t):
    power=over(t,-56,-43,-26,-14)
    split=over(t,10,18,21,32)*.58
    r=max(power,split)
    if r<.001:return
    q=np.linspace(0,1,34)
    for i in (-1,1):
        x=3*cos(5*q+t*.1)+(1-q)*i*(6+18*sin(pi*q)*r)
        y=52-118*q
        m.strip(6,x,y,33*sin(q*pi),golden,r*.43,-.07*t)
        m.strip(4,x,y,6*sin(q*pi),honey,r*.86)
    for j,(u,v,w,z,h,k) in enumerate(dust):
        dt=(t+58-u*9)/23 if t<0 else 1-(t-9-u*5)/16
        if not 0<dt<1:continue
        x=36*(v-.5)+((w-.5)*150+28*sin(dt*3+j))*(1-dt)
        y=-50+96*z+47*(1-dt)**1.5*(h-.6)
        f=sin(pi*dt)**.87*(1 if t<0 else .55)
        m.card(9,(x,y),3+11*h,1.5+2*k,dt*4+u*7,honey,f)
        if j%3==0:star(m,(x,y),11,sun,f,u*5)
    m.card(0,(0,-4),108,164,0,golden,.46*r)
def thread(m,t):
    # Two sets of ticks align in counter-rotation without a full clock face.
    for sign in (-1,1):
        deep,h,b=tone(sign>0)
        p=over(t,-39,-23,-4,6)
        for j in range(13):
            r=phase(t,-40+j*.74,-18+j*.14)
            x=sign*(9+j*6.8+12*(1-r))
            y=sign*(14+12*cos(j*.68+t*.07))*(1-r)+.16*x
            a=.21+sign*(1-r)*sin(j)*2
            m.card(3,(x,y),7 if j%3 else 14,1.14,a+pi/2,h,p*(.22+.66*r)*(.67+.33*cos(t*.19+j*.72)))
        m.card(2,(sign*28,sign*4.5),165,6,.16,deep,p*.5)
    star(m,(0,0),14,ice,over(t,-21,-16,-14,-8),-.62)
def rail(t,g,s,short=False):
    if short:
        u=phase(t,2,8)
        return 18+103*u+12*(1-s*s)+s*4,20*(1-2*u)+s*(10+10*sin(u*pi))
    u=unit((t-1)/9 if g else (t-4)/6)
    v=u**1.18 if g else 1-(1-u)**1.65
    x=(1 if g else -1)*128*(1-v)
    y=-28*(1-u)-9*sin(u*pi) if g else 24*(1-u)+14*sin(u*pi)
    h=(19 if g else 24)*(.40+.60*sin(pi*(.16+.74*u)))
    return x+(-1 if g else 1)*(10*(1-s*s)+s*(8 if g else 5))*(1-u)+s*1.9,y+s*h

def wave(m,t,g,lit,short=False):
    start,end=(2,8) if short else (1 if g else 4,10)
    if t<=start or t>=end+8:return
    deep,h,b=tone(g)
    step=1 if g else -1
    s=np.linspace(-1,1,59)
    x,y=rail(min(t,end),g,s,short)
    gain=over(t,start,start+2,end,end+6)
    if not short:
        # Fold both fronts inward for a beat before the split takes over.
        gain*=1-phase(t,9,12)
        if not gain:return
    f=(1-s*s)**.65*gain
    age=unit((t-start)/(end-start))
    width=(.6+.18*cos(10*s+.55*t)+.16*sin(21*s-t*.82)+.07*cos(54*s+.41*t))
    length=(36+74*age)*f*(.83+.17*cos(4*s+t*.52))
    # As the leading ridge closes, the outer panels overtake and break off.
    if not lit:
        v=np.linspace(0,1,13)[None,:]
        tail=length*width
        X=x[:,None]+step*(tail[:,None]*v+3*sin(12*s[:,None]+t*.38)*v*v)
        Y=y[:,None]+(step*12*s[:,None]+4*sin(9*s[:,None]-t*.61))*v+step*22*v*v
        shades=np.array([b,h,h,deep,deep,deep,deep,deep,deep,deep,deep,deep,deep])[None,:,:]
        a=unit(.34+.75*f[:,None])*(1-v**1.26)*gain
        m.grid(X,Y,.25+.25*v,.75+.25*(.5+.44*sin(s[:,None]*1.5-t*.24)),shades*(1-.76*v[:,:,None]),a)
        m.strip(13,x,y,17*f+1,void,1.0*gain,t*.1)
        m.strip(13,x,y,12*f+1,h,.95*gain,-t*.24)
    else:
        m.strip(8,x,y,37*f,deep,gain*.79)
        m.strip(4,x,y,12*f,h,gain)
        m.strip(5,x,y,2.5*f,b,gain)
    for j in range(9):
        u=np.linspace(0,1,29)
        p=5+6*j
        X=x[p]+step*length[p]*(.46+.61*sin(5.4*j+t*.37)**2)*u
        Y=y[p]+step*(.5-s[p])*(12*u**2)+12*sin(u*4+j*1.35-t*.55)*u+step*26*u**2
        w=sin(pi*u)**.61*(1-u*.72)*(1+.26*sin(17*u+t*.41+j))
        if not lit:
            m.strip(6,X,Y,w*(8+11*sin(j)**2),deep,gain,-t*.12+j)
            m.strip(14,X,Y,w*9,h,gain,t*.18+j)
        else:
            m.strip(5,X,Y-2*w,w*1.35,b,gain*.75)
            if j%2==0:m.strip(4,X,Y,w*11,h,gain*.72)
    if lit:
        star(m,(x[30],y[30]),36,b,.85*gain,.1)
        for j in range(18):
            f=(j*.618+t*.12)%1
            p=2+3*j
            a=sin(j*88)*f
            xx=x[p]+step*(19+61*cos(j*14)**2)*f
            yy=y[p]+23*a+step*12*f
            spark(m,(xx,yy),step*.34*cos(j),11+10*f,1.6,b,gain*sin(pi*f))

def strike(m,t,g,lit):
    if t<0 or t>=18:return
    deep,h,b=tone(g)
    start=0 if g else 3
    gain=over(t,start,start+3,9 if g else 12,15 if g else 18)
    if not gain:return
    u=np.linspace(0,1,53)
    ds=np.linspace(max(.0,t-(8 if g else 7)),t,len(u))
    ray=np.array([pt(float(i),g,1) for i in ds])
    q=np.array([pt(float(i),g,.36) for i in ds])
    x,y=ray.T
    w=sin(pi*u)**.56*gain
    if not lit:
        v=np.linspace(0,1,9)[None,:]
        a=ray[:,None,:]+(q-ray)[:,None,:]*v[:,:,None]*(.74+.2*sin(16*u[:,None,None]+t*.61))
        m.grid(a[:,:,0],a[:,:,1],.25+.248*v,.75+.248*u[:,None],h[None,None,:]*(1-v[:,:,None]*.84),w[:,None]*(1-v)**1.43)
        m.strip(6,x,y,w*29,deep,gain*.79,t*.33)
        m.strip(13,x,y,w*11,h,gain*.87,-t*.21)
    else:
        m.strip(8,x,y,44*w,deep,.72*gain)
        m.strip(4,x,y,11*w,h,gain)
        m.strip(5,x,y,2.3*w,b,gain)
        m.strip(15,1.06*x-.06*q[:,0],1.06*y-.06*q[:,1],.95*w,b,.93*gain)
        star(m,ray[-1],25,b,gain,t*.11)


def seam(s):return 17*s+4*sin(s*7.2),s*41-2*sin(s*5)
def fracture(m,t,lit):
    if not 8<t<25:return
    # The two cutting frames use the original seam. The glass opens behind it.
    length=phase(t,9,11)*(1-phase(t,19,24))
    open_gap=over(t,10,15,17,23)
    s=np.linspace(-1,1,65)
    x,y=seam(s*length)
    body=(1-s*s)**.72*length
    gap=body*(5+open_gap*(13+3*sin(16*s)+3*cos(27*s)))
    # The cyan slash rises first, the slower amber arc breaks across the lower edge.
    for sign in (1,-1):
        deep,h,b=tone(sign<0)
        tips=(((34,112,-39,10),(91,48,16,15),(85,86,-12,34)) if sign>0 else
              ((36,110,-40,11),(89,35,9,16),(84,81,-22,30)))
        for j,(reach,rise,curve,width) in enumerate(tips):
            f=t-10-(.55 if sign<0 else 0)-(.8,1.55,0)[j]
            if f<=0:continue
            fan=1-(1-unit(f/6))**3
            back=phase(f,8-j*.45,13-j*.5)
            a=over(f,0,2,5+j,11)
            if not a:continue
            drift=phase(f,1,10)
            u=np.linspace(0,1,35)
            bend=sin(pi*u)
            lift=fan*(1-back)
            # Follow the cut at the root, then curl the leading edge out into open space.
            px=sign*lift*((reach+21*drift)*u**1.62+curve*bend-20*u*(1-drift))
            py=-sign*lift*((rise-15*drift)*u+(13+5*j)*bend+9*u*(1-drift))
            shear=.58+.42*abs(sin(16*u+j+.15*t))
            w=width*a*bend**.83*shear
            cut=1-.96*phase(f,4.5,8)*phase(cos(24*u+5*j+1.7*sign),-.12,.5)
            edge=px-sign*w*.36
            ridge=py-sign*w*.24
            if not lit:
                m.strip(5,px,py,w*1.6,void,.94*a*cut)
                m.strip(6,px,py,w*1.32,deep,.91*a*cut,t*.14+j)
                v=np.array([-.54,-.39,-.26,.09,.49])[None,:]
                blade=np.array([deep,b,h,deep,void])[None,:,:]
                m.grid(px[:,None]+sign*w[:,None]*v,py[:,None]+sign*w[:,None]*v*.66,
                       .251+.236*(v+.55),.872+.11*sin(6*u[:,None]-t*.69+j),
                       blade,a*cut[:,None]*np.array([.24,.99,.95,.85,.53])[None,:])
                m.strip(13,edge,ridge,w*.15,b,a*cut)
            else:
                m.strip(8,edge,ridge,w*1.45,deep,.51*a*cut)
                m.strip(4,edge,ridge,w*.30,h,.98*a*cut)
                m.strip(5,edge,ridge,1.55*bend,b,.93*a*cut)
                m.strip(15,px+sign*w*.38,py+sign*w*.28,1.2*bend,h,.98*a*cut)
                if j==2:
                    m.strip(15,px-sign*w*.75,py-sign*w*.73,2.1*bend,b,.72*a*cut)
                    m.strip(4,px+sign*w*.19,py+sign*w*.15,w*.13,h,.81*a*cut)
    # An indigo slit preserves the hit location, even over a bright sky.
    if not lit:
        m.strip(5,x,y,4.7*gap,void,.96)
        m.strip(12,x,y,1.94*gap,void,.99)
    for sign in (1,-1):
        deep,h,b=tone(sign<0)
        rim=x+sign*gap
        if not lit:
            m.strip(6,rim,y,body*(16+9*open_gap),deep,.91,sign*t*.15)
            m.strip(13,rim,y,body*(4+open_gap*2),h,1)
        else:
            m.strip(8,rim,y,body*23,deep,.51)
            m.strip(4,rim,y,body*6,h,.79)
            m.strip(15,rim,y,body*1.8,b,.97)
    pulse=over(t,9,11,11,14)
    if not lit:
        m.strip(5,x,y,body*6,ice,1-open_gap)
    else:
        m.strip(4,x,y,body*(2+11*pulse),sun,.94)
        flare(m,(0,0),98,sun,ice,pulse*.63,-.19)
        m.card(2,(0,0),326,14,-.19,sun,pulse*.89)
    # Splinters shear away from the two lips, catch light as they turn, then fall back in.
    for j,(u,v,w,z,h,k) in enumerate(dust[:30]):
        d=1 if j%2 else -1
        f=(t-10-2*v)/(9+3*u)
        if not 0<f<1:continue
        deep,tint,b=tone(d<0)
        angle=-2.22+2.46*w+.51*f
        drift=rot(angle)*d
        r=(1-(1-f)**6)*(1-f**4)
        p=V(*seam(-d*.69*z))*length+drift*(28+64*k)*r
        life=over(f,0,.11,.57,1)
        span=(7+25*h)*life
        tilt=angle+(.5+v)*sin(f*5+j)*.62
        axis=rot(tilt)*span
        normal=side(axis)*(.10+.12*z)*cos(6*f+j)
        if not lit:
            # Two facets share a moving ridge. Edge-on pieces go dark as they turn.
            a=p-axis*.57
            c=p+axis*.43
            ridge=p+axis*(.22-z*.37)
            corners=np.array([[a,ridge-axis*.21-normal*.8,c],[a,ridge,c],[a,ridge+axis*.12+normal,c]])
            faces=np.array([[deep,void,tint],[tint,b,b],[void,deep,b]])
            m.grid(*corners.transpose(2,0,1),.126,.876,faces,life*.9)
        else:
            spark(m,p,tilt,span*.99,1.4,b,life*(.66+.34*sin(t*1.54+j)))
            if j%5==1:star(m,p,10,b,life*.9,tilt)
            if j%3==1:
                m.card(0,p,span*1.45,span,tilt,deep,life*.41)

def reverse(m,t):
    # Hot splinters run ahead of the broken glass. Their tails catch up on recall.
    for j,(u,v,w,z,h,k) in enumerate(dust[30:]):
        sign=1 if j%2 else -1
        deep,hue,b=tone(sign<0)
        f=(t-10-2*w)/(10+3*u)
        if not 0<f<1:continue
        age=np.linspace(max(0,f-.20),f,10)
        radius=(30+85*z)*(1-(1-age)**5)*(1-age**4)
        theta=-2.77+3.27*v+age*.65
        x=sign*cos(theta)*radius
        y=sign*sin(theta)*radius
        power=over(f,0,.09,.67,1)
        m.strip(15,x,y,(1+2.44*k)*sin(np.linspace(0,pi,10)),hue,power*(.5+.5*abs(2*f-1)))
        spark(m,(x[-1],y[-1]),theta[-1]+f*1.2,4+10*k,1.68,b,power)
        if j%5==0:star(m,(x[-1],y[-1]),10+6*z,b,power*.85,theta[-1])
    catch=over(t,19,22,22,25)
    if catch:
        m.card(2,(0,0),145,7,-.19,ice,catch)
        star(m,(0,0),23,sun,catch,-.19)
