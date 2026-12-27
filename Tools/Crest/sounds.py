"""Short original Foley for the 15 weapons. No recordings, music or network
inputs. Each cue has a stable seed, so editing one does not alter its peers.
Delays and envelope times are in milliseconds, frequencies are in hertz.
"""
from pathlib import Path
from math import tau
from zlib import crc32
import numpy as np
from scipy.io.wavfile import write
from scipy.signal import butter, sosfilt

OUT=Path(__file__).resolve().parents[2]/'Aftertides/Sounds/Crest'
HZ=44100
def samples(ms):return round(HZ*ms*.001)


class Take:
    def __init__(self,name,duration,rms=-15,space=.084):
        self.name=name
        self.level=10**(rms/20)
        self.room=space
        self.rng=np.random.default_rng(crc32(('Aftertides/'+name).encode()))
        self.t=np.arange(samples(duration),dtype=float)/HZ
        self.data=np.zeros_like(self.t)

    def __enter__(self):return self

    def __exit__(self,kind,exc,tb):
        if exc:return False
        y=self.data
        # A little body reflection from the strike surface. Leave enough
        # dry signal and transient range to locate impacts by ear in a crowd.
        direct=y.copy()
        for ms,amp in [(13.12,.86),(19.79,-.48),(32.39,.45),(48.72,.25)]:
            d=samples(ms)
            if d<len(y):y[d:]+=self.room*amp*direct[:-d]
        y=sosfilt(butter(2,(49,14100),fs=HZ,btype='bandpass',output='sos'),y)
        y*=np.minimum(1,self.t*7000)*np.minimum(1,self.t[::-1]*64)
        # Set the loudest 55ms, not the RMS of a potentially long tail.
        n=samples(55)
        integral=np.r_[0.,np.cumsum(y*y)]
        peak=np.sqrt(np.max((integral[n:]-integral[:-n])/n))
        assert np.isfinite(peak) and peak>.0001
        y=np.tanh(y*self.level/peak)*.907
        write(OUT/(self.name+'.wav'),HZ,np.rint(y*32767).astype('<i2'))

    def strike(self,ms,wave,amplitude,decay,attack):
        d=samples(ms)
        if d>=len(self.t):return
        dt=self.t[:len(self.t)-d]*1e3
        env=np.minimum(1,dt/max(.05,attack))**1.38*np.exp(-np.maximum(0,dt-attack)/decay)
        self.data[d:]+=wave[:len(dt)]*amplitude*env

    def grain(self,ms,lo,hi,amp,decay,rise=.42,rough=0):
        noise=self.rng.standard_normal(len(self.t))
        x=sosfilt(butter(2,(lo,hi),fs=HZ,btype='bandpass',output='sos'),noise)
        x/=np.std(x)
        if rough:
            x*=.73+.18*np.cos(tau*rough*self.t)+.24*np.sin(tau*rough*.43*self.t+.74)
        self.strike(ms,x,amp,decay,rise)

    def bend(self,ms,high,low,amp,decay,time=10,rise=.38,rasp=0):
        s=time*.001
        phi=tau*(low*self.t+(high-low)*s*(1-np.exp(-self.t/s)))
        if rasp:
            phi+=rasp*np.sin(phi*1.61)*np.exp(-self.t*37)
        self.strike(ms,np.sin(phi),amp,decay,rise)

    def rasp(self,ms,lo,hi,amp,tail,grow,*,jitter=43):
        # Air column with a moving resonance. Overlapping bands move in
        # log frequency, with separate random turbulences at each scale.
        for n,f in enumerate(np.geomspace(lo,hi,6)):
            u=n/5
            self.grain(ms+u*grow,.63*f,1.68*f,amp*(.37+.63*np.sin(u*2.65)),
                       tail*(.64+.36*u),grow*(.11+.13*u),jitter*(1.64-.47*u))

    def body(self,ms,f0,power,decay=33,sharp=1):
        self.bend(ms,5.64*f0,f0,power,decay,8,.4,.42)
        self.bend(ms+.61,f0*8.32,f0*2.34,.36*power,decay*.47,9.2,.89,.69)
        self.grain(ms,146,1770,.37*power,decay*.42,1.5,57)
        self.grain(ms,2800,9200,.42*power*sharp,4.23,.21)
        self.grain(ms+2.38,89,361,.46*power,decay*1.21,5,28)

    def material(self,ms,hz,amt,decay=44,metal=True):
        modes=[1,1.103,1.924,2.384,3.74,4.38] if metal else [1,1.58,1.964,3.11,4.83]
        for i,n in enumerate(modes):
            f=n*hz
            if f>13500:continue
            self.bend(ms+i*.527,f*(1.056-.004*i),f,amt/(1+i*.91),
                      decay/(1+.39*i),5.76,.53+.05*i,.26/(i+1))

    def splinter(self,ms,qty,width,amp,base=1820):
        for i in range(qty):
            u=(i+self.rng.random()*.94)/qty
            fc=base*self.rng.uniform(.63,2.31)
            self.grain(ms+width*u,.59*fc,min(15300,2.2*fc),amp*(1-u*.72),self.rng.uniform(1,4.8))

    def string(self,ms,frequency,amp,life):
        # Damped string with air loading and a small stiffness term. Start
        # with a pick impulse, then attenuate treble at every reflection.
        n=round(HZ/frequency)
        signal=self.rng.standard_normal(n)
        signal-=signal.mean()
        pulse=np.zeros_like(self.t)
        for d in range(0,len(self.t),n):
            k=min(n,len(self.t)-d)
            pulse[d:d+k]=signal[:k]
            signal=signal*.35+np.roll(signal,1)*.55+np.roll(signal,2)*.1
        self.strike(ms,pulse,amp,life,.31)

    def wet(self,ms,count,span,size,level):
        # Air cavities chirp upward just as they close. Irregular,
        # asynchronous small cavities form a splash without a tonal tail.
        for i in range(count):
            q=self.rng.random()**1.29
            f=self.rng.uniform(.72,3.25)*size
            delay=ms+q*span
            v=level*(1-.74*q)*self.rng.uniform(.47,1)
            self.bend(delay,f,f*(1.22+.41*q),v,5.4+3.27*self.rng.random(),9.7,1.7,.41)
            self.grain(delay+.47,f*.61,min(f*4,12910),v*.42,5.4,1.17)


