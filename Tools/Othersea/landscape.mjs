// Original tile and vegetation artwork. No inputs. Run node Tools/Othersea/landscape.mjs.
// All drawing uses one sample per two physical pixels, including the item icons.
import {writeFileSync} from 'node:fs'
import {deflateSync} from 'node:zlib'
const out=new URL('../../Aftertides/Assets/Othersea/',import.meta.url)
let seed=7115418
const rnd=()=>((seed=(1664525*seed+1013904223)>>>0)/4294967296)
const {abs,floor,round,sin,cos,max,min,hypot,PI}=Math
const roll=(a,b)=>a+floor(rnd()*(b-a+1))
const pick=a=>a[roll(0,a.length-1)]
const clamp=(i,a,b)=>min(b,max(a,i))
const pal=s=>s.split(' ').map(c=>parseInt(c,16))
const word=v=>{let b=Buffer.alloc(4);b.writeUInt32BE(v>>>0);return b}
function chunk(type,data){
  let body=Buffer.concat([Buffer.from(type),data]),crc=-1
  for(let b of body){crc^=b;for(let k=0;k<8;k++)crc=(crc>>>1)^((crc&1)?0xedb88320:0)}
  return Buffer.concat([word(data.length),body,word(~crc)])
}
function raster(w,h){
  let tex=new Int32Array(w*h).fill(-1)
  const dot=(x,y,c)=>{x=round(x);y=round(y);if(x>=0&&x<w&&y>=0&&y<h)tex[x+y*w]=c}
  const value=(x,y)=>tex[x+y*w]
  function oval(x,y,a,b,c,ragged=0){
    for(let v=-b;v<=b;v++)for(let u=-a;u<=a;u++)
      if((u/a)**2+(v/b)**2<=1+ragged*(rnd()-.5))dot(x+u,y+v,c)
  }
  function stroke(x,y,u,v,c,d=0){
    let n=max(1,round(hypot(u-x,v-y)))
    for(let k=0;k<=n;k++) {
      let a=x+(u-x)*k/n,b=y+(v-y)*k/n
      if(d>0)oval(a,b,d,d,c);else dot(a,b,c)
    }
  }
  function save(name){
    let lines=Buffer.alloc(h*2*(w*8+1))
    for(let y=0;y<h*2;y++)for(let x=0;x<w*2;x++){
      let c=value(x>>1,y>>1)
      if(c>=0)lines.writeUInt32BE(((c<<8)|255)>>>0,y*(w*8+1)+x*4+1)
    }
    writeFileSync(new URL(name+'.png',out),Buffer.concat([Buffer.from('89504e470d0a1a0a','hex'),
      chunk('IHDR',Buffer.concat([word(w*2),word(h*2),Buffer.from([8,6,0,0,0])])),
      chunk('IDAT',deflateSync(lines,{level:9})),chunk('IEND',Buffer.alloc(0))]))
  }
  return {tex,w,h,dot,stroke,oval,value,save}
}
// A surface row, underside row and vertical edges follow each 16x8 interior.
const clay=pal('472d36 71453c 966148 ab7450 c88d56 dda864 ffca81')
const moss=pal('2c2431 4c342c 69452e 855534 a06f3e bc8b52 e1b574')
const sand=pal('88492d b87536 ce9046 dca34f eab460 f3cb73 ffe69c')
const red=pal('56333c 88473c a8563d bd6a43 d47b4b e59556 ffc179')
const ice=pal('233e66 356086 4684a8 61a1b9 84c4cd a2e2df e4fff6')
const snow=pal('466ca6 6e97cd 90b6df a6c8ea bbdff7 d2efff fffdf6')
const shale=pal('3e3446 594651 705861 8b6e67 a8877a c4a485 e3c391')
const rock=pal('302c47 504656 615a66 777280 928a96 bab1bc c8c3cb')
const fire=pal('402434 783335 ad4823 e0691d f9a024 fadd62 fffecd')
const jade=pal('0e3547 0e5c68 0c8980 0fc89a 61f8bf c1faaf f8ffe2')
const pigment={
  1:['392a33 553137 744337 905738 ab693d c58a49 e4b162','202931 352f2b 594130 725035 865734 9c7741 b8945b'],
  5:['543646 754853 975c49 ad6d51 c68a5a e3b076 f1d595','855341 b68052 ce9964 e1b57a e9cb94 ffe1a7 fff3ca'],
  6:['352f43 50404a 68555a 826960 967b6f b4957a d6b497','15273b 26394b 354c57 536669 657c72 85aa85 c1edb3'],
  7:['302237 463251 574567 71546f 896b80 a89198 d1a997','112043 152962 243e8b 2851a4 397dcc 36c2f4 97ffe5'],
  8:['281e2f 392735 4c343e 5a4045 724c4f 905951 c5805d','201829 311b2b 4d2232 6a2e36 8a3032 df491f ffaa32'],
  9:['664c66 78576c 986c7c b2838d c79b9e dab5a8 fddebb','413e7d 605c9e 898cc8 a6afe0 bbd8e2 e3c9f9 fff8fc'],
  10:['291e35 42334c 56415a 6b4b64 845379 a7687d dc8f83','221944 382465 513682 694895 985ac0 b884f3 edbeff'],
  11:['462234 5f353a 864942 995343 b56755 d08c63 f8b67e','391433 651e36 97253a b82f44 cd434d f06764 ffb890'],
  12:['31263d 4d3c53 604e65 756274 8a7480 a38d91 cab3a2','192448 243563 344c80 47659d 5f88b5 7da9c7 b4d3e3'],
  13:['41435e 555872 726e86 89879a a29dab bcb1b1 d4c9bd','647ac5 819bda 9dbce7 b1d8f6 d3eaff ecf7ff fffaff'],
  14:['38262c 563839 664436 805444 9a6b4a b48159 d7a771','4a2732 6e3b2c 93522c b97534 cb8b43 edb854 ffd477'],
  15:['36263a 5a3435 793d34 934d37 ac6242 c9834a e7a951','4f2736 7b3729 a95428 c76e2e e69339 f3b745 ffe77c']
}
// The strata are continuous across tile boundaries. Each material has a
// distinct construction underneath its exposed edge, including player builds.
function etch(b,l,p,put,dot){
  if(!pigment[b])return
  const prev=seed
  seed=10717+b*179+l*47
  if([12,14,15].includes(b))for(let y=0;y<64;y++)for(let x=0;x<128;x++){
    let dy=y%8,dx=(x+8*(y>>3))%16,k=3,t=rnd()
    if(b===14){
      dx=(x+16*(y>>3))%32
      let grain=sin(.19635*x+1.5*sin(y*.7854))*1.8
      k=floor(3.2+cos((dy+grain)*2.5)+t)
      if(!l&&t<.15)k=1
    }else{
      if(t<.12)k--
      if((dx===1||dy===1)&&t<.84)k=4
      if(b===15&&l&&dy===4&&dx>4&&dx<12&&y%16===4)k=5
      if(b===12&&l&&dx+dy===12&&t<.75)k=4
    }
    if(!dx||!dy)k=0
    else if(dx===(b===14?31:15)||dy===7)k=1
    if(!l&&t<.09)k=max(0,k-2)
    dot(x,y,p[k])
  }
  if(b===13&&l)for(let y=0;y<64;y++)for(let x=0;x<128;x++){
    let a=x*PI/64,z=y*PI/32,t=sin(4*z+1.6*sin(3*a)+.6*cos(8*a+z))+sin(3*z+a+cos(4*a))
    dot(x,y,p[clamp(round(4+t*.91+.26*rnd()),1,6)])
  }
  if(b===5&&l)for(let i=0;i<46;i++){
    let x=roll(0,127),y=roll(0,63),c=pick([0xffede9,0xfaa486,0x98bbac])
    for(let k=-2;k<3;k++){
      put(x+k,y-round(cos(k*.6)),c)
      put(x+k,y+1,p[2])
    }
    put(x,y,p[6])
  }
  if(b===15&&l||b===12&&l){
    for(let y=0;y<64;y+=16)for(let x=(y%32)+8;x<128;x+=32)
      for(let a=-2;a<=2;a++)for(let j=-2;j<=2;j++){
        let d=abs(a)+abs(j)
        if(d<=2)put(x+a,y+4+j,d===2?b===15?0xffca64:0xe1ae6b:d===1?b===15?0x108e87:0x1b426b:p[5])
      }
  }
  if([1,6,7,8,9,10,11].includes(b)||!l&&b>=12){
    for(let n=0;n<(b===7?35:13);n++){
      let a=roll(0,127),z=roll(0,63),s=pick([-1,1]),size=roll(6,17)
      let c=b===8&&l?0xff601f:b===7&&l?0x46bfff:b===6&&l?0x508354:b===9&&l?0xe6c6ff:p[1]
      for(let k=0;k<size;k++){
        let x=a+round(1.4*sin(k*.46))+floor(k*.48*s),y=z+k
        if(b===11){x=a+s*k;y=z+round(1.6*cos(k*.31))}
        if(k<size*.82)put(x-1,y,p[4])
        put(x,y,c)
        if(k===4||k===11){
          for(let f=0;f<5;f++)put(x-s*f,y+round(f*.7),c)
          if(b===8&&l)put(x,y,0xffc545)
          if(b===10||b===7||b===11)for(let j=1;j<4;j++)put(x+j*s,y-j,p[5])
        }
      }
    }
  }
  if(b===9||b===7||b===6&&l||b===10&&l){
    for(let i=0;i<30;i++){
      let x=roll(0,127),y=roll(0,63),r=b===9?roll(2,4):roll(1,2)
      for(let u=-r;u<=r;u++)for(let v=-r;v<=r;v++)
        if(abs(v)+abs(u)*1.3<=r)put(x+u,y+v,u<0?p[3]:u+v<0?p[6]:p[5])
    }
  }
  if(b===1||b===13&&!l)for(let n=0;n<46;n++){
    let x=roll(0,127),y=roll(0,63)
    put(x-1,y,p[2]);put(x,y-1,p[5]);put(x,y,p[4]);put(x+1,y,p[1])
  }
  seed=prev
}
const extra=['5c4668 6599c6','823f37 d25837','91547d d98aca','603455 8961b7','9b4950 d14650','646483 898bad','85a7bc e1eaf2','87584b cb8c4d','924740 df7644']
function tint(c,t){return [16,8,0].reduce((s,n)=>s+(clamp(round(((c>>>n)&255)*t),0,255)<<n),0)}
function palette(b,l){
  if(pigment[b])return pal(pigment[b][l])
  if(b<=2)return l?moss:clay
  if(b===3||b===5)return l?sand:red
  if(b===4)return l?snow:ice
  if(b===6)return l?rock:shale
  if(b===16)return l?jade:fire
  const c=pal(extra[b-7])[l]
  return [.42,.62,.78,.9,1,1.14,1.32].map(f=>tint(c,f))
}
const atlas=raster(256,16*96)
function field(b,l){
  const p=palette(b,l),tree=b<=2, beach=b===3||b===5, glacier=b===4, ore=b===16
  const {tex,dot,value}=raster(128,96)
  const put=(x,y,c)=>dot((round(x)+256)%128,(round(y)+128)%64,c)
  // Tiling, jittered rock facets. Wind flattens strata. Ice has long slanted cleavage.
  let nx=glacier?7:beach?5:tree?12:8,ny=glacier?4:beach?8:tree?9:6
  let sites=Array.from({length:nx*ny},()=>[rnd()*.8+.1,rnd()*.8+.1,roll(0,2)])
  for(let y=0;y<64;y++)for(let x=0;x<128;x++){
    let u=x*.049087,v=y*.098175,t=rnd(),k=3
    if(ore){k=t<.27?0:1}
    else if(l&&beach){
      let dune=sin(3*v+sin(u*2)*.9),s=cos(5*u-7*v+1.18*sin(3*u+v))
      k=clamp(round(3.5+.4*dune+.35*s+1.3*(t-.5)),2,5)
      if(t>.977)k=1
    }else if(l&&glacier){
      let bank=sin(1*v+.8*sin(2*u)+.5*sin(3*v+u))+.46*cos(3*u-2*v)+.43*sin(v*3-u*2)+.13*cos(u*11+v*3)
      k=bank<-1?3:bank<.52?4:5
      if(t<.12)k--;if(t>.968)k=6
    }else if(l&&tree){
      k=round(2.2+.48*sin(3*v+cos(3*u)*2)+.4*cos(v*4+u*5)+1.35*(t-.5))
      if(t>.94)k=4
    }else{
      let a=(x+(glacier?.48:0)*y)/128*nx
      let z=(y+sin(2*u+sin(v))*(beach?2:1)+cos(u+v*2)*.94)/64*ny
      if(glacier)a=(x+sin(v)*5+sin(u+v*2))/128*nx
      let d=100,e=100,dx=0,dy=0,n=0
      for(let ay=floor(z)-1;ay<=floor(z)+1;ay++)for(let ax=floor(a)-1;ax<=floor(a)+1;ax++){
        let s=sites[(ax+nx)%nx+(ay+ny)%ny*nx],h=a-ax-s[0],j=z-ay-s[1]
        if(glacier)h+=j*.35
        let m=h*h+j*j
        if(m<d){e=d;d=m;dx=h;dy=j;n=s[2]}else if(m<e)e=m
      }
      let seam=e-d
      k=2+n
      if(beach)k=2+(n===2?1:0)+(sin(v*9+sin(u*2)*1.6)>0?1:0)
      if(seam<(tree?.04:.033))k=glacier?1:tree?1:1
      else if(seam<.115&&dy<-.08)k=glacier?5:4+(n>0?1:0)
      else if(seam<.13&&dx<-.12)k=2
      else if(t<.09)k--
      if(glacier&&sin(u*8-v*5)>.91&&k>1)k++
      if(tree&&t<.22)k=2
    }
    dot(x,y,p[clamp(k,0,6)])
  }
  if(!l&&!ore){
    for(let n=0;n<(tree?13:glacier?7:6);n++){
      let x=roll(0,127),y=roll(0,63),direction=pick([-1,1]),length=roll(9,25)
      for(let k=0;k<length;k++){
        if(k%5===0)direction=pick([direction,-direction])
        if(k<length*.63)put(x+1,y,p[glacier?6:tree?5:1])
        put(x,y,p[0])
        if(tree&&k<8){put(x-1,y,p[1]);put(x-2,y,p[5])}
        if(k===5||k===11)for(let f=1;f<6;f++)put(x-direction*f,y+floor(f/2),p[0])
        x+=direction*roll(0,1);y++
      }
    }
  }
  if(ore)for(let y=0;y<64;y+=8)for(let x=0;x<128;x+=8){
    // Amber breaks into squat nuggets, jade into elongated prisms.
    for(let i=0;i<2;i++){
      let cx=x+roll(1,6),cy=y+roll(1,6),h=roll(2,3),w=l?1:2
      for(let j=-h;j<=h;j++)for(let a=-w;a<=w;a++){
        if(abs(j)===h&&abs(a)===w)continue
        put(cx+a-(l?floor(j/2):0),cy+j,p[j===h?1:j<=-h+1?5:a<0?4:a===0?3:2])
      }
      put(cx,cy-h+1,p[6])
    }
  }
  etch(b,l,p,put,dot)
  for(let x=0;x<128;x++){
    let count=roll(2,4)
    for(let j=0;j<8;j++){
      let c=value(x,j+24)
      let rim=l&&tree?pal('315d19 488520 7cc529 bef353 f4ffc3'):null
      if(!ore&&j<=count)c=rim?rim[j===0?roll(3,4):j===count?0:roll(1,2)]:p[j===0?6:j<count?roll(4,5):1]
      if(!l&&j===0&&x%8>5&&rnd()<.5)c=p[1]
      if(b===1&&l&&j<=count)c=[0xc9f286,0x8bb83a,0x539033,0x346236,0x284337][j]
      if(l&&b===7&&j===1)c=0x38ece3
      if(l&&b===8&&j<=2&&x%11<3)c=j===0?0xffc763:p[5]
      if(l&&b===9&&j<=2)c=pal('f6f0ff ffafe3 71c9f5')[j]
      if(l&&b===15&&j===2)c=0x157b80
      if(l&&b===6&&j===1)c=0x5b974f
      dot(x,64+j,c)
      dot(x,72+j,j>5?p[j===7?0:1]:value(x,8+j))
      dot(x,80+j,x%8===0?p[5]:x%8===1?p[4]:value(x,24+j))
      dot(x,88+j,x%8===7?p[0]:x%8===6?p[1]:value(x,40+j))
    }
  }
  for(let y=0;y<96;y++)for(let x=0;x<128;x++)atlas.dot(x+l*128,y+(b-1)*96,value(x,y))
  const index=[2,3,4,6,16,1,5,7,8,9,10,11,12,13,14,15].indexOf(b)
  if(index<0)return
  let icon=raster(14,14)
  for(let y=0;y<14;y++)for(let x=0;x<14;x++){
    let d=ore?abs(x-6.5)*.76+abs(y-6.5)*.91:max(abs(x-6.5),abs(y-6.5))
    if(d>(ore?7:5.5))continue
    let val=value(x,y+(ore?0:63))
    icon.dot(x,y,d>=(ore?6:5.5)?p[0]:x===2?p[5]:y>10?p[1]:val)
  }
  icon.save('Sample'+(2*index+l))
}
for(let b=1;b<=16;b++)for(let l=0;l<=1;l++)field(b,l)
atlas.save('Earth')

