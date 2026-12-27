"""Check CloudStage combat, visual and audio timing. All indices start at tick zero."""
from collections import defaultdict
from pathlib import Path
import argparse
import json
import math
import re
import sys
import wave
from zipfile import ZipFile

ROOT = Path(__file__).resolve().parents[2]
sys.path[:0] = [str(ROOT/'Aftertides-Studio'), str(Path(__file__).resolve().parent)]
from reopen import chunks
from viewer.crest import CREST
from viewer.build import frame_count

# The quiet ending of each preview is deliberate. Hit events below belong to
# the stationary training target only. The command moves the whale relative
# to the wave phase, so compare its ticks with the actual NPC loss in the log.
HITS = {
    2: ('Dewbreak', [20,44,68,101]), 4: ('Chime', [11,53,107,131]),
    11: ('Aircut', [5,19,31,45,57,71,88]), 12: ('Chaff', [20,68,122]),
    18: ('Meltstrike', [6,25,44,63]), 20: ('Coalburst', [7,26,53,72,124]),
    24: ('Hoarfrost', [24,63,125,132]), 36: ('Honeycomb', [4,25,50,69,110,125]),
    44: ('Prismchip', [5,21,44,58,82,111,128]), 52: ('Ticktock', [8,28,53,74,108,136]),
    60: ('Rouge', [6,21,49,64,92,114,132]), 72: ('Flint', [4,20,44,60,84,118,140]),
    76: ('Bubbles', [5,20,41,59,80,112,142,153]),
    82: ('Keen', [15,19,23,36,40,44,57,61,65,116,126]), 84: ('Soundwave', None),
}
CUES = {
    2: {'Skip':[0,24,48], 'Drip':[7,15,31,39,55,63], 'Shore':[23,47,71], 'Toss':[90], 'Upwell':[104]},
    11: {'Slant':[0,26,52], 'Upcut':[14,40,66], 'Jetstream':[88]},
    18: {'Breech':[0,19,38,57], 'Furnace':[7,26,45,64]},
    82: {'Nock':[0,21,42], 'Thrum':[3,24,45], 'Fletch':[7,11,28,32,49,53],
         'Tension':[92], 'Lance':[110], 'Reverse':[122]},
    84: {'Pearl':[0], 'Call':[83], 'Spout':[114]},
}
ARRIVAL = dict(zip((4,12,20,24,36,44,52,60,72,76),
                   'Knell Fold Simmer Stamp Roll Lens Haste Plume Shutter Dart'.split()))
CUES.update({n: {name+'Pact':[0]} for n, name in ARRIVAL.items()})


def require(ok, message):
    if not ok:
        raise ValueError(message)


def check(take, number, lengths, sounds, scenario, log):
    key = f'w{number}'
    where = f'{key} {scenario}'
    require(take['units']==100 and not take['leadIn'], f'{where} unexpected units or lead-in')
    allowed = set(CREST[number][-1].split()[::2])
    played, heard = defaultdict(list), defaultdict(list)
    handles = {}
    contact, expected = HITS[number]
    frames = take['frames']
    for t, events in enumerate(frames):
        for i, op, *p in events:
            require(all(math.isfinite(x) for x in p if isinstance(x, (float,int))), f'{where} non-finite')
            if op == 'sound':
                name = p[0].removeprefix('Crest')
                require(p[0].startswith('Crest') and name in sounds and 0 < p[1] <= 1,
                        f'{where} wrong sound {p}')
                heard[name].append(t)
                continue
            if op == 'play':
                name = p[0].removeprefix('Crest/')
                require(p[0].startswith('Crest/') and name in allowed and i not in handles,
                        f'{where} wrong project {p}')
                handles[i] = [name, t, p[4], 1]
                played[name].append(t)
            elif op in ('root', 'stop'):
                handles.pop(i)
            elif op == 'speed':
                require(p[0]>0, f'{where} frozen animation {t}')
                handles[i][3] = p[0]
            elif op in ('position','scale','color','rotation'):
                name, start, seek, speed = handles[i]
                require(0 <= seek+(t-start)*speed < lengths[name], f'{where} exhausted {name} at {t}')
            else:
                raise ValueError(f'{where} unknown command {op}')
    require(played and heard, f'{where} empty track')
    hits = played[contact]
    if scenario in ('crowd','swarm'):
        # A voice is never delayed. Identical onsets from another copy
        # within the eight-tick window may share the first attack sound.
        audible = heard[contact]
        require(set(audible)<=set(hits), f'{where} sound without a hit')
        require(all(any(0<=t-at<8 for at in audible) for t in hits),
                f'{where} hit without a matching voice')
        if scenario=='swarm':
            require(0<len(audible)<len(hits),f'{where} no voice coalescing')
    else:
        require(hits==heard[contact], f'{where} hit sounds out of sync')
    if log:
        actual = [int(k) for k in re.findall(rf'STUDIO Contact {key} tick=(\d+) change=[1-9]', log)]
        school = {0:'Summon',2:'Ranged',3:'Magic'}[number%4]
        require(f'STUDIO Class {key} {school}DamageClass' in log, f'{where} wrong class')
        # Multiple familiars can hit in one tick. The log reports one
        # damage change per source projectile and the graphics bridge has
        # an independent short voice cap on each projectile.
        if scenario in ('crowd','swarm'):
            require(set(hits)<=set(actual) and hits, f'{where} no matching collision')
            require(all(any(0<=tick-at<3 for at in hits) for tick in actual),
                    f'{where} unrepresented damage')
            count = 8 if scenario=='swarm' else 3
            seats = re.search(rf'STUDIO Seats {key} ([0-9,]+)', log)
            require(seats and len(set(seats[1].split(',')))==count, f'{where} duplicate or missing pet')
        else:
            require(hits==actual, f'{where} damage {actual} but impacts {hits}')
    if scenario in ('normal','day'):
        require(hits==expected if expected is not None else len(hits)==4, f'{where} unexpected hits {hits}')
        for name, ticks in CUES[number].items():
            require(heard[name]==ticks, f'{where} {name} at {heard[name]}, expected {ticks}')
        if number==2:
            require(played['Palm']==heard['Toss']==played['Plummet'], f'{where} right hand timing')
        if number==82:
            require(played['Shuttle'][:3]==[3,7,11] and played['Gilt']==[122], f'{where} string timing')
        if number==18:
            require(played['Fumarole']==heard['Furnace'], f'{where} vent timing')
    if scenario=='miss':
        require(not hits, f'{where} fabricated impact')
    if scenario=='wall':
        require(played['Glassdust'], f'{where} beam failed to meet the wall')
    if scenario=='cancel' and number%4==0:
        require(not any(t>=12 for events in played.values() for t in events),
                f'{where} emitted after losing its buff')
        # Dismissing a familiar must stop the attached handles on the
        # very same tick. Detached sparks expire without further updates.
        require(frames[12] and all(e[1]=='stop' for e in frames[12]),
                f'{where} failed to detach on dismissal')
        require(not any(frames[13:]), f'{where} following a dead projectile')
    print(f'{key} {len(frames)} ticks, {len(hits)} hits, {sum(map(len,heard.values()))} sounds')
    return {k for k,v in played.items() if v}, {k for k,v in heard.items() if v}


