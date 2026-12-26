// Measurements on the original ImageGen sheet. Stock, trigger and muzzle
// are distinct points. Held offsets are corrected by WakeGrip before aiming.
require('../Undertow/pack.cjs')(__dirname, [
    ['Draftsman',       0, 360, 295, 182, 997],
    ['EmberLift',     360, 677, 152, 576, 986],
    ['PlumeSpool',    677, 968, 304, 864, 923],
    ['PilgrimLine',   968,1278, 320,1093,1001],
    ['GiltEscapement',1278,1536,222,1388,1010]
]).catch(e=>{console.error(e);process.exitCode=1;});
