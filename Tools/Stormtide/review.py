"""Use the studio's Effekseer 1.80.8 viewer for complete 60Hz
encounter reviews. Layers match the hooks before/after NPC and player draw.
"""
import argparse, json, os, re, subprocess, sys
from pathlib import Path
from tempfile import TemporaryDirectory
from zipfile import ZipFile
here=Path(__file__).resolve().parent
dock=here.parent/'Harbour'
repo=here.parents[1]
studio=repo/'Aftertides-Studio'
sys.path.insert(0,str(dock))
import cameras

gallery=[
    ('摇铃礁蟹','Bellback','Seabed 震地 Bite 咬合 Spit 盐晶喷出 Quartz 盐晶 Breakwater 走浪'),
    ('苇灯夫人','Reedlight','Dewfall 灯柱 Dewstop 落灯 Seed 紫珠 Gilt 金露 Sigh 吐息 Pulse 推进 Quench 碎灯'),
    ('断风鸢','GaleKite','Barb 钉羽 Draft 破风 Pinion 振翅 Keelwind 离弦 Buckle 断羽 Scree 扑地'),
    ('青瓷偶师','KilnMoth','Frit 碎瓷 Fireclay 窑火 Slipcast 弹指 Stonejaw 镇脚 Craze 裂心 Cobalt 釉刺 Enamel 夺地'),
    ('熔海螭','Caldera','Kilnfire 龙息 Coal 熔珠 Scales 鳞灰 Firemouth 吐火 Flashpoint 震源 Harrow 铲焰 Backdraft 返焰 Throat 碎岩'),
    ('凝霜角鹿','Rimehart','Crown 角尖 Hoof 踏雪 Crust 崩甲 Loose 弹开 Rime 冰棱 Knuckle 跳雹'),
    ('黄铜巡弋者','Nautarch','Lug 出膛 Penetrate 咬地 Crimp 脱扣 CoalDust 排汽 Scattershot 霰火 Grape 铅丸 HotShell 穿甲 RivetCloud 爆雷 Lanyard 抛锚'),
    ('红树先知','RootOracle','Plant 播种 Pollen 树脂弹 Sprout 破土 Bark 裂木 Shear 释压 SeedSplit 破心 RootFall 砸地 Sap 反刺 Knock 木拳'),
    ('食日圣甲','SunScarab','Umbra 日冕 Zenith 焚昼 Flareout 日落 Breach 崩解 Fleck 熔甲 Chaff 振翼 Kilnstone 熔核 Scoop 挑角 Breakshell 过热'),
    ('负城鲸','Skywhale','Thermal 乘风 Swell 破空 Keel 舷浪 Needlefish 短浪 Fluke 落鳍 Undertow 潮头 Intake 吸水 Spout 鲸息 Brume 炮口水雾 Breaker 触地 Sluice 涌柱 Vapour 喷气'),
    ('万井之瞳','WellIris','Nacre 珠光 Stalactite 晶梭 Wellhead 井沿 Plumb 悬流 Clap 裂井 Return 返照 Fissure 破瞳 Prism 释珠 Drift 下潜 Rupture 空中破压 DeepIris 镜瞳 Facet 棱光'),
    ('失火圣徒','LanternSaint','Clinker 炽炭 Match 火星 Kindle 燃油 Wicklight 掷灯 Blowback 拳风 Smite 空震 Hearth 撼地 Unmask 碎面 Spill 爆燃 HotAir 抛撒 Singe 击回 CastIron 接住 Bellows 吹火 RedSun 烈日 Wildfire 坠日 Slipfire 离焰'),
    ('逆时魟','Chronoray','Scaleglass 逆鳞 Flint 凝滞 Fry 青梭 Gorge 鳃震 Recede 折返 Skipjack 鳃射 Spindrift 破流 TemperPoint 尾刺 Hibernate 急停 Outrush 冲刺 PointBreak 断刺 Wingbeat 扇鳍 Spur 离弦 Ghostwing 回游幻翼'),
    ('沉管乐团','Fugue','Reed 青簧 Ruby 绯珠 Vent 泄压 Tongue 簧口 Piston 风炮 Headwind 气锋 SplinterStop 碎管 Backfire 回火 WickAir 进气 Sforzando 重吐 CopperSeal 咬合 PipeDust 阀屑 PressureDrop 铜臂 BowStroke 出锤 Carillon 落拍 Choir 铜管 Cantus 音压'),
]
cameras.pose.update(Seabed=3,Bite=2,Spit=2,Quartz=7,Breakwater=6)

