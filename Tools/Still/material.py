"""Build a texture-free Effekseer material and its editable arithmetic graph.

UV.x is a distance coordinate on the moving pressure front. UV.y controls
light susceptibility across a facet. Both are authored on the model, not a
map. Generate graph and generic shader from the same list of operations.
"""
from struct import pack
from pathlib import Path
import json

def write(folder,group):
    cold=group=='Impact'
    name='Depth' if cold else 'Tempering'
    # Start from the repository's unlit output settings. No sampler survives.
    base=(Path(__file__).resolve().parents[1]/'LavaFang/Rill.efkmat').read_bytes()
    graph=json.loads(base[base.index(b'DATA')+8:].rstrip(b'\0'))
    graph.update(Nodes=[],Links=[],Textures=[])
    seq=[]

    def node(kind,x,y,props=()):
        k=1000+len(graph['Nodes'])
        graph['Nodes'].append(dict(GUID=k,Type=kind,PosX=x*230,PosY=y*175,
                                   Props=list(props),IsPreviewOpened=False))
        return k

    def link(src,dst,pin='Value',out='Output'):
        graph['Links'].append(dict(GUID=2000+len(graph['Links']),InputGUID=dst,
                                  InputPin=pin,OutputGUID=src,OutputPin=out))

    def scalar(idx,source):
        seq.append(f'$F1$ v{idx} = {source};')
        return idx

    def op(a,kind,b,x,y):
        props=[dict(Value1=0),dict(Value1=0)]
        n=node(kind,x,y,props)
        link(a,n,'Value1')
        if isinstance(b,float):
            props[1]['Value1']=b
            factor=str(b)
        else:
            link(b,n,'Value2')
            factor='v'+str(b)
        return scalar(n,'(v%d%s%s)'%(a,'+' if kind=='Add' else '*',factor))

    uv=node('TextureCoordinate',0,1,[{'Value':0}])
    def mask(c,y):
        n=node('ComponentMask',1,y,[{'Value':i==c} for i in range(4)])
        link(uv,n)
        return scalar(n,'$UV$1.'+'xy'[c])
    u=mask(0,1)
    v=mask(1,3)
    clock=scalar(node('LocalTime',0,0),'$LOCALTIME$')
    travel=op(clock,'Multiply',-6.15 if cold else -11.4,1,0)
    delta=op(u,'Add',travel,2,1)
    sq=op(delta,'Multiply',delta,3,1)
    fall=op(sq,'Multiply',-17.0 if cold else -10.5,4,1)
    band=op(fall,'Add',1.0,5,1)
    clamp=node('Clamp',6,1,[{'Value1':0},{'Value1':1}])
    link(band,clamp,'Input')
    scalar(clamp,f'clamp(v{band},0.0,1.0)')
    lobe=op(clamp,'Multiply',clamp,7,1)
    depth=op(lobe,'Multiply',v,8,1)
    scale=op(depth,'Multiply',.78 if cold else 1.02,9,1)
    gain=op(scale,'Add',.88 if cold else .93,10,1)
    color=node('VertexColor',10,3)
    rgb=node('Multiply',11,1,[{'Value1':0},{'Value1':0}])
    link(color,rgb,'Value1','RGB')
    link(gain,rgb,'Value2')
    output=node('Output',12,1,[{'Value':1}])
    link(rgb,output,'Emissive')
    link(color,output,'Opacity','A')
    graph['Nodes'][-1]['Descs']=[dict(Summary=name,Detail='UV facet response')]
    shader='\n'.join(seq)+f"""
$F3$ normalDir = $F3$(0.5,0.5,1.0);
$F3$ worldPositionOffset = $F3$(0.0,0.0,0.0);
$F3$ baseColor = $F3$(0.0,0.0,0.0);
$F3$ emissive = vcolor.xyz*v{gain};
$F1$ metallic = $F1$(0.5);
$F1$ roughness = $F1$(0.5);
$F1$ ambientOcclusion = $F1$(1.0);
$F1$ opacity = vcolor.w;
$F1$ opacityMask = $F1$(1.0);
$F1$ refraction = $F1$(0.0);
"""
    def chunk(tag,data):return pack('<4sI',tag,len(data))+data
    def text(data):
        b=data.encode()+b'\0'
        return pack('<I',len(b))+b
    with (folder/(name+'.efkmat')).open('wb') as f:
        f.write(base[:8]+(b'AqDP1808' if cold else b'RsTP1808'))
        f.write(chunk(b'DESC',text(name)+text('Unlit, local time')))
        f.write(chunk(b'PRM_',pack('<11i',1,0,0,0,0,1,3,0,0,0,0)))
        f.write(chunk(b'PRM2',pack('<i',2)+text('')*4+pack('<iii',0,0,0)))
        f.write(chunk(b'E_CD',pack('<i8f',2,*([0]*8))))
        f.write(chunk(b'GENE',text(shader)))
        f.write(chunk(b'DATA',json.dumps(graph,separators=(',',':')).encode()+b'\0'))