def water():
    with Take('Skip',175,-17.5) as u:
        # Air over a skipping shell, with a hard fingernail on the rim.
        u.grain(1,752,4032,.16,7,2)
        u.material(0,1691,.24,87)
        u.rasp(0,2610,331,.24,25,59)
        u.bend(2,1365,504,.31,29,28,14)
    with Take('Drip',154,-17.3) as u:
        u.bend(0,519,1110,.76,17,21,2)
        u.bend(9,780,1404,.51,12,14,3)
        u.grain(1,2010,7330,.12,30,4)
        u.wet(4,8,67,740,.31)
        u.grain(5,153,1023,.24,28,7)
    with Take('Shore',279,-16.6) as u:
        u.bend(.2,169,91,.59,42,11)
        u.wet(3,38,180,423,.53)
        u.grain(2,572,2260,.32,58,4,67)
        u.grain(1,1990,12579,.18,69,22,127)
        u.bend(21,273,569,.44,21,23,2.1)
        u.bend(57,728,1247,.31,23,16,6)
    with Take('Toss',248,-16) as u:
        u.material(0,1311,.17,82)
        u.rasp(1,476,1420,.24,26,51)
        u.rasp(83,1934,213,.24,29,113)
        u.bend(67,1535,168,.34,52,82,89)
    with Take('Upwell',502,-14.6,.17) as u:
        u.bend(0,217,79,.65,63,19)
        u.grain(7,96,728,.36,123,31,42)
        u.rasp(5,328,3050,.28,84,91)
        u.wet(5,74,220,352,.52)
        u.grain(29,2004,10485,.26,63,36,169)
        u.wet(129,26,223,692,.31)
        u.bend(8,126,427,.43,56,54,19)
        u.bend(20,268,742,.39,29,35,16)
    with Take('Dewbreak',238,-13) as u:
        u.bend(0,212,94,.88,43,11,.44,.43)
        u.grain(.6,155,1740,.47,23,1.4)
        u.grain(3,2527,8715,.28,13,1.1)
        u.bend(4,274,659,.72,28,24,4)
        u.wet(8,28,123,476,.52)
        u.material(1,1630,.11,38)


