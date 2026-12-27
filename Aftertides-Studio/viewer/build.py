"""Build a self-contained, offline viewer from the original Aftertides .efkpack files."""
import argparse
import base64
from hashlib import sha256
from io import BytesIO
import json
from pathlib import Path
import struct
from urllib.request import urlopen
from zipfile import ZipFile
import zlib
if __package__:
    from .crest import CREST, sequence
else:
    from crest import CREST, sequence

HERE = Path(__file__).resolve().parent
RUNTIME = HERE/'runtime'
VERSION = '1.80.8'
WEBGL = 'https://github.com/effekseer/Effekseer/releases/download/1808/EffekseerForWebGL1.80.8.zip'
LICENSE = 'https://raw.githubusercontent.com/effekseer/EffekseerForWebGL/accb827e32e60d3986fe9924237ebe81d98b55f0/LICENSE'
# Display order, inventory icon and the effect names used by LavaFang.cs and WakeFlux.cs.
WEAPONS = [
    *((title, 'Armory/Weapons/'+key, spec) for title,key,_,spec in CREST.values()),
    ('断刻长刀','Armory/Weapons/SandGlass','Hammerfall 重劈与剑气 Drawsteel 上挑 Passado 突刺 Riftwave 离刃 Resolve 蓄力 Poise 蓄满 Snapcut 拔刀 Chronocut 交错斩 Tinsel 刀锋命中'),
    ('霆轨双铳','Armory/Weapons/TwinTide','Arcbolt 击发与贯穿 Railshot 雷矢 Ionspall 电弧击穿'),
    ('琥萤杖','Armory/Weapons/MarshWisp','Honeyspark 抛洒琥珀 Firefly 振翅 Cinderpop 花粉燃起'),
    ('蒸汽拳杖','Armory/Weapons/TinFin','Pilejack 活塞冲拳 Scuttle 悬停 Clangor 撞击排气'),
    ('潮铃杖','Armory/Weapons/RoofWhale','Medusa 喷水 Float 浮游 Splume 命中水花'),
    ('星涌法杖','Armory/Weapons/LampBook','Twinfall 星弹与星涌 Starwake 星光洪流 AstralBurst 星火迸裂'),
    ('翠羽长弓','Armory/Weapons/KiteFan','Longspur 拉弓齐射 Pinion 三箭飞行 Barb 碎芒'),
    ('赤膛连铳','Armory/Weapons/Rose','Redline 后坐与抛壳 Slug 穿甲弹 HotChip 铁火飞溅'),
    ('花翎短杖','Armory/Weapons/SeedStar','Needlewing 悬停点射 Hover 振翅 Dew 花刺命中'),
    ('跃潮短杖','Armory/Weapons/TidalSoul','Porpoise 下潜与跃击 Sounding 摆尾 Brine 水花'),
    ('熔日巨剑','Armory/Weapons/WhalebinderBlade','Headsman 重劈与剑气 Lunge 突刺 Ripcut 挑斩与反斩 Sunblade 离刃剑气 Cleave 重击'),
    ('碧潮双刃','Armory/Weapons/BellHorn','Castoff 抛刃折返 Skate 近身旋斩 Wheelride 回旋飞刃 Scissor 接刃双斩 Grind 刃击'),
    ('沧渊权杖','Armory/Weapons/WhalebinderBook','Geyser 合流与上涌 Estuary 施法 Foamshock 水压冲击'),
    ('穿林重弩','Armory/Weapons/SeedKite','Arbalest 发射与分裂 Flechette 贯穿弩矢 Splitwood 破甲'),
    ('碎星长弓','Armory/Weapons/WellBow','Longdraw 引弦与放箭 Prism 贯穿光箭 Starcrack 晶裂'),
    ('溯月长刀','Armory/Weapons/EbbThread','Drawtide 上挑破浪 Rift 刃风与二次翻卷 Moonfall 右键下劈 Verdict 落斩 Nick 切痕'),
    ('铸炉重炮','Armory/Weapons/CogRail','Howitzer 开火与贯穿 Warhead 炮弹 Wildfire 熔火命中'),
    ('日冕权杖','Armory/Weapons/Beacon','Helios 三重天光 Prayer 举杖 Sunburst 日光命中'),
    ('踏玉狮杖','Armory/Weapons/Ceramic','Pounce 凌空扑击 Crouch 待命 Jadebreak 碎玉'),
    ('雷鳍杖','Armory/Weapons/BellowsEel','Disrupt 双段放电 Glide 游弋 Ampere 电击'),
    ('烬山巨剑','Armory/Weapons/SunArc','Dragcut 拖刃上挑 Stoke 贯穿横斩 Caldera 崩山重劈 Sunrise 上挑剑气 Brand 横斩剑气 Landslide 重劈剑气 Scoria 碎岩'),
    ('冥锋剑杖','Armory/Weapons/SaintBell','Revenant 灵剑突刺与坠击 Vigil 待命 Riposte 剑锋命中'),
    ('碧牙蛇杖','Armory/Weapons/Orchid','Sidewinder 蓄势扑咬 Nest 游弋 Venom 毒牙命中'),
    ('暴风权杖','Armory/Weapons/SkyHorn','Maelstrom 龙卷 Zephyr 引风 Gust 风压'),
    ('极霜法杖','Armory/Weapons/FrostLyre','Serac 三连冰枪 Splinterice 冰裂'),
    ('熔狱链锤','Armory/Weapons/VesperLoom','Brimstone 抛锤与回拉 Clang 锤击'),
    ('烈羽猎隼','Armory/Weapons/LongitudeTern','Stooping 双俯冲 Soaring 振翅 Talon 扑击'),
    ('绯月战镰','Armory/Weapons/CourtyardWaltz','Hooklift 上挑 Rend 回劈 Reaping 旋斩与三道猩红月牙 Bloodwheel 右键回旋镰 Drain 撕裂'),
    ('破晓圣剑','Armory/Weapons/NorthStar','Sunfall 下劈 Sunsurge 反挑 Daystar 终结重斩 Rayburst 破甲'),
    ('星陨魔典','Armory/Weapons/Organ','Bolide 陨星 Starfall 群星坠落 Folio 书页引星 Stardrop 星屑爆发'),
    ('绯烬太刀','Armory/Weapons/WellWinch','Unsheathe 一式·拔刀 Backcut 二式·反撩 Sundering 三式·重劈 PyreCut 右键燎原 Bloodsteel 斩击命中'),
    ('岚牙飞斧','Armory/Weapons/MangroveHeel','Tomahawk 旋出与折返 Splinter 斧刃命中'),
    ('紫霆权杖','Armory/Weapons/ColdVotive','Discharge 贯穿闪电 Fulmination 右键雷暴 Capacitor 杖尖 ArcBurn 电击命中'),
    ('白磷火箭筒','Armory/Weapons/AddressToSea','Booster 火箭 Battery 右键齐射 Exhaust 尾焰 Detonation 引爆 Spall 破片命中'),
    ('霜翎长弓','Armory/Weapons/KilnBead','Hailshot 冰箭 Whiteout 第三箭 Bowstring 弓弦 Rimebreak 碎冰命中'),
    ('圣铸巨锤','Armory/Weapons/IvoryKey','Forgefall 落锤与余震 Fault 地裂 Crush 命中'),
    ('爆裂拳铠','Armory/Weapons/NectarMoth','Drive 直拳 Hook 上勾拳 Knockout 第三拳 Smash 拳击命中 Ruin 重拳命中'),
    ('翠隼狙击枪','Armory/Weapons/CloudMail','Sabot 穿甲弹 Breach 右键破片弹 Blast 枪口 ExitWound 贯穿命中'),
    ('沧泉杖','Armory/Weapons/UndertoneJar','Spring 涌泉 Wellcast 杖尖 SplashHit 水击命中'),
    ('夜裁魔剑','Armory/Weapons/MidnightRain','Judgment 三连坠剑 Decree 右键终裁 Invoke 起手 Sever 刺穿命中'),
    ('逐岚弩','Armory/Weapons/Draftsman','Squall 贯穿风矢 Shear 第三箭分流 Twister 右键风卷 Nock 离弦 JetDust 命中'),
    ('熔日重炮','Armory/Weapons/EmberLift','Sunjet 熔流 Daybreak 右键日落 Primer 炮口点火 Slag 命中'),
    ('蚀夜榴弹炮','Armory/Weapons/PlumeSpool','Gravity 暗核与坍缩 Collapse 裂隙 UmbraDust 命中'),
    ('绯羽飞刀','Armory/Weapons/PilgrimLine','Scissors 交错投掷 Downpour 第三投俯冲 Bloodsilk 命中'),
    ('霆击长枪','Armory/Weapons/GiltEscapement','Jab 突刺 Overload 第三击放电 Uppercut 右键挑雷 Spark 命中'),
    ('翠风刀','Armory/Weapons/ReedCurtain','Jade 风斩 Flourish 第三刀 Gale 飞行风刃 Whirl 右键旋斩 JadeChips 命中'),
    ('霜月大剑','Armory/Weapons/ShoreOfAll','Moonbreak 上挑与回斩 Rumble 贴地冲击 MoonDust 命中'),
    ('冰棘杖','Armory/Weapons/HourTulip','Glacier 裂地冰峰 Shatter 右键瞬冻 Frostcast 杖尖凝霜 FrostChips 命中'),
    ('雷铜重铳','Armory/Weapons/FugueReel','Longshot 重弹贯穿 Rebound 右键召回 Breech 枪口焰 Percussion 命中'),
    ('陨火杖','Armory/Weapons/GlassCorsage','Meteor 陨火冲击 Firecast 杖尖点火 Carbon 命中'),
    ('怒潮权杖','Armory/Weapons/OceanCadenza','Tidewall 高压水流 SaltSpray 命中水花'),
    ('燧砂霰弹枪','Armory/Weapons/SandFerry','Sandshot 双响砂弹 Volley 第二发 Silica 命中'),
    ('引雷枝','Armory/Weapons/PupilMirror','Thunder 逐次落雷 Rain 命中'),
    ('霜焰双杖','Armory/Weapons/LunarEstuary','Frostfire 冰矛追焰 EmberLance 追焰 Spindrift 命中'),
    ('燎原杖','Armory/Weapons/UmbraFolio','Fireball 火球爆裂 Inferno 爆燃 FlameJet 右键喷火 Cinders 命中'),
    ('赤熔牙','Gear/LavaFang','LavaFang 熔浪斩击 Backdraft 蓄力火流 Kindle 剑身聚焰'),
    ('青芽弓','Armory/Weapons/WickPost','Briar 青芽箭矢 Quill 离弦 Thickets 嫩叶荆棘'),
    ('赤铜短刃','Armory/Weapons/LeewardKnot','Copper 赤铜弧斩 Clink 击中火星'),
    ('碎岩锤','Armory/Weapons/KintsugiFan','Mallet 震地重击 Shale 碎岩迸裂'),
    ('潮泡杖','Armory/Weapons/GlazeSeal','Pearl 流光潮泡 Wake 水流尾迹 Spray 飞溅水花'),
    ('绯棘书','Armory/MantleCup','Bramble 绯棘贯刺 Rosette 绯红花影'),
    ('霜旋刃','Armory/Hoarfork','Rime 回旋霜刃 Flurry 风雪尾迹 Frostchip 碎冰'),
    ('蛛丝弩','Armory/Weapons/GlacierComb','Thread 蛛丝弩箭 SilkWake 丝线尾迹 Lace 蛛网收束'),
    ('萤石杖','Armory/Weapons/RingReader','Wisp 流光萤火 Stardust 星尘尾迹 Geode 晶爆'),
    ('没有北的地图','Armory/WindAtlas','MeridianWake 星流交斩 Northfall 命中'),
    ('黄铜回旋厅','Armory/BrassHelix','Escapement 齿轮咬合 Swarf 命中'),
    ('城阙行舟','Armory/Weapons/Portico','CloudGate 上挑回斩 Tilebreak 命中'),
    ('休止符','Armory/Weapons/Choirmaster','Cadenza 第三拍 Downbeat 连斩 Aftertone 命中'),
    ('沉管乐团','Boss/Fugue_Head_Boss','ReedJet 水柱 ReedBreath 预警'),
    ('燧火铳','Armory/Weapons/NoonShutter','Blunder 霰弹齐射 Cinder 燃烧火星'),
]

