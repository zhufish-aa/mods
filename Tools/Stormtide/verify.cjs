// Serve only the named review and its clips on an ephemeral loopback port.
const assert = require('node:assert/strict');
const path = require('node:path');
const fs = require('node:fs');
const http = require('node:http');
const {pathToFileURL} = require('node:url');
function serve(entry) {
  const root=path.dirname(path.resolve(entry));
  return http.createServer((req,res)=>{
    const url=req.url;
    const html=url==='/';
    if(!html && !/^\/media\/\d{2}-\d+-(full|bare|body)\.mp4$/.test(url)){
      res.writeHead(url==='/favicon.ico'?204:404).end();return;
    }
    const file=html?entry:path.join(root,url.slice(1));
    if(!fs.existsSync(file)){res.writeHead(404).end();return;}
    const n=fs.statSync(file).size;
    const range=/^bytes=(\d+)-(\d*)$/.exec(req.headers.range||'');
    const start=range?Number(range[1]):0;
    const end=Math.min(n-1,range && range[2]?Number(range[2]):n-1);
    if(start>end){res.writeHead(416,{'Content-Range':'bytes */'+n}).end();return;}
    if(range)res.setHeader('Content-Range','bytes '+start+'-'+end+'/'+n);
    res.writeHead(range?206:200,{'Content-Length':end-start+1,'Accept-Ranges':'bytes',
      'Content-Type':html?'text/html; charset=utf-8':'video/mp4'});
    if(req.method==='HEAD'){res.end();return;}
    const src=fs.createReadStream(file,{start,end});
    res.once('close',()=>src.destroy());
    src.once('error',e=>res.destroy(e)).pipe(res);
  });
}
const {chromium} = require('playwright-core');

