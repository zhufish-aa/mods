"""Knotted loom, art-direction pass 18.
Only the supplied ImageGen sheets and our composite-biped pose template are inputs.
No tML/vanilla artwork. Chroma rejection -> subpixel integration -> sharpen -> contour.
"""
from PIL import Image as I,ImageFilter as F,ImageOps
from pathlib import Path
import math
A=Path('Aftertides/Assets/Ravel')
A.mkdir(exist_ok=True,parents=True)
path=Path('Aftertides/Assets/Wardrobe')
NE=I.Resampling.NEAREST;LZ=I.Resampling.LANCZOS
def cell(file,i,ys):
 a=I.open(file).convert('RGBA')
 x=i%3;y=i//3
 b=a.crop((418*x,ys[y],418*(x+1),ys[y+1]))
 out=[]
 for r,g,l,o in b.getdata():
    green=g-max(r,l)
    if green>30 and g>=78:out.append((0,0,0,0))
    else:out.append((r,min(g,max(r,l)+14),l,o))
 b.putdata(out)
 return b.crop(b.getbbox())
def fig(i):return cell('Stage/Plate18-crown.png',i,[0,404,826,1254])
def old(i):return cell('Stage/Plate17-example.png',i,[0,418,823,1254])
def canvas(w=40,h=40):return I.new('RGBA',(w,h))
def patch(a,size,edge=True):
 b=a.convert('RGBa').resize(size,LZ).convert('RGBA')
 c=b.getchannel('A').point(lambda x:255 if x>=98 else 0)
 rgb=b.convert('RGB').filter(F.UnsharpMask(.8,165,3))
 b=rgb.convert('RGBA');b.putalpha(c)
 if not edge:return b
 outer=canvas(size[0]+2,size[1]+2);outer.alpha_composite(b,(1,1))
 rim=I.new('RGBA',outer.size,(13,15,39,255))
 rim.putalpha(outer.getchannel('A').filter(F.MaxFilter(3)))
 rim.alpha_composite(outer)
 return rim
def centered(a,size,h=40):
 b=canvas(h,h);w=int(size*a.width/max(a.width,a.height));v=int(size*a.height/max(a.width,a.height))
 p=patch(a,(w,v));b.alpha_composite(p,((h-p.width)//2,(h-p.height)//2));return b
names=['WhaleClaspHelm','WhaleWakeVisor','WhaleListeningHood','WhaleChoirCirclet','WhaleSkein','WhaleFang','WhaleQuiver','WhaleFolio','WhaleReed']
for i,n in enumerate(names):
 a=fig(i);q=centered(a,28,32) if n=='WhaleSkein' else centered(a,36);q.save(A/(n+'.png'))
 print(n,a.size, q.getbbox())
for n,k in [('WhaleMantle',5),('WhaleSoles',6)]:
 centered(old(k),36).save(A/(n+'.png'))
def emit(a,name):
 a=a.resize((a.width*2,a.height*2),NE);a.save(A/(name+'.png'))
def get(file):return I.open(path/('AtelierRubyCourtGuard'+file+'.png')).convert('RGBA')
# Original fitted 2-pixel armour loom. Preserve compatibility with body frames (not body dye).
def loom(color):
 r,g,b,a=color
 if not a:return (0,0,0,0)
 if max(r,g,b)<53:return (11,12,40,255)
 if g>.47*r and b<.73*r:return ((255,232,146,255) if g>150 else (201,117,38,255))
 v=int(.32*r+.39*g+.29*b)
 return [(19,21,54,255),(18,41,90,255),(28,67,151,255),(24,124,173,255),(51,180,200,255),(229,243,241,255)][min(5,max(0,(v-14)//39))]
def textile(part):
 a=get(part);a=a.resize((a.width//2,a.height//2),NE);a.putdata([loom(q) for q in a.getdata()]);return a
# Four independent crowns. No fake overpaint on the front of the visible face.
for i,n in enumerate(names[:4]):
 orig=fig(i)
 if i==0: orig=orig.crop((20,0,321,259))
 if i==1: orig=orig.crop((0,0,orig.width,215))
 if i==2: orig=orig.crop((0,0,orig.width,218))
 size=[(16,12),(17,11),(15,11),(18,9)][i]
 helmet=patch(orig,size)
 if i>0:
    for y in range(helmet.height):
        for x in range(helmet.width):
            if y>=[0,7,7,9][i] and x>=[0,9,8,8][i] and x<=[0,15,14,13][i]:
                helmet.putpixel((x,y),(0,0,0,0))
 a=canvas(20,560)
 for j in range(20):
    off=0 if j in (7,8,9,14,15,16) else 1
    a.alpha_composite(helmet,((20-helmet.width)//2,28*j+off))
 emit(a,n+'_Head')
body=textile("Coat_Body")
p=old(5)
plate=patch(p.crop((21,57,p.width-17,p.height-28)),(13,10),True)
for x in range(2):
 for y in [0,2]:
    body.alpha_composite(plate,(x*20+3,y*28+11))
emit(body,'WhaleMantle_Body')
# Every running/air pose keeps the sole placement from the project biped. Gold collar & ivory spur.
feet=textile("Boots_Legs")
for j in range(20):
 for x in range(1,19):
    pix=[t for t in range(17,28) if feet.getpixel((x,t+j*28))[3]>0]
    if len(pix)<2:continue
    y=min(pix)+28*j
    if x%5<3:feet.putpixel((x,y+1),(244,177,78,255))
    if len(pix)>=4 and x%6==3:feet.putpixel((x,y+2),(120,215,238,255))
emit(feet,'WhaleSoles_Legs')
# Texture lappets, displacement/rotation are continuous in the player layer. No hardcoded background.
pan=old(5);w,h=pan.size
trim=pan.crop((0,int(h*.46),int(w*.39),int(h*.89)))
trim=trim.crop(trim.getbbox())
emit(patch(trim,(8,11),False),'Silk')
emit(patch(fig(6).crop((138,31,262,194)),(7,10),False),'Feather')
emit(patch(fig(7).crop((0,155,108,285)),(6,9),False),'Pearl')
emit(patch(fig(8).crop((27,150,182,287)),(9,8),False),'Bell')
view=I.new("RGBA",(676,298),(33,49,72,255))
for j,n in enumerate(names+['WhaleMantle','WhaleSoles']):
 q=I.open(A/(n+'.png'))
 view.alpha_composite(q.resize((80,80),NE),(10+94*(j%7),12+90*(j//7)))
for j,name in enumerate(names[:4]):
 for key in ['WhaleSoles_Legs','WhaleMantle_Body',name+'_Head']:
    a=I.open(A/(key+'.png')).crop((0,0,40,56))
    view.alpha_composite(a.resize((80,112),NE),(14+96*j,180))
for i,n in enumerate(['Silk','Feather','Pearl','Bell']):
 q=I.open(A/(n+'.png'));view.alpha_composite(q.resize((q.width*3,q.height*3),NE),(412+59*i,198))
view.convert('RGB').save('Build/Ravel18-check.png')