// Three plant families. The same sockets support their weathered and leafy
// forms, with sparse branches to leave room for the native distant scenery.
const flora=raster(6*96,6*120)
const wood=pal('332039 543041 804638 b26943 e0a558 f9d587')
const bare=pal('382737 563c43 855345 ab7152 cf9374 f0c290')
function plant(b,l,n){
  let {dot,oval,stroke,value}=raster(96,120),x=48,y=115,p=l?wood:bare
  function limb(a,h,c,k,r=2){
    stroke(a,h,c,k,p[0],r+1);stroke(a,h,c,k,p[2],r)
    if(r>0)stroke(a-r,h,c-r,k,p[4]);if(r>=2)stroke(a+1,h,c+1,k,p[1])
  }
  function leaves(a,h,r,f){
    oval(a,h,r,ceil(.61*r),f[0],.4)
    for(let i=0;i<r*2;i++){
      let u=roll(-r+3,r-3),v=roll(-4,3)-round(Math.sqrt(max(0,r*r-u*u))*.35)
      let j=roll(1,3)
      oval(a+u,h+v,roll(3,6),roll(2,4),f[j],.48)
      for(let q=0;q<5;q++)stroke(a+u-3+q,h+v-2+roll(-1,0),a+u-2+q,h+v-3,f[j+1])
    }
    for(let i=0;i<r;i++)dot(a+roll(-r,r),h+roll(-4,3),pick(f))
  }
  const ceil=Math.ceil
  if(b===0){
    const leaf=pal('133743 12504a 237641 58932e 96c92c d5ef63')
    let bend=n%2?-1:1
    let crown=roll(22,39)+(!l&&n>=2?32:0)
    for(let i=-1;i<=1;i++)limb(x+i*roll(9,17),y,x+i*3,y-15,roll(1,3))
    let u=x
    for(let v=y;v>crown;v-=8){
      let a=u+roll(-2,2)+bend
      limb(u,v,a,v-10,v>y-18?5:3)
      for(let k=0;k<8;k++)dot(a+roll(-3,3),v-k,p[roll(1,3)])
      u=a
    }
    for(let i=0;i<5;i++){
      let side=i%2?-1:1
      let a=x+side*roll(14,31),h=crown+roll(-4,29),q=x+side*12
      limb(u,h+15,q,h+8,2);limb(q,h+8,a,h,1)
      if(!l){
        limb(a,h,a+side*6,h-4,0);limb(a,h,a-3,h-11,0)
        if(n%2===0)for(let k=0;k<roll(3,12);k++)dot(q+2,h+14+k,bare[1])
      }else{
        for(let j=0;j<3;j++){
          let z=a+roll(-9,9)
          for(let k=0;k<roll(14,62);k++){
            dot(z,h+k,leaf[1])
            if(k%4===0)stroke(z,h+k,z+(k%8===0?2:-2),h+k+3,leaf[roll(2,4)])
          }
        }
        leaves(a,h,roll(10,14),leaf)
      }
    }
    if(l){leaves(u-10,crown+6,16,leaf);leaves(u+7,crown+3,16,leaf);leaves(u,crown-5,18,leaf)}
    else {limb(u,crown,u-6,crown-15,1);limb(u-6,crown-15,u-1,crown-25,0)}
  }else if(b===1){
    if(n===0||n===3){
      // Slender date palm or a sheared trunk, with its crown leaning leeward.
      let top=l?roll(34,49):roll(69,86)
      for(let h=y;h>top;h-=5){
        let a=x+(h<y-25?1:0)
        limb(x,h,a,h-6,2);stroke(x-2,h,a+2,h-2,p[3]);x=a
      }
      if(l){
        let f=pal('163738 237042 478b36 7aab28 aec738 dcea79')
        for(let i=-3;i<=4;i++){
          let side=i<1?-1:1,w=10+abs(i)*5,t=9-abs(i)*4
          for(let j=0;j<w;j++){
            let a=x+j*side,h=top-18*sin(PI*j/w)-t*j/w
            stroke(a,h,a-2*side,h+roll(4,9),f[1+i%2+1])
            dot(a,h,f[4]);if(j%4===0)stroke(a,h,a-side*2,h+6,f[3])
          }
        }
      }else for(let k=-2;k<=2;k++)stroke(x+k,top-2,x+k*2,top-roll(3,10),p[3])
    }else{
      let f=l?pal('26372c 436124 6c9426 9bbe44 dbe156 f0f376'):bare
      const cactus=(a,h,w,k,r)=>{
        stroke(a,h,w,k,f[0],r+1);stroke(a,h,w,k,f[2],r);stroke(a-2,h,w-2,k,f[4])
        for(let t=0;t<h-k;t+=4){
          let b=a+pick([-r,r]);dot(b,h-t,f[5]);dot(b+(b<a?-1:1),h-t-1,f[0])
        }
      }
      if(l){
        let h=roll(59,87)
        for(let q of [-1,1]){
          let v=h+roll(14,24)
          cactus(x,v,x+10*q,v,2);cactus(x+10*q,v,x+10*q,v-roll(6,14),2)
        }
        cactus(x,y,x,h,3)
        oval(x,h-5,4,2,0xcb354a);oval(x-1,h-7,2,2,0xff7267);dot(x-1,h-8,0xffde6f)
      }else{
        for(let u of [-1,1]){
          limb(x,y,x+9*u,y-10,1);limb(x+9*u,y-10,x+10*u,y-18,0)
          limb(x+6*u,y-8,x+14*u,y-6,0)
        }
        limb(x,y,x-1,y-26,1);limb(x-1,y-20,x+4,y-28,0)
      }
    }
  }else{
    const pine=pal('142941 164054 205768 35736c 529176 73afa4')
    p=pal('232538 453044 664555 8c6364 b78a75 e3c0aa')
    let top=l?roll(8,29):roll(27,79)
    limb(x,y,x,top,2)
    for(let h=y-21;h>=top;h-=roll(6,10)){
      for(let side of [-1,1]){
        let w=round((h-top)*.26)+roll(4,10),a=x+side*w
        limb(x,h,a,h+roll(4,11),0)
        if(l){
          for(let k=0;k<w;k++){
            let u=x+side*k,v=h+round(k*.6)
            stroke(u,v-5,u+side*3,v+roll(2,7),pine[roll(1,3)])
            stroke(u,v-5,u+side*2,v-1,snow[roll(2,5)])
            if(k%4<2)dot(u,v-6,snow[6])
          }
        }else{
          limb(a,h+6,a+3*side,h,0)
          if(rnd()<.6)stroke(x+side,h-1,a,h+5,ice[5])
        }
      }
    }
    if(l)stroke(x,top-5,x,top+14,snow[6])
  }
  for(let i=0;i<10;i++){
    let a=x+roll(-15,15),r=roll(1,4)
    let f=b===0?l?pal('183a2c 267634 a2c934'):clay:b===1?l?sand:red:l?snow:ice
    oval(a,y,r,2,f[0]);oval(a,y-1,r,1,f[f.length-2])
  }
  for(let j=0;j<120;j++)for(let k=0;k<96;k++)flora.dot(96*n+k,(2*b+l)*120+j,value(k,j))
}
for(let b=0;b<3;b++)for(let l=0;l<2;l++)for(let n=0;n<6;n++)plant(b,l,n)
flora.save('Wayside')

