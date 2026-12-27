"""Small simultaneous motion study from an FNA/Steam-free game capture.
Crops four attacks at their actual scale and holds each camera centre fixed
from wind-up until contact. For inspection only, not a game asset.
"""
import argparse,csv,subprocess
from pathlib import Path

def main():
    p=argparse.ArgumentParser()
    p.add_argument('capture',type=Path,help='lossless .mkv, no EFK layer')
    p.add_argument('out',type=Path)
    p.add_argument('strikes',type=int,nargs=4)
    p.add_argument('--anticipation',type=int,default=40)
    p.add_argument('--follow',type=int,default=12)
    p.add_argument('--width',type=int,default=300)
    p.add_argument('--height',type=int,default=198)
    p.add_argument('--sheet',type=Path)
    args=p.parse_args()
    with args.capture.with_suffix('.csv').open() as f: rows=list(csv.DictReader(f))
    w,h=args.width,args.height
    pre,after=args.anticipation,args.follow
    n=pre+after
    assert w%2==h%2==0
    graph=['[0:v]split=4[a0][a1][a2][a3]']
    for i,strike in enumerate(args.strikes):
        assert strike>=pre and strike+after<=len(rows)
        pose=rows[strike-9]
        x=round(min(max(float(pose['actorX'])-w*.54,0),960-w))
        y=round(min(max(float(pose['actorY'])-h*.61,0),540-h))
        graph.append(f'[a{i}]trim=start_frame={strike-pre}:end_frame={strike+after},settb=1/60,setpts=N,crop={w}:{h}:{x}:{y}[c{i}]')
    graph.extend(['[c0][c1][c2][c3]xstack=inputs=4:layout=0_0|w0+2_0|0_h0+2|w0+2_h0+2:fill=0x0D1520,scale=iw*2:ih*2:flags=neighbor,format=yuv420p,split=2[normal][slow]',
                  '[normal]loop=loop=1:size='+str(n)+':start=0,settb=1/60,setpts=N[one]',
                  '[slow]settb=1/60,setpts=4*N,fps=60,tpad=stop_mode=clone:stop=3[quarter]',
                  '[one][quarter]concat=n=2:v=1:a=0[out]'])
    cmd=['ffmpeg','-v','error','-nostdin','-threads','1','-y','-i',args.capture,'-an','-filter_complex_threads','1',
         '-filter_complex',';'.join(graph),'-map','[out]','-r','60','-threads','2','-pix_fmt','yuv420p',
         '-frames:v',str(n*6),'-c:v','libx264','-crf','12','-preset','fast','-movflags','+faststart',args.out]
    subprocess.run(cmd,check=True)
    if args.sheet:
        subprocess.run(['ffmpeg','-y','-v','error','-threads','1','-i',args.out,'-vf',
            f"select='eq(n,{pre-9})'",'-frames:v','1',args.sheet],check=True)

if __name__=='__main__':main()