def air():
    with Take('Slant',233,-16.1,.17) as u:
        u.rasp(0,3641,196,.43,27,69)
        u.grain(10,191,799,.25,26,42)
        u.bend(0,2243,465,.29,41,29,37)
        u.grain(4,3936,9780,.22,31,47)
    with Take('Upcut',232,-15.7,.17) as u:
        u.rasp(1,311,3202,.34,28,57)
        u.grain(19,71,348,.43,43,16,27)
        u.bend(12,381,1583,.35,32,46,41)
        u.grain(22,1764,9470,.27,36,18)
    with Take('Aircut',230,-14.4,.17) as u:
        u.bend(0,431,102,.61,33,7,1.1)
        u.grain(0,471,2110,.47,11,.35)
        u.grain(.6,2860,12390,.38,17,.13)
        u.bend(0,4310,1644,.4,39,7)
        u.bend(6,2890,1725,.27,54,18,4)
        u.rasp(1,3210,461,.24,26,21)
        u.grain(7,2408,6371,.18,47,13)
    with Take('Jetstream',369,-14.9,.19) as u:
        u.rasp(0,1762,174,.48,57,74)
        u.grain(7,379,1421,.36,86,17,64)
        u.grain(6,2189,9386,.23,63,47,117)
        u.bend(19,2110,452,.31,68,82,64)
        u.grain(32,65,345,.37,79,34,28)
        u.rasp(83,369,3885,.23,32,77)


def volcanic():
    with Take('Breech',294,-12.7,.166) as u:
        u.body(0,66,1.22,53,1.47)
        u.grain(0,418,4900,.78,13,.17)
        u.grain(2,106,830,.61,34,3,39)
        u.rasp(2,970,255,.49,27,28)
        u.material(8,344,.24,49,False)
        u.splinter(2,9,44,.53)
        u.grain(33,120,1740,.55,27,7)
    with Take('Furnace',392,-14.6,.152) as u:
        u.grain(0,61,330,.47,73,7,33)
        u.grain(5,431,2920,.36,58,14,43)
        u.rasp(4,247,1130,.41,59,39,jitter=51)
        u.splinter(6,17,95,.56)
        u.splinter(88,10,137,.28,1170)
        u.grain(61,119,713,.24,63,12,27)
    with Take('Meltstrike',237,-12.8,.1) as u:
        u.body(0,86,1.1,45,1.02)
        u.material(3,613,.37,42,False)
        u.grain(0,1020,3370,.53,13)
        u.splinter(1,6,31,.69,1350)
        u.grain(11,840,4720,.32,33,5,65)
        u.bend(1,1813,179,.51,22,7)


def bow():
    with Take('Nock',87,-18.4) as u:
        u.material(0,644,.22,14,False)
        u.grain(1,832,7700,.29,6)
        u.grain(1,410,1520,.28,12,16,130)
        u.bend(1,133,648,.23,17,21,10,.53)
    with Take('Thrum',242,-14.3) as u:
        # A short, dispersive noise impulse returning along the string.
        u.string(1,173,.42,49)
        u.bend(.48,932,119,.46,27,7,.82,.37)
        u.rasp(3,2400,721,.19,28,27)
        u.grain(0,3210,8030,.12,14)
    with Take('Fletch',159,-17.8) as u:
        u.string(0,276,.19,31)
        u.bend(0,1544,427,.36,24,21,13)
        u.grain(0,1092,5371,.32,18,8)
        u.rasp(2,3141,1031,.29,21,24)
    with Take('Tension',307,-17.6) as u:
        u.material(1,743,.22,23,False)
        for ms,level in [(3,.19),(39,.13),(90,.15),(158,.17),(211,.14)]:
            u.splinter(ms,3,11,level,1030)
        u.rasp(4,246,1021,.14,21,183,jitter=131)
        u.bend(8,145,918,.16,42,174,211,.38)
        u.grain(99,1312,5381,.12,23,142,137)
    with Take('Lance',246,-13.1) as u:
        u.body(0,93,.94,35)
        u.material(.4,718,.33,60,False)
        u.grain(3,140,1260,.45,37,13)
        u.rasp(1,3050,349,.36,27,33)
        u.bend(4,2020,448,.26,38,38,11)
        u.grain(17,1726,8340,.26,31,9,69)
    with Take('Reverse',311,-14.3,.139) as u:
        u.material(.2,1423,.27,66)
        u.rasp(0,491,2890,.33,25,39)
        u.rasp(49,2410,247,.29,42,121)
        u.bend(2,466,1442,.27,41,25,22)
        u.grain(32,152,1080,.34,51,26)
    with Take('Keen',165,-15.4,.056) as u:
        u.bend(.1,913,142,.74,23,7,.43,.23)
        u.grain(.1,692,5670,.49,7)
        u.splinter(1,4,23,.29)
        u.material(.4,1427,.39,32,False)
        u.string(2.71,354,.16,22)
        u.grain(6,1089,7631,.18,23,4)


