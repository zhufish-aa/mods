"""Make captioned review reels from real 800 x 450 CloudStage takes.

No colour correction, screen shake, compositing or retiming of the attacks.
The older 30 Hz copy is sampled twice for the 60 Hz side-by-side review.
"""
import argparse
from functools import lru_cache
import json
import os
from pathlib import Path
import subprocess
import sys

ROOT = Path(__file__).resolve().parents[2]
S = ROOT/'Aftertides-Studio'
sys.path.insert(0, str(S))
from viewer.crest import CREST

ORDER = [11,2,18,82,84,4,12,20,24,36,44,52,60,72,76]
FONT = os.environ.get('FONT','/usr/share/fonts/opentype/noto/NotoSansCJK-Bold.ttc')
# The soundtrack comes from the first (or only) full take. Each review
# preserves the original frame range. Captions fit in the top-left margin.
MOVIES = {
    'main': ('public/Crest.mp4', ['ship-b'], ['']),
    'compare': ('public/Crest-Compare.mp4', ['ship-b','original'], ['本次','改动前']),
    'minions': ('public/Crest-Minions.mp4', ['crowd'], ['三只仆从']),
    'layers': ('previews/Crest-ABC.mp4', ['ship-a','ship-b','left'], ['A   主体','B   完整','C   反向瞄准']),
    'hits': ('previews/Crest-Hits.mp4', ['ship-b','miss'], ['命中','落空']),
}


def caption(label, x=20, colour='f1f7fc'):
    return (f"drawtext=fontfile='{FONT}':text='{label}':fontsize=23:fontcolor=0x{colour}:"
            f"shadowcolor=black@0.88:shadowx=1:shadowy=2:x={x}:y=18")


def title(n, note=''):
    main = caption(f'{n:02}   {CREST[n][0]}')
    if note:
        main += ',' + caption(note,'w-tw-20','a2f6e0')
    return main


@lru_cache(None)
def info(path):
    raw = subprocess.check_output(['ffprobe','-v','error','-select_streams','v:0',
        '-show_entries','stream=nb_frames,width,height,r_frame_rate','-of','json',path])
    d = json.loads(raw)['streams'][0]
    if (d['width'],d['height'])!=(800,450):
        raise ValueError(path)
    return int(d['nb_frames']), d['r_frame_rate']


def ffmpeg(inputs, graph, output, *options):
    argv = ['ffmpeg','-hide_banner','-loglevel','error','-nostdin','-y','-filter_complex_threads','1']
    for path in inputs:
        argv += ['-threads','1','-i',path]
    output.parent.mkdir(parents=True,exist_ok=True)
    subprocess.run(argv+['-filter_complex',';'.join(graph),*options,output], check=True)


def movie(takes, what):
    rel, layers, labels = MOVIES[what]
    inputs, graph, pairs = [], [], []
    total = 0
    for n in ORDER:
        if what=='minions' and n%4: continue
        lead = len(inputs)
        count, rate = info(takes/layers[0]/f'w{n}.mp4')
        if rate!='60/1':
            raise ValueError('Expected 60 Hz')
        total += count
        channels = []
        for layer, label in zip(layers, labels):
            path = takes/layer/f'w{n}.mp4'
            i = len(inputs)
            inputs.append(path)
            if layer=='original':
                ticks, rate = info(path)
                if rate!='30/1' or 2*ticks<count:
                    raise ValueError(path)
            elif info(path)!=(count,'60/1'):
                raise ValueError(f'Out of sync: {path}')
            graph.append(f'[{i}:v]fps=60,trim=end_frame={count},settb=1/60,setpts=N,'+
                         f'{title(n,label)}[v{i}]')
            channels.append(f'[v{i}]')
        if len(channels)>1:
            graph.append(''.join(channels)+f'vstack=inputs={len(channels)}[row{n}]')
            picture = f'[row{n}]'
        else:
            picture = channels[0]
        audio = lead+layers.index('ship-b') if 'ship-b' in layers else lead
        graph.append(f'[{audio}:a]aresample=44100,atrim=end_sample={735*count},asetpts=N/SR/TB[a{n}]')
        pairs.append(picture+f'[a{n}]')
    graph.append(''.join(pairs)+f'concat=n={len(pairs)}:v=1:a=1[video][audio]')
    out = S/rel
    ffmpeg(inputs, graph, out,'-map','[video]','-map','[audio]','-c:v','libx264',
           '-threads','2','-preset','fast','-crf','15','-g','60','-r','60','-pix_fmt','yuv420p',
           '-c:a','aac','-b:a','144k','-movflags','+faststart')
    summary = json.loads(subprocess.check_output(['ffprobe','-v','error','-of','json',
        '-show_entries','stream=nb_frames,duration,height,r_frame_rate',out]))['streams']
    video, sound = summary
    if (int(video['nb_frames'])!=total or video['height']!=450*len(layers)
            or video['r_frame_rate']!='60/1' or abs(float(sound['duration'])-total/60)>.005):
        raise ValueError(summary)
    print(rel, total, 'frames', out.stat().st_size, 'bytes',flush=True)


def strip(takes):
    inputs,graph = [],[]
    for i,n in enumerate(ORDER):
        inputs.append(takes/'ship-b'/f'w{n}.mp4')
        frame = CREST[n][2]
        # Retain the full horizontal field. Remove the empty sky/sea only.
        graph.append(f'[{i}:v]select=eq(n\\,{frame}),trim=end_frame=1,setpts=0,'
                     f'crop=800:332:0:64,{title(n)},format=rgb24[v{i}]')
    graph.append(''.join(f'[v{i}]' for i in range(len(ORDER)))+f'vstack=inputs={len(ORDER)}[photo]')
    ffmpeg(inputs,graph,S/'public/Crest.png','-map','[photo]','-frames:v','1','-threads','1')


if __name__=='__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('directory', type=Path)
    parser.add_argument('reels',nargs='+',choices=[*MOVIES,'poster'])
    args = parser.parse_args()
    for reel in args.reels:
        if reel=='poster':
            strip(args.directory)
        else:
            movie(args.directory,reel)
