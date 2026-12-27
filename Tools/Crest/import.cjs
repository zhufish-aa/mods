// ImageGen source art in native pixel coordinates. No frame atlas or finished spell.
// Separate movable joints first, and downsample and extrude the joint only after that.
const sharp = require('sharp');
const path = require('node:path');
const fs = require('node:fs');
const rig = require('./rig.json');
const directory = path.resolve(__dirname,'../../Aftertides/Assets/Armory/Weapons');
const background = {r:0,g:0,b:0,alpha:0};
const tools = [
    // Crop, grip, working point, icon rotation, local scale if compact.
    ['SkipperTile', [124,57,440,396],197,239,421,224, 0, .26],
    ['WhalebinderHarp', [539,41,908,411],727,328,723,98, 0, .241],
    ['StormVane', [16,511,1008,696],154,611,992,606,-45],
    ['PumicePod', [47,796,970,1092],294,981,941,913,-33],
    ['WhalebinderBow', [29,1205,998,1443],512,1289,511,1217, 56, .104],
    ['SaltPorter', [25,87,471,334],116,193,429,199,-35],
    ['Foldling', [578,29,997,353],812,274,792,63,-8,.246],
    ['CoalSnail', [27,363,495,585],136,477,436,469,-36],
    ['WinterHare', [518,356,1013,628],622,471,980,459,-41],
    ['WaxBeetle', [12,636,504,867],149,754,460,750,-44],
    ['LensManta', [517,642,1011,837],627,756,955,741,-45],
    ['MinuteFox', [14,880,477,1195],312,927,355,1101,-14,.212],
    ['CourtPeacock', [531,873,1019,1191],638,1136,932,1051,0,.246],
    ['Watchling', [17,1207,454,1521],134,1384,387,1382,-33],
    ['TwoHomes', [516,1252,1008,1456],646,1365,936,1350,-38]
];
const props = {
    Flake:['Implements',124,55,440,395,128],
    Bow:['Implements',30,1205,990,1440,380],
    Shuttle:['Findings',13,20,1523,291,292],
    Quill:['Findings',20,305,1518,605,300],
    Core:['Findings',16,640,398,991,146],
    Cinderchip:['Findings',456,700,738,980,93],
    Splinter:['Findings',855,619,1031,1004,66],
    Topaz:['Findings',1176,666,1488,970,134]
};
async function source(sheet,[left,top,r,b]) {
    const width=r-left,height=b-top;
    const {data,info}=await sharp(path.join(__dirname,sheet+'.png')).extract({left,top,width,height})
        .ensureAlpha().raw().toBuffer({resolveWithObject:true});
    for(let i=3;i<data.length;i+=4)if(data[i]<66)data[i]=0;
    return {data,raw:info};
}
const crop=({data,raw})=>sharp(data,{raw});
const canvas=(w=256)=>sharp({create:{width:w,height:w,channels:4,background}});
async function install() {
    for(const [idx,[key,box,x,y,tx,ty,turn,ratio]] of tools.entries()) {
        const item=await source(idx<5?'Implements':'Summons',box);
        const a=Math.atan2(y-ty,tx-x), s=ratio || 94/Math.hypot(ty-y,tx-x);
        const down=await crop(item).resize(Math.round(s*item.raw.width)).png().toBuffer();
        const {data,info}=await sharp(down).rotate(a*180/Math.PI,{background}).png().toBuffer({resolveWithObject:true});
        const dx=(x-(box[0]+box[2])/2)*s,dy=(y-(box[1]+box[3])/2)*s;
        const left=128-Math.round(info.width/2+Math.cos(a)*dx-Math.sin(a)*dy);
        const top=128-Math.round(info.height/2+Math.sin(a)*dx+Math.cos(a)*dy);
        if(Math.min(left,top,256-left-info.width,256-top-info.height)<0)throw Error('Clipping '+key);
        await canvas().composite([{input:data,left,top}]).png().toFile(path.join(directory,key+'Held.png'));
        const icon=await crop(item).rotate(turn,{background}).trim({threshold:32}).png().toBuffer();
        await sharp(icon).resize(52,52,{fit:'contain',background}).png().toFile(path.join(directory,key+'.png'));
    }
    for(const {sheet,box,item} of Object.values(rig)){
        if(!item)continue;
        const file=path.join(directory,item+'Pact.png');
        const part=await source(sheet,box);
        if(item!=='TwoHomes'){
            await crop(part).resize(40,40,{fit:'contain',background}).png().toFile(file);
            continue;
        }
        const other=await source(sheet,rig.Dawn.box);
        const a=await crop(part).resize(34).png().toBuffer();
        const b=await crop(other).flop().resize(34).png().toBuffer();
        await canvas(40).composite([{input:a,left:0,top:1},{input:b,left:6,top:21}]).png().toFile(file);
    }
}
async function textures(dir) {
    const shapes = {};
    if(dir==='--shapes') {
        // One upper and lower silhouette sample per narrow column. These
        // drive the untextured motion test, never the release material.
        for(const key of Object.keys(rig))shapes[key]=[];
    }
    async function save(key,img,width){
        if(dir!=='--shapes')return img.resize(width).png({compressionLevel:9}).toFile(path.join(dir,key+'.png'));
        const {data,info}=await img.resize(29).extractChannel(3).raw().toBuffer({resolveWithObject:true});
        const h=info.height,steps=[];
        for(let x=0;x<29;x++){
            let y0=h,y1=-1;
            for(let y=0;y<h;y++)if(data[29*y+x]>75){y0=Math.min(y0,y);y1=y;}
            if(y1>=0)steps.push([x/28,y0/h,(y1+1)/h]);
        }
        if(steps.length<2)throw Error('Empty part '+key);
        shapes[key]=steps;
    }
    for(const [name,[sheet,x,y,b,r,w]] of Object.entries(props)){
        const part=await source(sheet,[x,y,b,r]);
        if(name==='Bow'){
            // Remove the static cord between the two knots. A real string
            // runs through the moving nock in both Effekseer projects.
            for(let v=193;v<r-y;v++)for(let u=119;u<843;u++)
                part.data[(v*(b-x)+u)*4+3]=0;
        }
        await save(name,crop(part),w);
    }
    for(const [name,{sheet,box,parts}] of Object.entries(rig)){
        let part=await source(sheet,box);
        const {width:w,height:h}=part.raw;
        for(const [bone,[,,poly]] of Object.entries(parts||{})){
            // Eight source pixels of overlap at the pivot. Both sides share
            // texture coordinates, so a hinge never samples an adjacent cell.
            const points=poly.map((v,i)=>v-box[i%2]).join(' ');
            const mask=stroke=>Buffer.from('<svg width="'+w+'" height="'+h+'"><polygon points="'+points+
                '" fill="white" stroke="black" stroke-width="'+stroke+'"/></svg>');
            const outside=await sharp(mask(0)).extractChannel(3).raw().toBuffer();
            const inside=await sharp(mask(15)).extractChannel(0).raw().toBuffer();
            const data=Buffer.from(part.data);
            for(let j=0;j<w*h;j++){
                if(!outside[j])data[j*4+3]=0;
                if(inside[j]>128)part.data[j*4+3]=0;
            }
            await save(bone,sharp(data,{raw:part.raw}),144);
        }
        await save(name,crop(part),144);
    }
    if(dir==='--shapes'){process.stdout.write(JSON.stringify(shapes));return;}
    // Convert hand painted local flow masks to an alpha channel for the
    // vertex colours. Keep the transparent gutters separating the strips.
    for(const [batch,file] of [['Shoal','Drift'],['Impact','Fibers'],['Jet','Veins']]){
        const {data,info:{width,height}}=await sharp(path.join(__dirname,'..',batch,file+'.png'))
            .greyscale().resize(file==='Drift'?1152:768,768).raw().toBuffer({resolveWithObject:true});
        const alpha=data.map(v=>Math.round(255*Math.pow(Math.max(0,v-6)/249,.78)));
        await sharp({create:{width,height,channels:3,background:'white'}})
            .joinChannel(alpha,{raw:{width,height,channels:1}}).png({palette:true}).toFile(path.join(dir,file+'.png'));
    }
}
(process.argv[2]?textures(process.argv[2]):install()).catch(e=>{console.error(e);process.exitCode=1});
