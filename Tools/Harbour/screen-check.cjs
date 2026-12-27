// Browser regression for both the single file player and the layered review.
// Usage: node Tools/Harbour/screen-check.cjs /path/to/Harbour.html /tmp/screens
const assert=require('node:assert/strict');
const fs=require('node:fs');
const path=require('node:path');

const {chromium}=require('playwright-core');

// Run the actual player from first frame to last without seeking or advancing
// virtual time. Track decoder and display timing separately. The compositor
// may combine callbacks on a loaded machine even with no decoded frames lost.
async function playback(page){
  const ids=await page.evaluate(()=>Object.keys(takes).map(Number).sort((a,b)=>a-b));
  assert.equal(ids.length,33);
  await page.click('#loop');
  for(const multiplier of [1,.25]){
    await page.selectOption('#speed',String(multiplier).replace(/^0\./,'.'));
    let sum=0,lost=0,painted=0;
    for(const id of ids){
      const info=await page.evaluate(async id=>{
        const n=takes[id].frames;
        const view=()=>new Promise((resolve,reject)=>{
          const timeout=setTimeout(()=>reject(Error('Stalled on w'+id)),5000+1000*n/(rate*60));
          let prev=-1,seen=0,largest=0,start;
          const step=(_,m)=>{
            if(start && !video.seeking){
              const frame=Math.round(m.mediaTime*60);
              largest=Math.max(largest,frame-prev-1);prev=frame;seen++;
            }
            callback=video.requestVideoFrameCallback(step);
          };
          let callback=video.requestVideoFrameCallback(step);
          video.addEventListener('playing',()=>{start=performance.now();},{once:true});
          video.addEventListener('ended',()=>{
            clearTimeout(timeout);
            video.cancelVideoFrameCallback(callback);
            const q=video.getVideoPlaybackQuality();
            resolve({id:key,n,rate,seen,pos,largest,muted:video.muted,duration:video.duration,
              elapsed:(performance.now()-start)/1000,expected:n/(60*rate),lost:q.droppedVideoFrames,total:q.totalVideoFrames,
              error:$('issue').textContent,decodedAudio:video.webkitAudioDecodedByteCount});
          },{once:true});
        });
        const done=view();
        if(id>3 && id<=9){
          select((id-1)%3+1,false);
          change(id,true);
        }else select(id,true);
        return await done;
      },id);
      console.log(JSON.stringify(info));
      assert.equal(info.id,id);
      assert.equal(info.error,'');
      assert.equal(info.rate,multiplier);
      assert.equal(info.muted,false);
      assert.ok(info.decodedAudio>0);
      assert.equal(info.pos,info.n-1);
      assert.ok(Math.abs(info.duration-info.n/60)<.04);
      assert.ok(Math.abs(info.elapsed-info.expected)<.6);
      assert.ok(info.seen>=info.n*(multiplier===1?.65:.95));
      sum+=info.n;lost+=info.lost;painted+=info.seen;
    }
    console.log({multiplier,sum,lost,painted});
  }
}

