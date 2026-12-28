// Import the four monochrome ImageGen studies as a *material atlas*. The
// runtime shader and animated meshes own lighting, distortion and coverage.
// All coordinates in overtones.py are relative to this unscaled source.
const path=require('node:path');
const sharp=require('sharp');
const ramps=[
    [0x100b30,0x502e98,0x8662e5,0x31d6ed,0xebffff],
    [0x430a16,0xce220b,0xff740d,0xffca4a,0xfffeed],
    [0x192248,0x9b5b22,0xe49737,0xffde86,0xfdffff],
    [0x230f24,0x653033,0xc7794d,0xfad18b,0xffffe9],
].map(r=>r.map(c=>[c>>16,c>>8&255,c&255]));
async function main(){
  const {data,info:{width:w,height:h}}=await sharp(path.join(__dirname,'Art/Overtones.png'))
    .greyscale().raw().toBuffer({resolveWithObject:true});
  if(w!==1254 || h!==1254)throw Error('Re-register the plate UVs before replacing the study.');
  const rgba=Buffer.alloc(w*h*4);
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    const i=y*w+x, k=(x>=w/2?1:0)+(y>=h/2?2:0);
    const intensity=data[i],level=Math.min(4,Math.max(0,(intensity-15)/56));
    const p=Math.min(3,Math.floor(level)),q=level-p;
    for(let c=0;c<3;c++)
      rgba[4*i+c]=Math.round(ramps[k][p][c]*(1-q)+ramps[k][p+1][c]*q);
    // Keep the black pupil and deep fissures opaque. Outside each piece
    // only edge coverage survives, so a dark plate never draws a square.
    const body=k===0?Math.hypot(x-311,y-304)<223:k===1 && Math.hypot(x-941,y-304)<191;
    rgba[4*i+3]=body?255:Math.min(255,Math.max(0,(intensity-21)*10));
  }
  await sharp(rgba,{raw:{width:w,height:h,channels:4}}).resize(768,768)
    .png({compressionLevel:9}).toFile(process.argv[2]);
}
main().catch(e=>{console.error(e);process.exitCode=1});