cameras.pose.update(Dewfall=3,Dewstop=2,Seed=4,Gilt=5,Sigh=2,Pulse=4,Quench=3)

cameras.pose.update(Barb=7,Draft=6,Pinion=3,Keelwind=1,Buckle=4,Scree=3)

cameras.pose.update(Frit=8,Fireclay=12,Slipcast=3,Stonejaw=3,Craze=5,Cobalt=5,Enamel=4)

cameras.pose.update(Kilnfire=9,Coal=4,Scales=3,Firemouth=2,Flashpoint=12,Harrow=7,Backdraft=4,Throat=3)

cameras.pose.update(Crown=9,Hoof=4,Crust=5,Loose=2,Rime=5,Knuckle=8)

cameras.pose.update(Lug=3,Penetrate=4,Crimp=4,CoalDust=5,Scattershot=3,Grape=7,HotShell=5,RivetCloud=5,Lanyard=4)

cameras.pose.update(Plant=3,Pollen=7,Sprout=5,Bark=4,Shear=4,SeedSplit=6,RootFall=6,Sap=4,Knock=6)

cameras.pose.update(Umbra=4,Zenith=4,Flareout=4,Breach=6,Fleck=6,Chaff=5,Kilnstone=7,Scoop=4,Breakshell=6)

cameras.pose.update(Thermal=7,Swell=4,Keel=3,Needlefish=6,Fluke=5,Undertow=6,Intake=12,Spout=7,Brume=3,Breaker=4,Sluice=9,Vapour=4)

cameras.pose.update(Nacre=6,Stalactite=3,Wellhead=19,Plumb=13,Clap=4,Return=7,Fissure=6,Prism=2,Drift=3,Rupture=3)

cameras.pose.update(Clinker=7,Match=3,Kindle=7,Wicklight=4,Blowback=6,Smite=2,Hearth=3,Unmask=4,Spill=5,HotAir=3,Singe=2,CastIron=3,Bellows=2)

cameras.pose.update(Scaleglass=5,Flint=7,Fry=5,Gorge=2,Recede=4,Skipjack=1,Spindrift=6,TemperPoint=6,Hibernate=2,Outrush=3,PointBreak=3,Wingbeat=2,Spur=3)

cameras.pose.update(Reed=5,Ruby=3,Vent=3,Tongue=2,Piston=8,Headwind=3,SplinterStop=5,Backfire=4,WickAir=26,Sforzando=2,CopperSeal=2,PipeDust=4,PressureDrop=8,BowStroke=3,Carillon=3)

cameras.pose.update(DeepIris=11,Facet=8,RedSun=19,Wildfire=5,Slipfire=12,Ghostwing=9,Choir=16,Cantus=5)

