// Linux offline renderer. Run "node render.cjs" for the reel, or pass one project name.
const fs = require('node:fs');
const http = require('node:http');
const path = require('node:path');
const {spawn} = require('node:child_process');
const {once} = require('node:events');
const {chromium} = require('playwright-core');
const dir = __dirname;
const name = process.argv[2];

async function main(){
    const server = http.createServer((req, res) => {
        if (req.url !== '/?render') {res.writeHead(404); res.end(); return;}
        res.writeHead(200, {'Content-Type':'text/html; charset=utf-8'});
        fs.createReadStream(path.join(dir, 'Aftertides.html')).pipe(res);
    });
    await new Promise(resolve=>server.listen(0,'127.0.0.1',resolve));
    let browser, ff;
    const problems = [];
    try{
        browser = await chromium.launch({headless:true,executablePath:process.env.CHROMIUM || '/usr/bin/chromium',
            args:['--use-gl=angle','--use-angle=swiftshader']});
        const page = await browser.newPage();
        page.on('pageerror', e=>problems.push(String(e)));
        page.on('console', m=>{if(m.type()==='error') problems.push(m.text().slice(0,256));});
        await page.goto('http://127.0.0.1:'+server.address().port+'/?render');
        const items = await page.evaluate(async () => {
            await viewer.ready;
            const c=document.createElement('canvas');
            c.width=1280; c.height=720;
            const g=c.getContext('2d',{willReadFrequently:true});
            const icons=await Promise.all(data.weapons.map(async w=>{
                const img=new Image();img.src='data:image/png;base64,'+w.icon;
                await img.decode();return img;
            }));
            window.capture=(i,item,id,clean)=>{
                viewer.render(i);
                g.drawImage(viewer.canvas,0,0);
                const px=g.getImageData(0,0,c.width,c.height).data;
                let visible=0;
                for(let k=0;k<px.length;k+=16)
                    if(Math.abs(px[k]-14)+Math.abs(px[k+1]-25)+Math.abs(px[k+2]-36)>24) visible++;
                if(!clean){
                    g.imageSmoothingEnabled=false;
                    const icon=icons[item.group],scale=50/Math.max(icon.width,icon.height);
                    g.drawImage(icon,38,26,Math.round(icon.width*scale),Math.round(icon.height*scale));
                    g.font='bold 24px "Noto Sans CJK SC",sans-serif';
                    g.fillStyle='#edf7ff';g.fillText(item.weapon+'   /   '+item.title,104,50);
                    g.font='16px monospace';g.fillStyle='#92adbf';g.fillText(item.pack+' / '+item.name,105,76);
                    g.textAlign='right';g.fillStyle='#7ce8d6';g.font='bold 18px monospace';
                    g.fillText(String(id+1).padStart(2,'0')+'  /  '+viewer.catalog.length,1236,52);
                    g.font='17px "Noto Sans CJK SC",sans-serif';g.fillStyle='#92adbf';
                    g.fillText('原速  →  0.25× 回放',1236,666);
                    g.textAlign='left';g.fillStyle='#cbdbe4';g.fillText('回潮纪    /    EFFEKSEER   1.80.8',42,666);
                    g.fillStyle='#243a49';g.fillRect(42,684,1194,3);
                    g.fillStyle='#7ce8d6';g.fillRect(42,684,1194*(i+1)/item.frames,3);
                }
                return [visible,c.toDataURL().split(',')[1]];
            };
            return viewer.catalog;
        });
        const selected=name?items.filter(it=>it.name===name):items;
        if(!selected.length) throw Error('Project names: '+items.map(i=>i.name).join(', '));
        const out=path.join(dir,(name || 'Aftertides')+'.mp4');
        ff=spawn('ffmpeg',['-v','error','-y','-f','image2pipe','-framerate','60','-vcodec','png','-i','pipe:0',
            '-an','-c:v','libx264','-threads','3','-preset','veryfast','-pix_fmt','yuv420p','-crf','15','-movflags','+faststart',out],
            {stdio:['pipe','ignore','inherit']});
        const done=once(ff,'close');
        ff.stdin.on('error',e=>problems.push(String(e)));
        const send=async buf=>{
            if(ff.exitCode!=null || ff.stdin.destroyed) throw Error('ffmpeg stopped');
            if(!ff.stdin.write(buf)) await once(ff.stdin,'drain');
        };
        let total=0;
        for(const [id,it] of selected.entries()){
            const poster=await page.evaluate(async it=>{
                await viewer.load(it.name);
                return viewer.fit[it.name][0];
            },it);
            const clip=[];
            let lit=0;
            for(let i=0;i<it.frames;i++){
                const [visible,png]=await page.evaluate(a=>capture(...a),[i,it,id,!!name]);
                if(visible>3)lit++;
                const buf=Buffer.from(png,'base64');
                if(name && i===poster) fs.writeFileSync(path.join(dir,name+'.png'),buf);
                await send(buf);
                if(!name) clip.push(buf);
                total++;
            }
            if(lit<2 || problems.length) throw Error(it.name+' visible frames '+lit+' '+problems.join('\n'));
            for(const buf of clip) for(let r=0;r<4;r++) await send(buf);
            console.log(it.name, 'rendered',it.frames,'visible',lit);
        }
        ff.stdin.end();
        const [code]=await done;
        if(code!==0 || problems.length) throw Error('ffmpeg exit '+code+' '+problems.join('\n'));
        console.log(out,selected.length,'effects',total,'source frames');
    }finally{
        if(ff && ff.exitCode==null) ff.kill();
        if(browser) await browser.close();
        server.close();
    }
}
main().catch(e=>{console.error(e);process.exitCode=1;});
