// Node 20+, sharp. Only native sprite slicing, registration & scale conversion.
// Run from anywhere. Original transparent source sheets live next to this file.
const sharp = require('sharp');
const fs = require('node:fs');
const path = require('node:path');
const dir = path.resolve(__dirname,'../../Aftertides/Assets/Harbour');
const src = n => path.join(__dirname,'Art',n+'.png');
const out = n => path.join(dir,n+'.png');
const memo = {};
const empty = (width,height) => sharp({create:{width,height,channels:4,background:{r:0,g:0,b:0,alpha:0}}});
const block = (x1,y1,x2,y2) => ({left:x1,top:y1,width:x2-x1,height:y2-y1});
const save = (png,n) => png.png({compressionLevel:9,adaptiveFiltering:true}).toFile(out(n));

async function piece(key,box,margin=2) {
    const image = memo[key] ??= await sharp(src(key)).ensureAlpha().raw().toBuffer({resolveWithObject:true});
    const [x0,y0,x1,y1] = box;
    let l = x1, r = x0, t = y1, b = y0;
    for (let y=y0; y<y1; y++) for(let x=x0; x<x1; x++) {
        if (image.data[(y*image.info.width+x)*4+3]<84) continue;
        l=Math.min(l,x); r=Math.max(r,x+1); t=Math.min(t,y); b=Math.max(b,y+1);
    }
    if(l>=r || t>=b) throw Error('Empty crop '+key+' '+box);
    const bounds = block(Math.max(x0,l-margin),Math.max(y0,t-margin),Math.min(x1,r+margin),Math.min(y1,b+margin));
    const cut = sharp(image.data,{raw:image.info}).extract(bounds);
    return {png:cut,w:bounds.width,h:bounds.height,left:bounds.left,top:bounds.top};
}
async function fit(art,w,h,{flip=false,fill=false}={}) {
    let {png} = art;
    // Flips have to follow the extract on the source sheet.
    let buf = await png.resize(w,h,{fit:fill?'fill':'inside',kernel:'lanczos3'}).png().toBuffer();
    if(flip) buf = await sharp(buf).flop().png().toBuffer();
    const meta=await sharp(buf).metadata();
    return {buf,w:meta.width,h:meta.height};
}
async function strip(name,frames,w,h,{anchor=0.5,sequence=null}={}) {
    const ids = sequence || frames.map((_,i)=>i);
    const tiles = ids.map((id,idx)=>{
        const f = frames[id];
        let left = Math.round((w-f.w)/2+(f.dx||0)), top = Math.round((h-f.h)*anchor+(f.dy||0));
        if(left<0 || left+f.w>w || top<0 || top+f.h>h) throw Error('Crop overflow '+[name,idx,w,h,left,top,f.w,f.h]);
        return {input:f.buf,left,top:idx*h+top};
    });
    await save(empty(w,h*ids.length).composite(tiles),name);
}
async function goods() {
    const goods = [
        'BrineShell CloudDown HangingDew GhostTimber -',
        'CloudCarp SaltBlindfish TideCockle GillEel StarTang',
        'MirrorKoi InletCrate LockCrate MirrorCrate NorthCrate',
        'ReturnDraught EchoDraught TailwindDraught GillDraught TowerDraught',
        'LanternDraught FogHorn RainChime GhostStandard PearlBlank'
    ];
    const gear = [
        'TideLine KiteClasp CrabSaddle QuietMask CrystalPick',
        'BeachPack DiveChart SurveyBeacon GhostDinghy SailingWing',
        'GlowJar ReefRod - TideFloat SaltPurse',
        'TuningFork ShelterBurst Undelivered CoralHeart ClearSong',
        '- - BoatPaint WatchConch -'
    ];
    for(let [sheet,names,ys,xs] of [
        ['Goods',goods,[0,264,506,721,963,1246],[0,263,506,750,998,1262]],
        ['Gear',gear,[0,255,500,742,988,1246],[0,252,501,764,996,1262]]
    ])for (let row=0;row<5;row++) for(let col=0;col<5;col++) {
        const n=names[row].split(' ')[col];
        if(n==='-')continue;
        let bounds=xs;
        if(sheet==='Gear'&&row===0) bounds=[0,257,501,764,1011,1262];
        if(sheet==='Goods'&&row===2) bounds=[0,256,501,750,998,1262];
        let rect=[bounds[col],ys[row],bounds[col+1],ys[row+1]];
        if(n==='RainChime')rect[2]=720;
        if(n==='GhostStandard')rect[0]=720;
        if(sheet==='Goods'&&col===0&&row===2)rect[3]=734;
        if(sheet==='Goods'&&col===0&&row===3)rect[1]=734;
        const size=({ReefRod:42, CrystalPick:38, InletCrate:34,LockCrate:34,NorthCrate:34,MirrorCrate:34})[n]||32;
        const frame=await fit(await piece(sheet,rect),size-1,size-1);
        await strip(n,[frame],size,size);
    }
}
async function towns() {
    const order=[0,0,2,1,1,2,2,3,3,2,2,1,1,2,2,5,5,4,4,0,4,0,4,4,0];
    for(const [row,n] of ['OldWick','WreckSurveyor','PitchKeeper','PostSkipper'].entries()){
        const poses=[];
        for(let i=0;i<6;i++){
            const cell=await piece('Residents',[i*256,row*256,(i+1)*256,(row+1)*256]);
            const frame=await fit(cell,42,i===5?40:48,{flip:true});
            // The centre of the hips stays on the hitbox during gestures.
            frame.dx=i===4?3:i===5?2:0;
            frame.dy=-2;
            poses.push(frame);
            if(i===0){
                const faceH=[102,105,84,114][row];
                const face=await piece('Residents',[cell.left,cell.top,cell.left+cell.w,cell.top+faceH],0);
                await strip(n+'_Head',[await fit(face,26,24,{flip:true})],28,26);
            }
        }
        await strip(n,poses,48,56,{anchor:1,sequence:order});
    }
}
async function actors() {
    // Width/height of a frame, common original->world ratio, horizontal
    // offset of the attacking limb, alignment. Never resize by pose.
    const sources=[
        ['Inlet',[0,256,512,768,1024],[
            ['CargoHermit',60,40,.204,[0,0,0,0,3,1]],
            ['LanternMedusa',42,48,.196],
            ['ShardDoll',62,48,.205,[0,0,0,0,4,1]],
            ['GlowJelly',30,32,.143,[],.5]
        ]],
        ['Rain',[0,252,508,756,1024],[
            ['Kitefish',54,44,.207,[],.5],
            ['SailVulture',68,56,.25,[],.5],
            ['BrassMariner',74,52,.255,[2,2,2,2,3,0]],
            ['FloatBattery',78,66,.29]
        ]],
        ['Lanterns',[0,256,508,764,1024],[
            ['WakeSailor',76,56,.24,[1,1,1,1,6,0]],
            ['WakeGunner',62,56,.243,[3,3,3,3,3,0]],
            ['NightBearer',64,60,.239],
            ['ShorelessCaptain',94,86,.34]
        ]],
        ['Keepers',[0,248,497,784,1024],[
            ['VaultClaw',128,52,.29,[0,0,0,6]],
            ['CrystalWhelk',100,52,.246],
            ['BelfrySkiff',106,76,.284],
            ['EstuaryMoray',154,60,.38,[],.5]
        ]],
        ['Ships',[0,220,445,667,887],[
            ['Beachcomber',146,70,.331],
            ['Sailbreak',166,86,.394],
            ['CrabRide_Back',84,40,.19],
            ['BoatRide_Front',84,42,.2]
        ]]
    ];
    for (const [sheet,ys,rows] of sources) for(const [r,[name,w,h,s,dx=[],anchor=1]] of rows.entries()){
        const xs=sheet==='Ships'?[0,441,890,1331,1774]:
            sheet==='Keepers'?[0,381,760,1124,1536]:
            sheet==='Lanterns'&&r===3?[0,253,500,740,990,1250,1536]:
            [0,256,513,768,1018,sheet==='Lanterns'&&r===0?1310:sheet==='Rain'&&r===2?1301:sheet==='Inlet'&&r===2?1296:1284,1536];
        const parts=[];
        for(let i=0;i<xs.length-1;i++){
            let cell=await piece(sheet,[xs[i],ys[r],xs[i+1],ys[r+1]]);
            const pose=await fit(cell,Math.round(s*cell.w),Math.round(s*cell.h),{fill:true});
            pose.dx=dx[i]||0;
            parts.push(pose);
        }
        await strip(name,parts,w,h,{anchor});
    }
}
async function tiles(n,cells,cols,rows){
    const inputs=[];
    for(let k=0;k<cells.length;k++){
        const image=cells[k].buf;
        for(let i=0;i<cols;i++)for(let j=0;j<rows;j++){
            const png=await sharp(image).extract(block(i*16,j*16,i*16+16,j*16+16)).png().toBuffer();
            inputs.push({input:png,left:(k*cols+i)*18,top:j*18});
        }
    }
    await save(empty(18*cols*cells.length,18*rows).composite(inputs),n);
}
async function hardware(){
    const get=(r,w,h,flip=false)=>piece('Hardware',r).then(a=>fit(a,w,h,{fill:true,flip}));
    const chests=[];
    for(let i=0;i<4;i++)chests.push(await get([384*i,0,384*(i+1),282],48,32));
    await tiles('CaptainsLock',chests.slice(0,2),3,2);
    await tiles('OldGoldLock',chests.slice(2),3,2);
    await tiles('MotherSalt',[await get([0,282,384,573],64,48)],4,3);
    // One connected stalk, with three stages for the remaining height.
    const tips=[];
    for(let h=1;h<=3;h++)for(let i=0;i<3;i++){
        const a=await piece('Upwell',[418*i,h===1?0:420,418*(i+1),h===1?420:1254]);
        const icon=await fit(a,16,16*h,{fill:true});
        tips.push({buf:await empty(16,48).composite([{input:icon.buf,left:0,top:0}]).png().toBuffer()});
    }
    await tiles('CoralSprig',tips,1,3);
    const crystal=await fit(await piece('Upwell',[0,0,418,420]),30,30);
    await strip('UpwellingCoral',[crystal],32,32);
    const folded=await get([704,785,1081,1024],39,16);
    const open=await get([1081,785,1536,1024],72,32);
    const half=await fit(await piece('Gear',[996,255,1262,500]),53,34);
    await strip('SailingWing_Wings',[folded,half,open,half],80,56,{anchor:.38});
    for (let [name,x1,y1,x2,y2,w,h] of [
        ['DriftParcel',384,282,768,573,34,32],
        ['RainHarpoon',0,573,389,785,70,22],
        ['HarpoonStock',0,573,241,785,44,22],
        ['LegionCannon',390,573,780,785,58,24],
        ['LetterPistol',780,573,1145,785,40,20],
        ['Bolt',1145,573,1536,785,40,8],
        ['Shell',0,785,380,1024,16,16],
        ['Shard',380,785,704,1024,22,12],
    ])await strip(name,[await get([x1,y1,x2,y2],w,h)],w,h);
}
async function scenery(){
    const data=[
        [0,239,[0,230,564,1030,1330,1536],'FarBoat0 FarBoat1 FarBoat2 FarBoat3 FarBoat4',[112,160,238,170,104]],
        [239,570,[0,672,1090,1536],'Flagship Dhow Junk',[380,214,233]],
        [570,837,[0,511,1118,1536],'HangingReef HighPool SkyBank',[295,360,248]],
        [837,1024,[0,377,779,1536],'Derelict HalfMast Mist',[176,194,520]]
    ];
    for(let [y0,y1,edges,names,sizes] of data)for(const [i,n] of names.split(' ').entries()){
        let cell=await piece('Distant',[edges[i],y0,edges[i+1],y1],n==='Mist'?30:5);
        await save(cell.png.resize(sizes[i]),n);
    }
}
async function build(){
    fs.mkdirSync(dir,{recursive:true});
    const groups={goods,towns,actors,hardware,scenery,surfaces,rooms};
    const selected=process.argv.slice(2);
    for(const name of selected.length?selected:Object.keys(groups)){
        if(!Object.hasOwn(groups,name))throw Error('Unknown sheet group '+name);
        await groups[name]();
    }
}
build().catch(e=>{console.error(e); process.exitCode=1;});
// Import the four painted materials as 7 x 5 contiguous cells. The exposure
// masks occupy separate rows so paint, slopes, half-blocks and world lighting
// can still go through vanilla tile drawing.
async function surfaces(){
    const w=112,h=80;
    for(const [k,name] of ['DeckTimber','KeelTimber','SaltLedge','GeodeRock'].entries()){
        const x=(k%2)*627,y=(k>>1)*627;
        const base=await sharp(src('Timber')).extract(block(x+3,y+3,x+624,y+624))
            .resize(w,h,{fit:'fill'}).removeAlpha().raw().toBuffer();
        const wide=7*18,high=16*5*18;
        const data=Buffer.alloc(wide*high*4);
        for(let mask=0;mask<16;mask++)for(let j=0;j<h;j++)for(let i=0;i<w;i++){
            const target=((j+2*Math.floor(j/16)+mask*90)*wide+i+2*Math.floor(i/16))*4;
            const across=(i&15),down=(j&15);
            const cap=(mask&1)&&down<2, side=(mask&4)&&across<1;
            const shade=(mask&2)&&down>=14,back=(mask&8)&&across>=15;
            for(let n=0;n<3;n++){
                let v=base[(w*j+i)*3+n];
                if(cap||side) {
                    let tip=[ [255,195,95],[196,147,111],[255,248,239],[135,214,255] ][k][n];
                    const amount=cap ? down===0 ? .78 : .34 : .36;
                    v=v*(1-amount)+tip*amount;
                }
                if(shade||back)v*=shade&&down===15?.32:.60;
                data[target+n]=Math.min(255,v);
            }
            data[target+3]=255;
        }
        const raw={width:wide,height:high,channels:4};
        await save(sharp(data,{raw}),name);
        await save(sharp(data,{raw}).extract(block(36,1350,52,1366)),name+'Block');
    }
}
// Chamber paintings are imported at 16px per wall, tile-aligned with the
// excavation in SoundingRooms. Each piece belongs to the wall behind it.
// The exposed mast must be transparent between the ropes and above the yard.
async function rooms(){
    const props={
        mast:['Rigging',[0,0,506,511]],wheel:['Rigging',[512,0,1019,511]],
        loft:['Rigging',[1024,0,1536,511]],oillamp:['Rigging',[0,512,480,1024]],
        casks:['Rigging',[486,512,1059,1024]],ladder:['Rigging',[1084,531,1536,995]],
        tooth:['Spar',[0,0,505,511]],lilac:['Spar',[512,0,1006,511]],
        arch:['Spar',[1009,0,1536,511]],prism:['Spar',[0,512,501,1024]],
        shelf:['Spar',[506,512,989,1024]],haul:['Spar',[990,512,1536,1024]]
    };
    async function leaf(n,w,h,left,top,shade=1,flip=false){
        const a=await piece(...props[n],1);
        if(shade!==1)a.png=a.png.modulate({brightness:shade});
        const icon=await fit(a,w,h,{flip,fill:true});
        return {input:icon.buf,left,top};
    }
    const painting=y=>sharp(src('Chambers')).extract(block(0,y,1254,y+627));
    const cabin=await painting(0).resize(848,480,{fit:'fill'}).png().toBuffer();
    const panel=async (x,y,w,h,across,high,at,v)=>{
        const buf=await sharp(cabin).extract(block(x,y,x+w,y+h)).resize(across,high,{fit:'fill'}).png().toBuffer();
        return {input:buf,left:at,top:v};
    };
    await save(empty(848,480).composite([
        await panel(247,153,601,327,848,224,0,256),
        await panel(0,146,244,198,240,128,0,128),
        // Register hard props one pixel inside the planking. When the
        // deck is intact the base disappears under it, with no light gap.
        await leaf('mast',245,256,243,2,1.09),
        await leaf('wheel',90,96,612,161),
        await leaf('loft',125,113,483,144,.94),
        await leaf('oillamp',18,48,513,160,1.28),
        await leaf('casks',89,51,752,206,.84),
        await leaf('casks',83,44,16,308,.8,true),
    ]),'Cabin');
    const grotto=await painting(627).resize(816,432,{fit:'fill'}).png().toBuffer();
    await save(sharp(grotto).composite([
        await leaf('arch',151,123,276,276,.54),
        await leaf('haul',92,77,51,99,.85),
        await leaf('lilac',90,87,548,25,.7),
        await leaf('tooth',134,121,148,14,.78),
        await leaf('prism',89,108,153,247,.81),
        await leaf('shelf',99,63,434,315,.82,true),
        await leaf('shelf',127,74,233,116,.67)
    ]),'Grotto');
    await save(empty(16,32).composite([await leaf('ladder',13,32,2,0)]),'Rungs');
}
