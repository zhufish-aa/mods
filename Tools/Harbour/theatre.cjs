// Offline verification. Run the official viewer at 60 ticks/s and bracket
// projectile drawing as in EffekseerSystem. No raw game assets are served.
// Both MP4 and .layers inputs are local captures from the isolated FNA camera.
const {chromium}=require('playwright-core');
const fs=require('node:fs');
const path=require('node:path');
const http=require('node:http');
const {spawn}=require('node:child_process');
const {once}=require('node:events');
const assert=require('node:assert/strict');

async function replay({trace,planes,measure=false}) {
    await viewer.ready;
    const {width:w,height:h,units}=trace;
    const size=w*h*4, pitch=w*4;
    canvas.width=w;canvas.height=h;
    gl.viewport(0,0,w,h);
    const assets=new Map(), actors=new Map();
    const names=new Set(trace.frames.flat().filter(c=>c[1]==='play').map(c=>c[2]));
    for(const key of names){
        const [pack,name]=key.split('/');
        const project=viewer.catalog.find(c=>c.name===name && c.pack===pack);
        if(!project)throw Error('Missing '+key);
        assets.set(key,await openProject(project));
    }
    const texture=gl.createTexture(),background=gl.createFramebuffer();
    gl.bindTexture(gl.TEXTURE_2D,texture);
    gl.texStorage2D(gl.TEXTURE_2D,1,gl.RGBA8,w,h);
    gl.bindFramebuffer(gl.READ_FRAMEBUFFER,background);
    gl.framebufferTexture2D(gl.READ_FRAMEBUFFER,gl.COLOR_ATTACHMENT0,gl.TEXTURE_2D,texture,0);
    gl.bindFramebuffer(gl.READ_FRAMEBUFFER,null);
    ctx.setProjectionOrthographic(w/units,h/units,.1,190);
    ctx.setCameraLookAt(0,0,50,0,0,0,0,1,0);
    const screen=new Uint8Array(size), out=new Uint8Array(size);
    function renderGroup(group){
        if(!group.length)return;
        gl.bindTexture(gl.TEXTURE_2D,texture);
        gl.texSubImage2D(gl.TEXTURE_2D,0,0,0,w,h,gl.RGBA,gl.UNSIGNED_BYTE,out);
        gl.bindTexture(gl.TEXTURE_2D,null);
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER,background);
        gl.blitFramebuffer(0,h,w,0,0,0,w,h,gl.COLOR_BUFFER_BIT,gl.NEAREST);
        gl.bindFramebuffer(gl.READ_FRAMEBUFFER,null);
        gl.clear(gl.DEPTH_BUFFER_BIT);
        ctx.beginDraw();
        for(const a of group)ctx.drawHandle(a.handle);
        ctx.endDraw();
        gl.readPixels(0,0,w,h,gl.RGBA,gl.UNSIGNED_BYTE,screen);
        for(let y=0;y<h;y++)out.set(screen.subarray(y*pitch,(y+1)*pitch),(h-1-y)*pitch);
        const error=gl.getError();
        if(error||gl.isContextLost())throw Error('WebGL '+error);
    }
    // Streams contain a pair of sparse premultiplied planes. Undo in reverse
    // painter's order, draw each Effekseer group against its actual surface,
    // composite the FNA texels back in front. Never infer depth from colour.
    function apply(bytes,start,restore){
        const words=new Uint32Array(bytes.buffer);
        const stop=start+4+words[start>>2];
        for(let j=start+4;j<stop;){
            const at=words[j>>2],n=words[(j+4)>>2];
            j+=8;
            if(at+n>size || j+2*n>stop)throw Error('Layer overflow');
            if(restore)out.set(bytes.subarray(j+n,j+2*n),at);
            else for(let k=0;k<n;k+=4){
                const a=255-bytes[j+k+3];
                for(let c=0;c<3;c++)out[at+k+c]=Math.min(255,bytes[j+k+c]+Math.floor((out[at+k+c]*a+127)/255));
            }
            j+=2*n;
        }
    }
    let changed=0,peak=0,clips=0,both=0,active=0;
    const brightest=[];
    // The same play/stop/move operations run in both modes. A pressure
    // check does not require FNA plates and does not estimate GPU time.
    const slots=measure?ctx.getRestInstancesCount():0;
    const samples=[];
    for(const [i,ops] of trace.frames.entries()){
        // ParticleTrace emits relative coordinates on play and on attachment
        // updates. Rebase effects fixed in the world when the view pans.
        const slide=trace.cameraDx?.[i]||0;
        const drop=trace.cameraDy?.[i]||0;
        if(slide||drop)for(const a of actors.values()){
            if(a.x!==undefined)a.handle.setLocation((a.x+=slide)/units,(a.y-=drop)/units,0);
        }
        const fresh=[];
        for(const [id,op,...arg] of ops){
            if(op==='sound')continue;
            if(op==='play'){
                const [name,layer,priority,seed,start]=arg;
                if(![0,1,2,3,4,5].includes(layer))throw Error('Unmapped draw pass '+layer);
                const handle=ctx.play(assets.get(name),0,0,0);
                if(!handle)throw Error('No handle '+name);
                handle.setRandomSeed(seed);
                const a={handle,layer,priority,id,speed:1};
                actors.set(id,a);
                if(start)handle.setFrame(start);
                fresh.push(a);
                continue;
            }
            const a=actors.get(id);
            if(!a)continue;
            const p=a.handle;
            switch(op) {
                case 'scale':p.setScale(...arg);break;
                case 'color':p.setAllColor(...arg);break;
                case 'position':a.x=arg[0];a.y=arg[1];p.setLocation(a.x/units,a.y/units,0);break;
                case 'rotation':p.setRotation(0,0,arg[0]);break;
                case 'speed':a.speed=arg[0];p.setSpeed(arg[0]);break;
                case 'root':p.stopRoot();break;
                case 'stop':p.stop();actors.delete(id);break;
                default:throw Error(op);
            }
        }
        for(const a of fresh)if(actors.has(a.id))a.handle.setSpeed(0);
        ctx.update(1);
        for(const a of fresh)if(actors.has(a.id))a.handle.setSpeed(a.speed);
        for(const [key,a] of actors)if(!a.handle.exists)actors.delete(key);
        if(measure){
            const remaining=ctx.getRestInstancesCount();
            if(!(remaining>0 && remaining<=slots))throw Error('Particle capacity at tick '+i);
            samples.push([actors.size,slots-remaining]);
            continue;
        }
        if(!actors.size)continue;
        active++;
        const res=await fetch('/plate/'+i);
        if(!res.ok)throw Error('Missing plate '+i);
        const bytes=new Uint8Array(await res.arrayBuffer());
        if(bytes.length<size)throw Error('Truncated plate '+i);
        const below=trace.npcLayer?size+4+new Uint32Array(bytes.buffer,size,1)[0]:size;
        const front=below+4+(planes?new Uint32Array(bytes.buffer,below,1)[0]:0);
        out.set(bytes.subarray(0,size));
        const draw=Array.from(actors.values()).sort((a,b)=>a.layer-b.layer||a.priority-b.priority||a.id-b.id);
        const rear=draw.filter(a=>a.layer===0), back=draw.filter(a=>a.layer===1||a.layer===2),over=draw.filter(a=>a.layer===3||a.layer===4);
        if(planes)apply(bytes,front,true);
        if(back.length||rear.length){
            if(planes)apply(bytes,below,true);
            if(rear.length){
                if(trace.npcLayer)apply(bytes,size,true);
                renderGroup(rear);
                if(trace.npcLayer)apply(bytes,size,false);
            }
            renderGroup(back);
            if(planes)apply(bytes,below,false);
            if(over.length)both++;
        }
        renderGroup(over);
        if(planes)apply(bytes,front,false);
        renderGroup(draw.filter(a=>a.layer===5));
        let count=0,white=0;
        for(let k=0;k<size;k+=4) {
            if(Math.abs(out[k]-bytes[k])+Math.abs(out[k+1]-bytes[k+1])+Math.abs(out[k+2]-bytes[k+2])<42)continue;
            count++;
            if(Math.min(out[k],out[k+1],out[k+2])>247)white++;
        }
        if(count>20)changed++;
        if(white>clips)clips=white;
        if(count>peak){ peak=count; brightest.push([i,peak,white]); }
        const write=await fetch('/colour/'+i,{method:'POST',body:out});
        if(!write.ok)throw Error('Cannot encode '+i);
    }
    if(measure)return {slots,samples};
    return {names:[...names],active,changed,peak,clips,both,max:brightest.at(-1)};
}

