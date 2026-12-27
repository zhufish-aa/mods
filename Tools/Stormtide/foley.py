"""Aftertides · impact and anticipation sounds. No music or recorded input.
Build only standalone mono cues, in ms, 44100 Hz.
"""
from pathlib import Path
import sys
tools=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(tools/'Crest'))
import sounds
class Take(sounds.Take):
    """A take owns a unique cue on disk, including on Windows."""
    files=set()
    def __init__(self,name,*args,**kwargs):
        if name.casefold() in self.files:raise ValueError('Duplicate cue '+name)
        self.files.add(name.casefold())
        super().__init__(name,*args,**kwargs)
    def wet(self,ms,count,span,size,level):
        if not 50<=size<=3600:raise ValueError("Air-cavity frequency must be specified in Hz")
        super().wet(ms,count,span,size,level)
sounds.OUT=tools.parent/'Aftertides/Sounds/Stormtide'
sounds.OUT.mkdir(parents=True,exist_ok=True)

def brass(v,ms,frequency,volume,tail):
    # Measured-like inharmonic ratios of a large, cracked ship's bell.
    # Strike edge and the delayed reflected side, no tuned musical phrases.
    for r,gain,decay in [(1,.73,1.0),(1.027,.36,.71),(2.17,.65,.47),(3.48,.32,.32),
                           (4.92,.19,.37),(6.69,.21,.23),(8.32,.11,.13)]:
        hz=frequency*r
        v.bend(ms,hz*1.01,hz,gain*volume,decay*tail,4,.75,.06)
    v.grain(ms,1780,7140,.27*volume,6.1,.13)
    v.body(ms+.1,102,volume*.54,25,.44)

with Take('Copper',578,-17,.048) as v:
    v.grain(.1,420,4100,.6,8,.68)
    v.material(1.3,701,.34,37)
    brass(v,18,386,.53,135)
    v.grain(92,120,560,.14,63,8,68)
with Take('Chime',1046,-13.5,.074) as v:
    v.body(.32,83,1.31,41,1.23)
    v.grain(1.18,850,5890,.53,19,.18)
    v.bend(.4,213,69,.86,54,23)
    brass(v,5,317,.97,262)
    v.bend(7,981,978,.27,302,4,2)
    v.bend(13,969,969,.16,294,4,2)
    v.grain(8,220,1670,.31,82,19,56)
    v.splinter(29,12,157,.3,2128)
    v.material(73,374,.14,65,False)
with Take('Crust',503,-13,.074) as v:
    v.body(0,73,1.04,52,1.53)
    v.bend(.21,286,52,.83,66,14,1,.6)
    v.grain(2,481,3151,.58,27,3,88)
    v.material(11,392,.3,48,False)
    v.grain(33,82,587,.47,75,6,34)
    v.splinter(4,10,134,.49)
    v.grain(137,1140,2666,.22,46,12)
    v.grain(193,700,9340,.13,12)
with Take('Wind',326,-19,.052) as v:
    v.body(0,136,.55,23)
    v.material(16,500,.43,24,False)
    v.grain(73,562,2207,.21,17,4)
    v.rasp(41,360,1430,.38,52,197,jitter=68)
    v.grain(67,83,408,.45,55,139,42)
with Take('Rattle',295,-15,.051) as v:
    v.rasp(.42,2109,162,.46,30,89,jitter=46)
    v.body(6,118,.54,35)
    v.bend(6,744,112,.34,54,37,4,.34)
    v.grain(23,541,2269,.39,32,11,72)
    v.splinter(14,6,65,.19,1086)
with Take('Shears',307,-12.5,.06) as v:
    v.body(.09,125,.98,26,1.21)
    v.material(.4,1143,.47,37)
    v.grain(.14,1856,9357,.72,9,.32)
    v.body(18,184,.64,24,.7)
    v.material(23,642,.44,48,False)
    v.splinter(20,5,49,.34,2368)
    v.grain(37,240,1024,.23,54,4,75)
with Take('Crack',289,-15.5,.082) as v:
    v.material(2,1372,.6,30,False)
    v.grain(.1,1277,7845,.61,9,.2)
    v.body(1,107,.79,37)
    v.rasp(6,825,210,.49,26,64,jitter=68)
    v.wet(12,6,88,1120,.21)
    v.splinter(26,5,78,.26,2686)

# 02. The air pocket in the bell is the pad for every sound.
def vessel(v,ms,hz,power,life):
    v.bend(ms,hz*1.07,hz,.68*power,life,7,2)
    v.bend(ms+3,hz*2.612,hz*2.57,.31*power,.67*life,11,1.31)
    v.bend(ms+6,hz*1.021,hz*1.017,.40*power,.83*life,7,1.6)
    v.grain(ms,2356,7210,.19*power,5,1.72)
with Take('Tinkle',718,-17.2,.097) as v:
    v.material(.42,477,.22,39,False)
    v.bend(0,231,413,.38,42,30,6)
    vessel(v,9,832,.78,153)
    v.wet(46,6,112,960,.094)
with Take('Glass',522,-13.9,.073) as v:
    v.body(.22,92,1.17,34,1.38)
    v.bend(1.9,1470,170,.48,45,16,.18,.73)
    v.material(9,1079,.36,42,False)
    v.splinter(4,10,115,.42,2353)
    v.splinter(110,7,88,.27,3207)
    vessel(v,29,1044,.17,86)
    v.wet(16,12,156,980,.21)
with Take('Lustral',612,-13.6,.12) as v:
    v.body(.3,85,1.2,39,1.26)
    v.rasp(.1,2100,166,.52,81,88,jitter=53)
    v.grain(.51,970,7860,.51,13,4)
    v.bend(.42,931,212,.44,89,24,2.2,.47)
    v.wet(17,11,125,720,.178)
    vessel(v,19,758,.48,116)
    v.grain(82,513,2640,.18,92,33)
with Take('Breath',377,-20,.062) as v:
    v.rasp(.12,171,720,.35,34,222,jitter=23)
    v.bend(39,240,472,.26,66,108,131,.26)
    v.wet(1,4,167,580,.115)
with Take('Jet',511,-14.1,.076) as v:
    v.body(2,78,.79,57,.63)
    v.grain(.1,175,582,.45,55,26,31)
    v.rasp(.4,1304,197,.42,87,132,jitter=46)
    v.bend(1,595,156,.46,131,66,11,.38)
    v.grain(6.8,1385,4950,.36,43,8)
    v.wet(12,9,133,730,.17)
with Take('Rush',323,-16.4,.072) as v:
    v.bend(.16,471,154,.73,49,35,4,.31)
    v.bend(9,307,777,.34,50,27,4.2)
    v.grain(.46,133,963,.54,47,15,42)
    v.grain(13,877,5721,.29,33,7)
    v.wet(22,6,99,630,.24)

# 03. Short dry feathers before the impact. The far whistle is a
# double syrinx glide, with breath breaking up the end of the call.
with Take('Cry',623,-18,.128) as v:
    v.bend(0,781,1575,.49,76,24,19,.14)
    v.bend(7,1452,2557,.22,71,39,31,.21)
    v.bend(63,1621,914,.38,92,89,35,.33)
    v.bend(101,2780,1493,.19,102,112,35,.18)
    v.grain(0,874,4255,.31,89,58,73)
    v.grain(100,784,5244,.14,89,21,17)
with Take('Lift',392,-17.9,.069) as v:
    v.rasp(.42,262,1872,.29,48,156,jitter=24)
    v.grain(29,252,789,.35,45,134,28)
    v.splinter(38,6,129,.056,3046)
    for i in range(5):
        v.grain(19+i*31,640+235*i,1600+333*i,.13+i*.018,24,9,44+i*9)
with Take('Flick',271,-16.4,.063) as v:
    v.grain(.09,2571,9634,.56,7.7,.48)
    v.bend(.76,1303,417,.28,52,25,3.6,.31)
    v.grain(1,149,775,.65,36,9)
    v.rasp(5,3684,511,.39,22,49,jitter=142)
    v.grain(26,3000,9300,.18,17,3)
with Take('Plink',305,-16,.052) as v:
    v.material(.1,538,.63,38,False)
    v.bend(1.75,1207,191,.46,16,5)
    v.body(.1,119,.83,24,1.03)
    v.splinter(9,5,63,.17,1034)
with Take('Snap',502,-12.7,.081) as v:
    v.body(1,82,1.2,43,1.4)
    v.grain(.22,657,3492,.84,19,.51,71)
    v.material(1,401,.31,55,False)
    v.bend(.6,830,129,.56,41,10,1,.41)
    v.grain(4,1728,8115,.59,15,1,41)
    v.grain(9,100,367,.52,78,23,36)
    v.splinter(9,16,149,.57,1784)
    v.grain(97,818,1364,.24,33,12,49)
    v.material(161,1238,.136,27,False)
