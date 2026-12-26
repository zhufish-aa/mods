// Calibrated in native pixels on the two transparent ImageGen source sheets.
const sharp=require('sharp'), path=require('node:path'),fs=require('node:fs');
const out=path.resolve(__dirname,'../../Aftertides/Assets/Armory/Weapons');
const background={r:0,g:0,b:0,alpha:0};
const equipment=[
    ['LampBook',50,302,140,179,996,172],
    ['KiteFan',383,580,511,522,982,410],
    ['Rose',640,912,289,809,998,740],
    ['SeedStar',935,1193,223,1076,977,1064],
    ['TidalSoul',1237,1472,165,1362,988,1352]
];
const parts={
    Swift:[16,4,920,238,258], Wing:[978,23,517,226,152],
    Calf:[102,253,1226,422,320], Flight:[94,688,1374,155,293],
    Case:[244,887,196,120,58], Bud:[734,855,479,163,128]
};
async function cut(sheet,left,top,width,height){
    const {data,info}=await sharp(path.join(__dirname,sheet+'.png')).extract({left,top,width,height})
        .ensureAlpha().raw().toBuffer({resolveWithObject:true});
    for(let i=3;i<data.length;i+=4) if(data[i]<47)data[i]=0;
    return sharp(data,{raw:info}).png().toBuffer();
}
async function install(){
    for(const [key,top,bottom,x,y,tx,ty] of equipment){
        const part=await cut('Equipment',0,top,1024,bottom-top);
        const bow=key==='KiteFan';
        const a=bow?-Math.PI/2:Math.atan2(y-ty,tx-x);
        const scale=bow?.108:94/Math.hypot(tx-x,ty-y);
        const w=Math.round(scale*1024);
        const resized=await sharp(part).resize(w).png().toBuffer();
        const {data,info}=await sharp(resized).rotate(a*180/Math.PI,{background}).png().toBuffer({resolveWithObject:true});
        const dx=(x-512)*scale,dy=(y-(top+bottom)/2)*scale;
        const left=128-Math.round(info.width/2+Math.cos(a)*dx-Math.sin(a)*dy);
        const offset=128-Math.round(info.height/2+Math.sin(a)*dx+Math.cos(a)*dy);
        await sharp({create:{width:256,height:256,channels:4,background}})
            .composite([{input:data,left,top:offset}]).png().toFile(path.join(out,key+'Held.png'));
        const icon=await sharp(part).rotate(-45,{background}).trim({threshold:38}).png().toBuffer();
        const file=path.join(out,key+'.png');
        await sharp(icon).resize(52,52,{fit:'contain',background}).png().toFile(file);
        fs.copyFileSync(file,path.resolve(out,'../../Gear',key+'.png'));
    }
    for(const [key,name] of [['SeedStar','Swift'],['TidalSoul','Calf']]){
        const crop=await cut('Fliers',...parts[name]);
        const img=await sharp(crop).resize(178).rotate(-33,{background}).trim().png().toBuffer();
        await sharp(img).resize(40,40,{fit:'contain',background}).png().toFile(path.join(out,key+'Pact.png'));
    }
}
async function textures(dir){
    await sharp(await cut('Equipment',18,395,990,165)).resize(367).png().toFile(path.join(dir,'Yew.png'));
    for(const [name,[x,y,w,h,width]] of Object.entries(parts)){
        await sharp(await cut('Fliers',x,y,w,h)).resize(width).png().toFile(path.join(dir,name+'.png'));
    }
    for(const [batch,name] of [['Jet','Veins'],['Impact','Fibers'],['Shoal','Drift']]){
        const {data,info}=await sharp(path.join(__dirname,'..',batch,name+'.png'))
            .greyscale().resize(name==='Drift' ? 1152 : 768,768).raw().toBuffer({resolveWithObject:true});
        const alpha=data.map(v=>Math.round(255*Math.pow(Math.max(0,v-6)/249,.75)));
        const {width,height}=info;
        await sharp({create:{width,height,channels:3,background:'white'}})
            .joinChannel(alpha,{raw:{width,height,channels:1}})
            .png({palette:true}).toFile(path.join(dir,name+'.png'));
    }
}
(process.argv[2]?textures(process.argv[2]):install()).catch(e=>{console.error(e);process.exitCode=1});
