// Run against the actual Pages layout, including media byte ranges and dynamic bundles.
const {chromium}=require('playwright-core');
const assert=require('node:assert/strict');
const album=require('./stormtide.json');
const base=process.env.GALLERY_URL||'http://127.0.0.1:'+(process.env.PORT||3000)+'/';
(async()=>{
  const browser=await chromium.launch({executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
    args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
  try{
    const page=await browser.newPage({viewport:{width:390,height:844},isMobile:true,hasTouch:true});
    page.setDefaultTimeout(30000);
    const errors=[], packs=[];
    page.on('pageerror',e=>errors.push(e.message));
    page.on('response',r=>{
      if(r.status()>=400)errors.push(r.status()+' '+r.url());
      if(/\/packs\/Stormtide/.test(r.url()))packs.push(new URL(r.url()).pathname.split('/').pop());
    });
    const $=s=>page.locator(s);
    const ready=clip=>page.waitForFunction(id=>location.hash==='#'+id &&
      video.currentSrc.includes('/media/'+id+'.mp4?v=') && video.readyState>=2 && !video.seeking,clip);
    await page.goto(base,{waitUntil:'domcontentloaded'});
    await ready('b14');
    assert.equal(await $('#list button').count(),21);
    await $('#openShelf').tap();
    await page.getByRole('button',{name:'重制',exact:true}).tap();
    assert.equal(await $('#list button').count(),14);
    await $('#closeShelf').tap();
    await $('#sound').tap();
    await $('#speed').selectOption('.25');
    assert.deepEqual(packs,[]);
    let count=0, projects=0;
    for(const [id,row] of Object.entries(album).reverse()){
      if(id!=='b14')await page.goto(base+'#'+id,{waitUntil:'domcontentloaded'});
      await ready(id);
      const name=await $('#name').innerText();
      if(Number(id.slice(1))>=11){
        assert.equal(await $('#takes [aria-pressed=true]').innerText(),'阶段实战');
        assert.deepEqual([...new Set(row.takes[0].cues.map(c=>c[2]))],[1,2]);
        assert.equal(await $('#attacks [role=group]').count(),2);
        for(const phase of [1,2]){
          const cues=row.takes[0].cues.filter(c=>c[2]===phase);
          assert.ok(cues.length>=3);
          const group=$('#attacks [role=group]').nth(phase-1);
          assert.equal(await group.locator('button').count(),cues.length);
          assert.ok(await group.evaluate(g=>g.scrollWidth<=g.clientWidth+1));
          // The same move can occur on both sides of the second threshold.
          // Select by group and verify the exact cue, including repeated names.
          for(const [index,[move,tick]] of cues.entries()){
            const b=group.locator('button').nth(index);
            assert.ok((await b.innerText()).startsWith(move));
            await b.tap();
            await page.waitForFunction(t=>!video.seeking && !video.paused &&
              video.currentTime>=t/60,tick);
            await page.evaluate(()=>video.pause());
            await page.waitForFunction(el=>el.getAttribute('aria-current')==='true',await b.elementHandle());
            assert.equal(await $('#attacks [aria-current=true]').count(),1);
          }
        }
        assert.equal(row.takes.at(-1).label,'大师末段');
        assert.equal(await $('#takes button').evaluateAll(bs=>bs.every(b=>b.scrollWidth<=b.clientWidth)),true);
      }
      for(const [i,t] of row.takes.entries()){
        if(i)await $('#takes button').nth(i).tap();
        await ready(t.clip);
        assert.deepEqual(await $('video').evaluate(v=>[v.videoWidth,v.videoHeight,v.muted,v.playbackRate]),[...t.size,false,.25]);
        assert.equal(await $('#attacks button').count(),t.cues.length);
        const [move,tick]=t.cues.at(-1);
        await $('#attacks button').last().tap();
        await page.waitForFunction(t=>!video.seeking && video.currentTime>=t/60 && !video.paused,tick);
        await page.evaluate(()=>video.pause());
        assert.ok((await $('#attacks [aria-current=true]').innerText()).startsWith(move));
        assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);
        assert.ok((await $('#save').getAttribute('download')).includes(t.label));
        count++;
      }
      const before=await $('video').evaluate(v=>v.currentTime);
      await $('#forward').tap();
      await page.waitForFunction(()=>!video.seeking);
      const after=await $('video').evaluate(v=>v.currentTime);
      assert.equal(Math.floor(after*60+.001),Math.floor(before*60+.001)+1);
      await $('#effects').tap();
      assert.equal(await $('video').count(),0);
      const frame=page.frameLocator('#frame iframe');
      await frame.locator('#weapon').waitFor();
      await frame.locator('#notice').waitFor({state:'hidden'});
      assert.equal(await frame.locator('#weapon').innerText(),name);
      assert.equal(await frame.locator('#project').innerText(),'Stormtide / '+row.effect);
      assert.equal(packs.at(-1),'Stormtide'+id.slice(1)+'.js');
      // All individual projects should load from the already selected pack.
      const buttons=frame.locator('#effects button');
      const names=await buttons.evaluateAll(bs=>bs.map(b=>b.dataset.name));
      for(const key of names){
        if(key!==row.effect){
          await frame.locator('#effects button[data-name="'+key+'"]').tap();
          await frame.locator('#notice').waitFor({state:'hidden'});
          assert.equal(await frame.locator('#project').innerText(),'Stormtide / '+key);
        }
        projects++;
      }
      await $('#laboratory .dismiss').tap();
      await ready(row.takes.at(-1).clip);
      assert.ok(await $('video').evaluate((v,t)=>v.paused&&Math.abs(v.currentTime-t)<.017,after));
      console.log('PASS',id,name,row.takes.length,names.length);
    }
    assert.equal(packs.length,14);
    assert.equal(projects,137);
    assert.equal(count,31);
    await page.goto(base+'#b14-2',{waitUntil:'domcontentloaded'});
    await ready('b14-2');
    assert.equal(await $('#takes [aria-pressed=true]').innerText(),'末段截炮');
    for(const id of ['b15','b21','w3','w60']){
      await page.goto(base+'#'+id,{waitUntil:'domcontentloaded'});
      await ready(id);
      assert.equal(await $('#battle').isVisible(),false);
    }
    await page.goto(base+'?set=crest',{waitUntil:'domcontentloaded'});
    await ready('w11');
    assert.equal(await $('#list button').count(),15);
    assert.deepEqual(errors,[]);
    console.log('PASS',count,'clips,',projects,'projects, deep links and mobile playback');
  }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
