"""Aftertides optical atlas build: independent image-generation plates + seeded tile fields.
Run in the workspace with --verify to recheck all game files against source.
"""
from pathlib import Path
import math,sys,hashlib,json
import numpy as np
from PIL import Image,ImageDraw,ImageFilter
out=Path(__file__).resolve().parents[1]
dst=out/'Aftertides'/'Assets'/'VFX'
rng=np.random.default_rng(257439)
cl=lambda z:np.clip(z,0.,1.)
N=512
Y,X=np.mgrid[0:N,0:N].astype(float)/(N-1)
x=(X-.5)*3.00;y=(Y-.5)*3.00
r=np.sqrt(x*x+y*y);t=np.arctan2(y,x);pi=np.pi
def noise(U,V,nx,ny):
 grid=rng.standard_normal((ny,nx))
 u=U*nx;v=V*ny
 a=np.floor(u).astype(int);b=np.floor(v).astype(int);u=u-a;v=v-b
 u=u*u*(3-2*u);v=v*v*(3-2*v)
 i=(b+1)%ny;j=(a+1)%nx;a%=nx;b%=ny
 return (grid[b,a]*(1-u)+grid[b,j]*u)*(1-v)+(grid[i,a]*(1-u)+grid[i,j]*u)*v
def fbm(U,V,nx,ny,steps=5):
 return sum(noise(U,V,nx*2**i,ny*2**i)*(.64**i)for i in range(steps))*.77
def etched(z):
 return np.where(z<.3,z*.65,np.where(z<.66,z*.85+.1,z))
def narrow(d,rad):
 return np.exp(-((d/np.maximum(rad,.001))**2))
def edgeline(x,a0=.2,a1=.45):
 return .67*narrow(x,a0)+.33*narrow(x,a1)
