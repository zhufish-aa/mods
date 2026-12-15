"""Render a base-time, in-order visual readback. No frame skip.
Decoding to boards is NOT the same as sitting in the native client.
"""
import re,sys,os,subprocess as sp,math,json
from pathlib import Path
from PIL import Image,ImageDraw,ImageFont
d=Path(__file__).resolve().parents[1]/'Build'
ff=Path(r'E:\ffmpeg-master-latest-win64-gpl-shared\bin')
def play(tag,sz=80,n=15,m=12,start=0,stop=None,step=1,realtime=True,loc=''):
    source=list(d.glob(tag+'*.mp4'))
    assert len(source)==1,source
    source=source[0]
    s=json.loads(sp.check_output([ff/'ffprobe.exe','-v','error','-select_streams','v:0','-show_entries','stream=width,height,nb_frames,duration,avg_frame_rate','-of','json',source]))['streams'][0]
    assert s['avg_frame_rate']=='60/1',s
    total=int(s['nb_frames'])
    stop=min(total,stop or total); assert start<stop and step>0
    w=sz; h=sz*9//16
    path=d/'Review15'/tag
    path.mkdir(exist_ok=True,parents=True)
    cmd=[ff/'ffmpeg.exe','-v','error','-nostdin','-threads','3']
    if realtime:cmd+=['-readrate','1']
    if start:cmd+=['-ss',str(start/60)]
    cmd+=['-i',source,'-an','-frames:v',str(stop-start),'-vf',f'scale={w}:{h}:flags=lanczos,format=rgb24','-f','rawvideo','pipe:1']
    proc=sp.Popen(cmd,stdout=sp.PIPE,bufsize=w*h*12)
    page=-1;item=0;seen=0
    for j in range(start,stop):
        p=proc.stdout.read(w*h*3)
        if len(p)!=w*h*3:raise RuntimeError((len(p),j))
        seen+=1
        if (j-start)%step: continue
        if item%(n*m)==0:
            page+=1
            sheet=Image.new('RGB',(n*w,m*(h+13)),(4,9,20))
            draw=ImageDraw.Draw(sheet)
        i=item%(n*m)
        x,y=(i%n)*w,(i//n)*(h+13)
        sheet.paste(Image.frombytes('RGB',(w,h),p),(x,y))
        if j%60==0: draw.rectangle((x,y+h,x+w-1,y+h+12),(130,25,3))
        draw.text((x+2,y+h),str(j)+' / '+str(j//60)+'s',fill='#d7faff' if j%6 else '#ffe397')
        item+=1
        if item%(n*m)==0 or j+step>=stop:
            sheet=sheet.crop((0,0,n*w,y+h+13))
            sheet.save(path/f'{loc}{page:03}.jpg',quality=92,subsampling=0)
    assert proc.wait()==0 and seen==stop-start
    print(tag,'pages:',page+1,'checked:',seen,s,flush=True)
if __name__=='__main__':
    if len(sys.argv)>2 and sys.argv[2]=='still':
        frame=int(sys.argv[3])
        play(sys.argv[1],1280,1,1,frame,frame+1,1,False,'still'+str(frame)+'-')
    elif len(sys.argv)>2 and sys.argv[2]=='strip':
        play(sys.argv[1],*map(int,sys.argv[3:9]),False,'focus-')
    else:
        for a in sys.argv[1:]:play(a)
