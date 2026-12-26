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
  ['HazelBoar',78,true],
  ['OrchidBlade',67,true],
  ['DuneRoller',74,true],
  ['SnowLynx',77,true],
  ['ReefPorter',64,true],
  ['GeodeMole',59,true],
  ['MycelBell',56,false],
  ['CoalDrake',84,true],
  ['PrismHart',68,true],
  ['GloomLamprey',72,false],
  ['VeinSpinner',69,true],
  ['VaultBow',60,true,238],
  ['StormFalcon',76,false],
  ['KeyMarten',68,true],
  ['SunProwler',82,true],
  ['DeckGunner',64,true],
  ['TrenchSquid',66,false],
  ['PostKoi',80,false],
]
function frame(source,index,cut,grid){
  const {width:w,height:h,data}=source
  const [cols,rows]=grid
  const row=Math.floor(index/cols), col=index%cols
  const [lx,rx]=[col,col+1].map(i=>Math.round(w*i/cols)+(grid[2]?.[row+':'+i]??0))
  const [ty,by]=[row,row+1].map(i=>Math.round(h*i/rows)+(grid[3]?.[i]??0))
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
function copy(source,f,cut,target,w,h,x0,y0){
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
    target.data.set([Math.round(r/n),Math.round(g/n),Math.round(b/n),Math.min(255,Math.round(coverage*340))],4*((y+y0)*target.width+x+x0))
  }
}
// Per-sheet gutter offsets are in pixels. Preserve an extended blade or
// wing tip even when it crosses the mathematical center between columns.
const grids={
  OrchidBlade:[4,3,{'2:3':8}],
  MycelBell:[4,3,{}, {1:-12}],
  StormFalcon:[4,3,{}, {1:40}],
  WildAmmo:[3,2,{'0:1':-31}]
}
for(const [name,width,ground,cut=135] of artwork){
  if(process.argv.length>2&&!process.argv.includes(name))continue
  const source=PNG.sync.read(fs.readFileSync(path.join(__dirname,'Art',name+'.png')))
  // The arbalist's pale matte also fills the gaps between the cape and legs.
  // Key it before measuring silhouettes, keeping the warm metal highlights.
  if(name==='VaultBow'){
    const {data}=source
    for(let i=0;i<data.length;i+=4){
      const min=Math.min(data[i],data[i+1],data[i+2])
      if(min>=200&&Math.max(data[i],data[i+1],data[i+2])-min<24)data[i+3]=0
    }
  }
  const target=new PNG({width:W,height:H*12})
  console.log(name)
  const frames=Array.from({length:12},(_,i)=>frame(source,i,cut,grids[name]??[4,3]))
  const ratio=Math.min(width/Math.max(...frames.slice(0,4).map(f=>f.w)),
    (W-6)/Math.max(...frames.map(f=>f.w)),(H-10)/Math.max(...frames.map(f=>f.h)))
  console.log(frames.map(f=>Math.round(f.w*ratio)+'x'+Math.round(f.h*ratio)).join(' '))
  for(const [i,f] of frames.entries()){
    const w=Math.round(f.w*ratio),h=Math.round(f.h*ratio)
    const x0=Math.round((W-w)/2), y0=i*H+(ground?H-6-h:Math.round((H-h)/2))
    copy(source,f,cut,target,w,h,x0,y0)
  }
  fs.writeFileSync(path.join(__dirname,'../../Aftertides/Assets/Othersea',name+'.png'),PNG.sync.write(target))
}

if(process.argv.length==2||process.argv.includes('WildAmmo')){
  const source=PNG.sync.read(fs.readFileSync(path.join(__dirname,'Art/WildAmmo.png')))
  for(const [i,[name,size]] of [['ReefPearl',14],['LavaSeed',26],['SilkPod',16],['CryptBolt',28],['DeckShot',24],['SquidInk',20]].entries()){
    const f=frame(source,i,135,grids.WildAmmo)
    const ratio=size/Math.max(f.w,f.h)
    const w=Math.round(f.w*ratio), h=Math.round(f.h*ratio)
    const target=new PNG({width:w,height:h})
    copy(source,f,135,target,w,h,0,0)
    fs.writeFileSync(path.join(__dirname,'../../Aftertides/Assets/Othersea',name+'.png'),PNG.sync.write(target))
  }
}
