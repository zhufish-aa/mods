import csv,math,statistics,sys,re,itertools
from pathlib import Path
def read(f):
    with f.open('r',encoding='utf-8-sig') as io:
        return [dict((k,float(v) if v.strip() else 0) for k,v in x.items()) for x in csv.DictReader(io)]
def spans(frames,key):
    starts=[]
    for v,g in itertools.groupby(frames,key=lambda j:j[key]>0):
        g=list(g)
        if v: starts.append((int(g[0]['tick']),len(g)))
    return starts
tag=sys.argv[1];rows=[]
for f in sorted(Path("Build").glob(tag+"-20*.music.csv")):
    m=read(f);v=read(f.with_name(f.name.replace('.music','.voices')))
    if not m:continue
    key=f.name[len(tag)+1:].split('.music')[0];offset=int(key.split('101-')[-1]);s=key.split('.')
    act=int(max(t['act'] for t in m));board=[t for t in v if t['alive']>0]
    guards={int(i):[t for t in board if t['hand']==i] for i in sorted(set(t['hand'] for t in board))}
    start=next((t['t'] for t in board if t['alive']==2),-1)
    both=sum(t['alive']==2 for t in board)//2;on=0
    for k,g in itertools.groupby(board,lambda v:v['t']):
        if sum(t['seen'] for t in g)==2:on+=1
    hi=int(max(t['max'] for t in v));count=lambda name: len(spans(m,name));peak=lambda name: int(max(t[name] for t in m))
    hit=[int(t['tick']) for t in m if t['age']==0];ans=','.join(map(str,hit));countdown=lambda k:sum(t[k]>0 for t in m)
    moves=sum(abs(m[j+1]['heroX']-t['heroX']) for j,t in enumerate(m[:-1]))
    row=dict(school=s[1],input=s[3],offset=offset,frames=len(m),hp=int(m[-1]['hp']),player=int(m[-1]['life']),act=act,peak=peak('body'),fan=peak('rose'),screen25=sum(t['body']>=25 for t in m),wing=count('arc'),ports=count('offered'),answer=ans,fire=count('fireDive'),sea=count('tideDive'),touchF=countdown('fireTouch'),touchT=countdown('tideTouch'),guardHP=hi,begin=int(start),duet=both,view=on,swim=round(moves))
    rows.append(row)
    if offset==0 or s[3]=='6':
        print('C{school}/L{input} x{offset} t={frames} life={player} queen={hp} m={act} visible={peak}/{fan} f25={screen25} answer={answer} charges={fire}/{sea} contact={touchF}/{touchT} guard={guardHP} both={view}/{duet}'.format(**row))
with Path("Build",tag+"-court.csv").open('w',encoding='utf-8-sig',newline='') as o:
    wr=csv.DictWriter(o,fieldnames=list(rows[0]));wr.writeheader();wr.writerows(rows)
print('controlled runs:',len(rows),'full:',sum(r['hp']<=0 for r in rows),'peakOwn:',max(r['peak'] for r in rows),'visibleBoth:',sum(r['view'] for r in rows),'activeBoth:',sum(r['duet'] for r in rows))
