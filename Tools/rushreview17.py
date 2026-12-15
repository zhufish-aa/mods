"""Visual indexing of previously decoded contiguous boards in 60xN chronology, not a proof of real-time perception."""
import sys,itertools
from pathlib import Path
from PIL import Image
root=Path('Build/Review15')/sys.argv[1]
pages=sorted(root.glob('[0-9][0-9][0-9].jpg'))
for i in range(0,len(pages),4):
 rows=Image.new('RGB',(60*35,12*4*20))
 for j,path in enumerate(pages[i:i+4]):
    source=Image.open(path)
    for z in range(180):
        x=z%15*80;y=z//15*58
        if y>=source.height:break
        small=source.crop((x,y,x+80,y+45)).resize((35,20),Image.Resampling.LANCZOS)
        rows.paste(small,((z%15)*35+(j%2)*525,(z//15)*20+(j//2)*240))
 rows.crop((0,0,1050,480)).save(root/f'speed-{i//4:03}.jpg',quality=96)
