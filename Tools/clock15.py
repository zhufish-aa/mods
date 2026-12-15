"""Audit real ordered court trial draws. One occurrence = uninterrupted per-cast sample.
Truncated casts remain censored, never counted as complete. 'pre'/'front' are GPU
queue mask names, not a claim of visible on-screen luminance or human difficulty.
"""
from pathlib import Path
from collections import defaultdict
import csv,sys,re
d=Path(__file__).resolve().parents[1]/'Build'
rules=((54,100,118,'Billow'),(64,119,139,'Veil'),(60,73,100,'Fuller'),(78,147,173,'Mantle'))
keys=('id','phase','start','warning','firstShape','firstDamageGate','lastDamageGate','lastFrame','touch','delay','identity','rendered','ok')
def audit(tag):
    output=d/(tag+'-cue.csv')
    import json,subprocess as sp
    videos=list(d.glob(tag+'*.mp4'))
    framecount=None
    if len(videos)==1:
        framecount=int(json.loads(sp.check_output([r'E:\ffmpeg-master-latest-win64-gpl-shared\bin\ffprobe.exe','-v','error','-show_entries','stream=nb_frames','-select_streams','v:0','-of','json',videos[0]]))['streams'][0]['nb_frames'])
    summary=defaultdict(lambda:[0,0,0,0,0,0])
    shots=[]
    for p in sorted(d.glob(tag+'-*.tsv')):
        m=re.match(re.escape(tag)+r'-(\d+)\.(\d+)\.(\d+)\.(\d+)\.(\d+)\.(\d+)\.(\d+)-(-?\d+)\.tsv$',p.name)
        if not m: continue
        lane=int(m[4]); off=int(m[8])
        with p.open(encoding='utf-8-sig') as f: data=list(csv.DictReader(f,delimiter='\t'))
        events=[]
        for x in data:
            if int(x['age'])==1 or not events: events.append([])
            events[-1].append(x)
        for rows in events:
            def first(func):
                return next((int(x['tick']) for x in rows if func(x)),None)
            def marks(x):
                return set((x['pre']+';'+x['front']).split(';'))
            def on(x):return int(x['gate'])==1
            start=int(rows[0]['tick'])
            ph=int(rows[0]['phase']); release,last,duration,body=rules[ph]
            end=int(rows[-1]['age']); ident=rows[0]['cast']
            warns=first(lambda x:'NoiseRibbon' in marks(x))
            live=first(on); art=first(lambda x:body in marks(x))
            closed=max((int(x['tick']) for x in rows if on(x)),default=None)
            if len(rows)!=end or any((x['cast']!=ident or int(x['tick'])!=start+i or int(x['age'])!=i+1 or int(x['phase'])!=ph) for i,x in enumerate(rows)): raise AssertionError((p,start,ph,'missing step'))
            if any(on(x)!=(release<=int(x['age'])<=last) for x in rows):raise AssertionError((p,start,ph,'gating'))
            if any(int(x['touch'])!=int(on(x) and int(x['actor'])) for x in rows):raise AssertionError((p,start,ph,'touch'))
            issues=[]
            if live!=art: issues.append('first exposure')
            if warns!=start:issues.append('warning')
            if any('NoiseRibbon' not in marks(x) and int(x['age'])<release for x in rows):issues.append('missing warning frame')
            if any(body not in marks(x) and on(x) for x in rows):issues.append('no active body')
            verdict=', '.join(issues) if issues else ('complete' if end==duration else 'cut@'+str(end))
            contact=first(lambda x:int(x['touch']))
            rendered=sum(bool(x['pre'] or x['front']) for x in rows)
            covered=all(x['pre'] or x['front'] for x in rows if int(x['age'])<=last)
            if not framecount or start>=framecount or framecount<=start+min(last,end)-1:
                issues=[]
                verdict='NO FULL DRAW SAMPLE'
            if issues: print('REVIEW',p.name,start,ph,live,art,verdict)
            if contact is not None and contact<live:raise AssertionError()
            shots.append([p.stem,ph,start,warns,art,live,closed,int(rows[-1]['tick']),contact,live-warns if live and warns else None,ident,rendered,verdict])
            v=summary[ph,lane]
            for i,u in enumerate([live!=None,contact!=None,bool(issues),bool(framecount and start+duration<=framecount and end==duration and covered),end<duration,live==None]):v[i]+=int(u)
    if not shots:raise RuntimeError('No telemetry for '+tag)
    with output.open('w',encoding='utf-8-sig',newline='') as f:
        w=csv.writer(f);w.writerow(keys);w.writerows(shots)
    print(tag,'total',len(shots),'[phase, lane]: live, touch, issues, full-window, truncated, no live')
    for k,v in sorted(summary.items()):
        if k[1] in [5,6] or k[0]==3 or v[2] or not tag.startswith('Court'):print(k,v)
if __name__=='__main__':
    for tag in sys.argv[1:]:audit(tag)
