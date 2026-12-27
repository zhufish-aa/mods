"""Package 60 Hz combat takes with their exact PCM audio and a silent 1/4×
copy. Chapter files and the one-file player can also be built separately.
"""
import argparse
import base64
import json
from pathlib import Path
import shutil
import subprocess
import tempfile
import wave

home=Path(__file__).resolve().parent
repo=home.parents[1]
art=repo/"Aftertides/Assets/Harbour"
groups={
    "Guardians":[10,11,12,15,17,13,14],
    "Dodge":[24,23,25,26],
    "Counterfire":[27],
    "Replies":[28,29,30,31,32],
    "Sprint":[33,34],
    "Gunnery":[1,2,3,4,5,6,7,8,9],
    "Boarding":[20,21,22],
    "Interrupt":[18,19]
}
# Scene order, name, stage, atlas row count, action labels referencing
# actual (0-based) effect start ticks. No editorial timing data in game code.
cast={
 27:('鲸叉战船长','百灯夜航','RainHarpoon',1,[('Gas','开火'),('Pierce','贯穿'),('Revenant','连射'),('Thrust','突刺'),('Draw','拔刀'),('Sever','回斩'),('Plunge','下劈'),('Pyre','幽火')]),
 13:('失帆巡洋舰','天海倒灌','Sailbreak',4,[('Broadside','舷炮'),('Bay','投弹'),('PowderKeg','引爆'),('LongNine','重炮'),('Shrapnel','空爆')]),
 12:('搁浅拾荒船','雾潮泛岸','Beachcomber',4,[('Skid','冲撞'),('Hurl','抛弹'),('Tiller','落点')]),
 14:('无岸船长','百灯夜航','ShorelessCaptain',6,[('Revenant','连射'),('Thrust','突刺'),('Draw','拔刀'),('Incision','刀痕'),('Sever','回斩'),('Plunge','下劈'),('Pyre','幽火')]),
 10:('守库巨钳','回潮滩','VaultClaw',4,[('Catch','开箱'),('Nipper','合钳'),('Tiller','重砸'),('Hew','裂板')]),
 11:('盐晶巨螺','汐肺窟','CrystalWhelk',4,[('Nacre','聚晶'),('Gas','吐晶'),('Chalk','蹬地'),('Prism','晶刺')]),
 15:('旧钟浮艇','悬河埠','BelfrySkiff',4,[('Sounding','齐射'),('Leader','引雷'),('Thunder','雷击'),('Clapper','俯冲'),('Tiller','砸落')]),
 17:('根礁巨鳗','深礁河口','EstuaryMoray',4,[('Gill','蓄势'),('Breakaway','突进'),('Ram','追咬'),('Vent','喷射'),('Reef','水箭命中')]),
 1:('邮路信号枪','远程','LetterPistol',1,[('Blackpowder','出膛'),('Chip','点燃')]),
 2:('穿云鲸叉','远程','RainHarpoon',1,[('Gas','出膛'),('Pierce','贯穿')]),
 3:('无岸军团炮','魔法','LegionCannon',1,[('Salvo','出膛'),('Breach','震爆')]),
 20:('雾潮泛岸','滩头','CargoHermit',6,[('Catch','开箱'),('Fang','水母'),('Dent','寄居蟹')]),
 21:('天海倒灌','高空','FloatBattery',6,[('Fang','俯冲'),('Blackpowder','浮炮'),('Gas','鱼叉')]),
 22:('百灯夜航','第三波','WakeSailor',6,[('Blackpowder','火枪'),('Point','短刀'),('Revenant','提灯')]),
 18:('招式中断','对照','VaultClaw',4,[('Nipper','反向合钳'),('Pilot','蓄力中断'),('Revenant','弹道中断')]),
 19:('减弱特效','对照','ShorelessCaptain',6,[('Revenant','弹道中断')])
}

for mobile,ref in ((23,13),(24,14),(25,15),(26,17)):
    label,_,asset,rows,cues=cast[ref]
    cast[mobile]=(label,'40% 生命',asset,rows,cues)

for k,ref,label,detail in (
    (28,14,'船长 · 横切','贴地换向'), (29,14,'船长 · 俯冲','拉开距离'),
    (30,13,'巡洋舰 · 空雷','空中布雷'), (31,15,'浮艇 · 落钟','落点引雷'),
    (32,17,'巨鳗 · 截击','水下追击'),
    (33,14,'直跑','闪电靴'), (34,14,'起跳','闪电靴')
):
    _,_,asset,rows,cues=cast[ref]
    cast[k]=(label,detail,asset,rows,cues)

