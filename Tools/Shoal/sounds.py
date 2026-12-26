"""Original event Foley. All frequencies in Hz and delays in ms."""
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io.wavfile import write

root=Path(__file__).resolve().parents[2]/'Aftertides/Sounds/Impact'
rate=44100
t=np.arange(rate)/rate
rng=np.random.default_rng(357711)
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

# Crystal charge, a light bolt, the beam discharge and a brittle impact.
sweep(0,430,1670,.13,27,39,48)
ring(25,1384,.096,44)
noise(0,780,4260,.15,31,63)
save('Polarize',153)
for n,f,level in [('Leader',147,.45),('Backstroke',78,.71)]:
    sweep(0,f*6,f,level,51,19)
    noise(1,613,4270,.24,47,8,43)
    sweep(6,1150,f*2,.17,39,28)
    noise(11,62,482,.41,63,15,24)
    if n=='Backstroke':
        noise(34,91,953,.33,73,29,19)
        ring(17,855,.11,36)
    save(n,340)
snap(0,84,.81)
sweep(2,418,73,.47,42,10)
ring(3,1760,.17,49)
noise(2,181,1720,.41,40,2)
crack(8,6,8,.32)
save('AstralBurst',201)
# Wood flex and snapping string. Arrow rush is pitched down very quickly.
noise(0,532,1870,.26,14,42,88)
sweep(1,367,715,.17,26,28,29)
save('Yewdraw',116)
snap(0,158,.66)
sweep(0,413,181,.24,53,28)
noise(6,1240,8530,.29,38,7)
noise(25,385,3067,.24,43,13)
sweep(33,2490,905,.08,25,34,13)
save('Fletching',217)
snap(0,99,.71)
noise(2,515,2960,.36,27,3)
crack(3,6,5,.28)
save('Barb',177)
# Steel action, short powder report and brass. No cycling sound on impact.
for k in (0,15):
    ring(k,769+k*12,.19,16)
    noise(k,870,5530,.31,6)
save('Ratchet',71)
snap(0,64,.82)
noise(1,98,687,.6,44,2)
noise(2,1700,7920,.45,18)
sweep(9,368,81,.42,56,21)
noise(27,180,1528,.41,42,4,39)
save('Carbine',267)
ring(1,2254,.29,37)
ring(43,1909,.18,32)
save('Brassfall',183)
snap(0,112,.67)
ring(3,856,.23,32)
noise(4,465,3071,.33,16)
crack(6,5,6,.31)
save('HotChip',177)
# Short wing beats and seed impacts. The calf call rises out of a low wash.
sweep(0,1120,2570,.21,52,49,13)
noise(0,150,1660,.23,71,17,58)
save('Nectar',245)
noise(0,240,2809,.42,28,4,69)
sweep(0,2463,731,.17,16,11)
save('Flit',118)
sweep(1,489,1456,.41,18,7)
noise(1,1480,4226,.25,16)
save('Dew',112)
sweep(0,419,907,.19,89,83,33)
noise(1,148,860,.3,89,15)
save('Orcacall',340)
noise(0,132,1019,.42,57,72)
noise(15,946,6241,.21,58,57,49)
save('Upswell',282)
snap(0,86,.52)
noise(1,288,7123,.34,53,6)
for i in range(9):
    f=rng.uniform(370,1750)
    sweep(7+i*10,f,f*1.6,.098,16,7)
save('Brine',216)
