"""Repack fixed, unlit Effekseer v5 vertex streams into the existing TideFX.Prism format."""
from pathlib import Path
from struct import pack, unpack
from xml.etree import ElementTree as ET
import numpy as np
import sys

repo = Path(__file__).resolve().parents[2]
project = repo / 'Output/LavaFang'


def frames(path):
    with path.open('rb') as f:
        version, scale, copies, count = unpack('<ifii', f.read(16))
        assert (version, scale, copies) == (5, 1., 1)
        for _ in range(count):
            n, = unpack('<i', f.read(4))
            v = np.frombuffer(f.read(60*n), '<f4').reshape(n, 15)
            m, = unpack('<i', f.read(4))
            ix = np.frombuffer(f.read(12*m), '<i4')
            assert ix.min() >= 0 and ix.max() < n
            yield v, ix


name = sys.argv[1]
layers = []
for node in ET.parse(project/(name+'.xml')).iter('Node'):
    if node.findtext('IsRendered') == 'False':
        continue
    model = node.findtext('DrawingValues/Model/Model')
    material = node.findtext('RendererCommonValues/MaterialFile/Path')
    assert material in (None, 'Material/Rill.efkmat')
    assert not any(node.find(k) is not None for k in ['LocationValues','ScalingValues','RotationValues'])
    start = int(node.findtext('CommonValues/Generation/GenerationTimeOffset/Center','0'))
    end = start + int(node.findtext('CommonValues/Life/Center'))
    blend = int(node.findtext('RendererCommonValues/AlphaBlend','1'))
    assert blend in (1,2)
    layers.append((start, end, blend, material, frames(project/model)))
    print(model, start, end, blend)

length = max(layer[1] for layer in layers)
with (repo/'Aftertides/Assets/Ossuary'/(name+'.mesh')).open('wb') as out:
    out.write(pack('<ii', -2, length))
    for t in range(length):
        for mode in (1,2):
            vertices, indices, base = [], [], 0
            for start, end, blend, material, stream in layers:
                if not start <= t < end or mode != blend:
                    continue
                v, ix = next(stream)
                raw = np.empty((len(v),6), '<i2')
                raw[:,:2] = np.rint(v[:,:2]*[800,-800])
                raw[:,2:4] = np.rint(v[:,12:14]*4096) if material else -32768
                raw.view('u1')[:,8:] = v.view('u1')[:,56:]
                if mode==2 and name in ('Backdraft','Kindle'):
                    # Engraving premultiplies RGB, then FNA Additive applies alpha again.
                    alpha = raw.view('u1')[:,11]
                    alpha[:] = np.rint(np.sqrt(alpha.astype('f')*255))
                vertices.append(raw.tobytes())
                indices.append((ix+base).astype('<u2').tobytes())
                base += len(v)
            assert base < 32768
            triangles = b''.join(indices)
            out.write(pack('<ii', base, len(triangles)//2)+b''.join(vertices)+triangles)