def viewer(folder,mode,html,needed):
    packs={}
    fits={}
    base=repo/'Aftertides/Assets/Effekseer'
    table=[]
    # A catalogue without a combat trace is the standalone Stormtide
    # library. Both packs have a Nacre etc. The studio identifies the
    # displayed item by its basename, so don't mount unused Harbour names.
    for pack in ('Stormtide','Harbour'):
        if not needed and pack != 'Stormtide':continue
        root=Path(os.environ.get('STORM_PACKS',repo/'Output')) if pack=='Stormtide' else repo/'Output'
        path=(base if mode=='shipping' else root/(pack+'-'+mode))/(pack+'.efkpack')
        with ZipFile(path) as archive:
            names={Path(n).stem for n in archive.namelist() if n.endswith('.efkefc')}
            subset=names if not needed else {k for k in names if pack+'/'+k in needed}
            if not subset:continue
            if subset&fits.keys():raise ValueError(subset&fits.keys())
            cameras_used=cameras.lenses(archive,names)
            if pack=='Stormtide':
                # At the ends of the burst, a few detached fragments
                # travel farther than the animated models used for framing.
                for name in ('Spit','SplinterStop'):
                    if name in cameras_used:cameras_used[name][1]*=.85
            fits.update({n:cameras_used[n] for n in subset})
            packs[pack]=(str(path),sorted(subset))
            if pack=='Stormtide':
                for title,icon,pairs in gallery:
                    it=iter(pairs.split())
                    labels=' '.join(k+' '+zh for k,zh in zip(it,it,strict=True) if k in subset)
                    if labels:table.append((title,'Boss/'+icon+'_Head_Boss',labels))
            else:
                from runpy import run_path
                inventory=run_path(str(dock/'review.py'))['inventory']
                for title,icon,pairs in inventory:
                    it=iter(pairs.split())
                    labels=' '.join(k+' '+zh for k,zh in zip(it,it,strict=True) if k in subset)
                    if labels:table.append((title,icon,labels))
    if needed and {p+'/'+e for p,(_,items) in packs.items() for e in items}!=needed:
        raise ValueError('Missing or ambiguous projects '+str(needed))
    folder.mkdir()
    template=studio/'viewer'
    cameras.install(folder,template,fits,len(table))
    screen=folder/'viewer.html'
    screen.write_text(screen.read_text().replace('海上交锋 · 独立特效','潮主战录 · 独立特效'))
    for name in ['replay.js','crest.py','runtime']:(folder/name).symlink_to(template/name)
    player=folder/'player.js'
    player.write_text(player.read_text().replace("current.pack==='Harbour'","(current.pack==='Harbour'||current.pack==='Stormtide')"))
    src=(template/'build.py').read_text()
    a=src.index("    for pack, name in [('Fang'")
    b=src.index("                data = z.read(path)",a)
    src=src[:a]+f"""    for pack, (src, allow) in {packs!r}.items():
        with ZipFile(src) as z:
            for path in z.namelist():
                if path.endswith('.efkefc') and path[:-7] not in allow:continue
                if path.endswith('.efkmodel') and Path(path).stem.split('_')[0] not in allow:continue
"""+src[b:]
    src=src.replace('    for weapon, icon, spec in groups:',f'    for weapon, icon, spec in {table!r}:')
    (folder/'build.py').write_text(src)
    subprocess.run([sys.executable,folder/'build.py','--out',html,'--repo',repo],check=True)

def main():
    p=argparse.ArgumentParser()
    p.add_argument('profile',type=Path)
    p.add_argument('mode',choices=['bare','body','full','shipping'])
    p.add_argument('keys',nargs='*')
    p.add_argument('--out',type=Path)
    p.add_argument('--audio-only',action='store_true',help='Remix recorded cues without rerendering the unchanged frames')
    args=p.parse_args()
    profile=args.profile.resolve()
    if not (profile/'storm.profile').exists():raise RuntimeError('Use a storm review profile')
    out=(args.out or profile/'review'/args.mode).resolve()
    data=profile/'build/fx'
    out.mkdir(parents=True,exist_ok=True)
    keys=args.keys
    with TemporaryDirectory(dir=profile) as t:
        work=Path(t)
        required=set()
        content=(studio/'recorder/mix.py').read_text()
        content=content.replace("Path(__file__).resolve().parents[2]/'Aftertides/Sounds/Impact'",f"Path({str(repo/'Aftertides/Sounds')!r})")
        content=content.replace("startswith('Crest/')","startswith(('Harbour/','Stormtide/'))")
        content=content.replace("not name.isalpha()","not (name.startswith(('Harbour/','Stormtide/')) and name.split('/',1)[1].isalpha())")
        mix=work/'foley.py'
        mix.write_text(content)
        for k in keys:
            if not re.fullmatch('w[0-9]+',k):raise ValueError(k)
            trace=data/(k+'.json')
            required.update(e[2] for row in json.loads(trace.read_text())['frames'] for e in row if e[1]=='play')
            subprocess.run([sys.executable,mix,trace,out/(k+'.wav')],check=True)
        if args.audio_only:return
        viewer(work/'viewer',args.mode,out/'Effects.html',required)
        if keys:subprocess.run(['node',dock/'theatre.cjs',data,out,*keys],check=True,timeout=len(keys)*int(os.environ.get('STORM_RENDER_SECONDS','2600')))
if __name__=='__main__':main()
