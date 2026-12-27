"""Original mono 44.1 kHz one-shots. Units in milliseconds.
Only the valve and the signal pistol click on the return stroke.
"""
from pathlib import Path
import sys
tools=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(tools/'Crest'))
import sounds
from sounds import Take
sounds.OUT=tools.parent/'Aftertides/Sounds/Harbour'
sounds.OUT.mkdir(exist_ok=True,parents=True)

with Take('Snap',286,-15,.078) as v:
    v.body(0,126,.8,22,.75)
    v.grain(.1,1200,7100,.68,9,.2)
    v.rasp(3,1480,207,.46,23,35,jitter=32)
    v.material(6,1432,.14,28)
    v.grain(34,90,691,.21,45,9)
    v.material(207,925,.23,14)
    v.grain(206,2750,5900,.29,7)
with Take('Tack',183,-16.5,.04) as v:
    v.body(.2,143,.59,14,1.3)
    v.grain(1,2130,8710,.56,13)
    v.material(5,785,.36,28,False)
    v.grain(23,610,2100,.18,28,2)
with Take('Valve',357,-14,.08) as v:
    v.body(.1,94,.99,33,1.18)
    v.material(.4,1620,.25,47)
    v.grain(2,1450,8100,.54,19,.25)
    v.grain(1,200,869,.48,21)
    v.rasp(7,3680,570,.42,29,65,jitter=72)
    v.bend(9,780,213,.18,42,19,6,.15)
    v.grain(32,620,4390,.28,29,22,50)
    v.material(243,970,.12,22)
    v.material(262,1190,.21,13)
    v.grain(259,870,3300,.26,8)
with Take('Shiver',234,-15,.068) as v:
    v.body(0,110,.81,21,.66)
    v.grain(.1,372,1900,.8,15,1.12)
    v.grain(.2,3300,8390,.93,6)
    v.material(1,2130,.35,43)
    v.material(8,1160,.29,29,False)
    v.splinter(14,4,51,.13,1970)
    v.rasp(21,1970,110,.27,18,43)
with Take('Charge',154,-20,.04) as v:
    v.rasp(0,148,2119,.32,17,89,jitter=38)
    v.bend(8,108,571,.18,43,48,34,.22)
    v.grain(64,1200,3210,.16,18,21,32)
with Take('Boom',564,-12.9,.174) as v:
    v.body(0,65,1.26,68,1.2)
    v.grain(.3,734,6530,.83,13,.26)
    v.material(1,456,.19,36)
    v.grain(3,145,351,.9,60,4,28)
    v.rasp(6,2630,89,.73,62,104,jitter=59)
    v.bend(11,172,72,.61,71,43,17,.74)
    v.grain(52,156,1301,.41,82,26)
    v.grain(103,1400,2630,.12,67,43)
    v.material(390,492,.21,37,False)
with Take('Break',580,-13.25,.174) as v:
    # A copper shell opens first. Lower air arrives behind the very short
    # crack and crooked pane fragments come down after the shock.
    v.grain(0,720,8100,1.52,17,.16)
    v.material(1.4,913,.39,38,False)
    v.body(3.7,69,.84,61,.93)
    v.grain(11,125,890,.85,83,7,34)
    v.bend(6,310,53,.86,77,22,8,1.16)
    v.rasp(12,2719,231,.46,49,82,jitter=78)
    v.grain(39,1470,5750,.46,36,9)
    v.material(48,1324,.21,64)
    v.splinter(48,7,185,.66,1230)
    v.splinter(134,4,171,.48,1910)
    v.grain(160,135,712,.25,88,27)

# Telegraphs only. Their attacks use shorter tails to leave space for the
# player's weapon, and the shell opening and the blade have separate attacks.
with Take('Rigging',492,-17,.064) as v:
    for t,g in [(0,.85),(47,.4),(96,.55),(173,.82)]:
        v.material(t,386-t*.42,.52*g,49,False)
        v.grain(t,412,2700,.77*g,13,2,90)
    v.rasp(0,184,412,.43,96,167,jitter=32)
    v.body(172,135,.46,34)
    v.grain(190,237,610,.21,55,15)
with Take('Outcrop',499,-18,.08) as v:
    v.splinter(3,6,120,.3,1527)
    v.grain(6,250,1730,.4,67,27)
    v.material(52,748,.24,107)
    v.material(63,1110,.13,103)
    v.rasp(63,770,2380,.21,35,129)
    v.material(180,986,.23,67,False)
with Take('Bell',1150,-17,.21) as v:
    v.grain(0,729,7235,.31,7)
    v.material(1,599,.38,125)
    v.body(1.5,111,.62,38,.44)
    for ratio,amp,tail in [(1,.63,290),(1.017,.41,299),(2.287,.34,182),(3.8,.23,174),(5.2,.089,113)]:
        v.bend(2,402*ratio,298*ratio,amp,tail,3.1,3)
    v.grain(67,213,713,.17,114,34)
