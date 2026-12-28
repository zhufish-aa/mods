'use strict';
const canvas = document.getElementById('stage');
const capture = new URLSearchParams(location.search).has('render');
const compact = matchMedia('(max-width: 600px)');
for (const [target,key] of Object.entries(data.aliases||{})) data.files[target]=data.files[key];
const catalog = data.weapons.flatMap((weapon, id) =>
    weapon.effects.map(effect => ({...effect, weapon: weapon.name, group: id})));
const byName = name => catalog.find(item => item.name === name);
// Poster frame and camera fit (zoom, x, y) for each standalone project.
const fit = {
    Drawsteel:[8,2.64,.43,.02], Passado:[8,3.15,1.4,0], Hammerfall:[13,1.66,1.89,.18],
    Riftwave:[5,1.67,1.94,.17], Resolve:[37,4.25,-.35,-.51], Poise:[6,5,-.66,-.46],
    Snapcut:[8,2.64,.43,0], Chronocut:[11,2.23,1.14,.22], Arcbolt:[7,1.26,5.2,0],
    Railshot:[5,1.27,5.3,0], Honeyspark:[15,4.95,-.56,.52], Firefly:[7,14.3,0,.05],
    Pilejack:[13,5.67,-.71,.13], Scuttle:[4,13,0,0], Medusa:[17,3.86,0,.46], Float:[5,12,0,-.11],
    Tinsel:[2,4.28,0,0], Ionspall:[2,5.2,.12,0], Cinderpop:[3,7.3,0,.1],
    Clangor:[2,6.5,0,0], Splume:[7,5.2,0,.12],
    Twinfall:[16,1.46,4.17,0], Starwake:[9,1.46,4.17,0], Longspur:[11,1.16,5.04,0], Pinion:[6,1.21,5.3,0],
    Redline:[5,1.07,5.67,0], Slug:[3,1.13,5.98,0], Needlewing:[10,6.2,-.59,.29],
    Hover:[5,15,0,0], Porpoise:[18,3.27,0,.19], Sounding:[10,14,0,0],
    AstralBurst:[2,3.9,0,0], Barb:[2,5.7,0,0], HotChip:[2,3.63,.31,0], Dew:[1,12,0,0], Brine:[2,8,0,0],
    Lunge:[10,3.47,1.64,0], Ripcut:[18,1.88,.54,0], Headsman:[22,1.14,4.48,0],
    Sunblade:[5,1.18,5.32,0], Skate:[7,2.92,.35,0], Castoff:[13,2.42,2.28,0],
    Wheelride:[7,2.62,2.28,0], Scissor:[16,2.33,.52,0], Geyser:[18,1.72,0,.84],
    Estuary:[8,4.2,.51,.39], Arbalest:[9,1.2,5.3,0], Flechette:[6,1.18,5.4,0],
    Longdraw:[9,1.2,5.23,0], Prism:[5,1.21,5.19,0],
    Cleave:[2,3.4,.33,0], Grind:[3,4.1,0,0], Foamshock:[3,3,0,.25],
    Splitwood:[3,4,.18,0], Starcrack:[3,3,.26,0],
    Drawtide:[16,1.06,4.99,.44], Rift:[10,1.16,5.87,.52], Moonfall:[11,1.53,1.39,.92], Verdict:[5,1.57,0,1.04],
    Howitzer:[10,1.12,5.35,0], Warhead:[7,1.14,5.46,0], Helios:[14,1.36,0,1.86], Prayer:[5,3.6,.61,.82],
    Pounce:[18,7.1,-.41,.34], Crouch:[13,15,-.06,0], Disrupt:[12,6.1,-.59,.13], Glide:[6,14,-.18,.03],
    Nick:[3,3.38,.08,0], Wildfire:[4,2.65,.3,.26], Sunburst:[3,3.27,0,0], Ampere:[3,13,0,0], Jadebreak:[3,11.8,.05,0],
    Dragcut:[17,1.05,5.47,.5], Stoke:[17,1.03,5.52,.37], Caldera:[22,1.04,5.26,1.03],
    Sunrise:[10,1.19,6.54,.54], Brand:[10,1.19,6.35,.24], Landslide:[10,1.16,6.1,1.05],
    Revenant:[11,2.21,.08,.46], Vigil:[6,5.8,0,0], Sidewinder:[14,2.67,-1.23,.07], Nest:[9,3.8,-.31,0],
    Maelstrom:[14,2.74,0,.75], Zephyr:[6,4.75,.64,.36], Serac:[14,1.91,3.37,0],
    // Frame the late debris as well as the flash, in local attack space.
    Scoria:[3,3.25,.24,-.12], Riposte:[3,4.36,0,-.04], Venom:[3,3.78,.1,-.12],
    Gust:[4,3.73,.3,0], Splinterice:[3,3.37,0,-.11],
    Brimstone:[9,2.45,1.3,.55], Hooklift:[7,2.85,.45,0], Rend:[7,2.85,.45,0],
    Reaping:[11,2.65,.7,.02], Bloodwheel:[9,2.38,1.84,0],
    Sunfall:[11,2.95,1.1,.28], Sunsurge:[9,2.88,.85,.3], Daystar:[14,2.72,1.56,.37],
    Bolide:[9,2.42,-.49,.87], Starfall:[11,2.33,-.68,.92], Folio:[5,5.2,0,.48],
    Stooping:[11,2.96,0,.46], Soaring:[3,7.1,0,.09],
    Clang:[2,4.5,0,0], Drain:[2,4.5,0,0], Rayburst:[2,4.5,0,0],
    Stardrop:[2,4.5,0,0], Talon:[2,4.5,0,0],
    Unsheathe:[8,2.84,1.65,.09], Backcut:[9,2.94,1.53,.18],
    Sundering:[11,2.71,1.54,.19], PyreCut:[10,2.84,1.69,.37], Tomahawk:[9,3.09,1.78,-.11],
    Discharge:[5,3.12,1.69,0], Fulmination:[10,2.55,0,0], Capacitor:[3,6,0,0],
    Booster:[19,2.4,1.12,.33], Battery:[7,2.4,1.12,.33], Exhaust:[3,4,-.45,0], Detonation:[4,2.62,0,.3],
    Hailshot:[8,1.65,3.94,0], Whiteout:[10,1.65,3.94,0], Bowstring:[3,5.2,0,0],
    Bloodsteel:[2,4.7,0,0], Splinter:[3,4.6,0,0], ArcBurn:[2,4.7,0,0],
    Spall:[2,4.7,0,0], Rimebreak:[3,4.4,0,0],
    Forgefall:[8,2.81,1.02,.55], Fault:[16,3.3,1.72,.56],
    Drive:[6,4.51,1.3,0], Hook:[7,3.6,1.28,.28], Knockout:[10,3.21,1.92,0],
    Sabot:[2,1.58,4.25,0], Breach:[9,3.12,-.65,0], Blast:[2,4.2,0,0],
    Spring:[11,2.61,0,.52], Wellcast:[2,5,.26,0],
    Judgment:[6,1.99,0,1.17], Decree:[9,1.41,0,1.29], Invoke:[2,5,.26,0],
    Crush:[3,4.2,0,0], Smash:[2,4.5,.34,0], Ruin:[3,3.9,.32,0],
    ExitWound:[2,4.15,.37,0], SplashHit:[3,4.3,0,0], Sever:[3,4.1,0,0],
    Squall:[8,1.68,4.15,0], Shear:[8,1.68,4.15,0], Twister:[10,2.66,.1,.63],
    Sunjet:[7,2.56,2.58,0], Daybreak:[12,1.82,0,1.27],
    Gravity:[18,2.83,-.73,.16], Collapse:[5,3.06,0,0],
    Scissors:[9,3.29,1.79,0], Downpour:[13,2.36,1.74,.25],
    Jab:[6,4.25,1.43,0], Overload:[10,2.64,2.45,0], Uppercut:[10,2.44,1.48,.38],
    Spark:[3,5,0,0], JetDust:[3,5,0,0], Bloodsilk:[3,5,0,0],
    UmbraDust:[3,5,0,0], Slag:[3,5,0,0], Primer:[3,5,0,0], Nock:[3,5,0,0],
    Jade:[9,1.92,.86,0], Flourish:[11,1.9,1.89,0], Whirl:[11,2.96,0,0],
    Moonbreak:[17,1.61,.15,0], Glacier:[41,2.69,0,.59], Shatter:[7,2.69,0,.59],
    Meteor:[21,1.84,-.25,1.03], Longshot:[8,2.92,1.13,0], Rebound:[23,2.9,1.12,0],
    Rumble:[5,2.31,.57,.29], Gale:[6,3.1,3.21,.17],
    Frostcast:[3,6,.16,0], Firecast:[3,6,.16,0],
    Breech:[2,4.13,.42,0], JadeChips:[3,4.7,0,0], FrostChips:[3,4.7,0,0],
    Percussion:[3,4.7,0,0], Carbon:[3,4.7,0,0], MoonDust:[3,4.7,0,0],
    Tidewall:[12,2.05,1.78,0], Sandshot:[5,2.52,1.88,0], Thunder:[14,2.58,.82,.85],
    Frostfire:[7,2.5,2.1,0], Fireball:[18,2.23,-1,0], Inferno:[6,2.55,0,0], FlameJet:[15,2.66,1.36,0],
    Volley:[5,2.52,1.88,0], EmberLance:[6,2.5,2.1,0],
    SaltSpray:[4,4.7,0,0], Silica:[3,4.4,0,0], Rain:[3,4.5,0,0],
    Spindrift:[4,4.5,0,0], Cinders:[3,4.5,0,0],
    MeridianWake:[9,1.70,0,0], Northfall:[3,4.1,0,0], Escapement:[18,2.08,0,0], Swarf:[3,4.1,0,0],
    CloudGate:[9,2.98,1.31,.37], Tilebreak:[3,4.1,0,0], Downbeat:[11,1.78,1.03,0],
    Cadenza:[11,1.73,.55,0], Aftertone:[3,4.1,0,0], ReedJet:[8,1.15,6.35,0], ReedBreath:[35,1.15,6.35,0],
    LavaFang:[6,2.05,1.35,0], Backdraft:[33,4,0,0], Kindle:[48,3.2,0,.1],
    Briar:[3,3.4,-1.6,0], Quill:[1,3.3,0,0], Thickets:[2,1.7,.4,.1],
    Copper:[4,.85,1.6,-.6], Clink:[2,1.55,.85,-1.1], Mallet:[5,1.45,1.7,.8],
    Shale:[5,1.75,0,-.3], Pearl:[11,3.9,-.8,0], Wake:[0,5,0,0],
    Spray:[6,1.2,.3,-.9], Bramble:[5,1.4,.3,.5], Rosette:[5,1.6,.45,.45],
    Rime:[9,2.1,-1.2,.8], Flurry:[0,4,0,0], Frostchip:[3,1.85,0,.25],
    Thread:[4,3.1,-1.25,0], SilkWake:[0,6,0,0], Lace:[3,2.25,-.3,0],
    Wisp:[14,4,-.4,0], Stardust:[0,5,0,0], Geode:[1,1.85,0,.15],
    Blunder:[3,1.4,-.1,0], Cinder:[1,3.2,.55,-.1]
};
// In the game, the fireball moves from the muzzle to the chosen point.
const joins = {Hammerfall:['Riftwave',9], Arcbolt:['Railshot',2],
    Twinfall:['Starwake',7], Longspur:['Pinion',5], Redline:['Slug',2],
    Headsman:['Sunblade',18], Castoff:['Wheelride',6],
    Arbalest:['Flechette',4], Longdraw:['Prism',5],
    Drawtide:['Rift',7], Moonfall:['Verdict',7], Howitzer:['Warhead',3],
    Dragcut:['Sunrise',8], Stoke:['Brand',8], Caldera:['Landslide',12],
    Booster:['Detonation',16], Battery:['Detonation',16], Discharge:['Capacitor',0],
    Fulmination:['Capacitor',0], Hailshot:['Bowstring',0], Whiteout:['Bowstring',0],
    Forgefall:['Fault',0], Breach:['Blast',0], Spring:['Wellcast',0],
    Judgment:['Invoke',0], Decree:['Invoke',0], Gravity:['Collapse',13], Twister:['Nock',0], Daybreak:['Primer',0],
    Flourish:['Gale',7], Moonbreak:['Rumble',13],
    Glacier:['Frostcast',0], Shatter:['Frostcast',0], Meteor:['Firecast',0],
    Longshot:['Breech',0], Fireball:['Inferno',12], Sandshot:['Volley',9], Frostfire:['EmberLance',12]};
