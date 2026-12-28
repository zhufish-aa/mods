"""One-shot Foley. A descending whale call, dry charge and a high-current snap."""
from pathlib import Path
import sys
import numpy as np
tools=Path(__file__).resolve().parents[1]
sys.path.insert(0,str(tools/'Crest'))
import sounds
sounds.OUT=tools.parent/'Aftertides/Sounds/Harbour'
with sounds.Take('Sounder',1730,-14,.18) as v:
    t=v.t
    freq=82+76*np.exp(-((t-.34)/.29)**2)+3*np.sin(24*t)
    phase=2*np.pi*np.cumsum(freq)/sounds.HZ
    voice=np.sin(phase)+.54*np.sin(phase*2.015+.19)+.26*np.sin(phase*3.02+.4)
    v.strike(0,voice,1,480,152)
    v.strike(191,voice,.27,540,252)
    v.grain(0,80,463,.33,380,130,6)
    v.grain(17,430,2303,.074,420,162,21)
    v.bend(328,861,299,.26,260,272,34)
with sounds.Take('Induction',623,-18,.09) as v:
    v.grain(0,168,1100,.41,135,237,37)
    v.bend(0,1740,379,.35,111,298,107)
    v.rasp(9,83,1248,.45,84,428,jitter=41)
    for k in range(9):
        v.grain(16+k*48,1330,7500,.12+.036*k,11,1.4)
with sounds.Take('ArcCrack',644,-13,.14) as v:
    v.body(3,118,1,41,2.35)
    v.bend(6,431,62,.96,106,26,1,1.9)
    v.grain(0,1040,11730,1.06,15,.19,66)
    v.grain(14,87,884,.51,130,14,19)
    v.grain(66,1267,6822,.31,61,6,166)
    for i in range(5):v.rasp(31*i+1,4307-i*409,186,.26,13,2)
