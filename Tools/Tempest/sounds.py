"""Deterministic mono one-shots: steel, rock, air, venom and ice."""
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io.wavfile import write

out=Path(__file__).resolve().parents[2]/'Aftertides/Sounds/Impact'
rng=np.random.default_rng(408239)
rate=44100
t=np.arange(rate)/rate
mix=np.zeros(rate)
def add(v,start,amp,attack,decay):
    delay=round(start*rate)
    env=np.minimum(t/attack,1)**1.5*np.exp(-np.maximum(t-attack,0)/decay)
    mix[delay:]+=amp*(v*env)[:rate-delay]
def dust(start,band,amp,decay,rise=.001,roll=0):
    x=rng.normal(size=rate)
    v=sosfilt(butter(2,band,btype='bandpass',fs=rate,output='sos'),x)
    if roll:v*=.76+.24*np.cos(2*np.pi*t*roll)
    add(v/v.std(),start,amp,rise,decay)
def slide(start,a,b,amp,decay,fall=.013):
    v=np.sin(2*np.pi*(b*t+(a-b)*fall*(1-np.exp(-t/fall))))
    add(v,start,amp,.0006,decay)
def tick(start,hz,level,tau):
    for i,r in enumerate((1,1.29,2.19,3.65)):
        slide(start+.0008*i,hz*r*1.015,hz*r,level/(1+.61*i),tau/(1+.22*i))
def arc(start,weight,rise):
    dust(start,[94,448],.43*weight,.044,rise)
    dust(start+.007,[510,2138],.22*weight,.039,rise*.78)
    dust(start+rise*.52,[2500,8060],.142*weight,.021,rise*.47)
def punch(low,gain):
    slide(0,277,low,gain,.072)
    slide(.002,556,low*2,.38*gain,.038)
    dust(0,[250,1850],.42*gain,.019)
    dust(.001,[2800,8400],.27*gain,.013)
def scatter(seed,start,span,count,band,gain,decay):
    # Secondary contacts lose high frequencies and energy as the cloud
    # spreads. Give each material its own stream so changing it doesn't
    # alter any of the other recordings.
    random=np.random.default_rng(seed)
    for u in np.sort(random.random(count)):
        f=random.uniform(*band)*(1-.31*u)
        wet=sosfilt(butter(2,[.62*f,1.4*f],btype='bandpass',fs=rate,output='sos'),
                    random.normal(size=rate))
        add(wet/wet.std(),start+u*span,gain*(1-.82*u),.0006,decay*random.uniform(.55,1.3))

def export(name,length,room=.091):
    dry=mix.copy()
    for i,d in enumerate([.019,.037,.061,.099]):
        delayed=int(d*rate)
        mix[delayed:]+=dry[:-delayed]*room/(1+.32*i)
    a=sosfilt(butter(2,44,fs=rate,btype='highpass',output='sos'),mix)[:round(length*rate)]
    tail=np.minimum(1,np.arange(len(a))[::-1]/(rate*.024))
    write(out/(name+'.wav'),rate,(np.tanh(1.21*a)*tail*29700).astype('int16'))
    mix.fill(0)

# Drag, chamber, shoulder. Keep the sub attack for actual contact.
for j in range(7):
    dust(j*.011,[420,4400],.14,.012)
    tick(j*.011,1131-j*82,.043,.026)
dust(0,[118,420],.23,.044,.051)
export('Scrape',.197)
arc(0,.64,.044)
slide(0,376,81,.18,.072)
export('Bellows',.208)
dust(0,[114,606],.34,.036,.094,25)
tick(.01,536,.115,.14)
export('Hearth',.319)
arc(0,1.13,.043)
slide(.016,274,88,.24,.061,.033)
dust(.06,[85,347],.24,.111,.04,16)
dust(.07,[1455,4976],.142,.11,.027,21)
scatter(12,.083,.186,16,(760,3700),.053,.017)
slide(.069,498,146,.082,.094,.068)
export('Broadside',.386)
arc(0,.93,.033)
dust(.025,[409,3181],.212,.057,.009,47)
dust(.029,[183,655],.27,.132,.06,9)
slide(.047,873,213,.097,.108,.046)
export('Firejet',.362)
dust(0,[79,610],.37,.101)
for i in range(16):
    d=rng.uniform(0,.177)
    dust(d,[121,1967],.17,.012)
    slide(d,rng.uniform(287,680),rng.uniform(99,238),.13,.019)
