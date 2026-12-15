"""Regenerate the four leadlight reliefs from the imagegen-only source plate."""
from pathlib import Path
import hashlib,json
from PIL import Image, ImageFilter
import numpy as np
base=Path(__file__).resolve().parents[1]
infile=base/'Stage/Plate20-noon.png'
raw=infile.read_bytes()
sha=hashlib.sha256(raw).hexdigest()
assert sha=='3de63ed821d7e42a223693c6fd7bef70f5669dc2d2926352e566080d1e1673cd'
plate=Image.open(infile).convert('L')
if min(plate.size)<1024: raise ValueError("small plate")
manifest={"source":infile.name,"sha256":sha,"masks":{}}
x,y=plate.width//2,plate.height//2
out=base/'Aftertides/Assets/VFX'
for j,name in enumerate(('Panache','Floriated','Clerestory','Trunnion')):
    u,v=(j%2)*x,(j//2)*y
    cell=plate.crop((u,v,u+x,v+y))
    cut=cell.point(lambda p:p if p>=24 else 0).getbbox()
    assert cut[0]>0 and cut[1]>0 and cut[2]<x and cut[3]<y
    st=cell.crop(cut)
    scale=337/max(st.size)
    piece=st.resize(tuple(round(k*scale) for k in st.size),Image.Resampling.LANCZOS)
    piece=piece.filter(ImageFilter.UnsharpMask(1.3,69,4)).point(lambda p:p if p>=12 else 0)
    mask=Image.new("L",(512,512))
    mask.paste(piece,((512-piece.width)//2,(512-piece.height)//2))
    b=mask.getbbox(); blank=min(*b[:2],512-b[2],512-b[3]); arr=np.asarray(mask)
    assert blank>=84 and not np.any((arr>0)&(arr<12)) and arr.max()>238
    dest=out/(name+".png")
    # BlendState.Additive: mask energy is encoded in RGB only.
    mask.convert('RGB').save(dest,optimize=True)
    manifest['masks'][name]=dict(plateBox=cut,box=b,blank=blank,high=int(arr.max()),sha256=hashlib.sha256(dest.read_bytes()).hexdigest())
    print(name,cut,b,blank,arr.max())
(base/'Build/Noon20-mask-check.json').write_text(json.dumps(manifest,indent=2))
