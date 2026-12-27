"""Crest inventory, shot selection and compact 60 Hz controller tracks.

Run with the CloudStage build/fx directory after recording. Tracks contain
Effekseer control calls, never textures, geometry, raster frames or damage.
"""
import argparse
import base64
import json
from pathlib import Path
import zlib

SHOTS = Path(__file__).with_name('tracks')
# id -> display name, weapon key, full-cast poster tick, editable projects
CREST = {
    2: ('打水漂的月亮', 'SkipperTile', 110,
        'Skipstone 月片 Ripple 点水 Surf 落水 Plummet 垂落涌泉 Palm 引水 Dewbreak 飞沫'),
    11: ('削风燕', 'StormVane', 7,
         'Crosswind 双风刃 Vane 杖尖 Jetstream 风道 Windward 风压 Aircut 切入'),
    18: ('沸石荚', 'PumicePod', 13,
         'Fumarole 火山喷发 Kindling 枪焰 Pumice 黑石 Ashtrail 余焰 Meltstrike 爆裂'),
    82: ('穿梭', 'WhalebinderBow', 16,
         'Trebled 三连射 Shuttle 飞梭 Undertint 水迹 Flecks 碎屑 Backdraw 引弦 Mooring 锚点 '
         'Stitch 折返 Gilt 回梭 Comet 金色尾迹 Keen 贯穿'),
    4: ('背钟小工', 'SaltPorter', 11,
        'Bellcrab 蟹钳 Tinker 待机 Kickup 扬尘 Chime 敲钟'),
    12: ('纸上晴空', 'Foldling', 22,
         'Paperkite 俯冲 Flutter 待机 Paperwake 飞掠 Chaff 碎纸'),
    20: ('小小火山', 'CoalSnail', 10,
         'Ventling 熔螺 Smoulder 待机 Livecoal 热核 Clinker 余烬 Firewake 火尾 Coalburst 炭爆'),
    24: ('雪印', 'WinterHare', 29,
         'Snowfoot 跃击 Sniff 待机 Froststamp 冰花 Snowdust 雪粉 Snowrush 奔袭 Hoarfrost 冰裂'),
    36: ('负阳虫', 'WaxBeetle', 8,
         'Amberwing 甲虫 Drone 待机 Sunstone 琥珀 Amberwake 冲锋 Honeycomb 琥珀碎片'),
    44: ('瞳孔里的魟', 'LensManta', 9,
         'Glidefin 镜魟 Driftfin 待机 Incident 入射 Hinge 棱镜 Reflected 折光 Glassrush 掠击 Prismchip 晶屑'),
    52: ('偷秒狐', 'MinuteFox', 10,
         'Secondpaw 穿行 Loiter 待机 Fleet 加速 Footfall 踏印 Rewind 倒走 Ticktock 触击'),
    60: ('绯宴孔雀', 'CourtPeacock', 23,
         'Rosebird 连刺 Strut 待机 Eyelet 轻刺 Pennon 重刺 Bendback 轻刺余光 Furl 重刺余光 Heartpin 远刺 Rouge 命中'),
    72: ('守塔人', 'Watchling', 119,
         'Owlglass 提灯 Hoot 待机 Lamplight 探照 Glassdust 遇墙 Flint 命中'),
    76: ('一尾两乡', 'TwoHomes', 112,
         'Twinfin 分流 Shoalmates 待机 Brightfin 明鳍 Daycurrent 暖流 Darkfin 暗鳍 Nightcurrent 寒流 Bubbles 水泡'),
    84: ('应鲸弦', 'WhalebinderHarp', 118,
         'Bluecalf 幼鲸 Skim 冲水 Echo 回声 Sunwash 水迹 Blowhole 喷水 Soundwave 破浪'),
}


def extract(folder, partial=False):
    SHOTS.mkdir(exist_ok=True)
    for number, (_, _, poster, spec) in CREST.items():
        file = f'w{number}.json'
        if partial and not (folder/file).exists():
            continue
        trace = json.loads((folder/file).read_bytes())
        if trace.get('leadIn') or poster >= len(trace['frames']):
            raise ValueError(f'Invalid shot length: {file}')
        records = []
        actors = {}
        expected = {'Crest/'+s for s in spec.split()[::2]}
        for events in trace['frames']:
            tick = []
            for command in events:
                i, op, *params = command
                if op == 'sound':
                    continue
                if op == 'play':
                    if params[0] not in expected:
                        raise ValueError(f'Unknown project in {file}: {params[0]}')
                    if i in actors:
                        raise ValueError(f'Duplicate handle in {file}: {i}')
                    actors[i] = {}
                elif i not in actors:
                    raise ValueError(f'Missing handle in {file}: {i}')
                # Position, pitch, colour and scale are absolute. Repeated
                # values have no effect, including on held or idle frames.
                if op in ('position', 'rotation', 'color', 'scale'):
                    if actors[i].get(op) == params:
                        continue
                    actors[i][op] = params
                tick.append(command)
            records.append(tick)
        if not actors:
            raise ValueError(f'No Effekseer calls in {file}')
        result = dict(width=trace['width'], height=trace['height'], units=trace['units'], frames=records)
        (SHOTS/file).write_text(json.dumps(result, separators=(',', ':'))+'\n')


def sequence(number):
    track = (SHOTS/f'w{number}.json').read_bytes()
    body = json.loads(track)
    # The contact project is last in each weapon's inventory. These ticks
    # come from the actual OnHitNPC events, not from timing an animation.
    def births(name):
        return [t for t, events in enumerate(body['frames'])
                if any(e[1]=='play' and e[2]=='Crest/'+name for e in events)]
    hits = births(CREST[number][3].split()[-2])
    opening = {2:'Palm',11:'Jetstream',18:'Kindling',82:'Backdraw',84:'Echo'}
    # Direct orders in CloudStage start on tick 94 for the smaller familiars.
    # The pumice pod only has a primary attack. Show its final round.
    cue = births(opening[number])[-1] if number in opening else 94
    if not hits or not any(e[1]=='play' for e in body['frames'][cue]):
        raise ValueError(f'Check hit and command markers for w{number}')
    return dict(name=f'Cast{number}', title='完整动作', pack='Crest',
                frames=len(body['frames']), poster=CREST[number][2], hits=hits,
                cue=cue, action='末次开火' if number==18 else '播放右键',
                track=base64.b64encode(zlib.compress(track, 9)).decode())


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    parser.add_argument('--partial', action='store_true', help='Refresh only the weapons recorded in this pass')
    args = parser.parse_args()
    extract(args.folder, args.partial)