with Take('Slice',460,-14.3,.057) as v:
    v.rasp(.16,661,2153,.42,28,78,jitter=91)
    v.bend(28,776,198,.48,75,46,14,.34)
    v.grain(22,118,742,.58,59,31,32)
    v.rasp(67,3275,144,.50,42,136,jitter=43)
    v.grain(68,3680,9823,.27,12,5)
with Take('Rake',430,-14,.093) as v:
    v.bend(.21,621,132,.71,45,17,2,.34)
    v.grain(1,312,3722,.63,22,.32)
    v.body(.4,94,1.18,34)
    v.splinter(5,9,116,.36,1788)
    v.rasp(22,322,746,.44,27,97,jitter=159)
    v.grain(27,2124,7728,.24,54,17,96)

# 04. The two short ticks are the order. Breaks use a much lower,
# inharmonic strike so a return can be heard under wind and drums.
def bowl(v,where,hz,power,life):
    for ratio,level,tail in [(1,.72,1),(1.013,.58,.72),(2.27,.39,.47),
                             (3.12,.32,.29),(4.63,.18,.21),(5.04,.16,.18)]:
        v.bend(where,hz*ratio*1.024,hz*ratio,power*level,life*tail,2.2,.33,.08)
    v.grain(where,431,4500,.32*power,16,.42,72)

with Take('China',781,-17,.099) as v:
    bowl(v,0,968,.72,147)
    v.grain(31,6200,10010,.23,66,20)
    v.bend(64,922,377,.13,58,81,16)
with Take('Key',412,-17.5,.081) as v:
    bowl(v,0,658,.6,103)
    bowl(v,54,1571,.52,109)
    v.body(52,157,.4,20,.46)
    v.rasp(17,710,2642,.12,43,75,jitter=61)
with Take('Shear',357,-15,.068) as v:
    v.body(2,172,.72,24,1.61)
    v.grain(.33,738,7508,.42,19,1.31)
    v.bend(2,980,141,.32,53,31,.62,.3)
    v.grain(12,1061,3294,.31,83,8,108)
    bowl(v,11,1562,.23,53)
with Take('Plinth',394,-15,.097) as v:
    v.body(.2,93,1.19,43,.76)
    v.grain(.28,250,3950,.51,21,.51)
    bowl(v,7,462,.31,91)
    v.grain(24,228,4248,.17,58,16,107)
with Take('Gavel',581,-13,.09) as v:
    v.grain(0,80,841,.61,56,.46,86)
    v.bend(0,180,62,1.25,85,23,.29,.09)
    bowl(v,11,360,.32,109)
    v.splinter(22,8,116,.27,1473)
with Take('Surge',402,-16,.088) as v:
    v.bend(0,210,66,.47,79,73,1.61,.42)
    v.rasp(0,1310,218,.47,57,87,jitter=85)
    v.grain(12,132,1379,.47,77,8,61)
    bowl(v,1,413,.27,62)
with Take('Crock',526,-16,.08) as v:
    v.body(.65,156,.79,26,.63)
    v.grain(0,814,6006,.6,34,1.14)
    v.splinter(13,9,97,.45,2381)
    bowl(v,41,1091,.39,67)
    bowl(v,74,714,.29,41)
with Take('Shiver',853,-13,.11) as v:
    v.body(0,72,1.66,59,1.3)
    v.bend(5,272,79,.61,57,21)
    v.grain(4,463,2486,.87,49,1.78)
    v.splinter(19,26,164,.52,2153)
    for n,f in enumerate([387,725,1185,1531]):
        bowl(v,[13,22,87,141][n],f,.49-.058*n,143-14*n)
    v.grain(93,3279,8953,.19,127,34,132)

# 05 • Stone, a dry inhalation, then a pressure front. The bellow uses
# independent oscillating bands and a slow irregular restriction of air.
def growl(v,at,power):
    import numpy as np
    from math import tau
    t=v.t
    base=tau*(54*t+98*.187*(1-np.exp(-t/.187)))
    f=base+.38*np.sin(base*.573)+.118*np.sin(base*2.8)+.27*np.sin(49*t)
    puffs=(.73+.13*np.sin(base*.41)+.16*np.sin(base*.357-.47))
    for h,weight in [(1,1.18),(2,.57),(3,.39),(5,.28),(7,.156),(9,.092),(12,.037)]:
        v.strike(at,np.sin(f*h+.25*np.sin(t*34+h*.37))*puffs,power*weight,167,29)
    v.rasp(at+14,1308,321,.49*power,138,181,jitter=67)
    v.grain(at+67,128,387,.55*power,179,65,34)
    v.grain(at+14,881,2380,.18*power,96,31,52)

with Take('CinderBeast',890,-13.6,.13) as v:
    v.grain(3,427,885,.33,51,15,78)
    v.grain(6,2000,5760,.13,60,42,70)
    growl(v,31,.92)
    v.body(52,68,.53,72,.15)
    v.rasp(237,573,203,.24,129,112,jitter=37)
with Take('Gravel',433,-16,.048) as v:
    for at,fr,power in [(1,297,.59),(21,641,.44),(65,410,.38),(101,761,.28),(133,265,.69),(146,802,.33)]:
        v.material(at,fr,power,16,False)
        v.grain(at+2,461,3850,.31*power,18,3)
    v.rasp(2,212,1210,.21,42,150,jitter=41)
with Take('Scoria',473,-14,.072) as v:
    v.body(1,87,.98,42,.86)
    v.grain(7,164,2219,.51,42,9,34)
    v.rasp(8,2920,210,.41,46,98,jitter=77)
    v.grain(17,172,923,.34,77,13,32)
    v.splinter(18,8,121,.21)
with Take('Slate',527,-13.8,.061) as v:
    v.grain(.5,1196,8890,.31,9)
    v.bend(1,234,59,.98,46,25,1.2,.74)
    v.body(8,74,.82,44,.43)
    v.material(13,411,.56,34,False)
    v.material(32,964,.21,23,False)
    v.splinter(6,17,144,.46,1318)
    v.grain(29,90,416,.49,72,19,33)
with Take('Set',431,-16.4,.12) as v:
    v.grain(1,1930,8667,.35,81,6,34)
    v.rasp(5,4120,940,.14,68,71)
    v.material(18,1084,.28,38)
    v.material(58,1482,.23,43)
with Take('Bellows',827,-16,.054) as v:
    v.rasp(1,170,1561,.34,69,401,jitter=38)
    v.grain(1,172,533,.54,71,443,48)
    v.grain(57,2794,8651,.13,46,360,71)
    v.bend(33,52,141,.34,93,300,397,.19)
with Take('Flint',319,-15,.037) as v:
    v.body(1,147,.7,19,.91)
    v.material(.2,754,.42,31)
    v.grain(6,1271,7344,.36,32,4,72)
    v.splinter(2,9,74,.28)
with Take('Blast',852,-13.6,.093) as v:
    v.bend(1,318,61,1.12,74,34,2.3,.9)
    v.body(2,60,.91,75,.48)
    v.rasp(3,3350,321,.46,104,114,jitter=93)
    v.grain(5,154,588,.58,199,71,38)
    v.grain(24,1690,5070,.20,92,266,91)
    v.grain(26,579,1560,.32,142,212,51)
    v.grain(159,92,468,.59,139,186,34)
    v.splinter(93,26,397,.17)
with Take('Rupture',855,-12.8,.107) as v:
    v.body(1,58,1.12,76,1.45)
    v.grain(.3,1400,6800,.6,12)
    v.bend(1.4,261,43,.91,102,34,1.2,.98)
    v.rasp(3,3401,188,.39,67,99,jitter=83)
    v.material(10,308,.58,53,False)
    v.material(29,658,.32,39,False)
    v.splinter(1,26,280,.47,1766)
    v.grain(39,91,478,.52,146,12,31)
    v.splinter(218,6,140,.2)
with Take('Chomp',608,-13.8,.066) as v:
    v.rasp(0,3970,243,.39,68,86,jitter=73)
    v.body(14,79,.91,50,.64)
    v.body(24,151,.59,22,1.47)
    v.material(22,917,.48,23,False)
    v.material(36,431,.37,26,False)
    growl(v,25,.48)
    v.grain(91,88,358,.28,88,7,29)

# 06. A broken, reedy bugle, snow packing under the toe and an abrupt
# split in the shoulder plate. Leave air between the toe and heel.
def chipice(v,ms,gain):
    # Irregular fracture noise. Lose all metallic resonance after the
    # first snap, leave only small irregular crunches on either side.
    for i in range(10):
        f=v.rng.uniform(1370,5140)
        e=ms+v.rng.uniform(0,19)
        v.bend(e,f*1.12,f,v.rng.uniform(.16,.39)*gain,v.rng.uniform(6,24),3,.1,.28)
        v.grain(e,.5*f,f*2.28,gain*.12,8)
    v.grain(ms,732,5960,gain*.73,17)
    v.grain(ms+20,2744,10421,gain*.23,41,2,61)
