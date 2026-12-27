// Pack the 16 live puppet idle poses rendered by Checks/Portraits.cs.
// Keep the original cell and icon sizes used by the handbook, pets and UI.
// Node 20 + sharp. Reads a private review folder, writes previews by default.
const fs=require('node:fs'),path=require('node:path'),sharp=require('sharp');
const art=path.resolve(__dirname,'../../Aftertides/Assets');
const W=960,H=540;
async function strip(name,src,output) {
    const files=[],rgb=[];
    const {width,height}=await sharp(path.join(art,'Boss',name+'.png')).metadata();
    const icon=name+'_Head_Boss.png';
    const {width:w,height:h}=await sharp(path.join(art,'Boss',icon)).metadata();
    if(height!==16*width)throw Error('16 cells expected for '+name);
    let l=W,r=0,t=H,b=0;
    for(let i=0;i<16;i++){
        const f=path.join(src,name+'-'+i+'.rgba');
        const q=fs.readFileSync(f);
        if(q.length!==W*H*4) throw Error('Invalid size of '+f);
        let opaque=0;
        for(let y=0;y<H;y++)for(let x=0;x<W;x++) {
            if(q[(y*W+x)*4+3]<40)continue;
            ++opaque;
            l=Math.min(l,x);r=Math.max(r,x+1);t=Math.min(t,y);b=Math.max(b,y+1);
        }
        if(opaque<1500) throw Error('Empty pose '+f);
        files.push(f);
    }
    if(!l || !t || r===W || b===H)throw Error('Clipped poses '+name);
    let dim=Math.max(r-l,b-t);
    const side=2*Math.ceil(dim*.528);
    const left=Math.round((l+r-side)*.5),top=Math.round((t+b-side)*.5);
    // Tall or long actors may need more clear space in the other axis
    // than the review frame contains. Keep the same framing in every cell.
    const source={left,top,width:side,height:side};
    const crop={left:l,top:t,width:r-l,height:b-t};
    const padding={left:l-left,right:left+side-r,top:t-top,bottom:top+side-b,
        background:'#00000000'};
    const make=()=>sharp({create:{width,height,channels:4,background:'#00000000'}});
    const layers=[];
    let front;
    for(let i=0;i<16;i++){
        const q=fs.readFileSync(files[i]);
        const frame=sharp(q,{raw:{width:W,height:H,channels:4}});
        const isolated=await frame.clone().extract(crop).extend(padding).png().toBuffer();
        const cell=sharp(isolated);
        if(i===(name==='GaleKite'?4:1)) front=cell.clone();
        if(name==='WellIris'&&i===1) front=frame.extract({left:308,top:98,width:344,height:344});
        if(name==='LanternSaint'&&i===1) front=frame.extract({left:402,top:40,width:154,height:154});
        if(name==='Caldera'&&i===1) front=frame.extract({left:396,top:164,width:213,height:213});
        layers.push({input:await cell.resize(width,width).png().toBuffer(),top:i*width,left:0});
    }
    // Preserve a large face in the map icon. A 38 px side profile
    // reduces the tail to one pixel and hides the
    // face. Use the real 3/4 turn from the same atlas for the map icon.
    if(name==='Skywhale' || name==='Chronoray' || name==='Fugue'){
        const pose=name==='Skywhale'?'Turn':name==='Fugue'?'Mask':'Quarter';
        const registry=fs.readFileSync(path.join(art,'../Bosses/Stormtide/Registers.cs'),'utf8');
        const def=registry.split('class '+name+'Art')[1].split('}')[0];
        const source=def.replace('StormPart '+pose+' =','StormPart Turn =').match(/StormPart Turn = new\(new\((\d+),(\d+),(\d+),(\d+)\)/);
        if(!source)throw Error('Missing '+name+'.'+pose);
        const [left,top,width,height]=source.slice(1).map(Number);
        front=sharp(path.join(art,'Stormtide/'+name+'.png')).extract({left,top,width,height});
    }
    const sprite=make().composite(layers).png({compressionLevel:9});
    const tiny=front.resize(w,h,{fit:'contain',background:'#00000000'}).png({compressionLevel:9});
    await sprite.toFile(path.join(output,name+'.png'));
    await tiny.toFile(path.join(output,icon));
    console.log(name,source,width,w);
}
async function main(){
    const [where,...actors]=process.argv.slice(2);
    if (!where || !actors.length)throw Error('Usage: node portraits.cjs PROFILE Bellback ... [--install]');
    if(!fs.existsSync(path.join(where,'storm.profile')))throw Error('Use a review folder');
    const dir=path.join(where,'build/portraits');
    const deploy=actors.includes('--install');
    const out=path.join(where,'idle');
    fs.mkdirSync(out,{recursive:true});
    const names=actors.filter(a=>a!=='--install');
    for(const name of names) {
        if(!/^[A-Za-z]+$/.test(name))throw Error(name);
        await strip(name,dir,out);
    }
    if(deploy) for(const name of names) for(const ext of ['.png','_Head_Boss.png']) {
        fs.copyFileSync(path.join(out,name+ext),path.join(art,'Boss',name+ext));
    }
}
main().catch(err=>{console.error(err);process.exit(1);});
