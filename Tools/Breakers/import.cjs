// Original transparent ImageGen atlases. All landmarks refer to source pixels.
const path=require('node:path'),sharp=require('sharp');
const out=path.resolve(__dirname,'../../Aftertides/Assets/Armory/Weapons');
const bg={r:0,g:0,b:0,alpha:0}, atlas='Arms', wing='Flight';
const parts={
    Shank:[atlas,0,104,564,190],Ball:[atlas,668,0,356,356],
    Hook:[atlas,0,365,1024,580],Sword:[atlas,0,946,1024,304],
    Hawker:[atlas,0,1270,1024,245],Bird:[wing,0,63,1024,307],
    Wing:[wing,0,380,1024,620],Book:[wing,0,1016,1024,520]
};
async function sprite(part,width){
    const [src,left,top,w,h]=parts[part];
    const {data,info}=await sharp(path.join(__dirname,src+'.png')).extract({left,top,width:w,height:h})
        .ensureAlpha().raw().toBuffer({resolveWithObject:true});
    for(let j=3;j<data.length;j+=4)if(data[j]<28)data[j]=0;
    return sharp(data,{raw:info}).resize(width).png().toBuffer();
}
async function install(){
    // The held images share a 64,30 grip except the open folio. We keep
    // the exact width of the shaft in order to mate the chain and the heel.
    for(const [id,part,grip,axis,end] of [
        ['VesperLoom','Shank',198,196,499],['CourtyardWaltz','Hook',283,477,913],
        ['NorthStar','Sword',181,1105,1009],['LongitudeTern','Hawker',152,1382,993]]) {
        const [,x,y,w]=parts[part],scale=94/(end-grip);
        const input=await sprite(part,Math.round(w*scale));
        const left=64-Math.round((grip-x)*scale),top=30-Math.round((axis-y)*scale);
        await sharp({create:{width:198,height:118,channels:4,background:bg}})
            .composite([{input,left,top}]).png().toFile(path.join(out,id+'Held.png'));
        const icon=await sharp(await sprite(part,368)).rotate(-45,{background:bg}).trim({threshold:30}).png().toBuffer();
        await sharp(icon).resize(52,52,{fit:'contain',background:bg}).png().toFile(path.join(out,id+'.png'));
    }
    await sharp(await sprite('Book',96)).png().toFile(path.join(out,'OrganHeld.png'));
    await sharp(await sprite('Book',52)).png().toFile(path.join(out,'Organ.png'));
    const handle=await sharp(await sprite('Shank',33)).rotate(-45,{background:bg}).png().toBuffer();
    await sharp({create:{width:54,height:54,channels:4,background:bg}})
        .composite([{input:handle,left:0,top:19},{input:await sprite('Ball',34),left:20,top:0}])
        .png().toFile(path.join(out,'VesperLoom.png'));
    for(const id of ['Organ','NorthStar','VesperLoom','CourtyardWaltz','LongitudeTern']){
        const dir=['Organ','NorthStar'].includes(id)?'../../Gear':'..';
        require('node:fs').copyFileSync(path.join(out,id+'.png'),path.resolve(out,dir,id+'.png'));
    }
    await sharp(await sprite('Bird',52)).resize(32,32,{fit:'contain',background:bg}).png().toFile(path.resolve(out,'../LongitudeTernPact.png'));
}
async function compile(folder){
    for(const [part,width] of [['Ball',146],['Hook',254],['Wing',168],['Bird',182]]) {
        await sharp(await sprite(part,width)).png().toFile(path.join(folder,part+'.png'));
    }
}
(process.argv[2]?compile(process.argv[2]):install()).catch(e=>{console.error(e);process.exitCode=1});
