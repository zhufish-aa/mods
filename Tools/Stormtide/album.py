"""Import reviewed Stormtide fights and split the shipping viewer for Pages."""
import argparse
import hashlib
import json
from pathlib import Path
import subprocess
from tempfile import TemporaryDirectory

from review import gallery, studio, viewer
from theatre import collect, copy_take

public = studio / 'public'
# Representative, individually playable projects. The reel is still the
# authoritative combination of all project placements and combat sounds.
openers = ('Seabed Dewfall Barb Cobalt Kilnfire Rime Scattershot Sprout '
           'Zenith Spout Plumb Hearth Outrush Piston').split()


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


def recordings(work, takes, encoded):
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
        copy_take(movie, work / 'media', clip + '.mp4', take['frames'], take['size'])
        boss['takes'].append(dict(clip=clip, **{k: take[k] for k in ('label','frames','size','cues','turns')}))
    if set(cast) != set(range(1, len(gallery)+1)):
        raise ValueError('Supply all 14 bosses in one import')
    lines = ['  ' + json.dumps(k) + ': ' + encode(v).decode() for k,v in album.items()]
    (work / 'stormtide.json').write_text('{\n' + ',\n'.join(lines) + '\n}\n')


def main():
    cli = argparse.ArgumentParser(description=__doc__)
    cli.add_argument('--take', nargs=2, action='append', metavar=('LABEL','MOVIE'),
                     help='Import all recordings in order. Without takes only rebuild the viewer.')
    cli.add_argument('--encoded', type=Path, help='Reuse validated 60 Hz web encodes named bN[-K].mp4')
    args = cli.parse_args()
    with TemporaryDirectory(dir=studio) as folder:
        work = Path(folder)
        for sub in ('media','players','packs'):
            (work / sub).mkdir()
        if args.take:
            recordings(work, args.take, args.encoded)
        projects(work)
        # Do not publish a partial export if a trace, project or encode failed.
        for sub in ('media','players','packs'):
            (public / sub).mkdir(parents=True, exist_ok=True)
            for path in (work / sub).iterdir():
                path.replace(public / sub / path.name)
        if args.take:
            (work / 'stormtide.json').replace(studio / 'stormtide.json')


if __name__ == '__main__':
    main()
