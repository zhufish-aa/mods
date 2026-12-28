"""Import reviewed Stormtide fights and split the shipping viewer for Pages."""
import argparse
import filecmp
import hashlib
import json
import shutil
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

from review import gallery, studio, viewer
from theatre import actions, collect, copy_take

public = studio / 'public'
# Representative, individually playable projects. The reel is still the
# authoritative combination of all project placements and combat sounds.
openers = ('Seabed Dewfall Barb Cobalt Kilnfire Rime Scattershot Sprout '
           'Zenith Spout DeepIris RedSun Ghostwing Choir').split()


def encode(obj):
    return json.dumps(obj, ensure_ascii=False, separators=(',', ':')).replace('<', r'\u003c').encode()


def projects(work):
    page = work / 'Effects.html'
    viewer(work / 'viewer', 'shipping', page, set())
    header, rest = page.read_bytes().split(b'<script>const data=', 1)
    payload, footer = rest.split(b';</script>', 1)
    data = json.loads(payload)
    # One shared WebGL runtime, textures and materials. A phone only needs
    # the active boss's models, including any aliased from another project.
    files = data.pop('files')
    for target, key in data.pop('aliases', {}).items():
        files[target] = files[key]
    shared, owners, chunks = {}, {}, {}
    for i, (group, boss, opener) in enumerate(zip(data['weapons'], gallery, openers, strict=True), 1):
        if group['name'] != boss[0] or opener not in {e['name'] for e in group['effects']}:
            raise ValueError(f'Check the effect mapping for {boss[0]}')
        bundle = f'Stormtide{i}'
        chunks[bundle] = {}
        for effect in group['effects']:
            owners[effect['name']] = effect['bundle'] = bundle
    for path, value in files.items():
        asset = Path(path)
        if asset.suffix in ('.efkefc', '.efkmodel'):
            chunks[owners[asset.stem.split('_', 1)[0]]][path] = value
        else:
            shared[path] = value
    links = {}
    for name, group in chunks.items():
        path = work / 'packs' / (name + '.js')
        chunk = b'Object.assign(data.files,' + encode(group) + b');'
        path.write_bytes(chunk)
        links[name] = '../packs/' + path.name + '?v=' + hashlib.sha256(chunk).hexdigest()[:12]
    data.update(files=shared, bundles=links)
    (work / 'players/stormtide.html').write_bytes(
        header + b'<script>const data=' + encode(data) + b';</script>' + footer)


def recordings(work, pending, takes, encoded, stages):
    cast, album = {}, {}
    for label, movie in takes:
        src = Path(movie)
        collect(cast, work, label, src, False)
        index = int(src.stem[1:])
        key = f'b{index}'
        boss = album.setdefault(key, dict(effect=openers[index-1], takes=[]))
        take = cast[index]['takes'][-1]
        order = len(boss['takes']) + 1
        clip = key if order == 1 else f'{key}-{order}'
        if encoded:
            movie = encoded / (clip + '.mp4')
        else:
            movie = work / (clip + '.mp4')
            subprocess.run(['ffmpeg', '-v', 'error', '-nostdin', '-i', src,
                            '-map', '0:v:0', '-map', '0:a:0', '-c:v', 'libx264',
                            '-preset', 'fast', '-threads', '2', '-crf', '17.5',
                            '-pix_fmt', 'yuv420p', '-g', '90', '-movflags', '+faststart',
                            '-c:a', 'copy', movie], check=True)
        copy_take(movie, pending / 'media', clip + '.mp4', take['frames'], take['size'])
        boss['takes'].append(dict(clip=clip, **{k: take[k] for k in ('label','frames','size','cues','turns')}))
    if stages:
        # Keep previous links (including individual counters) stable. The
        # displaced master reel is still useful for studying the base loop.
        prior = json.loads((studio / 'stormtide.json').read_text())
        for index in range(11, 15):
            key = f'b{index}'
            new = album[key]['takes'][0]
            old = prior[key]['takes']
            if new['label'] == '阶段实战':
                for phase in (1, 2):
                    names = [c[0] for c in new['cues'] if c[2] == phase]
                    if len(names) < 3 or not {actions[index-1].split()[k+phase] for k in (3, 5)} <= set(names):
                        raise ValueError(f'Missing phase {phase+1} follow-up in {key}')
            elif [c[2] for c in new['cues']] != [0, 1, 2]:
                raise ValueError('Incomplete phase demonstration for ' + key)
            if old[0]['label'] not in ('阶段演出', '阶段实战'):
                archive = f'{key}-{len(old)+1}'
                old.append(dict(old[0], clip=archive))
                copy_take(public / 'media' / (key + '.mp4'), pending / 'media',
                          archive + '.mp4', old[0]['frames'], old[0]['size'])
            old[0] = new
            prior[key]['effect'] = album[key]['effect']
        album = prior
    if set(album) != {f'b{i}' for i in range(1, len(gallery)+1)}:
        raise ValueError('Supply all 14 bosses in one import')
    lines = ['  ' + json.dumps(k) + ': ' + encode(v).decode() for k,v in album.items()]
    (pending / 'stormtide.json').write_text('{\n' + ',\n'.join(lines) + '\n}\n')


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    mode = cli.add_mutually_exclusive_group()
    mode.add_argument('--stages', type=Path, metavar='FULL',
                      help='Promote reviewed w11–w14 phase reels from PROFILE/review/full')
    mode.add_argument('--take', nargs=2, action='append', metavar=('LABEL','MOVIE'),
                     help='Import all recordings in order. Without takes only rebuild the viewer.')
    cli.add_argument('--encoded', type=Path, help='Reuse validated 60 Hz web encodes named bN[-K].mp4')
    args = cli.parse_args()
    if args.stages:
        args.take = [('阶段实战', args.stages / f'w{i}.mp4') for i in range(11, 15)]
    # Large intermediate projects may live on a separate volume. Stage
    # only the files being published on the destination filesystem.
    with TemporaryDirectory() as folder, TemporaryDirectory(dir=studio) as tmp:
        work, pending = Path(folder), Path(tmp)
        (pending / 'media').mkdir()
        if args.take:
            recordings(work, pending, args.take, args.encoded, bool(args.stages))
        for sub in ('players', 'packs'):
            (work / sub).mkdir()
            (pending / sub).mkdir()
        projects(work)
        for sub in ('players', 'packs'):
            for path in (work / sub).iterdir():
                dest = public / sub / path.name
                if not dest.exists() or not filecmp.cmp(path, dest, shallow=False):
                    shutil.move(path, pending / sub / path.name)
        # Replace only after all recordings, projects and encodes succeeded.
        for sub in ('media', 'players', 'packs'):
            (public / sub).mkdir(parents=True, exist_ok=True)
            for path in (pending / sub).iterdir():
                path.replace(public / sub / path.name)
        if args.take:
            (pending / 'stormtide.json').replace(studio / 'stormtide.json')


if __name__ == '__main__':
    main()