// Two low, seamless, transparent parallax strips. They meet the base of
// every plant, even when a landslide exposes the space under the player.
const ridge=raster(1280,6*192)
function margin(art,live,near){
  let w=640,h=192,origin=(art*2+live)*h
  let set=(x,y,c)=>{if(y>=0&&y<h)ridge.dot((x+w)%w+near*w,origin+y,c)}
  let p=pal([
    ['73706c 8f8169 a09370 b8a675 cab87a e5c78b','4b474b 644d47 875d44 9e784f b28c50 c8a656'],
    ['316764 397d6c 49946a 67a064 8eb963 a6c568','194349 185b51 2a7250 3f8a43 5a9c3d 86b645'],
    ['b86848 c68156 d08c61 e29e65 eab672 f2ca85','934637 a3543b ba693e c47849 d88e51 eca75c'],
    ['b98149 d69553 e4a858 edb761 f3c86d fdda85','a7653a c0803b d09240 e4af4c f2be54 ffd575'],
    ['64729b 6f92b5 83abc9 91bad4 b4d4e3 c8dfef','3d5574 48738e 638ba7 72a3bd 96bcc9 b3dadd'],
    ['566e9f 668bbe 7fa9cc 9cbddd c6dfef eaf5ff','294464 316581 458199 5b96ac 7ab4be c0e8f4']
  ][2*art+live][near])
  let hill=x=>{
    let t=x*2*PI/w
    return round(82+11*cos(t*3)+9*sin(t*7+near*3)+6*cos(t*2+2)+3*sin(t*12)+2*near)
  }
  let line=(x,y,u,v,c)=>{
    let length=max(1,round(hypot(u-x,v-y)))
    for(let b=0;b<=length;b++)set(round(x+(u-x)*b/length),round(y+(v-y)*b/length),c)
  }
  for(let x=0;x<w;x++){
    let q=hill(x),t=x*2*PI/w
    for(let y=q;y<h;y++){
      let d=y-q
      let k=art===1?clamp(4-floor(d/11+sin(t*3)*.8),1,4):clamp(4-floor(d/9),0,4)
      if(art===1&&d<45)k=clamp(k+round(sin(d*.8+cos(3*t))*1.1),1,4)
      if(d===0)k=5
      if((d<40||art===0)&&rnd()<.09)k=max(0,k-1)
      if(d>65)k=0
      set(x,y,p[k])
    }
  }
  if(art===1&&!near)for(let a of [50,117,284,355,506,549]){
    // Eroded buttes, long shadows on the lee side, stepped shelves.
    let r=roll(8,21),height=live?roll(12,34):roll(25,49),base=hill(a)
    let ledge=roll(5,14)
    for(let u=-r-22;u<=r+22;u++){
      let d=abs(u),q=d>r?max(0,height*.4-1.3*(d-r)):height
      if(u>=ledge)q*=.69
      if(d>r-4&&d<r)q*=.86
      if(q<1)continue
      for(let y=base-round(q);y<=hill(a+u);y++){
        let band=(y+200)%9,k=u>r*.32?(band>5?0:1):(band<2?4:3)
        if(y===base-round(q))k=5
        if(u<0&&d===r)k=4
        set(a+u,y,p[k])
      }
    }
  }
  for(let x=0;x<w;x+=roll(art===1?17:6,art===1?52:20)){
    let base=hill(x)+3,tall=roll(13,45),top=base-tall,a=x
    if(art===0){
      for(let y=base;y>=top;y--){
        if(y%6===0)a+=roll(-1,1)
        line(a-1,y,a+1,y,p[0])
        if(y%6===2){
          let side=pick([-1,1]),u=a+side*roll(5,13)
          line(a,y,u,y-5,p[0]);line(u,y-5,u+side*3,y-11,p[0])
          if(!live)line(u,y-5,u-side*2,y-12,p[1])
        }
      }
      if(live){
        for(let j=0;j<6;j++){
          let cx=a+roll(-11,11),cy=top+roll(-4,9),r=roll(6,12)
          for(let t=-r;t<=r;t++){
            let dy=round(Math.sqrt(r*r-t*t)*.71)
            for(let y=-dy;y<=dy;y++)
              set(cx+t,cy+y,p[y===-dy?4:y>1?1:2])
            if(rnd()<.13)line(cx+t,cy+dy,cx+t,cy+dy+roll(3,16),p[1])
          }
        }
      }else{
        line(a,top,a+4,top-7,p[0]);line(a+2,top-5,a-1,top-10,p[1])
      }
    }else if(art===1){
      if(near){
        let v=base-floor(tall*.45)
        line(a,base,a,v,p[1]);line(a-1,base,a-1,v,p[1])
        line(a,base-4,a+5,base-6,p[1]);line(a+5,base-6,a+5,base-11,p[1])
        if(live)for(let k=-3;k<=3;k++)line(a,v,a+3*k,v-7+abs(k)*3,p[1])
      }
    }else{
      line(a,base,a,top,p[0])
      for(let y=top;y<base-2;y+=roll(3,5)){
        let r=round((y-top)*.21)+1
        for(let u=-r;u<=r;u++){
          let v=y+floor(abs(u)*.48)
          set(x+u,v,p[0])
          if(live){line(x+u,v,x+u,v+4,p[1]);set(x+u,v,p[4]);if(u%3===0)set(x+u,v-1,p[5])}
        }
      }
    }
  }
}
for(let a=0;a<3;a++)for(let l=0;l<2;l++)for(let n=0;n<2;n++)margin(a,l,n)
ridge.save('Foothills')

