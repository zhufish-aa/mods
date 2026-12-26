// Inspect the actual compiled projects on a fixed orthographic camera, including
// every 60 Hz frame. Run from the repo root after build.py --mode MODE.
const {chromium}=require('playwright-core');
const fs=require('fs'),http=require('http'),{execFileSync}=require('child_process'),{deflateSync}=require('zlib');
const pack=process.env.EFK_PACK||'Overture';
const mode=process.argv[2]||'full',dir='Output/'+pack+'-'+mode, result='Output/review-'+(process.argv[3]||mode);
const zip='Aftertides-Studio/viewer/runtime/webgl.zip';
const files={},items=[];
const include=process.env.PROJECTS?.split(',');
for(const file of fs.readdirSync(dir,{recursive:true})){
    if(!/\.(efkefc|png|efkmodel|efkmat)$/.test(file))continue;
    if(include && !file.startsWith('Texture/') && !file.startsWith('Material/') &&
        !include.includes(file.split('/').pop().split(/[_.]/)[0]))continue;
    files[pack+'/'+file]=deflateSync(fs.readFileSync(dir+'/'+file)).toString('base64');
    if(file.endsWith('.efkefc')){
        const name=file.slice(0,-7);
        const xml=fs.readFileSync(dir+'/'+name+'.efkproj','utf8');
        items.push({pack,name,key:pack+'/'+file,frames:1+Number(xml.match(/<EndFrame>(\d+)/)[1])});
    }
}
const data={weapons:[{name:pack,effects:items}],files,wasm:deflateSync(execFileSync('unzip',['-p',zip,'effekseer.wasm'],{maxBuffer:10000000})).toString('base64')};
const html='<canvas id="stage" width="640" height="360"></canvas><script>'+execFileSync('unzip',['-p',zip,'effekseer.min.js'])+'</script><script>const data='+JSON.stringify(data)+';'+fs.readFileSync('Aftertides-Studio/viewer/player.js','utf8')+'</script>';
const server=http.createServer((req,res)=>{
    if(req.url!=='/?render'){res.writeHead(204);res.end();return;}
    res.writeHead(200,{'content-type':'text/html;charset=utf-8'});res.end(html);
});
(async()=>{
    if(!items.length)throw Error("No matching projects");
    fs.mkdirSync(result,{recursive:true});
    await new Promise(r=>server.listen(0,'127.0.0.1',r));
    const browser=await chromium.launch({executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
        args:['--use-angle=swiftshader','--enable-unsafe-swiftshader']});
    try{
        const page=await browser.newPage();
        page.on('pageerror',e=>{console.error(e);process.exitCode=1;});
        await page.goto('http://127.0.0.1:'+server.address().port+'/?render');
        for(const it of items){
            if(process.env.TAKES && !process.env.TAKES.split(',').includes(it.name))continue;
            const pics=await page.evaluate(async({it,variant})=>{
                await viewer.ready;
                await viewer.load(it.name);
                const pics=[];
                if(variant==='variant'){
                    settings.seed=2039;
                    settings.background='#a49880';
                    if(it.pack==='Undertow'||it.pack==='Surge'||it.pack==='Jet'||it.pack==='Impact'||it.pack==='Rush'||it.pack==='Breakers'||it.pack==='Tempest'||it.pack==='Flare'||it.pack==='Swell'||it.pack==='Shoal'||it.pack==='Breakwater'){
                        settings.aim=.51;
                        settings.zoom=['Swell','Shoal','Breakwater'].includes(it.pack)?viewer.fit[it.name][1]*.67:it.pack==='Flare'?viewer.fit[it.name][1]*(['Drawtide','Disrupt','Howitzer'].includes(it.name) ? .54 : .82):1.42;
                        settings.reach=284;
                    }
                }
                it.frames=byName(it.name).frames;
                for(let i=0;i<it.frames;i++){
                    if(variant==='interrupt' && i===Math.ceil(it.frames*.7)) {handle.stop(); if(current.join)joined?.stop(); nozzle?.stop();}
                    viewer.render(i);
                    pics.push(viewer.canvas.toDataURL().split(',')[1]);
                }
                return pics;
            },{it,variant:process.argv[4]||'normal'});
            const buf=Buffer.concat(pics.map(p=>Buffer.from(p,'base64')));
            execFileSync('ffmpeg',['-v','error','-y','-f','image2pipe','-framerate','60','-vcodec','png','-i','pipe:0','-c:v','libx264','-pix_fmt','yuv420p','-crf','13','-threads','2',result+'/'+it.name+'.mp4'],{input:buf});
            if(new Set(pics).size<it.frames/2)throw Error('Stationary '+it.name);
            console.log(it.name,pics.length,new Set(pics).size);
        }
    } finally {await browser.close();server.close();}
})().catch(e=>{console.error(e);process.exitCode=1;});