function archive(file,count,size,layers){
    if(!fs.existsSync(file))return null;
    const raw=fs.readFileSync(file),parts=[];
    let pos=0;
    for(let i=0;i<count;i++){
        const start=pos;
        for(let j=0;j<layers;j++){
            let length=raw.readUInt32LE(pos);
            assert(length%4===0 && length<=size*4 && pos+4+length<=raw.length);
            pos+=4+length;
        }
        parts.push(raw.subarray(start,pos));
    }
    assert.equal(pos,raw.length);
    return parts;
}

function pipe(args,mode){
    const p=spawn('ffmpeg',['-nostdin','-v','error',...args],
        {stdio:mode==='read'?['ignore','pipe','inherit']:['pipe','ignore','inherit']});
    p.done=once(p,'close');
    return p;
}

async function take(browser,origin,link,folder,output,key){
    assert(/^w[0-9]+$/.test(key));
    const stem=path.join(folder,key);
    const trace=JSON.parse(fs.readFileSync(stem+'.json','utf8'));
    const {width,height,frames}=trace,total=frames.length,size=width*height*4;
    assert.equal(trace.leadIn,0);
    trace.npcLayer=fs.existsSync(stem+'.npc');
    const extra=archive(stem+'.layers',total,size,trace.npcLayer?3:2);
    const decode=pipe(['-threads','2','-i',stem+'.mkv','-an','-threads','1','-pix_fmt','rgba','-f','rawvideo','pipe:1'],'read');
    const tmp=path.join(output,key+'.part.mp4'),wav=path.join(output,key+'.wav');
    const sound=frames.some(list=>list.some(e=>e[1]==='sound'));
    const audio=sound?['-i',wav,'-c:a','aac','-b:a','144k']:['-an'];
    const encode=pipe(['-y','-f','rawvideo','-pix_fmt','rgba','-s',width+'x'+height,'-r','60','-i','pipe:0',...audio,
        '-c:v','libx264','-pix_fmt','yuv420p','-threads','2','-preset','veryfast','-crf','12','-movflags','+faststart',tmp],'write');
    const page=await browser.newPage();
    const it=decode.stdout[Symbol.asyncIterator]();
    let buf=Buffer.alloc(0),cursor=0,inFlight=false;
    async function get(){
        const out=Buffer.allocUnsafe(size);
        let p=0;
        while(p<size){
            if(buf.length===0){
                const part=await it.next();
                if(part.done)throw Error('Missing frame '+cursor);
                buf=part.value;
            }
            const n=Math.min(size-p,buf.length);
            buf.copy(out,p,0,n);
            buf=buf.subarray(n);
            p+=n;
        }
        return out;
    }
    async function push(data){
        assert.equal(data.length,size);
        if(!encode.stdin.write(data))await once(encode.stdin,'drain');
        cursor++;
    }
    async function skip(stop){
        while(cursor<stop)await push(await get());
    }
    link.request=async (req,res)=>{
        const q=req.url.match(/^\/(plate|colour)\/(\d+)$/);
        if(!q){res.writeHead(404);res.end();return;}
        const frame=Number(q[2]);
        assert(frame>=cursor&&frame<total);
        if(q[1]==='plate') {
            assert(!inFlight);inFlight=true;
            await skip(frame);
            const data=await get();
            res.writeHead(200,{'content-type':'application/octet-stream','content-length':size+(extra?extra[frame].length:0)});
            if(extra) { res.write(data);res.end(extra[frame]); } else res.end(data);
        } else {
            assert(inFlight && frame===cursor);inFlight=false;
            const pieces=[];
            for await(const chunk of req)pieces.push(chunk);
            await push(Buffer.concat(pieces));
            res.writeHead(204);res.end();
        }
    };
    try {
        page.on('pageerror',e=>console.warn(e.message));
        await page.goto(origin+'/?render');
        const stats=await page.evaluate(replay,{trace,planes:Boolean(extra)});
        assert(!inFlight);
        await skip(total);
        assert(buf.length===0 && (await it.next()).done);
        encode.stdin.end();
        assert.equal((await decode.done)[0],0);
        assert.equal((await encode.done)[0],0);
        console.log(key,total,JSON.stringify({...stats,planes:Boolean(extra)}));
        assert(stats.changed>=3 && stats.peak>=40,'No visible effect '+key);
        fs.renameSync(tmp,path.join(output,key+'.mp4'));
    } finally {
        link.request=null;
        if(decode.exitCode==null)decode.kill();
        if(encode.exitCode==null)encode.kill();
        await page.close();
    }
}

