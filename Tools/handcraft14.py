"""Handcraft shelf, inventory reduction of individually generated artwork.
The source is the approved 3 x 2 RGBA image; no icon path is procedural.
Inspect the output at actual inventory, 1.25 UI scale and worn-size before use.
"""
from pathlib import Path
import hashlib,sys,json
import numpy as np
from PIL import Image,ImageFilter,ImageEnhance
p=Path(__file__).resolve().parents[1]
src=p/'Stage/Arts14.png'
assert hashlib.sha256(src.read_bytes()).hexdigest()=='95ff8bc131bd82422f7f91cec7468d127e186478f7b3a071791d5fdae8dc8ba6'
plate=Image.open(src)
assert plate.size==(1536,1024) and plate.mode=='RGBA'
out=p/'Aftertides/Assets/DeepReef'
view=Image.new('RGB',(6*110,276),(30,35,61))
audit={}
for j,(name,size) in enumerate([('GustShuttle',40),('Bathybell',38),('VotiveLamp',44),('SeamCase',42),('DayWhale',44),('RibChart',42)]):
    x=j%3*512;y=j//3*512
    cell=plate.crop((x,y,x+512,y+512))
    mask=np.array(cell.getchannel('A'))
    mask[mask<38]=0;mask[mask>173]=255
    a=Image.fromarray(mask)
    cell.putalpha(a)
    l,t,r,b=a.getbbox()
    assert min(l,t,512-r,512-b)>=12
    en=(size//2-1)
    u,v=(max(1,round(n*en/max(r-l,b-t))) for n in [r-l,b-t])
    tile=cell.crop((l,t,r,b)).resize((u*2,v*2),Image.Resampling.LANCZOS)
    # Work in premultiplied mode for both reductions to avoid a black fringe.
    tile=tile.resize((u,v),Image.Resampling.LANCZOS)
    a=tile.getchannel('A').point(lambda m:255 if m>92 else 0)
    rgb=ImageEnhance.Color(tile.convert('RGB').filter(ImageFilter.UnsharpMask(1.1,146,5))).enhance(1.13)
    rgb=ImageEnhance.Contrast(rgb).enhance(1.08)
    arr=np.array(rgb)
    arr[np.array(a)==0]=(20,15,49)
    im=Image.fromarray(arr).quantize(colors=27,method=Image.Quantize.MEDIANCUT,dither=Image.Dither.NONE).convert('RGB')
    im.putalpha(a)
    sprite=Image.new('RGBA',(u+2,v+2))
    sprite.paste((27,19,50,255),(0,0,u+2,v+2),Image.fromarray(np.pad(np.asarray(a),1)).filter(ImageFilter.MaxFilter(3)))
    # Cut fat square corners; an outline only survives a cardinal neighbour.
    m=np.pad(np.asarray(a)>0,1)
    rim=np.logical_or.reduce([np.roll(m,v1,axis=a1) for v1 in [1,-1] for a1 in [0,1]])
    sprite.putalpha(Image.fromarray(((m|rim)*255).astype('uint8')))
    sprite.paste(im,(1,1),a)
    sprite=sprite.resize((2*u+4,2*v+4),Image.Resampling.NEAREST)
    s=out/(name+'.png')
    if '--verify' not in sys.argv:sprite.save(s,optimize=True)
    g=Image.open(s)
    assert g.mode=='RGBA' and g.tobytes()==sprite.tobytes()
    assert set(np.unique(np.array(g.getchannel('A'))))=={0,255}
    assert max(g.size)<=size+2
    audit[name]=dict(source=src.name,cell=j,bbox=[l,t,r,b],shape=g.size,sha=hashlib.sha256(s.read_bytes()).hexdigest())
    for k,scale in enumerate((1,1.25,2)):
        zz=g.resize(tuple(round(v2*scale) for v2 in g.size),Image.Resampling.NEAREST)
        view.paste(zz,(110*j+(110-zz.width)//2,[11,86,168][k]),zz)
(p/'Build/Handcraft.json').write_text(json.dumps(audit,indent=2))
view.save(p/'Build/Handcraft.png')
print(len(audit),'AI art icons cleaned, reduced and verified')
