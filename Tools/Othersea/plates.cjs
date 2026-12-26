// Contact sheet from the exact texture strips used by the NPCs.
const {execFileSync}=require('node:child_process')
const {readFileSync}=require('node:fs')
const {join}=require('node:path')
const original=[
 ['MossCrown','苔冠蛙','丛林',0,6,9],
 ['AmberSting','砂铃蝎','沙漠',0,6,9],
 ['HoarfrostOwl','霜翎鸮','冰原',1,6,9],
 ['MirrorMoth','镜粉蛾','神圣地',1,7,10],
 ['Bellcap','伞灯菌','蘑菇林',2,7,9],
 ['BriarHound','赤棘猎犬','猩红地',0,6,9],
 ['KilnWarden','窑火面守','神庙',2,5,9],
 ['TideFang','引潮鳗','海岸',0,7,9]
]
const residents=[
 ['HazelBoar','榛甲野猪','林地',1,6,9],
 ['OrchidBlade','兰刃螳螂','丛林',0,6,9],
 ['DuneRoller','金沙穿山甲','沙漠',1,7,9],
 ['SnowLynx','雪松猞猁','冰原',2,6,9],
 ['ReefPorter','礁珠寄居蟹','海岸',2,7,8],
 ['GeodeMole','晶簇矿鼹','洞窟',0,7,10],
 ['MycelBell','萤伞水母','蘑菇林',2,6,8],
 ['CoalDrake','熔脊火蜥','地狱',0,7,9],
 ['PrismHart','虹角鹿','神圣地',0,7,8],
 ['GloomLamprey','噬光七鳃','腐化地',2,6,9],
 ['VeinSpinner','血绡蛛','猩红地',2,7,8],
 ['VaultBow','缄骨弩手','地牢',0,7,8],
 ['StormFalcon','逐雷隼','浮空岛',0,6,9],
 ['KeyMarten','拾钥貂','旧居',1,7,9],
 ['SunProwler','曜石豹','神庙',0,7,9],
 ['DeckGunner','沉船炮手','碎月港湾',3,6,9],
 ['TrenchSquid','暮渊乌贼','沉镜深渊',0,6,9],
 ['PostKoi','寄信锦鲤','倒悬天海',1,6,9],
]
function label(x,y,size,color,value,bold=false){
 return `<text x="${x}" y="${y}" font-weight="${bold?'bold':'normal'}" font-family="Noto Sans CJK SC" font-size="${size}" fill="${color}">${value}</text>`
}
const fog='#9bbec3',ivory='#f3e7c7',light='#f1f5ff'
for(const [names,file,cols,caption] of [[original,'Fauna',2,'月后野外生物'],[residents,'Residents',3,'十五处生境与三片航区']]){
const width=cols*638+56,height=132+252*names.length/cols
let svg=`<svg xmlns="http://www.w3.org/2000/svg" xmlns:xlink="http://www.w3.org/1999/xlink" width="${width}" height="${height}"><rect width="100%" height="100%" fill="#0c1725"/>`
svg+=label(42,72,42,ivory,'灯下图鉴',true)+label(259,68,24,fog,'回潮纪   /   '+caption)+label(width-358,68,23,fog,names===original?'游走     ·     蓄力     ·     出击':'游走     ·     预备     ·     行动')
for(const [i,[key,name,land,...frames]] of names.entries()){
 const x=36+i%cols*638,y=112+Math.floor(i/cols)*252
 svg+=`<rect x="${x}" y="${y}" width="622" height="234" rx="16" fill="#192c40"/>`
 svg+=label(x+28,y+49,30,light,name,true)+label(x+482,y+47,23,fog,land)
 const uri=readFileSync(join(__dirname,'../../Aftertides/Assets/Othersea',key+'.png')).toString('base64')
 const baseline=names===original?([0,1,4,5].includes(i)?-36:0):([6,9,12,16,17].includes(i)?4:-24)
 svg+=`<defs><image id="p${i}" width="112" height="1056" xlink:href="data:image/png;base64,${uri}" style="image-rendering:optimizeSpeed"/></defs>`
 for(const [j,f] of frames.entries()){
    const left=x-4+j*202, top=y+44+baseline
    svg+=`<clipPath id="clip${i}_${j}"><rect x="${left}" y="${top}" width="224" height="176"/></clipPath><g clip-path="url(#clip${i}_${j})"><use transform="translate(${left} ${top-f*176}) scale(2)" xlink:href="#p${i}"/></g>`
 }
}
execFileSync('inkscape',['--pipe','--export-type=png','--export-filename='+join(__dirname,'../../Docs/Othersea/'+file+'.png')],{input:svg+'</svg>',maxBuffer:8*1024*1024})
}
