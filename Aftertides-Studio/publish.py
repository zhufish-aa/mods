"""Assemble the locally hosted and self-contained editions of the preview gallery."""
import argparse
import base64
import hashlib
import json
import re
import zlib
from pathlib import Path
from viewer.crest import CREST

ROOT = Path(__file__).resolve().parent
PUBLIC = ROOT / 'public'
BUILD = ROOT / 'build'
EFFECTS = {i: row[3].split()[0] for i, row in CREST.items()}
EFFECTS.update({49:'Hammerfall',74:'Arcbolt',8:'Honeyspark',28:'Pilejack',40:'Medusa',
           7:'Twinfall',10:'Longspur',58:'Redline',64:'Needlewing',80:'Porpoise',
           81:'Headsman',1:'Castoff',83:'Geyser',30:'Arbalest',42:'Longdraw',
           17:'LavaFang', 6:'Briar', 9:'Copper', 13:'Mallet', 15:'Pearl',
           19:'Bramble', 21:'Rime', 22:'Thread', 31:'Wisp', 34:'Blunder',
           27:'Escapement', 37:'CloudGate', 53:'Cadenza', 67:'MeridianWake',
           79:'Tidewall', 50:'Sandshot', 43:'Thunder', 75:'Frostfire', 35:'Fireball',
           5:'Flourish', 77:'Moonbreak', 51:'Glacier', 54:'Longshot', 59:'Meteor',
           66:'Shear', 70:'Sunjet', 62:'Gravity', 46:'Downpour', 25:'Overload',
           69:'Forgefall',61:'Knockout',38:'Sabot',3:'Spring',63:'Judgment',
           41:'Unsheathe',29:'Tomahawk',47:'Discharge',78:'Battery',14:'Whiteout',
           45:'Brimstone',68:'Stooping',57:'Reaping',65:'Daystar',55:'Starfall',
           33:'Caldera',48:'Revenant',32:'Sidewinder',39:'Maelstrom',23:'Serac',
           73:'Drawtide',26:'Howitzer',71:'Helios',16:'Pounce',56:'Disrupt'})

# Old saves keep the same item IDs. Keep their former display names searchable.
ALIASES = {
    49:['迟到的秒针','Belated Second'], 74:['昼夜双生','Countercurrent'],
    8:['芦苇夜班','Marsh Night Shift'], 28:['会认路的鱼','The Fish That Knows'],
    40:['背着家的鲸','Homeward Whale'],
    7:['苇书','Reed Psalm','双彗法杖','Twinfall'],
    10:['风筝线','Kite String'],
    58:['猩红回廊','The Red Arcade'],
    64:['夜莲籽','Midnight Seed'],
    80:['大海的心跳','Heartbeat of the Sea'],
    81:['断缆','Cut the Line'], 1:['磬壳','Shell Chime'], 83:['双汐书','A Book of Two Tides'],
    30:['乘风种荚','Mangrove Drifter'], 42:['深井重光','Wellglint'],
    73: ['日蚀的另一端', 'Far End of the Eclipse'], 26: ['星轨轮', 'Orrery Wheel'],
    71: ['白塔挽歌', 'Ivory Elegy'], 16: ['碎瓷小戏台', 'Pocket Theatre'], 56: ['风箱鳗', 'Bellows Eel'],
    33: ['蚀日双弧', 'Eclipse Arcs'], 48: ['无火龛', 'Unlit Shrine'],
    32: ['寄生兰', 'Symbiont Orchid'], 39: ['云海号角', 'Cloudhorn'],
    23: ['霜弦', 'Rime Strings'],
    45: ['晚祷织机', 'Vesper Loom'], 68: ['经线燕鸥', 'Meridian Tern'],
    57: ['珊瑚华尔兹', 'Coral Waltz'], 65: ['寻北针', 'Northseeker'],
    55: ['鲸骨管风琴', 'Cetacean Organ'],
}

def b64(file):
    return base64.b64encode(file.read_bytes()).decode('ascii')

