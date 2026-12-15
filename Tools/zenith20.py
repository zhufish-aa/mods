"""Regenerate the four zenith reliefs from the imagegen-only source plate."""
from pathlib import Path
import hashlib,json
from PIL import Image, ImageFilter
import numpy as np
base=Path(__file__).resolve().parents[1]
infile=base/'Stage/Plate20-zenith.png'
raw=infile.read_bytes()
sha=hashlib.sha256(raw).hexdigest()
assert sha=='319c911e5ae30cb3912fc2cc9368870d78174e4f4b922f01f5d9514e811131bc'
plate=Image.open(infile).convert('L')
if min(plate.size)<1024: raise ValueError("small plate")
manifest={"source":infile.name,"sha256":sha,"masks":{}}
x,y=plate.width//2,plate.height//2
out=base/'Aftertides/Assets/VFX'
for j,name in enumerate(('Noctant','CompassVane','ObeliskRib','Aphelion')):
    u,v=(j%2)*x,(j//2)*y
    cell=plate.crop([(0,0,603,593),(603,0,plate.width,593),(0,593,617,plate.height),(617,593,plate.width,plate.height)][j])
    sw,sh=cell.size
    cut=cell.point(lambda p:p if p>=24 else 0).getbbox()
    assert cut[0]>0 and cut[1]>0 and cut[2]<sw and cut[3]<sh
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
(base/'Build/Zenith20-mask-check.json').write_text(json.dumps(manifest,indent=2))
