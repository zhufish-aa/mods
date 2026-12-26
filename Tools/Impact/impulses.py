"""Original non-musical SFX. Noise bursts, compressed air and struck metal modes.
Rendered dry, one-shot, 44.1 kHz mono PCM. The game places them at the event."""
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io.wavfile import write
from pathlib import Path

rate=44100
dest=Path(__file__).resolve().parents[2]/'Aftertides/Sounds/Impact'
dest.mkdir(exist_ok=True)
rng=np.random.default_rng(1058)

def start(length):
    global t,y
    t=np.arange(round(rate*length))/rate
    y=np.zeros_like(t)

def add(delay,wave):
    n=round(delay*rate)
    if n<len(y):y[n:]+=wave[:len(y)-n]

def knock(d,f,p,decay,level,drop=.012):
    # A pitched transient loses tension very quickly.
    a=2*np.pi*(t*f+p*drop*(1-np.exp(-t/drop)))
    add(d,level*np.sin(a)*np.exp(-t/decay))

def air(d,lo,hi,rise,tail,level):
    noise=rng.normal(size=len(t))
    z=sosfilt(butter(2,[lo,hi],'bandpass',fs=rate,output='sos'),noise)
    env=np.minimum(1,t/rise)**1.45*np.exp(-np.maximum(t-rise,0)/tail)
    add(d,z/max(1e-8,z.std())*env*level)

def metal(d,f,level,life):
    for j,k in enumerate([1,1.63,2.74,3.93,5.71]):
        knock(d+.0006*j,f*k,15,life/(1+.26*j),level*(1-.149*j))

def print_wave(name,echo=.0):
    if echo:
        dry=y.copy()
        for lag in [.0421,.0637,.0903,.1392]:
            add(lag,dry*echo*.044/lag)
    z=sosfilt(butter(2,42,'highpass',fs=rate,output='sos'),y)
    z=np.tanh(z*1.21)*np.minimum(1,(t[-1]-t)/.028)
    write(dest/(name+'.wav'),rate,np.int16(z*28300))

start(.31)
air(0,115,740,.074,.043,.19)
air(.04,520,3000,.041,.016,.095)
metal(.022,387,.068,.045)
print_wave('Haul')
start(.57)
knock(0,55,172,.095,.77,.02)
air(0,120,520,.003,.083,.4)
air(.002,1400,7900,.0008,.031,.22)
metal(.004,539,.21,.13)
for i in range(13):
    d=.079+rng.random()*.205
    air(d,280,2160,.0007,.009,.103)
    knock(d,130+rng.random()*330,76,.023,.17)
print_wave('Anvil',.23)
for heavy in [False,True]:
    start(.29)
    air(0,126,1370,.059 if heavy else .035,.03,.26)
    air(.016,654,4400,.024,.026,.088)
    if heavy:
        metal(.018,952,.083,.06)
        knock(.067,72,250,.052,.55)
    print_wave('Load' if heavy else 'Rush')
for name,f,grit in [('Smash',103,.06),('Ruin',58,.09),('Crush',85,.074)]:
    start(.41)
    air(0,100,680,.0011,grit,.33)
    air(0,500,8700,.0006,.012,.43)
    knock(.001,f,282,.059,.84)
    knock(.018,f*.85,151,.071,.52,.009)
    air(.024,251,3100,.004,.021,.28)
    if name!='Smash':
        air(.039,62,230,.002,.089,.31)
        metal(.011,753 if name=='Crush' else 339,.12,.061)
    if name=='Ruin':
        knock(.042,49,87,.103,.84,.018)
        air(.024,68,271,.004,.089,.38)
        air(.041,1342,6424,.005,.026,.21)
    print_wave(name,.2)
start(.49)
air(0,110,414,.0006,.059,.59)
air(.001,917,9500,.001,.015,.45)
air(.008,352,2200,.003,.062,.27)
knock(.002,74,174,.057,.61,.009)
metal(.013,1470,.091,.05)
for d in (.073,.118):
    air(d,460,6800,.0003,.008,.116)
    metal(d,1011,.077,.019)
air(.025,80,501,.007,.09,.19)
air(.036,4380,9330,.001,.03,.08)
metal(.089,1770,.078,.055)
print_wave('Report',.31)
for name in ['ExitWound','Break']:
    start(.29)
    air(0,480,4500,.001,.022,.35)
    air(.007,300,770,.0004,.041,.25)
    knock(.001,120,420,.033,.63)
    metal(.009,1271,.13,.04)
    if name=='Break':
        for k in range(5):air(.021+.012*k,680,7500,.001,.013,.19)
    print_wave(name,.14)
start(.59)
air(0,124,456,.082,.08,.16)
air(.07,236,1600,.057,.097,.221)
air(.087,1430,7800,.063,.094,.12)
knock(.103,86,181,.071,.51)
for j in range(71):
    f=rng.uniform(360,2400)
    knock(.095+rng.random()*.37,f,-f*.32,.003+rng.random()*.01,.043)
air(.125,1100,6800,.051,.147,.083)
air(.151,460,1863,.031,.081,.109)
print_wave('Boil',.13)
start(.28)
air(.002,422,4732,.007,.04,.213)
knock(.001,102,203,.043,.37)
air(.024,1200,6600,.003,.024,.17)
print_wave('SplashHit',.14)
start(.39)
metal(.003,1081,.087,.11)
air(.022,1445,6710,.044,.081,.082)
air(.006,237,1236,.037,.047,.12)
print_wave('Draw',.19)
start(.31)
air(0,328,3140,.003,.027,.18)
air(.002,1607,6652,.001,.03,.17)
knock(.017,64,193,.033,.36)
metal(.012,1662,.067,.07)
print_wave('Fall',.21)
start(.33)
air(0,3150,10080,.001,.024,.21)
air(.005,1700,5560,.008,.031,.097)
knock(.004,139,491,.019,.44)
for j in range(8):
    f=rng.uniform(1380,3450)
    knock(.002+rng.random()*.02,f,593,.041+rng.random()*.058,.064,.009)
metal(.006,796,.09,.074)
print_wave('Sever',.24)