// Grounded silhouettes. All stems grow from the same two bottom pixels.
const bank=raster(6*32,30*40)
function tuft(b,l,n){
  const {stroke,dot,oval,value}=raster(32,40),ink=palette(b,l),stem=ink[1],sun=ink[5]
  const green=pal('163c37 236c44 469b37 99c546 e3eb88')
  const blade=(a,y,x,z,c)=>{
    stroke(a,y,x,z,ink[0],1);stroke(a,y,x,z,c);stroke(a+1,y,x+1,z,sun)
  }
  if(b===7){
    for(let i=0;i<3;i++){
      let x=5+i*10,y=i===1?roll(9,21):roll(23,32),r=i===1?roll(5,9):roll(3,5)
      blade(x+roll(-4,4),37,x,y+1,ink[3]);oval(x,y+1,r,2,ink[0])
      for(let u=-r;u<=r;u++){
        let h=floor(Math.sqrt(r*r-u*u)*.72)
        if(!l&&u>=1)h-=floor(u/2)
        stroke(x+u,y,x+u,y-h,ink[u<0?3:2])
        dot(x+u,y-h,ink[4]);dot(x+u,y+1,ink[5])
        if(h>1&&rnd()<.38)dot(x+u,y-h+1,ink[6])
      }
    }
  }else if([6,8,9,12,13,15].includes(b)){
    for(let i=-2;i<=2;i++){
      let x=16+i*4,r=roll(2,4),h=roll(12,25)-abs(i)*4,z=37-h
      if(!l)h=floor(.56*h)
      let crystal=b===6||b===9||b===13
      for(let k=0;k<h;k++){
        let lean=round(i*k*.16),w=crystal?min(r,h-k):r
        stroke(x+lean-w,37-k,x+lean+w,37-k,ink[0])
        for(let u=-w+1;u<w;u++)
          dot(x+lean+u,37-k,ink[k===h-1?5:u<0?4:u===0?3:2])
        if(b===8&&l&&k>h*.45)dot(x+lean,37-k,ink[5])
        if(l&&(b===12||b===15)&&k===h-3)stroke(x+lean-w,37-k,x+lean+w,37-k,0xefa549)
      }
    }
    if(l&&b===8)for(let k=0;k<7;k++)dot(roll(6,25),roll(11,28),ink[6])
  }else{
    let leaf=b===1||b===5||b===14?green:ink
    for(let i=-2;i<=2;i++){
      let x=16+i*roll(4,6),y=roll(10,23)+abs(i)*4
      if(!l)y+=4
      blade(16+i,37,x,y,stem)
      for(let j=0;j<3;j++){
        let side=(j+i)%2===0?1:-1
        let u=round(x+(15-x)*j/4),v=round(y+(37-y)*j/4)
        stroke(u,v,u+side*4,v-3,stem)
        if(l){
          oval(u+side*4,v-3,3,2,leaf[2],.36)
          stroke(u+side*3,v-4,u+side*5,v-5,leaf[4])
        }else if(rnd()<.6)dot(u+side*4,v-4,ink[4])
      }
      if(l&&n%3!==0){
        let petals=b===11?0xff7750:b===10?0xbf7cfd:b===5?0xededf8:n%2?0xffcd52:0xffb2ba
        oval(x,y,2,2,petals,.2);dot(x,y,0xfff3a8)
      }
    }
  }
  for(let j=0;j<40;j++)for(let i=0;i<32;i++)
    bank.dot(n*32+i,((b-1)*2+l)*40+j,value(i,j))
}
for(let b=1;b<=15;b++)if(pigment[b])
  for(let l=0;l<=1;l++)for(let n=0;n<6;n++)tuft(b,l,n)
