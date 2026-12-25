"""Compare the GPU outputs recorded by Check.ps1 -Comparison and Reference.cjs --compare."""
import csv
import json
from pathlib import Path
import subprocess
import sys

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[2] / 'Output/Effekseer/Renderer'
SHOTS = ['Bramble-dark', 'Bramble-sky', 'Bramble-diagonal', 'LavaFang', 'Pearl',
         'Bramble-2x', 'Bramble-1.5x', 'Bramble-0.75x']


def measure(folder):
    with (folder / 'frames.csv').open() as f:
        rows = list(csv.DictReader(f))
    assert [int(row['tick']) for row in rows] == list(range(360)), 'Missed game ticks'
    assert all(row['zoom'] == '1' for row in rows)
    assert int(rows[-1]['instances']) == 0
    gpu = [float(r['gpuDelayedMs']) for r in rows[30:] if r['width'] == '1600'
           and int(r['drawCalls']) and float(r['gpuDelayedMs']) >= 0]
    report = {'gpu_1x_median_ms': round(float(np.median(gpu)), 4)}
    # Exclude the player and UI. Test the same rectangle in every recording.
    command = ['ffmpeg', '-loglevel', 'error', '-i', str(folder/'game.mp4'), '-vf',
               'crop=880:360:416:270', '-frames:v', '240', '-f', 'rawvideo', '-pix_fmt', 'rgb24', '-']
    with subprocess.Popen(command, stdout=subprocess.PIPE) as proc:
        for shot, name in enumerate(SHOTS):
            errors, pixels, white, ref_white, peak = 0, 0, 0, 0, 0
            for k in range(30):
                data = proc.stdout.read(880*360*3)
                if k >= 16:
                    continue
                game = np.frombuffer(data, np.uint8).reshape(360,880,3).astype(np.int16)
                idx = (shot if shot < 5 else 1)*30 + k
                with Image.open(ROOT/'WebGL'/f'ref-{idx:04}.png') as f:
                    ref = np.asarray(f, dtype=np.int16)[270:630,416:1296,:3]
                # Fixed reference mask so that dimming the image can't reduce the sample count.
                mask = np.max(abs(ref-ref[0,0]), axis=2)>5
                delta = abs(game[mask]-ref[mask])
                errors += int(delta.sum())
                pixels += int(mask.sum())
                if delta.size:
                    peak = max(peak,int(delta.max()))
                white += int(np.all(game[mask]>=245,axis=1).sum())
                ref_white += int(np.all(ref[mask]>=245,axis=1).sum())
            report[name] = dict(mae=round(errors/(3*pixels),3), count=pixels, peak=peak,
                                white=white, reference_white=ref_white)
        if proc.wait():
            raise RuntimeError('Lossless capture decoding failed')
    (folder/'metrics.json').write_text(json.dumps(report,indent=2)+'\n')
    print(folder.name,report['gpu_1x_median_ms'],[(key,report[key]['mae'],report[key]['white']) for key in SHOTS])


if __name__ == '__main__':
    for variant in sys.argv[1:] or ['Before', 'After']:
        measure(ROOT/variant)
