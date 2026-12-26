"""Assemble the locally hosted and self-contained editions of the preview gallery."""
import argparse
import base64
import hashlib
import json
import re
from pathlib import Path

ROOT = Path(__file__).resolve().parent
PUBLIC = ROOT / 'public'
BUILD = ROOT / 'build'
EFFECTS = {17:'LavaFang', 6:'Briar', 9:'Copper', 13:'Mallet', 15:'Pearl',
           19:'Bramble', 21:'Rime', 22:'Thread', 31:'Wisp', 34:'Blunder',
           27:'Escapement', 37:'CloudGate', 53:'Cadenza', 67:'MeridianWake',
           79:'Tidewall', 50:'Sandshot', 43:'Thunder', 75:'Frostfire', 35:'Fireball',
           5:'Flourish', 77:'Moonbreak', 51:'Glacier', 54:'Longshot', 59:'Meteor',
           66:'Shear', 70:'Sunjet', 62:'Gravity', 46:'Downpour', 25:'Overload',
           69:'Forgefall',61:'Knockout',38:'Sabot',3:'Spring',63:'Judgment',
           41:'Unsheathe',29:'Tomahawk',47:'Discharge',78:'Battery',14:'Whiteout',
           45:'Brimstone',68:'Stooping',57:'Reaping',65:'Daystar',55:'Starfall'}

# Old saves keep the same item IDs. Keep their former display names searchable.
ALIASES = {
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
        if i==14:
            boss['effect']='ReedJet'
        boss.update(id=i,clip='b'+str(i),icon=b64(mod/'Assets'/(boss.pop('art')+'_Head_Boss.png')))
    if (len(weapons),len(bosses)) != (84,21) or len({row['key'] for row in weapons+bosses})!=105:
        raise ValueError('Check the roster in CloudStage and Ledger.cs')
    return dict(weapons=weapons,bosses=bosses,logo=b64(mod/'icon.png'))

def weapon_players(fx, rows):
    # Reuse the exact verified runtime, shaders, project metadata and license
    # from the full offline viewer. Keep each embedded page self-contained.
    page = fx.read_bytes()
    marker = b'<script>const data='
    start = page.index(marker) + len(marker)
    end = page.index(b';</script>',start)
    header, footer = page[:start], page[end:]
    data = json.loads(page[start:end])
    files = data['files']
    for target,key in data.get('aliases',{}).items():
        files[target] = files[key]
    players = PUBLIC/'players'
    players.mkdir(exist_ok=True)
    for weapon in data['weapons']:
        pack = weapon['effects'][0]['pack']
        if pack not in ('Jet','Impact','Rush','Breakers'):
            continue
        names = {e['name'] for e in weapon['effects']}
        row, = [r for r in rows if r.get('effect') in names]
        # These packs’ models use Model/<project>_<layer>.efkmodel. Material and
        # brush maps are shared, the steel knife texture only goes with w46.
        selected = {}
        for key, value in files.items():
            if not key.startswith(pack+'/'):
                continue
            if pack == 'Breakers':
                part = {'Ball.png':'Brimstone','Hook.png':'Bloodwheel','Bird.png':'Stooping','Wing.png':'Stooping'}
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
        dest.write_bytes(header+encoded+footer)
        row['player'] = dest.relative_to(PUBLIC).as_posix()
        if pack in ('Impact','Rush','Breakers'):row['sound']=True

def generate(args):
    PUBLIC.mkdir(exist_ok=True)
    BUILD.mkdir(exist_ok=True)
    data = catalog(args.repo)
    fx = PUBLIC/'effects.html'
    if args.viewer.exists():
        fx.write_bytes(args.viewer.read_bytes())
    if not fx.exists():
        raise RuntimeError('Missing the Effekseer viewer. Run python3 viewer/build.py first.')
    # GitHub Pages caches unchanged URLs. Version media by content, including
    # the inspector, so an updated page cannot accidentally show an old clip.
    def version(path):
        return hashlib.sha256(path.read_bytes()).hexdigest()[:12]
    data['fxVersion'] = version(fx)
    weapon_players(fx, data['weapons'])
    for row in data['weapons']+data['bosses']:
        row['version'] = version(PUBLIC/'media'/(row['clip']+'.mp4'))
    index = (ROOT/'site.html').read_text()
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
                clip=entry['clip']
                embed(clip,PUBLIC/'media'/(clip+'.mp4'))
            embed('effects',PUBLIC/'effects.html')
            f.write(after)
        (BUILD/'offline.tmp').replace(out)
        print('Offline HTML',out.stat().st_size)
    print('Catalog',len(data['weapons']),len(data['bosses']))

if __name__ == '__main__':
    parser=argparse.ArgumentParser()
    parser.add_argument('--repo',type=Path,default=ROOT.parent)
    parser.add_argument('--viewer',type=Path,default=ROOT/'viewer/Aftertides.html')
    parser.add_argument('--offline',action='store_true')
    generate(parser.parse_args())
