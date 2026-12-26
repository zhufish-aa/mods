// Source rows, handle (x,y), tip x. Vertical tip offsets relative to each
// handle are applied in WakeGrip after mirroring and before rotation.
const importRows = require('../Undertow/pack.cjs');
importRows(__dirname, [
    ['ReedCurtain',   0, 348, 160, 222,1002],
    ['HourTulip',   348, 618, 180, 485,1008],
    ['FugueReel',   618, 901, 266, 768,1000],
    ['GlassCorsage',901,1160, 184,1036,1009],
    ['ShoreOfAll', 1160,1536, 156,1310,1008],
]).catch(e=>{console.error(e);process.exitCode=1;});
