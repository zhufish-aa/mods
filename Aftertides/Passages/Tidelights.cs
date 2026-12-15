using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;
namespace Aftertides;

// Lanterns are world-space props, not overlays. The bright line is the measured touch radius.
// Each prop keeps its own physical cue: a clock hand, a falling note or a travelling white crest.
public sealed partial class Crossing
{
    static readonly Color Foam=new(202,255,244),Lagoon=new(63,235,202),Wick=new(255,204,103),Inkpot=new(15,26,54),Coral=new(255,91,84),Nacre=new(161,178,255);
    static Vector2 CompassPoint(float theta)=>new(Cos(theta),Sin(theta));
    static void StrokeArc(SpriteBatch b,Vector2 center,float radius,float start,float end,float weight,Color col,float height=1f)
    {
        if(radius<=0 || weight<.02f || Abs(end-start)<.001f)return;
        var scale=new Vector2(radius,height*radius);
        int n=Math.Clamp((int)(Abs(end-start)*radius*.19f),4,64);
        var a=center+CompassPoint(start)*scale;
        for(int j=1;j<=n;j++){
            var u=center+CompassPoint(MathHelper.Lerp(start,end,j/(float)n))*scale;
            Ink.Line(b,a,u,weight,col);a=u;
        }
    }
    internal static void Sign(SpriteBatch b,int i,Vector2 pos,float scale,float angle=0,float alpha=1)
    {
        var box=new Rectangle((i%5)*56,(i/5)*56,56,56);
        b.Draw(Ink.Art("Passages/Signs"),pos,box,Color.White*alpha,angle,new Vector2(28),scale,SpriteEffects.None,0);
    }
    public override void PostDrawTiles()
    {
        if(Main.dedServ||Main.gameMenu)return;
        if(!Near(Main.LocalPlayer.Center)&&!VisibleGarden(Main.screenPosition,out _)&&
           !VisibleKeepsake(9,Main.screenPosition,out _)&&!VisibleKeepsake(19,Main.screenPosition,out _))return;
        var b=Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Main.GameViewMatrix.TransformationMatrix);
        DrawWaters(b,Main.screenPosition);
        b.End();
    }
    static void Rainfall(SpriteBatch b,Vector2 pivot,int n,Color c,float width,float height,float time,float alpha=1)
    {
        if(Glass.Quiet)n=Math.Max(2,n/3);
        for(int j=0;j<n;j++){
            float t=(time*.24f+.61317f*j)%1f;
            var p=pivot+new Vector2(width*Sin(j*1.932f+t*1.3f),-height*t);
            float a=Sin(PI*t)*alpha;
            Ink.Line(b,p,p+new Vector2(.5f,3+(j%3)*1.6f),1+j%2,Ink.Add(c,a));
            if(j%4==0)Ink.Cross(b,p,c,6,a*.73f,.1f);
        }
    }
    static void Porthole(SpriteBatch b,Vector2 p,Color c,float radius,float amount,float opacity,float angle)
    {
        amount=Math.Clamp(amount,0f,1f);
        Ink.Haze(b,p,c,.28f*opacity,radius*1.6f);
        Glass.Wave(b,p,c,.35f*opacity,radius*1.17f,.90f);
        for(int j=0;j<4;j++){
            float a=angle+j*PI*.5f;
            StrokeArc(b,p,radius,a+.05f,a+1.49f,3.8f,Inkpot*(.64f*opacity));
            StrokeArc(b,p,radius,a+.14f,a+1.43f,1.9f,c*(.87f*opacity));
            Ink.Line(b,p+CompassPoint(a)*(radius-4),p+CompassPoint(a)*(radius+4),1.8f,Foam*opacity);
        }
        if(amount>.001f){
            float t=Tau*amount-PI*.5f;
            StrokeArc(b,p,radius+5,-PI*.5f,t,3.7f,Inkpot*(.86f*opacity));
            StrokeArc(b,p,radius+5,-PI*.5f,t,2.3f,Wick*opacity);
            Ink.Cross(b,p+CompassPoint(t)*(radius+5),Foam,13,opacity,0);
        }
    }
    static void Whitecap(SpriteBatch b,Vector2 top,bool hot,float a)
    {
        var c=hot?new Color(255,144,70):Lagoon;
        top.Y+=14;
        for(int j=0;j<6;j++){
            float h=6+5*Cos(Sway*2+j*1.28f);
            float span=26+j*4;
            Vector2 p=top-new Vector2(j*7*Direction,h+5*Sin(j*.5f));
            Ink.Line(b,p-new Vector2(0,6),p+new Vector2(0,17),5,Color.Lerp(Inkpot,c,.5f)*(.54f*a));
            Glass.Swash(b,p,c,.85f*a,span,PI*.92f*Direction,.54f);
            Ink.Cross(b,p-new Vector2(j*Direction,3*h),Foam,7,.78f*a,Sway);
        }
        Ink.Haze(b,top,c,.47f*a,64);
        Rainfall(b,top,19,Foam,21,52,Sway*3,a);
    }
    static void Thread(SpriteBatch b,Vector2 p,Vector2 q,Color c,float a,float speed=1,float bow=0)
    {
        if(Vector2.DistanceSquared(p,q)<16)return;
        int n=Math.Clamp((int)((q-p).Length()/25),3,29);
        for(int j=0;j<n;j++){
            float t=(j+(Sway*speed%1f))/n;
            Vector2 at=Vector2.Lerp(p,q,t)-new Vector2(0,bow*Sin(PI*t));
            var d=(q-p)-new Vector2(0,bow*PI*Cos(PI*t));
            float f=Sin(t*PI);
            Ink.Line(b,at,at+d*.35f/n,1.8f,Ink.Add(c,a*f));
            if((j&3)==0)Ink.Cross(b,at,c,5,.58f*f*a,.18f);
        }
    }
    // The next note is a reserved outline, not a second target. Show direction
    // and distance even without colour — a mint split diamond and a downbeat.
    static void Forecast(SpriteBatch b, Vector2 p,Vector2 next,float t,float a,bool music)
    {
        float w=a*Math.Clamp((t-.15f)*2.3f,0f,.73f);
        if(w<=0f)return;
        int dir=next.X<p.X?-1:1;
        Vector2 sign=next-new Vector2(0,50+8*Cos(PI*t));
        for(int j=0;j<4;j++){
            Vector2 q=sign+CompassPoint(PI*.5f*j)*14;
            Vector2 z=sign+CompassPoint(PI*.5f*(j+1))*14;
            Ink.Line(b,q,z,3.5f,Inkpot*w);Ink.Line(b,q,z,1.55f,Foam*w);
        }
        for(int j=-1;j<=1;j+=2){
            var q=sign+new Vector2(0,j*5);
            Ink.Line(b,q,sign+new Vector2(dir*6,0),2.5f,Wick*w);
        }
        Thread(b,p-new Vector2(0,29),sign,Lagoon,.78f*w,1f,34);
        Ink.Line(b,sign+new Vector2(0,20),next+new Vector2(0,9),1.45f,Lagoon*(.57f*w));
        if(music)Sign(b,13,next-new Vector2(0,5),.52f,0,.8f*w);
        else Glass.Wave(b,next,Nacre,.76f*w,33,.23f);
    }
    internal static void DrawWaters(SpriteBatch b,Vector2 camera)
    {
        if(VisibleGarden(camera,out var shore))DrawOrchard(b,camera,shore,Grove,4-Grove,false);
        if(VisibleKeepsake(9,camera,out var port))WhaleWatch(b,port-camera,1,false);
        if(VisibleKeepsake(19,camera,out var light))Keepsake(b,light-camera,Letter,false);
        if(!Running||Step>=Goal)return;
        var q=Sample();
        if(Route==0){DrawTidalPools(b,camera,q);return;}
        if(Route==9){Airfield(b,camera,q);return;}
        if(Route==19){Exposures(b,camera,q);return;}
        if(Route==7){DrawOrchard(b,camera,Center,Stock,Other,true);return;}
        Vector2 p=q.Spot-camera,g=q.Guide-camera,home=Center-camera;
        var body=Atlas.Data[Route].Crest;
        var pearl=Atlas.Data[Route].Pearl;
        int id=Route;
        bool forbidden=q.Kind is TaskKind.Seam or TaskKind.Light or TaskKind.Compass;
        bool leave=forbidden&&q.Danger;
        float a=Elapsed<0?.54f+.43f*(1-Math.Clamp(-Elapsed/32f,0,1)):1f;
        float beat=Sway*1.8f,s=Sin(beat),u=q.Fraction;
        float flash=Glass.Flash;
        Color c=leave?Coral:Color.Lerp(pearl,Lagoon,.42f);
        // Mooring beacons cast an unambiguous horizon even over slopes and platforms.
        for(int j=-2;j<=2;j++){
            Vector2 at=At(j)-camera+new Vector2(0,21);
            Glass.Wave(b,at,body,.42f,32,.20f);
            if(Abs(j)==2){
                Vector2 high=at-new Vector2(0,40);
                Ink.Line(b,at,high,4,Inkpot*.76f);
                Ink.Line(b,at,high,1.5f,pearl*.91f);
                Ink.Haze(b,high,pearl,.27f,22);
                Ink.Cross(b,high,Wick,8,.87f,.18f);
                var pennant=high+new Vector2(-15+2*Sin(Sway+j),7+s);
                Ink.Line(b,high+new Vector2(0,4),pennant,6,Color.Lerp(body,Foam,.40f)*.92f);
            }
        }
        // Marks the next stop while leaving the central sprite and player unobstructed.
        float progress=q.Timed||q.Kind==TaskKind.Gear?u:
            (q.Kind is TaskKind.Ice or TaskKind.Petals)?1-u:
            q.Ticks>0?Value/(float)q.Ticks:0;
        bool badge=true;
        float bob=3.5f*s;
        switch(q.Kind){
            case TaskKind.Bellows:
                Whitecap(b,g,true,a);
                c=Wick;Rainfall(b,p+new Vector2(0,13),23,new Color(255,141,60),37,93,Sway*2.7f,a);
                break;
            case TaskKind.Lantern:
                c=q.Danger?Nacre:Wick;
                if(!q.Danger)Thread(b,g,p,Wick,a);
                else for(int j=-2;j<=2;j++){
                    var mist=At(j)-camera-new Vector2(0,14+Sin(Sway+j)*12);
                    Ink.Haze(b,mist,Nacre,.21f*flash,100);
                    Glass.Swash(b,mist,Nacre,.31f*flash,95,.1f,.18f);
                }
                StrokeArc(b,p,32,-PI*.5f,Tau*u-PI*.5f,2,c*a);
                break;
            case TaskKind.Ring:
                badge=false;
                Thread(b,p,g,pearl,.67f,1.3f,47);
                for(int j=0;j<4;j++)Glass.Swash(b,p,j%2==0?Foam:Lagoon,.72f*a,44+3*s+j*4,Sway+j*1.57f,.8f);
                Ink.Cross(b,p,Wick,18,a,beat);
                break;
            case TaskKind.Light:case TaskKind.Seam:case TaskKind.Compass:
                // The sweep is harmless until it reaches the centre; use a coloured core only then.
                if(q.Kind==TaskKind.Compass){
                    foreach(int side in new int[]{-1,1}){
                        var az=At(1.77f*side,185)-camera;
                        Ink.Line(b,az,p,3,Inkpot*.73f);
                        Glass.Needle(b,az,p,c,a);
                        Glass.Swash(b,az,c,.59f,28,Sway*side);
                    }
                }else{
                    float warning=q.Kind==TaskKind.Seam?.70f:.75f;
                    float approach=Ease(Math.Clamp((u-warning+.28f)/.28f,0,1));
                    var target=p+new Vector2(Direction*(1-approach)*226,0);
                    Sign(b,q.Kind==TaskKind.Seam?3:17,g,.67f,0,.87f);
                    Glass.Stroke(b,g,target,c,.36f*flash,(leave?46:19)*a);
                    Ink.Line(b,g,target,leave?4:1.8f,leave?Coral*.88f:c*.48f);
                    if(!leave)Thread(b,g,target,Wick,a,2);
                }
                if(!leave&&u>.51f)StrokeArc(b,p,61,-PI*.5f,-PI*.5f+Tau*Math.Clamp((u-.51f)/.20f,0,1),2,Coral*.92f);
                if(leave){
                    badge=false;
                    for(int j=-1;j<=1;j+=2){
                        Vector2 span=new(16,16*j);Ink.Line(b,p-span,p+span,7,Inkpot*.78f);Ink.Line(b,p-span,p+span,4,Coral);
                    }
                }
                break;
            case TaskKind.Ice:
                c=Foam;Thread(b,g,p,Nacre,.81f);
                if(Step>0)for(int j=0;j<6;j++){
                    float angle=1.041f*j+Seed;
                    Vector2 v=CompassPoint(angle);
                    var crack=g+v*(24+15*u);
                    Ink.Line(b,g,crack,1.8f,Ink.Add(Nacre,.67f));
                    Ink.Line(b,crack-v*9,crack+CompassPoint(angle+.74f)*9,1.2f,Ink.Add(Coral,u));
                }
                break;
            case TaskKind.Gear:
                int dir=Step%2==0?1:-1;
                float angle0=-PI*.5f,rot=angle0+u*Tau*dir;
                for(int j=0;j<24;j++){
                    Vector2 tick=CompassPoint(angle0+j*Tau/24);
                    Ink.Line(b,p+44*tick,p+tick*(j%3==0?51:48),j%3==0?3:1.7f,pearl*.87f);
                }
                StrokeArc(b,p,46,angle0+.70f*Tau*dir,angle0+.86f*Tau*dir,6.6f,Wick);
                Glass.Needle(b,p+CompassPoint(rot)*48,p+CompassPoint(rot)*19,Foam,.94f);
                c=u>=.70f&&u<=.86f?Wick:Nacre;progress=0;break;
            case TaskKind.Shadow:
                badge=false;c=new Color(131,211,255);
                for(int j=0;j<6;j++)Glass.Wave(b,p,c,.43f*a,17+j*12,.82f);
                Ink.Haze(b,g,Wick,(.19f+u*.29f)*a*flash,85);
                for(int j=0;j<14;j++){
                    Vector2 at=CompassPoint(j*Tau/14+Sway*.23f);
                    Ink.Line(b,g+at*23,g+at*(30+u*(j%2==0?43:28)),2,Wick*.76f);
                }
                Sign(b,8,g,1.08f,Sway*.33f,a);
                for(int j=-1;j<=1;j+=2)Glass.Stroke(b,g+new Vector2(15*j,0),p+new Vector2(63*j,8),c,.51f,11);
                Glass.Wave(b,p,c,.49f*a,124-u*53,.88f);
                break;
            case TaskKind.Reflection:
                Thread(b,g,p,Foam,.86f,1.3f,19);
                Sign(b,id,g,.94f,PI,.60f);
                StrokeArc(b,g,38,Sway,Sway+Tau,1.8f,Coral*.72f);
                Glass.Stroke(b,home+new Vector2(0,26),home-new Vector2(0,185),pearl,.51f,23);break;
            case TaskKind.Wick:
                Ink.Haze(b,p-new Vector2(0,29),Wick,(.41f+progress*.31f)*a*flash,25+19*progress);
                Rainfall(b,p,18,Wick,16,59+24*progress,Sway*1.75f,a);break;
            case TaskKind.Post:Thread(b,g,p,pearl,.71f);break;
            case TaskKind.Echo:
                Thread(b,g,p,Wick,.90f);
                Sign(b,12,g,.82f,PI*u,.68f);Glass.Wave(b,g,Wick,.47f,32);break;
            case TaskKind.Key:
                badge=false;
                for(int j=-2;j<=2;j++){
                    Vector2 key=At(j,8)-camera;
                    bool next=Step<8&&j==Rain[Step+1];
                    Ink.Line(b,key+new Vector2(-32,17),key+new Vector2(32,17),10,Inkpot*.82f);
                    Ink.Line(b,key+new Vector2(-29,16),key+new Vector2(29,16),4,j==Rain[Step]?Wick:next?Lagoon:Nacre*.43f);
                    if(next)Forecast(b,p,key,u,a,true);
                }
                Glass.Stroke(b,p,g,pearl,.31f,17);
                Ink.Haze(b,g,Wick,.64f*a*flash,32);
                Sign(b,13,g,.74f,0,a);
                break;
            case TaskKind.Step:
                if(Step+1<Ballet.Length)Forecast(b,p,At(Ballet[Step+1],31+((Step+1)%2)*49)-camera,u,a,false);
                Sign(b,14,g,.8f,Sway*.56f,a);Thread(b,g,p,u<.74f?Coral:Foam,.84f,1,-24);
                for(int j=0;j<3;j++)Ink.Cross(b,p+new Vector2((j-1)*19,-81),j<=u*3?Wick:body,j<=u*3?15:8,1,0);
                break;
            case TaskKind.Petals:case TaskKind.Scale:
                int limit=q.Kind==TaskKind.Petals?3:2;
                for(int j=0;j<limit;j++){
                    bool lit=(Stock&(1<<j))!=0;
                    var loc=(limit==3?Petal(j):ScalePan(j))-camera;
                    float amount=limit==3?(lit?1:u):(j==0?Value:Other)/100f;
                    Color dye=limit==3?(lit?Wick:pearl):(j==0?Wick:Nacre);
                    Porthole(b,loc,dye,q.Radius,amount,a,Sway*.36f);
                    Sign(b,id,loc+new Vector2(0,bob),lit?.71f:.91f,j==0?.13f:-.13f,lit?.54f:1);
                    Thread(b,loc,home-new Vector2(0,57),dye,Math.Min(1,amount));
                    if(limit==2){
                        Vector2 baseLine=loc+new Vector2(-40,-72);
                        Ink.Line(b,baseLine,baseLine+new Vector2(80,0),8,Inkpot*.95f);
                        Ink.Line(b,baseLine,baseLine+new Vector2(Math.Min(amount,1.48f)*54,0),5,dye);
                        Ink.Line(b,baseLine+new Vector2(54,-7),baseLine+new Vector2(54,7),2,Foam);
                    }
                }
                return;
            case TaskKind.Heart:case TaskKind.Letter:
                Rainfall(b,p,29,pearl,47,103,beat,a);
                Glass.Wave(b,p,Wick,.37f,69+8*s,.72f);break;
            case TaskKind.Guard:
                badge=false;Sign(b,id,p,.72f,0,.69f);
                for(int j=0;j<q.Ticks;j++){
                    var gem=p+new Vector2((j-(q.Ticks-1)*.5f)*17,-32);
                    Sign(b,j<Stock?id:8,gem,.30f,0,j<Stock?1:.53f);
                }
                return;
        }
        if(badge)Sign(b,id,p+new Vector2(0,bob),.87f,.04f*Sin(Sway),a);
        Porthole(b,p,c,q.Radius,progress,a,Sway*.25f);
        Vector2 crown=p-new Vector2(0,q.Radius+16+s*2);
        for(int j=-1;j<=1;j+=2){
            Ink.Line(b,crown,crown+new Vector2(8*j,-8),5,Inkpot*.83f);
            Ink.Line(b,crown,crown+new Vector2(8*j,-8),2.5f,leave?Coral:Wick);
        }
    }
}