with Take('Paw',266,-20.2,.048) as v:
    v.material(.1,486,.14,13,False)
    v.body(2,134,.38,14,.28)
    v.body(24,92,.37,21,.31)
    v.rasp(3,2346,618,.47,23,59,jitter=147)
    v.grain(17,2345,6401,.19,44,11,147)
    v.grain(48,113,797,.34,27,16,45)
    v.splinter(22,14,74,.15,1833)
with Take('Rut',854,-18.6,.122) as v:
    # Pressurised throat, moving formants, a brief glottal break and
    # an aspirated decay. This is an animal call, not a pitched chime.
    import numpy as np
    t=v.t
    lift=np.interp(t,[0,.04,.11,.24,.32,.42,.53,.68,.83],[0,.33,.91,1,.89,.63,.42,.33,.09])
    env=np.interp(t,[0,.017,.09,.15,.26,.31,.36,.5,.72,.84],[0,.12,.48,.8,.52,.27,.36,.2,.05,0])
    p=np.interp(t,[0,.06,.13,.25,.29,.32,.42,.57,.77],[93,148,209,194,171,183,137,120,76])
    p*=1+.021*np.sin(42*t)+.012*np.sin(92*t+1.7)+.008*np.cos(320*t)+.023*v.rng.normal(size=t.size)
    phase=np.cumsum(p)*2*np.pi/sounds.HZ
    g=1+.22*np.sin(.48*phase+.16*np.sin(61*t))+.19*np.sin(99*t+.4)
    for k in range(1,21):
        f=k*p
        v.data+=g*env*np.sin(phase*k+.161*k)*(
            .13/k+.43*np.exp(-((f-348-213*lift)/183)**2)+
            .27*np.exp(-((f-839-523*lift)/287)**2)+.13*np.exp(-((f-1804-571*lift)/347)**2))
    v.rasp(0,531,1253,.185,83,142,jitter=139)
    v.grain(76,130,376,.27,141,94,55)
    v.rasp(170,944,177,.14,87,264,jitter=41)
    v.grain(313,633,2631,.13,82,54,64)
with Take('Sprint',336,-15,.047) as v:
    v.rasp(.5,655,87,.64,65,64,jitter=81)
    v.body(2,103,.66,33,.62)
    v.grain(9,248,1112,.51,31,3,73)
    v.grain(32,1418,5721,.24,48,18,32)
    v.splinter(11,7,89,.21,2103)
with Take('Splinter',563,-12.7,.075) as v:
    v.bend(.63,249,65,1,72,24,.22)
    v.grain(.2,486,5902,.56,19,.45,86)
    v.material(2,639,.65,41,False)
    chipice(v,8,.72)
    v.grain(29,87,1415,.34,71,11,19)
    v.splinter(28,11,186,.58,1750)
    chipice(v,74,.19)
    v.splinter(130,4,119,.16,2864)
with Take('Horn',522,-18.2,.143) as v:
    v.rasp(0,414,2187,.48,64,202,jitter=78)
    v.grain(17,212,1487,.28,89,75,62)
    v.grain(44,2531,6892,.27,89,96,91)
    for k in range(11):
        ms=21+v.rng.uniform(0,185)
        v.material(ms,v.rng.uniform(1622,4107),.18,54,False)
    v.bend(8,681,2139,.13,94,163,142,.13)
with Take('Heel',483,-13.1,.062) as v:
    v.body(.3,97,1.13,49,1.14)
    v.body(9,66,.64,54,.55)
    v.material(3,409,.58,38,False)
    v.grain(0,527,3871,.51,28,.88,79)
    v.grain(31,126,331,.46,67,5,38)
    v.splinter(13,10,127,.38,2276)
    chipice(v,17,.46)
with Take('Spur',356,-16,.049) as v:
    chipice(v,0,.62)
    v.body(7,139,.51,22,.82)
    v.bend(0,1114,156,.45,48,43,.23)
    v.rasp(14,2949,384,.41,39,52,jitter=64)
    v.grain(17,596,1834,.34,35,2,83)
    v.splinter(34,7,73,.19,2843)

# 07. One spring pawl, two independent sections of chain and the
# impulse of a large piston. The chain tightens before the ship moves.
def gears(v,start,length,count,amp,closing=True):
    for i in range(count):
        u=i/count
        t=start+length*((1.54-.54*u)*u if closing else (.45+.55*u)*u)
        gain=amp*(.76+.22*v.rng.random())
        v.material(t,v.rng.uniform(511,920),gain,18)
        v.grain(t,v.rng.uniform(1150,3310),7601,gain*.56,5,.28)
        v.body(t+3,v.rng.uniform(107,190),gain*.67,11,.29)
with Take('Capstan',417,-19.6,.055) as v:
    v.grain(1,140,468,.38,83,17,64)
    gears(v,2,241,7,.36,False)
    v.bend(14,165,246,.22,82,31,7,.31)
    v.material(214,290,.48,34,False)
    v.grain(246,390,1496,.14,22,4,85)
with Take('Dog',152,-19,.043) as v:
    v.material(0,653,.73,16)
    v.body(3,157,.65,14,.23)
    v.grain(1,2132,9780,.52,6)
    v.material(22,379,.27,26,False)
with Take('Harpoon',518,-14.4,.074) as v:
    v.grain(0,391,5127,.52,21)
    v.bend(.21,274,85,.93,51,22,1.8,.26)
    v.bend(3,1287,497,.36,49,72,.33,.094)
    v.rasp(6,820,199,.62,51,93,jitter=89)
    gears(v,19,284,16,.29)
    v.grain(111,217,1335,.24,79,43,93)
with Take('BiteSteel',469,-14.9,.091) as v:
    v.material(.83,481,.56,64)
    v.grain(.35,2967,11735,.52,12,.19)
    v.body(1,87,.87,38,.66)
    v.material(13,281,.22,87,False)
    v.splinter(6,12,154,.57,2132)
    v.grain(35,158,784,.21,53,8,43)
with Take('Winch',503,-16.3,.081) as v:
    v.rasp(1,201,1934,.38,44,172,jitter=86)
    v.bend(4,168,486,.26,96,124,28,.62)
    gears(v,3,286,16,.52)
    v.grain(124,86,621,.39,96,64,88)
    v.body(263,88,.61,37,.71)
with Take('Part',664,-12.5,.112) as v:
    v.grain(0,1353,8500,.67,18,.13)
    v.grain(4,264,2132,.57,47,8,77)
    v.body(3,89,1.08,55,.58)
    v.bend(.51,2077,257,.55,49,32,.32,.42)
    v.material(6,652,.46,98)
    v.splinter(21,13,134,.64,1830)
    v.material(68,2041,.14,115)
    gears(v,105,219,5,.23,False)
with Take('Stall',541,-17,.054) as v:
    v.rasp(.18,1301,105,.47,70,187,jitter=95)
    v.grain(38,2310,6917,.24,78,22,67)
    v.grain(49,83,611,.46,73,34,51)
    v.bend(16,361,139,.21,91,77,21,.14)
    v.material(194,593,.28,37,False)
with Take('Howitzer',768,-12.3,.109) as v:
    v.grain(.05,1643,12647,.54,9,.16)
    v.body(0,64,1.31,72,.83)
    v.grain(5,108,725,.83,56,4,81)
    v.grain(12,764,2964,.41,48,1,49)
    v.bend(31,372,163,.41,85,51,4,.24)
    v.material(62,458,.31,48)
    v.grain(72,60,183,.64,101,42,32)
    v.rasp(63,452,104,.33,92,103,jitter=37)
with Take('Grape',461,-13.8,.084) as v:
    v.grain(.21,321,2167,.69,29,.34)
    v.body(1,114,1,52,.86)
    v.grain(6,1974,6081,.33,33,3,127)
    v.splinter(1,22,66,.9,1382)
    v.material(22,413,.22,53)
    v.rasp(13,1234,182,.27,52,63,jitter=96)
with Take('Depth',608,-14.2,.062) as v:
    v.body(.3,87,.82,29,.61)
    v.bend(1,231,62,.97,73,16,.41,.15)
    v.grain(6,204,2643,.62,41,6,93)
    v.grain(11,1140,5264,.23,47,3)
    v.grain(47,93,308,.67,65,4,53)
    v.splinter(13,10,136,.48,1847)
    v.material(68,350,.24,52,False)
