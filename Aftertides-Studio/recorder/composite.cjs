// Replay the mod's graphics commands with the same WebGL runtime and packed
// resources used by the inspector. Only this offline job sees the raw buffers.
const {chromium}=require('playwright-core');
const fs=require('node:fs');
const http=require('node:http');
const {spawn,execFileSync}=require('node:child_process');
const {once}=require('node:events');
const path=require('node:path');
const root=path.resolve(__dirname,'..'), dir=path.join(root,'build/fx');
const width=800,height=450,size=width*height*4;

async function render({trace,width,height,stride}){
    await viewer.ready;
    canvas.width=width;canvas.height=height;
    gl.viewport(0,0,width,height);
    const programs=new Map(), actors=new Map();
    const names=new Set(trace.frames.flat().filter(c=>c[1]==='play').map(c=>c[2]));
    for(const name of names){
        const [pack,project]=name.split('/');
        const item=viewer.catalog.find(e=>e.pack===pack&&e.name===project);
        if(!item)throw Error('Unregistered project '+name);
        const effect=await openProject(item);
        programs.set(name,effect);
    }
    const texture=gl.createTexture(),background=gl.createFramebuffer();
    gl.bindTexture(gl.TEXTURE_2D,texture);
    gl.texStorage2D(gl.TEXTURE_2D,1,gl.RGBA8,width,height);
    gl.bindFramebuffer(gl.READ_FRAMEBUFFER,background);
    gl.framebufferTexture2D(gl.READ_FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,texture,0);
    gl.bindFramebuffer(gl.READ_FRAMEBUFFER,null);
    ctx.setProjectionOrthographic(trace.width/trace.units,trace.height/trace.units,.1,190);
    ctx.setCameraLookAt(0,0,50,0,0,0,0,1,0);
    let peak=0, changed=0;
    const out=new Uint8Array(width*height*4);
    for(let tick=0;tick<trace.frames.length;tick++){
        const fresh=[];
        for(const [id,op,...p] of trace.frames[tick]){
            if(op==='play'){
                const [name,layer,priority,seed,start]=p;
                const handle=ctx.play(programs.get(name),0,0,0);
                if(!handle)throw Error('Failed to spawn '+name);
                handle.setRandomSeed(seed);
                actors.set(id,{handle,layer,priority,id,speed:1});
                fresh.push({id,handle,start});
                continue;
            }
            const h=actors.get(id)?.handle;
            if(!h)continue; // a prior emission may have finished naturally
            switch(op){
                case 'position':h.setLocation(p[0]/trace.units,p[1]/trace.units,0);break;
                case 'rotation':h.setRotation(0,0,p[0]);break;
                case 'scale':h.setScale(...p);break;
                case 'speed':actors.get(id).speed=p[0];h.setSpeed(p[0]);break;
                case 'color':h.setAllColor(...p);break;
                case 'root':h.stopRoot();break;
                case 'stop':h.stop();actors.delete(id);break;
                default:throw Error('Unknown effect command '+op);
            }
        }
        // Bridge.cpp initializes each new effect with a zero-delta tick.
        for(const {handle,start} of fresh){
            if(start>0)handle.setFrame(start);
            handle.setSpeed(0);
        }
        ctx.update(1);
        for(const {id,handle} of fresh)if(actors.has(id))handle.setSpeed(actors.get(id).speed);
        for(const [id,a] of actors)if(!a.handle.exists)actors.delete(id);
        const elapsed=tick-(trace.leadIn||0);
        if(elapsed<0||elapsed%stride)continue;
        const frame=elapsed/stride;
        const bytes=new Uint8Array(await (await fetch('/background/'+frame)).arrayBuffer());
        if(bytes.length!==out.length)throw Error('Missing FNA frame '+frame);
        gl.bindTexture(gl.TEXTURE_2D,texture);
        gl.texSubImage2D(gl.TEXTURE_2D,0,0,0,width,height,gl.RGBA,gl.UNSIGNED_BYTE,bytes);
        gl.bindTexture(gl.TEXTURE_2D,null);
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER,background);
        gl.blitFramebuffer(0,height,width,0,0,0,width,height,gl.COLOR_BUFFER_BIT,gl.NEAREST);
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER,null);
        gl.clear(gl.DEPTH_BUFFER_BIT);
        if(actors.size){
            const draw=[...actors.values()].sort((a,b)=>a.layer-b.layer||a.priority-b.priority||a.id-b.id);
            ctx.beginDraw();
            for(const a of draw)ctx.drawHandle(a.handle);
            ctx.endDraw();
        }
        gl.readPixels(0,0,width,height,gl.RGBA,gl.UNSIGNED_BYTE,out);
        const err=gl.getError();
        if(err||gl.isContextLost())throw Error('WebGL error '+err+' at '+frame);
        let count=0;
        for(let y=0;y<height;y+=2){
            for(let x=0;x<width;x+=2){
                const i=(y*width+x)*4,j=((height-1-y)*width+x)*4;
                if(Math.abs(out[i]-bytes[j])+Math.abs(out[i+1]-bytes[j+1])+Math.abs(out[i+2]-bytes[j+2])>40)count++;
            }
        }
        peak=Math.max(peak,count);
        if(count>10)changed++;
        const response=await fetch('/frame/'+frame,{method:'POST',body:out});
        if(!response.ok)throw Error('Failed to capture '+frame);
    }
    return {names:[...names],peak,changed};
}

