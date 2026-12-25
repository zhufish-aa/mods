"""Effekseer model writer. Side view 500x281.25, +y down in layout, 60 samples/s."""
from pathlib import Path
from xml.etree import ElementTree as ET
from struct import pack
import numpy as np
from numpy import pi,sin,cos,exp,clip
root=Path.cwd()
V=lambda x,y:np.array([x,y],float)
unit=lambda a:clip(a,0,1)
def ease(x):
    x=unit(x)
    return x*x*(3-2*x)
def phase(t,a,b):return ease((t-a)/(b-a))
def key(t,*pts):
    for (a,x),(b,y) in zip(pts,pts[1:]):
        if t<=b:return x+(y-x)*phase(t,a,b)
    return pts[-1][1]
def rot(a):return V(cos(a),sin(a))
def side(a):return V(-a[1],a[0])
def delta(a,b):return np.arctan2((b-a)[1],(b-a)[0])
def joint(a,b,r,d,sign):
    e=b-a;h=max(.001,np.linalg.norm(e));e=e/h
    x=(r*r-d*d+h*h)/(2*h)
    return a+e*x+side(e)*sign*np.sqrt(max(0,r*r-x*x))
def uv_rect(cell):
    return (cell%4*.25+.001,cell//4*.25+.001,.248,.248)
class Page:
    def __init__(self):
        self.v=[];self.tris=[];self.n=0
    def grid(self,x,y,u,v,c=(255,255,255),a=1):
        x,y,u,v=np.broadcast_arrays(x,y,u,v)
        h,w=x.shape
        f=np.zeros((h,w,15),'<f4')
        f[...,0]=x*.01;f[...,1]=y*-.01
        f[...,5]=f[...,7]=f[...,9]=1.
        f[...,12]=u;f[...,13]=v
        tint=f.view('u1')
        tint[...,56:59]=np.clip(c,0,255)
        tint[...,59]=np.rint(255*unit(a))
        ix=(np.arange(w*h).reshape(h,w)[:-1,:-1].ravel()+self.n)[:,None]
        self.tris.append((ix+[0,w,w+1,0,w+1,1]).astype('<i4').tobytes())
        self.v.append(f.tobytes());self.n+=w*h
    def card(self,cell,p,w,h,theta=0,c=(255,255,255),a=1,pivot=(100,100)):
        u,v=np.array([[0.,1]]),np.array([[0.],[1.]])
        dx,dy=(u-pivot[0]*.005)*w,(v-pivot[1]*.005)*h
        ux,uy,sw,sh=uv_rect(cell)
        self.grid(p[0]+cos(theta)*dx-sin(theta)*dy,p[1]+sin(theta)*dx+cos(theta)*dy,ux+sw*u,uy+sh*v,c,a)
    def strip(self,cell,x,y,width,c,a,travel=0):
        x,y=np.broadcast_arrays(x,y)
        dx,dy=np.gradient(x),np.gradient(y)
        k=np.asarray(width)*.5/np.maximum(.0001,np.hypot(dx,dy))
        v=np.array([[-1,1]])
        s=np.linspace(0,1,len(x))[:,None]
        if travel:s=.5+.49*sin((s-.5)*pi+travel)
        u0,v0,r,d=uv_rect(cell)
        self.grid(x[:,None]-(dy*k)[:,None]*v,y[:,None]+(dx*k)[:,None]*v,
                  u0+r*s,v0+d*(v*.5+.5),np.asarray(c)[:,None,:] if np.ndim(c)==2 else c,
                  np.asarray(a)[:,None] if np.ndim(a)==1 else a)
    def write(self,f):
        if not self.v:self.card(0,(0,0),0,0,a=0)
        ix=b''.join(self.tris)
        f.write(pack('<i',self.n)+b''.join(self.v)+pack('<i',len(ix)//12)+ix)

def bake(name,frames,draw):
    with (root/'Model'/(name+'.efkmodel')).open('wb') as f:
        f.write(pack('<ifii',5,1.,1,len(frames)))
        for t in frames:
            m=Page();draw(m,t);m.write(f)

def project(name,frames,items):
    doc=ET.Element('EffekseerProject')
    parent=ET.SubElement(doc,'Root')
    ET.SubElement(parent,'Name').text=name
    children=ET.SubElement(parent,'Children')
    for k,tex,blend,begin,count in items:
        children.append(ET.fromstring(f"""<Node><Name>{k}</Name><IsRendered>True</IsRendered>
        <CommonValues><Life><Center>{count}</Center><Max>{count}</Max><Min>{count}</Min></Life>
        <Generation><GenerationTimeOffset><Center>{begin}</Center><Max>{begin}</Max><Min>{begin}</Min></GenerationTimeOffset></Generation></CommonValues>
        <RendererCommonValues><ZTest>False</ZTest><ZWrite>False</ZWrite><ColorTexture>Texture/{tex}.png</ColorTexture>
        <AlphaBlend>{blend}</AlphaBlend><Wrap>1</Wrap></RendererCommonValues>
        <DrawingValues><Type>5</Type><Model><Model>Model/{k}.efkmodel</Model><Culling>2</Culling></Model></DrawingValues>
        <Children/></Node>"""))
    for k,v in dict(ToolVersion='1.80.8',Version=3,StartFrame=0,EndFrame=frames,IsLoop=True).items():
        ET.SubElement(doc,k).text=str(v)
    ET.indent(doc)
    ET.ElementTree(doc).write(root/(name+'.efkproj'),encoding='utf-8',xml_declaration=True)
