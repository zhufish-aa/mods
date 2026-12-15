"""Compare stage timing with the actual engine trace from the QA mod."""
from pathlib import Path
import sys,csv,itertools,statistics,math,collections
def read(path): 
    with path.open(encoding='utf-8-sig') as f: return [dict((k,float(v) if k!='source' and k!='type' else v) for k,v in row.items()) for row in csv.DictReader(f)]
def lengths(data,pred):
    return [len(list(g)) for x,g in itertools.groupby(data,pred) if x]
def row(boss,data,casts,hurts,code,phase):
    phase=int(phase);d=data;count=len(d)
    peak=lambda k: int(max(t[k] for t in d))
    busy=lambda k: round(sum((t[k]>0) for t in d)/count*100,1)
    pre=cuts=0
    for x in d:
        if x['beat']<1:continue
        if 'ageInPart' in x:
            if x['rest']<=0 or x['ageInPart']<x['rest']:continue
        elif boss!=20 or (x['beat']-1)%[384,300,264,396][phase]<[328,240,210,334][phase]:continue
        pre+=1
        if x['active']>0 or x['contact'] or x.get('guardThreat',0)>0:cuts+=1
    rests=lengths(d,lambda x:x['active']==0 and x['contact']==0)
    heard=set((x['invite'],x['answer']) for x in d if x['invite']>=0 and x['answer']!=0)
    moves=sum(abs(x['x']-y['x']) for x,y in zip(d,d[1:]))
    rises=sum(abs(x['y']-y['y']) for x,y in zip(d,d[1:]))
    damage=[x for x in hurts if d[0]['t']<=x['t']<=d[-1]['t']]
    forms=collections.Counter(x['type'] for x in casts if d[0]['t']<=x['began']<=d[-1]['t'] and x['firstActive']>=0)
    return dict(code=code,boss=boss,phase=phase,frames=count,role=code.split('.')[1],mode=code.split('.')[3],life=int(d[-1]['hp']),survived=int(d[-1]['bhp']<=0),floats=sum(v for v in forms.values()),peak=peak('visibleEcho'),screen=peak('screen'),live=busy('screen'),near=busy('within128'),close=busy('within48'),repose='/'.join(map(str,(n for n in rests if n>=36))),rest=pre,spill=cuts,dash=sum(int(x['rush']) for x in d),collisions=sum(int(x['direct']) for x in d),answer=len(heard),travelX=int(moves),travelY=int(rises),pain=sum(int(x['loss']) for x in damage),hits=len(damage),shapes=' '.join(k+':'+str(v) for k,v in sorted(forms.items())))
tag=sys.argv[1]
out=[]
for path in sorted(Path('Build').glob(tag+'*.grid.csv')):
    code=path.name.split('-')[-1].split('.grid')[0]
    boss=int(code.split('.')[0]);casts=read(path.with_name(path.name.replace('.grid','.casts')));hurts=read(path.with_name(path.name.replace('.grid','.hurt')))
    d=read(path)
    for act,items in itertools.groupby(d,lambda t:t['act']):
        r=row(boss,list(items),casts,hurts,code,act)
        r['batch']=path.name.split('-')[0]
        out.append(r)
        if len(sys.argv)>2 and sys.argv[2] in path.name:print('{code} P{phase} b{peak} n={near}% hits{hits} rest={rest} err={spill} life{life} {shapes}'.format(**r))
if out:
    with Path('Build',tag+'-pressure.csv').open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.DictWriter(f,fieldnames=list(out[0]));w.writeheader();w.writerows(out)
    print(len(out),'acts. total',sum(x['frames'] for x in out),'ticks. rest=',sum(x['rest'] for x in out),'unsafe=',sum(x['spill'] for x in out),'max=',max(x['peak'] for x in out))
    for code,g in itertools.groupby(sorted(out,key=lambda x:x['mode']),key=lambda x:x['mode']):
        group=list(g);print('lane',code,'won',sum(x['survived'] for x in group),'of',sum(x['phase']==0 for x in group),'P',max(x['phase'] for x in group),'near',round(statistics.mean(x['near'] for x in group),1),'peak', max(x['peak'] for x in group))
