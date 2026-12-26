"""Original attack and contact Foley, mono PCM16. s = offset in milliseconds."""
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io.wavfile import write

dst=Path(__file__).resolve().parents[2]/'Aftertides/Sounds/Impact'
r=44100
t=np.arange(r)/r
result=np.zeros_like(t)
def put(x,s,level,ms,rise):
    a=round(r*s/1000)
    attack=np.minimum(1,t*1000/rise)**1.56
    result[a:]+=level*(x*attack*np.exp(-np.maximum(0,1000*t-rise)/ms))[:r-a]
def rasp(s,low,high,level,ms,rise=.5,flutter=0):
    q=rng.normal(size=r)
    x=sosfilt(butter(2,[low,high],fs=r,btype='bandpass',output='sos'),q)
    put(x/x.std()*(.74+.26*np.cos(6.283*t*flutter)),s,level,ms,rise)
def bend(s,f0,f1,level,ms,speed=13,rise=.36,vib=0):
    dt=speed*.001
    phase=f1*t+(f0-f1)*dt*(1-np.exp(-t/dt))
    put(np.sin(2*np.pi*phase+vib*np.sin(117*t)),s,level,ms,rise)
def metal(s,hz,amp,ms):
    for j,a in enumerate((1,1.54,2.75,4.27,5.63)):
        bend(s+.66*j,hz*a*1.023,hz*a,amp/(1+j*.84),ms/(1+.23*j))
def thump(s,hz,amp):
    bend(s,287,hz,amp,74)
    bend(s+2,620,hz*2,.37*amp,34)
    rasp(s,186,1776,.42*amp,16)
    rasp(s,2700,8150,.26*amp,8)
def gust(s,rise,weight):
    rasp(s,109,544,.43*weight,58,rise)
    rasp(s+rise*.35,577,2082,.28*weight,49,rise*.71)
    rasp(s+rise*.36,1920,7600,.13*weight,35,rise*.6)
def chips(start,count,spacing,amp,hz):
    for j in range(count):
        hz0=rng.uniform(.61,1.27)*hz
        rasp(start+j*spacing+rng.random()*4,hz0*.68,hz0*1.46,amp*(1-.8*j/count),rng.uniform(3,12))
def save(name,length,wet=.081):
    global rng
    dry=result.copy()
    for i,delay in enumerate((21,36,62,105)):
        k=round(delay*r/1000)
        result[k:]+=dry[:-k]*wet/(1+i*.41)
    x=sosfilt(butter(2,41,fs=r,btype='highpass',output='sos'),result)[:round(r*length)]
    gate=np.minimum(1,np.arange(len(x))[::-1]/(.024*r))
    write(dst/(name+'.wav'),r,(np.tanh(x*1.37)*gate*29600).astype('int16'))
    result.fill(0)
    rng=np.random.default_rng(int.from_bytes(name.encode()))

rng=np.random.default_rng(9183)
# Wet edge, a short breath of negative pressure, then water tears.
rasp(0,1400,5600,.16,18,16)
metal(19,1434,.095,79)
bend(1,240,522,.23,51,50)
save('Silkdraw',.28)
gust(0,31,1)
bend(9,1100,128,.28,56,41)
rasp(31,3370,9310,.16,59,3,62)
save('Shear',.31)
gust(8,26,.65)
chips(1,13,7,.14,2700)
rasp(23,253,1831,.23,65,17,38)
save('Foambreak',.34)
gust(0,94,.57)
metal(4,651,.14,77)
save('Lever',.29)
gust(0,48,1.15)
bend(21,560,59,.47,82,23)
rasp(52,150,690,.35,100,4,47)
save('Downstroke',.42)
thump(0,85,.66)
metal(3,1317,.22,77)
rasp(8,800,4670,.28,55,1,81)
chips(22,8,7,.17,3960)
save('Nick',.29)
# Catch seats before the backblast. The shell has a distinct detonation.
for i,s in enumerate((0,21,33)):
    rasp(s,428,4119,.29,6)
    metal(s,651-i*91,.24,14)
save('Breechlock',.17)
thump(0,68,.87)
rasp(0,672,6700,.48,21)
rasp(12,101,838,.37,91,1,32)
bend(9,1550,177,.14,65,40)
metal(64,487,.18,55)
save('Muzzle',.41)
thump(0,54,1.14)
rasp(0,290,3400,.6,42)
rasp(17,83,403,.38,123,10,34)
chips(24,14,9,.27,1775)
save('Wildfire',.56,.18)
# White heat. A crystal resonance briefly survives the rush of air.
bend(0,524,1834,.13,89,47)
rasp(1,820,3904,.27,44,49)
save('Canticle',.33)
bend(0,1512,276,.22,41,20)
rasp(0,512,7104,.32,29)
save('Sunray',.21)
gust(0,5,.92)
metal(4,740,.19,114)
bend(0,395,78,.48,107)
save('Dayfire',.46,.21)
thump(0,107,.72)
metal(4,1570,.15,85)
chips(9,11,7,.15,5128)
save('Sunburst',.33)
# Jade guardian. Modulated formants, paws, then ceramic debris.
for name,pitch,gain in [('Lioncall',221,.24),('Lioncoil',154,.39)]:
    for j in [1,2,3,5]:bend(0,pitch*j,pitch*.44*j,gain/j,137,58,13,2)
    rasp(3,132,677,.25,116,15,54)
    rasp(7,684,1052,.13,98,27,54)
    save(name,.41)
gust(0,42,.82)
bend(8,321,61,.23,85)
save('Lionfall',.31)
thump(0,62,.98)
for j,d in enumerate([3,13,39,55,92]):
    metal(d,1820-221*j,.21/(1+j*.25),35)
chips(9,16,6,.26,3910)
save('Jadebreak',.36)
# A short electrical leader, followed by the much wider discharge crack.
rasp(0,380,3800,.35,76,33,132)
bend(0,272,814,.22,53,57,18,3)
save('Surgecall',.29)
rasp(0,720,5220,.49,37,37,188)
chips(0,7,6,.17,4114)
save('Livewire',.18)
thump(0,126,.69)
for k in [1,4,9,22,44]:
    rasp(k,430,7200,.43,6)
bend(0,672,83,.26,88,24,1,6)
rasp(8,431,2113,.32,62,1,121)
save('Ampere',.31)
