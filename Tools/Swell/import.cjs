// Calibrated in native pixels on the two transparent ImageGen source sheets.
const sharp=require('sharp'), path=require('node:path'),fs=require('node:fs');
const out=path.resolve(__dirname,'../../Aftertides/Assets/Armory/Weapons');
const background={r:0,g:0,b:0,alpha:0};
// Row bounds, grip and working tip on the original 1024px sheet.
const equipment=[
    ['SandGlass',80,275,182,183,1013,152],
    ['TwinTide',384,627,281,519,1011,476],
    ['MarshWisp',640,915,178,778,1012,771],
    ['TinFin',965,1140,160,1055,1007,1042],
    ['RoofWhale',1206,1448,189,1333,1003,1323]
];
const parts={
    Lamp:[181,4,436,334,162], Vanes:[848,4,495,340,180],
    Engine:[189,354,387,339,160], Knuckle:[784,375,591,303,194],
    Hood:[110,711,510,289,194], Silk:[704,804,776,151,213]
};
async function cut(sheet,left,top,width,height){
    const {data,info}=await sharp(path.join(__dirname,sheet+'.png')).extract({left,top,width,height})
        .ensureAlpha().raw().toBuffer({resolveWithObject:true});
    for(let i=3;i<data.length;i+=4) if(data[i]<47)data[i]=0;
    return sharp(data,{raw:info}).png().toBuffer();
}
async function install(){
    for(const [key,top,bottom,x,y,tx,ty] of equipment){
        const part=await cut('Steel',0,top,1024,bottom-top);
        const a=Math.atan2(y-ty,tx-x);
        const scale=94/Math.hypot(tx-x,ty-y);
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
        if(key==='SandGlass'||key==='TwinTide')fs.copyFileSync(file,path.resolve(out,'../../Gear',key+'.png'));
    }
    for(const [key,name] of [['MarshWisp','Lamp'],['TinFin','Engine'],['RoofWhale','Hood']]){
        const crop=await cut('Wings',...parts[name]);
        const img=await sharp(crop).resize(178).rotate(-33,{background}).trim().png().toBuffer();
        await sharp(img).resize(40,40,{fit:'contain',background}).png().toFile(path.join(out,key+'Pact.png'));
    }
}
async function textures(dir){
    for(const [name,[x,y,w,h,width]] of Object.entries(parts)){
        await sharp(await cut('Wings',x,y,w,h)).resize(width).png().toFile(path.join(dir,name+'.png'));
    }
    for(const [batch,name] of [['Jet','Veins'],['Impact','Fibers'],['Shoal','Drift'],['Swell','Fluids']]){
        const {data,info}=await sharp(path.join(__dirname,'..',batch,name+'.png'))
            .greyscale().resize(name==='Drift' ? 1152 : 768,name==='Fluids'?1152:768).raw().toBuffer({resolveWithObject:true});
        const alpha=data.map(v=>Math.round(255*Math.pow(Math.max(0,v-6)/249,.75)));
        const {width,height}=info;
        await sharp({create:{width,height,channels:3,background:'white'}})
            .joinChannel(alpha,{raw:{width,height,channels:1}})
            .png({palette:true}).toFile(path.join(dir,name+'.png'));
    }
}
(process.argv[2]?textures(process.argv[2]):install()).catch(e=>{console.error(e);process.exitCode=1});
