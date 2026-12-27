// Warm-run cost of one real Effekseer view. The CPU wait for a pixel
// readback is included in both measurements. This is not native game FPS.
const { chromium } = require('playwright-core');
const fs = require('node:fs');
const path = require('node:path');
const zlib = require('node:zlib');
const assert = require('node:assert/strict');
const url = process.env.GALLERY_URL || 'http://127.0.0.1:'+(process.env.PORT||3000)+'/';

async function probe({number, take}) {
    const item = byName('Cast'+number);
    if (take) {
        item.track = take.track;
        item.frames = take.length;
    }
    await viewer.load(item.name);
    settings.zoom = -2;
    const live = new Set(), play = ctx.play;
    let peak = 0, created = 0;
    const pixel = new Uint8Array(4);
    const wait = () => gl.readPixels(399,224,1,1,gl.RGBA,gl.UNSIGNED_BYTE,pixel);
    // Count alive handles during warm-up only. An individual handle can
    // contain many particles. Do not confuse this with an instance count.
    ctx.play = function(...args) {
        const h = play.apply(this,args);
        if (h) { live.add(h); created++; }
        return h;
    };
    for (let t=0; t<item.frames; t++) {
        viewer.render(t);
        for (const h of live) if (!h.exists) live.delete(h);
        peak = Math.max(live.size, peak);
    }
    ctx.play = play;
    // Check the same handles that we measured before playback can reuse a
    // native ID. Do the timed pass without a JS hook in the play path.
    stop();
    for (let i=0; i<6; i++) ctx.update(1);
    for (const h of live) if (!h.exists) live.delete(h);
    wait();
    const clear = [], frameMS = [];
    for (let t=0; t<item.frames; t++) {
        const start = performance.now();
        gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
        wait();
        const mid = performance.now();
        viewer.render(t);
        wait();
        const end = performance.now();
        clear.push(mid - start);
        frameMS.push(end - mid);
    }
    stop();
    const at = (values,p) => +values.sort((a,b)=>a-b)[Math.floor(p*values.length)].toFixed(2);
    return {number, frames:item.frames, peak, created, remaining:live.size, clearMS:at(clear,.5),
        medianMS:at(frameMS,.5), p95MS:at(frameMS,.95), error:gl.getError()};
}

(async()=>{
    const browser = await chromium.launch({
        executablePath:process.env.CHROME || '/usr/bin/chromium',
        args:['--use-angle=swiftshader','--enable-unsafe-swiftshader']
    });
    const files = process.argv.slice(2);
    const takes = files.length ? files.map(file=>{
        const number = Number(path.basename(file,'.json').slice(1));
        const trace = JSON.parse(fs.readFileSync(file));
        trace.frames = trace.frames.map(events=>events.filter(e=>e[1]!=='sound'));
        return {number,take:{track:zlib.deflateSync(JSON.stringify(trace)).toString('base64'),
            length:trace.frames.length}};
    }) : [2,4,11,12,18,20,24,36,44,52,60,72,76,82,84].map(number=>({number}));
    try {
        const page = await browser.newPage();
        page.on('pageerror',e=>{ console.error(e); process.exitCode=1; });
        await page.goto(url+'effects.html?render');
        console.log(await page.evaluate(async()=>{
            await viewer.ready;
            canvas.width = 800;
            canvas.height = 450;
            const ext = gl.getExtension('WEBGL_debug_renderer_info');
            return ext ? gl.getParameter(ext.UNMASKED_RENDERER_WEBGL) : 'unknown driver';
        }));
        for (const take of takes) {
            const result = await page.evaluate(probe,take);
            console.log(JSON.stringify(result));
            assert.ok(result.peak>0 && !result.error && !result.remaining);
        }
    } finally { await browser.close(); }
})().catch(error=>{console.error(error);process.exitCode=1;});