def name_and_tip(text, key):
    block = re.search(r'(?ms)^\s*'+re.escape(key)+r':\s*\{\s*DisplayName:\s*([^\n]+)\n\s*Tooltip:\s*(.*?)\n\s*\}', text)
    if not block:
        raise ValueError(f'No localization for {key}')
    name, tip = block.groups()
    lines = [line.strip() for line in tip.strip().strip("'").strip().splitlines()]
    return name.strip().strip('"'), [line.strip('"') for line in lines if line]

def catalog(repo):
    mod = repo/'Aftertides'
    loc = mod/'Localization'
    zh = (loc/'zh-Hans.hjson').read_text() + '\n' + next((loc/'WhaleRefrain').glob('zh-Hans*.hjson')).read_text()
    weapons = json.loads((ROOT/'catalog.json').read_text())
    for item in weapons:
        i = item['id']
        item['en'] = item['name']
        item['name'], item['tips'] = name_and_tip(zh, item['key'])
        item['group'] = (i-1)//4+1
        item['school'] = (i-1)%4
        item['clip'] = 'w'+str(i)
        item['icon'] = b64(repo/(item.pop('texture')+'.png'))
        if i in ALIASES:
            item['aliases'] = ALIASES[i]
        if i in EFFECTS:
            item['effect'] = EFFECTS[i]
    bosses = []
    for line in (mod/'Core/Ledger.cs').read_text().splitlines():
        if 'new Tide(' not in line:
            continue
        key, name, en, song, _, tip, _, lore, _ = re.findall(r'"([^"]*)"', line)
        life, defense, attack = map(int,re.search(r'",(\d+),(\d+),(\d+),',line).groups())
        bosses.append(dict(key=key, name=name, en=en, life=life, defense=defense,
                           attack=attack,tips=[tip],lore=lore, art='Boss/'+key))
    zh = next((loc/'Whalebinder').glob('zh-Hans*.hjson')).read_text()
    en = next((loc/'Whalebinder').glob('en-US*.hjson')).read_text()
    def text(s, key):
        return re.search(re.escape(key)+r':\s*([^\n]+)',s)[1].strip()
    _, tips = name_and_tip(zh,'WhalebinderCall')
    code = (mod/'Bosses/Whalebinder/Whalebinder.cs').read_text()
    def stat(key):
        return int(re.search(r'NPC\.'+key+r'\s*=\s*(\d+)',code)[1])
    bosses.append(dict(key='Whalebinder', name=text(zh,'Whalebinder.DisplayName'),
        en=text(en,'Whalebinder.DisplayName'), life=stat('lifeMax'), defense=stat('defense'),
        attack=stat('damage'), tips=['。'.join(tips[-3:])+'。'],lore=text(zh,'Bestiary.Whalebinder'),
        art='Whalebinder/Head'))
    for i, boss in enumerate(bosses,1):
        boss.update(id=i,clip='b'+str(i),icon=b64(mod/'Assets'/(boss.pop('art')+'_Head_Boss.png')))
    if (len(weapons),len(bosses)) != (84,21) or len({row['key'] for row in weapons+bosses})!=105:
        raise ValueError('Check the roster in CloudStage and Ledger.cs')
    return dict(weapons=weapons,bosses=bosses,logo=b64(mod/'icon.png'))

