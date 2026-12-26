"""Build each new item icon and its hand-held version from the same drawing."""
from pathlib import Path
import resvg_py

src=Path(__file__).resolve().parent
root=src.parents[1]/'Aftertides/Assets/Armory/Weapons'
defs=(src/'Weapons.svg').read_text().split('<defs>')[1].split('</defs>')[0]
def render(key,w,h,rotation,center,scale):
    svg=f"""<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink"
        width="{w}" height="{h}" shape-rendering="crispEdges">
        <defs>{defs}</defs><use xlink:href="#{key}"
        transform="translate({w/2} {h/2}) rotate({rotation}) scale({scale}) translate({-center} 0)"/></svg>"""
    return resvg_py.svg_to_bytes(svg_string=svg)

def build():
    root.mkdir(exist_ok=True,parents=True)
    for key,center,scale in [('Portico',42,.59),('LeewardKnot',32,.69),('KintsugiFan',40,.56),
                             ('Choirmaster',41,.62),('WickPost',-7,.81),('GlacierComb',10,.77),
                             ('NoonShutter',11,.81),('GlazeSeal',26,.77),('RingReader',26,.74)]:
        (root/(key+'.png')).write_bytes(render(key,52,52,-45,center,scale))
        (root/(key+'Held.png')).write_bytes(render(key,128,72,0,40,1))
if __name__=='__main__':build()
