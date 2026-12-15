"""Original short clearance cues: strike a virtual shell and excite its resonators.
No game/ripped samples. Length is kept short to leave the orchestra and player in front.
Each row is a designed interaction of material, contact, resonances and reflections."""
import wave,math
from pathlib import Path
import numpy as np
dest=Path(__file__).resolve().parents[1]/'Aftertides'/'Sounds'
sr=44100
def emit(n,plan,room):
    rng=np.random.default_rng(47007+n*3959)
    # plan=(second, material, f_hz, 60% decay sec, gesture pitch slope semitones, strength, attack_ms)
    out=np.zeros(int(.940*sr))
    for offset,key,hz,tail,slide,g,att in plan:
        j=round(sr*offset); t=np.arange(len(out)-j)/sr
        ratios={
          'bell':[1,1.003,2.13,2.73,4.54,6.99],
          'wood':[1,1.79,2.38,3.07,4.28,5.57],
          'reed':[1,2.003,2.99,4.02,5.003,6.99],
          'wire':[1,.996,1.997,3.007,4.013,5.051],
          'felt':[1,1.654,2.17,3.02,4.88,5.91],
          'pipe':[1,3.006,4.023,5.006,6.9,7.08],
          'bowl':[1,1.007,1.46,2.64,3.56,5.004],
          'brine':[1,1.27,1.36,1.88,2.19,3.61],
          'foil':[1,1.303,1.669,2.31,3.172,4.101],
          'horn':[1,1.991,3.01,4.01,5.002,6.01],
        }[key]
        leak={'wood':.25,'felt':.07,'wire':.09,'reed':.19,'foil':.41,'brine':.61,'bell':.035,'pipe':.24,'bowl':.032,'horn':.11}[key]
        a=att*.001
        env=(1-np.exp(-t/a))**1.35
        drag=np.exp(-2.2*t/tail)
        seed=rng.normal(size=len(t))
        k0=int(np.clip(sr/(hz*3),5,81))
        h=np.hanning(k0)
        impulse=np.convolve(seed,h/np.sqrt(sum(h*h)),'same')
        bow=impulse-.61*np.roll(impulse,int(.47*k0))
        jet=np.sin(np.pi*1.6*np.minimum(.625,t/tail))
        y=bow*leak*drag*(1+jet)*env
        def modal(hz):
            return np.cumsum(hz)*math.tau/sr
        bend=hz*np.exp2((slide*np.exp(-t/max(tail*.27,.015))+.14*np.sin(t*48)*jet)/12)
        for i,r in enumerate(ratios):
            if hz*r>13000: continue
            pressure=(1,.45,.29,.214,.118,.086)[i]
            dt=tail/(1+.28*i)
            y+=pressure*env*np.exp(-t/dt)*np.sin(modal(bend*r)+rng.uniform(-.48,.48)+leak*.05*bow)
        if key in ('wood','foil','bell','bowl','wire'):
            y+=.23*seed*np.exp(-t/.0034)*(1-np.exp(-t/.0004))
        out[j:]+=g*y
    # Damp the first room return, then roll off the tail. Tone contacts, never a full-screen blast.
    dry=out.copy()
    for seconds,g in ((.021,.108),(.034,.079),(.073,-.065),(.105,.049),(.143,.034),(.234,-.022)):
        size=round(sr*seconds*room)
        dark=np.convolve(dry,np.array([1.,4,7,4,1])/17,'same')
        out[size:]+=g*dark[:-size]
    out-=float(out.mean())
    out[-4300:]*=np.linspace(1,0,4300)**3
    out[:48]*=np.linspace(0,1,48)
    out=.615*np.tanh(1.57*out/max(.01,np.max(abs(out))))
    head=round(.005*sr)
    assert np.isfinite(out).all() and np.max(abs(out))<=.62 and abs(out[0])+abs(out[-1])<1e-5
    assert np.max(abs(out[:head*4]))>.024
    with wave.open(str(dest/('Breathe%02d.wav'%n)),'wb') as fp:
        fp.setparams((1,2,sr,len(out),'NONE','not compressed'))
        fp.writeframes(np.round(out*32767).astype('<i2').tobytes())
    print(n,round(20*np.log10(np.sqrt(np.mean(out*out))),1),round(np.argmax(abs(out))/sr,4))
