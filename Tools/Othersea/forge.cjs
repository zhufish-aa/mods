// Pack the two ImageGen masters into straight-alpha tML item and tile atlases.
// Run with pngjs. Four columns of furniture need two transparent gutter pixels.
const fs=require("node:fs"), path=require("node:path"), {PNG}=require("pngjs")
const dest=path.resolve(__dirname,"../../Aftertides/Assets/Othersea/Forge")
fs.mkdirSync(dest,{recursive:true})
const read=name=>PNG.sync.read(fs.readFileSync(path.join(__dirname,"Art",name+".png")))
const write=(name,p)=>fs.writeFileSync(path.join(dest,name+".png"),PNG.sync.write(p))
const sheet=read("TwinFires"), rock=read("FossilSeam")
function sample(im,x,y,w,h,width,height){
    const out=new PNG({width,height})
    for(let j=0;j<height;j++)for(let i=0;i<width;i++){
        // Supersample with a narrow tent to keep the sprite outlines at 1:1.
        const sum=[0,0,0]
        let alpha=0
        for(let b=-3;b<=3;b++)for(let a=-3;a<=3;a++){
            const f=(4-Math.abs(a))*(4-Math.abs(b))
            const k=4*(Math.floor(x+(i+.5+a/6)*w/width)+im.width*Math.floor(y+(j+.5+b/6)*h/height))
            const weight=im.data[k+3]*f
            alpha+=weight
            for(let c=0;c<3;c++)sum[c]+=im.data[k+c]*weight
        }
        const k=4*(i+j*width)
        if(alpha<65*256)continue
        for(let c=0;c<3;c++)out.data[k+c]=Math.min(255,Math.round(sum[c]/alpha*1.06))
        out.data[k+3]=255
    }
    return out
}
write("MirrorDust",sample(sheet,715,175,450,343,32,24))
write("PhosphorSac",sample(sheet,159,663,322,529,21,34))
write("AbyssalMarrow",sample(sheet,656,657,564,533,34,32))
write("MirrorForge",sample(sheet,43,111,546,494,40,36))
const vein=sample(rock,0,0,rock.width,rock.height,128,128)
write("MarrowVein",vein)
const fire=sample(sheet,43,111,546,494,64,48)
const tile=new PNG({width:72,height:54})
for(let i=0;i<4;i++)for(let j=0;j<3;j++)
    PNG.bitblt(fire,tile,i*16,j*16,16,16,i*18,j*18)
write("MirrorForgeTile",tile)
// Keep the gold core, the ivory edge and a narrow shadow. Let the in-game
// rock or lit masonry show through the blue stone of the opaque fallback.
for(let k=0;k<vein.data.length;k+=4){
    const p=vein.data
    const warmth=Math.max(0,Math.min(1,(p[k]-p[k+2]+22)/48))
    p[k+3]=Math.round(240*warmth)
}
write("Inlay",vein)