def weapon_players(fx, rows, offline):
    # Reuse the exact verified runtime, shaders, project metadata and license
    # from the full offline viewer. Keep each embedded page self-contained.
    page = fx.read_bytes()
    marker = b'<script>const data='
    start = page.index(marker) + len(marker)
    end = page.index(b';</script>',start)
    header, footer = page[:start], page[end:]
    data = json.loads(page[start:end])
    files = data['files']
    # The monolithic render page has grown beyond the GitHub blob limit.
    # Reconstruct it from a clean checkout when exporting an offline copy.
    prefix = b'Object.assign(data.files,'
    if 'bundles' in data:
        for pack,uri in data.pop('bundles').items():
            chunk = (PUBLIC/uri.split('?')[0]).read_bytes()
            if not chunk.startswith(prefix) or not chunk.endswith(b');'):
                raise ValueError('Invalid asset bundle '+pack)
            files.update(json.loads(chunk[len(prefix):-2]))
        if offline:
            fx = BUILD/'viewer.html'
            fx.write_bytes(header+json.dumps(data,ensure_ascii=False,separators=(',',':')).replace('<',r'\u003c').encode()+footer)
    for target,key in data.get('aliases',{}).items():
        files[target] = files[key]
    # The command sequencer only belongs to pages with captured casts.
    # Keep the old compact single-project player unchanged for other packs.
    simple = re.sub(rb'(?ms)^[ ]*// <replay>.*?// </replay>\n', b'', footer)
    # Lock controls until the embedded data and the first render are ready.
    # Preserve existing single-project players byte for byte.
    classic = re.sub(rb'(id="(?:play|prev|next|restart|loop|zoom|seek|speed)") disabled ', rb'\1 ', header)
    players = PUBLIC/'players'
    players.mkdir(exist_ok=True)
    for weapon in data['weapons']:
        pack = weapon['effects'][0]['pack']
        if pack not in ('Jet','Impact','Rush','Breakers','Tempest','Flare','Breakwater','Shoal','Swell','Crest'):
            continue
        names = {e['name'] for e in weapon['effects']}
        row, = [r for r in rows if r.get('effect') in names]
        # These packs’ models use Model/<project>_<layer>.efkmodel. Material and
        # brush maps are shared, the steel knife texture only goes with w46.
        selected = {}
        if pack == 'Crest':
            # Effekseer serializes runtime paths as UTF-16LE. Include the
            # graph's two external inputs even on builds where they appear
            # only in the material file. Never ship the whole creature atlas.
            sources = b''.join(zlib.decompress(base64.b64decode(files[e['key']]))
                               for e in weapon['effects'])
            material = 'Material/Rill.efkmat'.encode('utf-16-le') in sources
        for key, value in files.items():
            if not key.startswith(pack+'/'):
                continue
            if pack == 'Crest':
                path = key.split('/',1)[1]
                if path.startswith('Material/') and path.encode('utf-16-le') not in sources:
                    continue
                if path.startswith('Texture/') and path.encode('utf-16-le') not in sources:
                    if not material or Path(key).name not in ('Glaze.png','Bias.png'):
                        continue
            if pack == 'Impact':
                if key.endswith('/Depth.efkmat') and 'Spring' not in names:
                    continue
                if 'Spring' in names and (key.startswith('Impact/Texture/') or key.endswith('/Rill.efkmat')):
                    continue
            if pack == 'Swell':
                owner = {'Lamp.png':'Honeyspark','Vanes.png':'Honeyspark','Knuckle.png':'Pilejack',
                         'Engine.png':'Pilejack','Silk.png':'Medusa','Hood.png':'Medusa'}
                if owner.get(Path(key).name,row['effect']) not in names:
                    continue
            if pack == 'Shoal':
                owner = {'Case.png':'Redline','Flight.png':'Longspur','Yew.png':'Longspur',
                         'Swift.png':'Needlewing','Wing.png':'Needlewing','Bud.png':'Needlewing','Calf.png':'Porpoise'}
                if owner.get(Path(key).name,row['effect']) not in names:
                    continue
            if pack == 'Breakwater' and key.endswith('/Refraction.png') and 'Geyser' not in names:
                continue
            if key.endswith('/Falx.png') and 'Wheelride' not in names:
                continue
            if pack == 'Flare':
                part = {'Round.png':'Warhead', 'Moray.png':'Disrupt', 'EelTail.png':'Disrupt',
                        'Mane.png':'Pounce', 'Haunch.png':'Pounce', 'Foreleg.png':'Pounce'}
                if part.get(Path(key).name, row['effect']) not in names:
                    continue
            if pack == 'Tempest':
                part = {'Wraith.png':'Revenant','Cobra.png':'Sidewinder','Scales.png':'Sidewinder','Icicle.png':'Serac'}
                if part.get(Path(key).name, row['effect']) not in names:
                    continue
            if pack == 'Breakers':
                part = {'Ball.png':'Brimstone','Hook.png':'Bloodwheel','Garnet.efkmat':'Reaping','Bird.png':'Stooping','Wing.png':'Stooping'}
                dependency = part.get(Path(key).name)
                if dependency and dependency not in names:
                    continue
            if key.endswith('/Axe.png') and 'Tomahawk' not in names:
                continue
            if key.endswith('/Sword.png') and 'Judgment' not in names:
                continue
            if key.endswith('/Fist.png') and 'Knockout' not in names:
                continue
            if key.endswith('.efkefc') and Path(key).stem not in names:
                continue
            if key.endswith('.efkmodel') and Path(key).stem.split('_',1)[0] not in names:
                continue
            if key.endswith('/Kunai.png') and 'Scissors' not in names:
                continue
            selected[key] = value
        payload = dict(weapons=[weapon],files=selected,wasm=data['wasm'])
        encoded = json.dumps(payload,ensure_ascii=False,separators=(',',':')).replace('<',r'\u003c').encode()
        dest = players/(row['clip']+'.html')
        if 'sequence' in weapon:
            row.update(sequence=weapon['sequence']['name'], fps=60, sound=True)
        if pack == 'Impact' and 'Spring' in names:
            row['fps'] = 60
        if 'sequence' in weapon or row.get('fps') == 60:
            dest.write_bytes(header+encoded+footer)
        else:
            dest.write_bytes(classic+encoded+simple)
        row['player'] = dest.relative_to(PUBLIC).as_posix()
        if pack in ('Impact','Rush','Breakers','Tempest','Flare','Breakwater','Shoal','Swell'):row['sound']=True

    groups = {}
    for key,value in files.items():
        groups.setdefault(key.split('/')[0],{})[key] = value
    folder = PUBLIC/'packs'
    folder.mkdir(exist_ok=True)
    links = {}
    for pack,assets in groups.items():
        dest = folder/(pack+'.js')
        chunk = prefix+json.dumps(assets,separators=(',',':')).encode()+b');'
        dest.write_bytes(chunk)
        links[pack] = 'packs/'+dest.name+'?v='+hashlib.sha256(chunk).hexdigest()[:12]
    small = dict(weapons=data['weapons'],files={},wasm=data['wasm'],bundles=links)
    encoded = json.dumps(small,ensure_ascii=False,separators=(',',':')).replace('<',r'\u003c').encode()
    (PUBLIC/'effects.html').write_bytes(header+encoded+footer)
    return fx, sum(len(w['effects']) for w in data['weapons'])

