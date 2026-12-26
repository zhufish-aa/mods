// Contact sheet from the exact texture strips used by the NPCs.
const {execFileSync}=require('node:child_process')
const {readFileSync}=require('node:fs')
const {join}=require('node:path')
const names=[
 ['MossCrown','苔冠蛙','丛林',0,6,9],
 ['AmberSting','砂铃蝎','沙漠',0,6,9],
 ['HoarfrostOwl','霜翎鸮','冰原',1,6,9],
 ['MirrorMoth','镜粉蛾','神圣地',1,7,10],
 ['Bellcap','伞灯菌','蘑菇林',2,7,9],
 ['BriarHound','赤棘猎犬','猩红地',0,6,9],
 ['KilnWarden','窑火面守','神庙',2,5,9],
 ['TideFang','引潮鳗','海岸',0,7,9]
]
function label(x,y,size,color,value,bold=false){
 return `<text x="${x}" y="${y}" font-weight="${bold?'bold':'normal'}" font-family="Noto Sans CJK SC" font-size="${size}" fill="${color}">${value}</text>`
}
const fog='#9bbec3',ivory='#f3e7c7',light='#f1f5ff'
let svg='<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="1332" height="1140"><rect width="100%" height="100%" fill="#0c1725"/>'
svg+=label(42,72,42,ivory,'灯下图鉴',true)+label(259,68,24,fog,'回潮纪   /   月后野外生物')+label(974,68,23,fog,'游走     ·     蓄力     ·     出击')
for(const [i,[key,name,land,...frames]] of names.entries()){
 const x=36+i%2*638,y=112+Math.floor(i/2)*252
 svg+=`<rect x="${x}" y="${y}" width="622" height="234" rx="16" fill="#192c40"/>`
 svg+=label(x+28,y+49,30,light,name,true)+label(x+482,y+47,23,fog,land)
 const uri=readFileSync(join(__dirname,'../../Aftertides/Assets/Othersea',key+'.png')).toString('base64')
 const baseline=[0,1,4,5].includes(i)?-36:0
 svg+=`<defs><image id="p${i}" width="112" height="1056" xlink:href="data:image/png;base64,${uri}" style="image-rendering:optimizeSpeed"/></defs>`
 for(const [j,f] of frames.entries()){
    const left=x-4+j*202, top=y+44+baseline
    svg+=`<clipPath id="clip${i}_${j}"><rect x="${left}" y="${top}" width="224" height="176"/></clipPath><g clip-path="url(#clip${i}_${j})"><use transform="translate(${left} ${top-f*176}) scale(2)" xlink:href="#p${i}"/></g>`
 }
}
execFileSync('inkscape',['--pipe','--export-type=png','--export-filename='+join(__dirname,'../../Docs/Othersea/Fauna.png')],{input:svg+'</svg>'})
