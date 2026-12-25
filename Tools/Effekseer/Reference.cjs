// Render the original Flux WebGL runtime, without its UI, at the game QA camera.
const fs=require('node:fs'), path=require('node:path'), http=require('node:http');
const {chromium}=require('playwright-core');
const root=path.resolve(__dirname,'../..');
const source={Fang:'Output/LavaFang',Flux:'Temp/Efk/Flux/Effekseer',Sample:'Temp/Efk/Sample',web:'Temp/Efk/Flux/Port/web'};
const compare=process.argv.includes('--compare');
const out=path.join(root,compare?'Output/Effekseer/Renderer/WebGL':'Output/Effekseer/reference');
const server=http.createServer((req,res)=>{
    const url=new URL(req.url,'http://127.0.0.1');
    if(url.pathname==='/'){
        res.setHeader('Content-Type','text/html');
        return res.end('<!doctype html><link rel="icon" href="data:,"><canvas width="1600" height="900"></canvas><script src="/web/effekseer.min.js"></script>');
    }
    const [,pack,...parts]=url.pathname.split('/');
    if(!Object.hasOwn(source,pack)||parts.some(p=>!/^[-.\w]+$/.test(p)||p==='..')){res.writeHead(404);return res.end();}
    const file=path.join(root,source[pack],...parts);
    if(!fs.existsSync(file)||!fs.statSync(file).isFile()){res.writeHead(404);return res.end();}
    res.setHeader('Content-Type',file.endsWith('.wasm')?'application/wasm':file.endsWith('.js')?'text/javascript':file.endsWith('.png')?'image/png':'application/octet-stream');
    fs.createReadStream(file).pipe(res);
});
(async()=>{
    fs.mkdirSync(out,{recursive:true});
    await new Promise(ok=>server.listen(0,'127.0.0.1',ok));
    const browser=await chromium.launch({executablePath:process.env.CHROMIUM||'C:/Program Files/Google/Chrome/Application/chrome.exe',headless:true});
    try{
        const page=await browser.newPage();
        page.on('pageerror',console.error);
        page.on('console',m=>{if(m.type()==='error'||m.text().includes('GL_INVALID'))console.log(m.text().slice(0,300))});
        await page.goto('http://127.0.0.1:'+server.address().port);
        console.log(await page.evaluate(async samples=>{
            await new Promise((ok,no)=>effekseer.initRuntime('/web/effekseer.wasm',ok,no));
            const canvas=document.querySelector('canvas');
            const gl=canvas.getContext('webgl2',{alpha:samples,antialias:true,preserveDrawingBuffer:true});
            const ctx=effekseer.createContext();
            ctx.init(gl,{instanceMaxCount:4608,squareMaxCount:5120});
            let units=100,bg=[0,0,0];
            window.play=async({name,shot})=>{
                units=name.startsWith('Sample/')?13:100;
                ctx.stopAll();ctx.update(1);
                const e=await new Promise((ok,no)=>{
                    let fx=ctx.loadEffect('/'+name+'.efkefc',1,()=>ok(fx),(r,p)=>no(Error(r+' '+p)));
                });
                const h=ctx.play(e,0,0,0);
                h.setRandomSeed(13217);h.setRotation(0,0,0);const s=name==='Sample/Flame'?1.5:1;h.setScale(s,s,s);
                if(shot===0||shot===1){
                    h.setLocation(-2.1625,-.225,0);h.setRotation(0,0,.04);h.setScale(.54,-.54,1);
                    bg=shot===0?[14,25,36]:[83,65,84];
                }else if(shot===2){
                    h.setLocation(-3.6,-.9,0);h.setRotation(0,0,.24);h.setScale(.9,.82,1);bg=[14,25,36];
                }else if(shot===4)h.setScale(.46,.46,.46);
                if(shot>=3)bg=[0,0,0];
            };
            window.frame=(steps)=>{
                for(let k=0;k<steps;k++)ctx.update(1);
                gl.viewport(0,0,1600,900);gl.clearColor(...bg.map(c=>c/255),1);gl.clear(gl.COLOR_BUFFER_BIT|gl.DEPTH_BUFFER_BIT);
                ctx.setProjectionOrthographic(1600/units,900/units,.1,190);
                if(units===13)ctx.captureBackground(0,0,1600,900);
                ctx.setCameraLookAt(0,0,50,0,0,0,0,1,0);
                ctx.draw();
                const err=gl.getError(); if(err)throw Error('WebGL error '+err);
                return canvas.toDataURL().split(',')[1];
            };
            return [gl.getParameter(gl.VERSION),gl.getContextAttributes().antialias,gl.getParameter(gl.SAMPLES)];
        },process.argv.includes('--samples')));
        const projects=process.argv.includes('--samples')?['Sample/LightningStrike','Sample/Flame']:['Fang/LavaFang','Flux/Pearl','Flux/Spray','Flux/Cinder'];
        const list=compare?['Flux/Bramble','Flux/Bramble','Flux/Bramble','Fang/LavaFang','Flux/Pearl']:projects;
        for(const [id,name] of list.entries()){
            await page.evaluate(p=>window.play(p),{name,shot:compare?id:-1});
            const ticks=name==='Sample/LightningStrike'?[22,45]:name==='Sample/Flame'?[115,127,165]:Array.from({length:compare?18:30},(_,i)=>i);
            let last=-1;
            for(const i of ticks){
                const image=await page.evaluate(steps=>window.frame(steps),i-last);
                last=i;
                const file=compare?'ref-'+String(30*id+i).padStart(4,'0'):name.split('/')[1]+'-'+String(i).padStart(3,'0');
                fs.writeFileSync(path.join(out,file+'.png'),Buffer.from(image,'base64'));
            }
            console.log(name,ticks.length);
        }
    }finally{await browser.close();server.close();}
})().catch(err=>{console.error(err);process.exit(1)});
