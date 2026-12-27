// Browser regression for the fifteen previously unregistered weapons. This
// exercises the actual split player files, not a substitute fixture or shader.
const {chromium}=require('playwright-core');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const url=process.env.GALLERY_URL || 'http://127.0.0.1:'+(process.env.PORT||3000)+'/';
const shots=[11,2,18,82,84,4,12,20,24,36,44,52,60,72,76];
const results=__dirname+'/build/crest';
fs.mkdirSync(results,{recursive:true});

async function exercise(number){
    const sequence='Cast'+number;
    const count=viewer.catalog.length;
    const items=viewer.catalog.filter(x=>x.pack==='Crest');
    if(count!==items.length || !items.some(x=>x.name===sequence))throw Error('Wrong bundle '+number);
    const complete=items.find(x=>x.track);
    stop();
    const live=new Set(),play=ctx.play.bind(ctx);
    ctx.play=(...args)=>{const h=play(...args); if(h)live.add(h);return h;};
    // Work at a known resolution regardless of display scale. Suppress the
    // animation loop during the readbacks, not the engine updates.
    canvas.width=640;canvas.height=360;
    const pixels=new Uint8Array(canvas.width*canvas.height*4);
    function read(){
        gl.readPixels(0,0,canvas.width,canvas.height,gl.RGBA,gl.UNSIGNED_BYTE,pixels);
        let changed=0,left=canvas.width,right=0,top=canvas.height,bottom=0,hash=17;
        for(let i=0;i<pixels.length;i+=4){
            if(Math.abs(pixels[i]-14)+Math.abs(pixels[i+1]-25)+Math.abs(pixels[i+2]-36)<40)continue;
            changed++;
            const x=(i/4)%canvas.width,y=Math.floor((i/4)/canvas.width);
            left=Math.min(left,x);right=Math.max(right,x);
            top=Math.min(top,y);bottom=Math.max(bottom,y);
            hash=Math.imul(hash^i^pixels[i]^(pixels[i+1]<<8)^(pixels[i+2]<<16),31);
        }
        return {changed,hash,margin:Math.min(left,top,canvas.width-right-1,canvas.height-bottom-1)};
    }
    const out=[];
    for(const item of [complete,...items.filter(x=>!x.track)]){
        await viewer.load(item.name);
        live.clear();
        const poster=viewer.fit[item.name][0];
        viewer.render(0);
        let peak=0,margin=999,visible=0,posterPixels=0;
        const hashes=new Set();
        for(let t=0;t<item.frames;t++){
            viewer.render(t);
            for(const h of live)if(!h.exists)live.delete(h);
            peak=Math.max(peak,live.size);
            // A one-tick particle or occluded tip can escape a sample stride.
            const data=read();
            if(data.changed){
                hashes.add(data.hash);
                margin=Math.min(margin,data.margin);
                visible=Math.max(visible,data.changed);
            }
            if(t===poster)posterPixels=data.changed;
        }
        if(!visible || !posterPixels || (item.frames>5 && hashes.size<2))
            throw Error(item.name+' has no visible motion or poster');
        if(item.track){
            viewer.render(0);
            viewer.render(item.poster);
            const first=read();
            viewer.render(item.frames-1);
            viewer.render(item.poster);
            const second=read();
            if(first.hash!==second.hash)throw Error(item.name+' rewind mismatch');
        }
        if(!margin)throw Error(item.name+' touches canvas edge');
        out.push({name:item.name,frames:item.frames,peak,margin,visible,posterPixels});
    }
    return out;
}