with Take('Turbine',627,-15.2,.072) as v:
    v.body(.45,103,.71,38,.61)
    v.bend(6,731,307,.23,107,74,12,.24)
    v.rasp(2,2369,247,.43,53,173,jitter=67)
    v.grain(8,81,487,.53,93,44,49)
    v.grain(46,581,1257,.37,74,48,105)
    v.rasp(75,473,125,.31,53,89,jitter=143)

# 08. Large timber torques with two separated dry releases. The quieter
# positive answer is a tight wet click, well clear of the root snap below it.
def twig(v,ms,weight,scale=1):
    v.grain(ms,432*scale,2896*scale,.68*weight,13,.43,127)
    v.material(ms+.6,386*scale,.41*weight,26,False)
    v.grain(ms+1.3,2114*scale,5124*scale,.28*weight,11,.31)
    v.splinter(ms+2,6,38,.41*weight,1665*scale)
def flex(v,at,length,strength):
    v.rasp(at,191,767,.3*strength,34,length,jitter=183)
    v.grain(at,194,675,.49*strength,38,length*.86,73)
    for k in range(6):
        u=k/6
        tick=at+length*(.12+.9*(.58*u+.42*u*u))
        v.bend(tick,235+u*109,114+u*103,(.13+.13*u)*strength,33,8,1,.23)
        v.grain(tick,829,2433,(.26-.16*u)*strength,10,1,59)
with Take('Trunk',689,-15.4,.087) as v:
    flex(v,1,331,.95)
    v.grain(78,76,206,.61,97,87,41)
    twig(v,94,.55,.7)
    twig(v,247,.61,.93)
    v.rasp(266,297,96,.34,98,75,jitter=160)
with Take('Rustle',448,-16.6,.037) as v:
    v.rasp(0,485,4266,.31,43,52,jitter=63)
    v.grain(8,1326,5895,.27,64,16,114)
    v.grain(1,286,1576,.46,32,11,73)
    v.splinter(1,16,157,.5,2257)
    v.bend(6,214,452,.19,36,27,4,.44)
with Take('Loam',336,-15.9,.035) as v:
    v.grain(.21,94,481,.64,28)
    v.body(.5,132,.77,28,.64)
    twig(v,4,.42,.7)
    v.grain(13,431,1872,.26,31,7,196)
    v.splinter(7,11,81,.34,1391)
with Take('Graft',437,-15.5,.048) as v:
    v.grain(0,1420,6644,.34,13,3)
    v.bend(4,933,1842,.56,32,15,1.35,.08)
    v.bend(9,361,1087,.25,39,14,3,.13)
    v.grain(21,2164,3896,.23,71,9,81)
    v.material(12,1091,.17,45,False)
with Take('Scion',348,-16.2,.049) as v:
    twig(v,.37,.45,1.31)
    v.rasp(3,5108,1034,.42,29,59,jitter=29)
    v.rasp(5,731,196,.71,46,56,jitter=59)
    v.grain(1,124,438,.61,36,19,113)
with Take('RootSnap',444,-15.1,.047) as v:
    v.grain(.5,136,1163,.77,37)
    v.body(1,146,.92,31,.73)
    twig(v,0,.83,1)
    v.rasp(13,771,163,.31,58,27,jitter=73)
    v.splinter(14,8,71,.35,2307)
with Take('Rend',675,-13.5,.073) as v:
    twig(v,.24,.95,.81)
    twig(v,43,.53,1.03)
    v.material(3,523,.29,47,False)
    v.body(0,91,1.24,56,.95)
    v.grain(4,184,2838,.59,41,3,114)
    v.grain(46,71,243,.49,84,6,59)
    v.bend(31,1249,253,.23,73,33,1,.24)
    v.splinter(39,19,173,.49,2031)
with Take('Wrench',518,-16,.043) as v:
    twig(v,4,.55,.64)
    flex(v,1,179,1.21)
    v.rasp(8,164,563,.56,36,148,jitter=96)
with Take('Crease',248,-14.8,.026) as v:
    twig(v,.31,.96,1.17)
    twig(v,17,.42,.88)
    v.grain(20,378,1174,.33,23,5)
with Take('Drive',418,-15,.061) as v:
    v.rasp(0,1830,207,.71,63,66,jitter=58)
    v.grain(11,83,397,.83,42,47,41)
    v.grain(17,1821,7662,.23,45,25,116)
    v.bend(29,364,80,.53,32,19,1,.19)
with Take('Woodcut',500,-14.3,.048) as v:
    v.body(.23,122,1.02,42,.74)
    twig(v,1,.83,.68)
    v.grain(7,162,672,.61,34,4,75)
    v.material(9,271,.21,67,False)
    v.splinter(25,9,61,.39,1477)
with Take('Bury',860,-13.1,.08) as v:
    v.body(.31,81,1.26,62,.86)
    v.grain(.6,132,1920,.6,52,1.12,117)
    twig(v,2,.58,.68)
    v.body(35,97,.81,72,.59)
    v.grain(36,41,136,.44,138,8,67)
    v.splinter(23,17,219,.71,1176)
    v.grain(69,416,1637,.42,82,23,94)
with Take('Pith',459,-16.3,.042) as v:
    v.rasp(.21,218,1548,.47,39,122,jitter=88)
    v.bend(18,237,461,.31,106,37,38,.5)
    v.grain(37,282,694,.39,51,65,186)
    v.splinter(33,8,73,.27,2493)
with Take('Capsule',428,-14.5,.037) as v:
    v.body(.14,155,.83,31,.61)
    v.grain(2,442,3712,.51,23)
    twig(v,2,.53,1.15)
    v.rasp(6,2712,628,.43,46,47,jitter=47)
    v.bend(8,936,212,.27,31,14,.86,.37)
    v.splinter(4,11,82,.36,1646)

# 09. The layered elytra have two dry clicks followed by membrane chatter.
# The hot column has an air-intake cue and a separate ground return.
def chitin(v,t,gain,scale=1):
    v.body(t,204*scale,.63*gain,15,.63)
    v.material(t+.3,797*scale,.29*gain,22,False)
    v.grain(t+.7,2467,6407,.33*gain,6,.28,146)
    v.grain(t+2,930,2863,.39*gain,11,.71)
def membrane(v,ms,power):
    v.rasp(ms,1337,263,.32*power,42,99,jitter=95)
    v.grain(ms+3,193,598,.69*power,73,14,117)
    v.bend(ms+3,261,127,.21*power,86,76,14,.61)
    v.grain(ms+32,897,3376,.23*power,36,17,162)
with Take('Carapace',524,-16.1,.042) as v:
    chitin(v,1,1.12,.64)
    chitin(v,48,.84,.93)
    membrane(v,63,1)
    v.splinter(68,9,139,.52,1791)
    v.grain(103,97,231,.41,68,34,52)
with Take('Unseal',476,-15.5,.069) as v:
    chitin(v,.34,.72,.98)
    v.rasp(2,366,2345,.57,36,96,jitter=88)
    v.grain(9,1264,6397,.29,52,11,73)
    v.bend(4,218,677,.24,89,60,13,.28)
    v.splinter(19,9,103,.31,2071)
with Take('Noon',736,-16.1,.083) as v:
    v.rasp(1,322,2307,.33,51,457,jitter=114)
    v.bend(43,121,991,.23,174,289,117,.27)
    v.grain(1,144,287,.52,89,124,61)
    v.grain(202,2744,4888,.19,77,136,123)
    v.rasp(305,218,717,.39,94,87,jitter=34)
with Take('GlassTick',313,-16.8,.048) as v:
    v.grain(.31,1823,7712,.44,9)
    v.material(1,1722,.28,62,False)
    v.bend(.31,872,2131,.45,22,7,1,.12)
    v.grain(1,618,1318,.29,22)
with Take('Sunder',628,-14.6,.074) as v:
    v.bend(.35,2234,203,.68,41,13,.36,.47)
    v.grain(1,688,4984,.47,44,2,97)
    v.rasp(5,2763,226,.61,78,46,jitter=127)
    v.body(9,103,.8,37,.77)
    v.grain(21,84,263,.83,72,9,172)
    v.grain(38,3006,6586,.14,102,9,41)
with Take('Slagged',827,-13.9,.083) as v:
    chitin(v,1,.87,.62)
    v.body(3,84,.97,67,1)
    v.grain(14,149,934,.63,53,11,69)
    v.material(4,489,.23,67,False)
    v.grain(8,3842,7431,.29,107,12,153)
    chitin(v,74,.63,.9)
    v.splinter(19,27,207,.61,2277)
    v.rasp(81,718,96,.43,102,88,jitter=181)
with Take('Sunfall',661,-14.2,.068) as v:
    v.grain(.17,388,2388,.51,39,1,153)
    v.body(3,81,1.07,57,.73)
    v.grain(6,72,398,.54,74,7,53)
    v.splinter(6,16,197,.5,1018)
    v.rasp(37,1254,184,.32,58,134,jitter=110)
    v.grain(53,1363,7344,.17,119,31,54)
