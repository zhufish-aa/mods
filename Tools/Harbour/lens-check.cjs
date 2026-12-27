// Render every exported project with the production HTML loader. Check
// poster frames and the full lifetime, including the outermost particles.
const path=require('node:path');
const fs=require('node:fs');
const assert=require('node:assert/strict');
const {chromium}=require('playwright-core');

async function run(file,out){
  const url='http://127.0.0.1:17224/';
  fs.mkdirSync(out,{recursive:true});
  const browser=await chromium.launch({executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
    args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
  const errors=[];
  try{
    const page=await browser.newPage({viewport:{width:1260,height:760}});
    await page.route('**/*',route=>route.request().url().startsWith(url+'?')?
      route.fulfill({path:file,contentType:'text/html; charset=utf-8'}):route.fulfill({status:204}));
    page.on('pageerror',e=>errors.push(String(e)));
    page.on('console',m=>{if(m.type()==='error')errors.push(m.text());});
    await page.goto(url+'?render');
    const names=await page.evaluate(async()=>{
      await viewer.ready;
      viewer.settings.background='#000000';
      viewer.canvas.width=384;viewer.canvas.height=216;
      return viewer.catalog.map(e=>e.name);
    });
    assert.ok(names.length&&new Set(names).size===names.length);
    const results=[];
    for(const name of names){
      const {png,...summary}=await page.evaluate(async name=>{
        await viewer.load(name);
        const canvas=viewer.canvas;
        const gl=canvas.getContext('webgl2');
        const w=canvas.width,h=canvas.height;
        const buf=new Uint8Array(w*h*4);
        const frames=viewer.catalog.find(e=>e.name===name).frames;
        const f=viewer.fit[name][0];
        let pos=0,blank=0,peak=0,clipped=0,edge=0,poster=0,png='';
        for(let i=0;i<frames;i++) {
          viewer.render(i);
          gl.readPixels(0,0,w,h,gl.RGBA,gl.UNSIGNED_BYTE,buf);
          let count=0,outside=0;
          for(let k=0;k<buf.length;k+=4) {
            if(buf[k]+buf[k+1]+buf[k+2]<73)continue;
            count++;
            const x=k/4%w,y=Math.floor(k/(4*w));
            if(x<2||x>=w-2||y<2||y>=h-2)outside++;
          }
          if(count>peak){peak=count;pos=i;}
          if(count<2)blank++;
          if(outside>clipped){clipped=outside;edge=i;}
          if(i===f){poster=count;png=canvas.toDataURL('image/png').split(',')[1];}
          if(gl.getError())throw new Error('WebGL error '+name);
        }
        return {name,frames,posterFrame:f,poster,peak,pos,clipped,edge,blank,png};
      },name);
      fs.writeFileSync(path.join(out,name+'.png'),Buffer.from(png,'base64'));
      results.push(summary);
      console.log(JSON.stringify(summary));
    }
    fs.writeFileSync(path.join(out,'lenses.json'),JSON.stringify(results,null,2));
    await page.goto(url+'?solo#Broadside');
    await page.waitForFunction(()=>document.getElementById('notice').hidden);
    await page.screenshot({path:path.join(out,'desktop.png')});
    for(const width of [960,740,320,375,390]){
      await page.setViewportSize({width,height:844});
      await page.waitForFunction(()=>{
        const active=document.querySelector('#weapons [aria-pressed=true]');
        if(!active)return false;
        const item=active.getBoundingClientRect(),box=active.parentElement.getBoundingClientRect();
        return item.left>=box.left-1&&item.right<=box.right+1;
      },undefined,{timeout:3200});
      assert.ok(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),'overflow '+width);
    }
    await page.waitForFunction(()=>!document.getElementById('play').disabled);
    await page.click('#play');
    await page.waitForFunction(()=>viewer.frame>=6);
    await page.click('#play');
    await page.click('#prev');
    assert.equal(await page.evaluate(()=>parseInt(document.querySelector('#time b').textContent)),await page.evaluate(()=>viewer.frame+1));
    await page.screenshot({path:path.join(out,'phone.png')});
    assert.deepEqual(errors,[]);
    for(const r of results){
      assert(r.poster>=24&&r.peak>60&&r.blank<r.frames-2,'Unreadable '+r.name);
      assert(r.clipped<3,'Check '+r.name+' frame '+r.edge+' edge '+r.clipped);
    }
  }finally{await browser.close();}
}
run(...process.argv.slice(2)).catch(e=>{console.error(e);process.exitCode=1;});
