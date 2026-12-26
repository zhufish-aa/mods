// Convert luminance to coverage in the grayscale ImageGen source. The UVs
// stay inside the gutters. This lets the same mask carry dark and lit paint.
const sharp = require('sharp');
const path = require('node:path');
async function extract(folder) {
    const {data,info}=await sharp(path.join(__dirname,'Veins.png')).greyscale().raw().toBuffer({resolveWithObject:true});
    const {width,height}=info;
    const coverage=data.map(v=>Math.round(255*Math.pow(Math.max(0,v-5)/250,.72)));
    await sharp({create:{width,height,channels:3,background:'white'}})
        .joinChannel(coverage,{raw:{width,height,channels:1}}).png().toFile(path.join(folder,'Veins.png'));
    await sharp(path.join(__dirname,'Armory.png')).extract({left:0,top:968,width:1024,height:310})
        .resize({width:184}).png().toFile(path.join(folder,'Kunai.png'));
}
extract(process.argv[2]).catch(e=>{console.error(e);process.exitCode=1;});
