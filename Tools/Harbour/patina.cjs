// Original ImageGen greyscale masks from the working art library. Four
// 768 x 120 patches with four transparent texels above and below each.
// A single small local atlas keeps the editable pack self-contained.
const sharp = require('sharp');
const path = require('node:path');

async function collect(out) {
    const rows=[
        ['Surge/Surface',.313,.479], // crystal faces
        ['Surge/Surface',.519,.711], // pressure smoke
        ['Undertow/Brushes',.299,.452], // transmitted light
        ['Undertow/Brushes',.532,.702] // hot gases
    ];
    const parts=await Promise.all(rows.map(async ([key,from,to],i)=>{
        const art=sharp(path.join(__dirname,'..',key+'.png'));
        const {width,height}=await art.metadata();
        const top=Math.round(height*from);
        const input=await art.extract({left:0,width,top,height:Math.round(height*to)-top})
            .resize(768,120,{fit:'fill'}).png().toBuffer();
        return {input,left:0,top:128*i+4};
    }));
    await sharp({create:{width:768,height:512,channels:4,background:{r:0,g:0,b:0,alpha:0}}})
        .composite(parts).png({compressionLevel:9}).toFile(out);
}
collect(process.argv[2]).catch(err=>{console.error(err);process.exitCode=1;});
