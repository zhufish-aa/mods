"""A pitched glass response, only sounded after an actual successful return.
Four composed gestures answer the four original orchestral movements. A small
metal soundboard couples the vibrating choir. No recorded game samples."""
import wave, os, math
from pathlib import Path
import numpy as np
dest=Path(__file__).resolve().parents[1]/'Aftertides'/'Sounds'
rate=44100
rng=np.random.default_rng(63317)
for file,bpm,phrase in [
    ('GlassTide',151,[(0,76,.7,.13),(.5,81,.95,.18),(1,86,.61,.27)]),
    ('GlassCity',168,[(0,74,.81,.17),(.25,69,.71,.18),(.75,81,.54,.31)]),
    ('GlassEdge',116,[(0,81,.85,.15),(.333,77,.64,.14),(.66,74,.58,.24)]),
    ('GlassCrown',166,[(0,69,.84,.17),(.5,74,.81,.18),(.75,76,.5,.19),(1,78,.87,.34)])
]:
  a=np.zeros(round(1.35*rate),float)
  for beat,n,gain,tau in phrase:
    i=round(rate*beat*60/bpm)
    freq=440*2**((n-69)/12)
    t=np.arange(len(a)-i)/rate
    # A rubbed rim, struck shoulder and the much faster high partial.
    for j,(k,v,l) in enumerate([(1,.73,1),(1.0049,.24,.92),(2.009,.27,.53),(3.137,.105,.32),(4.18,.062,.21),(5.7,.027,.18)]):
        phi=rng.uniform(-.34,.34)
        exc=1-np.exp(-t/(.0021 if j>1 else .0068))
        env=np.exp(-t/(tau*l))*exc
        f=freq*k
        phase=math.tau*f*t+.03*np.sin(math.tau*5.8*t+phi)+.21*(1-np.exp(-t/.025))
        a[i:]+=gain*v*env*np.sin(phase+phi)
    a[i:]+=rng.normal(0,.019,len(t))*np.exp(-t/.006)
  impulse=np.zeros(round(rate*.26),float)
  for dt,v in [(.0001,1),(.024,.069),(.039,.053),(.054,-.041),(.077,.04),(.122,.034),(.137,-.019),(.157,.022),(.202,.015)]:
    impulse[round(rate*dt)]=v
  full=np.fft.irfft(np.fft.rfft(a,131072)*np.fft.rfft(impulse,131072),131072)[:len(a)]
  full[-800:]*=np.linspace(1,0,800)**2
  full*=.56/np.max(np.abs(full))
  with wave.open(str(dest/(file+'.wav')),'wb') as out:
    out.setparams((1,2,rate,len(full),'NONE','not compressed'))
    out.writeframes(np.round(full*32767).astype('<i2').tobytes())
  print(file,len(full),round(10*np.log10(np.mean(full**2)),2))
