"""Fixed standalone lenses for the editable project viewer.

Frame the actual model extents across the entire gesture. The in-context
combat player always stays at 1:1. Only the inspection viewer uses these.
"""
import json
from pathlib import Path
from struct import unpack_from
import numpy as np

pose={
    'Voltaic':5,'BreakerPulse':4,'Hatch':2,
    'Reefbreak':5,'Sunder':3,'Riptide':7,'Skylight':5,
    'Blackpowder':2,'Ember':11,'Chip':2,'Gas':2,'Slipstream':9,'Pierce':2,
    'Salvo':3,'Furnace':16,'Breach':3,'Shatter':3,'Tiller':3,'Snuff':3,
    'Thrust':2,'Breakaway':5,'Catch':4,'Nipper':3,'Nacre':12,'Chalk':4,
    'Sounding':2,'Clapper':9,'Gill':13,'Reef':4,'Skid':4,'Hurl':3,
    'Broadside':2,'Spall':2,'Bay':2,'Pilot':12,'Revenant':11,
    'Dent':2,'Point':1,'Fang':2,
    'Leader':31,'Incision':26,'Tracer':8,
    'Hone':12,'Draw':3,'Sever':2,'Plunge':7,'Scuttle':3,'Pyre':5,
    'Thunder':1,'Ram':5,'Vent':3,'Spindrift':8,'Breech':19,'LongNine':3,
    'Case':10,'Shrapnel':3,'Fuse':13,'PowderKeg':3,'Prism':4,'Hew':4
}

def lenses(archive,projects):
    # x/y in model space. Leave a margin for independent hot particles.
    ranges={k:[] for k in projects}
    for name in archive.namelist():
        if not name.endswith('.efkmodel'):continue
        cue=Path(name).stem.split('_')[0]
        buf=archive.read(name)
        version,scale,model,total=unpack_from('<ifii',buf,0)
        assert (version,scale,model)==(5,1,1)
        head=16
        for _ in range(total):
            n=unpack_from('<i',buf,head)[0]
            v=np.frombuffer(buf,dtype='<f4',offset=head+4,count=15*n).reshape(n,15)
            visible=v[v.view('u1')[:,59]>=12,:2]
            if len(visible):ranges[cue].append(visible)
            head+=4+n*60
            head+=4+12*unpack_from('<i',buf,head)[0]
        assert head==len(buf)
    output={}
    for cue in sorted(projects):
        p=np.vstack(ranges[cue])
        low,high=p.min(0),p.max(0)
        x,y=(low+high)*.5
        w,h=high-low
        zoom=min(22,16/(1.16*w+.11),9/(1.16*h+.11))
        # Chip throws hot flakes outside the footprint of its small core.
        if cue=="Chip":zoom*=.69
        output[cue]=[pose[cue],round(float(zoom),3),round(float(x),4),round(float(y),4)]
    return output

def install(folder,template,cameras,groups):
    screen=(template/'viewer.html').read_text()
    screen=screen.replace('45 组 / 146 项',str(groups)+' 组 / '+str(len(cameras))+' 项')
    screen=screen.replace('战斗特效图鉴','海上交锋 · 独立特效')
    screen='\n'.join(line for line in screen.splitlines() if '<p class="hint">' not in line)
    screen=screen.replace('</style>',"""@media(max-width:370px) {
        .status span{display:none} .status i{margin-right:0}
        .stageInfo{flex-wrap:wrap} .playback .row{gap:2px}
    }
    @media(min-width:731px) and (max-width:1130px) {
        #weapons img{width:22px;height:22px} #weapons button{gap:6px;font-size:13px;padding-inline:5px}
    }
    </style>""")
    (folder/'viewer.html').write_text(screen)
    # Patch the disposable copy only. Shared gallery names such as Breach
    # cannot inherit a previous project's framing or projectile controller.
    src=(template/'player.js').read_text()
    src=src.replace("if((current.pack==='Undertow'||current.pack==='Surge'",
        "if((current.pack==='Harbour'||current.pack==='Moonfall'||current.pack==='Undertow'||current.pack==='Surge'")
    if src.count("current.pack==='Harbour'")!=2:raise ValueError("Check zero-time behaviour")
    src=src.replace("let busy = true, playing", "let poster = false, busy = true, playing")
    src=src.replace("if (frame>=current.frames-1) draw(0);",
        "if (poster || frame>=current.frames-1) draw(0); poster = false;")
    src=src.replace("draw(resume ? 0 : fit[name][0]);", "poster=!resume; draw(resume ? 0 : fit[name][0]);")
    src=src.replace("const seek=n=>{play(false);", "const seek=n=>{poster=false;play(false);")
    src=src.replace("String(n).padStart(2,'0')+'</b> / '+(current.frames-1)",
        "String(n+1).padStart(2,'0')+'</b> / '+current.frames")
    src=src.replace("$('effects').replaceChildren", """const row=$('weapons');
        const reveal=()=>{
            const b=row.querySelector('[aria-pressed=true]');
            if(!b||row.clientWidth>=row.scrollWidth)return;
            const slot=row.getBoundingClientRect(), item=b.getBoundingClientRect();
            if(item.left<slot.left || item.right>slot.right)
                row.scrollLeft+=item.left-slot.left-(slot.width-item.width)/2;
        };
        reveal();
        row.revealSelected=reveal;
        $('effects').replaceChildren""")
    src=src.replace("    data.weapons.forEach(w=>{", """    window.addEventListener('resize',()=>$('weapons').revealSelected?.());
    data.weapons.forEach(w=>{""")
    marker='if(!capture) wire();'
    if src.count(marker)!=1:raise ValueError('Check viewer integration')
    src=src.replace(marker,'Object.assign(fit,'+json.dumps(cameras)+');\n'+marker)
    (folder/'player.js').write_text(src)
