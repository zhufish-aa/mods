// Keep the original atlas and grip measurements in source pixels.
const sharp=require('sharp'),path=require('node:path');
const out=path.resolve(__dirname,'../../Aftertides/Assets/Armory/Weapons');
const background={r:0,g:0,b:0,alpha:0};
const parts=[
    ['WellWinch',60,260,176,159,1004],
    ['MangroveHeel',296,709,239,456,986],
    ['ColdVotive',721,937,183,823,1003],
    ['AddressToSea',948,1244,257,1147,988],
    ['KilnBead',1300,1490,512,1363,1000],
];
async function crop([,top,bottom]) {
    const raw={width:1024,height:bottom-top,channels:4};
    const data=await sharp(path.join(__dirname,'Armory.png')).extract({left:0,top,width:1024,height:raw.height}).ensureAlpha().raw().toBuffer();
    for(let i=3;i<data.length;i+=4) if(data[i]<20)data[i]=0;
    return sharp(data,{raw}).png().toBuffer();
}
async function weapon(spec) {
    const [key,y,,hand,axis,end]=spec, part=await crop(spec);
    const bow=key==='KilnBead', scale=bow?98/1024:63/(end-hand);
    const held=await sharp(part).resize({width:Math.round(1024*scale)}).png().toBuffer();
    const source=bow?await sharp(held).rotate(90).png().toBuffer():held;
    const left=bow?18:30-Math.round(hand*scale), top=bow?7:36-Math.round((axis-y)*scale);
    await sharp({create:{width:bow?60:128,height:bow?112:72,channels:4,background}})
        .composite([{input:source,left,top}]).png().toFile(path.join(out,key+'Held.png'));
    const tilt=await sharp(part).rotate(bow?45:-45,{background}).png().toBuffer();
    const icon=await sharp(tilt).trim({threshold:30}).png().toBuffer();
    await sharp(icon).resize(52,52,{fit:'contain',background}).png().toFile(path.join(out,key+'.png'));
}
async function textures(dir){
    await sharp(await crop(parts[1])).resize(240).png().toFile(path.join(dir,'Axe.png'));
    const {data,info}=await sharp(path.join(__dirname,'Strokes.png')).greyscale().resize(768,768).raw().toBuffer({resolveWithObject:true});
    const pixels=Buffer.alloc(data.length*4,255);
    for(let i=0;i<data.length;i++)pixels[4*i+3]=Math.max(0,Math.min(255,Math.round((data[i]-6)*1.53)));
    await sharp(pixels,{raw:{width:info.width,height:info.height,channels:4}}).png({palette:true}).toFile(path.join(dir,'Strokes.png'));
}
(process.argv[2]?textures(process.argv[2]):Promise.all(parts.map(weapon))).catch(e=>{console.error(e);process.exitCode=1});
