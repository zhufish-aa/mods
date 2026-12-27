"""Mix the exact sound events logged by the game into a fixed camera take."""
import array
import json
from pathlib import Path
import sys
import wave

rate=44100
folder=Path(__file__).resolve().parents[2]/'Aftertides/Sounds/Impact'

def mix(track,out):
    fx=json.loads(track.read_text())
    first=fx.get('leadIn',0)
    length=len(fx['frames'])-first
    # Crest keeps odd final ticks at 60 Hz. The older clips use 30 Hz.
    crest=any(event[1]=='play' and event[2].startswith('Crest/')
              for frame in fx['frames'] for event in frame)
    count=length if crest else 2*((length+1)//2)
    result=[0.]*((rate//60)*count)
    for frame,events in enumerate(fx['frames']):
        offset=(frame-first)*(rate//60)
        for _,kind,*args in events:
            if kind!='sound':continue
            name,gain=args
            if not name.isalpha():raise ValueError(name)
            source = folder.parent/'Crest'/name[5:] if name.startswith('Crest') else folder/name
            with wave.open(str(source.with_suffix('.wav')),'rb') as src:
                assert (src.getnchannels(),src.getsampwidth(),src.getframerate())==(1,2,rate)
                pcm=array.array('h',src.readframes(src.getnframes()))
                if sys.byteorder!='little':pcm.byteswap()
            for i in range(max(0,-offset),min(len(pcm),len(result)-offset)):
                result[offset+i]+=pcm[i]*gain
    peak=max(abs(x) for x in result)
    if peak<1:raise ValueError('No audible events')
    scale=min(1,29800/peak)
    data=array.array('h',(round(x*scale*min(1,(len(result)-i-1)/440)) for i,x in enumerate(result)))
    if sys.byteorder!='little':data.byteswap()
    with wave.open(str(out),'wb') as dest:
        dest.setparams((1,2,rate,0,'NONE','not compressed'))
        dest.writeframes(data.tobytes())

if __name__=='__main__':mix(Path(sys.argv[1]),Path(sys.argv[2]))