def run(args,**kwargs):
    return subprocess.run([str(a) for a in args],check=True,**kwargs)

def check(file,count,rate=60,sound=True):
    text=run(["ffprobe","-v","error","-show_streams","-of","json",file],capture_output=True).stdout
    tracks=json.loads(text)["streams"]
    assert len(tracks)==(2 if sound else 1),file
    v=tracks[0]
    assert (v['width'],v['height'],v['codec_name'],int(v['nb_frames']))==(960,540,'h264',count),file
    assert abs(float(v['start_time']))<.001 and abs(float(v["duration"])-count/rate)<.002,(file,v['start_time'],v['duration'],count)
    if sound:
        a=tracks[1]
        assert a['codec_name']=='aac' and abs(float(a['start_time']))<.001 and abs(float(a['duration'])-count/rate)<.004,(file,a['duration'])

def movie(out,clips,name):
    # The concat demuxer defaults to AAC packet boundaries. Use explicit
    # video durations, and encode a single PCM stream to avoid an extra
    # audio priming delay at every cut.
    with tempfile.TemporaryDirectory(dir=out) as tmp:
        tmp=Path(tmp)
        part=tmp/'list'
        audio=tmp/'audio.wav'
        count=0
        with part.open('w') as seq, wave.open(str(audio),'wb') as mix:
            mix.setparams((1,2,44100,0,'NONE','not compressed'))
            for i,(file,n) in enumerate(clips):
                piece=tmp/(str(i)+'.mp4')
                piece.symlink_to(file.resolve())
                seq.write(f"file '{piece.name}'\nduration {n/60:.9f}\n")
                with wave.open(str(file.with_suffix('.wav')),'rb') as wav:
                    assert wav.getparams()[:3]==(1,2,44100)
                    assert wav.getnframes()==735*n,(file,n,wav.getnframes())
                    mix.writeframes(wav.readframes(wav.getnframes()))
                count+=n
        main=tmp/'normal.mp4'
        slow=tmp/'slow.mp4'
        ff=['ffmpeg','-nostdin','-v','error','-y']
        run(ff+['-copyts','-f','concat','-safe','0','-i',part,'-i',audio,'-map','0:v:0','-map','1:a:0',
                '-c:v','copy','-c:a','aac','-b:a','160k','-movflags','+faststart',main])
        check(main,count)
        # Request each captured frame once at 15 fps. No interpolation,
        # audio time stretching, or injected hold frames.
        run(ff+['-threads','2','-i',main,'-vf','setpts=4*PTS','-an','-r','15','-c:v','libx264',
                '-threads','2','-preset','veryfast','-crf','12','-movflags','+faststart',slow])
        check(slow,count,15,False)
        main.replace(out/(name+'.mp4'))
        slow.replace(out/(name+'-slow.mp4'))
        print(name,count,'frames',round(count/60,3),'seconds')

def encoded(path,kind):
    return 'data:'+kind+';base64,'+base64.b64encode(path.read_bytes()).decode()

def action_labels(key,ticks):
    labels=[]
    for name,word in cast.get(key,cast[1+(key-1)%3])[-1]:
        matches=[i for i,events in enumerate(ticks) if any(op[1]=='play' and op[2]=='Harbour/'+name for op in events)]
        if not matches:continue
        labels.append([word,matches[0]])
        if key in (2,5) and name=='Pierce' and len(matches)>1:
            labels.append(['二段',matches[1]])
        if key in (23,30) and name in ('LongNine','Shrapnel') and len(matches)>1:
            labels.append([word+' Ⅱ',matches[1]])
    return sorted(labels,key=lambda entry:entry[1])