def A(a):return abs(np.arctan2(np.sin(t-a),np.cos(t-a)))
def softcut(s,a=.96,b=1.):return cl((b-abs(s))/(b-a))
n0=fbm(X,Y,6,6);n1=fbm(X+.16*n0,Y-.019*n0,15,15)
grain=fbm(X,Y,41,41,3)
meta={}
sample=Image.new('RGB',(256*4,256*22),(0,0,0))
def asset(name,arr,size=256,alpha=False,tile=False,stretch=False,native=False):
 if not tile and not native:arr=arr*softcut(y,.87,.994)*(1 if stretch else softcut(x,.88,.990))
 raw=np.rint(255*cl(arr)).astype(np.uint8)
 im=Image.fromarray(raw).resize((size,size),Image.Resampling.LANCZOS)
 if name!='SoftGlow' and name!='SeamlessNoise' and not name.startswith('Choir'):im=im.filter(ImageFilter.UnsharpMask(radius=1.1,percent=47,threshold=7))
 v=np.array(im)
 v[v<12]=0
 if tile or stretch:
  # Left and right terminal texels must be bit-identical, including after filtering.
  v[:,0]=v[:,-1]=((v[:,0].astype('int32')+v[:,-1])//2).astype('uint8')
 if tile:v[0]=v[-1]=((v[0].astype('int32')+v[-1])//2).astype('uint8')
 L=Image.fromarray(v)
 rgb=Image.merge('RGBA',(L,L,L,Image.new('L',L.size,255)))
 if alpha:
  # Real alpha for matter; value stays variable inside the silhouette.
  a=Image.fromarray((cl(v.astype(float)/91)*255).astype('uint8'))
  g=Image.fromarray(np.uint8(np.where(v>0,68.+v*.73,0.)))
  rgb=Image.merge('RGBA',(g,g,g,a))
 path=dst/(name+'.png')
 if '--verify'in sys.argv:assert Image.open(path).convert('RGBA').tobytes()==rgb.tobytes(),name
 else:rgb.save(path,optimize=True)
 rgb=Image.open(path);chan=np.asarray(rgb)
 border=size*15//100
 assert size&(size-1)==0
 assert np.all(chan[:,:,0]==chan[:,:,1])and np.all(chan[:,:,0]==chan[:,:,2])
 if not tile:
  assert not v[:border].any()and not v[-border:].any(),name
  if not stretch:assert not v[:,:border].any()and not v[:,-border:].any(),name
 if tile or stretch:assert np.all(v[:,0]==v[:,-1])
 if tile:assert np.all(v[0]==v[-1])
 assert (v>=12).sum()>41 and np.all((v==0)|(v>=12))
 if alpha:assert not chan[0,:,3].any()and chan[:,:,3].max()==255
 meta[name]={'size':size,'alpha':alpha,'seam':('xy' if tile else 'x' if stretch else 'none'),'max':int(v.max()),'coverage':round(float((v>0).mean()),4),'sha256':hashlib.sha256(path.read_bytes()).hexdigest()}
 index=len(meta)-1
 sample.paste(L.resize((256,256)),(index%4*256,index//4*256))
# Register only normalized masks. Flow uses a second, doubly periodic texture.
asset('SoftGlow',1.16*cl(1-r**.77)**2.25,128)
asset('SeamlessNoise',.53+.205*fbm(X,Y,6,7,5)+.057*fbm(X,Y,11,27,3),256,tile=True)
d=fbm(X,Y,3,18,4);e=fbm(X,Y,4,45,4)
sw=y+.063*np.sin(2*pi*X+2*y)+.047*d
body=edgeline(abs(sw),.31+.065*d,.72)+.12*d+.08*e
filaments=narrow(abs(sw)-.56+.042*e,.034)+.92*narrow(sw-.42+.046*d,.018)
asset('NoiseRibbon',cl(body+filaments*.50+.10*grain*0)*cl((.94-abs(sw))/.26)+.29*narrow(sw,.041),256,stretch=True)
# Hand-shaped masks: original image-generation plates, checked into Stage (not game assets).
# Extract individual cells in luminance; only the algorithmic noise textures repeat edge to edge.
def plate(label,sequence,check):
 src=out/'Stage'/(('Plate15-' if label in ('cantabile','soundings','cantors','estuary','meridian','nocturne') else 'Plate14-' if label in ('celestine','verdict','ruin','regent','resonance','archivist') else 'Plate12-')+label+'.png')
 assert hashlib.sha256(src.read_bytes()).hexdigest()==check.lower()
 opt=Image.open(src).convert('L');w,h=opt.size
 assert w==h and w%2==0
 for j,(name,side,solid) in enumerate(sequence):
  a=(j%2)*(w//2);b=(j//2)*(h//2)
  # The comet's furthest hair starts to the left of the mathematically even split.
  xr=a+w//2
  if label=='litany' and j==2:xr=518
  if label=='litany' and j==3:a=518
  # The engravings are isolated, but the spires end above the halfway point.
  if label=='resonance': b=0 if j<2 else 556
  bottom=(556 if j<2 else h) if label=='resonance' else b+h//2
  cell=opt.crop((a,b,xr,bottom))
  if label=='cantors':
   # Preserve the rehearsal source gamut and bounds chosen for the summons.
   x0,y0,x1,y1=cell.point(lambda n:255 if n>=25 else 0).getbbox()
   assert min(x0,y0,cell.width-x1,cell.height-y1)>=4
   cell=cell.crop((x0-3,y0-3,x1+3,y1+3))
   scale=166/max(cell.size)
   im=cell.resize(tuple(round(k*scale) for k in cell.size),Image.Resampling.LANCZOS)
   card=Image.new('L',(N,N));card.paste(im,((N-im.width)//2,(N-im.height)//2))
   # The source's sharpening occurs inside the card: match Art/ink.py exactly at 256.
   cropped=im.filter(ImageFilter.UnsharpMask(.8,63,4))
   card.paste(cropped,((N-im.width)//2,(N-im.height)//2))
   asset(name,np.asarray(card,dtype=float)/255,side,solid)
   meta[name].update(source=src.name,sourceSha256=check.lower(),cell=j)
   continue
  hi=np.array(cell)
  hi[hi<12]=0
  # Locate content from its strong silhouette. Isolated dark underprint has no influence.
  l,ty,rgt,bt=Image.fromarray((hi>=24).astype('uint8')).getbbox()
  assert 3<l<rgt<cell.width-3 and 3<ty<bt<cell.height-3,(name,l,ty,rgt,bt)
  dims=rgt-l,bt-ty
  span=int(round(N*.651))
  card=Image.new('L',(N,N))
  size=tuple(round(s*span/max(dims)) for s in dims)
  if name=='SharpSpark':size=(span,round(.73*span))
  interior=Image.fromarray(hi).crop((l,ty,rgt,bt)).resize(size,Image.Resampling.LANCZOS)
  card.paste(interior,((N-size[0])//2,(N-size[1])//2))
  # Preserve engraved middle values, limit the amount that can hit white in-game.
  vals=np.asarray(card,dtype=float)/255
  vals=cl((vals-.03)/.970)**(.97 if label in ('ruin','regent') else 1.31)
  asset(name,vals,side,solid)
  meta[name].update(source=src.name,sourceSha256=check.lower(),cell=j)
plate('carve',[('SlashArc',256,False),('TornRing',256,False),('ImpactStar',256,False),('Crest',256,False)],
 'B7E3C3D9AD94D26B8090A5DFFCBB207A3E64094850CAB42D95F935ECF0103C2A')
plate('shivers',[('Shard',128,True),('Foam',128,True),('Petal',128,True),('Feather',128,True)],
 '4DEF7BD2AA423A27839DB31019D3331CDD514B52DB7425B6F88CD0E21C96DCE8')
plate('litany',[('RuneCircle',256,False),('SmokePuff',128,True),('Fissure',256,False),('SharpSpark',128,False)],
 '8DCC82228F915ED409647DE69DFBFBB8A613A8792022702C1E2D79E9E8629873')
plate('armure13',[('TimeEye',256,False),('Ghostlight',256,False),('TideFish',256,False),('Hoarfrost',256,False)],
 '29FD0213C05717D59CC3B9688D3785E75877E234DE5A616AF0E8F8FCABB633B1')
plate('celestine',[('Conch',256,False),('Meridian',256,False),('Calyx',256,False),('Oracle',256,False)],
 'D3720CEE8EAB2478D44A2B8439E7DDAA6A9F5F0343E7E57C51FB2E0D706B831C')
plate('verdict',[('Regalia',256,False),('Mantle',256,False),('Gavel',256,False),('Veil',256,False)],
 'DE4A034672ACCBBCBEEAEC629D85C69424BA7C654EE85AED9CBBD80355DB36B4')
plate('ruin',[('Belfry',256,False),('Viaduct',256,False),('Solfish',256,False),('Lunafish',256,False)],
 '0514D8A60EC4EC2AA0B72B86C931C0CF2C4BAA3315713172555F303A9BD4FB46')
plate('regent',[('Quillon',256,False),('Fuller',256,False),('Billow',256,False),('Aegis',256,False)],
 'EFFF26E82A0373D1844006E53CF59D2E1A6052C8AC4558A003B5B5B22A1BC3B4')
plate('resonance',[('Ruffle',256,False),('Hibiscus',256,False),('Tourmaline',256,False),('Farol',256,False)],
 'B99A19D99E7CF52161E26F13AB7B8695652164869F607804BEDE81C81AB26CDF')
plate('archivist',[('Pommel',256,False),('Mangrove',256,False),('Glasswing',256,False),('Cantor',256,False)],
 '65B849EC71ABEB5DB6AE31452826FF50F3BF68B91E2391CF1FA0AC6E5A8AF768')
plate('cantabile',[('Rank',256,False),('Bellmouth',256,False),('Lattice',256,False),('Sepal',256,False)],
 '2EE8714BC1DC21D1BDC678AA739AAED5F2AD13E1F6E31EDD9F91F6F71C8DFFA0')
plate('cantors',[(n,256,False) for n in ('ChoirBell','ChoirRoof','ChoirHeart','ChoirKeel')],
 'aa62616e693b893128116262dab56c91e9d74e3806b87d6ffda7e20324ec25fd')
plate('soundings',[(n,256,False) for n in ('Leaper','Spindrift','Pleura','Elver')],
 'EA219E01C77E81B6812D25ABB76191FAE7613DC5091490BD61D0BF0407905DA4')
plate('estuary',[(n,256,False) for n in ('Wick','Scythe','Crazing','Furnace')],
 'D16518F8EF70231CABDC205ACB8EB650CAB97C923428AC0B116105A5393DAC7F')
plate('meridian',[(n,256,False) for n in ('Limb','Boreal','Remontoire','Pennon')],
 '2633BA3220FF329C735FC8E4FDC98251EFEB2B48EB439C041774567658BF3162')
plate('nocturne',[(n,256,False) for n in ('IrisGate','Thurible','HibiscusTrain','Diorama')],
 '7FC76E87F3CB781DB5F4DD615E1504E98347F6B7340826FECC0135679A631702')
for sheet,check,names,ycuts in [
 ('Choir14D','efbd3896de24a8736b971810950177ea1db421566c91d7bdc431651f1635cf5a','Reed Kite Moth Kiln Jack Gear Pod Sun',(0,412,822,1254)),
 ('Choir14E','d5066a5447aa1d79843293c3046277bf6ada84c2315a519634a5f25ab207b989','Lens Shrine Print Pipe Quill Lotus Tern Beacon Twin',(0,412,818,1254))]:
 src=out/'Stage'/(sheet+'.png')
 assert hashlib.sha256(src.read_bytes()).hexdigest()==check
 opt=Image.open(src).convert('L')
 for j,name in enumerate(names.split()):
  i,row=j%3,j//3
  cell=opt.crop((418*i,ycuts[row],418*(i+1),ycuts[row+1]))
  x0,y0,x1,y1=cell.point(lambda n:255 if n>=25 else 0).getbbox()
  assert min(x0,y0,cell.width-x1,cell.height-y1)>=4
  cell=cell.crop((x0-3,y0-3,x1+3,y1+3))
  scale=166/max(cell.size)
  im=cell.resize(tuple(round(k*scale) for k in cell.size),Image.Resampling.LANCZOS)
  im=im.filter(ImageFilter.UnsharpMask(.8,63,4))
  card=Image.new('L',(256,256));card.paste(im,((256-im.width)//2,(256-im.height)//2))
  key='Choir'+name
  asset(key,np.asarray(card,dtype=float)/255,256,False,native=True)
  meta[key].update(source=src.name,sourceSha256=check,cell=j)
sample.save(out/'Build'/'VFX'/'maskproof.png')
(out/'Build'/'VFX'/'asset-audit.json').write_text(json.dumps(meta,indent=2))
print('Validated',len(meta),f'textures ({len(meta)-3} generated and post-processed + 3 procedural), every channel, dark clamp, margins and seamless endpoints.')
