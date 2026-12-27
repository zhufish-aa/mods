// These projects are timed by their projectile. A complete cast replays
// tModLoader's compact control stream against the very same editable projects.
// Local-space parts are still selectable and get their own camera.
function installReplay(api) {
    const baseLoad=api.load, baseRender=api.render;
    const actors=new Map(), programs=new Map();
    const label=document.querySelector('.label small');
    if (label) label.textContent=data.weapons.length+' 组 / '+catalog.length+' 项';
    const hint=document.querySelector('.hint'), singleHint=hint?.textContent;
    function cueBar(item) {
        if (!hint || capture) return;
        // These seek the replay controller, keeping the chosen lens and
        // playback rate. Next/previous stop on the exact contact tick.
        const actions=document.createElement('span');
        actions.className='row';
        actions.style.cssText='gap:4px;flex-wrap:wrap';
        actions.setAttribute('role','group');
        actions.setAttribute('aria-label','按实际命中定位');
        const add=(id,text,fn)=>{
            const btn=document.createElement('button');
            btn.type='button'; btn.id=id; btn.textContent=text;
            btn.style.cssText='padding:6px 9px;border:1px solid #344656;color:#def3f2;min-height:36px';
            btn.onclick=fn;
            actions.append(btn);
        };
        const hits=item.hits;
        const total=document.createElement('span');
        total.textContent=hits.length+' 次命中';
        total.style.marginRight='auto';
        actions.append(total);
        add('prevHit','上一击',()=>api.cue(hits.findLast(t=>t<frame)??hits.at(-1)));
        add('nextHit','下一击',()=>api.cue(hits.find(t=>t>frame)??hits[0]));
        add('mainCue',item.action,()=>api.cue(item.cue,true));
        hint.replaceChildren(actions);
        if (window.parent!==window && location.hash.includes('?rate=')) {
            const link=document.createElement('button');
            link.type='button'; link.id='matchFrame';
            link.style.cssText='justify-content:center;width:100%;min-height:38px;margin-top:9px;border:1px solid #30565a;background:#133033;color:#abf2dd';
            link.textContent='回到录像对照这一帧';
            link.onclick=()=>{
                api.cue(frame);
                parent.postMessage({type:'aftertides-frame',shot:item.name,tick:frame,
                    rate:Number(document.getElementById('speed').value)},
                    location.origin==='null'?'*':location.origin);
            };
            hint.append(link);
        }
    }
    const cameras={
    Aircut:[1,11.82,0.1,-0.01], Amberwake:[19,13.93,0.51,-0.1], Amberwing:[25,12.79,0.0,0.04], Ashtrail:[9,12.91,0.52,-0.01],
    Backdraw:[16,7.8,0.06,0.0], Bellcrab:[12,10.67,-0.01,-0.03], Bendback:[0,12.33,0.47,-0.02], Blowhole:[5,9.93,0.02,0.29],
    Bluecalf:[2,12.62,-0.03,-0.01], Brightfin:[8,14.2,-0.03,0.02], Bubbles:[1,14.14,0.07,0.06], Chaff:[1,10.68,0.03,-0.08],
    Chime:[1,9.23,0.05,-0.05], Clinker:[0,14.2,-0.01,0.01], Coalburst:[1,8.81,0.05,-0.03], Comet:[13,11.79,0.5,0.0],
    Crosswind:[19,2.5,0.0,0.01], Darkfin:[9,14.2,-0.04,0.02], Daycurrent:[4,13.12,0.52,-0.01], Dewbreak:[1,7.80,0.16,-0.03],
    Driftfin:[11,11.48,-0.03,0.02], Drone:[5,12.92,-0.02,0.04], Echo:[16,11.79,0.0,0.0], Eyelet:[0,11.63,0.5,-0.04],
    Firewake:[8,12.05,0.53,-0.01], Flecks:[1,14.2,-0.13,0.0], Fleet:[12,12.82,0.52,-0.02], Flint:[1,13.39,0.01,-0.03],
    Flutter:[6,12.94,-0.03,0.05], Footfall:[1,14.2,-0.1,0.02], Froststamp:[5,9.86,-0.09,0.22], Fumarole:[9,4.47,0.0,0.65],
    Furl:[0,12.96,0.44,-0.05], Gilt:[0,14.2,-0.14,0.0], Glassdust:[0,13.27,0.13,-0.1], Glassrush:[4,12.47,0.53,-0.0],
    Glidefin:[36,11.44,-0.03,0.02], Heartpin:[21,14.2,-0.16,-0.02], Hinge:[1,14.2,-0.02,-0.01], Hoarfrost:[1,8.88,-0.03,0.0],
    Honeycomb:[1,9.25,0.03,-0.2], Hoot:[6,13.92,-0.02,0.01], Incident:[2,10.92,0.54,-0.03], Jetstream:[0,11.7,0.5,0.0],
    Keen:[1,8.72,0.1,-0.17], Kickup:[12,12.76,0.51,-0.1], Kindling:[1,10.3,0.28,-0.06], Lamplight:[9,11.9,0.46,0.01],
    Livecoal:[7,14.2,-0.06,0.03], Loiter:[0,14.2,-0.03,0.03], Meltstrike:[2,7.3,0.04,-0.11], Mooring:[15,14.2,0.0,-0.0],
    Nightcurrent:[7,12.6,0.46,0.02], Owlglass:[35,13.32,-0.01,0.0], Palm:[3,13.6,.14,.14], Paperkite:[42,12.16,-0.03,0.03], Paperwake:[0,12.53,0.52,-0.01],
    Pennon:[1,11.63,0.5,-0.0], Plummet:[20,3.12,-0.01,0.88], Prismchip:[1,10.11,0.07,0.03], Pumice:[8,14.17,0.0,0.0],
    Reflected:[2,10.95,0.54,-0.01], Rewind:[10,12.47,0.51,0.0], Ripple:[5,10.16,0.12,0.13], Rosebird:[19,10.11,-0.04,0.07],
    Rouge:[1,14.2,0.05,0.01], Secondpaw:[13,9.82,-0.02,-0.03], Shoalmates:[2,14.2,-0.01,0.0], Shuttle:[1,12.12,-0.02,0.0],
    Skim:[5,11.85,0.5,-0.06], Skipstone:[17,14.2,-0.07,-0.02], Smoulder:[3,13.55,0.01,0.03], Sniff:[21,11.62,0.0,0.04],
    Snowdust:[1,11.4,0.0,0.07], Snowfoot:[23,10.82,0.02,0.02], Snowrush:[8,13.42,0.54,0.0], Soundwave:[1,10.65,0.06,-0.09],
    Stitch:[1,14.2,0.1,-0.0], Strut:[4,14.04,-0.06,0.03], Sunstone:[1,13.79,-0.01,0.02], Sunwash:[5,11.78,0.5,-0.05],
    Surf:[7,10.16,0.12,0.15], Ticktock:[1,14.2,0.09,0.0], Tinker:[2,14.09,0.0,0.01], Trebled:[3,7.8,0.09,0.0],
    Twinfin:[1,14.2,-0.0,-0.0], Undertint:[7,11.78,0.5,-0.02], Vane:[2,14.2,0.02,0.0], Ventling:[32,13.43,0.01,0.03],
    Windward:[0,6.6,0.09,-0.01],

    };
    Object.assign(fit,cameras);
    // Fixed cameras measured over entire casts. In game pixels, Y up:
    // [full width, centre X/Y, impact width, centre X/Y]. No panning,
    // per-frame auto-zoom or changes to motion when the player switches views.
    const framing={
        Cast2:[530,50,15, 452,172,10], Cast11:[590,98,-4, 461,164,4],
        Cast18:[467,55,3, 397,161,0], Cast82:[702,-55,-14, 481,21,-10],
        Cast4:[375,80,-16, 235,77,-21], Cast12:[615,59,-9, 274,12,25],
        Cast20:[357,56,-4, 238,65,-7], Cast24:[590,77,19, 236,90,-46],
        Cast36:[643,69,-7, 272,89,68], Cast44:[544,54,17, 308,108,6],
        Cast52:[354,61,-10, 232,81,-13], Cast60:[554,67,-8, 302,68,-7],
        Cast72:[893,73,3, 245,63,29], Cast76:[486,99,-7, 269,99,-9],
        Cast84:[665,-44,-16, 269,137,-13],
    };
    const zoomMenu=document.getElementById('zoom');
    const standardOptions=zoomMenu?.innerHTML;
    function lensMenu(item) {
        if (capture || !zoomMenu) return;
        settings.zoom=0;
        if (!item) {
            zoomMenu.innerHTML=standardOptions;
            return;
        }
        const options=item.track
            ? [['完整轨迹',0],['命中特写',-1],['游戏视野',-2]]
            : [['适配画面',0],['放大 1.5×',-3],['放大 2×',-4],['放大 3×',-5]];
        zoomMenu.replaceChildren(...options.map(([label,value])=>new Option(label,String(value))));
    }
    for (const [group,weapon] of data.weapons.entries()) {
        if (!weapon.sequence) continue;
        const item={...weapon.sequence, group, weapon:weapon.name};
        weapon.effects.unshift(item);
        if (capture) catalog.push(item);
        else catalog.splice(catalog.findIndex(x=>x.group===group),0,item);
    }

    // Release every resource owned by the previous choice, including when
    // moving from a joined project to a multi-project take and back.
    let track;
    function clear() {
        stop();
        for (const program of programs.values()) ctx.releaseEffect(program);
        if (effect) ctx.releaseEffect(effect);
        if (companion) ctx.releaseEffect(companion);
        if (exhaust) ctx.releaseEffect(exhaust);
        track=current=effect=companion=exhaust=null;
        actors.clear();
        programs.clear();
    }
    api.load=async name=>{
        const item=byName(name);
        if (item && current===item && track) return;
        if (item?.pack!=='Crest') {
            if (track) { clear(); lensMenu(null); }
            if (hint) hint.textContent=singleHint;
            return baseLoad(name);
        }
        clear();
        try {
            if (item.track) {
                const bytes=await inflate(item.track);
                track=JSON.parse(new TextDecoder().decode(bytes));
                const [width,x,y]=framing[name];
                fit[name]=[item.poster,16*track.units/width,x/track.units,y/track.units];
                const names=new Set(track.frames.flat().filter(c=>c[1]==='play').map(c=>c[2]));
                for (const key of names) {
                    const project=byName(key.split('/')[1]);
                    if (!project || project.group!==item.group) throw Error('工程不匹配 '+key);
                    programs.set(key,await openProject(project));
                }
                cueBar(item);
            } else {
                programs.set(name,await openProject(item));
                track={units:100,frames:[[[1,'play',name,0,0,settings.seed,0]]]};
                if (hint) hint.textContent='单独查看部件的局部动作。选择「完整动作」可还原游戏中的轨迹。';
            }
            lensMenu(item);
            current=item;
        } catch(e) { clear(); throw e; }
    };
    function advance(commands) {
        // Same ordering, random seeds and zero-delta first update as the
        // game bridge and recorder/composite.cjs. No whole-effect scrubbing:
        // seeking back rebuilds births, detached particles and earlier stops.
        const fresh=[];
        for (const [id,op,...v] of commands) {
            if (op==='play') {
                const [name,layer,priority,seed,start]=v;
                const handle=ctx.play(programs.get(name),0,0,0);
                if (!handle) throw Error('无法播放 '+name);
                handle.setRandomSeed(seed);
                const actor={id,handle,layer,priority,speed:1};
                actors.set(id,actor);
                fresh.push({actor,start});
                continue;
            }
            const actor=actors.get(id);
            if (!actor) continue;
            const h=actor.handle;
            switch (op) {
                case 'position': h.setLocation(v[0]/track.units,v[1]/track.units,0); break;
                case 'rotation': h.setRotation(0,0,v[0]); break;
                case 'scale': h.setScale(...v); break;
                case 'color': h.setAllColor(...v); break;
                case 'speed': actor.speed=v[0]; h.setSpeed(v[0]); break;
                case 'root': h.stopRoot(); break;
                case 'stop': h.stop(); actors.delete(id); break;
                default: throw Error('未识别的控制指令 '+op);
            }
        }
        for (const {actor,start} of fresh) if (actors.has(actor.id)) {
            if (start>0) actor.handle.setFrame(start);
            actor.handle.setSpeed(0);
        }
        ctx.update(1);
        for (const {actor} of fresh) if (actors.has(actor.id)) actor.handle.setSpeed(actor.speed);
        for (const [id,actor] of actors) if (!actor.handle.exists) actors.delete(id);
    }
    api.render=next=>{
        if (!track) return baseRender(next);
        if (next<0 || next>=current.frames) throw Error('帧号超出范围');
        if (next<frame) { stop(); actors.clear(); }
        while (frame<next) advance(track.frames[++frame]||[]);
        const rgb=settings.background.slice(1).match(/../g).map(x=>parseInt(x,16)/255);
        gl.viewport(0,0,canvas.width,canvas.height);
        gl.clearColor(...rgb,1);
        gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
        const [,normal,cx,cy]=fit[current.name];
        let zoom=settings.zoom>0?settings.zoom:normal, x=cx, y=cy;
        if (current.track && settings.zoom===-1) {
            const [,,,width,px,py]=framing[current.name];
            zoom=16*track.units/width;
            x=px/track.units; y=py/track.units;
        } else if (current.track && settings.zoom===-2) {
            zoom=16*track.units/track.width;
            x=y=0;
        } else if (!current.track && settings.zoom<=-3) {
            zoom*=[1.5,2,3][-settings.zoom-3];
        }
        ctx.setProjectionOrthographic(16/zoom,9/zoom,.1,190);
        ctx.setCameraLookAt(x,y,50,x,y,0,0,1,0);
        const sorted=[...actors.values()].sort((a,b)=>a.layer-b.layer||a.priority-b.priority||a.id-b.id);
        ctx.beginDraw();
        for (const actor of sorted) ctx.drawHandle(actor.handle);
        ctx.endDraw();
        const err=gl.getError();
        if (err||gl.isContextLost()) throw Error('WebGL 异常 '+err);
    };
}
installReplay(viewer);
