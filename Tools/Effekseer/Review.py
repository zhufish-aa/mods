"""Verify captures and compare unchanged pixels in the same 1600x900 camera."""
from pathlib import Path
from subprocess import run
from PIL import Image
import numpy as np
import csv
import json

root = Path(__file__).resolve().parents[2]
out = root/'Output/Effekseer'

def ff(*args):
    run(['ffmpeg','-loglevel','error','-y',*args],cwd=out,check=True)

def roi(path):
    return np.asarray(Image.open(out/path).convert('RGB'),dtype=np.float32)[260:640,510:1150]

def rows(folder):
    path = out/folder
    assert (path/'result.txt').read_text().strip() == '0'
    log = (path/'client.log').read_text(encoding='utf-8',errors='replace')
    assert 'loaded=False' not in log and 'Effekseer disabled' not in log and 'live D3D11' in log
    with open(path/'frames.csv') as f:
        table = list(csv.DictReader(f))
    assert [int(row['tick']) for row in table] == list(range(len(table)))
    return table

game=rows('.')
diag=rows('Diagnostics')
assert len(game)==1160 and len(diag)==520
assert all((int(game[t]['width']),int(game[t]['height'])) == (w,h)
           for t,w,h in [(36,1600,900),(66,2400,1350),(96,3200,1800),(126,1200,675)])
# The last water emitter can still have a living root at 532. Check the overlap and the clean interval.
assert int(game[532]['instances'])>=7 and int(game[532]['drawCalls'])>=49
assert all(int(game[f]['instances'])==7 and int(game[f]['drawCalls'])==49 for f in (534,535,536))
assert float(game[1096]['gravDir'])==-1 and int(game[1096]['drawCalls'])>0
assert int(game[-1]['instances'])==0
assert all(int(d['drawCalls'])>=2 for d in diag[:166])
def same(a,b):
    # Exclude the live frame-time counters at the left of the debug screen.
    def effect(t):
        return np.asarray(Image.open(out/f'Diagnostics/game-{t:04}.png').convert('RGB'))[150:750,660:1300]
    return np.array_equal(effect(a),effect(b))
assert same(6,10) and same(12,16) and not same(10,12)
report={'ticks':len(game),'pause_and_step':'matched','frames':{},'cost':{}}
for name,frame,variants in [('LavaFang',6,[6,36,66,96,126]),('Pearl',12,[162]),('Spray',6,[186]),('Cinder',4,[214])]:
    a=roi(f'reference/{name}-{frame:03}.png')
    for t in variants:
        b=roi(f'game-{t:04}.png')
        mask=(a.max(axis=2)>5)|(b.max(axis=2)>5)
        report['frames'][t]=dict(project=name,frame=frame,activePixels=int(mask.sum()),
                               MAE=float(np.abs(a-b)[mask].mean()),rgbRatio=float(b.sum()/a.sum()))
# Compare whole frames for the additional SDK samples. Their viewport and units differ from Flux.
if (out/'Samples/game-0022.png').exists():
    rows('Samples')
    report['samples']={}
    for name,t,actual in [('LightningStrike',22,22),('LightningStrike',45,45),
                          ('Flame',115,275),('Flame',127,287),('Flame',165,325)]:
        a,b=[np.asarray(Image.open(out/file).convert("RGB"),dtype=np.float32) for file in
             [f'reference/{name}-{t:03d}.png',f'Samples/game-{actual:04d}.png']]
        mask=(a.max(axis=2)>5)|(b.max(axis=2)>5)
        report['samples'][f'{name}-{t}']=dict(nearWhiteA=int((a.min(axis=2)>245).sum()),
            nearWhiteC=int((b.min(axis=2)>245).sum()),MAE=float(np.abs(a-b)[mask].mean()),
            rgbRatio=float(b.sum(dtype=np.float64)/a.sum(dtype=np.float64)))
    ff('-i','reference/LightningStrike-022.png','-i','Samples/game-0022.png',
       '-i','reference/Flame-127.png','-i','Samples/game-0287.png','-filter_complex',
       '[0:v]scale=672:-2[a];[1:v]scale=672:-2[b];[2:v]scale=672:-2[c];[3:v]scale=672:-2[d];[a][b]hstack=2[e];[c][d]hstack=2[f];[e][f]vstack=2',
       '-frames:v','1','Samples/AC.png')
for title,first,last in [('1x',30,52),('1.5x',60,82),('2x',90,112),('0.75x',120,142),
                         ('lightning',240,325),('flight',420,520),('layers',525,545),
                         ('burst',560,650),('bossLow',700,810),('bossHigh',810,960),('gravity',970,1140)]:
    sample=game[first:last]
    def col(key):
        return np.array([float(s[key] or '0') for s in sample])
    cpu=col('cpuUpdateMs')+col('cpuRenderMs')
    gpu=col('gpuDelayedMs')
    report['cost'][title]=dict(ticks=len(sample),peakInstances=int(col('instances').max()),
        peakParticles=int(col('particles').max()),peakCalls=int(col('drawCalls').max()),
        cpuP50=float(np.median(cpu)),cpuP95=float(np.percentile(cpu,95)),cpuMax=float(cpu.max()),
        gpuP50=float(np.median(gpu[gpu>=0])) if (gpu>=0).any() else None,
        maxZoom=float(col('zoom').max()),peakBossSpeed=float(col('bossSpeed').max()),minGravity=float(col('gravDir').min()))
print(json.dumps(report,indent=2))
(out/'measurements.json').write_text(json.dumps(report,indent=2))
# Exact 1:1 crops, no rescaling, color grading or additional glow.
def strip(prefix, labels):
    result=[]
    for i,(src,label) in enumerate(zip(prefix,labels)):
        result.append(f'[{src}]crop=440:360:670:270,pad=448:424:4:60:color=0x12171F,'
                      f"drawtext=fontfile='C\\:/Windows/Fonts/msyhbd.ttc':text='{label}':fontcolor=white:fontsize=21:x=18:y=15[t{i}]")
    return ';'.join(result)+';'+''.join(f'[t{i}]' for i in range(len(labels)))+f'hstack={len(labels)}'
labels=['A    Flux WebGL 2','B    Terraria   旧网格','C    Terraria   高画质 1×']
ff('-i','reference/LavaFang-006.png','-i','game-0006.png','-i','game-0036.png',
   '-filter_complex',strip(['0:v','1:v','2:v'],labels),'-frames:v','1','ABC.png')
prefix='[1:v]split=2[b][c];[b]trim=start_frame=0:end_frame=30,setpts=PTS-STARTPTS[old];[c]trim=start_frame=30:end_frame=60,setpts=PTS-STARTPTS[new];'
ff('-framerate','60','-i','reference/LavaFang-%03d.png','-i','game.mp4','-filter_complex',
   prefix+strip(['0:v','old','new'],labels)+',loop=5:size=30:start=0','-c:v','libx264','-crf','12','-pix_fmt','yuv420p','-movflags','+faststart','ABC-60.mp4')
for file,start,end in [('combat',420,1160),('showcase',240,1160)]:
    ff('-i','game.mp4','-vf',f'trim=start_frame={start}:end_frame={end},setpts=PTS-STARTPTS',
       '-c:v','libx264','-crf','15','-preset','fast','-pix_fmt','yuv420p','-movflags','+faststart',file+'.mp4')