slide(.023,193,54,.43,.114,.027)
scatter(31,.054,.252,23,(104,1730),.133,.029)
export('Rupture',.532,.16)
punch(63,.91)
tick(.001,716,.143,.071)
for d in (.006,.012,.033,.053,.093):
    dust(d,[373,3832],.218,.011)
    slide(d,335,91,.24,.021)
slide(.024,137,64,.42,.088,.021)
tick(.003,1111,.099,.113)
scatter(71,.028,.184,21,(379,4270),.103,.019)
export('Scoria',.374,.16)

# A thin resonating blade floating in air, two passing whistles, a sharp metal stop.
dust(0,[2000,6500],.19,.066,.016)
tick(.017,1672,.11,.168)
slide(.009,499,1733,.089,.093,.051)
export('Unsheathe',.339,.16)
arc(0,.71,.032)
dust(.026,[1900,4980],.135,.078,.021,16)
slide(.005,1926,609,.13,.097,.041)
export('Wisp',.224)
slide(0,1278,167,.251,.118,.051)
dust(.017,[215,1180],.213,.086,.042)
arc(.002,1.12,.026)
export('Plummet',.212)
punch(113,.55)
dust(0,[1150,6972],.27,.021)
tick(.003,1642,.12,.068)
dust(.012,[2290,8700],.16,.043,.007)
slide(.003,1704,1191,.055,.053,.032)
slide(.007,885,279,.15,.037)
tick(.018,2131,.059,.115)
scatter(98,.021,.094,8,(1720,5100),.051,.017)
export('Riposte',.284,.14)

# Dry scales, sharp hiss at the neck, wet bite separate from the pass.
dust(0,[3010,8330],.22,.088,.031,43)
slide(0,497,104,.11,.062)
export('Whisper',.314)
for d in (0,.021,.038,.052,.064,.072,.08):
    dust(d,[1564,7441],.21,.006)
    slide(d,811,280,.11,.012)
export('Rattle',.152)
arc(0,.8,.029)
dust(0,[2506,9409],.185,.053,.028)
export('Lunge',.203)
slide(0,380,103,.68,.043)
dust(0,[266,2300],.25,.021)
dust(.002,[1600,8870],.46,.012)
dust(.013,[2980,7300],.18,.104,.052,19)
for i in range(9):
    d=rng.uniform(0,.055)
    slide(d,rng.uniform(120,328),rng.uniform(541,1214),.178,.022,.012)
    dust(d,[460,3153],.136,.007)
scatter(44,.039,.169,14,(1105,5318),.097,.018)
slide(.088,521,178,.085,.078,.021)
export('Venom',.351,.12)

dust(0,[157,890],.32,.104,.059)
dust(.01,[2000,5300],.126,.085,.074,11)
slide(0,164,570,.058,.105,.059)
export('Updraft',.283)
dust(0,[95,671],.35,.172,.044,7)
for i in range(4):
    f=355+174*i
    dust(.04*i,[f,f+102],.127,.109,.037,7)
slide(.033,508,307,.059,.16,.105)
dust(.023,[1048,3980],.134,.117,.061,17)
dust(.033,[522,1694],.131,.089,.078,7)
export('Vortex',.401)
slide(0,215,90,.436,.05)
dust(0,[180,1090],.22,.04)
dust(.003,[1760,8080],.19,.048,.004)
slide(0,1069,435,.122,.044,.029)
dust(.009,[384,3210],.176,.061,.008)
scatter(29,.024,.124,9,(195,1545),.102,.046)
export('Gust',.259)

# Frost grows at the socket, shears off in succession and cracks on contact.
for j in range(6):
    tick(j*.012,1820+j*277,.048,.084)
    dust(j*.013,[3164,9400],.099,.009)
export('Freeze',.224)
for name,g in [('Needle',.8),('Crystal',1.21)]:
    arc(0,g,.019)
    tick(.009,2184/g,.081,.042)
    slide(0,1914/g,392,.16,.032)
    export(name,.131)
slide(0,319,128,.487,.038)
dust(0,[338,1630],.235,.015)
dust(.001,[1710,7900],.28,.009)
tick(.002,2243,.111,.056)
for j in range(10):
    d=rng.uniform(0,.082)
    tick(d,rng.uniform(1420,3720),.093,.061)
    dust(d,[2726,9341],.189,.006)
scatter(23,.012,.116,14,(1770,7304),.072,.007)
tick(.039,1667,.081,.086)
export('Splinterice',.229,.13)
