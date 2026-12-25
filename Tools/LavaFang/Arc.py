"""Lava Fang | 60 Hz, +X forward, +Y up. Effekseer model coordinates are metres/100 pixels."""
from pathlib import Path
from struct import pack
from xml.etree import ElementTree as ET
import shutil
import numpy as np
from numpy import pi, sin, cos, clip

repo = Path(__file__).resolve().parents[2]
project = repo/'Output/LavaFang'
for folder in ('Model','Material','Texture'):
    (project/folder).mkdir(parents=True, exist_ok=True)
for texture in ('Glaze.png','Bias.png'):
    shutil.copyfile(repo/'Aftertides/Assets/Ossuary'/texture, project/'Texture'/texture)
shutil.copyfile(Path(__file__).with_name('Rill.efkmat'), project/'Material/Rill.efkmat')


def ease(t):
    u = clip(t,0,1)
    return u*u*(3-2*u)


def grid(x,y,colors,alpha,uv=None):
    x,y = np.broadcast_arrays(x,y)
    rows,cols = x.shape
    v = np.zeros((rows,cols,15),'<f4')
    v[...,0],v[...,1] = x*.01,y*.01
    v[...,5],v[...,7],v[...,9] = 1,1,1
    if uv is not None:
        v[...,12],v[...,13] = uv
    tint = v.view('u1')
    tint[...,56:59] = colors
    tint[...,59] = np.rint(clip(alpha,0,1)*255)
    ix = np.arange(v.shape[0]*cols).reshape(rows,cols)[:-1,:-1].reshape(-1,1)
    return v.reshape(-1,15), ix + [0,cols,cols+1,0,cols+1,1]