def version(path):
    return hashlib.sha256(path.read_bytes()).hexdigest()[:12]

def boss_players(rows, offline):
    album = json.loads((ROOT/'stormtide.json').read_text())
    page = PUBLIC/'players/stormtide.html'
    header, rest = page.read_bytes().split(b'<script>const data=', 1)
    payload, footer = rest.split(b';</script>', 1)
    data = json.loads(payload)
    if set(album) != {r['clip'] for r in rows[:14]}:
        raise ValueError('Missing Stormtide recordings')
    for row, group in zip(rows[:14], data['weapons'], strict=True):
        info = album[row['clip']]
        if row['name'] != group['name'] or info['effect'] not in {e['name'] for e in group['effects']}:
            raise ValueError('Mismatched Stormtide player for '+row['name'])
        row.update(info, fps=60, sound=True, player=page.relative_to(PUBLIC).as_posix())
        if not row['takes']:
            raise ValueError('No recording for '+row['name'])
        for i, take in enumerate(row['takes'], 1):
            clip = row['clip'] if i == 1 else row['clip']+'-'+str(i)
            if take['clip'] != clip or any(not 0 <= t < take['frames'] for _,t,_ in take['cues']):
                raise ValueError('Invalid recording or cue in '+clip)
            take['version'] = version(PUBLIC/'media'/(clip+'.mp4'))
    prefix = b'Object.assign(data.files,'
    for name, link in data.pop('bundles').items():
        path = PUBLIC/'packs'/(name+'.js')
        if link != '../packs/'+path.name+'?v='+version(path):
            raise ValueError('Stale Stormtide assets for '+name)
        if offline:
            chunk = path.read_bytes()
            if not chunk.startswith(prefix) or not chunk.endswith(b');'):
                raise ValueError('Invalid Stormtide assets for '+name)
            data['files'].update(json.loads(chunk[len(prefix):-2]))
    if offline:
        page = BUILD/'stormtide.html'
        payload = json.dumps(data,ensure_ascii=False,separators=(',',':')).replace('<',r'\u003c').encode()
        page.write_bytes(header+b'<script>const data='+payload+b';</script>'+footer)
    return page, sum(len(g['effects']) for g in data['weapons'])

