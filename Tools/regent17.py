"""Normalize the generated animal pieces for point sampling.
The same studio art remains as Stage/Regent17.png for future iterations.
"""
from pathlib import Path
from PIL import Image,ImageFilter
import numpy as np
base=Path(__file__).resolve().parents[1]
source=Image.open(base/'Stage/Regent17.png').convert('RGBA')
print(source.size)
assert min(source.size)>=1000
h=source.height//2;w0=source.width//2
stage=base/'Aftertides/Assets/Regency'
stage.mkdir(exist_ok=True)
for j,(name,w) in enumerate(zip(('AzureLoong','TidalFork','Ibis','FireFan'),(138,130,137,141))):
 x=(j&1)*w0;y=(j>>1)*h
 # source sprites nearly touch the guide lines; cut the exterior seam out.
 card=source.crop([(0,0,622,609),(623,0,1254,609),(0,616,585,1254),(592,615,1254,1254)][j])
 alpha=card.getchannel('A').point(lambda p:255 if p>92 else 0)
 bounds=alpha.getbbox()
 card=card.crop(bounds)
 image=card.resize((round(w*card.width/max(card.size)),round(w*card.height/max(card.size))),Image.Resampling.LANCZOS)
 a=np.asarray(image).copy()
 rgb=a[:,:,:3].astype(float)
 # Snap a few nearly-identical colours to a limited enamel palette.
 snap=Image.fromarray(np.clip(rgb/10,0,25).round().astype('uint8')*10).quantize(colors=42,method=Image.Quantize.FASTOCTREE,dither=Image.Dither.NONE).convert('RGB')
 a[:,:,:3]=np.asarray(snap)
 a[a[:,:,3]<114]=0
 a[a[:,:,3]>=114,3]=255
 pts=(a[:,:,3]==255)
 # Real alpha and explicit paddings. The little enamel's pivot remains
 # centered within its dedicated square, never the cropped body silhouette.
 span=256
 texture=Image.new('RGBA',(span,span))
 texture.paste(Image.fromarray(a),((span-image.width)//2,(span-image.height)//2))
 left,top,right,bottom=texture.getbbox()
 assert min(left,top,span-right,span-bottom)>=.15*span
 texture.save(stage/(name+'.png'))
 print(name,texture.getbbox(),np.count_nonzero(pts),bounds)

 # no pixels survive outside the creature mask
 assert texture.getchannel('A').getextrema()==(0,255)
doc=Image.new('RGB',(780,288),(16,22,42))
for j,name in enumerate(('AzureLoong','TidalFork','Ibis','FireFan')):
 i=Image.open(stage/(name+'.png'))
 doc.paste(i,(j*188-20,6),i)
doc.save(base/'Build/Regent17-components.png')