def arrivals():
    # The familiar enters on the same tick as the first hand pose.
    # Keep its transient below the instrument and later hit response.
    with Take('KnellPact',264,-20.4,.125) as u:
        # Leather strap and a loose bell tongue settling in its cup.
        u.grain(.3,168,2200,.31,16,6)
        u.rasp(4,704,2545,.15,8,24)
        u.material(17,587,.24,51)
        u.material(41,1221,.077,27,False)
        u.grain(39,1367,3647,.16,9,.6)
    with Take('FoldPact',197,-20.7) as u:
        # Two closing paper creases followed by the wing opening.
        u.grain(0,611,5350,.38,8,.49)
        u.grain(23,864,7997,.28,9,1.13)
        u.splinter(1,9,32,.28,3087)
        u.rasp(22,2353,466,.17,27,46,jitter=71)
        u.grain(47,1778,5976,.2,24,12,92)
    with Take('SimmerPact',276,-19.6,.072) as u:
        u.bend(0,223,85,.49,31,26,6,.54)
        u.grain(2,180,937,.28,43,18,34)
        u.grain(5,1072,4562,.17,24,14,77)
        u.splinter(7,12,93,.32,1730)
        u.wet(7,13,80,198,.17)
    with Take('StampPact',296,-20.9,.15) as u:
        u.grain(1,720,3427,.27,27,10,86)
        u.rasp(0,647,3644,.22,22,36,jitter=78)
        u.material(21,3112,.102,66,False)
        u.splinter(29,13,74,.14,4024)
        u.bend(33,2037,2531,.12,41,32,18)
    with Take('RollPact',233,-20.3,.067) as u:
        # A small, short wing flutter, no sustained buzzing.
        env=1+.41*np.sin(tau*59*u.t)
        phase=tau*(192*u.t+3.3*(1-np.exp(-u.t*34)))
        u.strike(3,env*(np.sin(phase)+.28*np.sin(3*phase)),.2,38,29)
        u.grain(3,379,1854,.33,32,12,54)
        u.grain(8,2471,6051,.14,21,5,58)
        for i in range(4):u.material(i*12,604-i*31,.17,8,False)
    with Take('LensPact',265,-21.6,.22) as u:
        u.rasp(.4,4036,903,.14,22,33)
        u.grain(9,208,1012,.23,27,8)
        u.bend(18,921,1890,.22,24,29,16,.23)
        u.material(19,2359,.125,52,False)
    with Take('HastePact',205,-19.7,.053) as u:
        # Wind a short spring and let its ratchet catch.
        for i,(ms,hz) in enumerate(((0,880),(14,1203),(24,1920),(32,2156))):
            u.grain(ms,826,3772,.21,3.7)
            u.material(ms,hz,.21,7,False)
        u.string(29,312,.27,17)
        u.grain(33,237,603,.34,19,3)
        u.material(61,967,.17,14,False)
    with Take('PlumePact',194,-20.3) as u:
        # Three light quill flicks before the fan opens.
        for i,ms in enumerate((0,10,26)):
            u.grain(ms,2031,9788,.31,4+i)
            u.string(ms+.74,654-84*i,.13,11)
        u.rasp(4,733,3784,.21,23,38,jitter=96)
        u.grain(19,217,718,.31,22,11,43)
    with Take('ShutterPact',241,-20.3,.107) as u:
        u.grain(.7,372,2653,.41,8)
        u.material(2,818,.23,15,False)
        u.grain(17,1627,6897,.33,11)
        u.material(19,2014,.14,47)
        u.rasp(17,2317,371,.13,22,48)
    with Take('DartPact',251,-19.9,.17) as u:
        u.wet(1,17,115,371,.34)
        u.bend(2,221,463,.52,17,19,3)
        u.bend(26,549,919,.38,25,26,3)
        u.grain(4,900,3212,.21,23,11,48)
        u.grain(32,1740,6933,.1,47,18,116)