def generate(args):
    PUBLIC.mkdir(exist_ok=True)
    BUILD.mkdir(exist_ok=True)
    data = catalog(args.repo)
    fx = PUBLIC/'effects.html'
    # A previous local recording can leave an older monolithic viewer in
    # build caches. A catalogue-only release must keep the published weapons.
    source = args.viewer
    if source is None:
        cached = ROOT/'viewer/Aftertides.html'
        source = max((p for p in (fx,cached) if p.exists()), key=lambda p:p.stat().st_mtime_ns, default=fx)
    if not source.exists():
        raise RuntimeError('Missing the Effekseer viewer. Run python3 viewer/build.py first.')
    # GitHub Pages caches unchanged URLs. Version media by content, including
    # the inspector, so an updated page cannot accidentally show an old clip.
    standalone, _ = weapon_players(source, data['weapons'], args.offline)
    storm, boss_projects = boss_players(data['bosses'], args.offline)
    for weapon in data['weapons']:
        if weapon.get('effect') == 'Tidewall':
            weapon['sound'] = True
    data['fxVersion'] = version(fx)
    for row in data['weapons']+data['bosses']:
        if 'player' in row:
            row['playerVersion'] = version(PUBLIC/row['player'])
        row['version'] = row['takes'][0]['version'] if 'takes' in row else version(PUBLIC/'media'/(row['clip']+'.mp4'))
    index = (ROOT/'site.html').read_text()
    index = index.replace('<!--BOSS_FX-->',str(boss_projects))
    index = index.replace('/*STYLE*/',(ROOT/'site.css').read_text())
    index = index.replace('/*CODE*/',(ROOT/'site.js').read_text())
    index = index.replace('/*DATA*/',json.dumps(data,ensure_ascii=False,separators=(',',':')).replace('<',r'\u003c'))
    marker = '<!--MEDIA-->'
    (PUBLIC/'index.html').write_text(index.replace(marker,''))
    if args.offline:
        before,after = index.split(marker)
        out = ROOT/'Aftertides-Studio.html'
        with (BUILD/'offline.tmp').open('w') as f:
            f.write(before)
            def embed(key, file):
                f.write(f'<script type="application/octet-stream" id="raw-{key}">')
                f.write(b64(file))
                f.write('</script>\n')
            for entry in data['weapons']+data['bosses']:
                for take in entry.get('takes', [entry]):
                    clip=take['clip']
                    embed(clip,PUBLIC/'media'/(clip+'.mp4'))
            embed('effects',standalone)
            embed('stormtide',storm)
            f.write(after)
        (BUILD/'offline.tmp').replace(out)
        print('Offline HTML',out.stat().st_size)
    print('Catalog',len(data['weapons']),len(data['bosses']))

if __name__ == '__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--repo',type=Path,default=ROOT.parent)
    parser.add_argument('--viewer',type=Path)
    parser.add_argument('--offline',action='store_true')
    generate(parser.parse_args())
