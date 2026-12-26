// Run "node Tools/Othersea/atlas.cjs" with pngjs installed. The ImageGen
// sheets in Art are the masters. No runtime generation or model dependency.
const fs=require('node:fs'), path=require('node:path'), {PNG}=require('pngjs')
const W=112,H=88
// name, reference width at game scale, foot or center pivot, alpha test
const artwork=[
  ['MossCrown',49,true,234],
  ['AmberSting',68,true],
  ['HoarfrostOwl',78,false],
  ['MirrorMoth',68,false],
  ['Bellcap',48,true],
  ['BriarHound',78,true],
  ['KilnWarden',58,false],
  ['TideFang',83,false],
]
function frame(source,index,cut){
  const {width:w,height:h,data}=source
  const lx=Math.round(index%4*w/4),rx=Math.round((index%4+1)*w/4)
  const ty=Math.round(Math.floor(index/4)*h/3),by=Math.round((Math.floor(index/4)+1)*h/3)
  let x0=rx,x1=0,y0=by,y1=0
  const alpha=(x,y)=>data[4*(y*w+x)+3]>=cut
  for(let y=ty;y<by;y++)for(let x=lx;x<rx;x++){
    if(!alpha(x,y))continue
    x0=Math.min(x,x0);x1=Math.max(x+1,x1)
    y0=Math.min(y,y0);y1=Math.max(y+1,y1)
  }
  if(x0>=x1||y0>=y1)throw Error('Missing frame '+index)
  // An eel's tail can end on the very first pixel of the cell. It is
  // clipped only if the silhouette continues across the dividing line.
  for(const x of [lx,rx])for(let y=y0;y<y1;y++){
    if(x>0&&x<w&&alpha(x-1,y)&&alpha(x,y))throw Error('Crossed column at frame '+index)
  }
  for(const y of [ty,by])for(let x=x0;x<x1;x++){
    if(y>0&&y<h&&alpha(x,y-1)&&alpha(x,y))throw Error('Crossed row at frame '+index)
  }
  return {x:x0,y:y0,w:x1-x0,h:y1-y0}
}
for(const [name,width,ground,cut=135] of artwork){
  if(process.argv.length>2&&!process.argv.includes(name))continue
  const source=PNG.sync.read(fs.readFileSync(path.join(__dirname,'Art',name+'.png')))
  const target=new PNG({width:W,height:H*12})
  console.log(name)
  const frames=Array.from({length:12},(_,i)=>frame(source,i,cut))
  const ratio=Math.min(width/Math.max(...frames.slice(0,4).map(f=>f.w)),
    (W-6)/Math.max(...frames.map(f=>f.w)),(H-10)/Math.max(...frames.map(f=>f.h)))
  console.log(frames.map(f=>Math.round(f.w*ratio)+'x'+Math.round(f.h*ratio)).join(' '))
  for(const [i,f] of frames.entries()){
    const w=Math.round(f.w*ratio),h=Math.round(f.h*ratio)
    const x0=Math.round((W-w)/2), y0=i*H+(ground?H-6-h:Math.round((H-h)/2))
    // Resample coverage and premultiplied RGB together. Transparent padding
    // never contributes color to a dark outline or a small moving detail.
    for(let y=0;y<h;y++)for(let x=0;x<w;x++){
      let r=0,g=0,b=0,n=0
      const u=Math.round(x*f.w/w),v=Math.round(y*f.h/h)
      const endX=Math.round((x+1)*f.w/w),endY=Math.round((y+1)*f.h/h)
      for(let a=u;a<endX;a++)for(let d=v;d<endY;d++){
        const k=4*((f.y+d)*source.width+f.x+a)
        const {data}=source
        if(data[k+3]<cut)continue
        r+=data[k];g+=data[k+1];b+=data[k+2];n++
      }
      const coverage=n/((endX-u)*(endY-v))
      if(coverage<.22)continue
      target.data.set([Math.round(r/n),Math.round(g/n),Math.round(b/n),Math.min(255,Math.round(coverage*340))],4*((y+y0)*W+x+x0))
    }
  }
  fs.writeFileSync(path.join(__dirname,'../../Aftertides/Assets/Othersea',name+'.png'),PNG.sync.write(target))
}
