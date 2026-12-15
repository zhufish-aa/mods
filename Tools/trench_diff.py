"""Inspect the pristine engine tile captures made by Sounding Lab, not PNG pixels.
The relevant number is natural tile clusters in reach of the biome. We must
NOT turn every rock within the rectangle into a reward or paint hard borders.
"""
import gzip, struct, sys, json, collections
from pathlib import Path
import numpy as np
root=Path(__file__).resolve().parents[1]/'Build'
def cells(k):
    path=sorted(root.glob(f'Trim-Driftglass{k}-*.bin.gz'))[-1]
    with gzip.open(path) as f:
        ox,oy,w,h,*pins=struct.unpack('<12i',f.read(48))
        c=np.frombuffer(f.read(),dtype='i2,u2,i2,i2,u1,u1').reshape(h,w)
    tiles={-1:'Air'};walls={}
    for line in Path(str(path)+'.tsv').read_text('utf-8-sig').splitlines():
        b,i,n=line.split('\t')
        (tiles if b=='T' else walls)[int(i)]=n
    return c,ox,oy,pins,tiles,walls
def expand(a):
    e=np.pad(a,1)
    # Chebyshev distance, i.e. visible diagonal contacts are not ignored.
    return np.logical_or.reduce([e[v:v+a.shape[0],u:u+a.shape[1]] for u in range(3) for v in range(3)])
def distance(a,maximum=24):
    d=np.full(a.shape,maximum+1,dtype=np.int16);d[a]=0
    for i in range(maximum):
        a=expand(a)
        d[(d>i)&a]=i+1
    return d
def masses(region,x0,y0):
    mask=region.copy()
    queue=collections.deque()
    h,w=mask.shape;areas=[]
    for y,x in np.argwhere(region):
        if not mask[y,x]:continue
        mask[y,x]=False;queue.append((x,y))
        count=0;lx=sx=x;ly=sy=y
        while queue:
            u,v=queue.popleft()
            count+=1;lx=min(lx,u);ly=min(ly,v);sx=max(sx,u);sy=max(sy,v)
            for i,j in ((u-1,v),(u+1,v),(u,v-1),(u,v+1)):
                if 0<=i<w and 0<=j<h and mask[j,i]:
                    mask[j,i]=False;queue.append((i,j))
        areas.append((count,lx+x0,ly+y0,sx+x0,sy+y0))
    return sorted(areas,reverse=True)
def summary(k):
    c,ox,oy,pins,tiles,walls=cells(k)
    t=c['f0'];w=c['f1'];fl=c['f5']
    m=np.isin(t,[0,1])
    def group(g):return np.isin(w,[v for v in walls if walls[v]=='Aftertides/'+g])
    o=dict(dataset=int(k),spawn=pins)
    if k in ('31','37','41'):
        subset=t[551-oy:564-oy,1754-ox:1772-ox]
        o['crop']={tiles[int(v)]:int((subset==v).sum()) for v in np.unique(subset)}
    for name in ('RootVeil','LagoonVeil','OssuaryVeil'):
        core=group(name);d=distance(core)
        coreAir=core&((fl&1)==0)
        cover=distance(coreAir,8)
        # Separate wall-adjacent exposed tiles from enclosed veins just behind faces.
        near=m&(d<=10)
        clusters=masses(near,ox,oy)
        o[name]=dict(nativeWall=int(core.sum()),directlyOpen=int((m&(cover<=1)).sum()),
            darkCores=int((m&(d==0)).sum()),near3=int((near&(d<=3)).sum()),
            near10=int(near.sum()),over64=sum(1 for a in clusters if a[0]>=64),
            maxArea=clusters[:2],veins10=int(((d<=10)&((fl&2)!=0)).sum()))
    return o
def compare(a,b):
    u,x,y,p,A,W=cells(a);v,k,l,q,B,X=cells(b)
    left=max(x,k);top=max(y,l);right=min(x+u.shape[1],k+v.shape[1]);floor=min(y+u.shape[0],l+v.shape[0])
    u=u[top-y:floor-y,left-x:right-x];v=v[top-l:floor-l,left-k:right-k]
    t1,t2=u['f0'],v['f0']
    changed=t1!=t2
    def tally(h):return int(h.sum())
    veins=((u['f5']&2)!=0)|np.isin(t1,[63,64,65,66,67,68,204])
    keeps=np.isin(t1,[10,12,14,21,26,31,34,86,105,135,137,138,314,165])
    shape=(u['f5']^v['f5'])&253
    return dict(pair=[a,b],exactPins=p==q,overlap=[left,top,right,floor],changed=tally(changed),
        lostOre=tally(veins&changed),structureDelta=tally(keeps&changed),liquidDelta=tally(u['f4']!=v['f4']),
        contourDelta=tally(shape!=0),ropeDelta=tally((shape&4)!=0),
        examples=collections.Counter((A[int(n)],B[int(m)]) for n,m in zip(t1[changed],t2[changed])).most_common(12))
if __name__=='__main__':
    for k in sys.argv[1:]:
        v=compare(*k.split(':')) if ':' in k else summary(k)
        doc=json.dumps(v,ensure_ascii=False,indent=2,default=int)
        (root/f'TrimStats-{k.replace(":","_")}.json').write_text(doc,encoding='utf8')
        print(' '.join(doc.split()))
