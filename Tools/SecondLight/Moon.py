"""The drowned arcade. Preview stage only, no backdrop shipped in the mod."""
from Flux import *
import resvg_py
from random import Random
def lake():
    rng=Random(47)
    pick=rng.uniform
    svg=['''<svg xmlns="http://www.w3.org/2000/svg" width="2048" height="1152" viewBox="-250 -140.625 500 281.25">
    <defs>
    <linearGradient id="night" x1="0" x2="0" y1="0" y2="1">
    <stop stop-color="#070e25"/><stop offset=".58" stop-color="#203455"/><stop offset="1" stop-color="#487185"/>
    </linearGradient>
    <linearGradient id="sea" x1="0" x2="0" y1="0" y2="1">
    <stop stop-color="#2a475b"/><stop offset=".32" stop-color="#14273d"/><stop offset="1" stop-color="#070f20"/>
    </linearGradient>
    <radialGradient id="haze"><stop stop-color="#c4fffa" stop-opacity=".32"/><stop offset=".45" stop-color="#6babca" stop-opacity=".17"/><stop offset="1" stop-color="#385b9b" stop-opacity="0"/></radialGradient>
    <radialGradient id="shade"><stop offset=".4" stop-color="#05091b" stop-opacity="0"/><stop offset="1" stop-color="#05091b" stop-opacity=".68"/></radialGradient></defs>
    <path fill="url(#night)" d="M-250 -141H250V32H-250Z"/>
    <circle fill="url(#haze)" cx="-13" cy="-89" r="116"/>''']
    add=svg.append
    for i in range(360):
        x,y=pick(-249,249),pick(-140,-10)
        add(f'<circle cx="{x}" cy="{y}" r="{pick(.065,.34)}" fill="#caf5ff" opacity="{pick(.12,.7)}"/>')
    add('''<path fill="#c5f5ef" d="M-6 -109 A22 22 0 1 0 4 -76 A20 20 0 1 1 -6 -109"/>
    <circle cx="-13" cy="-89" r="25" stroke="#9cd0dc" fill="none" stroke-width=".24" opacity=".52"/>''')
    for j in range(30):
        x,y=pick(-260,250),pick(-125,5)
        add(f'<g opacity="{pick(.07,.23)}" fill="#192644">')
        for n in range(16):
            add(f'<ellipse cx="{x+n*4}" cy="{y-n*.38+pick(-2,2)}" rx="{pick(4,39)}" ry="{pick(.18,2.3)}"/>')
        add('</g>')
    for layer,color in enumerate(('314b63','203753','162943')):
        xx=np.arange(-260,261,1)
        y=7+layer*7-np.abs(xx)*.16
        for n in (51,26,8,3,1):
            y+=np.interp(xx,xx[::n],np.array([pick(-1,1) for x in xx[::n]]))*n**.68
        line=' '.join(f'{x},{a:.1f}' for x,a in zip(xx,y))
        add(f'<polygon points="-260,36 {line} 260,36" fill="#{color}"/>')
        if layer==0:
            for j in range(43):
                x=rng.choice([-1,1])*pick(49,198)
                w=pick(1.2,5)
                h=pick(24,42)+abs(x)*.14
                add(f'<path fill="#314b63" d="M{x-w} 23v-{h}l{w} -{3*w} {w} {3*w}V23Z"/>')
    for side in (-1,1):
        add(f'<g transform="scale({side},1)">')
        for j in range(4):
            x=159+j*39;y=-38-j*6
            add(f'<path fill="#112039" d="M{x} 33V{y}h42V33h-6V{y+29}q-13-30-29 0V33Z"/>')
        add('''<path fill="#0b172e" d="M188 39V-72Q184-129 96-146H260V39H236V-64Q217-108 201-64V39Z"/>
        <path fill="none" stroke="#1e334d" stroke-width="1" d="M187 39V-72Q183-129 95-146M184 39V-72Q180-126 93-143"/>
        <path fill="#15243e" d="M184-80h22v5H184zM182-75h25v2h-25zM182 12h22v4h-22zM178 16h28v24h-28Z"/>''')
        for j in range(9):
            x=pick(134,236);y=-143+max(0,x-140)*.45
            d=pick(15,64)
            add(f'<path fill="none" stroke="#07162b" stroke-width=".64" d="M{x} {y}q-9 18 0 {d}"/>')
            for i in range(int(d/4)):
                a=i*4/d;u=x-18*a*(1-a)
                add(f'<path fill="#0b1c32" d="M{u} {y+i*4}l{pick(-5,5)} 5 -1 -4Z"/>')
        add('</g>')
    add('<path fill="url(#sea)" d="M-250 27H250V142H-250Z"/>')
    for j in range(2300):
        v=pick(0,1)**1.7
        y=27+114*v
        x=pick(-250,250) if j%3 else rng.gauss(-13,12+v*26)
        c='93cdd9' if abs(x+13)<14+v*29 and j%3==0 else '517c9c' if j%2 else '060d1b'
        add(f'<path fill="#{c}" opacity="{pick(.02,.29)}" d="M{x} {y}l{pick(1,36)*(.25+v)} {pick(-.42,.42)} -3 {(.2+v)*pick(.08,.7)}Z"/>')
    add('<ellipse fill="url(#shade)" rx="354" ry="205"/></svg>')
    (root/'Texture/Lake.png').write_bytes(resvg_py.svg_to_bytes(svg_string=''.join(svg)))

def water(m,t):
    u=np.linspace(0,1,17)[None,:]
    v=np.r_[0,np.linspace(.596,1,37)][:,None]
    ripple=unit((v-.596)*3)
    m.grid(500*u-250,281.25*v-140.625,u+.011*ripple*sin(v*383+.075*t+u*12),
           v+.006*ripple*cos(151*v-.09*t+u*9))
def mist(m,t):
    for j,(u,v,w,x,p,q) in enumerate(dust[:72]):
        r=1.2+2*p
        i=(w+t*.0025)%1
        a=.11+.6*(sin(w*19+t*.046)*.5+.5)**3
        m.card(9,(v*504-252-29*i+6*cos(i*9+q),208*i-143),r,r*.43,j+t*.06,ice if j%3 else honey,a)
    for j in range(35):
        f=(j*.723+.0045*t)%1
        m.card(2,(-13+sin(14*j)*f*45,29+103*f),6+36*f,.6+2*f,.01,ice,.41*sin(f*pi)**2)
def mirrored(m,t,draw):
    draw(m,t)
    for i,raw in enumerate(m.v):
        z=np.frombuffer(raw,dtype='<f4').copy().reshape(-1,15)
        d=unit((z[:,1]+.56)/1.28)
        z[:,0]+=sin(102*d+.12*t)*(.01+.05*d)
        z[:,1]=-.564-.70*(z[:,1]+.56)
        color=z.view('u1')
        color[:,59]=np.rint(color[:,59]*(.54-.40*d))
        m.v[i]=z.tobytes()