async function ready(page) {
  await page.waitForFunction(()=>v.readyState>=2 && !v.seeking && !v.error && !$('issue').textContent);
}
async function checkLayout(page,width,height,dir){
  await page.setViewportSize({width,height});
  await page.evaluate(()=>document.fonts.ready);
  const data=await page.evaluate(()=>{
    const rect=selector=>document.querySelector(selector).getBoundingClientRect();
    const outside=Array.from(document.querySelectorAll('button,a,select,canvas,input,output')).filter(el=>{
      const r=el.getBoundingClientRect();
      return r.width && (r.x < -1 || r.right > window.innerWidth+.9 || el.offsetWidth+1<el.scrollWidth);
    });
    return {outside:outside.map(el=>el.id||el.textContent),wide:document.body.scrollWidth>innerWidth,
      overlay:rect('.controls').top<rect('canvas').bottom-1,
      missing:Array.from(document.images).filter(i=>!i.complete||!i.naturalWidth).length};
  });
  if(dir)await page.screenshot({path:path.join(dir,'screen-'+width+'.png'),fullPage:true});
  assert.deepEqual(data,{outside:[],wide:false,overlay:false,missing:0},width+' px '+JSON.stringify(data));
}
async function main(){
  const [entry,dir,action]=process.argv.slice(2);
  const browser=await chromium.launch({executablePath:process.env.CHROME||'/usr/bin/chromium',
    args:['--no-sandbox','--disable-gpu','--disable-dev-shm-usage','--disable-background-timer-throttling','--autoplay-policy=no-user-gesture-required']});
  const errors=[],site=action==='--file'?null:serve(entry);
  if(site)await new Promise((ok,no)=>site.once('error',no).listen(0,'127.0.0.1',ok));
  const origin=site?'http://127.0.0.1:'+site.address().port:pathToFileURL(path.resolve(entry)).href;
  const allowed=url=>site?new URL(url).origin===origin:
    url===origin || url.startsWith(new URL('./media/',origin).href);
  try {
    const page=await browser.newPage({viewport:{width:1366,height:820}});
    page.on('pageerror',e=>errors.push(String(e)));
    page.on('requestfailed',r=>{if(r.failure()?.errorText!=='net::ERR_ABORTED')errors.push(r.url());});
    page.on('request',r=>{if(!/^(data|blob):/.test(r.url()) && !allowed(r.url()))errors.push('Unexpected request to '+r.url());});
    await page.route('**/*',r=>allowed(r.request().url())?r.continue():r.abort());
    await page.goto(origin);
    await ready(page);
    await page.waitForFunction(()=>v.paused && Math.abs(pos-take.poster)<=1);
    await page.evaluate(()=>Promise.all(Array.from(document.images).map(i=>i.decode())));
    if(action==='--play'){
      await playback(page);
    }else{
      for(const [w,h] of [[1366,820],[390,844],[320,620],[439,880],[650,860],[980,700],[862,390],[1400,900]])
        await checkLayout(page,w,h,dir);
      console.log('No controls on picture, all portraits decoded, 8 layouts');
      if(action!=='--quick')await controls(page,dir);
    }
    assert.deepEqual(errors,[]);
  }finally{site?.close();await browser.close();}
}
main().catch(e=>{console.error(e);process.exitCode=1;});
async function controls(page,dir) {
  const contents=await page.evaluate(()=>cast.map(x=>[x.id,x.takes.map(t=>[Object.keys(t.urls), t.frames, t.label])]));
  const expected=process.env.STORM_SET
    ? process.env.STORM_SET.split(' ').map(Number)
    : Array.from({length:14},(_,i)=>i+1);
  assert.deepEqual(contents.map(([id])=>id),expected);
  const clips=contents.reduce((sum,[,items])=>sum+items.length,0);
  assert.equal(await page.locator('#edition').textContent(),'60 FPS · '+clips+' 段');
  let changes=0,drills=0,links=0;
  await page.setViewportSize({width:390,height:844});
  await page.click('#sound');await page.click('#loop');
  await page.selectOption('#speed','.25');
  const stepWait=async()=>page.evaluate(async ()=>{
    const done=()=>new Promise(r=>window.requestAnimationFrame(r));
    const initial=pos;
    for(let i=0;i<200;i++){
      await done();
      if(!v.paused && v.readyState>=2 && !v.seeking && pos>initial+1)break;
    }
    return [v.muted,rate,v.playbackRate,v.loop,!v.paused];
  });
  for (const [id,items] of contents) {
    await page.click('.group button[data-id="'+id+'"]');
    await ready(page);
    assert.deepEqual(await stepWait(),[true,.25,.25,false,true]);
    await page.click('#play');
    assert.equal(await page.evaluate(()=>v.paused),true);
    for(let k=0;k<items.length;k++){
      const [layers,len,title]=items[k];
      if(k){
        await page.click('#variants button[value="'+k+'"]');
        await ready(page);
        await page.click('#play');
      }
      const values=await page.evaluate(()=>[boss.id,choice,take.label,take.frames,take.cues.length,take.hits.length]);
      assert.deepEqual(values.slice(0,4),[id,k,title,len]);
      const count=values[4],damaged=values[5];
      assert(count>0);
      const cue=await page.locator('#jumps button').nth(count-1);
      const target=Number(await cue.getAttribute('value'));
      await cue.click();
      await ready(page);
      assert.equal(await page.evaluate(()=>pos),target);
      assert.equal(await cue.getAttribute('aria-current'),'true');
      for (const mode of layers) {
        if(layers.length>1)await page.selectOption('#layer',mode);
        await ready(page);
        const got=await page.evaluate(()=>[
          Math.floor(v.currentTime*60),v.videoWidth===canvas.width && v.videoHeight===canvas.height,
          v.paused,v.currentSrc===$('save').href,$('issue').hidden,layer]);
        assert.deepEqual(got,[target,true,true,true,true,mode]);
        changes++;
      }
      if(layers.length>1)await page.selectOption('#layer','full');
      await ready(page);
      await page.click('#forward');
      await ready(page);
      assert.equal(await page.evaluate(()=>pos),target+1);
      await page.click('#back');
      await ready(page);
      assert.equal(await page.evaluate(()=>pos),target);
      if(damaged>0){
        const first=page.locator('#hits button').first();
        const frame=Number(await first.getAttribute('value'));
        await first.click();
        await ready(page);
        assert.equal(await page.evaluate(()=>pos),frame);
        links++;
      }
      if(k===0 && [1,5,8,11,14].includes(id))await checkLayout(page,390,844,null);
      if(id===11 && k===0)await page.screenshot({path:path.join(dir,'well.png'),fullPage:true});
      drills++;
    }
    console.log('Actor',id,'takes',items.length,'ready');
  }
  await page.setViewportSize({width:1366,height:820});
  await page.click('#loop');await page.click('#sound');
  await page.selectOption('#speed','1');
  const [last,variants]=contents.at(-1);
  await page.click('.group button[data-id="'+last+'"]');
  await ready(page);
  assert.deepEqual(await stepWait(),[false,1,1,true,true]);
  await page.click('#play');
  await page.focus('#scene');
  await page.evaluate(()=>jumpTo(0));
  await ready(page);
  await page.keyboard.press('ArrowLeft');
  await ready(page);
  assert.equal(await page.evaluate(()=>pos),0);
  await page.evaluate(()=>jumpTo(take.frames+1));
  await ready(page);
  await page.keyboard.press('ArrowRight');
  await ready(page);
  assert.equal(await page.evaluate(()=>pos===take.frames-1),true);
  // The complete conductor take has returned to the opening cannon.
  if(last===14 && variants[0][2]==='大师末段')
    assert.equal(await page.locator('#jumps button').first().getAttribute('aria-current'),'true');
  if(await page.isVisible('#expand')){
    await page.click('#expand');
    await page.waitForFunction(()=>document.fullscreenElement===$('screen'));
    await page.waitForFunction(()=>document.querySelector('.controls').getBoundingClientRect().top+1>=$('scene').getBoundingClientRect().bottom);
    await page.click('#expand');
    await page.waitForFunction(()=>!document.fullscreenElement);
  }
  console.log(drills,'takes,',changes,'sources,',links,'injury jumps, frame stepping, audio, speed, loop and full screen OK');
}

