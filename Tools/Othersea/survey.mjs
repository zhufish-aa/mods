// Plot the physical tile grids from two captured runs. No game assets needed.
// node survey.mjs normalProfile voidProfile output.png
import {readFileSync} from 'node:fs'
import {execFileSync} from 'node:child_process'
const [normal,empty,target]=process.argv.slice(2)
const w=4200,h=1200
const colors='0c1722 a1815a 62bb86 e6a653 addefd 59c6d9 465871 5190fa ce6453 df99df 9c79d5 c95264 897cb6 d6f0ff b7774b dc9146'.split(' ').map(s=>[0,2,4].map(i=>parseInt(s.slice(i,i+2),16)))
const names=' 林地 丛林 沙漠 冰原 海岸 洞窟 蘑菇林 地狱 神圣地 腐化地 猩红地 地牢 浮空岛 旧居 神庙'.split(' ')
const page=['<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="1800" height="1340"><rect width="1800" height="1340" fill="#0a1420"/><g font-family="Noto Sans CJK SC" font-weight="bold">']
const title=(x,y,size,s,color='#f4efdb',align='start')=>page.push(`<text x="${x}" y="${y}" font-size="${size}" text-anchor="${align}" fill="${color}">${s}</text>`)
function draw(root,y,header,explain){
  const data=readFileSync(root+'/build/habitats.u8'),rgb=Buffer.alloc(w*h*3)
  if(data.length!==w*h)throw new Error('Requires small worlds')
  const sites=readFileSync(root+'/build/sites.txt','utf8').trim().split(/\n/).map(row=>row.trim().split(' ').map(Number))
  let blocks=0
  for(let i=0;i<data.length;i++){
    const m=data[i],depth=Math.floor(i/w)
    if(m)blocks++
    const hue=colors[m]
    const factor=!m?1+Math.max(0,1-depth/490)*.62:!data[i-w*2]?1.45:!data[i+w*2]?0.78:1
    for(let c=0;c<3;c++)rgb[i*3+c]=Math.min(255,Math.round(hue[c]*factor))
  }
  const png=execFileSync('ffmpeg',['-v','error','-f','rawvideo','-pixel_format','rgb24','-video_size',w+'x'+h,'-i','-','-vf','scale=1680:480:flags=area','-frames:v','1','-c:v','png','-f','image2pipe','-'],{input:rgb,maxBuffer:16000000})
  title(60,y-27,35,header)
  title(1750,y-27,24,explain+'  ·  '+blocks.toLocaleString('en-US')+' 个实心格','#aad4d6','end')
  page.push(`<image x="60" y="${y}" width="1680" height="480" xlink:href="data:image/png;base64,${png.toString('base64')}"/>`)
  for(let i=1;i<sites.length;i++){
    const [a,b]=sites[i],x=60+a*.4,z=y+b*.4
    page.push(`<circle cx="${x}" cy="${z}" r="17" fill="#101d2b" stroke="#ffe3a4" stroke-width="2"/>`)
    title(x,z+7,19,i,'#ffe3a4','middle')
  }
}
title(60,57,24,'回潮纪    /    现实大陆    ·    生境地志','#8be2ce')
title(1740,57,24,'4200 × 1200 格    /    圆点为光种落脚点','#abbfd0','end')
draw(normal,152,'保留原有矿道','普通存档进入现实')
draw(empty,730,'挖空后的现实大陆','里世界实心格为零')
for(let i=1;i<=15;i++){
  const x=60+((i-1)%8)*210,y=i<=8?1260:1306
  title(x,y,23,String(i).padStart(2,'0'),'#ffe3a4')
  title(x+46,y,23,names[i])
}
page.push('</g></svg>')
execFileSync('inkscape',['--pipe','--export-type=png','--export-filename='+target],{input:page.join('')})
