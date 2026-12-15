using System;
using System.Runtime.CompilerServices;
using static System.MathF;

namespace Aftertides;

// A private, screen-aligned coverage field. Not a render target. No allocation per
// cue, artist, projectile or sample; at most one clear per view and update.
// Coordinates in pre-zoom canvas pixels are shared by boss Rig, projectiles and FX.
internal sealed class ScreenFrieze
{
    const float Unit = 1f / 8f;
    const int Rim = 40; // cover the additional world visible below 100% zoom
    float[] field=Array.Empty<float>();
    int stride,rows;
    int xmin,xmax,ymin,ymax;
    internal bool Blank=>xmin>xmax;
    internal void Clear(int width,int height){
        stride=Math.Max(2, (width+7)/8 + 2*Rim+2);
        rows=Math.Max(2, (height+7)/8 + 2*Rim+2);
        int need=checked(stride*rows);
        if(need>field.Length)field=new float[need];
        else Array.Clear(field,0,need);
        xmin=stride;ymin=rows;xmax=ymax=-1;
    }
    // Segment support, not a circular hole around every enemy. On long diagonals,
    // traverse short bands of cells, not the area of the bounding screen rectangle.
    internal void Stroke(float x0,float y0,float x1,float y1,float radius,float strength){
        if(!float.IsFinite(x0)||!float.IsFinite(x1)||!float.IsFinite(y0)||!float.IsFinite(y1)
            ||!float.IsFinite(radius)||!(radius>0)||!(strength>0)||rows<2)return;
        float ax=x0*Unit+Rim,ay=y0*Unit+Rim,bx=x1*Unit+Rim,by=y1*Unit+Rim;
        float dx=bx-ax,dy=by-ay;
        float r=Math.Clamp(radius*Unit,1.25f,20f);
        if(Min(ax,bx)-r>stride-1||Max(ax,bx)+r<0||Min(ay,by)-r>rows-1||Max(ay,by)+r<0)return;
        float reach=Max(Abs(dx),Abs(dy));
        if(!float.IsFinite(reach)||reach>4096)return;
        int n=Math.Max(1,(int)Ceiling(reach/9f));
        float ir2=1f/(r*r),len=dx*dx+dy*dy,inv=len>.00001f?1f/len:0,weight=Min(1f,strength);
        float sx=dx/n,sy=dy/n,wx=ax,wy=ay;
        for(int i=0;i<n;i++){
            float zx=wx+sx,zy=wy+sy;
            int loX=Math.Max(0,(int)Ceiling(Min(wx,zx)-r));
            int hiX=Math.Min(stride-1,(int)Floor(Max(wx,zx)+r));
            int loY=Math.Max(0,(int)Ceiling(Min(wy,zy)-r));
            int hiY=Math.Min(rows-1,(int)Floor(Max(wy,zy)+r));
            wx=zx;wy=zy;
            if(loX>hiX||loY>hiY)continue;
            xmin=Math.Min(xmin,loX);xmax=Math.Max(xmax,hiX);
            ymin=Math.Min(ymin,loY);ymax=Math.Max(ymax,hiY);
            for(int y=loY;y<=hiY;y++){
                float f=y-ay;
                int at=y*stride;
                for(int x=loX;x<=hiX;x++){
                    float e=x-ax, k=Math.Clamp((e*dx+f*dy)*inv,0,1);
                    float u=e-k*dx,v=f-k*dy,q=(u*u+v*v)*ir2;
                    if(q>=1)continue;
                    // A solid small core with a differentiable shoulder. Max instead
                    // of addition prevents a flurry from washing out a full sheet.
                    float p=Max(0,(q-.12f)*(1f/.88f));
                    int ix=at+x;
                    field[ix]=Max(field[ix],weight*(1-p*p*(3-2*p)));
                }
            }
        }
    }
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    internal float Read(float x,float y){
        float u=x*Unit+Rim,v=y*Unit+Rim;
        int col=(int)u,row=(int)v;
        if(!(u>=0&&v>=0)||col<xmin-1||col>xmax||row<ymin-1||row>ymax||
            (uint)col>=(uint)(stride-1)||(uint)row>=(uint)(rows-1))return 0;
        int k=row*stride+col,p=k+stride;
        float a=u-col,b=v-row;
        float lo=field[k]+a*(field[k+1]-field[k]);
        float hi=field[p]+a*(field[p+1]-field[p]);
        return lo+b*(hi-lo);
    }
}