with Take('Clack',348,-15.2,.052) as v:
    chitin(v,.31,.9,.82)
    chitin(v,42,1.13,.72)
    v.grain(39,138,734,.37,23,19,89)
    v.splinter(44,5,66,.31,998)
with Take('Clamp',308,-15.1,.036) as v:
    v.grain(.22,254,3628,.62,11)
    v.bend(1,1941,550,.39,12,8,.74,.62)
    v.material(3,652,.25,24,False)
    v.grain(9,928,2735,.29,13,3,133)
with Take('Flit',456,-15.6,.046) as v:
    membrane(v,.52,.91)
    v.grain(9,76,389,.63,61,17,86)
    v.rasp(2,3472,311,.39,36,84,jitter=92)
    v.grain(66,622,1968,.19,43,32,218)
with Take('Cleave',466,-14,.058) as v:
    v.grain(.23,1666,5967,.46,22)
    v.body(.48,126,.91,44,.88)
    v.grain(4,341,1442,.39,38,4,142)
    v.rasp(2,4251,676,.48,38,58,jitter=47)
    chitin(v,26,.68,.61)
    v.splinter(49,12,84,.42,2422)
with Take('Beads',336,-15.7,.043) as v:
    chitin(v,.2,.81,.7)
    v.grain(3,331,2410,.57,24,2,180)
    v.rasp(5,2224,318,.32,29,31,jitter=136)
    v.splinter(4,8,57,.45,2933)
with Take('Roll',660,-16.2,.041) as v:
    for j in range(13):
        t=j*22+j*j*.58
        chitin(v,t,.32+.014*j,.43+.022*j)
    v.rasp(0,212,932,.41,61,223,jitter=158)
    v.grain(37,102,381,.44,83,117,53)
with Take('Pitch',432,-15,.047) as v:
    chitin(v,.32,.74,.76)
    v.body(.82,161,.73,34,.51)
    v.rasp(8,843,156,.63,51,63,jitter=81)
    v.grain(1,1496,7358,.24,37,5,73)
    v.bend(8,146,584,.25,32,19,4,.19)
with Take('Chip',510,-15.2,.052) as v:
    v.body(.7,127,.77,38,.51)
    v.grain(3,572,3773,.46,31)
    chitin(v,20,.54,.76)
    v.splinter(8,22,147,.66,1628)
    v.grain(32,174,743,.44,61,14,85)

# 10. Laryngeal noise, rushing air and pressure transients only.
# The low throat is cut short before the fin or shell makes contact.
def throat(v,start,ms,weight,air):
    import numpy as np
    from scipy.signal import butter,sosfilt
    sec=ms*.001
    u=np.minimum(1,v.t/sec)
    turbulent=sosfilt(butter(2,32,fs=sounds.HZ,output='sos'),v.rng.normal(size=len(u)))
    turbulent/=np.std(turbulent)
    f0=weight*(1.28-.71*u+.25*np.sin(4.33*u)+.03*turbulent)
    pulse=np.cumsum(np.maximum(f0,31))/sounds.HZ*2*np.pi
    glottis=.66*np.sin(pulse)+.24*np.sin(pulse*2+.18*np.cos(pulse*.6))+.08*np.sin(pulse*5)
    rasp=sosfilt(butter(3,(193,820),fs=sounds.HZ,btype='bandpass',output='sos'),v.rng.normal(size=len(u)))
    rasp/=np.std(rasp)
    v.strike(start,(glottis*(.82+.18*turbulent)+.21*rasp)*(1-u**3),air,ms*.51,ms*.18)
    v.grain(start+22,93,284,.26*air,ms*.231,ms*.16,34)
    v.rasp(start+33,884,177,.29*air,ms*.167,ms*.55,jitter=79)

with Take('Fathom',1050,-17.1,.124) as v:
    throat(v,0,760,121,1.12)
    v.wet(2,32,387,380,.29)
    v.grain(132,370,2206,.15,163,69)
    v.grain(313,77,146,.31,102,62,21)
with Take('Fill',487,-18.2,.064) as v:
    v.wet(10,38,289,610,.24)
    v.rasp(2,119,1721,.39,52,244,jitter=83)
    v.grain(106,435,1347,.31,51,139)
    v.grain(184,63,184,.72,33,62,36)
    v.grain(253,1747,6486,.14,25,23,93)
with Take('Billow',396,-17.8,.061) as v:
    v.grain(.1,292,1632,.7,31,7,142)
    v.grain(4,1539,5979,.32,57,11,189)
    v.bend(1,571,174,.42,47,24,2,.3)
    v.wet(9,28,133,481,.51)
    v.rasp(23,1919,429,.33,64,69,jitter=104)
with Take('Swell',874,-14.8,.105) as v:
    v.body(.12,77,.71,81,.49)
    v.grain(3,83,451,.59,118,11,32)
    v.rasp(1,416,2409,.31,76,157,jitter=193)
    v.grain(31,3811,7618,.16,126,58)
    v.rasp(159,1256,79,.67,85,228,jitter=42)
    v.wet(43,78,381,407,.38)
with Take('Shutter',644,-17,.11) as v:
    # The wooden catch releases and a hot updraft escapes.
    v.material(.1,796,.61,32,False)
    v.grain(.76,1401,4827,.38,11,3)
    v.rasp(1,161,1979,.49,65,114,jitter=53)
    v.grain(20,583,1799,.38,89,12,32)
    v.material(31,1649,.27,59,False)
    v.wet(45,17,87,824,.17)
with Take('Flank',817,-16.5,.104) as v:
    v.grain(2,121,495,.61,114,92,24)
    v.grain(87,592,3677,.25,167,61,128)
    v.bend(36,253,65,.38,120,179,64,.7)
    v.wet(1,43,327,367,.4)
    v.rasp(17,182,811,.41,85,141,jitter=53)
with Take('Thrash',973,-12.9,.093) as v:
    v.grain(0,614,5703,.85,13,.33)
    v.body(.19,77,1.39,67,1.7)
    v.bend(.13,247,53,.82,102,29,.77,.78)
    v.grain(3,291,1732,.56,56,4,86)
    v.wet(7,65,217,431,.59)
    v.wet(36,49,361,839,.28)
    v.grain(34,82,413,.63,116,16,22)
    v.rasp(12,3728,481,.43,117,93,jitter=112)
    v.grain(62,2183,9217,.17,143,43)
with Take('Gullet',671,-17.1,.084) as v:
    throat(v,0,387,93,1.08)
    v.wet(46,27,183,283,.39)
    v.grain(72,387,1772,.29,117,58,157)
    v.bend(88,81,244,.51,95,125,66,.4)
with Take('Cannonade',746,-13.1,.094) as v:
    v.grain(.14,328,5734,.69,22,.49,67)
    v.body(.34,87,1.32,57,1.15)
    v.bend(3,447,81,.68,79,49,1.1,.84)
    v.grain(5,67,301,.56,81,4,59)
    v.wet(7,46,168,589,.57)
    v.rasp(6,3376,127,.68,63,117,jitter=49)
    v.grain(32,2361,6743,.17,153,11,57)
with Take('Crash',681,-14.7,.12) as v:
    v.grain(.18,1154,7255,.61,20)
    v.body(.29,128,.92,42,.86)
    v.grain(3,143,763,.54,52,4)
    v.rasp(6,1869,143,.47,62,83,jitter=186)
    v.wet(12,62,261,744,.52)
    v.grain(33,70,341,.61,68,21,61)
with Take('Geyser',613,-16.2,.065) as v:
    v.wet(0,71,258,293,.58)
    v.rasp(4,281,3127,.48,105,82,jitter=174)
    v.grain(9,577,1921,.41,73,37)
    v.wet(79,41,229,814,.37)
    v.grain(119,491,7638,.27,107,22,79)
with Take('Draw',784,-17.1,.09) as v:
    v.wet(2,54,348,473,.37)
    v.rasp(32,127,1317,.25,65,287,jitter=91)
    v.grain(6,238,727,.23,74,173,37)
    v.bend(32,328,145,.46,147,223,131,.41)
    v.grain(181,74,176,.61,83,37,56)

# 11 • Shell air, wet stone and porcelain contact. The small hinge click is
# right on closure. A separate crack follows the reflected pupil, if any.
with Take('Lacuna',681,-18.6,.116) as v:
    v.wet(0,15,191,221,.33)
    v.bend(3,180,84,.36,114,109,43,.41)
    v.grain(14,263,961,.64,133,17,77)
    vessel(v,36,481,.46,169)
    v.grain(18,2372,7826,.19,86,52,118)
    v.rasp(29,753,158,.19,77,138,jitter=91)
