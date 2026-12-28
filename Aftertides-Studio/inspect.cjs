const {chromium}=require('playwright-core');
const assert=require('node:assert/strict');
(async()=>{
 require('node:fs').mkdirSync('build',{recursive:true});
 const browser=await chromium.launch({executablePath:'/usr/bin/chromium',args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader'],headless:true});
 try{
 const page=await browser.newPage({viewport:{width:1440,height:930}});
 const errors=[];
 page.on('pageerror',e=>{console.error(e);errors.push(e.message)});
 page.on('console',m=>{if(m.type()==='error')console.error(m.text().slice(0,180))});
 page.setDefaultTimeout(12000);
 const offline=process.argv.includes('--offline');
 const base='http://127.0.0.1:'+(process.env.PORT||3000)+'/'+(offline?'Aftertides-Studio.html':'');
 await page.goto(base+'#w11',{waitUntil:'domcontentloaded',timeout:offline?120000:12000});
 const $=s=>page.locator(s);
 async function ready(id){
   await page.waitForFunction(id=>location.hash==='#'+id&&document.querySelector('video').readyState>=2&&document.querySelector('video').currentTime>.03,id);
   assert.equal(await $('#error').isVisible(),false);
 }
 async function shot(key){await page.screenshot({path:'build/'+key+'.png'});}
 await ready('w11');
 assert.deepEqual(await page.locator('#reworks button:visible').evaluateAll(bs=>bs.map(b=>b.dataset.key)),
    ['w11','w2','w18','w82','w84']);
 assert.equal(await $('#list button').count(),84);
 for (const [id,name] of [[11,'削风燕'],[2,'打水漂的月亮'],[18,'沸石荚'],[82,'穿梭'],[84,'应鲸弦'],[49,'迟到的秒针'],[74,'昼夜双生'],[8,'芦苇夜班'],[28,'会认路的鱼'],[40,'背着家的鲸'],[7,'苇书'],[10,'风筝线'],[58,'猩红回廊'],[64,'夜莲籽'],[80,'大海的心跳'],[81,'断缆'],[1,'磬壳'],[83,'双汐书'],[30,'乘风种荚'],[42,'深井重光'],[73,'日蚀的另一端'],[26,'星轨轮'],[71,'白塔挽歌'],[16,'碎瓷小戏台'],[56,'风箱鳗'],[33,'蚀日双弧'],[48,'无火龛'],[32,'寄生兰'],[39,'云海号角'],[23,'霜弦'],[45,'晚祷织机'],[68,'经线燕鸥'],[57,'珊瑚华尔兹'],[65,'寻北针'],[55,'鲸骨管风琴']]) {
   await $('#query').fill(name);
   assert.equal(await $('#list button').count(),1);
   assert.equal(await $('#list button').getAttribute('data-clip'),'w'+id);
 }
 await $('#query').fill('');
 await shot('desktop');
 await $('#play').click();
 const t=await $('video').evaluate(v=>v.currentTime);
 await $('#forward').click();
 assert.ok(await $('video').evaluate(v=>v.paused&&v.currentTime)>t);
 await $('#speed').selectOption('.5');
 await $('#restart').click();
 assert.equal(await $('video').evaluate(v=>v.playbackRate),.5);
 await $('nav [data-tab=b]').click();
 await ready('b14');
 assert.equal(await $('#list button').count(),21);
 await $('#list [data-clip=b16]').click();
 await ready('b16');
 await page.waitForTimeout(450);
 await shot('boss');
 assert.equal(await $('#links button').count(),4);
 await $('#links button').last().click();
 await ready('w64');
 await $('#links button').click();
 await ready('b16');
 await $('#query').fill('21');
 await $('#query').press('Enter');await ready('b21');
 await $('#links button').last().click();await ready('w84');
 for(let i=1;i<=4;i++){
    await $('#filters button').nth(i).click();assert.equal(await $('#list button').count(),21);
 }
 await $('#filters button').last().click();
 assert.equal(await $('#list button').count(),15);
 await $('#filters button').first().click();
 await $('#query').fill('青芽');await $('#query').press('Enter');await ready('w6');
 await $('#effects').click();
 const frame=page.frameLocator('#frame iframe');
 await frame.locator('#weapon').waitFor();
 await frame.locator('#notice').waitFor({state:'hidden',timeout:25000});
 console.log('FX',await frame.locator('#weapon').innerText(),await frame.locator('#project').innerText());
 assert.equal(await frame.locator('#weapon').innerText(),'青芽弓');
 await $('#laboratory .dismiss').click();
 await page.setViewportSize({width:390,height:844});
 await $('#openShelf').click();await $('#query').fill('');await shot('mobilelist');
 await $('#list [data-clip=w17]').click();await ready('w17');await shot('mobile');
 await $('nav [data-tab=b]').click();await $('#list [data-clip=b20]').click();await ready('b20');await shot('mobileboss');
 assert.equal(await page.evaluate(()=>document.documentElement.scrollWidth<=innerWidth),true);
 assert.equal(errors.length,0);
 console.log('PASS',base);
 }finally{await browser.close()}
})().catch(e=>{console.error(e);process.exitCode=1});
