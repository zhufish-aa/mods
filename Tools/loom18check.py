from PIL import Image
from pathlib import Path
p=Path("Aftertides/Assets/Wardrobe")
s=Image.new('RGBA',(800,406),(85,88,76,255))
for j,part in enumerate(["Helm_Head","Boots_Legs","Coat_Body"]):
 a=Image.open(p/f'AtelierRubyCourtGuard{part}.png').convert('RGBA')
 s.alpha_composite(a.crop((0,0,min(a.width,360),224)).resize((a.width*2,224*2),Image.Resampling.NEAREST),(0 if j==2 else 642+80*j,0))
 def b(row,col):return a.crop((40*col,56*row,40*col+40,56*row+56)).getbbox()
 print(part,[b(y,0) for y in range(a.height//56)] if j!=2 else [[b(y,x) for x in range(9)] for y in range(4)])
s.save("Build/Loom18check.png")