def verified(name, url, digest):
    path = RUNTIME/name
    if path.exists():
        data = path.read_bytes()
    else:
        with urlopen(url, timeout=90) as response:
            data = response.read()
    if sha256(data).hexdigest() != digest:
        raise ValueError(f'Checksum mismatch: {name}')
    if not path.exists():
        RUNTIME.mkdir(exist_ok=True)
        path.write_bytes(data)
    return data

def frame_count(data):
    # The 1.80.8 EDIT chunk stores two UTF-8 tables, then the serialized project tree.
    stream = BytesIO(data)
    if stream.read(4) != b'EFKE':
        raise ValueError('Expected EFKE')
    stream.read(4)
    while True:
        tag, size = struct.unpack('<4sI', stream.read(8))
        payload = stream.read(size)
        if tag == b'EDIT':
            break
    xml = BytesIO(zlib.decompress(payload))
    def number():
        return struct.unpack('<H', xml.read(2))[0]
    def table():
        result = {}
        for _ in range(number()):
            text = xml.read(number()).decode()
            result[number()] = text
        return result
    tags, values = table(), table()
    def nodes(depth=0):
        for _ in range(number()):
            key = tags[number()]
            value = values[number()] if struct.unpack("<I", xml.read(4))[0] else None
            yield depth, key, value
            if struct.unpack("<I", xml.read(4))[0]:
                yield from nodes(depth+1)
    root = {key: value for depth, key, value in nodes() if depth == 1}
    if int(root['StartFrame']) != 0:
        raise ValueError('Nonzero StartFrame')
    return int(root['EndFrame']) + 1