def verify_rigs(archive):
    # Unlike the shared water, ice and ember materials, each articulated
    # part belongs to one familiar. The two fish share a single pact icon.
    rigs = json.loads(Path(__file__).with_name('rig.json').read_bytes())
    owned = defaultdict(set)
    for name, rig in rigs.items():
        item = rigs['Dusk']['item'] if name=='Dawn' else rig['item']
        owned[item].update((name, *rig.get('parts', {})))
    all_parts = set().union(*owned.values())
    for weapon, (_, item, _, names) in CREST.items():
        parts = set()
        for project in names.split()[::2]:
            info = chunks(archive.read(project+'.efkefc'))[b'INFO'].decode('utf-16le','ignore')
            parts.update(Path(t).stem for t in re.findall(r'Texture/[^\0]+', info))
        found = all_parts.intersection(parts)
        require(found == owned[item],
                f'w{weapon} wrong familiar parts, extra {found-owned[item]}, missing {owned[item]-found}')


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('folder', type=Path)
    parser.add_argument('--log', type=Path, help='Full CloudStage console output for the same take')
    parser.add_argument('--case', choices=['normal','left','near','far','cancel','miss','wall','crowd','day','swarm'],
                        default='normal')
    args = parser.parse_args()
    log = args.log.read_text() if args.log else ''
    with ZipFile(ROOT/'Aftertides/Assets/Effekseer/Crest.efkpack') as archive:
        verify_rigs(archive)
        lengths = {path[:-7]:frame_count(archive.read(path)) for path in archive.namelist() if path.endswith('.efkefc')}
    specs = [n for _,_,_,spec in CREST.values() for n in spec.split()[::2]]
    require(sorted(lengths)==sorted(specs), 'Engine/viewer inventory mismatch')
    sounds = set()
    for path in (ROOT/'Aftertides/Sounds/Crest').glob('*.wav'):
        with wave.open(str(path),'rb') as src:
            require(src.getparams()[:3]==(1,2,44100), f'Wrong format {path.name}')
        sounds.add(path.stem)
    keys = sorted(CREST)
    if args.case in ('near','far'): keys = [2,11,18,82]
    if args.case=='wall': keys = [72]
    if args.case=='swarm': keys = [44,60,84]
    if args.case=='crowd': keys = [k for k in keys if k%4==0]
    projects, events = set(),set()
    for key in keys:
        take = json.loads((args.folder/f'w{key}.json').read_bytes())
        p,s = check(take,key,lengths,sounds,args.case,log)
        projects.update(p)
        events.update(s)
    if args.case=='normal':
        require(sounds==events, f'Unused recordings {sounds-events}')
    print('PASS',args.case,len(keys),'weapons,',len(projects),'projects,',len(events),'sounds')


if __name__=='__main__':
    main()
