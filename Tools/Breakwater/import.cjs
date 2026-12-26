// Native pixels on the ImageGen source. Rect, grip, working point (tip,
// bolt exit or arrow rest), then the original item key for save compatibility.
const sharp = require("sharp"), path = require("node:path"), fs = require("node:fs");
const source = path.join(__dirname,"Weapons.png");
const output = path.resolve(__dirname,"../../Aftertides/Assets/Armory/Weapons");
const background = {r:0,g:0,b:0,alpha:0};
const pieces = [
    [[0,0,1024,287], [153,138],[1013,137],"WhalebinderBlade"],
    [[40,314,942,175],[510,400],[972,400],"BellHorn"],
    [[0,514,1024,226],[271,634],[1011,634],"WhalebinderBook"],
    [[53,748,911,291],[371,935],[948,858],"SeedKite"],
    [[427,1045,177,488],[535,1279],[731,1279],"WellBow"]
];
async function region(rect) {
    const [left,top,width,height] = rect;
    return sharp(source).extract({left,top,width,height}).png().toBuffer();
}
async function install(){
    for(const [rect,[gx,gy],[tx,ty],key] of pieces) {
        const part=await region(rect);
        const [x,y,w,h]=rect;
        const scale=94/Math.hypot(tx-gx,ty-gy), a=Math.atan2(gy-ty,tx-gx);
        const dx=(gx-x-w/2)*scale,dy=(gy-y-h/2)*scale;
        const resized=await sharp(part).resize(Math.round(w*scale)).png().toBuffer();
        const {data,info}=await sharp(resized).rotate(180*a/Math.PI,{background}).png().toBuffer({resolveWithObject:true});
        const left=128-Math.round(info.width/2+dx*Math.cos(a)-dy*Math.sin(a));
        const top=128-Math.round(info.height/2+dx*Math.sin(a)+dy*Math.cos(a));
        await sharp({create:{width:256,height:256,channels:4,background}})
            .composite([{input:data,left,top}]).png().toFile(path.join(output,key+'Held.png'));
        const icon=await sharp(part).rotate(-45,{background}).trim({threshold:36}).png().toBuffer();
        const file=path.join(output,key+'.png');
        await sharp(icon).resize(52,52,{fit:'contain',background}).png().toFile(file);
        if(key==='BellHorn'||key==='WellBow')fs.copyFileSync(file,path.resolve(output,'../../Gear',key+'.png'));
    }
}
async function textures(dir){
    await sharp(path.join(__dirname,'Refraction.png')).resize(768).png().toFile(path.join(dir,'Refraction.png'));
    await sharp(await region(pieces[1][0])).resize(232).png().toFile(path.join(dir,'Falx.png'));
    for(const [batch,name] of [['Jet','Veins'],['Impact','Fibers']]){
        const {data,info}=await sharp(path.join(__dirname,'..',batch,name+'.png'))
            .greyscale().resize(768,768).raw().toBuffer({resolveWithObject:true});
        const alpha=data.map(v=>Math.round(255*Math.pow(Math.max(0,v-6)/249,.75)));
        const {width,height}=info;
        await sharp({create:{width,height,channels:3,background:'white'}})
            .joinChannel(alpha,{raw:{width,height,channels:1}})
            .png({palette:true}).toFile(path.join(dir,name+'.png'));
    }
}
(process.argv[2]?textures(process.argv[2]):install()).catch(e=>{console.error(e);process.exitCode=1});
