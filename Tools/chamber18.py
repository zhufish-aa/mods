"""New grayscale cut plates for the nine mid- and postlude voices. Regenerated directly
from the original imagegen source, never a sprite from another game."""
from pathlib import Path
from PIL import Image,ImageFilter
import numpy as np, json, hashlib
base=Path(__file__).resolve().parents[1]
raw=base/'Stage/Plate18-music.png'
source=Image.open(raw).convert('L')
assert min(source.size)>=1024
x,y=source.width//3,source.height//3
d=base/'Aftertides/Assets/VFX'
contact=Image.new('L',(768,768)); log={}
for i,name in enumerate(["MauveIris","VotiveLantern","Clepsydra","Whistle","RuchedTrain","Moonbud","SextantSail","PrismCage","EclipseTails"]):
 cell=source.crop((x*(i%3),y*(i//3),x*(1+i%3),y*(1+i//3)))
 a=np.array(cell); a[a<12]=0

 mask=Image.fromarray(a)
 bounds=mask.point(lambda p:255 if p>=24 else 0).getbbox()
 slice=mask.crop(bounds)
 k=168/max(slice.size)
 scaled=slice.resize((round(k*slice.width),round(k*slice.height)),Image.Resampling.LANCZOS)
 scaled=scaled.filter(ImageFilter.UnsharpMask(1.1,85,3)).point(lambda p:0 if p<12 else p)
 canvas=Image.new('L',(256,256))
 canvas.paste(scaled,((256-scaled.width)//2,(256-scaled.height)//2))
 b=canvas.getbbox();v=np.array(canvas)
 assert min(*b[:2],256-b[2],256-b[3])>=40 and not np.any((v>0)&(v<12))
 # D3D importer premultiplies; use opaque grayscale, not an alpha duplicate.
 out=canvas.convert('RGB');out.save(d/(name+'.png'))
 contact.paste(canvas,((i%3)*256,(i//3)*256))
 log[name]=dict(source=bounds,bounds=b,peak=int(v.max()),mean=float(v[v>0].mean()),sha=hashlib.sha256(out.tobytes()).hexdigest())
contact.save(base/'Build/Cantata18-plates.png')
(base/'Build/Cantata18-masks.json').write_text(json.dumps(dict(source=hashlib.sha256(raw.read_bytes()).hexdigest(),stencils=log),indent=2))
