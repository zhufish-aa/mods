// Original ImageGen atlas. Map each grip to (30,36) and each working end to x=93.
// Crop the shorter gauntlet separately to avoid scaling it as a two handed weapon.
const sharp=require('sharp'), path=require('node:path');
const src=path.join(__dirname,'Armory.png');
const out=path.resolve(__dirname,'../../Aftertides/Assets/Armory/Weapons');
const background={r:0,g:0,b:0,alpha:0};
async function weapon([key,y,bottom,x,right,hand,axis,end]) {
    const part=()=>sharp(src).extract({left:x,top:y,width:right-x,height:bottom-y});
    const scale=63/(end-hand);
    const held=await part().resize({width:Math.round((right-x)*scale)}).png().toBuffer();
    await sharp({create:{width:128,height:72,channels:4,background}})
        .composite([{input:held,left:30-Math.round((hand-x)*scale),top:36-Math.round((axis-y)*scale)}])
        .png().toFile(path.join(out,key+'Held.png'));
    const tilt=await part().rotate(-45,{background}).png().toBuffer();
    const icon=await sharp(tilt).trim({threshold:30}).png().toBuffer();
    await sharp(icon).resize(52,52,{fit:'contain',background}).png().toFile(path.join(out,key+'.png'));
}
Promise.all([
    ['IvoryKey',0,364,0,1024,169,181,900],
    ['NectarMoth',374,646,230,719,367,504,691],
    ['CloudMail',660,950,0,1024,268,836,1012],
    ['UndertoneJar',950,1195,0,1024,154,1085,1009],
    ['MidnightRain',1195,1536,0,1024,143,1368,1005],
].map(weapon)).catch(e=>{console.error(e);process.exitCode=1;});
