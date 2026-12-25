"""Measure editor vs tML RGB over every visible pixel in the registered projects."""
import argparse
import csv
from pathlib import Path
import subprocess

import numpy as np
from PIL import Image, ImageChops

root = Path(__file__).resolve().parents[2]/'Output/Effekseer/EditorMatch'
size = 1600, 900


def measure(name):
    folder = root/name
    with (folder/'frames.csv').open() as stream:
        rows = list(csv.DictReader(stream))
    total = sum(int(n) for _,n,_ in shots)
    if [int(r['tick']) for r in rows] != list(range(total)):
        raise ValueError('Missing capture frames')
    report = []
    cmd = ['ffmpeg','-loglevel','error','-i',str(folder/'game.mp4'),'-pix_fmt','rgb24','-f','rawvideo','-']
    with subprocess.Popen(cmd,stdout=subprocess.PIPE) as proc:
        for key,length,_ in shots:
            pixels = error = different = over5 = peak = full_peak = 0
            for frame in range(int(length)):
                game = Image.frombytes('RGB',size,proc.stdout.read(size[0]*size[1]*3))
                with Image.open(root/'Reference'/f'{key}.{frame}.png') as source:
                    ref = source.convert('RGB')
                bounds = ImageChops.lighter(ImageChops.difference(ref,background),
                                             ImageChops.difference(game,background)).getbbox()
                if not bounds:
                    continue
                a,b = (np.asarray(im.crop(bounds),dtype=np.int16) for im in (game,ref))
                mask = np.any((abs(a-backdrop)>5)|(abs(b-backdrop)>5),axis=2)
                full = abs(a-b)
                full_peak = max(full_peak,int(full.max()))
                delta = full[mask]
                if delta.size:
                    pixels += len(delta)
                    error += int(delta.sum())
                    different += int(np.any(delta>0,axis=1).sum())
                    over5 += int(np.any(delta>5,axis=1).sum())
                    peak = max(peak,int(delta.max()))
            if not pixels:
                raise ValueError('Both captures empty for '+key)
            report.append([key,length,pixels,error,round(error/(3*pixels),7),different,over5,peak,full_peak])
            print(key, report[-1][4:],flush=True)
        if proc.stdout.read(1) or proc.wait():
            raise ValueError('Invalid capture length')
    with (folder/'editor-errors.csv').open('w',newline='') as f:
        writer=csv.writer(f)
        writer.writerow(['project','frames','pixels','errorSum','mae','different','over5','peak','fullPeak'])
        writer.writerows(report)
    peak = max(r[-1] for r in report)
    print(name,'weighted MAE',sum(r[3] for r in report)/(3*sum(r[2] for r in report)),
          'full-frame RGB peak',peak)
    return peak


if __name__=='__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('variants',nargs='*',default=['Exact'])
    parser.add_argument('--background',default='0e1924',help='RGB hex value used in both recordings')
    parser.add_argument('--max-error',type=int,help='Fail if any RGB channel exceeds this absolute error')
    args = parser.parse_args()
    rgb = tuple(bytes.fromhex(args.background))
    if len(rgb)!=3:
        parser.error('Expected six hex digits')
    if rgb!=(14,25,36):
        root = root/bytes(rgb).hex()
    shots = list(csv.reader((root/'shots.csv').read_text().splitlines()))
    background = Image.new('RGB',size,rgb)
    backdrop = np.array(rgb,dtype=np.int16)
    for variant in args.variants:
        peak = measure(variant)
        if args.max_error is not None and peak > args.max_error:
            raise SystemExit(f'{variant} peak {peak} exceeds {args.max_error}')