def model(name, count, draw):
    with (project/'Model'/(name+'.efkmodel')).open('wb') as file:
        file.write(pack('<ifii',5,1.,1,count))
        for t in range(count):
            vertices,faces,base = [],[],0
            for v,ix in draw(t):
                vertices.append(v)
                faces.append(ix+base)
                base += len(v)
            triangles = np.concatenate(faces).astype('<i4')
            file.write(pack('<i',base)+np.concatenate(vertices).tobytes())
            file.write(pack('<i',triangles.size//3)+triangles.tobytes())


def effect(name, count, layers):
    doc = ET.Element('EffekseerProject')
    root = ET.SubElement(doc,'Root')
    ET.SubElement(root,'Name').text = 'Root'
    children = ET.SubElement(root,'Children')
    for key,draw,blend in layers:
        model(key,count,draw)
        mat = '<Material>128</Material><MaterialFile><Path>Material/Rill.efkmat</Path></MaterialFile>' if blend=='flow' else ''
        children.append(ET.fromstring(f"""<Node><Name>{key}</Name><IsRendered>True</IsRendered>
        <CommonValues><Life><Center>{count}</Center><Max>{count}</Max><Min>{count}</Min></Life><Generation/></CommonValues>
        <RendererCommonValues><ZTest>False</ZTest><ZWrite>False</ZWrite>{mat}<AlphaBlend>{2 if blend=='add' else 1}</AlphaBlend></RendererCommonValues>
        <DrawingValues><Type>5</Type><Model><Model>Model/{key}.efkmodel</Model><Culling>2</Culling></Model></DrawingValues>
        <Children/></Node>"""))
    for k,v in dict(ToolVersion='1.80.8',Version=3,StartFrame=0,EndFrame=count,IsLoop=True).items():
        ET.SubElement(doc,k).text = str(v)
    ET.indent(doc)
    ET.ElementTree(doc).write(project/(name+'.efkproj'),encoding='utf-8',xml_declaration=True)


# One side of a tapering, curved brush stroke. UVs run along its length.
def stroke(x,y,width,colors,alpha):
    dx,dy = np.gradient(x),np.gradient(y)
    radius = np.asarray(width) / np.maximum(2*np.hypot(dx,dy),.001)
    v = np.linspace(-1,1,len(colors))[None,:]
    return grid(x[:,None]-(dy*radius)[:,None]*v, y[:,None]+(dx*radius)[:,None]*v,
                colors,np.asarray(alpha)[:,None] if np.ndim(alpha)==1 else alpha,
                (np.linspace(0,1,len(x))[:,None],v*.46+.5))


# Adapt the supplied Undertow winding and gathering to Lava Fang's 48-tick charge.
# A 32-tick orbit follows the single burst, so a long hold never replays it.
def vortex(t):
    s = np.linspace(0,1,79)
    wind = ease(t/44)
    ramp = min(t,48)
    spin = ramp*(.079+.0014*ramp) + (t-ramp)*pi/16
    for j in range(3):
        phase = t*pi/16+j
        a = spin+2.13*j+4.98*(s-1)+.10*sin(phase)
        radius = (82+7*sin(phase))*(.53+.47*ease(t/20))*(1-.23*ease((t-46)/10))
        slope = -.37*sin(.04*t+j*1.73)*(1-wind)-.29*wind
        x = radius*cos(a)
        y = 5+(24-12*wind)*sin(a)+x*slope+4*sin(2*a+j)+8*cos(j*1.3)
        fade = ease((t-j*4)/11)*ease(s*2.3)*ease((1-s)*8)
        a_gain = fade*(.76+.24*cos(2*a+2*phase))*(1-.37*ease((t-48)/8))
        yield x,y,a,s,a_gain


def wind(t):
    for x,y,a,s,gain in vortex(t):
        width = (10+16*s)*(.7+.26*cos(3*a)+.10*cos(9*a-2*pi*t/32))
        yield stroke(x,y,width,[(95,14,42),(168,20,35),(241,50,15),(255,130,24),(244,52,15),(168,20,35),(95,14,42)],
                     gain[:,None]*[0,.14,.36,.75,.35,.13,0])


def flarelines(t):
    for j,(x,y,a,s,gain) in enumerate(vortex(t)):
        yield stroke(x,y,2.4+2.9*s,[(255,58,12),(255,230,137),(255,108,22)],gain[:,None]*[0,1,.08])
        yield stroke(x,y+2.6*cos(a*1.7+j),2.2,[(255,104,29),(255,215,132),(255,95,18)],gain[:,None]*[0,.91,0])
        if j!=1:
            yield stroke(x,y-4.6*cos(a*.72+j),1.6,[(254,70,12),(255,144,24)],.66*gain)


def ground(t):
    s = np.linspace(0,1,67)
    wave = ease((t-46)/6)*(1-ease((t-52)/4))
    for j in range(3):
        a = 4.7*s+2.34*j-t*pi/16
        r = 61+8*j+5*cos(t*pi/16+j)+wave*(18+6*j)
        y = -20+.17*r*sin(a)+.5*cos(3*a+j+t*pi/16)
        strength = ease((t-3*j)/9)*(1-.52*ease((t-22)/27))
        alpha = strength*(.72+.27*cos(19*s+j+t*pi/16))*sin(pi*s)**.54
        yield stroke(r*cos(a),y,2.8+1.4*sin(pi*s),[(234,44,7),(255,167,46),(241,61,14)],alpha[:,None]*[0,.88,0])


def embers(t):
    # Warm reflected light below the orbit, with a thin layer of airborne cinders.
    s = np.linspace(-1,1,13)
    yield grid(s[:,None]*110,-20+s*32,(254,58,9),ease(t/35)*.49*clip(1-np.hypot(s[:,None],s),0,1)**1.6)
    for i in range(12):
        f = (t/32+.618*i)%1
        x = (77-24*f)*sin(2.4*i+.61*f)
        y = -18+f*(38+24*(1+cos(i*4)))
        yield stroke(x+np.array([0,1.2,1.6]),y+np.array([0,3,5]),[0,2.2,0],
                     [(245,62,8),(255,210,100)],.84*ease(t/15)*sin(pi*f))


# Kindle is centred just above the grip. Stars arrive in staggered groups.
rng = np.random.default_rng(426)
stars = [(end-span,span,rng.uniform(68,135),rng.uniform(0,2*pi),rng.uniform(6,114),rng.uniform(0,2*pi))
         for end,span in zip(rng.uniform(29,53,74),rng.uniform(14,26,74))]


def motes(t):
    p = np.array([-1,-.35,0,.35,1])
    # A small inward drift continues after the big shower is over.
    for i in range(5):
        f = (t/32+i*.618)%1
        a = 2.4*i+f
        r = (1-f)**1.4*44+p*4
        yield stroke(r*cos(a),r*sin(a),[0,1,2,1,0],[(255,96,14),(255,239,133)],ease(t/20)*sin(pi*f))
    ring = np.linspace(0,2*pi,11)[:,None]
    halo = np.array([0,2,4.7,8,12])
    for i,(born,span,radius,angle,height,phase) in enumerate(stars):
        age = (t-born)/span
        if not 0<age<1:
            continue
        left = 1-age**1.86
        a = angle+.89*age+.12*sin(phase+4*age)
        x = (radius*cos(a)+15*sin(phase+4*age))*left
        y = (height+13*sin(a))*left
        pulse = .62+.38*cos(phase+t*.24)
        gain = ease(age*5)*ease((1-age)*14)*(.68+.32*pulse)
        yield grid(x+halo*cos(ring),y+halo*sin(ring),(255,81,10),gain*np.array([.65,.49,.21,.05,0]))
        length = (2+8*age**3)*p
        angle = np.arctan2(y,x)
        yield stroke(x+length*cos(angle),y+length*sin(angle),[0,2.1,3.1,2.1,0],
                     [(255,116,17),(255,253,203),(255,160,62)],gain*np.array([[.12,1,.12]]))
        if i%4==0:
            for a in (phase+t*.015,phase+t*.015+pi/2):
                s = p*13*pulse
                yield stroke(x+s*cos(a),y+s*sin(a),[0,1.3,2,1.3,0],
                             [(255,155,53),(255,242,170)],gain*np.array([0,.6,1,.6,0]))


def kindle(t):
    s = np.linspace(-1,1,17)
    heat = ease(t/37)
    r = np.hypot(s[:,None],s)
    yield grid(s[:,None]*38,s*36,(247,68,12),heat*.69*np.exp(-7*r*r))


def veins(t):
    s = np.array([-1,-.72,-.44,-.21,-.10,-.045,0,.045,.10,.21,.44,.72,1])
    v = np.array([-1,-.25,-.08,0,.08,.25,1])
    power = ease((t-11)/25)
    burst = ease((t-43)/5)*(1-ease((t-48)/8))
    spin = .34-min(t,48)*.016+.12*sin(t*pi/16)
    for a,length,shine in ((.104,63+114*burst,.80),(-.96,48+50*burst,.56),(spin,56,.55),(spin+pi/2,58,.55)):
        x = s[:,None]*length
        y = (10+6*burst)*v
        glow = (1-abs(s[:,None]))**1.6*[0,.12,.57,1,.57,.12,0]
        yield grid(x*cos(a)-y*sin(a),y*cos(a)+x*sin(a),(255,224,141),glow*power*(shine+.55*burst))


def point(t):
    s = np.linspace(-1,1,21)
    flare = ease((t-43)/5)*(1-ease((t-48)/8))
    power = ease((t-3)/38)*(1-.28*ease((t-49)/7))
    for radius,color,gain in ((74+42*flare,(255,61,7),.54),(35+18*flare,(255,142,29),.93),
                              (12+17*flare,(255,242,182),1)):
        yield grid(radius*s[:,None],radius*s,color,power*(gain+.26*flare)*np.exp(-5*(s[:,None]**2+s**2)))


def arc(t):
    start,end = clip((t-7)/9,0,1),clip((t-1)/6,0,1)
    s = np.linspace(0,1,69)[:,None]
    u = start+(end-start)*s
    x = (72+128*ease((t-2)/8))*sin(pi*u)-62*(1-ease((t-1)/2))
    y = 102*cos(pi*u)-18*(1-ease((t-1)/2))
    volume = sin(pi*s)**.63*ease((t-1)/3)
    # After contact the thin areas tear first. The remaining islands keep moving.
    tear = sin(41*u-t*.65)+.53*sin(86*u+.42*t)+.29*sin(131*u)
    keep = ease((16-t+tear*2.3)/5)
    return x,y,u,volume,keep


def mantle(frame):
    t = frame+1
    x,y,u,w,keep = arc(t)
    v = np.array([-1,-.74,-.39,-.15,0,.13,.23])[None,:]
    fray = sin(36*u-t*.71)+.44*sin(117*u+.3*t)
    depth = w*(42+21*ease((t-4)/4)+12*fray)
    X = x + depth*v*(.5+.5*keep)
    Y = y + v*w*(19*sin(7*u+t*.21)+5*fray)
    # Opaque garnet folds and a translucent, torn inner edge.
    yield grid(X,Y,[(70,12,42),(113,16,39),(198,27,23),(252,61,14),(255,144,27),
                    (255,83,13),(113,17,27)],keep*np.array([0,.64,.93,1,1,.8,0]))


def streaks(frame):
    t = frame+1
    x,y,u,w,keep = arc(t)
    v = np.linspace(-1,0,9)[None,:]
    depth = 53+10*cos(28*u-t*.55)
    yield grid(x+w*(depth*v+4), y+w*v*(17*sin(7*u+t*.21)+5*cos(23*u-t*.61)),
               [(180,29,23),(240,50,17),(255,63,15),(255,95,12),(255,119,12),(255,160,21),
                (255,218,92),(255,242,151),(255,109,19)],
               keep*(1+v)**.72,(1.38*u-t*.072,v*.9+.94))


def tongues(frame):
    t=frame+1
    s=np.linspace(0,1,22)
    for i in range(12):
        age=t-2-i*.45
        u=.105+i*.065+.011*age
        side=1 if i%3 else -1
        r=(72+128*ease((t-2)/8))
        base=r*sin(pi*u)-4
        length=(33+73*(.5+.5*sin(8.6*i)))*ease(age/4)
        x=base-length*s+7*sin(pi*s)*sin(6*s+i+.38*t)
        y=102*cos(pi*u)+side*(9*sin(pi*s)*sin(i+6*s+.48*t)+s*s*(12+9*sin(i*4)))
        shred=sin(16*s-t*.7+i)+.56*cos(32*s+t*.67+i)
        width=(16+11*(.5+.5*cos(i*11.2)))*sin(pi*s)**.66*(1-s*.9)*(1+.31*shred)
        strength=ease(age/2)*(1-ease((age-3.5)/6))*(1-.48*s)*ease(2.3-age*.2+.7*shred)
        yield stroke(x,y,width,[(98,18,32),(172,24,15),(255,104,11),(246,55,8),(132,15,36)],strength)
        yield stroke(x,y+width*.26,width*.09,[(252,84,13),(255,211,74)],strength*.89)


def edge(frame):
    t = frame+1
    x,y,u,w,keep = arc(t)
    # A narrow hot edge, interrupted secondary glints and a larger dim penumbra.
    for offset,width,alpha in [(1,30,.32),(2,7,1),(9,1.5,.82),(-14,2,.88)]:
        v = np.linspace(-1,1,5)[None,:]
        gain = keep*alpha
        if offset not in (1,2):
            gain = gain*ease(1.6*sin(20*u+t*.71+offset))
        yield grid(x+w*(offset+width*v),y,
                   [(240,54,17),(255,98,12),(255,247,179),(255,155,24),(244,60,9)],
                   gain*np.array([0,.36,1,.38,0]))


def splinters(frame):
    t=frame+1
    s=np.linspace(0,1,5)
    for j in range(43):
        born=4+j%7
        age=max(0,t-born)
        u=.19+.53*((.618*j)%1)
        r=72+128*ease((born-2)/8)
        vx=(9+21*(.5+.5*cos(43*j)))*(.65 if born>7 else 1)
        vy=-18*cos(pi*u)+6.5*sin(3*j)
        dt=age-s*min(age,1.3+.7*cos(6.8*j))
        x=r*sin(pi*u)+vx*dt
        y=102*cos(pi*u)-vy*dt-.22*dt*dt
        width=(1.4+2.7*(j%3)/2)*np.array([.2,1,.74,.45,0])
        yield stroke(x,y,width,[(251,74,17),(255,226,111),(248,99,12)],
                     (1-ease(age/(6+j%8)))*(1-.75*s))


effect('Backdraft',88,[('Wind',wind,'solid'),('GoldThreads',flarelines,'add'),
                       ('Ground',ground,'add'),('Embers',embers,'add')])
effect('Kindle',88,[('Wick',kindle,'solid'),('Veins',veins,'add'),
                    ('Inward',motes,'add'),('FullHeat',point,'add')])
effect('LavaFang',22,[('Mantle',mantle,'solid'),('Striation',streaks,'flow'),
                      ('FlameTips',tongues,'solid'),('GoldEdge',edge,'add'),('Cinders',splinters,'add')])
