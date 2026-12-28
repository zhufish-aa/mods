// Lantern.png is the untouched ImageGen source. Bake the chroma matte BEFORE
// integrating into pixel cells, so green never leaks through the fin fringe.
const {PNG}=require('pngjs'), fs=require('fs'), path=require('path');
const src=PNG.sync.read(fs.readFileSync(path.join(__dirname,'Lantern.png')));
const out=path.resolve(__dirname,'../../Aftertides/Assets/Whalesong');
fs.mkdirSync(out,{recursive:true});
const cut=[[0,253],[20,251],[61,252],[79,256],[122,255],[182,254],[218,251],[233,250],[251,255],[272,262],[308,263],[326,258],[316,272],[303,284],[295,297],[275,319],[260,340]];
function jaw(x,y){
  let inside=false;
  for(let i=1;i<cut.length;i++){
    const [l,t]=cut[i-1],[r,b]=cut[i];
    if((t>y)!=(b>y)&&x<l+(r-l)*(y-t)/(b-t))inside=!inside;
  }
  return x<326 && y>=250 && inside;
}
function part(name,l,t,w,h,s,keep=()=>true){
  const p=new PNG({width:w,height:h});
  for(let y=0;y<h;y++)for(let x=0;x<w;x++){
    let a=0,r=0,g=0,b=0;
    for(let i=0;i<s;i++)for(let j=0;j<s;j++){
      const u=l+s*x+i,v=t+s*y+j;
      if(!keep(u,v)||u<0||v<0||u>=src.width||v>=src.height)continue;
      const k=4*(u+v*src.width);
      const R=src.data[k],G=src.data[k+1],B=src.data[k+2];
      const excess=G-Math.max(R,B);
      if(excess>91)continue;
      a++;r+=R;g+=Math.min(G,Math.max(R,B)+4);b+=B;
    }
    if(a<s*s*.31)continue;
    const k=4*(x+y*w);
    p.data.set([r/a,g/a,b/a,Math.min(255,a*315/(s*s))],k);
  }
  fs.writeFileSync(path.join(out,name+'.png'),PNG.sync.write(p));
}
part('Moray',0,0,543,86,4,(x,y)=>!jaw(x,y));
part('Jaw',0,244,85,22,4,jaw);
part('Lantern',177,370,24,40,8);
part('Fry',490,439,38,23,10);
part('Horn',946,411,49,22,13);
part('Heart',1722,366,26,36,10);
part('Spark',195,520,16,17,10);