// Continuous wall clock playback. Decoded frames and canvas presentation
// callbacks are independent, especially on a software-only cloud worker.
async function playback(page) {
  const sets=await page.evaluate(()=>cast.map(b=>[b.id,b.takes.length]));
  await page.click('#loop');
  const display=Number(process.env.STORM_WIDTH||980);
  await page.setViewportSize({width:display,height:800});
  const rates=String(process.env.STORM_RATES||'1 .25').split(' ');
  for(const speed of rates) {
    await page.selectOption('#speed',speed);
    let missing=0, dropped=0, total=0, observed=0;
    for(const [id,n] of sets)for(let k=0;k<n;k++) {
      if(process.env.STORM_RANGE && !process.env.STORM_RANGE.split(' ').map(Number).includes(id))continue;
      const run=await page.evaluate(async ([id,k])=>{
        if(k===0)select(cast.find(b=>b.id===id),true);
        else switchTake(k,true);
        const start=performance.now();
        let count=0,last=-1;
        const handle=(now,meta)=>{
          if(!done){last=meta.mediaTime;count++;v.requestVideoFrameCallback(handle);}
        };
        let done=false;
        v.requestVideoFrameCallback(handle);
        await new Promise((ok,fail)=>{
          const timer=setTimeout(()=>fail(new Error('timeout '+id+'/'+k)),take.frames*1000/60/rate*3+11000);
          v.addEventListener('ended',()=>{clearTimeout(timer);done=true;ok();},{once:true});
        });
        const quality=v.getVideoPlaybackQuality();
        return {n:take.frames,decoded:quality.totalVideoFrames,drop:quality.droppedVideoFrames,
          expected:take.frames/60/rate,seconds:(performance.now()-start)/1000,
          shown:count,last,frame:pos,error:$('issue').textContent};
      },[id,k]);
      console.log(speed,id,k,JSON.stringify(run));
      assert.equal(run.frame,run.n-1);
      assert.equal(run.error,'');
      assert(Math.abs(run.expected-run.seconds)<Math.max(3,run.expected*.11));
      assert(run.last>run.n/60-.75);
      total+=run.n;observed+=run.shown;
      missing+=Math.abs(run.n-run.decoded);dropped+=run.drop;
    }
    console.log('speed',speed,'frames',total,'decode delta',missing,'decoder drops',dropped,'callbacks',observed);
    assert(total>0);
    assert.equal(missing,0);
    assert.equal(dropped,0);
  }
}