with Take('Undertow',553,-18,.15) as v:
    v.grain(0,121,454,.51,97,69,27)
    v.bend(8,308,116,.29,129,136,76,1.8)
    v.rasp(19,268,1272,.61,51,177,jitter=82)
    v.grain(65,1411,3510,.21,86,110,17)
    v.rasp(140,953,217,.46,52,138,jitter=137)
with Take('Latch',371,-17.5,.04) as v:
    v.material(1,780,.28,54)
    v.grain(0,1230,6590,.7,8)
    v.rasp(14,480,1930,.53,22,87,jitter=78)
    v.material(86,1147,.24,49)
    v.grain(89,327,5900,.63,18,.34)
    v.body(92,130,.5,29,.68)
with Take('Dart',297,-17,.039) as v:
    v.rasp(0,267,2627,.48,24,57,jitter=53)
    v.grain(1,127,653,.8,41,36)
    v.rasp(48,3876,264,.72,36,100,jitter=36)
    v.body(56,101,.42,33,.84)
    v.material(66,1290,.144,56,False)
# Spectral artillery and the sound of the hull meeting the planks.
with Take('Wisp',352,-17.2,.049) as v:
    v.body(.2,104,.78,25,1.53)
    v.grain(1,1000,10600,.54,9,.8)
    v.rasp(5,1653,320,.45,39,103,jitter=120)
    v.bend(5,1362,391,.27,77,71,11,2.44)
    v.grain(23,570,2100,.21,44,5)
    v.rasp(47,127,1571,.08,28,79,jitter=58)
with Take('Keel',543,-15,.103) as v:
    v.grain(.1,578,7100,.51,8,.12)
    v.body(.35,72,1.26,47,1.23)
    v.grain(8,120,687,.67,62,8,38)
    v.material(11,318,.45,54,False)
    v.grain(12,2030,8310,.42,18,1.5)
    v.splinter(23,7,109,.23,721)
    v.body(46,54,.47,51,.21)
    v.material(102,1041,.14,27,False)
    v.rasp(100,372,127,.21,32,77,jitter=53)
with Take('Clasp',602,-17,.119) as v:
    v.body(.4,156,.48,21,.74)
    v.material(1.2,781,.67,29,False)
    v.grain(2,1070,7910,.43,12)
    v.bend(14,2697,2432,.1,114,.8,4,.27)
    v.grain(22,142,550,.38,65,9)
    v.rasp(45,438,160,.27,34,106,jitter=28)
    v.material(82,1923,.33,78)
    v.splinter(102,5,107,.146,1843)
    v.grain(164,309,1070,.19,77,23)
# Three transient signatures for the larger moving mechanisms. Their tails
# are shorter than the shortest attack recovery.
with Take('Bombard',668,-14,.158) as v:
    v.grain(.1,580,8900,.63,9)
    v.body(0,69,1.15,55,.94)
    v.grain(4,91,759,.77,54,12,92)
    v.grain(2,1900,5100,.47,18,.1)
    v.material(11,406,.34,66,False)
    v.rasp(9,1207,89,.48,39,85,jitter=101)
    v.body(45,51,.44,61,.33)
    v.grain(139,247,1490,.14,67,24)
    v.material(211,760,.14,42,False)
with Take('Cast',449,-17,.089) as v:
    v.body(0,158,.71,26,1.14)
    v.grain(0,1200,6392,.48,10)
    v.material(4,396,.45,34,False)
    v.grain(23,200,1100,.27,56,15)
    v.rasp(1,292,1574,.47,31,153,jitter=47)
    for t in (54,87,112):
        v.material(t,731-t,.18,29,False)
with Take('Snapjaw',295,-15.8,.056) as v:
    v.body(.2,182,.94,18,1.4)
    v.material(.1,1219,.47,22,False)
    v.grain(0,1041,8370,.65,6,.3)
    v.splinter(4,3,47,.22,1162)
    v.material(9,2061,.13,41,False)
    v.grain(15,418,1543,.28,31,5)

# The second round carries a sharper brass crack. The final one has the
# long pressure release of an emptied battery and a delayed breech latch.
with Take('Gundeck',612,-14.6,.154) as v:
    v.material(.4,730,.36,39,False)
    v.grain(.3,1300,8700,.8,15)
    v.body(1,82,1.15,55,.93)
    v.grain(5,94,569,.75,61,14,37)
    v.body(9.7,66,.39,56,.33)
    v.rasp(8,1509,117,.54,45,79,jitter=120)
    v.material(21,1649,.13,63)
    v.grain(27,312,2170,.18,50,23)
    v.grain(112,167,381,.21,105,21)
    v.grain(175,1162,4613,.14,11)
    v.material(176,911,.13,30)
