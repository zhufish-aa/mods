"""Dry, original one-shots. Time is in seconds. No ambient loop or music."""
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io.wavfile import write

rate=44100
folder=Path(__file__).resolve().parents[2]/'Aftertides/Sounds/Impact'
rng=np.random.default_rng(90267)
t=np.arange(rate)/rate
bus=np.zeros_like(t)
def send(signal,d):
    n=round(d*rate)
    bus[n:]+=signal[:rate-n]
def grit(d,low,high,gain,tail,rise=.001):
    raw=rng.normal(size=rate)
    s=sosfilt(butter(2,[low,high],fs=rate,btype='bandpass',output='sos'),raw)
    send(s/s.std()*np.minimum(t/rise,1)**1.7*np.exp(-np.maximum(t-rise,0)/tail)*gain,d)
def body(d,high,low,gain,tail,drop=.012):
    phase=t*low+(high-low)*drop*(1-np.exp(-t/drop))
    send(np.sin(2*np.pi*phase)*gain*np.exp(-t/tail),d)
def fleck(d,f,gain,decay):
    for k,r in enumerate((1,1.453,2.68,3.73)):
        body(d+k*.0007,f*r*1.025,f*r,gain/(1+k*.42),decay/(1+k*.48))
def render(name,length,room=.12):
    dry=bus.copy()
    for d in (.0213,.0437,.0826,.127):
        send(dry*room*.03/d,d)
    z=sosfilt(butter(2,42,fs=rate,btype='highpass',output='sos'),bus)[:int(length*rate)]
    fade=np.minimum(1,np.arange(len(z))[::-1]/(rate*.033))
    write(folder/(name+'.wav'),rate,np.int16(28900*np.tanh(z*1.25)*fade))
    bus.fill(0)

# Each small link bounces twice, with an irregular metallic rattle.
def link(d,f,amp):
    fleck(d,f,amp,.037)
    grit(d+.004,2300,9700,amp*.76,.008)
    fleck(d+.016,f*.786,amp*.50,.023)

def swish(d,speed,mass,air):
    grit(d,97,436,mass,.038,speed)
    grit(d+speed*.21,470,1800,air,.029,.74*speed)
    grit(d+speed*.63,2400,7390,.6*air,.016,speed*.42)

def knock(lo,power,tail):
    body(0,235,lo,power,tail)
    body(.002,498,lo*2.09,power*.43,tail*.62,.008)
    grit(0,124,1294,.36,.025)
    grit(0,2700,7800,.21,.012)

for i,d in enumerate([0,.009,.034,.058,.070]):
    link(d,1440+i*113,.114)
grit(0,204,1288,.26,.024,.052)
render('Chainwind',.21)
swish(0,.058,.41,.29)
link(.061,1322,.15)
grit(.063,1170,8300,.35,.013)
render('Whiplash',.22)
for i,d in enumerate([0,.016,.038,.061,.073]):link(d,2150-167*i,.117)
swish(.003,.038,.28,.13)
render('Winch',.203)
knock(59,.86,.064)
fleck(0,475,.261,.078)
link(.013,1290,.166)
body(.018,102,74,.41,.068)
link(.053,1988,.07)
render('Clang',.308)

# Reaper: fast upward scrape, short reverse rip, then a longer rotation.
for name,pace,f,mass in [('Sickle',.081,2210,.28),('Rip',.071,1370,.34),('Harvest',.087,895,.44),('Hurl',.057,1690,.32)]:
    swish(.004,pace,mass,.245)
    body(.017,f*.64,f,.115,.051,.026)
    fleck(pace,f,.084,.058)
    if name=='Hurl':
        for d in [.09,.18]:swish(d,.046,.22,.19)
    if name=='Harvest':
        for i in range(3):
            d=.129+.031*i
            grit(d,731+i*226,4200,.16,.017,.014)
            fleck(d+.008,1845-i*389,.087,.039)
    render(name,.36 if name in ('Harvest','Hurl') else .226)
knock(94,.54,.044)
grit(.006,950,4800,.29,.022)
for j in range(5):grit(j*.009,430,8300,.134,.004)
body(0,1820,307,.219,.032,.019)
render('Drain',.22)

# A broad displaced-air front followed by a hard strike and delayed fractures.
for i,name in enumerate(['Hew','Vault','Decimate']):
    pace=(.115,.082,.147)[i]
    swish(0,pace,.435+.046*i,.167)
    grit(.016,63,274,.31,.061,pace)
    body(.019,111,52,.22,.082,.053)
    fleck(.012,1180-i*272,.105,.076)
    if i==2:
        grit(.163,92,404,.38,.083)
        body(.165,136,49,.74,.098)
    render(name,.42)
body(0,131,49,.72,.093,.036)
for i in range(5):
    d=.021*i
    grit(d,218,2770,.32-i*.027,.018)
    fleck(d,524+i*161,.13,.075)
    grit(d+.016,3466,8480,.101,.021)
render('Fault',.388,.19)
knock(65,.825,.074)
body(.027,112,58,.39,.103)
fleck(.002,713,.232,.098)
fleck(.026,1368,.102,.101)
render('Rayburst',.41,.18)

# Paper, descending projectile and brittle fragments with a wide pitch range.
for j in range(4):grit(j*.012,1800,8690,.157,.010,.005)
body(.004,610,1607,.079,.061,.053)
fleck(.017,1658,.111,.079)
render('Riffle',.195)
swish(.002,.093,.286,.212)
body(.005,2103,294,.071,.081,.053)
body(.017,742,109,.113,.136,.064)
render('Descent',.27)
knock(71,.77,.088)
grit(.014,751,2452,.18,.049)
body(0,743,129,.22,.074)
for j in range(8):
    d=.006+j*.014
    fleck(d,rng.uniform(928,3290),.116*(1-j*.07),.091)
    grit(d,3290,9033,.092,.009)
render('Stardrop',.391,.227)

# Falcon: two inflected calls, feather flutter and a very short talon catch.
for d,h,l in [(0,2166,1104),(.043,1590,2670)]:
    body(d,h,l,.113,.063,.047)
    body(d,h*1.96,l*2.03,.041,.051,.039)
    grit(d,1460,5700,.07,.055,.01)
swish(0,.028,.22,.09)
render('Falconry',.299)
swish(.004,.054,.286,.204)
grit(0,2600,7800,.098,.02)
body(.014,874,190,.092,.057,.031)
render('Stooped',.181)
knock(114,.435,.029)
grit(0,1600,7310,.26,.018)
grit(.023,887,4900,.195,.009)
body(.008,1174,465,.14,.021)
render('Talon',.145)
