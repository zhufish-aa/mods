"""Bake contact samples from the same motion functions as the visual surfaces."""
from pathlib import Path
import sys
src=Path(__file__).resolve().parent
sys.path.insert(0,str(src.parent/'SecondLight'))
from motion import lightning, pellets, tide, lance, fire_length

def generate():
    out=src.parents[1]/'Aftertides/Items/Armory/UndertowTracks.g.cs'
    def vec(p):return f'new({p[0]:.3f}f,{p[1]:.3f}f)'
    def group(items):return '{ '+', '.join(vec(p) for p in items)+' }'
    def rows(items):
        return ',\n'.join('        new Vector2[] '+group(ps) for ps in items)
    out.write_text('''// From Tools/Undertow/tracks.py and motion.py, in game pixels.
using Microsoft.Xna.Framework;
namespace Aftertides;
public sealed partial class WakeTrace
{
    static readonly Vector2[][] Bolts = {
'''+rows(lightning(i) for i in range(3))+'''
    };
    static readonly Vector2[][] ShotStep = {
'''+rows(pellets(i) for i in (0,9))+'''
    };
    static readonly Vector2[] Wave = '''+group(tide(i) for i in range(34))+''';
    static readonly Vector2[] Spear = '''+group(lance(i) for i in range(12))+''';
    static readonly float[] Jet = { '''+', '.join(f'{fire_length(i):.3f}f' for i in range(32))+''' };
}
''')
if __name__=='__main__':generate()
