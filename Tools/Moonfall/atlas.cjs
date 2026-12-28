// Pack the layered ImageGen masters for point-sampled, articulated animation.
const fs=require("node:fs"), path=require("node:path"), {PNG}=require("pngjs")
const dest=path.resolve(__dirname,"../../Aftertides/Assets/Moonfall")
fs.mkdirSync(dest,{recursive:true})
const read=name=>PNG.sync.read(fs.readFileSync(path.join(__dirname,"Art",name+".png")))
const write=(name,p)=>fs.writeFileSync(path.join(dest,name+".png"),PNG.sync.write(p))
function sample(im,x,y,w,h,width,height){
    const out=new PNG({width,height})
    for(let j=0;j<height;j++)for(let i=0;i<width;i++){
        // Supersample with a narrow tent to keep the sprite outlines at 1:1.
        const sum=[0,0,0]
        let alpha=0
        for(let b=-3;b<=3;b++)for(let a=-3;a<=3;a++){
            const f=(4-Math.abs(a))*(4-Math.abs(b))
            const k=4*(Math.floor(x+(i+.5+a/6)*w/width)+im.width*Math.floor(y+(j+.5+b/6)*h/height))
            if(k<0||k+3>=im.data.length)continue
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
const crab=read("Breaker"), relic=read("Relics")
write("Shell",sample(crab,0,46,638,407,124,80))
write("Palm",sample(crab,640,94,607,325,90,48))
write("Thumb",sample(crab,17,506,568,309,65,35))
write("Joint",sample(crab,620,522,629,272,62,27))
write("Foot",sample(crab,45,886,532,304,56,32))
write("Shard",sample(crab,675,932,538,209,32,12))
write("SplitBell",sample(relic,65,8,546,614,34,38))
write("VeinCompass",sample(relic,655,23,533,580,34,36))
write("Cache",sample(relic,0,737,635,453,44,31))
write("Moon",sample(relic,635,631,612,615,40,40))
// The horizon is made from two independent pieces of the actual moon master.
// Follow the irregular mineral fault. Retain some of the dark cleft on both
// sides, with a separate transmissive strip to catch light from behind.
const orb=sample(relic,634,634,620,620,384,384)
const points=[[0,356],[68,318],[88,285],[107,269],[122,264],[153,239],
    [165,223],[176,201],[184,187],[215,186],[232,185],[242,174],[252,152],
    [278,136],[293,116],[303,105],[310,81],[329,63],[376,18],[384,0]]
const plates=Array.from({length:3},()=>new PNG({width:384,height:384}))
for(let y=0;y<384;y++)for(let x=0;x<384;x++){
    const j=points.findIndex(([a])=>a>x)
    const [x0,y0]=points[j-1],[x1,y1]=points[j]
    const d=y-y0-(y1-y0)*(x-x0)/(x1-x0)
    const k=(x+y*384)*4
    if(!orb.data[k+3])continue
    if(y>=370||x>=373)continue
    const half=plates[d<0?0:1].data
    const strip=plates[2].data
    for(let c=0;c<4;c++)half[k+c]=orb.data[k+c]
    // Haze obscures the lower rim where the treetops cross the disk.
    const mist=Math.max(0,(y-196)/174)
    half[k+3]=Math.round(half[k+3]*(1-.83*mist*mist))
    const glow=Math.min(1,Math.max(0,(211-orb.data[k])/160))*Math.exp(-Math.abs(d)/9)
    strip[k]=136;strip[k+1]=240;strip[k+2]=255;strip[k+3]=Math.round(255*glow*(1-.78*mist*mist))
}
plates.forEach((p,j)=>write(["Crown","Basin","Fault"][j],p))
const rim=PNG.sync.read(fs.readFileSync(path.join(dest,"Shell.png")))
for(let y=rim.height-1;y>=0;y--)for(let x=0;x<rim.width;x++){
    const k=4*(y*rim.width+x),p=rim.data
    if(!p[k+3])continue
    const edge=y<2||!p[k-8*rim.width+3]
    const strength=edge?1:Math.max(0,(p[k+2]-60)/220)
    p[k]=120;p[k+1]=231;p[k+2]=255;p[k+3]=Math.round(248*strength)
}
write("Rime",rim)
