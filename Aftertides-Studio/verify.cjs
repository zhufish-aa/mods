const {chromium}=require('playwright-core');
const assert=require('node:assert/strict');
const fs=require('node:fs');
(async()=>{
 const browser=await chromium.launch({executablePath:'/usr/bin/chromium',args:['--disable-background-timer-throttling','--disable-renderer-backgrounding','--disable-backgrounding-occluded-windows'],headless:true});
 try{
 fs.mkdirSync('build/stills',{recursive:true});
 const album=require('./stormtide.json');
 const clips=Array.from({length:105},(_,i)=>i<84?'w'+(i+1):'b'+(i-83))
    .flatMap(id=>album[id]?.takes.map(t=>t.clip)||[id]);
 const total=clips.length;
 const report=[];
 const jobs=Array.from({length:5},async()=>{
   const page=await browser.newPage({viewport:{width:1160,height:830}});
   await page.goto('http://127.0.0.1:'+(process.env.PORT||3000)+'/#w11');
   page.setDefaultTimeout(15000);
   await page.locator('#loop').click();
   while(clips.length){
      const clip=clips.shift();
      const stats=await page.evaluate(id=>new Promise((resolve,reject)=>{
        const v=document.querySelector('video');
        const c=document.createElement('canvas');c.width=256;c.height=144;
        const ctx=c.getContext('2d',{willReadFrequently:true});
        let first, peak=0, changed=0, frames=0, photo;
        function check(){
          ctx.drawImage(v,0,0,c.width,c.height);
          const data=ctx.getImageData(0,0,c.width,c.height).data;
          if(!first)first=data;
          let diff=0,n=0;
          for(let i=0;i<data.length;i+=4){
            diff+=Math.abs(data[i]-first[i])+Math.abs(data[i+1]-first[i+1])+Math.abs(data[i+2]-first[i+2]);
            if(data[i]+data[i+1]+data[i+2]>420)n++;
          }
          if(n>peak){peak=n;photo=c.toDataURL('image/jpeg',.91);}
          changed=Math.max(diff,changed);
          frames++;
          if(!v.ended)v.requestVideoFrameCallback(check);
        }
        v.addEventListener('loadeddata',()=>v.requestVideoFrameCallback(check),{once:true});
        v.onended=()=>resolve({id,w:v.videoWidth,h:v.videoHeight,time:v.duration,frames,peak,changed,photo});
        v.onerror=()=>reject(Error('decode '+id+' '+v.error?.message));
        setTimeout(()=>reject(Error('timeout '+id)),45000);
        show(entries.get(id.split('-')[0]),false,id);
      }),clip);
      const take=album[clip.split('-')[0]]?.takes.find(t=>t.clip===clip);
      const [width,height]=take?.size||[800,450];
      if(take)assert.ok(Math.abs(stats.time-take.frames/60)<.035,clip);
      assert.ok(stats.frames>10&&stats.w===width&&stats.h===height&&stats.changed>10000&&stats.photo,JSON.stringify({...stats,photo:!!stats.photo}));
      const {photo,...row}=stats;
      fs.writeFileSync('build/stills/'+clip+'.jpg',Buffer.from(photo.split(',')[1],'base64'));
      report.push(row);
      console.log(clip,row.frames,row.peak,row.changed);
   }
 });
 await Promise.all(jobs);
 assert.equal(report.length,total);
 fs.writeFileSync('build/verified.json',JSON.stringify(report,null,2));
 console.log('PASS',report.length,report.reduce((a,b)=>a+b.time,0));
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