for (const [name,[part,tick]] of Object.entries(joins)){
    const main = byName(name), second = byName(part);
    if (main && second) {
        main.join = {item:second, tick};
        main.frames = Math.max(main.frames, tick+second.frames);
    }
}
let companion, joined, exhaust, nozzle;
const settings = {background:'#0e1924', zoom:0, seed:13217};
let gl, ctx, current, effect, handle, frame = -1;
const inflate = async str => {
    const bytes = typeof Uint8Array.fromBase64 === 'function'
        ? Uint8Array.fromBase64(str) : Uint8Array.from(atob(str), c => c.charCodeAt(0));
    const stream = new Blob([bytes]).stream().pipeThrough(new DecompressionStream('deflate'));
    return new Response(stream).arrayBuffer();
};
async function resource(path) {
    path = path.replace(/\\/g, '/');
    if (!Object.hasOwn(data.files, path)) throw Error('缺少资源 ' + path);
    const buf = await inflate(data.files[path]);
    if (!path.toLowerCase().endsWith('.png')) return buf;
    const image = new Image();
    image.src = URL.createObjectURL(new Blob([buf], {type:'image/png'}));
    try { await image.decode(); return image; }
    finally { URL.revokeObjectURL(image.src); }
}
async function init() {
    const options = {alpha:false, antialias:true, preserveDrawingBuffer:true};
    // The narrow player already supersamples the displayed area. Avoid
    // multisampling every transparent layer on top of that.
    if (!capture && compact.matches) options.antialias = false;
    gl = canvas.getContext('webgl2',options);
    if (!gl) throw Error('需要 WebGL 2。请使用支持 WebGL 2 的新版浏览器。');
    const url = URL.createObjectURL(new Blob([await inflate(data.wasm)], {type:'application/wasm'}));
    try {
        await new Promise((resolve, reject) => effekseer.initRuntime(url, resolve, () => reject(Error('WASM 初始化失败'))));
    } finally { URL.revokeObjectURL(url); }
    ctx = effekseer.createContext();
    ctx.init(gl, {instanceMaxCount:4608, squareMaxCount:5120});
    ctx.setResourceLoader((path, ok, fail) => {
        // WebGL compiles the source .efkmat when no optional precompiled .efkmatd exists.
        if (path.endsWith('.efkmatd') && !Object.hasOwn(data.files, path)) return;
        resource(path).then(ok).catch(e => fail(String(e),path));
    });
}
function stop() {
    ctx.stopAll();
    ctx.update(1);
    nozzle = joined = handle = null;
    frame = -1;
}
async function load(name) {
    const item = byName(name);
    if (!item) throw Error('找不到工程 ' + name);
    if (current === item && effect) return;
    stop();
    if (effect) { ctx.releaseEffect(effect); effect = null; }
    if (companion) {ctx.releaseEffect(companion); companion=null;}
    if (exhaust) {ctx.releaseEffect(exhaust); exhaust=null;}
    current = item;
    if (item.pack==='Rush' && ['Booster','Battery'].includes(item.name))exhaust=await openProject(byName('Exhaust'));
    if(item.join) companion = await openProject(item.join.item);
    effect = await openProject(item);
}
async function openProject(item) {
    const name=item.name;
    // A local file can load sibling scripts even when fetch(file:) is disabled.
    // Per-weapon pages and offline exports already contain their own data.
    if (data.bundles && !data.files[item.key]) {
        const script=document.createElement('script');
        script.src=data.bundles[item.bundle || item.pack];
        try {
            await new Promise((resolve,reject)=>{
                script.onload=resolve;
                script.onerror=()=>reject(Error('无法载入特效资源 '+item.pack));
                document.head.append(script);
            });
        } finally { script.remove(); }
    }
    const bytes = await resource(item.key);
    // Cached dependencies can make the runtime call onload before loadEffect returns.
    // Read its return value only after both operations have finished.
    let loaded;
    await new Promise((resolve,reject) => {
        const timer = setTimeout(() => reject(Error(name + ' 资源加载超时')), 30000);
        loaded = ctx.loadEffect(bytes, 1,
            () => { clearTimeout(timer); resolve(); },
            (reason,path) => { clearTimeout(timer); reject(Error(reason+' '+path)); },
            path => item.pack + '/' + path);
    });
    return loaded;
}
function render(next) {
    if (!effect || next < 0 || next >= current.frames) throw Error('帧号超出范围');
    if (next < frame) stop();
    if (!handle) {
        // Match Tools/Effekseer/EditorReference.ps1 offsets and Reference.cjs timing.
        const x = ['Blunder','Bramble'].includes(current.name) ? -4 : 0;
        handle = ctx.play(effect, x, 0, 0);
        if (!handle) throw Error('播放失败 ' + current.name);
        handle.setRandomSeed(settings.seed);
    }
    while (frame < next) {
        const tick=frame+1;
        if (current.join && tick===current.join.tick) {
            joined=ctx.play(companion,0,0,0);
            if(!joined)throw Error('播放失败 '+current.join.item.name);
            joined.setRandomSeed(settings.seed);
            if(settings.aim && current.name!=='Fireball')joined.setRotation(0,0,settings.aim);
        }
        if(current.name==='Moonfall' && joined && tick===7){
            const a=settings.aim||0;
            joined.setLocation(3.87*Math.cos(a),3.87*Math.sin(a),0);
        }
        if(current.name==='Fireball' && tick<12) {
            const d=(settings.reach || 240)/100*((tick+1)/12-1);
            handle.setLocation(d*Math.cos(settings.aim||0),Math.sin(settings.aim||0)*d,0);
        }
        if (current.name==='Longshot' || current.name==='Rebound') {
            const back=current.name==='Rebound';
            const clamp=x=>Math.max(0,Math.min(x,1));
            const ease=x=>clamp(x)**2*(3-2*clamp(x));
            const q=back ? 1-ease((tick-16)/16) : 1-(1-clamp((tick+1)/17))**1.38;
            const kick=back ? 0 : .81*ease((tick-20)/14);
            const x=(settings.reach||196)*q/100+kick;
            const angle=settings.aim||0;
            handle.setLocation(x*Math.cos(angle),x*Math.sin(angle),0);
            handle.setRotation(0,0,angle+(back?Math.PI:0));
        }
        if((current.pack==='Breakers'||current.pack==='Tempest'||current.pack==='Flare'||current.pack==='Swell'||current.pack==='Shoal'||current.pack==='Breakwater') && !tick) handle.setRotation(0,0,settings.aim||0);
        if(current.pack==='Rush'){
            const a=settings.aim||0, c=Math.cos(a), s=Math.sin(a);
            if(!tick && current.name!=='Fulmination')handle.setRotation(0,0,a);
            if(current.name==='Fulmination' && joined)joined.setLocation(-1.92*c,-1.92*s,0);
            if(exhaust){
                if(!tick){
                    nozzle=ctx.play(exhaust,0,0,0);
                    nozzle.setRandomSeed(settings.seed);
                    nozzle.setRotation(0,0,a);
                    nozzle.setSpeed(0);
                }
                const u=Math.min(1,tick/14),distance=(settings.reach||274)/100;
                const x=distance*(.48*u+.52*u*u);
                if(handle.exists)handle.setLocation(x*c,x*s,0);
                if(joined){joined.setLocation(distance*c,distance*s,0);joined.setRotation(0,0,0);}
            }
        }
        if(current.pack==='Impact' && !tick){
            const a=settings.aim||0;
            if(['Forgefall','Fault','Drive','Hook','Knockout','Sabot','Blast'].includes(current.name)){
                handle.setRotation(0,0,a);
            } else if(joined){
                const d=current.name==='Breach'?1.73:1.69;
                joined.setLocation(-d*Math.cos(a),-d*Math.sin(a),0);
                if(current.name==='Breach')handle.setRotation(0,0,a);
            }
        }
        if(current.pack==='Jet'){
            const world=['Daybreak','Twister','Collapse'].includes(current.name);
            const a=settings.aim||0, c=Math.cos(a), s=Math.sin(a);
            if(!tick && !world)handle.setRotation(0,0,a);
            if(!tick && world && joined)joined.setLocation(-1.98*c,-1.98*s,0);
            if(current.name==='Gravity'){
                const u=Math.min(1,(tick+1)/13), x=(u-1)*(settings.reach||208)/100;
                handle.setLocation(x*c,x*s+2.32*u*(1-u),0);
                handle.setRotation(0,0,Math.atan2((settings.reach||208)*s+232*(1-2*u),(settings.reach||208)*c));
                if(joined)joined.setRotation(0,0,0);
            }
        }
        if(settings.aim && !tick && current.pack==='Surge'){
            if(['Glacier','Shatter','Meteor'].includes(current.name))handle.setScale(-1,1,1);
            else if(!['Glacier','Shatter','Rebound'].includes(current.name))handle.setRotation(0,0,settings.aim);
        }
        if(joined && ['Glacier','Shatter','Meteor'].includes(current.name) && tick<12){
            const side=settings.aim?-1:1, a=.14*Math.sin(Math.PI*Math.min(1,tick/10));
            joined.setLocation(side*(-2.66+.6*Math.cos(a)),.6*Math.sin(a),0);
            joined.setRotation(0,0,side===1?a:Math.PI-a);
        }
        if (settings.aim && !tick && current.pack==='Undertow') {
            if(current.name==='Thunder')handle.setScale(-1,1,1);
            else handle.setRotation(0,0,settings.aim);
        }
        // Match the zero-delta first tick in Bridge.cpp, even when seeking.
        if((current.pack==='Undertow'||current.pack==='Surge'||current.pack==='Jet'||current.pack==='Impact'||current.pack==='Rush'||(current.pack==='Breakers'||current.pack==='Tempest'||current.pack==='Flare'||current.pack==='Swell'||current.pack==='Shoal'||current.pack==='Breakwater')) && !tick)handle.setSpeed(0);
        if(joined && tick===current.join.tick)joined.setSpeed(0);
        ctx.update(1);
        if((current.pack==='Undertow'||current.pack==='Surge'||current.pack==='Jet'||current.pack==='Impact'||current.pack==='Rush'||(current.pack==='Breakers'||current.pack==='Tempest'||current.pack==='Flare'||current.pack==='Swell'||current.pack==='Shoal'||current.pack==='Breakwater')) && !tick)handle.setSpeed(1);
        if(joined && tick===current.join.tick)joined.setSpeed(1);
        if(nozzle && !tick)nozzle.setSpeed(1);
        frame++;
    }
    const rgb = settings.background.slice(1).match(/../g).map(s => parseInt(s,16)/255);
    gl.viewport(0,0,canvas.width,canvas.height);
    gl.clearColor(...rgb,1);
    gl.clear(gl.COLOR_BUFFER_BIT | gl.DEPTH_BUFFER_BIT);
    const [,fitZoom,cx,cy] = fit[current.name];
    const zoom = settings.zoom || fitZoom;
    const x = settings.zoom === 1 ? 0 : cx, y = settings.zoom === 1 ? 0 : cy;
    ctx.setProjectionOrthographic(16/zoom,9/zoom,.1,190);
    ctx.setCameraLookAt(x,y,50,x,y,0,0,1,0);
    if (current.join) {
        ctx.beginDraw();
        if(nozzle?.exists)ctx.drawHandle(nozzle);
        if(handle.exists)ctx.drawHandle(handle);
        if(joined?.exists)ctx.drawHandle(joined);
        ctx.endDraw();
    } else ctx.draw();
    const err = gl.getError();
    if (err || gl.isContextLost()) throw Error('WebGL 异常 ' + err);
}
window.viewer = {ready:init(), catalog, fit, load, render, settings, canvas, get frame(){return frame;}};

