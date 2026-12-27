"""Render dry, distinct one-shots. Only contact events play the body layers."""
from pathlib import Path
import sys
here=Path(__file__).resolve().parent
sys.path.insert(0,str(here.parent/'Crest'))
import sounds
from sounds import Take

root=here.parents[1]/'Aftertides/Sounds'
def write():
    sounds.OUT=root/'Impact'
    # 5 ticks of suction. The jet itself vents at 83 ms without a hit sound.
    with Take('Boil',341,-18.4,.047) as u:
        u.rasp(0,290,2420,.20,13,62,jitter=33)
        u.bend(4,315,820,.095,26,54,15)
        u.grain(60,430,3600,.29,34,22,51)
        u.rasp(78,2850,380,.17,34,68,jitter=67)
        u.grain(80,5200,9200,.20,26,6,120)
        u.grain(82,160,680,.21,70,9,32)
        for n in range(5):
            u.bend(110+n*14,434+113*n,770+185*n,.055,17,12,2)
        u.grain(171,921,7970,.084,56,24,41)
        u.wet(13,19,54,482,.13)
        u.wet(90,52,158,698,.16)
        u.rasp(99,570,3760,.117,51,73,jitter=53)
    with Take('SplashHit',258,-12.0,.083) as u:
        u.body(.1,85,1.06,39,1.26)
        u.grain(.2,2400,7570,.64,7.8,.23)
        u.bend(2,1150,197,.65,19,5,1,.44)
        u.bend(13,117,66,.76,57,22,2)
        u.grain(12,280,1830,.24,32,7,63)
        u.material(1.15,1295,.21,31,metal=False)
        u.wet(3,34,87,541,.23)
        u.grain(31,1100,6790,.174,39,9,95)
    sounds.OUT=root/'Crest'
    with Take('PlumePact',162,-22,.04) as u:
        u.grain(.5,1100,5510,.28,15,2)
        u.rasp(6,380,1230,.23,22,36)
        u.bend(3,1342,604,.19,25,12,4)
    with Take('Plume',116,-20.2,.035) as u:
        u.grain(0,3170,9120,.32,11,.72)
        u.rasp(0,2810,451,.23,8,29)
        u.bend(0,2270,422,.22,12,9,2)
    with Take('Drivepin',208,-15.6,.065) as u:
        u.rasp(0,2010,273,.33,12,27)
        u.bend(1,1230,168,.47,26,13,1.5,.26)
        u.grain(3,2800,8900,.18,16,2,130)
        u.grain(9,118,964,.19,27,11,97)
        u.bend(1.2,572,121,.58,39,11,1.3,.15)
        u.grain(6,128,513,.35,37,6,47)
        u.rasp(8,581,4500,.175,19,31,jitter=23)
    with Take('Rouge',211,-11.9,.115) as u:
        u.body(0,119,.97,28,1.01)
        u.bend(.2,2760,463,.41,9,3.7,.12,.64)
        u.material(1,1157,.39,53,True)
        u.grain(5,3100,9300,.26,19,1.8)
        u.bend(3,2730,2380,.086,47,12,.8,.1)
        u.grain(.3,1751,7777,.45,4,.07)
        u.grain(6,563,2050,.28,12,1.1,72)
        u.bend(9,199,97,.47,31,9,1.5)
if __name__=='__main__':write()
