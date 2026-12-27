using System;
using Terraria;
using static System.Math;

namespace Aftertides;

internal static partial class Reflection
{
    // Used only on first crossing from a nearly empty refuge. All writing
    // stays in the survey array. No nested WorldGen pass or home-world edits.
    static void RaiseMainland(byte[] land,int seed){
        Array.Clear(land);
        Main.worldSurface=H*.26;Main.rockLayer=H*.37;
        var rng=new Random(seed^0x7dee22);
        var lattice=new double[256*256];
        for(int i=0;i<lattice.Length;i++)lattice[i]=rng.NextDouble()*2-1;
        static double Smooth(double a)=>a*a*(3-2*a);
        static double Mix(double a,double b,double t)=>a+(b-a)*t;
        double N(double x,double y){
            int a=(int)Floor(x),b=(int)Floor(y);
            double u=Smooth(x-a),v=Smooth(y-b);
            int lo=(b&255)<<8,hi=((b+1)&255)<<8,r=(a+1)&255;
            a&=255;
            return Mix(Mix(lattice[lo+a],lattice[lo+r],u),Mix(lattice[hi+a],lattice[hi+r],u),v);
        }
        int[] belts={Ocean,Rot,Ice,Dunes,Forest,Hallow,Wood,Jungle,Blood,Ocean};
        double[] limits={.085,.18,.307,.443,.561,.666,.734,.846,.932,1};
        int[] roof=new int[W];
        int bottom=H-48;
        for(int x=42;x<W-42;x++){
            double u=(double)x/W;
            int k=0;while(u>limits[k])k++;
            int kind=belts[k];
            double grain=N(x*.017,12)*11+N(x*.055,35)*6+N(x*.11,71)*2;
            double valley=N(x*.005,91)*.024+N(x*.0021,17)*.013;
            double tide=Smooth(Clamp((.09-Min(u,1-u))/.08,0,1));
            int surface=roof[x]=(int)(H*(.202+valley+.041*tide)+grain);
            int ash=(int)(H*(.902+.027*N(x*.009,3))+grain);
            int vault=(int)(H*(.84+.03*N(x*.011,17))+grain*.7);
            int skin=kind is Dunes or Ice or Jungle?130:kind==Wood?12:40;
            int soil=surface+(int)(skin*(.91+.37*N(x*.011,51)))-((int)grain/2);
            double fungus=H*(.546+.05*N(x*.007,78));
            for(int y=surface;y<bottom;y++){
                int index=x*H+y;
                double rough=N(x*.059,y*.069);
                if(y>=ash+rough*8){land[index]=Ember;continue;}
                if(y>vault+rough*10)continue;
                double bank=N(x*.012,y*.014);
                double bend=y+14*bank;
                double cave=N(x*.024+bank*.38,bend*.033);
                double field=.72*cave+.38*bank+.24*rough+.09*N(x*.14,y*.15);
                if(y>surface+6&&field>.36+Max(0,surface+32-y)*.012)continue;
                int m=y<soil+8*rough?kind:Rock;
                if(y<surface+6&&kind==Wood)m=Forest;
                if(Abs(u-.31)<.07&&Pow((u-.31)/.061,2)+Pow((y-fungus)/(.061*H),2)<1+.45*bank+.21*rough)m=Shroom;
                if(m==Rock&&y<surface+skin+140&&bank>.44&&kind is Rot or Hallow or Blood or Ice or Jungle)m=kind;
                land[index]=(byte)m;
            }
        }
        // Irregular cloud islands with a walkable top and wind-scoured toes.
        for(int i=0;i<W/870;i++){
            int mid=(int)(W*(i+.45)/(W/870))+rng.Next(-120,120);
            int span=rng.Next(47,95),height=(int)(H*(.078+rng.NextDouble()*.033));
            for(int dx=-span;dx<=span;dx++){
                int x=mid+dx;
                double edge=1-Pow((double)dx/span,2);
                int lip=height+(int)(5*N(.05*x,61)-edge*7);
                int depth=(int)(edge*(23+9*N(x*.043,12)+5*N(x*.14,117)));
                for(int v=0;v<depth;v++)land[x*H+lip+v]=Cloud;
            }
        }
        // A set of continuous sloping drifts links the natural pockets.
        // Lateral noise is sampled independently for every branch.
        void Hollow(int cx,int cy,int rx,int ry){
            for(int x=Max(43,cx-rx);x<=Min(W-44,cx+rx);x++){
                int h=(int)(ry*Sqrt(Max(0,1-Pow((double)(x-cx)/rx,2))));
                int top=Max(44,cy-h),end=Min(bottom-6,cy+h);
                if(end>=top)Array.Clear(land,x*H+top,end-top+1);
            }
        }
        int entrances=W/460;
        for(int n=0;n<entrances;n++){
            int mouth=(int)(W*(n+.36+rng.NextDouble()*.25)/entrances);
            int end=(int)(H*(n%3==0?.89:.52+.3*rng.NextDouble()));
            double x=mouth;
            for(int y=roof[mouth]-18;y<end;y++){
                double turn=N(y*.028,60+n*4.6);
                x=Clamp(x+turn*1.75+(mouth-x)*.009,62,W-62);
                int size=(int)(7+3*N(.017*y,87+n));
                Hollow((int)x,y,size,size+2);
            }
        }
        for(int n=0;n<H/370;n++){
            double centre=H*(.37+.4*n/(H/370-1));
            double y=centre;
            for(int x=59;x<W-59;x+=2){
                y=Clamp(y+N(x*.014,213+n*2.3)*2.6+(centre-y)*.016,roof[x]+35,H*.847);
                int r=(int)(11+5*N(.043*x,192+n)+2*N(.121*x,27+n));
                Hollow(x,(int)y,r+4,r);
            }
        }
        for(int n=0;n<W*H/45000;n++){
            double x=rng.Next(100,W-100),y=rng.Next((int)(H*.32),(int)(H*.83));
            double angle=rng.NextDouble()*PI*2;
            int length=rng.Next(24,107);
            for(int j=0;j<length;j++){
                angle+=(rng.NextDouble()-.5)*.43;
                x+=3.4*Cos(angle);y+=2.6*Sin(angle);
                if(x<67||x>W-68||y<roof[(int)x]+12||y>H*.87)break;
                int radius=(int)(5+Sin(PI*j/length)*rng.Next(4,12));
                Hollow((int)x,(int)y,radius+3,radius);
            }
        }
        // Multi-storey galleries share doorways with the surrounding rock.
        // Leave ample headroom for an actual landing rather than sealing a
        // rectangular patch of brick inside a cave.
        void Galleries(int type,int x,int y,int halfWidth,int levels){
            int previousDoor=x;
            for(int level=0;level<levels;level++){
                int floor=y+level*38;
                int span=type==Temple?halfWidth-18*(levels-level-1):halfWidth-rng.Next(28);
                int door=x+(level%2==0?-1:1)*(span-20);
                for(int dx=-span-10;dx<=span+10;dx++){
                    int i=(x+dx)*H+floor;
                    int ceiling=27+(int)(5*Abs(Cos(dx*.044)));
                    for(int j=-38;j<=7;j++){
                        bool column=Abs(dx)>span&&j< -10;
                        bool opening=j>=0&&Abs(x+dx-door)<6||j< -ceiling&&Abs(x+dx-previousDoor)<6;
                        bool solid=column||j< -ceiling||j>=0;
                        land[i+j]=solid&&!opening?(byte)type:(byte)0;
                    }
                }
                previousDoor=door;
            }
        }
        Galleries(Fort,W/8,(int)(H*.385),126,4);
        Galleries(Temple,(int)(W*.792),(int)(H*.53),127,4);
        int home=(int)(W*.691);
        int deck=roof[home]-5;
        for(int u=-39;u<=39;u++){
            int index=(home+u)*H+deck;
            int rise=25+(39-Abs(u))/2;
            for(int v=-rise;v<14;v++){
                bool post=Abs(u)%19<2;
                if(v==0||v==-rise||v==1-rise||v>=0&&post||v< -9&&Abs(u)==38)
                    land[index+v]=Wood;
                else if(v<0)land[index+v]=0;
            }
        }
        // A spring next to the wooden ruins in a *newly raised* mainland.
        // Its banks are part of this initial relief, shared by both phases.
        // Ordinary surveys and saved worlds never enter this generator.
        int spring=home+88, level=roof[spring]+1;
        for(int u=-26;u<=26;u++){
            int x=spring+u, index=x*H+level;
            int lip=Abs(u)<21?14-(int)(11*Pow(Abs(u)/21d,2.4)+1.2*Sin(u*.57)):-1;
            for(int v=Min(-9,roof[x]-level-1);v<=Max(lip+5,18);v++){
                if(v<lip)land[index+v]=0;
                else land[index+v]=(byte)(v-lip>1?Rock:Forest);
            }
            if(Abs(u)>=21)continue;
            for(int v=0;v<lip;v++){
                var water=Main.tile[x,level+v];
                water.LiquidType=Terraria.ID.LiquidID.Water;
                water.LiquidAmount=255;
            }
        }
        Main.spawnTileX=W/2;Main.spawnTileY=46;
    }
}