async function main(){
    const files=process.argv.length>2?process.argv.slice(2).map(k=>k+'.json'):
        fs.readdirSync(dir).filter(k=>/^[wb]\d+\.json$/.test(k)).sort();
    // The CloudStage camera has no matching 60 Hz move trace. Never replace
    // a Stormtide recording while leaving its attack markers in the gallery.
    if(process.env.STUDIO_MODE!=='detail'){
        const album=require('../stormtide.json');
        const conflicts=files.filter(f=>Object.hasOwn(album,path.basename(f,'.json')));
        if(conflicts.length)throw Error('Use Tools/Stormtide/album.py for '+conflicts.join(', '));
    }
    // A/B reviews use the same game frames and event stream. Only the
    // compiled Effekseer pack changes. Never publish one of these passes.
    const pass=process.env.STUDIO_PASS;
    if(pass && (!['bare','body','full'].includes(pass) || process.env.STUDIO_MODE!=='detail'))
        throw Error('STUDIO_PASS requires detail mode and a bare, body or full Crest pack');
    const original=path.join(root,'viewer/Aftertides.html');
    let source=fs.existsSync(original)?original:path.join(root,'public/effects.html');
    if(pass){
        source=path.join(root,'build','Crest-'+pass+'.html');
        execFileSync('python3',[path.join(root,'viewer/build.py'),'--out',source,
            '--crest-pass',path.resolve(root,'../Output/Crest-'+pass+'.efkpack')]);
    }
    const html=fs.readFileSync(source,'utf8')
        .replace('antialias:true','antialias:false');
    let base,encoder,received;
    const server=http.createServer((req,res)=>{
        if(req.url==='/favicon.ico'){res.writeHead(204);res.end();return;}
        if(req.url==='/?render'){
            res.setHeader('Content-Type','text/html; charset=utf-8');res.end(html);return;
        }
        if(/^\/packs\/[A-Za-z]+\.js(\?|$)/.test(req.url)){
            res.setHeader('content-type','text/javascript');
            fs.createReadStream(path.join(root,'public',req.url.split('?')[0])).on('error',()=>res.end()).pipe(res);
            return;
        }
        const match=req.url.match(/^\/(background|frame)\/(\d+)$/);
        if(!match||Number(match[2])!==received){res.writeHead(404);res.end();return;}
        if(match[1]==='background'){
            const start=received*size;
            fs.createReadStream(base,{start,end:start+size-1}).pipe(res);
        }else{
            let n=0;
            req.on('data',chunk=>{n+=chunk.length;});
            req.pipe(encoder.stdin,{end:false});
            req.on('end',()=>{if(n===size)received++;res.writeHead(n===size?200:400);res.end();});
        }
    });
    await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));
    let browser;
    try{
        browser=await chromium.launch({headless:true,executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
            args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
        for(const file of files){
            if(!/^[wb]\d+\.json$/.test(file))throw Error('Bad trace filename');
            const key=path.basename(file,'.json'),trace=JSON.parse(fs.readFileSync(path.join(dir,file)));
            const detail=process.env.STUDIO_MODE==='detail';
            const crest=trace.frames.some(list=>list.some(c=>c[1]==='play'&&c[2].startsWith('Crest/')));
            const stride=(detail||crest)?1:2;
            const expected=Math.ceil((trace.frames.length-(trace.leadIn||0))/stride);
            base=path.join(dir,key+'.rgba');received=0;
            if(fs.statSync(base).size!==expected*size)throw Error('Frame count mismatch '+key);
            const temp=path.join(dir,key+'.mp4');
            const page=await browser.newPage();
            page.on('pageerror',e=>console.warn(e.message));
            page.on('console',m=>{if(m.type()==='error')console.warn(m.text().slice(0,100));});
            await page.goto('http://127.0.0.1:'+server.address().port+'/?render');
            const sound=trace.frames.some(group=>group.some(c=>c[1]==='sound'));
            const wav=path.join(dir,key+'.wav');
            if(sound)execFileSync('python3',[path.join(__dirname,'mix.py'),path.join(dir,file),wav]);
            const audio=sound?['-i',wav,'-c:a','aac','-b:a','128k']:['-an'];
            encoder=spawn('ffmpeg',['-y','-v','error','-f','rawvideo','-pix_fmt','rgba','-s',width+'x'+height,
                '-r',String(60/stride),'-i','pipe:0',...audio,'-vf','vflip','-c:v','libx264','-threads','2','-preset','veryfast',
                '-crf',crest?'13':'17','-pix_fmt','yuv420p','-movflags','+faststart',temp],{stdio:['pipe','ignore','inherit']});
            const closed=once(encoder,'close');
            const stats=await page.evaluate(render,{trace,width,height,stride});
            encoder.stdin.end();
            const [code]=await closed;
            console.log(key,received,JSON.stringify(stats));
            if(code!==0||received!==expected||stats.changed<3||stats.peak<50)
                throw Error('No usable effect frames '+key);
            // Dedicated review takes never overwrite the gallery.
            fs.renameSync(temp,detail?path.join(dir,key+'-60.mp4'):path.join(root,'public/media',key+'.mp4'));
            await page.close();
        }
    }finally{
        if(encoder&&encoder.exitCode===null){encoder.stdin.destroy();encoder.kill();}
        await browser?.close();
        server.close();
        server.closeAllConnections?.();
    }
}
main().catch(e=>{console.error(e);process.exitCode=1;});