(async()=>{
    const browser=await chromium.launch({headless:true,executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
        args:['--use-angle=swiftshader','--enable-unsafe-swiftshader']});
    try{
        const errors=[];
        const page=await browser.newPage({viewport:{width:375,height:750},isMobile:true,hasTouch:true,deviceScaleFactor:1});
        page.setDefaultTimeout(60000);
        page.on('pageerror',e=>errors.push(e.message));
        page.on('console',m=>{if(m.type()==='error'){errors.push(m.text().slice(0,260));console.error(errors.at(-1));}});
        const series=new URL(url);
        series.searchParams.set('set','crest');
        series.hash='w11';
        await page.goto(series.href,{waitUntil:'domcontentloaded'});
        await page.waitForFunction(()=>video.readyState>=2 && !video.paused);
        assert.deepEqual(await page.locator('#list button').evaluateAll(nodes=>
            nodes.map(btn=>Number(btn.dataset.clip.slice(1)))),shots);
        await page.tap('#prev');
        await page.waitForFunction(()=>current.clip==='w76');
        await page.tap('#next');
        await page.waitForFunction(()=>current.clip==='w11' && video.readyState>=2 && !video.paused);
        assert.equal(new URL(page.url()).searchParams.get('set'),'crest');
        const info=await page.evaluate(()=>catalog.weapons.map(w=>[w.id,w.effect,w.sequence,w.sound,w.fps]));
        assert.equal(info.length,84);
        assert.ok(info.every(w=>w[1]));
        assert.deepEqual(info.filter(w=>w[2]).map(w=>w[0]),shots.slice().sort((a,b)=>a-b));
        const report=[];
        for(const id of shots){
            if(process.env.ONLY&&!process.env.ONLY.split(',').includes(String(id)))continue;
            const row=info.find(w=>w[0]===id);
            assert.deepEqual(row.slice(2),['Cast'+id,true,60]);
            await page.evaluate(id=>{location.hash='w'+id;},id);
            await page.waitForFunction(id=>current.clip==='w'+id && video.readyState>=2 && !video.paused && video.currentTime>.03,id);
            assert.equal(await page.locator('#reworks button:visible').count(),5);
            assert.equal(await page.locator('#sound').isVisible(),true);
            await page.evaluate(()=>{video.pause();video.currentTime=0;});
            await page.waitForFunction(()=>!video.seeking);
            await page.tap('#forward');
            await page.waitForFunction(()=>!video.seeking);
            const videoTime=await page.evaluate(()=>[video.currentTime,video.duration]);
            assert.ok(Math.abs(videoTime[0]-1/60)<.002);
            const rate=id===11?'.75':'.25';
            await page.selectOption('#speed',rate);
            const label=await page.locator('#frameCount').textContent();
            await page.tap('#effects');
            const panel=page.frameLocator('#frame iframe');
            await panel.locator('#play:enabled').waitFor();
            assert.equal(await page.locator('video').count(),0);
            assert.equal(await panel.locator('#project').innerText(),'Crest / Cast'+id);
            const f=page.frames().find(x=>x.parentFrame()===page.mainFrame());
            assert.ok(f.url().includes('/players/w'+id+'.html'));
            await f.waitForFunction(key=>window.viewer?.frame>=0 && current?.name===key && !document.getElementById('play').disabled,'Cast'+id);
            const count=await f.evaluate(()=>current.frames);
            assert.equal(await f.evaluate(()=>viewer.frame),1);
            assert.equal(await panel.locator('#time').textContent(),label);
            assert.equal(Number(await panel.locator('#speed').inputValue()),Number(rate));
            assert.deepEqual(await panel.locator('#zoom option').allTextContents(),['完整轨迹','命中特写','游戏视野']);
            assert.ok(Math.abs(videoTime[1]-count/60)<.003);
            const controls=await panel.locator('.controls').boundingBox();
            const view=await panel.locator('canvas').boundingBox();
            assert.ok(controls.y>=view.y+view.height-.6);
            for(const speed of ['1','0.25']){
                await panel.locator('#speed').selectOption(speed);
                await panel.locator('#restart').tap();
                await f.waitForFunction(()=>viewer.frame>6);
                await panel.locator('#play').tap();
            }
            await panel.locator('#zoom').selectOption('-2');
            await panel.locator('#zoom').selectOption('-1');
            await panel.locator('#seek').evaluate((s,t)=>{s.value=t;s.dispatchEvent(new Event('input'));},
                await f.evaluate(()=>viewer.fit[current.name][0]));
            await page.screenshot({path:results+'/close'+id+'.png'});
            const marks=await f.evaluate(()=>({hits:current.hits,cue:current.cue,poster:current.poster}));
            const next=marks.hits.find(t=>t>marks.poster)??marks.hits[0];
            await panel.locator('#nextHit').tap();
            assert.equal(await f.evaluate(()=>viewer.frame),next);
            await panel.locator('#prevHit').tap();
            assert.equal(await f.evaluate(()=>viewer.frame),marks.hits.findLast(t=>t<next)??marks.hits.at(-1));
            assert.equal(await panel.locator('#mainCue').innerText(),id===18?'末次开火':'播放右键');
            await panel.locator('#mainCue').tap();
            await f.waitForFunction(t=>viewer.frame>=t && document.getElementById('play').getAttribute('aria-label')==='暂停',marks.cue);
            await panel.locator('#play').tap();
            await panel.locator('#zoom').selectOption('0');
            await panel.locator('#seek').evaluate((s,t)=>{s.value=t;s.dispatchEvent(new Event('input'));},marks.poster);
            const first=panel.locator('#effects button').nth(1);
            await first.tap();await panel.locator('#play:enabled').waitFor();
            assert.equal(await panel.locator('#nextHit').count(),0);
            await panel.locator('#zoom').selectOption('-4');
            await panel.locator('[data-name=Cast'+id+']').tap();
            await panel.locator('#play:enabled').waitFor();
            assert.equal(await panel.locator('#zoom').inputValue(),'0');
            await page.screenshot({path:results+'/w'+id+'.png'});
            const stats=await f.evaluate(exercise,id);
            report.push(...stats);
            console.log('w'+id,stats.length-1,'parts',stats[0].frames,'ticks',
                stats.filter(x=>x.margin===0).map(x=>x.name));
            fs.writeFileSync(results+'/report.json',JSON.stringify(report,null,2));
            await page.tap('#laboratory .dismiss');
            await page.waitForFunction(()=>video.readyState>=2&&!video.seeking);
            assert.ok(await page.evaluate(()=>video.paused && Math.abs(video.currentTime-1/60)<.002));
            await page.selectOption('#speed','1');
            assert.deepEqual(errors,[]);
        }
        // Explicitly return to the selected hit instead of dismissing.
        // Verify the same MP4 frame, pause and rate in both directions.
        for(const id of [11,76]){
            if(process.env.ONLY&&!process.env.ONLY.split(',').includes(String(id)))continue;
            await page.evaluate(n=>{location.hash='w'+n;},id);
            await page.waitForFunction(n=>current.clip==='w'+n && video.readyState>=2,id);
            await page.evaluate(()=>{video.pause();video.currentTime=0;});
            await page.waitForFunction(()=>!video.seeking);
            await page.tap('#effects');
            const panel=page.frameLocator('#frame iframe');
            await panel.locator('#play:enabled').waitFor();
            await panel.locator('#speed').selectOption('0.5');
            await panel.locator('#nextHit').tap();
            const label=await panel.locator('#time').textContent();
            await panel.locator('#matchFrame').tap();
            await page.waitForFunction(()=>video.isConnected && video.readyState>=2 && !video.seeking);
            assert.ok(await page.evaluate(()=>video.paused && video.playbackRate===.5));
            assert.equal(await page.locator('#frameCount').textContent(),label);
            await page.tap('#effects');
            await panel.locator('#play:enabled').waitFor();
            assert.equal(await panel.locator('#time').textContent(),label);
            assert.equal(await panel.locator('#speed').inputValue(),'0.5');
            await page.tap('#laboratory .dismiss');
            await page.waitForFunction(()=>video.isConnected && video.readyState>=2 && !video.seeking);
            assert.deepEqual(errors,[]);
        }
        if(!process.env.ONLY)assert.equal(report.length,90+15);
        console.log('PASS',report.length,report.reduce((n,x)=>n+x.frames,0),'WebGL ticks');
    }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