with Take('Report',928,-13.45,.218) as v:
    v.grain(.1,879,6700,.76,16,.28)
    v.body(.55,64,1.43,74,1.25)
    v.material(4,516,.31,58,False)
    v.grain(6,105,641,.92,81,14,69)
    v.rasp(10,1709,148,.56,63,118,jitter=77)
    v.grain(41,317,1733,.36,85,30)
    v.material(88,272,.11,79)
    v.grain(131,81,510,.24,145,21)
    v.material(326,651,.27,52,False)
    v.material(363,376,.23,42,False)
    v.grain(346,930,5498,.23,18)
    v.grain(364,126,346,.28,39)
with Take('Fall',391,-17,.128) as v:
    v.rasp(1,1733,238,.52,51,216,jitter=93)
    v.grain(4,277,1108,.32,53,64,19)
    v.grain(71,1207,5142,.27,37,112,65)
    v.material(16,644,.11,67)
    v.bend(1,780,130,.21,126,158,53,1.43)
with Take('Hammer',980,-14.7,.205) as v:
    v.grain(.21,434,8660,.61,17)
    v.body(.5,79,1.1,50,.81)
    v.grain(7,170,671,.81,65,4,47)
    v.grain(22,1320,4153,.26,25)
    v.splinter(25,4,94,.22,1290)
    v.material(10,512,.4,89)
    for r,a,d in [(1,.3,179),(1.023,.13,209),(2.23,.18,94),(3.8,.089,174)]:
        v.bend(3,345*r,297*r,a,d,7.5,2.3,.28)
    v.grain(112,174,770,.16,97,39)
with Take('Reef',492,-16.2,.171) as v:
    v.body(.2,92,.79,37,.84)
    v.grain(.8,123,450,.62,52,4,27)
    v.bend(4,191,79,.4,88,41,4,1.45)
    v.grain(5,415,1850,.21,43,29,49)
    v.wet(14,25,126,377,.17)
    v.wet(71,12,179,836,.11)
    v.grain(108,155,488,.07,61,41)
# The band shears under the shot. A dry rim strike and a short wooden
# knock stand forward of the receding report. Leave space for the next gun.
with Take('Spall',407,-14.2,.106) as v:
    v.grain(0,1694,8312,.74,7,.17)
    v.body(.4,103,1.19,34,1.95)
    v.material(.9,1227,.45,36,False)
    v.grain(2,272,1256,.88,21,1)
    v.body(9,71,.68,39,.51)
    v.grain(14,168,500,.44,33,6)
    v.rasp(9,1527,738,.34,28,51,jitter=46)
    v.splinter(26,5,77,.26,1581)
    v.material(38,704,.18,41,False)
    v.material(74,1644,.09,29)
    v.grain(120,142,370,.15,72,11)

# Hits mixed below the incoming weapon. A short face strike, a blade
# shaving a rim, and the lower damped sound of a bite underwater.
with Take('Rivet',275,-15.4,.062) as v:
    v.grain(.2,1446,7100,.56,7)
    v.body(.9,119,1.1,23,1.61)
    v.material(.6,865,.59,34,False)
    v.grain(5,355,1717,.62,16,1)
    v.material(16,1923,.18,37,False)
    v.grain(25,153,494,.21,30,7)
with Take('Nick',282,-15.9,.09) as v:
    v.material(.1,1840,.42,26,False)
    v.grain(0,1729,9500,.58,11)
    v.rasp(4,4596,617,.54,26,47,jitter=68)
    v.body(5,175,.92,19,1.23)
    v.grain(12,646,2800,.37,23,1.4)
    v.material(21,2773,.23,42,False)
    v.bend(2,1217,956,.16,37,12,3.5,.37)
with Take('Bite',326,-15.6,.061) as v:
    v.grain(0,282,1869,.73,18,.27)
    v.material(.3,562,.25,21,False)
    v.grain(2,1537,5140,.42,8,.4)
    v.body(3,74,1.13,27,1.82)
    v.wet(6,18,95,211,.24)
    v.grain(28,111,405,.47,36,8)
    v.bend(32,168,93,.29,45,3,1,2.3)

# The first stroke draws steel. The return stroke is a lower and heavier
# shear in the track left behind. Its silence before impact is deliberate.
with Take('Draw',439,-14.9,.133) as v:
    v.material(.1,1828,.31,57)
    v.grain(.1,1700,7700,.69,17,.22)
    v.rasp(1,620,3690,.63,23,48,jitter=81)
    v.rasp(36,3304,378,.43,35,79,jitter=48)
    v.bend(28,762,191,.46,53,25,6.5,.92)
    v.grain(49,121,487,.41,55,4.6)
