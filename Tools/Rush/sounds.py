"""Dry, original one-shots. Time is in seconds. No ambient loop or music."""
from pathlib import Path
import numpy as np
from scipy.signal import butter,sosfilt
from scipy.io.wavfile import write

rate=44100
folder=Path(__file__).resolve().parents[2]/'Aftertides/Sounds/Impact'
rng=np.random.default_rng(2431)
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

# Steel scrape followed by a narrow travelling air cut peaking at the wrist snap.
grit(0,2700,8800,.102,.022)
fleck(.003,1447,.123,.087)
grit(.033,161,781,.35,.037,.063)
grit(.054,748,5130,.205,.026,.044)
body(.084,689,114,.29,.035,.017)
render('Iaido',.34)
grit(0,74,417,.36,.076,.009)
for i in range(4):
    grit(i*.018,420+i*161,4720,.18,.043,.005)
    body(i*.018,403,80,.31,.041)
render('Kindle',.42)
grit(0,231,5600,.49,.015)
body(.001,385,83,.88,.073)
grit(.007,85,808,.35,.052)
fleck(.002,871,.22,.107)
fleck(.009,1936,.11,.084)
grit(.032,1870,10500,.11,.051)
render('Bloodsteel',.42,.24)

# Each peak tracks a half turn of the axe head.
# A continuous wind band keeps the modulation from breaking into ticks.
grit(0,172,895,.26,.066,.066)
grit(.009,586,2103,.123,.058,.071)
for j in range(4):
    d=j*.042
    grit(d,93,602,.168-.012*j,.034,.029)
    grit(d,705+220*j,3110,.086,.024,.027)
    body(d+.011,378,94,.064,.029)
render('Whirl',.31)
grit(0,120,590,.28,.022)
body(0,257,96,.44,.03)
fleck(.007,598,.175,.042)
render('Catch',.15)
grit(0,109,471,.44,.044)
body(0,287,66,.94,.084,.017)
grit(.003,470,3490,.31,.022)
fleck(.007,386,.23,.066)
for j in range(10):
    d=rng.uniform(.012,.128)
    grit(d,506,6580,.108,.008)
    body(d,rng.uniform(610,955),242,.25,.013)
render('Splinter',.42,.21)

def crackle(start,count,span,gain):
    for i in range(count):
        d=start+rng.random()*span
        grit(d,1200,11100,gain,.0028,.00025)
        body(d,3790,323,gain,.0042,.0014)
crackle(0,17,.087,.18)
body(0,497,2185,.132,.055,.049)
render('Ionize',.189)
# A short electrical buzz breaks up as the arc opens.
for i in range(19):
    d=i*.0081+rng.uniform(0,.0014)
    body(d,2950-i*78,621,.27-i*.009,.005,.0018)
    grit(d,887,6700,.15,.0013,.00028)
body(.012,2026,208,.19,.051,.046)
grit(0,340,7610,.3,.013)
grit(.003,66,468,.39,.079)
body(0,452,58,.72,.059,.016)
crackle(.018,23,.16,.18)
grit(.063,129,1680,.22,.067)
for j,d in enumerate((.074,.107,.141,.173)):
    grit(d,55,309,.20-j*.03,.082,.014)
    crackle(d,6,.028,.13-.024*j)
body(.06,131,51,.31,.125,.064)
render('Thunder',.56,.27)
body(0,1622,224,.59,.045,.014)
crackle(0,15,.099,.24)
for d in (0,.024,.035,.064):
    grit(d,342,3851,.22,.011)
    body(d,874,144,.28,.025)
render('ArcBurn',.33,.15)

# Short launch report with gas wash. Pressure arrives before the smaller secondary cracks.
body(0,242,72,.78,.064,.021)
grit(0,77,684,.45,.044)
grit(.001,511,10700,.34,.017)
fleck(.003,416,.112,.045)
grit(.024,539,2240,.21,.082,.056)
render('Ignition',.38)
body(0,313,46,.87,.129,.018)
grit(.001,49,277,.5,.134)
grit(.002,691,6400,.47,.034)
grit(.026,237,1731,.28,.094)
body(.037,138,61,.63,.09)
for j in range(12):
    d=.043+rng.random()*.241
    body(d,rng.uniform(179,423),82,.38,.033)
    grit(d,261,4000,.146,.012)
render('Detonation',.62,.28)
grit(0,223,7302,.44,.021)
body(0,269,93,.67,.045)
for j in range(6):
    fleck(.014+rng.random()*.055,rng.uniform(759,1541),.067,.026)
render('Spall',.23)

# Bow limbs under tension, string release, then a separate glass fracture.
for d in (0,.011,.032):
    grit(d,164,2187,.16,.008)
    body(d,176,427,.18,.019)
render('Tension',.105)
for volley in (False,True):
    body(0,391,161,.51,.058,.006)
    grit(0,349,5611,.29,.021)
    for i in range(3 if volley else 1):
        d=.021*i
        body(d,2590,514,.08,.031,.028)
        grit(d,470,2741,.18,.037,.032)
        fleck(d+.005,1743+i*298,.075,.059)
    render('Volley' if volley else 'Loose',.31)
body(0,370,100,.68,.058)
grit(0,199,1206,.35,.037)
grit(.001,2009,9500,.37,.017)
for j in range(15):
    d=rng.uniform(.002,.144)
    fleck(d,rng.uniform(1321,3512),.093,.033)
    grit(d,1806,10330,.12,.006)
render('Rimebreak',.37,.23)

# The blade leaves a short air wake on the second beat. Hold low pressure
# through the overhead wind-up, then release at tick 9. The clang is hit-only.
grit(.007,138,551,.21,.032,.055)
grit(.035,341,1894,.27,.038,.052)
grit(.062,1211,7152,.14,.044,.037)
body(.057,219,1037,.13,.041,.046)
fleck(.096,1751,.067,.053)
render('Lift',.32,.05)
grit(.003,102,356,.14,.044,.068)
fleck(.018,644,.094,.069)
grit(.075,255,1038,.23,.063,.057)
grit(.096,96,535,.43,.057,.052)
grit(.117,1095,6033,.18,.031,.032)
body(.119,462,84,.39,.051,.022)
render('Overhead',.39)
body(0,368,62,.96,.102,.016)
grit(0,73,462,.51,.099)
grit(.001,587,7614,.44,.021)
fleck(.004,591,.31,.133)
fleck(.007,1653,.154,.109)
body(.019,184,52,.58,.108,.023)
for d in (.028,.037,.072,.118):
    grit(d,841,4950,.19,.019)
render('Sunder',.52,.24)