def library(out,takes,embedded,extra,quiet):
    choices={}
    data={}
    clips={}
    streams={}
    for key,(file,n,source,folder) in takes.items():
        stem='w'+str(key)
        marks=json.loads((source/(stem+'.boxes')).read_text())
        assert len(marks)==n
        health=source/(stem+'.hurt')
        hits=json.loads(health.read_text()) if health.is_file() else []
        for frame,kind,value,grace in hits:
            assert 0<=frame<n and kind in (2,3) and value>0 and grace>0,(key,hits)
            assert any(r[0]==kind for r in marks[frame]),(key,frame,kind,'missing active lane')
        frames=json.loads((source/(stem+'.json')).read_text())['frames']
        labels=action_labels(key,frames)
        variants={'full':file}
        if extra:
            for kind in ('bare','body'):
                where=folder.with_name(folder.name.rsplit('-',1)[0]+'-'+kind)/(stem+'.mp4')
                if where.exists():
                    check(where,n)
                    variants[kind]=where
            if quiet and key<=3:
                profile,render=quiet
                small=profile/'build/fx'
                assert marks==json.loads((small/(stem+'.boxes')).read_text())
                events=json.loads((small/(stem+'.json')).read_text())['frames']
                assert action_labels(key,events)==labels
                assert len(events)==n
                quiet_clip=render/(stem+'.mp4')
                check(quiet_clip,n)
                variants['quiet']=quiet_clip
        urls={}
        for kind,path in variants.items():
            if embedded:
                slot=f'film-{key}-{kind}'
                urls[kind]='#'+slot
                streams[slot]=path
            else:
                target=out/'video'/kind/path.name
                target.parent.mkdir(parents=True,exist_ok=True)
                shutil.copyfile(path,target)
                urls[kind]=target.relative_to(out).as_posix()
        clips[key]=urls
        dealt=json.loads((source/(stem+'.dealt')).read_text()) if key==27 else []
        data[key]={'frames':n,'cues':labels,'mark':marks,'hits':hits,'dealt':dealt}
        if key in cast:
            label,area,asset,rows,_=cast[key]
            choices[key]={'name':label,'stage':area,'image':encoded(art/(asset+'.png'),'image/png'),
                'rows':rows,'order':list(cast).index(key)}
    first=next(key for key in cast if key in choices)
    title=encoded(art/'WatchConch.png','image/png')
    plain=(home/'screen.html').read_text()
    params=dict(first=first,logo=title,choices=choices,takes=data,clips=clips)
    packed=json.dumps(params,ensure_ascii=False,separators=(',',':')).replace('</','<\\/')
    assert plain.count('__HARBOUR_DATA__')==1
    lib=out/('Harbour.html' if embedded else 'index.html')
    # Keep the large ASCII payloads separate from the much smaller UTF-8
    # manifest. Parsing the manifest should not allocate every clip on a phone.
    before,after=plain.split('__HARBOUR_STREAMS__')
    with lib.open('w',encoding='utf-8') as out_file:
        out_file.write(before)
        for slot,file in streams.items():
            out_file.write(f'<script type="application/octet-stream" id="{slot}">')
            out_file.write(base64.b64encode(file.read_bytes()).decode('ascii'))
            out_file.write('</script>\n')
        out_file.write(after.replace('__HARBOUR_DATA__',packed))
    print(lib,len(data),'takes,',round(lib.stat().st_size/1048576,1),'MiB')

def main():
    p=argparse.ArgumentParser()
    p.add_argument('out',type=Path)
    p.add_argument('--proof',action='store_true',help='folder with separate clips and optional comparison passes')
    p.add_argument('--only',nargs='+',choices=tuple(groups),default=list(groups))
    p.add_argument('--no-movie',action='store_true')
    p.add_argument('--no-player',action='store_true')
    for label in ('all','quiet','guard','fleet','guns','cuts','crew','dodge','replies'):
        p.add_argument('--'+label,nargs=2,type=Path,metavar=('PROFILE','RENDER'))
    args=p.parse_args()
    out=args.out.resolve()
    out.mkdir(exist_ok=True,parents=True)
    takes={}
    for name in args.only:
        items=[]
        for key in groups[name]:
            if key<10:setting=args.guns
            elif key>=28:setting=args.replies
            elif key>=23:setting=args.dodge
            elif key>=20:setting=args.crew
            elif key>=18:setting=args.cuts
            elif key in (10,11,17):setting=args.guard
            else:setting=args.fleet
            setting=setting or args.all
            if not setting:p.error('missing capture and render paths for w'+str(key))
            folder,media=setting
            source=folder/'build/fx'
            stem='w'+str(key)
            n=len(json.loads((source/(stem+'.json')).read_text())['frames'])
            file=media/(stem+'.mp4')
            check(file,n)
            items.append((file,n))
            takes[key]=(file,n,source,media)
        if not args.no_movie:movie(out,items,name)
    if not args.no_player:
        library(out,takes,not args.proof,args.proof,args.quiet)
if __name__=='__main__':
    main()