emit(1,[(0,'wood',349,.061,2.1,.85,.8),(.012,'bell',698,.187,.4,.61,.8),(.073,'wood',508,.044,-1.5,.38,.67)],.76)
emit(2,[(0,'reed',659,.128,-1.3,.57,7),(.036,'bowl',987.77,.181,1,.77,1.4),(.091,'reed',1318.5,.119,.42,.32,7)],1.2)
emit(3,[(0,'brine',516,.105,-7,.53,14),(.038,'wire',146.83,.141,9,.65,1.1),(.049,'wire',440,.089,5,.47,2.5)],.8)
emit(4,[(0,'bowl',1567.8,.078,1,.32,.55),(.026,'bowl',1301,.081,-.6,.52,.33),(.055,'bowl',783.99,.213,.25,1,2.9)],1.1)
emit(5,[(0,'brine',111,.158,-4,.75,8),(.049,'foil',222,.088,12,.34,.83),(.077,'felt',74,.134,7,.87,2.4),(.088,'foil',1831,.071,-1.3,.2,1)],.65)
emit(6,[(0,'bowl',1244,.103,4,.6,1.4),(.014,'foil',2006,.067,-3,.25,1),(.033,'bowl',831,.157,.2,.49,1.3),(.066,'foil',1411,.046,.54,.19,1)],1.3)
emit(7,[(0,'foil',394,.041,10,.73,.8),(.016,'wood',173,.054,11,.75,2),(.087,'foil',320,.053,6,.61,.7),(.093,'bowl',392,.14,-2,.46,3)],.6)
emit(8,[(0,'wood',198,.054,4,.92,1.2),(.021,'wood',539,.064,-2,.5,1),(.055,'pipe',392,.154,-1.8,.37,14)],1.1)
emit(9,[(0,'horn',311,.070,4,.8,2.8),(.019,'horn',466,.061,7,.6,5),(.066,'brine',296,.115,13,.59,8)],1)
emit(10,[(0,'pipe',147,.186,-3,.91,21),(.018,'horn',220,.120,-.37,.45,7),(.064,'brine',107,.25,-10,.54,17)],1.6)
emit(11,[(0,'bowl',988,.127,-5,.79,3.6),(.072,'bowl',494,.163,-5,.55,8),(.093,'brine',331,.13,11,.12,11)],1.8)
emit(12,[(0,'foil',961,.033,4,.48,.4),(.036,'foil',718,.042,2,.38,.5),(.061,'brine',133,.196,12,.77,8),(.082,'felt',147,.16,3,.72,9)],1)
emit(13,[(0,'wire',293.66,.154,-12,.61,3),(.016,'brine',506,.063,-13,.41,13),(.095,'wood',877,.044,2,.48,.77)],.65)
emit(14,[(0,'reed',283,.105,2,.42,5),(.004,'pipe',233,.205,-1.22,.81,18),(.016,'pipe',349,.171,-.7,.53,11),(.05,'brine',233,.131,-1,.19,13)],1.33)
emit(15,[(0,'brine',582,.112,7,.35,17),(.016,'wire',659,.105,3,.32,2),(.045,'bowl',1318,.071,1,.66,2),(.082,'bowl',1108,.071,1,.44,2)],.7)
emit(16,[(0,'bowl',880,.185,-9,.69,2),(.052,'bowl',1318,.144,-6,.32,5),(.111,'brine',587,.138,-9,.33,12)],1.27)
emit(17,[(0,'wire',344,.157,-5,.76,2),(.018,'foil',1035,.087,-7,.29,2),(.071,'wire',695,.135,.51,.65,5)],1.4)
emit(18,[(0,'wood',85,.117,12,.81,1.2),(.016,'felt',110,.145,9,.56,3),(.07,'pipe',329.63,.137,-7,.53,13),(.095,'brine',165,.194,-5,.32,19)],1.8)
emit(19,[(0,'pipe',698,.143,6,.62,8),(.038,'reed',466,.168,-6,.52,6),(.101,'wire',233,.121,-1,.48,4)],1.1)
emit(20,[(0,'bowl',293.66,.193,-1.77,.69,7),(.029,'bell',1174.66,.129,.23,.48,1),(.046,'horn',146.83,.179,1,.5,7.7)],1.12)
