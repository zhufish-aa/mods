"""Original event Foley. All frequencies in Hz and delays in ms."""
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io.wavfile import write

root=Path(__file__).resolve().parents[2]/'Aftertides/Sounds/Impact'
rate=44100
t=np.arange(rate)/rate
rng=np.random.default_rng(910297)
track=0*t
def strike(at,tail,rise,level,x):
    onset=round(rate*.001*at)
    env=np.minimum(1,t*1000/rise)**1.73*np.exp(-np.maximum(0,t*1000-rise)/tail)
    track[onset:]+=level*(env*x)[:len(track)-onset]
def sweep(at,hi,lo,amp,decay,slide=14,rise=.36):
    s=slide/1000
    phi=lo*t+(hi-lo)*s*(1-np.exp(-t/s))
    strike(at,decay,rise,amp,np.sin(np.pi*2*phi))
def noise(at,a,b,amp,tail,rise=.36,flutter=0):
    x=sosfilt(butter(2,(a,b),fs=rate,btype='bandpass',output='sos'),rng.normal(size=len(t)))
    strike(at,tail,rise,amp,x/x.std()*(.73+.27*np.cos(t*2*np.pi*flutter)))
def crack(at,n,gap,amp):
    for i in range(n):
        f=rng.uniform(1200,4300)
        noise(at+i*gap+rng.random()*gap,f*.42,f*2.1,amp*(1-.75*i/n),rng.uniform(1.3,5.7))
def snap(at,f,l):
    sweep(at,f*5,f,l,47,7)
    noise(at,235,2180,l*.58,13)
    noise(at,3720,10000,l*.39,5)
def ring(at,hz,amp,tail):
    for i,r in enumerate([1,1.456,2.283,3.711,4.09]):
        sweep(at+i*.69,hz*r*1.02,hz*r,amp/(1+i),tail/(1+i*.55))
def save(name,duration):
    x=track.copy()
    for i,d in enumerate([861,1494,3062]):
        track[d:]+=x[:-d]*.075/(1+i)
    k=round(rate*.001*duration)
    y=sosfilt(butter(2,52,fs=rate,btype='highpass',output='sos'),track)[:k]
    y*=np.minimum(1,np.arange(k)[::-1]/640)
    write(root/(name+'.wav'),rate,(np.tanh(1.58*y)*29200).astype('int16'))
    track.fill(0)

# Heavy handle, rising blade, needle thrust, descending cut and hot wake.
ring(0,963,.15,33)
noise(0,438,2298,.27,12)
save('Hilt',136)
noise(0,273,1597,.47,47,41)
noise(25,1389,8709,.33,27,17)
sweep(1,490,170,.41,57,27,31)
ring(45,1740,.20,74)
save('Flour',285)
sweep(0,1760,323,.30,47,17,7)
sweep(0,333,75,.55,48,23,9)
noise(3,865,6800,.43,24,6)
ring(12,3151,.16,39)
save('Impale',223)
noise(0,119,880,.58,69,53)
noise(18,630,4657,.38,42,42)
sweep(35,377,53,.72,95,24,18)
ring(38,664,.26,73)
save('Felling',418)
noise(0,71,570,.33,99,24,25)
noise(8,326,5155,.23,84,21)
crack(16,15,8,.23)
save('Scald',458)
# Charge holds its high register until the latch. No continuous loop.
# A bowed edge and increasing air pressure. One continuous pitch
# envelope avoids six conspicuous rising beeps.
for f,w in ((323,.1),(327,.076),(953,.046),(1783,.032)):
    sweep(3,f*.75,f*1.17,w,97,410,611)
