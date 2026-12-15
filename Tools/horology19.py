"""New grayscale cut plates for the new midnight dial. Regenerated directly
from the original imagegen source, never a sprite from another game."""
from pathlib import Path
from PIL import Image,ImageFilter
import numpy as np, json, hashlib
base=Path(__file__).resolve().parents[1]
raw=base/'Stage/Plate19-time.png'
source=Image.open(raw).convert('L')
assert min(source.size)>=1024
x,y=source.width//2,source.height//2
d=base/'Aftertides/Assets/VFX'
contact=Image.new('L',(1024,256)); log={}
for i,name in enumerate(('Firmament','Minute','Swing','Trefoil')):
 cell=source.crop((x*(i%2),y*(i//2),x*(1+i%2),y*(1+i//2)))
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
 contact.paste(canvas,(i*256,0))
 log[name]=dict(source=bounds,bounds=b,peak=int(v.max()),mean=float(v[v>0].mean()),sha=hashlib.sha256(out.tobytes()).hexdigest())
contact.save(base/'Build/Horology19-plates.png')
(base/'Build/Horology19-masks.json').write_text(json.dumps(dict(source=hashlib.sha256(raw.read_bytes()).hexdigest(),stencils=log),indent=2))

dial=Image.open(base/'Stage/Plate19-dial.png').convert('L')
mask=dial.point(lambda p: p if p>=12 else 0)
b=mask.getbbox()
sc=mask.crop(b).resize((1360,1360),Image.Resampling.LANCZOS).filter(ImageFilter.UnsharpMask(1,84,2)).point(lambda p: p if p>=12 else 0)
canvas=Image.new('L',(2048,2048))
canvas.paste(sc,(344,344));v=np.array(canvas)
assert min(*canvas.getbbox()[:2])>=310 and not np.any((v>0)&(v<12))
canvas.convert('RGB').save(d/'Horologium.png')
# Roman hours are glyphs, not a clock face illustration. Each cell is
# pre-multiplied in game by its own positional falloff during the countdown.
from PIL import ImageDraw, ImageFont
font=ImageFont.truetype('C:/Windows/Fonts/timesbd.ttf',95)
for i,rn in enumerate("XII I II III IV V VI VII VIII IX X XI".split()):
 field=Image.new('L',(256,256))
 draw=ImageDraw.Draw(field)
 draw.text((128,118),rn,font=font,anchor="mm",fill=255)
 b=field.getbbox()
 patch=field.crop(b)
 scale=min(163/patch.width,100/patch.height)
 patch=patch.resize((round(patch.width*scale),round(patch.height*scale)),Image.Resampling.LANCZOS)
 field=Image.new("L",(256,256));field.paste(patch,((256-patch.width)//2,(256-patch.height)//2))
 field.point(lambda p:p if p>=12 else 0).convert("RGB").save(d/("Hour"+str(i)+".png"))
print("Clock assets:", list(log), canvas.getbbox())
