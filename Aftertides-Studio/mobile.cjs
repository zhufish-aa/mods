// Regression for Android browsers that promote an inline <video> above dialogs.
const assert=require('node:assert/strict');
const {chromium}=require('playwright-core');
const fs=require('node:fs');
fs.mkdirSync('build',{recursive:true});
const base=process.env.GALLERY_URL||'http://127.0.0.1:'+(process.env.PORT||3000)+'/';
(async()=>{
    const browser=await chromium.launch({executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
        args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader'],headless:true});
    try{
        const page=await browser.newPage({viewport:{width:390,height:788},deviceScaleFactor:1,isMobile:true,hasTouch:true});
        const errors=[];
        page.on('pageerror',e=>errors.push(e.message));
        page.setDefaultTimeout(30000);
        await page.goto(base+'#w13',{waitUntil:'domcontentloaded'});
        const $=sel=>page.locator(sel);
        await page.waitForFunction(()=>video.currentTime>.1&&!video.paused);
        await page.evaluate(()=>{video.pause();video.currentTime=0.12;});
        await page.waitForFunction(()=>!video.seeking);
        await page.evaluate(()=>new Promise(done=>requestAnimationFrame(()=>requestAnimationFrame(done))));
        await page.screenshot({path:'build/mobile-w13.png'});
        const film=await $('video').boundingBox(), controls=await $('#controls').boundingBox();
        assert.ok(controls.y>=film.y+film.height-.5,'controls overlap video');
        await $('#speed').selectOption('.5');
        const inspector=page.frameLocator('#frame iframe');
        async function open(){
            await $('#effects').tap();
            await inspector.locator('#weapon').waitFor();
            await inspector.locator('#notice').waitFor({state:'hidden',timeout:45000});
            assert.equal(await $('video').count(),0);
            assert.equal(await page.evaluate(()=>video.getAttribute('src')),null);
            assert.equal(await inspector.locator('#weapon').innerText(),'碎岩锤');
            assert.match(await inspector.locator('#project').innerText(),/Mallet/);
            const canvas=await inspector.locator('canvas').boundingBox();
            for(const sel of ['.stageInfo','#colors','.controls']){
                const r=await inspector.locator(sel).boundingBox();
                assert.ok(r.y>=canvas.y+canvas.height-.5,sel+' overlaps canvas');
            }
        }
        await open();
        await page.screenshot({path:'build/mobile-mallet.png'});
        await inspector.locator('[data-name=Shale]').tap();
        await inspector.locator('#notice').waitFor({state:'hidden'});
        await inspector.locator('#play').tap();
        await page.waitForTimeout(400);
        await page.screenshot({path:'build/mobile-shale.png'});
        await $('#laboratory .dismiss').tap();
        await page.waitForFunction(()=>video.isConnected&&video.readyState>=2&&!video.seeking);
        assert.equal(await page.evaluate(()=>video.paused),true);
        assert.ok(Math.abs(await page.evaluate(()=>video.currentTime)-.12)<.034);
        assert.equal(await page.evaluate(()=>video.playbackRate),.5);
        await $('#play').tap();
        await page.waitForFunction(()=>video.currentTime>.18);
        await open();
        await page.setViewportSize({width:360,height:680});
        await page.screenshot({path:'build/mobile-narrow.png'});
        await page.setViewportSize({width:788,height:390});
        await page.screenshot({path:'build/mobile-wide.png'});
        const wide=await inspector.locator('#speed').boundingBox();
        assert.ok(wide.x+wide.width<=788,'speed dropdown clipped in landscape');
        await $('#laboratory .dismiss').tap();
        await page.waitForFunction(()=>video.isConnected&&!video.paused&&video.currentTime>.2);
        assert.equal(await $('video').count(),1);
        assert.deepEqual(errors,[]);
        console.log('PASS: Mallet, Shale, unobstructed controls and paused/playing restoration',base);
    }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