with Take('Sink',539,-18,.086) as v:
    v.body(.68,98,.73,51,.8)
    v.grain(4,612,2671,.43,36,2.1)
    v.wet(.8,26,137,398,.32)
    v.bend(19,317,117,.29,76,28)
    v.grain(35,110,421,.16,85,22)
with Take('Tighten',439,-18.3,.037) as v:
    v.grain(2,442,2152,.46,67,249,113)
    v.grain(17,168,734,.55,73,195,61)
    v.grain(14,1834,5628,.23,46,286,91)
    for j in range(10):
        ms=211+109*(j/10)**.77
        v.bend(ms,801+j*32,365+j*41,.39,9.61,4.29,.64,.59)
    v.material(301,1350,.27,25,False)
with Take('Latch',290,-13.6,.041) as v:
    v.body(0,177,.97,24,1.18)
    v.material(.17,796,.72,24,False)
    v.grain(.26,934,8141,.43,4,.11)
    v.grain(7,216,1337,.68,19,.5,83)
    v.wet(9,13,25,692,.31)
    v.bend(12,211,79,.57,19,21,2,.23)
with Take('Breakglass',726,-13.7,.102) as v:
    v.body(.35,104,1.2,47,1.32)
    v.grain(1,324,3687,.75,30,.63,101)
    chipice(v,2,.93)
    v.material(6,476,.52,61,False)
    v.bend(10,943,323,.55,73,59,1.31,.36)
    v.splinter(27,33,239,.41,3621)
    v.wet(88,17,373,891,.26)
    v.grain(33,71,313,.62,123,11,19)
with Take('Pneuma',642,-16.8,.082) as v:
    v.body(.44,115,.91,44,.86)
    v.rasp(1.3,231,3739,.48,82,159,jitter=136)
    v.grain(2,491,3485,.53,86,4,35)
    v.bend(10,361,114,.68,69,45,1,.74)
    v.wet(0,33,229,514,.37)
    v.grain(142,1670,8350,.12,128,21)
with Take('Belch',431,-14.7,.065) as v:
    v.body(.27,125,.89,31)
    v.bend(.54,1382,151,.65,34,42,1.2,.46)
    v.grain(2,491,5917,.48,17,1.11)
    v.wet(8,19,61,412,.32)
    v.material(11,755,.26,36,False)
    v.rasp(27,2123,177,.41,48,34,jitter=54)
with Take('Spindle',365,-16,.062) as v:
    v.body(.16,151,.82,27,.85)
    v.grain(0,813,4476,.45,13,1.3)
    v.bend(.42,2113,519,.19,33,19,.66,.24)
    v.grain(1,1341,5357,.31,32,17)
    v.wet(28,12,86,712,.31)
    v.bend(4,473,153,.46,28,22,1.5,.56)
    v.splinter(6,12,64,.28,3675)
    v.grain(11,161,925,.32,46,7,38)
with Take('Glisten',477,-17.9,.096) as v:
    v.wet(.42,19,105,1032,.29)
    vessel(v,.21,993,.55,91)
    v.grain(6,2153,6572,.17,87,32)
    v.grain(28,473,1642,.61,48,94,85)
    v.bend(18,287,222,.19,83,79,33,.16)
    v.wet(31,24,111,542,.25)
with Take('Creak',382,-17,.061) as v:
    v.material(.28,695,.39,37,False)
    v.grain(7,231,973,.23,42,31,49)
    v.rasp(0,563,2268,.32,63,105,jitter=138)
    for j in range(8):
        v.grain(16+j**1.47*11,243+29*j,1667+171*j,.34,6.7,.2,44)
with Take('Drop',374,-16.2,.051) as v:
    v.grain(0,944,3018,.49,49,15,81)
    v.grain(3,112,1162,.63,57,11,61)
    v.rasp(6,3445,83,.53,41,58,jitter=123)
    v.bend(2,405,79,.42,73,63,17,.64)
with Take('Ingot',773,-13.3,.096) as v:
    v.body(.42,89,1.38,63,1.24)
    v.grain(.23,1146,5213,.65,19,.17,124)
    v.bend(1,249,47,.72,49,28,1,.48)
    v.grain(1,228,1178,.73,43,4,48)
    bowl(v,4,292,.42,103)
    v.material(16,582,.47,61,False)
    v.splinter(7,31,164,.33,1982)
    v.wet(26,43,276,413,.27)
    v.grain(33,65,182,.53,135,21)
with Take('Pincer',221,-20.1,.039) as v:
    v.grain(0,277,1641,.6,13,.83)
    v.material(.35,1663,.38,19,False)
    v.wet(6,7,39,713,.31)
    v.grain(3,1213,6181,.28,19,.4,63)
    v.grain(6,213,497,.46,27,12)
    v.bend(13,498,348,.17,23,16,3,.45)

# 12 • Heavy vestments and a single copper fixture. Nothing sustained
# under the fight. The ring after batting the glass is deliberately dry.
def ringbolt(v,t,f,g):
    v.material(t,f,g,53)
    v.material(t+4.6,f*1.86,.43*g,64,False)
    v.grain(t+.4,2600,7100,.37*g,6,.24)
    v.bend(t+1,f*2.37,f*2.16,.18*g,47,14,.83,.21)
def tinder(v,t,num,length,g):
    for n in range(num):
        delay=t+v.rng.random()**1.43*length
        a=g*(.31+.69*v.rng.random())*(1-.5*(delay-t)/length)
        v.grain(delay,706+v.rng.random()*1320,6200,a,3+6*v.rng.random(),.12)
        v.grain(delay+.64,176,990,.68*a,5+7*v.rng.random(),.46)

with Take('Procession',630,-18,.078) as v:
    v.rasp(.31,310,881,.17,46,91,jitter=28)
    v.grain(5,91,235,.24,99,62,24)
    ringbolt(v,91,426,.46)
    v.body(88,136,.32,22,.5)
    v.grain(121,313,2521,.21,31,17,66)
    ringbolt(v,172,591,.29)
with Take('Sling',443,-14.6,.059) as v:
    v.body(.4,123,.82,31,.89)
    v.grain(5,1970,6517,.3,16,.3)
    v.material(1,621,.47,45)
    v.rasp(2,1847,341,.37,37,55,jitter=43)
    v.grain(18,158,329,.55,47,8,24)
    tinder(v,28,8,98,.22)
with Take('ReturnCopper',541,-13.2,.055) as v:
    v.body(0,121,1.16,26,1.07)
    ringbolt(v,1.4,1014,.89)
    v.material(6.8,492,.54,91)
    v.splinter(14,5,51,.4,3560)
    v.grain(3,630,2849,.32,31,6)
    v.rasp(17,211,2441,.19,43,46,jitter=89)
with Take('Gauntlet',362,-14.1,.06) as v:
    v.grain(.1,1173,7570,.32,8)
    v.body(1.6,91,.94,37,.68)
    ringbolt(v,6.7,386,.53)
    v.material(20,834,.27,38)
    v.body(25,157,.28,16,.88)
with Take('Porcelain',875,-12.5,.087) as v:
    v.grain(.1,843,8188,.87,17,.23)
    v.grain(1,176,782,.72,33,3,95)
    v.bend(2.1,224,58,1.12,91,18,.83,.65)
    v.body(3,72,1.34,54,1.14)
    v.material(2,1758,.47,94,False)
    v.splinter(5,17,134,.72,2906)
    v.rasp(36,617,83,.33,103,65,jitter=17)
    v.splinter(102,9,288,.29,2787)
    v.grain(67,250,1622,.29,94,41,21)
with Take('OilFire',699,-13.4,.08) as v:
    v.body(.1,71,1.41,53,1.03)
    v.grain(1,1250,6084,.54,14,.44)
    v.grain(1.4,97,614,.91,69,17,53)
    v.bend(6,152,55,.86,72,21,.8,.27)
    ringbolt(v,9,583,.28)
    v.rasp(16,2417,157,.28,54,75,jitter=39)
    tinder(v,15,24,284,.47)
with Take('SetIron',332,-16.5,.045) as v:
    v.grain(.15,517,2794,.31,12,2)
    v.material(.7,295,.65,35)
    v.rasp(3,266,1351,.13,14,41)
    v.body(48,172,.61,21,1.1)
    v.material(52,478,.42,41)
    v.grain(51,2120,6951,.43,9)
with Take('Stroke',295,-16.2,.046) as v:
    v.grain(.1,262,705,.7,28,2,89)
    v.bend(.1,521,87,.58,37,17,3,.23)
    v.rasp(.3,3512,159,.41,29,45,jitter=31)
    v.grain(28,72,273,.71,34,11,44)
