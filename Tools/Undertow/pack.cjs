// Import the original transparent ImageGen atlas. The two point measurements
// in each row are the grip and muzzle, in source pixels. See WakeGrip.DrawWeapon.
const path = require('node:path');
const sharp = require('sharp');
const root = path.resolve(__dirname, '../../Aftertides/Assets/Armory/Weapons');

const clear = {r:0,g:0,b:0,alpha:0};
const rows = [
    ['OceanCadenza',   0, 354, 222,185, 993],
    ['SandFerry',    354, 651, 255,514, 990],  // mouths at 451 and 501
    ['PupilMirror',  651, 908, 218,777,1003],
    ['LunarEstuary', 908,1188, 216,1042,1004], // points at 994 and 1090
    ['UmbraFolio',  1188,1536, 224,1336, 977],
];
async function pack(atlas, [key, top, bottom, gx, gy, tip]) {
    const row = () => sharp(atlas).extract({left:0, top, width:1024,height:bottom-top});
    const scale = 63 / (tip-gx);
    const left = 30-Math.round(gx*scale), y = 36-Math.round((gy-top)*scale);
    const held = await row().resize({width: Math.round(1024*scale)}).png().toBuffer();
    await sharp({create:{width:128,height:72,channels:4,background:clear}})
        .composite([{input:held,left,top:y}]).png().toFile(path.join(root,key+'Held.png'));
    const diagonal = await row().rotate(-45,{background:clear}).png().toBuffer();
    const icon = await sharp(diagonal).trim({threshold:32}).png().toBuffer();
    await sharp(icon).resize(52,52,{fit:'contain',background:clear}).png().toFile(path.join(root,key+'.png'));
}
function importRows(folder, measurements) {
    const atlas = path.join(folder, 'Armory.png');
    return Promise.all(measurements.map(row => pack(atlas, row)));
}
module.exports = importRows;
if(require.main===module)importRows(__dirname,rows).catch(e=>{console.error(e);process.exitCode=1;});
