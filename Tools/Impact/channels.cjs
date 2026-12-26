const sharp=require('sharp'), path=require('node:path');
async function exportMasks(dir){
    const {data,info}=await sharp(path.join(__dirname,'Fibers.png')).greyscale().raw().toBuffer({resolveWithObject:true});
    const {width,height}=info;
    const alpha=data.map(v=>Math.round(255*Math.pow(Math.max(0,v-6)/249,.72)));
    await sharp({create:{width,height,channels:3,background:'white'}})
        .joinChannel(alpha,{raw:{width,height,channels:1}}).png().toFile(path.join(dir,'Fibers.png'));
    for(const [name,left,top,w,h,size] of [['Fist',243,381,462,246,182],['Sword',0,1216,1024,306,316]]){
        await sharp(path.join(__dirname,'Armory.png')).extract({left,top,width:w,height:h})
            .resize({width:size}).png().toFile(path.join(dir,name+'.png'));
    }
}
exportMasks(process.argv[2]).catch(e=>{console.error(e);process.exitCode=1;});
