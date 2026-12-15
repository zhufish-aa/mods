from pathlib import Path
import csv, glob, sys
from itertools import groupby
def read(f):return list(csv.DictReader(open(f,encoding='utf8')))
def parse(f,strict=False):
 grid=read(f.replace('field','grid'))
 cover=read(f)
 for a,b in zip(grid,cover):
  assert a['t']==b['t'];a['span']=sum(int(b['row%d'%i])<<(i*16) for i in range(9))
  for k in ('t','ageInPart','act','rest','phrase','screen','active','within48','inside','immune','within128','contact','direct','rush'):a[k]=int(a[k])
  for k in ('x','y','ax','ay'):a[k]=float(a[k])
 return grid
def measure(rows):
 u=0;corners=[0,0,0,0];both=0
 for a in rows:
  p=a['span'];u|=p
  edge=[bool(p&t) for t in (0x0007*REP,0xe000*REP,0xffffffff,0xffffffff<<112)]
  both+=int(all(edge))
  for i in range(4):corners[i]+=int(edge[i])
 def delta(k):return int(max(a[k] for a in rows)-min(a[k] for a in rows))
 return f"{rows[0]['t']}-{rows[-1]['t']} land={sum(bool(a['span']) for a in rows)} peak={max(a['screen'] for a in rows)} union={u.bit_count()} four={both} LRTB="+'/'.join(map(str,corners))+f" near48={sum(a['within48']>0 for a in rows)} X/Y={delta('x')}/{delta('y')}"
REP=sum(1<<(i*16) for i in range(9))
def digest(tag):
 for f in sorted(glob.glob('Build/'+tag+'*.field.csv')):
  g=parse(f);print(Path(f).name.split('.field')[0],measure(g))
  if '-20.' in f:
   for (part,phase),r in groupby(g,key=lambda x:(x['phrase'],x['act'])):
    t=list(r)
    if (part in (4,7,2)or (part<0 and phase==2)):
     t=[a for a in t if a['active']>0]
     if t:print('  ',part,measure(t))
if __name__=='__main__': digest(sys.argv[1])