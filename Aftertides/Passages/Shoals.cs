using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
namespace Aftertides;

public sealed partial class Crossing
{
    // A shell answers the player's weight. No follow marker and no invisible rider.
    static readonly int[] Shoals={ -2, 2, 0 };
    static readonly int[] Breaks={108,132,94,96,119,84};
    static int BreakSpan=>Limit(Breaks[System.Math.Clamp(Step/2*(Step/2+1)/2+Stock,0,5)]);
    static int SwellSide=>(Step/2==1?-1:1)*(Stock%2==1?-1:1)*Direction;
    static Vector2 BreakCenter(Vector2 rim,float u)
        =>rim+new Vector2((.92f-u)*218*SwellSide,19);
    static void FreePool(Wake w)
    {
        // Someone who weighed the plate must actually leave the ground. Crew mates
        // can alternate surf over the same plate, but a flying player cannot camp it.
        if(w.Fraction<.62f){
            if(AtPoint(w.Spot,40) is Player resting&&resting.Center.Y>=w.Spot.Y-15){
                CheckIn(resting);Marker=resting.whoAmI+2;
            }else if(w.Fraction>.42f)Marker=1;
            return;
        }
        if(w.Fraction<.86f)return;
        if(Marker>=2&&Marker-2<Main.maxPlayers&&crew[Marker-2]){
            var rider=Main.player[Marker-2];
            var lift=w.Spot-rider.Center;
            if(AtSea(rider)&&Abs(lift.X)<w.Radius&&lift.Y>=24&&lift.Y<252){
                CheckIn(rider);
                if(++Stock>Step/2){Next(rider,30);return;}
                Marker=1;Elapsed=-14;return;
            }
        }
        if(Elapsed>=w.Ticks){
            // Preserve cleared waves. Losing once should teach the curl, not reset a trip.
            Fumble(25,true);Marker=1;
        }
    }

    static void DrawTidalPools(SpriteBatch b,Vector2 camera,Wake shot)
    {
        var ink=Ink.Art("Passages/Shoals");
        void Print(Vector2 at,int row,int cel,float sz,float alpha=1,bool flip=false,float tilt=0){
            Vector2 origin=new(64,row switch {0=>73,1=>69,2=>68,3=>73,_=>40});
            b.Draw(ink,new Vector2(Round(at.X),Round(at.Y)),new Rectangle(128*System.Math.Clamp(cel,0,7),row*80,128,80),
                Color.White*alpha,tilt,origin,sz,flip?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
        }
        int active=Step/2;
        float wind=shot.Fraction;
        bool crest=shot.Kind==TaskKind.Dock;
        for(int j=0;j<3;j++){
            bool here=j==active;
            Vector2 rock=At(Shoals[j])-camera+new Vector2(0,21);
            float theta=Sway+j*2.42f,rr=Sin(theta);
            float shown=j>active?.72f:1;
            var pad=rock-new Vector2(0,4);
            Print(rock,0,j*2,.98f,shown,Shoals[j]>0);
            if(here)Ink.Haze(b,pad-new Vector2(0,12),crest?Lagoon:Wick,.28f+.08f*rr,76);
            int valve=here?(crest?7:(int)(7*wind)):j<active?6:0;
            Print(pad,1,valve,.76f,shown);
            if(here&&!crest){
                for(int n=0;n<9;n++){
                    float cycle=(Age*.017f+n*.31547f)%1f;
                    var spot=pad-new Vector2(Sin(theta*.91f+n*2.19f+cycle*4)*19,31+cycle*43);
                    Print(spot,4,n%3,.48f+.21f*(1-cycle),Sin(cycle*PI));
                }
                Print(pad-new Vector2(0,34+4*rr),4,6,.93f);
            }
            bool rising=crest&&here;
            if(!rising&&j>=active)continue;
            float leap=rising?Sin(PI*System.Math.Clamp((wind-.68f)*2.62f,0,1)):0;
            float drop=here&&Elapsed<0&&Stock>0?Sin(PI*.5f*System.Math.Clamp(-Elapsed/14f,0,1)):0;
            if(Elapsed<0&&j==active-1)drop=Sin(PI*.5f*System.Math.Clamp(-Elapsed/30f,0,1));
            float dx=rising?SwellSide*28:34*Sin(theta*.56f);
            var crab=pad+new Vector2(dx,-8-44*(leap+drop)-Abs(rr)*3);
            Print(crab,2,(Age/6+j*3)%8,1f,shown,dx<0,.14f*(leap-drop));
            if(j<active&&rr>.65f)Print(crab-new Vector2(-14,25+rr*6),4,5,.81f,rr);
        }
        if(!crest)return;
        float taper=System.Math.Clamp(wind*6,0,1);
        var at=shot.Guide-camera;
        var surfColor=Color.Lerp(Lagoon,Foam,wind);
        float kick=System.Math.Clamp((wind-.59f)*8,0,1);
        float tilt=(-.04f+.055f*Sin(4*Sway))*SwellSide;
        float scale=.71f+.24f*kick;
        Ink.Haze(b,at-new Vector2(0,10),surfColor,.245f*taper,97f);
        int cell=(int)System.Math.Clamp((wind+.03f)*8.55f,0,7);
        Print(at,3,cell,scale,.99f*taper,SwellSide<0,tilt);
        if(wind>=.66f&&wind<=.87f){
            float flare=Sin((wind-.66f)*PI/.21f);
            var top=shot.Spot-camera-new Vector2(21*SwellSide,37+flare*12);
            Ink.Haze(b,top,Wick,.28f*flare,47);
            Print(top,4,7,.64f+flare*.75f,flare);
        }
        if(Glass.Quiet)return;
        // Separate ballistic foam lip from low-lying, short-lived spindrift.
        for(int n=0;n<33;n++){
            float v=(Age*.033f+n*.618034f)%1,rs=Cos(n*11.35f);
            float xx=(-18+42*v+rs*17)*SwellSide;
            float yy=n%3==0?-6-Abs(rs)*9*Sin(v*PI):-12-(.27f+.73f*wind)*(15+Abs(rs)*18+v*(65+rs*14)-v*v*107);
            Print(at+new Vector2(xx,yy),4,n%5==1?n%2:3,.19f+.27f*Abs(rs),.90f*taper*Sin(v*PI),false,(-.86f+1.81f*v)*SwellSide);
        }
    }
}