with Take('Shear',628,-12.1,.184) as v:
    v.grain(.1,2561,10830,.83,6,.12)
    v.material(.4,2142,.34,121)
    v.grain(2,429,2186,.88,16,.6)
    v.body(5,82,1.27,53,1.08)
    v.rasp(9,6128,332,.72,28,53,jitter=123)
    v.bend(14,1960,861,.19,107,49,3,.38)
    v.grain(26,79,248,.72,87,12)
    v.grain(52,618,4120,.32,79,8,52)
    v.splinter(34,11,147,.42,2860)
with Take('Scuttle',834,-13.2,.17) as v:
    v.body(0,102,1.27,33,.79)
    v.material(2,374,.36,60,False)
    v.splinter(3,12,73,.82,1035)
    v.body(9,62,1.41,77,1.25)
    v.bend(17,320,76,.53,98,43,2,1.9)
    v.grain(18,67,429,.69,115,9,35)
    v.rasp(19,2311,798,.39,61,96,jitter=32)
    v.splinter(82,12,284,.38,1980)
with Take('Torch',332,-18.1,.107) as v:
    v.grain(.1,620,4100,.44,8,.42)
    v.bend(.5,248,77,.51,41,9,3,1.22)
    v.grain(3,155,564,.82,51,6,45)
    v.rasp(4,960,3120,.28,41,24)
    v.splinter(13,9,135,.36,2240)
with Take('LongNine',1120,-11.98,.193) as v:
    v.grain(.05,1952,9910,1.21,11,.14)
    v.material(.1,454,.49,89)
    v.grain(1,406,2460,1.39,26,.92,61)
    v.body(3,71,1.54,64,1.23)
    v.bend(6,203,55,1.25,111,18,3,1.78)
    v.grain(8,61,356,.87,146,6,19)
    v.grain(29,379,2258,.41,115,14,43)
    v.rasp(11,4863,516,.52,58,89,jitter=73)
    v.body(126,81,.39,84,.21)
    v.grain(187,86,315,.39,143,25,16)
    v.splinter(169,7,276,.34,879)
with Take('Case',460,-14.2,.135) as v:
    v.grain(.09,2120,10132,.54,7,.22)
    v.body(1,128,.93,24,1.14)
    v.splinter(2,17,47,.77)
    v.bend(7,932,257,.28,35,18,.4,1.35)
    v.material(9,718,.24,63)
    v.grain(13,300,1466,.59,54,6,31)
    v.splinter(42,12,135,.43,3004)
with Take('Depth',617,-15.6,.117) as v:
    v.grain(.1,305,3790,.77,19,.24)
    v.body(2,84,1.23,39,1.15)
    v.grain(6,79,464,.72,73,2,32)
    v.material(7,451,.31,36,False)
    v.grain(21,542,2184,.38,43,9,41)
    v.splinter(28,8,155,.32)
with Take('Tension',261,-20.1,.052) as v:
    v.splinter(.2,16,73,.34,2713)
    v.grain(11,913,6718,.21,34,126,119)
    v.bend(3,710,2941,.21,22,97,121,.4)
with Take('Squall',932,-13.95,.175) as v:
    v.grain(.1,2423,13722,.79,12,.12)
    v.grain(.8,328,4180,1.28,19,.18)
    v.body(4,101,1.28,35,1.34)
    v.bend(6,2850,552,.22,22,9,1,1.8)
    v.splinter(8,25,97,.52,2546)
    v.grain(15,94,460,.74,92,14,61)
    v.grain(63,412,5857,.77,16,.47)
    v.body(67,61,.83,64,.75)
    v.grain(92,63,215,.58,134,18,22)
with Take('Rake',389,-14.2,.117) as v:
    v.wet(2,22,94,473,.43)
    v.grain(.1,186,2375,.93,32,.33)
    v.body(3,147,.79,34,.77)
    v.rasp(8,2889,339,.68,41,65,jitter=37)
    v.bend(35,402,80,.45,71,43,11,1.1)
with Take('Spout',331,-15.3,.08) as v:
    v.grain(.1,716,3241,.92,10,.18)
    v.body(1,147,.87,24,1.07)
    v.rasp(3,4528,533,.64,23,49,jitter=52)
    v.wet(5,17,79,712,.48)
    v.grain(16,301,1201,.48,39,3.7)
with Take('Salt',441,-15.8,.103) as v:
    v.body(.5,193,.84,22,1.33)
    v.splinter(1,15,74,.87,2642)
    v.material(2,1498,.52,73,False)
    v.material(21,1974,.24,46)
    v.grain(39,477,2130,.33,36,5)
