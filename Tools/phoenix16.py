"""Normalize the four independent generated guard plates for point sampling.
The same studio art remains as Stage/Phoenix16.png for future iterations.
"""
from pathlib import Path
from PIL import Image,ImageFilter
import numpy as np
base=Path(__file__).resolve().parents[1]
source=Image.open(base/'Stage/Phoenix16.png').convert('RGBA')
print(source.size)
assert min(source.size)>=1000
h=source.height//2;w0=source.width//2
stage=base/'Aftertides/Assets/Regency'
stage.mkdir(exist_ok=True)
for j,(name,w) in enumerate(zip(('Corona','Barb','Garnet','Sash'),(87,87,28,74))):
 x=(j&1)*w0;y=(j>>1)*h
 card=source.crop((x,y,x+w0,y+h))
 alpha=card.getchannel('A').point(lambda p:255 if p>92 else 0)
 bounds=alpha.getbbox()
 card=card.crop(bounds)
 image=card.resize((round(w*card.width/max(card.size)),round(w*card.height/max(card.size))),Image.Resampling.LANCZOS)
 a=np.asarray(image).copy()
 rgb=a[:,:,:3].astype(float)
 # Snap a few nearly-identical colours to a limited enamel palette.
 snap=Image.fromarray(np.clip(rgb/10,0,25).round().astype('uint8')*10).quantize(colors=42,method=Image.Quantize.FASTOCTREE,dither=Image.Dither.NONE).convert('RGB')
 a[:,:,:3]=np.asarray(snap)
 a[a[:,:,3]<95]=0
 a[a[:,:,3]>=95,3]=255
 pts=(a[:,:,3]==255)
 # Real alpha and explicit paddings. The little enamel's pivot remains
 # centered within its dedicated square, never the cropped body silhouette.
 span=128 if w>36 else 64
 texture=Image.new('RGBA',(span,span))
 texture.paste(Image.fromarray(a),((span-image.width)//2,(span-image.height)//2))
 left,top,right,bottom=texture.getbbox()
 assert min(left,top,span-right,span-bottom)>=.15*span
 texture.save(stage/(name+'.png'))
 print(name,texture.getbbox(),np.count_nonzero(pts),bounds)
