// Source atlas landmarks are in native RGBA pixels. One grip and a fixed
// working point make the same frame usable for casting and left-hand aiming.
const sharp=require('sharp'),path=require('node:path');
const out=path.resolve(__dirname,'../../Aftertides/Assets/Armory/Weapons');
const background={r:0,g:0,b:0,alpha:0};
const weapons=[
    ['EbbThread',47,344,249,185,1006,77],
    ['CogRail',350,662,271,504,994,501],
    ['Beacon',666,934,182,801,884,792],
    ['BellowsEel',940,1168,199,1061,939,1038],
    ['Ceramic',1179,1526,225,1326,993,1321]
];
const parts={
    Moray:[6,1,994,312,298], EelTail:[2,351,1021,144,340],
    Mane:[136,495,677,459,205], Haunch:[0,901,894,396,256],
    Foreleg:[5,1307,619,222,165], Round:[724,1371,274,101,102]
};
async function cut(sheet,left,top,width,height){
    const {data,info}=await sharp(path.join(__dirname,sheet+'.png'))
        .extract({left,top,width,height}).ensureAlpha().raw().toBuffer({resolveWithObject:true});
    for(let i=3;i<data.length;i+=4){
        const x=left+((i-3)>>2)%width,y=top+Math.floor(i/(4*width));
        // The tip of the lion's tail and its pendant share atlas rows.
        if(data[i]<42 || sheet==='Beasts' && (top===901 && x>260 && y<955 ||
            top===495 && x<260 && y>892)) data[i]=0;
    }
    return sharp(data,{raw:info}).png().toBuffer();
}
async function install(){
    for(const [key,top,bottom,grip,axis,tip,ty] of weapons){
        const part=await cut('Weapons',0,top,1024,bottom-top);
        const scale=94/Math.hypot(tip-grip,ty-axis);
        const width=Math.round(scale*1024);
        const trimAngle=Math.atan2(axis-ty,tip-grip);
        const resized=await sharp(part).resize(width).png().toBuffer();
        const {data,info}=await sharp(resized).rotate(trimAngle*180/Math.PI,{background}).png().toBuffer({resolveWithObject:true});
        const dx=(grip-512)*scale,dy=(axis-(top+bottom)/2)*scale;
        const left=64-Math.round(info.width/2+Math.cos(trimAngle)*dx-Math.sin(trimAngle)*dy);
        const offset=30-Math.round(info.height/2+Math.sin(trimAngle)*dx+Math.cos(trimAngle)*dy);
        await sharp({create:{width:198,height:90,channels:4,background}}).composite([{input:data,left,top:offset}])
            .png().toFile(path.join(out,key+'Held.png'));
        const icon=await sharp(part).rotate(-45,{background}).trim({threshold:36}).png().toBuffer();
        const target=path.join(out,key+'.png');
        await sharp(icon).resize(52,52,{fit:'contain',background}).png().toFile(target);
        if(!['EbbThread','BellowsEel'].includes(key))require('node:fs').copyFileSync(target,path.resolve(out,'../../Gear',key+'.png'));
    }
    for(const [name,key,width] of [['Mane','Ceramic',90],['Moray','BellowsEel',90]]){
        const p=await sharp(await cut('Beasts',...parts[name])).resize(width).png().toBuffer();
        const image=await sharp(p).rotate(name==='Moray'?-33:0,{background}).trim().png().toBuffer();
        await sharp(image).resize(40,40,{fit:'contain',background}).png().toFile(path.join(out,key+'Pact.png'));
    }
}
// Reuse only the paint masks from the ImageGen sources. Rill, the
// mesh vertex colours and the UV paths supply the time-varying structure.
async function textures(dir){
    for(const [batch,name] of [['Jet','Veins'],['Impact','Fibers']]){
        const {data,info}=await sharp(path.join(__dirname,'..',batch,name+'.png'))
            .greyscale().resize(768,768).raw().toBuffer({resolveWithObject:true});
        const alpha=data.map(v=>Math.round(255*Math.pow(Math.max(0,v-6)/249,.75)));
        const {width,height}=info;
        await sharp({create:{width,height,channels:3,background:'white'}})
            .joinChannel(alpha,{raw:{width,height,channels:1}})
            .png({palette:true}).toFile(path.join(dir,name+'.png'));
    }
    for(const [name,[x,y,w,h,width]] of Object.entries(parts)){
        await sharp(await cut('Beasts',x,y,w,h)).resize(width).png().toFile(path.join(dir,name+'.png'));
    }
}
(process.argv[2]?textures(process.argv[2]):install()).catch(e=>{console.error(e);process.exitCode=1});