async function run(file,out){
  const site=require('node:http').createServer((req,res)=>{
    const clip=/^\/video\/(full|bare|body|quiet)\/w\d+\.mp4$/.test(req.url);
    if(req.method!=='GET'||(!clip && req.url!=='/'))return res.writeHead(204).end();
    const src=clip?path.join(path.dirname(file),req.url.slice(1)):file;
    if(!fs.existsSync(src))return res.writeHead(404).end();
    const size=fs.statSync(src).size;
    const range=/^bytes=(\d+)-(\d*)$/.exec(req.headers.range||'');
    const start=range?Number(range[1]):0,end=range?.[2]?Math.min(size-1,Number(range[2])):size-1;
    if(start>end)return res.writeHead(416,{'Content-Range':'bytes */'+size}).end();
    const headers={'Content-Length':end-start+1, 'Accept-Ranges':'bytes',
      'Content-Type':clip?'video/mp4':'text/html; charset=utf-8'};
    if(range)headers['Content-Range']='bytes '+start+'-'+end+'/'+size;
    res.writeHead(range?206:200,headers);
    const stream=fs.createReadStream(src,{start,end});
    res.on('close',()=>stream.destroy());
    stream.on('error',e=>res.destroy(e)).pipe(res);
  });
  const browser=await chromium.launch({executablePath:process.env.CHROME||'/usr/bin/chromium',
    args:['--no-sandbox','--disable-gpu','--disable-dev-shm-usage','--disable-background-timer-throttling','--autoplay-policy=no-user-gesture-required']});
  try{
    const page=await browser.newPage({viewport:{width:1320,height:900},locale:'zh-CN'});
    const errors=[];
    const shot=async name=>{
      if(out)await page.screenshot({path:path.join(out,name+'.png')});
    };
    page.on('pageerror',e=>errors.push(e.message));
    page.on('console',msg=>{if(msg.type()==='error')errors.push(msg.text());});
    // Exercise the one-file player through the browser's streaming
    // parser. A CDP route.fulfill copy can exceed 120 MiB in base64.
    await new Promise((done,fail)=>site.once('error',fail).listen(0,'127.0.0.1',done));
    const origin='http://127.0.0.1:'+site.address().port;
    await page.route('**/*',r=>new URL(r.request().url()).origin===origin?r.continue():r.abort());
    await page.goto(origin);
    const ready=async ()=>page.waitForFunction(()=>video.readyState>=2&&!video.seeking&&!$('issue').textContent);
    const model=()=>page.evaluate(()=>({scene,key,pos,paused:video.paused,t:video.currentTime,pass,playbackRate:video.playbackRate,n:takes[key].frames,enabled:debug,loop:video.loop,muted:video.muted}));
    const snapshot=async()=>page.evaluate(()=>c.toDataURL('image/png'));
    await ready();
    assert.equal((await model()).key,27);
    assert.equal((await model()).paused,true);
    if(out==='--play'){await playback(page);assert.deepEqual(errors,[]);return;}
    await shot('desktop');
    async function layout(){
      const faults=await page.evaluate(()=>{
        const a=$('view').getBoundingClientRect();
        const b=$('expand').getBoundingClientRect();
        const p=$('player').getBoundingClientRect();
        const controls=Array.from(document.querySelectorAll('.tools button,.tools select,#time'))
          .map(e=>e.getBoundingClientRect()).filter(e=>e.width>0);
        const colliding=controls.some((x,i)=>controls.slice(i+1).some(y=>
          Math.min(x.right,y.right)-Math.max(x.left,y.left)>1&&
          Math.min(x.bottom,y.bottom)-Math.max(x.top,y.top)>1));
        return [
          ['collision',colliding||controls.some(x=>x.right>p.right+1||x.left<p.left-1)],
          ['document',document.documentElement.scrollWidth>innerWidth],
          ['controls',b.right>p.right||b.top<a.bottom||$('seek').getBoundingClientRect().top<a.bottom],
          ['text',Array.from(document.querySelectorAll('.group button,#cues button')).some(x=>x.scrollWidth>x.clientWidth+1)],
          ['film',!$('issue').hidden||!video.videoWidth]
        ].filter(([,v])=>v).map(([k])=>k);
      });
      assert.deepEqual(faults,[],JSON.stringify(await model()));
    }
    await layout();
    const offset=(await model()).pos;
    assert.equal(offset,await page.evaluate(()=>takes[key].cues.find(([text])=>text==='下劈')[1]+10));
    await page.click('#toggle');await page.waitForFunction(()=>pos>0&&pos<55&&!video.paused);
    await page.click('#toggle');await ready();
    await page.locator('#seek').fill(String(offset));await ready();
    const image=await snapshot();
    assert.ok(image.length>32000);
    await page.click('#boxes');
    assert.ok((await model()).enabled);
    assert.ok(await page.isVisible('#legend'));
    assert.notEqual(image,await snapshot());
    await shot('markers');
    await page.click('#boxes');
    assert.equal(image===await snapshot(),true);
    await page.click('#next');await ready();
    assert.equal((await model()).pos,offset+1);
    await page.keyboard.press('ArrowLeft');await ready();
    assert.equal((await model()).pos,offset);
    await page.click('#prev');await ready();
    assert.equal((await model()).pos,offset-1);
    await page.click('#cues button:last-child');await ready();
    assert.equal((await model()).pos,await page.evaluate(()=>takes[key].cues.at(-1)[1]));
    await page.locator('#seek').fill('37');await ready();
    assert.equal((await model()).pos,37);
    await page.selectOption('#speed','.25');
    await page.click('#toggle');
    await page.waitForFunction(()=>pos>=43&&!video.paused);
    await page.click('#toggle');await ready();
    assert.equal((await model()).playbackRate,.25);
    assert.ok((await model()).pos>37);
    await page.click('#mute');
    assert.equal((await model()).muted,true);
    await page.click('#loop');
    assert.equal((await model()).loop,false);
    if(await page.isVisible('#expand')){
      await page.click('#expand');await page.waitForFunction(()=>document.fullscreenElement);
      await layout();await shot('fullscreen');await page.click('#expand');
      await page.waitForFunction(()=>!document.fullscreenElement);
    }
    const alternate=await page.isVisible('#pass');
    if(alternate){
      await page.locator('#seek').fill('113');await ready();
      for(const s of ['body','bare','full']){
        await page.selectOption('#pass',s);await ready();
        assert.equal((await model()).pass,s);assert.equal((await model()).pos,113);
        await shot('layer-'+s);
      }
    }
    for(const [width,height] of [[930,700],[768,780],[390,844],[375,812],[360,720],[320,646],[823,390]]){
      await page.setViewportSize({width,height});await layout();
      if(width===390||width===320)await shot('mobile-'+width);
    }
    await page.setViewportSize({width:375,height:760});
    const ids=await page.evaluate(()=>Array.from(buttons.keys()));
    const visited=new Set();
    for(const i of ids){
      const name=await page.evaluate(id=>buttons.get(id).getAttribute('aria-label'),i);
      await page.getByRole('button',{name,exact:true}).click();await ready();
      assert.equal((await model()).key,i);
      await page.waitForFunction(()=>pos>=1&&!video.paused);
      await page.click('#toggle');await ready();
      await layout();visited.add(i);
      if(i<=3){
        if(alternate&&await page.locator('#pass option[value=quiet]').count()){
          await page.locator('#seek').fill('18');await ready();
          for(const pass of ['quiet','full']){
            await page.selectOption('#pass',pass);await ready();
            assert.equal((await model()).pass,pass);
            assert.equal((await model()).pos,18);
            await layout();
          }
        }
        for(const id of [i+3,i+6,i]){
          await page.click('#variant button[value="'+id+'"]');await ready();
          await page.click('#cues button:first-child');await ready();
          await page.click('#next');await ready();
          assert.equal((await model()).key,id);
          await layout();visited.add(id);
          if(id===5)await shot('left');
        }
      }
      const contacts=await page.evaluate(()=>takes[key].hits);
      await page.click('#boxes');
      assert.equal(await page.isVisible('#hits'),contacts.length>0);
      assert.equal(await page.locator('#hits button').count(),contacts.length);
      for (const [frame,kind,damage] of contacts){
        const entry=page.locator('#hits button[value="'+frame+'"]');
        assert.ok((await entry.textContent()).endsWith('−'+damage));
        assert.ok((await entry.getAttribute('title')).startsWith(kind===2?'接触':'敌弹'));
        await entry.click();await ready();
        assert.equal((await model()).pos,frame);
        assert.equal((await entry.getAttribute('aria-current')),'true');
        await layout();
        if(i===14&&kind===2)await shot('strike');
      }
      const dealt=await page.evaluate(()=>takes[key].dealt);
      assert.equal(await page.isVisible('#return'),dealt.length>0);
      assert.equal(await page.locator('#return button').count(),dealt.length);
      for (const [frame,damage,hp] of dealt){
        const entry=page.locator('#return button[value="'+frame+'"]');
        assert.ok((await entry.textContent()).endsWith('−'+damage));
        assert.ok((await entry.getAttribute('title')).endsWith(' '+hp));
        await entry.click();await ready();
        assert.equal((await model()).pos,frame);
        assert.equal((await entry.getAttribute('aria-current')),'true');
        await layout();
      }
      await page.click('#boxes');
      assert.ok(!await page.isVisible('#hits')&&!await page.isVisible('#return'));
      const count=await page.locator('#cues button').count();
      for(let j=0;j<count;j++){
        await page.locator('#cues button').nth(j).click();await ready();
        assert.equal((await model()).pos,await page.evaluate(j=>takes[key].cues[j][1],j));
      }
      await page.locator('#seek').fill(String((await model()).n-1));await ready();
      assert.equal((await model()).pos,(await model()).n-1);
    }
    assert.equal(visited.size,33);assert.deepEqual(errors,[]);
    console.log(file,'33 clips across 7 viewport sizes, playback, seeking, hitboxes and sound controls passed.',alternate?'A/B passed.':'');
  }finally{site.close();await browser.close();}
}
run(...process.argv.slice(2)).catch(e=>{console.error(e);process.exitCode=1;});