def companions():
    arrivals()

    with Take('Knell',294,-19) as u:
        u.grain(0,307,1910,.32,9)
        u.material(.37,734,.48,94)
        u.bend(2,306,182,.23,21,8)
        u.grain(11,1370,5140,.1,37,8)
    with Take('Returnbell',183,-20.7) as u:
        u.grain(0,872,3140,.29,6)
        u.material(.63,766,.44,54)
    with Take('Chime',162,-15.1) as u:
        u.bend(0,616,121,.84,23,7.3,.47,.6)
        u.material(.7,408,.43,29,False)
        u.grain(1,168,1210,.41,16)
        u.grain(1,3700,10600,.31,7)

    with Take('Fold',139,-19) as u:
        for ms in (0,44,58):
            u.grain(ms,1597,8681,.27,13,7.4,139)
            u.splinter(ms,3,11,.18,2740)
        u.rasp(0,760,3221,.24,17,42)
    with Take('Chaff',141,-16.3) as u:
        u.grain(.1,1810,9230,.41,12,.4)
        u.bend(.2,511,167,.51,17,4)
        u.rasp(6,3532,762,.29,12,32)
        u.splinter(14,7,47,.38,3310)

    with Take('Simmer',213,-18.6) as u:
        u.grain(1,315,1890,.41,31,9,38)
        u.grain(4,1613,7539,.25,41,19,86)
        u.splinter(12,9,68,.36,2290)
        u.bend(0,120,351,.28,18,19,16,.97)
    with Take('Coalburst',166,-15.7) as u:
        u.body(0,131,.63,24,.67)
        u.grain(5,1330,6110,.32,18,5)
        u.splinter(5,11,64,.54,1430)
        u.grain(13,153,797,.31,24,11,31)

    with Take('Stamp',180,-16.7) as u:
        u.bend(0,241,81,.71,29,8.7)
        u.grain(1,113,466,.51,21,3)
        u.grain(6,1240,6820,.31,23,11,76)
        u.grain(14,377,1721,.21,21,14)
    with Take('Hoarfrost',293,-16.25,.16) as u:
        # Close, compressed snow. Fractures fan out from the first hard
        # click. Only the final two detached crystals ring in the air.
        u.bend(.18,825,151,.56,21,5.4,.22,.59)
        u.grain(.32,312,3226,.51,9.4,.26)
        u.grain(1,3076,10861,.31,5.35,.2)
        u.grain(4,137,722,.38,18,5,92)
        u.splinter(2,8,26,.41,2670)
        u.splinter(17,18,82,.27,3940)
        u.rasp(5,3924,1587,.155,18,27,jitter=143)
        u.grain(11,1371,8630,.15,42,16,130)
        for t,f,a,life in [(0,2184,.28,31),(3.1,1243,.21,23),(22,3112,.224,40),(41,1922,.158,38),(72,2574,.15,41),(106,1720,.057,37)]:
            u.material(t,f,a,life,False)

    with Take('Roll',179,-18.8) as u:
        for i,d in enumerate([0,18,32,43,52]):
            u.bend(d,374-i*19,187,.22,13,6)
            u.grain(d,334,2031,.28,6,3)
        u.grain(7,148,742,.31,34,17,61)
        u.rasp(5,1174,412,.15,14,57)
    with Take('Honeycomb',132,-16.5) as u:
        u.material(.8,564,.48,26,False)
        u.bend(.1,375,138,.61,17,8.9)
        u.grain(.4,1029,6317,.31,5.4)
        u.splinter(3,4,29,.21,1720)
        u.material(8,1411,.16,33)

    with Take('Lens',174,-20.4,.14) as u:
        u.grain(0,1651,7340,.23,9)
        u.bend(0,417,2113,.31,21,17,6)
        u.bend(11,2770,921,.19,21,19,7)
        u.rasp(7,801,2923,.23,18,19)
    with Take('Prismchip',221,-17.3,.19) as u:
        u.grain(.13,516,2351,.41,11)
        u.bend(1,641,202,.67,15,8.4)
        u.material(0,1791,.32,42,False)
        u.material(6.3,1496,.16,61)
        u.grain(14,2890,10874,.17,37,4,112)

    with Take('Haste',196,-18.6) as u:
        u.grain(1,333,1640,.31,13,16)
        u.bend(6,371,107,.38,26,26,24)
        u.rasp(3,1679,352,.37,24,41)
        u.grain(8,2568,9642,.23,14,19)
    with Take('Ticktock',149,-15.8) as u:
        u.grain(0,1472,8510,.37,3.1)
        u.material(.21,953,.42,17,False)
        u.bend(.1,363,139,.66,19,5.91,.53,.47)
        u.grain(2,313,2730,.36,14)
        u.material(46,674,.21,16,False)
        u.grain(46,1489,4712,.26,4.7)

    with Take('Plume',183,-19.1) as u:
        for i,ms in enumerate([0,23,39]):
            u.grain(ms,1641,8188,.18,15,13,119)
            u.bend(ms+3,1637-i*113,561,.12,17,26,14)
        u.rasp(12,381,2330,.23,14,51)
    with Take('Rouge',169,-16,.11) as u:
        u.grain(0,1188,6001,.44,9,.11)
        u.string(1,321,.36,29)
        u.bend(.6,1641,318,.49,18,8.3)
        u.grain(4,229,1270,.23,19,6)
        u.splinter(9,5,26,.27,2650)

    with Take('Shutter',192,-19.8) as u:
        u.material(0,977,.24,12)
        u.grain(.2,1090,7200,.27,4)
        u.grain(11,541,2961,.33,9,3)
        u.bend(12,342,1291,.19,31,28,9)
        u.grain(17,1236,5441,.1,34,15,62)
    with Take('Flint',143,-16.7) as u:
        u.bend(.31,805,182,.48,19,6.12,.33,.94)
        u.grain(.31,430,2521,.38,13,1.16)
        u.splinter(3,9,31,.51,3413)
        u.material(6,1274,.16,24)

    with Take('Dart',175,-18.9) as u:
        u.rasp(0,1980,247,.31,21,29)
        u.grain(3,371,1629,.32,17,21)
        u.grain(26,1809,8100,.23,21,6,62)
        u.bend(9,451,346,.21,18,14,13)
    with Take('Bubbles',183,-16.4) as u:
        u.bend(.23,169,101,.62,24,8)
        u.bend(1,432,1089,.59,19,17,1.93)
        u.bend(26,857,1336,.31,12,16,3.6)
        u.wet(5,12,81,682,.24)
        u.grain(.31,491,2789,.28,11)
        u.grain(4,1824,5679,.17,30,5.3)

    with Take('Pearl',381,-18.9,.23) as u:
        u.bend(.7,307,117,.29,29,17)
        u.material(3,1176,.15,54,False)
        u.grain(10,770,2847,.18,46,27,61)
        u.wet(11,24,129,430,.21)
        u.bend(21,212,613,.18,67,82,37)
    with Take('Call',446,-18,.27) as u:
        # Muted underwater cry. Irregular pitch and air turbulence.
        f0=146+261*np.exp(-((u.t-.135)/.083)**2)+5*np.sin(tau*13*u.t)
        x=np.cumsum(f0)*tau/HZ
        u.strike(0,np.sin(x)+.22*np.sin(2.11*x+.66),.37,97,69)
        u.grain(6,140,493,.14,74,53)
        u.rasp(17,961,169,.13,62,118)
        u.wet(21,12,206,438,.1)
    with Take('Swim',231,-18.7) as u:
        u.rasp(2,1103,192,.29,34,47)
        u.grain(26,1807,5830,.21,36,31,52)
        u.wet(46,18,91,679,.22)
    with Take('Soundwave',203,-15.6,.13) as u:
        u.bend(0,273,88,.76,46,9,.39,.34)
        u.bend(10,179,372,.29,21,28,7)
        u.grain(.4,241,2161,.38,13)
        u.grain(5,1720,7612,.27,21,7,62)
        u.wet(5,23,78,413,.39)
    with Take('Spout',318,-17.4) as u:
        u.grain(0,216,1080,.27,53,9)
        u.wet(1,31,126,741,.28)
        u.rasp(7,380,2610,.32,41,63)
        u.grain(32,1034,9941,.24,51,18,113)


def generate():
    OUT.mkdir(parents=True,exist_ok=True)
    water()
    air()
    volcanic()
    bow()
    companions()


if __name__=='__main__':
    generate()