async function pressure(browser,origin,folder,output,key){
    assert(/^w[0-9]+$/.test(key));
    const trace=JSON.parse(fs.readFileSync(path.join(folder,key+'.json'),'utf8'));
    assert.equal(trace.leadIn,0);
    const page=await browser.newPage();
    try{
        await page.goto(origin+'/?render');
        const {slots,samples}=await page.evaluate(replay,{trace,measure:true});
        assert.equal(samples.length,trace.frames.length);
        const max=c=>samples.reduce((m,row)=>Math.max(m,row[c]),0);
        const used=max(1),handles=max(0);
        assert(used>0 && handles>0);
        const tick=samples.findIndex(row=>row[1]===used);
        const csv=samples.map(([a,p],i)=>[i,a,p,slots-p].join(','));
        csv.unshift('tick,handles,particles,free');
        fs.writeFileSync(path.join(output,key+'-slots.csv'),csv.join('\n')+'\n');
        console.log(key,JSON.stringify({frames:samples.length,slots,used,handles,tick}));
    }finally{await page.close();}
}

async function main(){
    const [folder,output,...keys]=process.argv.slice(2);
    const measure=keys[0]==='--capacity';
    if(measure)keys.shift();
    assert(keys.length,'Supply at least one take');
    const html=fs.readFileSync(path.join(output,'Effects.html'),'utf8').replace('antialias:true','antialias:false');
    const link={};
    const site=http.createServer((req,res)=>{
        if(req.url==='/?render'){
            res.writeHead(200,{'content-type':'text/html; charset=utf-8'});res.end(html);
        } else if(req.url==='/favicon.ico'||!link.request) {
            res.writeHead(204);res.end();
        } else link.request(req,res).catch(error=>{
            console.error(error);if(!res.headersSent)res.writeHead(500);res.end();
        });
    });
    site.listen(0,'127.0.0.1');await once(site,'listening');
    let browser;
    try {
        browser=await chromium.launch({executablePath:process.env.CHROMIUM||'/usr/bin/chromium',
            args:['--use-gl=angle','--use-angle=swiftshader','--enable-unsafe-swiftshader']});
        const origin='http://127.0.0.1:'+site.address().port;
        for(const key of keys){
            if(measure)await pressure(browser,origin,folder,output,key);
            else await take(browser,origin,link,folder,output,key);
        }
    } finally {
        if(browser)await browser.close();
        site.close();
    }
}
main().catch(error=>{console.error(error);process.exitCode=1;});
