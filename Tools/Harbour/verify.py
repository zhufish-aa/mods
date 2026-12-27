"""Reject missing casts, contacts out of sync, and enabled/disabled mismatches.
Run on the range + concert recording(s), before packaging a review.
"""
from pathlib import Path
import argparse
import json
import wave
from math import cos, isfinite
from zipfile import ZipFile

from reel import groups,art
from cameras import pose


def overlaps(a,b):
    return all(max(a[i],b[i])<min(a[i]+a[i+2],b[i]+b[i+2]) for i in (1,2))


def take(folder,i,expected):
    name='w'+str(i)
    def read(ext):
        return json.loads((folder/'build/fx'/(name+'.'+ext)).read_text())
    packet=read('json')
    assert (packet['width'],packet['height'],packet['units'])==(960,540,100)
    frames=packet['frames']
    boxes=read('boxes')
    loss=folder/'build/fx'/(name+'.hurt')
    assert loss.exists() or i<10,name
    hurt=read('hurt') if loss.exists() else []
    assert len(boxes)==len(frames)>0,name
    if i!=32:assert bool(hurt)==(10<=i<=22 or i==33),name
    camera=packet.get('cameraDx',[0]*len(boxes))
    assert len(camera)==len(boxes)
    assert all(abs(dx)<=(8 if i in (33,34) else 3) for dx in camera)
    if i>=23:
        avatar=[next(a for a in row if a[0]==0) for row in boxes]
        pos=0
        xs=[]
        for p,dx in zip(avatar,camera):
            pos+=dx
            xs.append(p[1]-pos)
        rise=max(p[2] for p in avatar)-min(p[2] for p in avatar)
        assert max(xs)-min(xs)>64 and (rise==0 if i==33 else rise>47),name
        if i in (33,34):
            assert xs[-1]-xs[0]>1050 and all(b-a>=4 for a,b in zip(xs,xs[1:])),name
        assert all(abs(b-a)<12 for a,b in zip(xs,xs[1:])),(name,'warp')
    if i in (13,14,15,23,24,25,27,28,29,30,31):
        assert all(0<=x<=960-w and 0<=y<=540-h for frame in boxes
                   for kind,x,y,w,h in frame if kind in (0,1,2)),(name,'off-screen actor')
    actors={}
    audio=[]
    for tick,frame in enumerate(frames):
        for actor,op,*args in frame:
            if op=='sound':
                cue,gain=args
                assert isfinite(gain) and 0<gain<=1
                assert (art.parents[1]/'Sounds/Harbour'/(cue+'.wav')).is_file(),cue
                audio.append((tick,cue))
            elif op=='play':
                path,plane,priority,seed,start=args
                bundle,cue=path.split('/')
                assert bundle=='Harbour' and cue in expected,(name,path)
                assert actor not in actors and plane in (2,3,5)
                actors[actor]=dict(tick=tick,plane=plane,cue=cue)
            else:
                info=actors[actor]
                assert 'end' not in info,(name,op)
                assert all(isfinite(x) for x in args)
                if op=='stop':info['end']=tick
                else:info.setdefault(op,args)
    casts=list(actors.values())
    assert all('position' in a for a in casts)
    def starts(cue):
        return [a['tick'] for a in casts if a['cue']==cue]
    for tick,kind,damage,grace in hurt:
        assert 0<=tick<len(frames) and damage>0 and grace>0
        row=boxes[tick]
        player,=[b for b in row if b[0]==0]
        source=[b for b in row if b[0]==kind and overlaps(player,b)]
        assert kind in (2,3) and source,(name,tick,'outside attack')
        onset=[a for a in casts if a['tick']==tick]
        assert any(t==tick for t,_ in audio),(name,tick,'silent contact')
        if i==19:continue
        if kind==2:
            cue,hit={11:('Shatter','Shiver'),14:('Point','Nick'),33:('Point','Nick'),
                     17:('Fang','Bite'),32:('Fang','Bite'),20:('Fang','Bite') if tick==hurt[0][0] else ('Dent','Rivet'),
                     21:('Fang','Bite'),22:('Point','Nick')}.get(i,('Dent','Rivet'))
            fx,=[a for a in onset if a['plane']==5]
            assert fx['cue']==cue and (tick,hit) in audio,(i,fx,audio)
            x,y=fx['position']
            # The effect starts on the intersection, within pixel rounding.
            assert any(all(rect[1]-1<=480+x<=rect[1]+rect[3]+1 and
                           rect[2]-1<=270-y<=rect[2]+rect[4]+1
                           for rect in (player,b)) for b in source),(name,tick,x,y)
        else:
            assert any(a['cue'] in ('Shatter','Tiller','Spall','Snuff','Chip','Point','Reef','Dent') for a in onset),(name,tick)
    contacts={t for t,k,_,_ in hurt if k==2}
    if i!=19:
        assert {a['tick'] for a in casts if a['plane']==5}==contacts,name
    if i<10:
        j=(i-1)%3
        shot=('Blackpowder','Gas','Salvo')[j]
        mark=('Chip','Pierce','Breach')[j]
        assert len(starts(shot))==(2 if i<=6 else 1)
        assert len(starts(mark))==((2,4,2)[j] if i<=6 else 0),name
        for a in casts:
            if a['cue']==shot:
                assert (cos(a['rotation'][0])<0)==(4<=i<=6),name
    def pairs(warning,action,delay):
        assert starts(action) and [x+delay for x in starts(warning)]==starts(action),(name,warning,action)
        for a,b in zip((a for a in casts if a['cue']==warning),(b for b in casts if b['cue']==action)):
            x,y=a['position']
            bx,by=b['position']
            slide=sum(camera[a['tick']+1:b['tick']+1])
            assert abs(x+slide-bx)<.05 and y==by and a['scale']==b['scale'],(name,a,b)
    def lanes(effect,span,predicate):
        # Test the real CanHitPlayer interval, independent of the sprite.
        armed=[]
        for tick,row in enumerate(boxes):
            armed.append(len({(x,y,w,h) for k,x,y,w,h in row if k==3 and predicate(w,h)}))
        want=[sum(1 for t in starts(effect) if 0<=tick-t<span) for tick in range(len(boxes))]
        assert starts(effect) and armed==want,(name,effect,[(t,a,b) for t,(a,b) in enumerate(zip(armed,want)) if a!=b][:6])
    if i==10:
        assert len(starts('Hew'))>=2
        lanes('Hew',9,lambda w,h:w==44)
    if i==11:
        lanes('Prism',13,lambda w,h:w==26)
    if i in (13,23):
        broadside=starts('Broadside')
        assert len(broadside)==4 and all(b-a==17 for a,b in zip(broadside,broadside[1:]))
        assert starts('Bay')[0]>broadside[-1] and starts('Spall')
        assert len(starts('Bay'))==(6 if i==13 else 8)
        assert len(starts('Case'))==(1 if i==13 else 2)
        assert starts('Case')==starts('LongNine')
        assert [t+13 for t in starts('Case')]==starts('Shrapnel')
        assert starts('Tracer')==broadside+sum(([t]*5 for t in starts('Shrapnel')),[])
        assert [t+16 for t in starts('Fuse')]==starts('PowderKeg')
        lanes('PowderKeg',8,lambda w,h:w==62)
    if i==27:
        dealt=read('dealt')
        assert len(starts('Gas'))==len(starts('Slipstream'))==9
        assert 4<=len(dealt)<=9 and dealt[0][0]<starts('Revenant')[0],dealt
        for j,(frame,damage,life) in enumerate(dealt):
            assert frame in starts('Pierce') and (frame,'Shiver') in audio
            assert damage>0 and life>0 and (not j or life+damage==dealt[j-1][2])
            assert any(a[0]==4 for row in boxes[max(0,frame-1):frame+1] for a in row)
    if i in (14,24,27):
        assert len(starts('Revenant'))==(4 if i==24 else 3)
        assert len(starts('Point'))==(4 if i==14 else 0)
        assert all(len(starts(cue))==1 for cue in ('Thrust','Draw','Sever','Plunge','Scuttle'))
        assert starts('Thrust')<starts('Draw')<starts('Incision')<starts('Plunge')<starts('Scuttle')
        pairs('Incision','Sever',33)
        assert starts('Pyre')==[starts('Scuttle')[0]+26+7*(j//2) for j in range(6 if i==14 else 8)]
        lanes('Sever',5,lambda w,h:h==24 and w>90)
        lanes('Pyre',12,lambda w,h:w==34)
        for a in casts:
            if a['cue']=='Revenant':
                assert a['plane']==3 and a['end'] in starts('Snuff'),a
    if i in (15,25):
        pairs('Leader','Thunder',36)
        assert len(starts('Thunder'))==(3 if i==15 else 4)
        assert starts('Thunder')[-1]<starts('Clapper')[0]
        lanes('Thunder',7,lambda w,h:w==20 and h>60)
    if i in (17,26):
        assert starts('Breakaway')[0]<starts('Ram')[0]<starts('Vent')[0]
        assert starts('Vent')==starts('Spindrift') and len(starts('Vent'))>=3
    if i in (28,29):
        assert len(starts('Revenant'))==4 and not contacts
        # Same three moves, different order, same warning and counter window.
        assert all(len(starts(k))==1 for k in ('Draw','Plunge','Thrust','Incision','Sever'))
        if i==28:
            assert starts('Draw')<starts('Sever')<starts('Thrust')<starts('Plunge')
        else:
            assert starts('Plunge')<starts('Draw')<starts('Sever')<starts('Thrust')
        pairs('Incision','Sever',33)
        lanes('Sever',5,lambda w,h:h==24 and w>90)
        if starts('Scuttle'):
            assert len(starts('Pyre'))==8
            lanes('Pyre',12,lambda w,h:w==34)
    if i in (33,34):
        assert len(starts('Draw'))==1 and starts('Thrust')<starts('Draw')<starts('Sever')
        pairs('Incision','Sever',33)
        lanes('Sever',5,lambda w,h:h==24 and w>90)
        if i==33:assert len(contacts)==1 and starts('Draw')[0]<=min(contacts)<starts('Incision')[0]
        else:assert not hurt
    if i==30:
        assert len(starts('Broadside'))==4 and len(starts('Bay'))==8
        assert starts('Broadside')[-1]<starts('LongNine')[0]<starts('Bay')[0]
        assert len(starts('Case'))==2 and starts('Case')==starts('LongNine')
        assert [x+13 for x in starts('Case')]==starts('Shrapnel')
        assert len(starts('PowderKeg'))==8 and [x+16 for x in starts('Fuse')]==starts('PowderKeg')
        lanes('PowderKeg',8,lambda w,h:w==62)
        assert all(y+h<455 for row in boxes for k,x,y,w,h in row if k==3 and w==62)
    if i==31:
        assert starts('Clapper')[0]<starts('Leader')[0] and len(starts('Leader'))==5
        assert starts('Leader')[1]-starts('Leader')[0]==9
        pairs('Leader','Thunder',36)
        lanes('Thunder',7,lambda w,h:w==20 and h>60)
    if i==32:
        assert len(starts('Ram'))==2 and starts('Ram')[0]<starts('Vent')[0]<starts('Ram')[1]
        assert starts('Vent')==starts('Spindrift') and len(starts('Vent'))>=3
    if 20<=i<=22:
        expected_crew={
            20:{'Catch','Fang','Dent'},
            21:{'Fang','Blackpowder','Gas','Chip','Shatter'},
            22:{'Blackpowder','Point','Revenant','Snuff'}
        }
        assert expected_crew[i].issubset(a['cue'] for a in casts),name
        if i==22:
            fire=[a for a in casts if a['cue']=='Revenant']
            assert len(fire)>=3 and all(.74<a['scale'][0]<.78 for a in fire)
    if i in (18,19):
        cut=[(a['cue'],a.get('end')) for a in casts if a['cue'] in ('Pilot','Revenant')]
        assert cut==([('Pilot',220),('Pilot',332)] if i==18 else [])+[('Revenant',338)],cut
        assert not starts('Snuff')
        if i==19:assert len(casts)==1 and 'color' in casts[0]
    return casts,audio,boxes,hurt


def main():
    args=argparse.ArgumentParser()
    args.add_argument('profile',type=Path,help='range and concert recordings')
    args.add_argument('--sparse',type=Path,help='separate sparse recording (optional)')
    args.add_argument('--pack',type=Path,default=art.parent/'Effekseer/Harbour.efkpack')
    opt=args.parse_args()
    with ZipFile(opt.pack) as z:
        assert z.testzip() is None
        expected={Path(f).stem for f in z.namelist() if f.endswith('.efkefc')}
        assert set(pose)==expected
    used=set()
    sounds=set()
    total=0
    for i in sorted(i for group in groups.values() for i in group):
        casts,audio,marks,hurt=take(opt.profile,i,expected)
        used.update(a['cue'] for a in casts)
        sounds.update(sound for _,sound in audio)
        total+=len(marks)
        print(f'w{i}: {len(marks)} ticks, {len(casts)} starts, {len(audio)} sounds, {len(hurt)} damage events')
        if opt.sparse and i<=3:
            small,fx,bounds,hits=take(opt.sparse,i,expected)
            assert bounds==marks and fx==audio and hits==hurt
            assert all(a.get('color')==[199,204,210,190] for a in small)
            assert [(a['tick'],a['cue']) for a in small]==[
                (a['tick'],a['cue']) for a in casts if a['cue'] not in ('Ember','Slipstream','Furnace')]
    # The sole control change comes after the wind-up. Compare in world
    # coordinates so a camera shift cannot conceal a mid-swing correction.
    # The subsequent dive starts a fresh approach and may choose a new position.
    data=opt.profile/'build/fx'
    def locked(key):
        trace=json.loads((data/f'w{key}.json').read_text())
        uses=json.loads((data/f'w{key}.boxes').read_text())
        x=0
        route=[]
        end,=[t+5 for t,row in enumerate(trace['frames'])
              if any(event[1]=='play' and event[2]=='Harbour/Sever' for event in row)]
        for dx,row in zip(trace['cameraDx'],uses,strict=True):
            x+=dx
            route.append([(k,l-x,t,w,h) for k,l,t,w,h in row if k in (1,2) or k==3 and h==24])
        return route[:end]
    assert locked(33)==locked(34),'captain steered into the jump'
    for cue in sounds:
        with wave.open(str(art.parents[1]/'Sounds/Harbour'/(cue+'.wav')),'rb') as track:
            assert (track.getframerate(),track.getsampwidth(),track.getnchannels())==(44100,2,1)
    assert len(used)>=53 and expected==used,sorted(expected-used)
    all_sounds={f.stem for f in (art.parents[1]/'Sounds/Harbour').glob('*.wav')}
    assert len(sounds)>=40 and all_sounds==sounds,sorted(all_sounds-sounds)
    print(f'{len(used)} projects • {len(sounds)} distinct sounds • {total} ticks')
if __name__=='__main__':
    main()