function wire() {
    // <replay>
    const {load,render} = viewer;
    let filmTick;
    // </replay>
    const $ = id => document.getElementById(id);
    const fullWidth = canvas.width;
    let busy = true, playing = false, loop = true, last = 0, carry = 0, animation;
    const pressed = (button, active) => button.setAttribute('aria-pressed', String(active));
    function lock(value, message) {
        busy = value;
        $('notice').hidden = !value;
        $('notice').textContent = message || '正在加载…';
        document.querySelectorAll('button,select,input').forEach(el => el.disabled = value);
    }
    function draw(n) {
        // <replay>
        if (current.track && filmTick!==undefined) {
            n=Math.min(filmTick,current.frames-1);
            filmTick=undefined;
        }
        // </replay>
        render(n);
        $('seek').value = n;
        $('seek').style.setProperty('--played', (n/(current.frames-1)*100)+'%');
        // <replay>
        if (current.track) {
            // Match the MP4 counter. The timeline and renderer stay zero based.
            $('time').innerHTML = '<b>'+(n+1)+'</b> / '+current.frames+' 帧';
            return;
        }
        // </replay>
        $('time').innerHTML = '<b>'+String(n).padStart(2,'0')+'</b> / '+(current.frames-1)+' 帧';
    }
    // Use a smaller buffer only during playback on small screens. Restore
    // the same 1280 × 720 frame for inspection, stepping and PNG export.
    function resizePlayer() {
        if (busy || frame < 0 || gl.isContextLost()) return;
        const density = Math.min(2.5,Math.max(2,devicePixelRatio));
        const preview = Math.max(640,16*Math.ceil(canvas.clientWidth*density/16));
        const width = playing && compact.matches ? Math.min(fullWidth,preview) : fullWidth;
        if (width === canvas.width) return;
        canvas.width = width;
        canvas.height = width*9/16;
        render(frame);
    }
    window.addEventListener('resize',resizePlayer);
    function tick(now) {
        if (!playing) return;
        carry += Math.max(0,Math.min(120,now-last))*.06*Number($('speed').value);
        last = now;
        const step = Math.floor(carry);
        carry -= step;
        if (step) {
            if (frame+step >= current.frames && !loop) {
                draw(current.frames-1);
                play(false);
                return;
            }
            draw((frame+step) % current.frames);
        }
        animation = requestAnimationFrame(tick);
    }
    function play(value) {
        cancelAnimationFrame(animation);
        playing = value;
        resizePlayer();
        $('playicon').setAttribute('d',value?'M6 4h4v16H6zM14 4h4v16h-4z':'M6 4v16l14-8z');
        $('play').setAttribute('aria-label',value?'暂停':'播放');
        if (!value) return;
        if (frame>=current.frames-1) draw(0);
        last = performance.now(); carry = 0;
        animation = requestAnimationFrame(tick);
    }
    function error(e) {
        play(false);
        lock(true,String(e.message || e));
        console.error(e);
    }
    async function select(name) {
        const item = byName(name), group = data.weapons[item.group];
        const resume = playing;
        play(false);
        $('weapon').textContent = item.weapon;
        $('project').textContent = item.pack+' / '+name;
        Array.from($('weapons').children).forEach((btn,i)=>pressed(btn,i===item.group));
        $('effects').replaceChildren(...group.effects.map(e=>{
            const btn = document.createElement('button');
            btn.textContent = e.title; btn.title = e.name;
            btn.dataset.name = e.name;
            pressed(btn,e.name===name);
            btn.onclick = () => select(e.name);
            return btn;
        }));
        lock(true,'正在加载 '+name+'…');
        try {
            await viewer.ready;
            await load(name);
            $('seek').max = current.frames-1;
            draw(resume ? 0 : fit[name][0]);
            lock(false);
            if (resume) play(true);
        } catch(e) { error(e); }
    }
    data.weapons.forEach(w=>{
        const btn=document.createElement('button');
        const image=new Image();
        image.src='data:image/png;base64,'+w.icon;
        image.alt='';
        const count=document.createElement('small');
        count.textContent=String(w.effects.length).padStart(2,'0');
        btn.append(image,w.name,count);
        btn.onclick=()=>select(w.effects[0].name);
        $('weapons').append(btn);
    });
    for(const [color,title] of [['#0e1924','深海'],['#000000','纯黑'],['#69515b','黄昏'],['#96a4b2','浅灰']]){
        const button=document.createElement('button');
        button.style.setProperty('--bg',color);
        button.title=title;button.setAttribute('aria-label',title);
        pressed(button, settings.background===color);
        button.onclick=()=>{
            settings.background=color;
            Array.from($('colors').children).forEach(b=>pressed(b,b===button));
            draw(frame);
        };
        $('colors').append(button);
    }
    $('play').onclick=()=>play(!playing);
    $('restart').onclick=()=>{draw(0);play(true);};
    $('loop').onclick=()=>{loop=!loop; pressed($('loop'),loop);};
    const seek=n=>{play(false);draw(Math.min(Math.max(n,0),current.frames-1));};
    // <replay>
    viewer.cue=(n,resume=false)=>{ if(!busy){seek(n); if(resume)play(true);} };
    // </replay>
    $('prev').onclick=()=>seek(frame-1);
    $('next').onclick=()=>seek(frame+1);
    $('seek').oninput=e=>seek(+e.target.value);
    $('zoom').onchange=e=>{settings.zoom=+e.target.value;draw(frame);};
    $('export').onclick=()=>{
        play(false);
        const a=document.createElement('a');
        a.download=current.name+'-'+String(frame).padStart(3,'0')+'.png';
        a.href=canvas.toDataURL();
        a.click();
    };
    window.addEventListener('keydown',e=>{
        if(busy||e.altKey||e.ctrlKey||e.metaKey||e.target.matches('select'))return;
        if (e.key===' ') play(!playing);
        else if (e.key==='ArrowLeft') seek(frame-1);
        else if (e.key==='ArrowRight') seek(frame+1);
        else return;
        e.preventDefault();
    });
    canvas.addEventListener('webglcontextlost',()=>error(Error('WebGL 上下文已丢失，请刷新页面。')));
    document.body.classList.toggle('embedded',window.parent!==window);
    // <replay>
    const [shot,query]=location.hash.slice(1).split('?');
    if (query && byName(shot)?.track) {
        const prefs=new URLSearchParams(query);
        const rate=Number(prefs.get('rate'));
        const tick=Number(prefs.get('tick'));
        if (prefs.has('tick') && Number.isSafeInteger(tick) && tick>=0) filmTick=tick;
        const rates=[.25,.5,.75,1,1.5,2];
        $('speed').replaceChildren(...rates.map(v=>new Option(v+'×',String(v))));
        $('speed').value=String(rates.includes(rate)?rate:1);
        select(shot);
        return;
    }
    // </replay>
    select(byName(location.hash.slice(1))?.name || byName(window.name)?.name || catalog[0].name);
}
// <replay>
/*REPLAY*/
// </replay>
if(!capture) wire();
