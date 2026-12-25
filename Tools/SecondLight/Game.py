"""Generate the local-coordinate Effekseer takes, then pack v5 meshes for TideFX.Prism."""
from Echo import *
from PIL import Image
from struct import unpack
import sys
target=Path(sys.argv[1]).resolve()/'Assets'
assert (target/'SandGlass').is_dir()
# FNA applies source alpha again in its additive pass. Encode its square root once.
ink=Image.open(root/'Texture/Brush.png').convert('RGBA')
light=np.array(ink)
light[:,:,3]=np.rint(np.sqrt(255.*light[:,:,3]))
page=Image.new('RGBA',(3072,3072))
page.paste(ink,(0,0))
page.paste(Image.fromarray(light),(1536,0))
page.paste(Image.open(root/'Texture/Tomorrow.png').resize((1536,1536),Image.Resampling.LANCZOS),(0,1536))
page.save(target/'SandGlass/SecondLight.png')

def local(m,t,draw,dx,dy=0,scale=1):
    draw(m,t)
    for i,raw in enumerate(m.v):
        v=np.frombuffer(raw,dtype='<f4').copy().reshape(-1,15)
        v[:,0]=(v[:,0]+dx*.01)*scale
        v[:,1]=(v[:,1]-dy*.01)*scale
        m.v[i]=v.tobytes()

def phantom(m,t):
    local(m,t,lambda p,k:actor(p,k,True),-128,0,.51)
def silhouette(m,t):
    local(m,t,arrival,0,0,.55)
    m.card(0,(0,-6),70,92,0,honey,.24*future(t))
def front(m,t):
    for g in (True,False):wave(m,t,g,False)
    fracture(m,t,False)
def flank(m,t):
    for g in (True,False):wave(m,t,g,True)
def bridge(m,t):local(m,t,thread,128)
def cast(m,t,lit):
    local(m,t,lambda page,step:spiral(page,step,False,lit),0,-24,.83)
def far_cast(m,t,lit):
    local(m,t,lambda page,step:spiral(page,step,True,lit),0,-14,.61)
def make(name,times,*parts):
    items=[]
    stream=[]
    for j,(mode,draw) in enumerate(parts):
        tag=name+str(j+1)
        tex='Tomorrow' if mode=='actor' else 'Brush'
        blend=2 if mode=='add' else 1
        bake(tag,times,draw)
        items.append((tag,tex,blend,0,len(times)))
        with (root/'Model'/(tag+'.efkmodel')).open('rb') as f:
            assert unpack('<ifii',f.read(16))==(5,1.,1,len(times))
            frames=[]
            for t in times:
                n,=unpack('<i',f.read(4))
                v=np.frombuffer(f.read(n*60),'<f4').reshape(n,15)
                ntri,=unpack('<i',f.read(4))
                ix=np.frombuffer(f.read(12*ntri),'<i4')
                raw=np.empty((n,6),'<i2')
                raw[:,:2]=np.rint(v[:,:2]*[800,-800])
                offset=[4.5 if blend==2 else 4,.5 if mode=='actor' else 0]
                raw[:,2:4]=np.rint((v[:,12:14]*.5+offset)*4096)
                raw.view('u1')[:,8:]=v.view('u1')[:,56:]
                if blend==2:
                    a=raw.view('u1')[:,11]
                    a[:]=np.rint(np.sqrt(255.*a))
                frames.append((raw,ix))
            stream.append((blend,frames))
    project('SG_'+name,len(times),items)
    with (target/'Ossuary'/('SG_'+name+'.mesh')).open('wb') as f:
        f.write(pack('<ii',-2,len(times)))
        for k in range(len(times)):
            for mode in (1,2):
                v=[];ix=[];count=0
                for b,layers in stream:
                    if mode!=b:continue
                    raw,ind=layers[k]
                    v.append(raw.tobytes())
                    ix.append((ind+count).astype('<u2').tobytes())
                    count+=len(raw)
                assert count<32768
                tri=b''.join(ix)
                f.write(pack('<ii',count,len(tri)//2)+b''.join(v)+tri)
    print(name,len(times))

primary=range(1,22)
full=range(1,25)
short=range(1,17)
hold=list(range(-63,1))+[-4+4*cos(j*pi/12) for j in range(24)]
make('Present',primary,('ink',lambda m,t:arc(m,t,False,False)),('add',lambda m,t:arc(m,t,False,True)))
make('Past',primary,('actor',arm),('ink',lambda m,t:arc(m,t,True,False)),('add',lambda m,t:arc(m,t,True,True)))
make('PastGrain',primary,('add',old_dust))
make('Omen',hold,('ink',lambda m,t:far_cast(m,t,False)),('actor',phantom),('add',silhouette),('add',lambda m,t:far_cast(m,t,True)))
make('Align',hold,('add',bridge))
make('Wind',hold,('ink',lambda m,t:cast(m,t,False)),('add',lambda m,t:cast(m,t,True)))
make('Grip',hold,('add',lambda m,t:gather(m,t,False)))
make('After',full,('add',lambda m,t:sweep(m,t,False)))
make('Cross',full,('ink',lambda m,t:local(m,t,front,128)),('add',lambda m,t:local(m,t,flank,128)))
make('Future',full,('actor',phantom),('add',silhouette),('add',lambda m,t:local(m,t,lambda p,k:strike(p,k,True,True),-128,0,.51)))
make('White',full,('add',lambda m,t:local(m,t,lambda p,k:fracture(p,k,True),128)))
make('Rewind',full,('add',lambda m,t:local(m,t,reverse,128)))
make('Tap',short,('ink',lambda m,t:wave(m,t,False,False,True)),('add',lambda m,t:wave(m,t,False,True,True)))
make('Abort',short,('add',off))
for i,name in enumerate(('TapBlue','TapGold','TapWhite')):
    make(name,range(11),('add',lambda m,t:contact(m,t,i)))
