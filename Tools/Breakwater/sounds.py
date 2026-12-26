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

# No musical material. Damped modes, filtered turbulence and dry contacts
# use independent random seeds. The attack clocks never schedule an impact.
rng=np.random.default_rng(215833)
# Sword. The grip catches first, then the tip outruns the hilt.
rasp(0,810,3010,.19,33,14)
gust(12,39,1.09)
bend(16,1080,130,.26,71,47,19)
metal(27,761,.084,72)
save('IvoryThrust',.28)
gust(0,35,.78)
bend(2,117,629,.29,46,33,9,.7)
rasp(22,1812,9210,.16,32,3)
save('SteelLift',.18)
gust(0,40,.93)
bend(6,535,103,.39,66,47,30)
chips(37,6,11,.19,3170)
save('SteelDrop',.26)
rasp(3,120,911,.31,107,118,27)
bend(1,62,211,.34,117,94,68,2.1)
metal(61,617,.12,91)
rasp(74,1292,7800,.21,63,64,47)
save('FurnaceDraw',.23)
gust(0,52,1.28)
bend(18,592,55,.48,126,39,27,1.2)
rasp(43,53,312,.49,96,11)
save('FurnaceSwing',.43)
bend(0,147,39,.47,114,43)
rasp(2,59,683,.5,142,4,24)
rasp(7,617,4600,.34,88,16)
chips(22,17,9,.19,3321)
save('SolarRush',.61,.12)
thump(0,64,1.05)
rasp(1,403,7160,.59,19,.3)
metal(2,430,.35,109)
metal(36,863,.104,124)
rasp(9,114,421,.55,56,3)
chips(23,13,8,.24,4340)
save('Cleave',.49,.14)
# Glaive. Blade tips alternate past the ear, ending in a dry hand catch.
gust(1,24,.8)
bend(2,1445,267,.17,52,21,6)
metal(19,1391,.094,43)
save('ReefSlice',.22)
for i,s in enumerate([0,49,94,151,191,227]):
    rasp(s,520,3321,.38 if i in (0,5) else .25,14,12)
    bend(s,980+i*23,237,.21,21,13,4)
rasp(2,154,622,.25,112,21,21)
save('Wheelspin',.31)
thump(0,171,.65)
metal(2,986,.26,43)
rasp(4,682,2831,.3,17)
save('HiltClack',.17)
gust(0,51,.97)
bend(2,683,148,.27,69,32,19,2.2)
metal(38,970,.19,68)
save('TwinShear',.29)
thump(0,104,.75)
rasp(0,1182,6371,.39,28)
metal(1,1111,.24,58)
bend(12,2298,816,.17,44,31,3,1.3)
chips(12,6,7,.16,5310)
save('Grind',.25)
# Water. Short rising bubbles are partially masked by the collapsing spray.
def drops(start,count,power):
    for i in range(count):
        x=rng.uniform(324,1781)
        s=start+rng.exponential(53)
        bend(s,x,x*rng.uniform(1.35,2.46),rng.uniform(.06,.21)*power,13,7,.79)
rasp(0,427,2890,.27,94,73,31)
bend(1,241,72,.39,120,62,12,2.1)
drops(10,23,.63)
save('DrawWater',.26)
rasp(0,60,439,.54,132,6,15)
rasp(11,438,3505,.33,123,27,42)
rasp(54,2100,8230,.18,135,45,65)
bend(1,215,48,.61,136,51)
drops(22,54,1.05)
chips(52,30,9,.16,3800)
save('DeepVent',.64,.14)
thump(0,82,.61)
rasp(0,435,4871,.34,32)
drops(2,18,1.43)
save('Foamshock',.29)
# Oak stock and a splitting bolt vs an elastic draw and brittle crystal.
def knock(s, weight):
    # Hollow, inharmonic modes of the body and catch. No long bass drum.
    for hz,amp,duration in [(249,.82,22),(473,.42,15),(781,.31,12),(1437,.23,9)]:
        bend(s,hz*1.037,hz,amp*weight,duration)
    rasp(s,360,4708,.53*weight,7)
knock(0,.98)
rasp(0,2215,9350,.33,9)
rasp(7,233,887,.22,27,3,92)
knock(26,.51)
metal(30,633,.13,19)
save('StockKick',.16,.048)
chips(0,7,3.5,.32,3861)
bend(0,1411,379,.13,29,26,1,3.2)
rasp(0,683,3401,.27,21)
save('ShedCase',.135)
thump(0,124,.74)
for i in (2,8,22):
    rasp(i,448,2731,.4,8)
knock(17,.52)
chips(6,9,7,.21,4807)
save('Splitwood',.20,.054)
rasp(0,980,2640,.21,41,23,83)
bend(1,261,853,.19,43,41,29,2.8)
save('SilkTension',.12)
gust(0,15,.52)
bend(0,1924,327,.37,52,17,2)
for k in (1,2.08,3.22,4.37):
    bend(.7*k,457*k,349*k,.33/k,77,31,1,.91*k)
rasp(5,192,811,.16,21)
save('PrismSnap',.28)
thump(0,91,.6)
rasp(0,1054,6344,.27,22)
for i,d in enumerate([0,6,15,36,49,73]):
    metal(d,[1422,958,2310,1943,2951,1223][i],.19 if i<2 else .093,86)
chips(7,16,6,.18,4193)
save('Starcrack',.38,.124)