with Take('ImpactIron',650,-12.6,.065) as v:
    v.body(.11,64,1.58,58,1.4)
    v.grain(1,144,491,1.09,31,1.66,79)
    v.material(2.3,315,.62,75)
    v.grain(2,960,7838,.77,12,.12)
    v.grain(13,293,1278,.57,34,6,67)
    ringbolt(v,29,753,.33)
    v.bend(7,182,47,.71,76,11,.83,.79)
    v.splinter(37,7,125,.38,1520)
    tinder(v,21,13,177,.33)
with Take('Shovel',368,-18.7,.041) as v:
    v.rasp(0,395,1570,.31,31,64,jitter=66)
    v.grain(7,113,576,.54,31,46,47)
    v.material(31,376,.39,30,False)
    tinder(v,19,7,115,.34)
with Take('Cinders',426,-15.6,.054) as v:
    v.grain(.14,130,811,.74,37,1,36)
    v.body(.88,124,.74,39,.75)
    v.grain(1,1626,4864,.47,24,6)
    v.rasp(3,1669,321,.35,38,46)
    tinder(v,3,13,173,.45)
with Take('Handful',279,-16.1,.046) as v:
    v.body(.4,142,.72,22,.97)
    v.grain(1,374,2111,.76,9,.4)
    v.grain(5,153,347,.65,29,7,62)
    v.rasp(2,3021,436,.24,24,23,jitter=93)
    tinder(v,7,7,104,.22)
with Take('Inhale',386,-18.3,.05) as v:
    v.rasp(.14,214,1466,.27,34,130,jitter=39)
    v.grain(23,127,381,.35,51,119,23)
    v.material(118,641,.17,37)
    v.grain(107,2516,6897,.22,21,14,41)

# 13. Small rigid scale tips over a low displaced-water transient.
# A finite envelope on the catch leaves an actual silence before recoil.
def barb(v,d,f,g,t):
    for k,w,a in [(1,.79,1),(1.077,.42,.66),(2.52,.28,.56),(3.17,.19,.34),(4.39,.14,.3)]:
        v.bend(d,f*k*1.029,f*k,g*w,t*a,4,.43,.08)
    v.grain(d,1170,7720,.33*g,6.1,.3)
with Take('Pelagic',825,-17,.094) as v:
    v.rasp(.1,98,607,.44,100,179,jitter=33)
    v.bend(6,74,211,.53,199,136,107,.33)
    v.rasp(135,1081,184,.31,87,166,jitter=52)
    v.wet(38,11,243,501,.156)
    barb(v,166,721,.33,133)
with Take('RatchetFin',390,-17.5,.044) as v:
    for j,d in enumerate([0,48,87,114,134]):
        v.material(d,694+j*j*27,.27,9)
        v.grain(d,674,3312,.33,6)
        v.body(d,176,.41,11,.81)
    v.rasp(46,181,2491,.34,24,169,jitter=111)
with Take('BarbShot',494,-13.2,.054) as v:
    v.body(.1,89,1.03,40,1.54)
    v.grain(.46,473,1791,.53,11,.27)
    v.bend(1,1247,130,.56,53,24,.61,.41)
    barb(v,1.7,1417,.59,57)
    v.rasp(6,4811,326,.42,31,59,jitter=83)
    v.wet(18,7,119,761,.18)
with Take('Standstill',390,-15.1,.022) as v:
    v.grain(.25,1511,5873,.51,8)
    v.rasp(1,173,2200,.29,17,68,jitter=56)
    v.body(.3,157,.77,27,.63)
    barb(v,4,1163,.69,83)
    v.grain(71,411,4933,.34,3)
with Take('IntakeGills',295,-18.1,.029) as v:
    v.rasp(.1,260,1430,.42,15,119,jitter=91)
    v.grain(7,142,430,.31,47,81,32)
    v.wet(.1,6,93,612,.13)
with Take('Kickback',464,-13.6,.074) as v:
    v.grain(.2,377,3400,.73,21,.28)
    v.body(.2,92,.94,36,1.47)
    v.bend(.7,241,1401,.32,39,21,4,.44)
    v.rasp(2,1910,127,.48,55,57,jitter=86)
    v.wet(5,14,121,621,.23)
with Take('Slit',250,-16.4,.043) as v:
    v.body(0,156,.7,19,.58)
    v.bend(1,676,91,.43,29,15,.1,.34)
    v.grain(.1,1082,5813,.36,9,.26)
    v.grain(5,310,1590,.49,28,6,92)
    v.wet(4,5,52,907,.16)
with Take('SnapBarb',792,-12,.083) as v:
    v.grain(.1,370,1276,.84,24,.14)
    v.grain(.2,1181,8840,.77,16,.11)
    v.body(3,71,1.36,66,1.44)
    v.bend(.83,303,51,.98,76,24,2,.61)
    v.material(5,758,.64,46,False)
    barb(v,12,1450,.49,155)
    v.splinter(7,24,147,.46,3064)
    v.splinter(97,14,258,.19,2011)
    v.wet(38,14,239,705,.14)
with Take('CatchAir',448,-18.5,.072) as v:
    v.grain(.35,87,350,.51,75,81,28)
    v.rasp(14,271,2337,.31,38,155,jitter=36)
    v.bend(22,92,457,.34,59,134,155,.02)
with Take('LatchFin',386,-16.9,.054) as v:
    v.body(.71,162,.46,18)
    barb(v,3,836,.52,73)
    v.material(29,481,.43,38,False)
    v.grain(27,914,7653,.47,9)
    v.rasp(29,486,1847,.27,34,118,jitter=47)
with Take('SurgeIn',629,-12.9,.081) as v:
    v.body(1,81,1.23,59,.69)
    v.bend(.35,587,68,.69,72,18,.69,.57)
    v.grain(.1,157,810,.78,79,8,64)
    v.grain(.2,1293,5317,.48,26,.68)
    v.rasp(3,3997,122,.63,61,147,jitter=43)
    v.wet(27,14,148,682,.22)
with Take('GlassBrake',367,-14.3,.031) as v:
    v.grain(.1,984,7649,.56,21,.34)
    v.rasp(.12,364,3866,.42,13,43,jitter=84)
    v.body(.1,135,.64,23,.9)
    barb(v,1,1034,.81,63)
    v.splinter(6,12,83,.29,2462)
with Take('SurgeOut',583,-12.7,.07) as v:
    v.body(.3,77,1.27,53,1.4)
    v.grain(.2,473,2316,.72,37,.3)
    v.grain(4,79,604,.85,79,17,51)
    v.bend(4.6,948,172,.44,61,37,6,.26)
    v.rasp(4,2706,160,.51,49,91,jitter=76)
    barb(v,2,1552,.33,54)
    v.wet(13,13,147,966,.25)
with Take('Downbeat',337,-16.5,.048) as v:
    v.body(.4,141,.79,25,1.24)
    v.rasp(.1,1190,131,.39,31,52,jitter=89)
    v.grain(3,975,3957,.41,21)
    v.wet(8,9,79,864,.22)
with Take('Slough',390,-19.3,.067) as v:
    v.rasp(.1,152,1745,.24,48,76,jitter=58)
    v.grain(4,434,3460,.31,42,36,110)
    v.wet(13,11,119,770,.24)
with Take('FanIntake',308,-19,.055) as v:
    v.grain(.3,132,723,.41,42,53,31)
    v.rasp(2,277,2484,.25,18,123,jitter=102)
    barb(v,67,884,.16,38)
with Take('FinTear',419,-14,.053) as v:
    v.body(.22,118,.81,31,1.08)
    v.grain(.13,1093,8120,.58,13,.35)
    v.grain(1,168,591,.49,56,2,64)
    v.rasp(5,2487,208,.42,31,47,jitter=58)
    barb(v,3.4,1281,.43,83)
    v.splinter(2,10,76,.31,2413)
with Take('Brittle',220,-19.6,.036) as v:
    v.splinter(.23,10,54,.27,3260)
    v.material(1,1345,.41,24)
    v.grain(17,932,2823,.32,14,9,125)
with Take('Raker',169,-16.6,.028) as v:
    v.body(.25,153,.6,17,.75)
    v.grain(.4,968,7702,.49,7)
    v.bend(.3,1018,152,.37,28,12,1,.42)
    v.wet(1,4,29,937,.22)
with Take('Shoalfall',503,-13.7,.072) as v:
    v.body(.15,82,1.08,48,1.29)
    v.grain(.2,152,513,.66,53,12,41)
    v.bend(.33,354,63,.6,44,17,.32,.27)
    v.grain(1,855,4251,.58,24,1)
    v.wet(6,15,104,581,.24)
    v.splinter(10,14,93,.24,1940)


