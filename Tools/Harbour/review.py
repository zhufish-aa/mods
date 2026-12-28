"""Replay the exact firing stream in the official 1.80.8 WebGL build.
Use the studio's camera conventions and player, without rewriting the gallery.
"""
import argparse
from pathlib import Path
import re
import subprocess
import sys
from zipfile import ZipFile
from tempfile import TemporaryDirectory
import cameras

base=Path(__file__).resolve().parents[2]
studio=base/"Aftertides-Studio"
inventory=[
    ('邮路信号枪','Harbour/LetterPistol','Blackpowder 枪口火焰 Ember 燃烧的信号弹 Chip 碰撞'),
    ('穿云鲸叉','Harbour/RainHarpoon','Gas 高压排气 Slipstream 尾流 Pierce 贯穿'),
    ('无岸军团炮','Harbour/LegionCannon','Salvo 炮口 Furnace 炮弹 Breach 震爆'),
    ('守宝与远征','Harbour/WatchConch','Shatter 盐晶碎裂 Tiller 重锤触地 Snuff 熄灭 Thrust 突刺 Breakaway 离水 Catch 开锁'),
    ('巨钳与巨螺','Harbour/CrystalPick','Nipper 合钳 Nacre 析晶 Chalk 蹬离盐台'),
    ('浮艇与巨鳗','Harbour/QuietMask','Sounding 鸣钟 Clapper 钟锤下砸 Gill 鳃光 Reef 礁石碰撞'),
    ('舰队炮火','Harbour/SailingWing','Skid 擦地 Hurl 抛弹 Broadside 舷炮 Spall 炮弹破碎 Bay 投弹'),
    ('近身命中','Harbour/CrabSaddle','Dent 撞甲 Point 刺中 Fang 咬合'),
    ('无岸船长','Harbour/GhostDinghy','Pilot 蓄火 Revenant 幽火弹 Hone 压刀 Draw 拔刀 Incision 刀痕 Sever 回斩 Plunge 下劈 Scuttle 破板 Pyre 幽火'),
    ('重炮','Harbour/GhostTimber','Tracer 曳光 Breech 装药 LongNine 重炮出膛 Case 霰弹 Shrapnel 空爆 Fuse 引信 PowderKeg 深弹'),
    ('风暴与深礁','Harbour/UpwellingCoral','Leader 引雷 Thunder 雷击 Ram 追咬 Vent 喷射 Spindrift 水箭'),
    ('甲板与晶洞','Harbour/CrystalPick','Hew 裂板 Prism 盐晶刺')
]
def player(scratch,pack,html,moon=None,song=None):
    # Allow A/B against an earlier pack if it had fewer motions. Every
    # shipped cue still has to be accessible in the single-project viewer.
    with ZipFile(pack) as archive:
        clips={Path(name).stem for name in archive.namelist() if name.endswith(".efkefc")}
        fits=cameras.lenses(archive,clips)
    table=[]
    for group,icon,pairs in inventory:
        cells=iter(pairs.split())
        chosen=' '.join(key+' '+label for key,label in zip(cells,cells,strict=True) if key in clips)
        if chosen:table.append((group,icon,chosen))
    if {key for _,_,row in table for key in row.split()[::2]}!=clips:
        raise ValueError("Missing effect labels")
    packs={'Harbour':str(pack)}
    if song:
        packs["Whalesong"]=str(song)
        with ZipFile(song) as z:
            fits.update(cameras.lenses(z,{"Voltaic","BreakerPulse","Hatch"}))
        table.append(("深渊提灯巨鳗","Whalesong/Lantern","Voltaic 贯穿放电 BreakerPulse 雷颚 Hatch 灯卵破裂"))
    if moon:
        packs['Moonfall']=str(moon)
        with ZipFile(moon) as z:
            fits.update(cameras.lenses(z,{'Sunder','Reefbreak','Riptide','Skylight'}))
        table.append(('裂月巨螯','Moonfall/Shell','Reefbreak 翻起晶脊 Sunder 灯下破甲 Riptide 高压水炮 Skylight 月光轰击'))
    v=scratch/"viewer"
    v.mkdir()
    cameras.install(v,studio/"viewer",fits,len(table))
    for name in ("replay.js","crest.py","runtime"):
        (v/name).symlink_to(studio/"viewer"/name)
    src=(studio/"viewer/build.py").read_text()
    start=src.index("    for pack, name in [('Fang'")
    stop=src.index("            for path in z.namelist()",start)
    src=src[:start]+f"""    for pack, archive in {packs!r}.items():
        with ZipFile(archive) as z:
"""+src[stop:]
    src=src.replace('    for weapon, icon, spec in groups:',f'    for weapon, icon, spec in {table!r}:')
    (v/'build.py').write_text(src)
    subprocess.run([sys.executable,v/"build.py","--out",html,"--repo",base],check=True)

def render(scratch,profile,output,keys):
    d=profile/"build/fx"
    # Reuse the studio's original PCM mixer. At the inspection camera rate
    # every tick is recorded, including the last tick in an odd length take.
    s=(studio/"recorder/mix.py").read_text()
    s=s.replace("Path(__file__).resolve().parents[2]/'Aftertides/Sounds/Impact'",
        f"Path({str(base/'Aftertides/Sounds/Harbour')!r})").replace("startswith('Crest/')","startswith('Harbour/')")
    mixer=scratch/'mix.py'
    mixer.write_text(s)
    for k in keys:
        if not re.fullmatch(r'w[0-9]+',k):raise ValueError("Unknown scene key")
        if not (d/(k+'.mkv')).is_file():raise FileNotFoundError(k+' camera capture')
        subprocess.run([sys.executable,mixer,d/(k+'.json'),output/(k+'.wav')],check=True)
    subprocess.run(["node",Path(__file__).with_name('theatre.cjs'),d,output,*keys],
        check=True,timeout=1200*len(keys))

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument('profile',type=Path)
    parser.add_argument('mode',choices=('bare','body','full','shipping'))
    parser.add_argument('keys',nargs='*')
    parser.add_argument('--out',type=Path)
    parser.add_argument('--moonfall',type=Path)
    parser.add_argument("--song",type=Path)
    parser.add_argument('--no-film',action='store_true')
    args=parser.parse_args()
    profile=args.profile.resolve()
    if not (profile/'temporary.profile').exists():raise ValueError('Expected a Harbour QA profile')
    output=(args.out or profile/'review'/args.mode).resolve()
    output.mkdir(exist_ok=True,parents=True)
    pack=(base/'Aftertides/Assets/Effekseer' if args.mode=='shipping'
        else base/'Output'/('Harbour-'+args.mode))/'Harbour.efkpack'
    with TemporaryDirectory(dir=profile) as tmp:
        folder=Path(tmp)
        player(folder,pack,output/'Effects.html',args.moonfall,args.song)
        if not args.no_film:render(folder,profile,output,args.keys or ['w1','w2','w3'])
if __name__=='__main__':main()
