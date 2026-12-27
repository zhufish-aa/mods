"""Editable unlit Effekseer material. A pressure glint advects along the
interpolated UV field in game time. The mass and colour live on the mesh.
The arithmetic graph is emitted alongside equivalent generic shader code."""
from pathlib import Path
from struct import pack
import json

def material(path):
    template=(Path(__file__).resolve().parents[1]/'LavaFang/Rill.efkmat').read_bytes()
    if template[:4]!=b'EFKM':raise ValueError('Material settings missing')
    graph=json.loads(template[template.index(b'DATA')+8:].rstrip(b'\0'))
    graph.update(Nodes=[],Links=[],Textures=[])
    code=[]
    def node(kind,x,y,*props):
        guid=10000+len(graph['Nodes'])
        graph['Nodes'].append(dict(Type=kind,GUID=guid,PosX=x*202,PosY=y*193,
             Props=list(props),IsPreviewOpened=False))
        return guid
    def wire(source,end,slot,output='Output'):
        graph['Links'].append(dict(GUID=20000+len(graph['Links']),InputGUID=end,
            InputPin=slot,OutputGUID=source,OutputPin=output))
    def number(guid,expression):
        code.append(f'$F1$ f{guid} = {expression};')
        return guid
    def calc(op,first,second,x,y):
        has_input=isinstance(second,int)
        n=node('Multiply' if op=='*' else 'Add',x,y,{'Value1':0},{'Value1':0 if has_input else second})
        wire(first,n,'Value1')
        if has_input:wire(second,n,'Value2')
        other=f'f{second}' if has_input else str(second)
        return number(n,f'(f{first}{op}{other})')
    def saturate(inp,x,y):
        n=node('Clamp',x,y,{'Value1':0},{'Value1':1})
        wire(inp,n,'Input')
        return number(n,f'clamp(f{inp},0.0,1.0)')
    uv=node('TextureCoordinate',0,2,{'Value':0})
    def channel(c,y):
        n=node('ComponentMask',1,y,*[{'Value':i==c} for i in range(4)])
        wire(uv,n,'Value')
        return number(n,'$UV$1.'+'xy'[c])
    axial=channel(0,1)
    centre=channel(1,3)
    # The mesh UVs wrap only in the dark interval between highlights. This
    # keeps a pulse in phase on all fragments generated at different times.
    clock=number(node('LocalTime',0,0),'$LOCALTIME$')
    origin=calc('*',clock,-10.0,1,0)
    d=calc('+',axial,origin,2,1)
    falloff=calc('*',d,d,3,1)
    cutoff=calc('*',falloff,-19.0,4,1)
    width=calc('+',cutoff,1.0,5,1)
    narrow=saturate(width,6,1)
    crest=calc('*',narrow,narrow,7,1)
    depth=calc('*',crest,centre,8,1)
    hot=calc('*',depth,.67,9,1)
    gain=calc('+',hot,.96,10,1)
    ink=node('VertexColor',10,3)
    hue=node('Multiply',11,1,{'Value1':0},{'Value1':0})
    wire(ink,hue,'Value1','RGB')
    wire(gain,hue,'Value2')
    shade=node('Output',12,1,{'Value':1})
    wire(hue,shade,'Emissive')
    wire(ink,shade,'Opacity','A')
    graph['Nodes'][-1]['Descs']=[{'Summary':'Temper','Detail':'Pressure glint / LocalTime'}]
    program='\n'.join(code)+f"""
$F3$ normalDir = $F3$(0.5,0.5,1.0);
$F3$ worldPositionOffset = $F3$(0.0,0.0,0.0);
$F3$ baseColor = $F3$(0.0,0.0,0.0);
$F3$ emissive = vcolor.xyz * f{gain};
$F1$ metallic = $F1$(0.5);
$F1$ roughness = $F1$(0.5);
$F1$ ambientOcclusion = $F1$(1.0);
$F1$ opacity = vcolor.w;
$F1$ opacityMask = $F1$(1.0);
$F1$ refraction = $F1$(0.0);
"""
    def text(s):
        raw=s.encode()+b'\0'
        return pack('<I',len(raw))+raw
    with path.open('wb') as f:
        f.write(template[:8]+b'Quay1808')
        for key,payload in (
                (b'DESC',text('Temper')+text('Harbour guns')),
                (b'PRM_',pack('<11i',1,0,0,0,0,1,3,0,0,0,0)),
                (b'PRM2',pack('<i',2)+text('')*4+pack('<iii',0,0,0)),
                (b'E_CD',pack('<i8f',2,*([0]*8))),
                (b'GENE',text(program)),
                (b'DATA',json.dumps(graph,separators=(',',':')).encode()+b'\0')):
            f.write(pack('<4sI',key,len(payload))+payload)