# Drowned Fugue. Compressed air, a stuck key and the hammer of the
# wind chest. Separate attacks for a nearby discharge, distant rank and
# safety valve. No pitched sequence is baked into the sound effects.
def sleeve(v,t,f,g,length):
    for part,ratio,r,life in [(0,1,.77,.88),(1.75,1.126,.42,.61),
                                 (1.1,2.716,.37,.51),(.4,4.91,.24,.36),(3,7.437,.18,.21)]:
        h=f*ratio
        v.bend(t+part,1.066*h,h,g*r,length*life,11,1.3,.28)
    v.grain(t,836,4306,.44*g,6,.4)
    v.grain(t+4,281,966,.26*g,length*.44,7,51)

def exhaust(v,t,power,ms,cold=False):
    v.grain(t,1874,7011,.47*power,ms*.12,.56)
    v.grain(t+1,368,2461,.48*power,ms*.31,3.1,58 if cold else 79)
    v.rasp(t+3,3155 if cold else 1956,227 if cold else 108,.54*power,ms*.24,ms*.62,jitter=63)
    v.grain(t+ms*.29,117,389,.38*power,ms*.31,11,33)

with Take('Hull',808,-16.6,.092) as v:
    v.rasp(0,1032,137,.38,119,164,jitter=25)
    v.grain(9,72,330,.34,106,89,26)
    sleeve(v,43,186,.34,187)
    v.body(139,82,.63,60,.37)
    v.wet(75,19,302,490,.21)
with Take('Rigging',449,-18.3,.053) as v:
    for k,t0 in enumerate([0,32,59,77,92,103]):
        v.grain(t0+.13,840,3925,.31,5,.46)
        v.material(t0+1,606+34*k,.25,13)
    v.body(107,102,.37,32,1.2)
    v.rasp(4,222,1733,.26,48,104,jitter=58)
with Take('Eject',663,-14.9,.068) as v:
    v.body(.1,97,1.1,46,.46)
    v.grain(.2,107,794,.95,57,3,43)
    v.grain(1,1741,7531,.42,7,.38)
    v.rasp(1,879,3244,.56,41,69,jitter=62)
    sleeve(v,8,429,.49,81)
    v.wet(18,13,153,792,.24)
with Take('BellowsOpen',490,-18.2,.052) as v:
    v.grain(.1,127,611,.53,69,133,19)
    v.grain(7,916,4470,.25,51,181,61)
    v.rasp(11,141,1311,.34,57,156,jitter=24)
    sleeve(v,17,218,.32,74)
with Take('BoltLock',552,-14.4,.061) as v:
    # A clean, high catch for the safe vent, then the escaping hiss.
    v.body(.1,149,.49,21,1.1)
    sleeve(v,.47,1181,.75,113)
    v.material(13,1629,.42,77)
    v.grain(16,1104,6442,.34,45,3,61)
    v.wet(38,7,106,890,.21)
with Take('DeepLock',405,-15.8,.061) as v:
    v.body(.34,84,.86,36,.82)
    v.rasp(0,2583,156,.43,26,56,jitter=51)
    sleeve(v,1,282,.48,48)
    v.grain(13,152,448,.44,40,17,43)
with Take('FireValve',911,-11.65,.068) as v:
    v.grain(.27,193,2437,.85,27,.33)
    v.body(.54,63,1.43,95,1.12)
    v.bend(2,492,51,.94,101,26,2,.54)
    exhaust(v,5,1.16,315,True)
    v.grain(8,166,557,1.09,129,42,27)
    sleeve(v,22,337,.41,142)
    v.wet(73,27,273,482,.21)
with Take('SplitPipe',813,-12.3,.073) as v:
    sleeve(v,0,338,.87,191)
    v.body(.26,91,1.1,62,1.32)
    v.grain(.33,587,8204,.81,18,.37)
    v.material(5,1199,.64,113)
    v.splinter(5,20,77,.49,2755)
    v.splinter(48,23,264,.35,1559)
    v.grain(61,219,783,.45,78,21,54)
    v.wet(45,21,352,712,.23)
with Take('PressKey',213,-18.4,.032) as v:
    v.body(.22,156,.48,17,1.02)
    v.grain(.1,1153,7212,.32,11)
    sleeve(v,14,627,.32,23)
with Take('SpitValve',368,-14.9,.058) as v:
    v.body(.17,109,.84,34)
    v.grain(.75,131,610,.67,31,4,57)
    v.bend(.22,364,89,.7,35,19,.53,.56)
    exhaust(v,1,.96,111)
    v.wet(8,12,67,631,.19)
with Take('SpitHorn',432,-14.5,.046) as v:
    v.body(.25,134,.89,26,1.16)
    exhaust(v,.2,1,106,True)
    v.material(1,572,.42,43)
    v.rasp(11,2087,228,.45,39,66,jitter=78)
    v.wet(3,7,95,822,.23)
with Take('Spent',418,-18.9,.049) as v:
    sleeve(v,.31,536,.4,41)
    v.splinter(2,7,104,.32,2262)
    v.rasp(4,665,146,.37,58,114,jitter=54)
    v.wet(12,14,222,429,.28)

with Take('PistonSet',348,-16.9,.05) as v:
    v.grain(.1,218,1007,.44,44,33,62)
    v.rasp(.1,190,2426,.32,39,69,jitter=83)
    sleeve(v,51,712,.52,58)
    v.body(55,128,.58,21,1.3)
with Take('Crackle',166,-18.9,.022) as v:
    # Shorter than one two-port response. The following shot can be
    # heard even when both wrists are actuated in the same frame.
    v.grain(.1,1181,7366,.58,6)
    v.body(.44,186,.68,16,.65)
    v.bend(1,896,159,.61,18,9,.66,.4)
    v.grain(3,244,1367,.43,17,3.4,121)
    v.wet(7,4,27,832,.29)
with Take('ArmourSet',532,-16.5,.045) as v:
    v.grain(.1,109,448,.52,55,7,33)
    for k,t in enumerate([1,19,55,86]):
        v.material(t+.33,435+126*(k%2),.32,32)
        v.grain(t+.18,1283,6693,.57,6.66)
        v.body(t+.53,109,.51,18,.94)
    v.rasp(43,516,1831,.32,52,69,jitter=74)
with Take('DoubleLatch',547,-14.9,.063) as v:
    sleeve(v,.1,388,.76,93)
    sleeve(v,49,407,.61,71)
    v.body(1,87,.63,40,1.28)
    v.body(51,147,.66,28,.91)
    v.grain(53,704,6238,.57,11)
    v.rasp(75,86,946,.39,56,128,jitter=52)
with Take('WindPunch',634,-12.9,.063) as v:
    v.body(.14,71,1.04,74,1.1)
    v.grain(.12,947,6761,.67,23)
    v.rasp(4,2838,72,.76,83,104,jitter=42)
    v.grain(6,162,629,.86,84,26,17)
    v.bend(3,305,74,.63,93,54,14,.33)
    v.wet(5,17,143,687,.16)
with Take('BiteDown',569,-11.6,.054) as v:
    # Hard metal-on-metal close with two slightly offset contacts.
    v.body(.18,81,1.38,52,1.51)
    v.body(4.8,106,.7,31,1.37)
    v.grain(.19,233,1362,.89,25,.19)
    v.grain(.1,1540,7370,.69,18,.4)
    sleeve(v,2.2,484,.72,96)
    v.material(5.7,795,.64,61,False)
    v.splinter(8,15,121,.29,3108)
with Take('DrawBell',328,-17.5,.038) as v:
    v.rasp(.18,224,2395,.51,37,92,jitter=63)
    v.grain(1,103,563,.46,37,68,32)
    sleeve(v,26,355,.24,63)
with Take('OpenCase',699,-16.6,.079) as v:
    v.grain(.2,88,274,.55,103,49,28)
    v.body(.27,88,.6,44,.46)
    v.rasp(4,1534,162,.43,79,139,jitter=57)
    for t,f in ((1,212),(27,226),(42,243),(68,201),(121,238)):
        sleeve(v,t,f,.18,73)
    v.wet(33,26,217,705,.17)
with Take('StackOpen',424,-18.1,.039) as v:
    v.grain(.32,178,916,.38,33,11,44)
    v.rasp(4,261,2195,.38,49,88,jitter=81)
    v.material(49,608,.39,42,False)
    v.splinter(6,9,52,.19,2011)
with Take('StackAttack',609,-13.7,.06) as v:
    v.grain(.19,197,1216,.79,23,1)
    v.grain(.2,1582,6567,.72,9,.18)
    v.body(.3,96,.92,41,.86)
    sleeve(v,1,435,.63,83)
    v.rasp(6,1017,162,.47,49,41,jitter=73)
    v.wet(28,14,88,588,.17)
with Take('Forte',628,-15.4,.083) as v:
    # Background flues are one spatial group, not one sound per pellet.
    exhaust(v,.27,.76,176)
    v.body(1,73,.94,63,.63)
    v.grain(3,112,487,.57,82,17,42)
    sleeve(v,25,182,.31,83)
    v.wet(39,19,162,477,.18)