noise(0,240,930,.21,128,608,12)
noise(183,1852,6420,.15,88,504,34)
crack(602,7,13,.086)
save('Drawtime',814)
ring(0,2387,.33,68)
noise(0,2236,7230,.23,9)
sweep(0,777,243,.41,38,16)
save('Latch',285)
sweep(0,2400,288,.29,116,34,11)
noise(0,446,3186,.37,38,29,46)
noise(38,83,433,.4,71,27)
save('Severance',277)
snap(0,64,.86)
sweep(1,268,53,.72,106,29)
noise(3,235,1261,.54,65,4)
ring(10,368,.29,142)
crack(24,9,11,.21)
save('Snapback',495)
snap(0,94,.72)
noise(1,169,1538,.59,28)
noise(3,3210,9215,.25,14)
ring(3,1368,.23,74)
ring(8,2142,.12,51)
crack(18,5,6,.24)
save('Tinsel',373)
# Twin rails: charging contact, accelerating slug, vent, brittle arc.
sweep(0,831,2843,.17,13,18,17)
noise(0,3390,8200,.17,16)
save('Magnetize',84)
sweep(0,966,80,.78,42,9)
noise(0,127,2257,.52,27)
noise(0,2150,11758,.28,7)
sweep(4,2280,286,.24,58,26)
noise(11,132,482,.46,43,7)
crack(6,5,3,.21)
save('Coilgun',229)
noise(0,1600,7870,.22,40,9)
ring(2,1771,.14,38)
save('Blowoff',132)
sweep(0,263,73,.58,42,12)
noise(0,2481,7101,.29,12)
sweep(3,2844,432,.19,32,18)
crack(2,10,5,.33)
noise(2,375,3823,.34,22)
save('Ionspall',166)
# Distinct one-shot call, motion and contact sounds per familiar.
noise(0,972,4759,.21,66,11,43)
ring(17,1975,.15,93)
ring(63,3237,.12,127)
save('Kindlewing',385)
noise(0,1502,6222,.28,38,11,63)
sweep(2,1047,526,.10,28,12)
save('Pollen',176)
# Small airy ignition, brittle pops rather than a heavy impact.
noise(0,515,4929,.42,16)
noise(0,205,724,.39,50,6)
crack(1,6,4,.48)
crack(38,11,10,.29)
ring(12,2352,.25,68)
ring(51,3571,.12,59)
save('Cinderpop',301)
for j in range(3):
    noise(j*28,380,3150,.35,7)
    ring(j*28,881+j*38,.13,17)
save('Ratchetup',164)
noise(0,890,4530,.33,28,16)
sweep(1,343,101,.34,37,22)
noise(10,2781,9392,.18,35,14)
save('Piston',225)
# Metal striking a stop, return spring and an exhaust hiss.
snap(0,73,.84)
noise(0,154,962,.44,29)
ring(3,652,.36,97)
ring(8,2313,.17,46)
ring(39,438,.18,58)
noise(45,2580,6824,.27,61,9,77)
noise(49,837,2587,.12,65,14)
save('Clangor',342)
ring(0,1328,.19,121)
sweep(11,871,1732,.11,49,28,10)
noise(0,490,1456,.16,92,31)
save('Seaglass',395)
noise(0,165,940,.32,65,31,28)
noise(0,1057,2964,.29,58,23)
save('Siphon',238)
# Fluid cavity, collapsing spray and several rising bubbles. A delayed
# smaller drop separates from the jet after the crown folds in.
noise(1,99,380,.48,58,12)
noise(1,490,2750,.42,79,5,35)
noise(7,2190,8931,.26,88,17,19)
sweep(0,144,58,.47,72,29)
for j in range(14):
    f=rng.uniform(410,1674)
    sweep(rng.uniform(7,118),f,f*1.54,rng.uniform(.08,.17),rng.uniform(7,19),12)
sweep(134,394,733,.17,32,26)
noise(126,410,3529,.21,53,9)
save('Splume',382)

# 79. The pressurized discharge and the quieter return share the same
# low resonance. A separate, short splash only fires on real contact.
noise(0,103,790,.42,112,4)
noise(4,1304,7100,.23,135,13,24)
noise(14,367,3100,.32,102,16,15)
sweep(0,286,63,.76,73,28)
sweep(18,830,132,.29,140,63,24)
for j in range(13):
    f=rng.uniform(360,1650)
    sweep(rng.uniform(15,153),f*.65,f*1.11,.12,11,13)
save('JetCast',460)
noise(0,245,1530,.34,94,42)
noise(17,1128,6508,.28,76,36,17)
sweep(14,120,385,.26,87,94,33)
noise(115,182,781,.30,66,58)
save('JetBack',342)
sweep(0,263,76,.78,55,19)
noise(0,265,1542,.48,39,1)
noise(1,1181,6413,.38,45,4)
noise(6,272,2075,.26,108,21,14)
for j in range(18):
    f=rng.uniform(350,2320)
    sweep(rng.uniform(2,82),f,f*1.52,rng.uniform(.08,.19),rng.uniform(6,19),15)
save('HydroBurst',324)
