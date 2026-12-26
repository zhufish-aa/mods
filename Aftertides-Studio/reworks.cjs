// Tap through the twelve sets of five entries, play their complete standalone
// effects at normal and quarter speed, then restore each original video.
const {chromium}=require('playwright-core');
const assert=require('node:assert/strict');
const fs=require('node:fs');
const url=process.env.GALLERY_URL||'http://127.0.0.1:'+(process.env.PORT||3000)+'/';
const swell={w49:'Hammerfall',w74:'Arcbolt',w8:'Honeyspark',w28:'Pilejack',w40:'Medusa'};
const shoal={w7:'Twinfall',w10:'Longspur',w58:'Redline',w64:'Needlewing',w80:'Porpoise'};
const breakwater={w81:'Headsman',w1:'Castoff',w83:'Geyser',w30:'Arbalest',w42:'Longdraw'};
const flare={w73:'Drawtide',w26:'Howitzer',w71:'Helios',w16:'Pounce',w56:'Disrupt'};
const tempest={w33:'Caldera',w48:'Revenant',w32:'Sidewinder',w39:'Maelstrom',w23:'Serac'};
const breakers={w45:'Brimstone',w68:'Stooping',w57:'Reaping',w65:'Daystar',w55:'Starfall'};
const rush={w41:'Unsheathe',w29:'Tomahawk',w47:'Discharge',w78:'Battery',w14:'Whiteout'};
const impact={w69:'Forgefall',w61:'Knockout',w38:'Sabot',w3:'Spring',w63:'Judgment'};
const jet={w66:'Shear',w70:'Sunjet',w62:'Gravity',w46:'Downpour',w25:'Overload'};
const surge={w5:'Flourish',w77:'Moonbreak',w51:'Glacier',w54:'Longshot',w59:'Meteor'};
const entries={...swell,...shoal,...breakwater,...flare,...tempest,...breakers,...rush,...impact,...jet,...surge,w79:'Tidewall',w50:'Sandshot',w43:'Thunder',w75:'Frostfire',w35:'Fireball',w37:'CloudGate',w27:'Escapement',w53:'Cadenza',w67:'MeridianWake',b14:'ReedJet'};
(async()=>{
    fs.mkdirSync('build',{recursive:true});
    const browser=await chromium.launch({executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
        args:['--use-angle=swiftshader','--enable-unsafe-swiftshader']});
    try {
        const page=await browser.newPage({viewport:{width:390,height:800},isMobile:true,hasTouch:true});
        const problems=[];
        page.setDefaultTimeout(45000);
        page.on('pageerror',error=>problems.push(error.message));
        for(const [clip,name] of Object.entries(entries)){
            if(['w49','w7','w81','w73','w33','w45','w41','w69','w66','w5','w79','w37'].includes(clip))await page.goto(url+'#'+clip,{waitUntil:'domcontentloaded'});
            else await page.locator('#reworks [data-key='+clip+']').tap();
            await page.waitForFunction(id=>video.currentSrc.includes('/'+id+'.mp4')&&video.readyState>=2&&video.currentTime>.08,clip);
            assert.equal(await page.locator('#reworks [aria-pressed=true]').getAttribute('data-key'),clip);
            assert.equal(await page.locator('#sound').isVisible(),clip==='w79' || clip in swell || clip in shoal || clip in breakwater || clip in flare || clip in tempest || clip in breakers || clip in rush || clip in impact);
            if(clip==='w79' || clip==='w49' || clip==='w7' || clip==='w81' || clip==='w73' || clip==='w33' || clip==='w45' || clip==='w41' || clip==='w69'){
                if(clip==='w73')assert.ok(await page.locator('video').evaluate(v=>v.muted));
                for(const width of [320,360,390]){
                    await page.setViewportSize({width,height:800});
                    const rect=await page.locator('#controls').boundingBox();
                    const film=await page.locator('video').boundingBox();
                    const full=await page.locator('#full').boundingBox();
                    assert.ok(rect.y>=film.y+film.height-.5&&full.x+full.width<=width);
                }
                if(await page.locator('video').evaluate(v=>v.muted))await page.locator('#sound').tap();
                await page.screenshot({path:clip==='w49'?'build/swell-mobile.png':clip==='w7'?'build/shoal-mobile.png':clip==='w81'?'build/breakwater-mobile.png':clip==='w73'?'build/flare-mobile.png':clip==='w33'?'build/tempest-mobile.png':clip==='w45'?'build/breakers-mobile.png':clip==='w41'?'build/rush-mobile.png':'build/impact-mobile.png'});
            }
            if(clip==='w66')await page.screenshot({path:'build/jet-mobile.png'});
            if(clip==='w5')await page.screenshot({path:'build/surge-mobile.png'});
            if(clip==='w37')await page.screenshot({path:'build/portico-mobile.png'});
            await page.locator('#effects').tap();
            const inspector=page.frameLocator('#frame iframe');
            await inspector.locator('#weapon').waitFor();
            await inspector.locator('#notice').waitFor({state:'hidden'});
            assert.equal(await page.locator('video').count(),0);
            if((clip in jet || clip in swell || clip in shoal || clip in breakwater || clip in flare || clip in tempest || clip in breakers || clip in rush || clip in impact) && !url.startsWith('file:') && !url.includes('Aftertides-Studio.html'))
                assert.ok((await page.locator('#frame iframe').getAttribute('src')).startsWith('players/'+clip+'.html?'));
            assert.equal(await inspector.locator('#project').innerText(),(clip in swell?'Swell':clip in shoal?'Shoal':clip in breakwater?'Breakwater':clip in flare?'Flare':clip in tempest?'Tempest':clip in breakers?'Breakers':clip in rush?'Rush':clip in impact?'Impact':clip in jet?'Jet':clip in surge?'Surge':clip==='b14'||['w37','w27','w53','w67'].includes(clip)?'Overture':'Undertow')+' / '+name);
            await inspector.locator('#loop').tap();
            for(const speed of ['1','0.25']){
                await inspector.locator('#speed').selectOption(speed);
                await inspector.locator('#restart').tap();
                await inspector.locator('#play[aria-label="播放"]').waitFor();
                const range=await inspector.locator('#seek').evaluate(x=>[x.value,x.max]);
                assert.equal(range[0],range[1]);
            }
            if(clip==='w49' || clip==='w7' || clip==='w81' || clip==='w73' || clip==='w33' || clip==='w45' || clip==='w41' || clip==='w69'){
                await inspector.locator('#seek').evaluate((x,v)=>{x.value=v;x.dispatchEvent(new Event('input'));},clip==='w49'?13:clip==='w7'?16:clip==='w45'||clip==='w41'?9:16);
                await page.screenshot({path:clip==='w49'?'build/swell-inspector.png':clip==='w7'?'build/shoal-inspector.png':clip==='w81'?'build/breakwater-inspector.png':clip==='w73'?'build/flare-inspector.png':clip==='w33'?'build/tempest-inspector.png':clip==='w45'?'build/breakers-inspector.png':clip==='w41'?'build/rush-inspector.png':'build/impact-inspector.png'});
            }
            if(clip==='w39'){
                // Export during slow motion. Both the paused canvas and
                // the PNG must recover the original full-size buffer.
                const size=()=>inspector.locator('#stage').evaluate(c=>[c.width,c.height]);
                await inspector.locator('#restart').tap();
                const [width,height]=await size();
                assert.ok(width>=640 && width<1280 && width*9===height*16);
                const download=page.waitForEvent('download');
                await inspector.locator('#export').tap();
                const png=fs.readFileSync(await (await download).path());
                assert.deepEqual([png.readUInt32BE(16),png.readUInt32BE(20)],[1280,720]);
                assert.deepEqual(await size(),[1280,720]);
            }
            if(clip==='w62'){
                await inspector.locator('#seek').evaluate(x=>{x.value=18;x.dispatchEvent(new Event('input'));});
                await page.screenshot({path:'build/jet-inspector.png'});
            }
            if(clip==='w5'){
                await inspector.locator('#seek').evaluate(x=>{x.value=13;x.dispatchEvent(new Event('input'));});
                await page.screenshot({path:'build/surge-inspector.png'});
            }
            const extra={w49:['Drawsteel','Passado','Riftwave','Resolve','Poise','Snapcut','Chronocut','Tinsel'],
                w74:['Railshot','Ionspall'],w8:['Firefly','Cinderpop'],w28:['Scuttle','Clangor'],w40:['Float','Splume'],
                w7:['Starwake','AstralBurst'],w10:['Pinion','Barb'],w58:['Slug','HotChip'],w64:['Hover','Dew'],w80:['Sounding','Brine'],
                w81:['Lunge','Ripcut','Sunblade','Cleave'],w1:['Skate','Wheelride','Scissor','Grind'],
                w83:['Estuary','Foamshock'],w30:['Flechette','Splitwood'],w42:['Prism','Starcrack'],
                w73:['Rift','Moonfall','Verdict','Nick'],w26:['Warhead','Wildfire'],w71:['Prayer','Sunburst'],
                w16:['Crouch','Jadebreak'],w56:['Glide','Ampere'],w33:['Dragcut','Stoke','Sunrise','Brand','Landslide','Scoria'],w48:['Vigil','Riposte'],w32:['Nest','Venom'],
                w39:['Zephyr','Gust'],w23:['Splinterice'],w45:['Clang'],w68:['Soaring','Talon'],w57:['Hooklift','Rend','Bloodwheel','Drain'],
                w65:['Sunfall','Sunsurge','Rayburst'],w55:['Bolide','Folio','Stardrop'],
                w41:['Backcut','Sundering','PyreCut','Bloodsteel'],w29:['Splinter'],w47:['Fulmination','Capacitor','ArcBurn'],
                w78:['Booster','Exhaust','Detonation','Spall'],w14:['Hailshot','Bowstring','Rimebreak'],
                w69:['Fault','Crush'],w61:['Drive','Hook','Smash','Ruin'],
                w38:['Breach','Blast','ExitWound'],w3:['Wellcast','SplashHit'],w63:['Decree','Invoke','Sever'],
                w66:['Squall','Twister','Nock','JetDust'],w70:['Daybreak','Primer','Slag'],
                w62:['Collapse','UmbraDust'],w46:['Scissors','Bloodsilk'],w25:['Jab','Uppercut','Spark'],
                w5:['Jade','Gale','Whirl','JadeChips'],w77:['Rumble','MoonDust'],
                w51:['Shatter','Frostcast','FrostChips'],w54:['Rebound','Breech','Percussion'],
                w59:['Firecast','Carbon'],w79:['SaltSpray']};
            for(const part of extra[clip]||[]){
                await inspector.locator('[data-name='+part+']').tap();
                await inspector.locator('#notice').waitFor({state:'hidden'});
                assert.equal(await inspector.locator('#project').innerText(),(clip in swell?'Swell':clip in shoal?'Shoal':clip in breakwater?'Breakwater':clip in flare?'Flare':clip in tempest?'Tempest':clip in breakers?'Breakers':clip in rush?'Rush':clip in impact?'Impact':clip in jet?'Jet':clip==='w79'?'Undertow':'Surge')+' / '+part);
                await inspector.locator('#restart').tap();
                await inspector.locator('#play[aria-label="播放"]').waitFor();
            }
            if(clip==='w37'){
                await inspector.locator('#seek').evaluate(x=>{x.value=9;x.dispatchEvent(new Event('input'));});
                await page.screenshot({path:'build/portico-inspector.png'});
            }
            await page.locator('#laboratory .dismiss').tap();
            await page.waitForFunction(()=>video.isConnected&&!video.paused&&video.currentTime>.1);
            assert.equal(await page.locator('video').evaluate(v=>v.muted),!(clip==='w79'||clip in swell || clip in shoal || clip in breakwater || clip in flare || clip in tempest || clip in breakers || clip in rush || clip in impact));
            console.log('PASS',clip,name,'1x, 0.25x');
        }
        assert.deepEqual(problems,[]);
    } finally {await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