def b64(data):
    return base64.b64encode(data).decode('ascii')

def build(assets, out, *, crest_pass=None):
    runtime = verified('webgl.zip', WEBGL, 'cf52e634f7db0c46d925561341170b0c44cfb33b3299c852ee72018e18fce57e')
    license_text = verified('LICENSE', LICENSE, '9686573243a6e4732edef9e39ac1356371dc7f4a17d995bea32777e36463cb29').decode()
    with ZipFile(BytesIO(runtime)) as z:
        js = z.read('effekseer.min.js').decode()
        wasm = b64(zlib.compress(z.read('effekseer.wasm')))
    files, projects, weapons = {}, {}, []
    for pack, name in [('Fang','LavaFang'), ('Flux','Flux'), ('Overture','Overture'), ('Undertow','Undertow'), ('Surge','Surge'), ('Jet','Jet'), ('Impact','Impact'), ('Rush','Rush'), ('Breakers','Breakers'), ('Tempest','Tempest'), ('Flare','Flare'), ('Breakwater','Breakwater'), ('Shoal','Shoal'), ('Swell','Swell'), ('Crest','Crest')]:
        if crest_pass and pack != 'Crest':
            continue
        with ZipFile(crest_pass or assets/'Effekseer'/f'{name}.efkpack') as z:
            for path in z.namelist():
                data = z.read(path)
                key = f'{pack}/{path}'
                files[key] = b64(zlib.compress(data, 5))
                if path.endswith('.efkefc'):
                    if path[:-7] in projects:
                        raise ValueError(f'Ambiguous project name: {path}')
                    projects[path[:-7]] = dict(key=key, frames=frame_count(data), pack=pack)
    # A controlled comparison renders just this pack on the original
    # combat tracks. It must not replace the normal offline gallery.
    groups = ([(title, 'Armory/Weapons/'+key, spec) for title,key,_,spec in CREST.values()]
              if crest_pass else WEAPONS)
    for weapon, icon, spec in groups:
        effects = []
        fields = iter(spec.split())
        for name, title in zip(fields, fields):
            effects.append(dict(name=name, title=title, **projects.pop(name)))
        entry = dict(name=weapon, icon=b64((assets/(icon+'.png')).read_bytes()), effects=effects)
        if effects[0]['pack'] == 'Crest':
            number, = [i for i,(_,key,_,_) in CREST.items() if key == Path(icon).name]
            entry['sequence'] = sequence(number)
        weapons.append(entry)
    if projects:
        raise ValueError(f'Add these new projects to WEAPONS: {list(projects)}')
    # Share byte-identical textures, shaders and meshes across the offline packs.
    aliases, unique = {}, {}
    for key, value in list(files.items()):
        if value in unique:
            aliases[key] = unique[value]
            del files[key]
        else:
            unique[value] = key
    payload = json.dumps(dict(weapons=weapons, files=files, aliases=aliases, wasm=wasm), ensure_ascii=False, separators=(',',':')).replace('<','\\u003c')
    page = (HERE/'viewer.html').read_text(encoding='utf8')
    player = (HERE/'player.js').read_text(encoding='utf8')
    player = player.replace('/*REPLAY*/', (HERE/'replay.js').read_text(encoding='utf8').strip())
    for key, value in [('LICENSE',license_text),('RUNTIME',js),('PLAYER',player),('DATA',payload)]:
        page = page.replace('/*'+key+'*/', value)
    out.write_text(page, encoding='utf8')
    effects = [e for w in weapons for e in w['effects']]
    print(f'{out}: {len(effects)} projects, {sum(e["frames"] for e in effects)} frames, {len(files)} files')
    print(' '.join(f'{e["name"]}={e["frames"]}' for e in effects))

if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--repo', type=Path, default=HERE.parent.parent)
    parser.add_argument('--out', type=Path, default=HERE/'Aftertides.html')
    parser.add_argument('--crest-pass', type=Path, help='Complete Crest pack for a motion or material take')
    args = parser.parse_args()
    if args.crest_pass and args.out.resolve() == HERE/'Aftertides.html':
        parser.error('Use --out for a separate comparison page')
    build(args.repo/'Aftertides'/'Assets', args.out, crest_pass=args.crest_pass)
