from pathlib import Path
import sys,collections,statistics,re,csv,math
folder=Path('Build')
def rows(pattern):
 for path in sorted(folder.glob(pattern+'*-qa.log')):
    for line in path.read_text(encoding="utf-8-sig",errors="replace").splitlines():
        if not line.startswith('TEST '): continue
        _,k,w,*rest=line.split()
        d=dict(pair.split('=',1) for pair in rest if '=' in pair)
        i,role,kt,l,ward,diff,seed,*m=k.split('.')
        foldername=path.stem[:-3]
        hp,hits=map(int,d['hurt'].split('/'))
        yield dict(batch=foldername,k=k,id=int(i),role=int(role),row=kt,input=int(l),kit=int(ward),diff=int(diff),seed=seed,
            won=int(w=='won'),t=float(d['t']),end=int(d['hp']),boss=d['boss'],count=hits,hurt=hp,hi=int(d['big']),heals=d.get('heals',-1),phase=int(d['to']),dps=int(float(d['dps'])),peak=int(d['peak']))
def heat(pattern):
 d=list(rows(pattern))
 if not d:return
 with (folder/(pattern+'-summary.csv')).open('w',newline='',encoding='utf-8-sig') as f:
    writer=csv.DictWriter(f,fieldnames=d[0]);writer.writeheader();writer.writerows(d)
 for i in sorted(set(x['id'] for x in d)):
    print(str(i).rjust(2),end=' ')
    for kit in sorted(set(x['kit'] for x in d if x['id']==i)):
        print('k'+str(kit)+':',end='')
        for diff in range(3):
            b=[x for x in d if x['id']==i and x['kit']==kit and x['diff']==diff]
            if not b: continue
            print(''.join('+' if x['won'] else str(x['phase']) for x in b),int(statistics.mean(x['t'] for x in b)),int(statistics.mean(x['hurt'] for x in b)),end=';')
    print()
if __name__=='__main__':heat(sys.argv[1])