bank.save('Understory')

// Root side at the top of each cell. The mirrored lower-edge growths are
// shorter. A hanging point can only be drawn where the real tile exists.
const fringe=raster(6*24,30*32)
function pendant(b,l,n){
  let ink=palette(b,l)
  if(b===2&&l)ink=pal('0f302f 1c482f 235631 3e8539 6aa744 9aca52 c6dd79')
  if(b===10&&l)ink=pal('261b31 382644 53346b 805c81 8e933e bfca3f e3dc69')
  if(b===1&&l)ink=pal('20292a 3e4023 605036 886144 8d9f37 a9be3d ddd866')
  const {stroke,dot,oval,value}=raster(24,32)
  if([1,2,10,11,14].includes(b)){
    for(let k=-1;k<=1;k++){
      let x=12+k*6,len=roll(16,31)-abs(k)*roll(6,12)
      for(let y=0;y<len;y++){
        x=clamp(x+pick([-1,0,0,0,1]),3,20)
        stroke(x-1,y,x+1,y,ink[0]);dot(x,y,ink[y<6?3:2])
        if(y%4!==3)continue
        let sign=(y%8===3?1:-1)
        stroke(x,y,x+3*sign,y+3,ink[2])
        if(l&&b!==14){
          if(b===11)oval(x+sign*2,y+2,1,2,ink[4])
          else for(let j=1;j<=3;j++)stroke(x+sign*j,y+j,x+sign*j,y+j+2,ink[j+2])
          if(rnd()<.22)dot(x+sign*2,y+3,ink[6])
        }else dot(x+sign,y,ink[4])
      }
      if(l&&b===11){oval(x,len,2,2,ink[2]);dot(x-1,len,ink[5])}
    }
  }else{
    for(let k=-2;k<=2;k++){
      let len=roll(14,30)-abs(k)*5,centre=12+4*k
      if(!l)len=round(len*.65)
      for(let y=0;y<len;y++){
        let w=floor(2.6*(1-y/len)),x=centre+round(k*y/24)
        stroke(x-w,y,x+w,y,ink[2])
        if(w){dot(x-w,y,ink[4]);dot(x,y,ink[3])}
        if(l&&rnd()<.18)dot(x-w,y,ink[5])
      }
      if(l&&(b===4||b===9))dot(centre+round(k*len/24),len,ink[6])
    }
  }
  for(let j=0;j<32;j++)for(let i=0;i<24;i++)fringe.dot(n*24+i,((b-1)*2+l)*32+j,value(i,j))
}
for(let b=1;b<=15;b++)for(let l=0;l<2;l++)for(let n=0;n<6;n++)pendant(b,l,n)
fringe.save('Dripstone')
