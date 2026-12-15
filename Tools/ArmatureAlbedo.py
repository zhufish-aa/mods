"""Offline postprocess original object plates. No motifs or brushwork are drawn here."""
from PIL import Image, ImageFilter, ImageChops, ImageOps
from pathlib import Path
from hashlib import sha256
import numpy as np

root=Path(__file__).resolve().parents[1]
art=root/'Aftertides/Assets/Passages'
def process(plate,source_id,names,sizes):
    src=root/'Stage'/(plate+'.png')
    assert sha256(src.read_bytes()).hexdigest()==source_id.lower()
    sheet=Image.open(src).convert('RGB')
    w,h=sheet.size
    for i,(target,n) in enumerate(zip(names,sizes)):
        x,y=i%2,i//2
        c=sheet.crop((x*w//2,y*h//2,(x+1)*w//2,(y+1)*h//2))
        rgb=np.asarray(c)
        mx=rgb.max(axis=2).astype(np.int32)
        alpha=np.clip((mx-12)*9,0,255).astype(np.uint8)
        matte=Image.fromarray(alpha).filter(ImageFilter.MedianFilter(3))
        box=matte.point(lambda z:255 if z>128 else 0).getbbox()
        assert box and min(*box[:2],c.width-box[2],c.height-box[3])>=4, (target,box)
        c.putalpha(matte)
        local=c.crop(box)
        local.thumbnail((n//2-6,n//2-6),Image.Resampling.LANCZOS)
        local=local.filter(ImageFilter.UnsharpMask(.72,85,8))
        mask=local.getchannel('A').point(lambda v:0 if v<58 else 255 if v>173 else (v-58)*255//115)
        local.putalpha(mask)
        canvas=Image.new('RGBA',(n//2,n//2))
        # Centre of the base, exactly three grid cells above bottom.
        canvas.paste(local,((canvas.width-local.width)//2,canvas.height-local.height-3))
        im=canvas.resize((n,n),Image.Resampling.NEAREST)
        im.save(art/(target+'.png'),optimize=True)
        bb=im.getbbox()
        assert bb[3]==n-6 and bb[0]>=4 and bb[1]>=4
        print(target,im.size,bb)
process('Grove12','E4C5AC8AC15D050303061F41EFE1487307C510B5AF21AFBE04E36E776C70FADC',
        ['WarmRoot','ClearRoot','WarmBed','ClearBed'],[256,256,128,128])
process('Whalecity13','8224E76A40CDB7DA6F4B0FABEDCC0BF50E3F702A7FB504AB77D7B726354FA2C7',
        ['CloudWhale','CloudTown','ClosedVane','OpenVane'],[512,256,128,128])
process('Letter13','E75F7F2DD60B6DABABB9E7BE1DD2EE4105EF31857179BBF4607B39BF7B26A756',
        ['SealBird','SealBoat','FoldedCape','FlyingLetter'],[128,128,512,128])
