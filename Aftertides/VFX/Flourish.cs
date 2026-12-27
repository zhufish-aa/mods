using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using System;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;
using static System.MathF;
namespace Aftertides;

// Bounded, non-networked sheet of splashes. The answer has its own slot, so even a big
// chorus of 4 players detonating seeds cannot evict the local wave or hide its timing.
public sealed class Flourish:ModSystem
{
    struct Drop{
        public Vector2 P;
        public Color Color;
        public int Age,Length,Kind;
        public float Scale,Seed;
    }
    const int Pool=94;
    static readonly Drop[] splashes=new Drop[Pool+8];
    static int next,important;
    static readonly Color clear=new(91,231,221),honey=new(255,217,141),foam=new(220,255,251);
    public override void ClearWorld(){Array.Clear(splashes);next=important=0;}
    static void Add(Vector2 p,Color c,int kind,int life,float scale,bool rare=false)
    {
        if(Main.dedServ||Main.gameMenu||Vector2.DistanceSquared(Main.LocalPlayer.Center,p)>2300f*2300f)return;
        int i=rare?Pool+(important++&7):next++%Pool;
        splashes[i]=new Drop{P=p,Color=c,Kind=kind,Length=life,Scale=scale,Seed=i*2.399963f};
    }
    internal static void Bloom(Vector2 p,Color c,float size){
        if(Glass.Quiet&&size<1.1f)return;
        Add(p,c,0,19,size);
    }
    internal static void Gather(Vector2 p,int amount,int need=Navigator.Full)=>Add(p,amount>=need?honey:clear,1,24,.74f+amount*.07f,true);
    internal static void ReplyAt(Vector2 p,int i){
        if(Main.dedServ)return;
        Add(p,Atlas.Data[i].Pearl,2,42,1,true);
        SoundEngine.PlaySound(Soundboard.Reprise,p);
    }
    internal static void Curtain(Vector2 p,Color c,float scale){
        if(Main.dedServ)return;
        Add(p,c,3,72,scale,true);
        SoundEngine.PlaySound(Soundboard.SeaGlass,p);
    }
    public override void PostUpdateEverything()
    {
        if(Main.dedServ)return;
        for(int i=0;i<splashes.Length;i++) {
            ref var d=ref splashes[i];
            if(d.Length==0)continue;
            if(++d.Age>=d.Length){d.Length=0;continue;}
            if(d.Kind>=2)Lighting.AddLight(d.P,d.Color.ToVector3()*(1-d.Age/(float)d.Length)*Glass.Flash);
        }
    }
    public override void PostDrawTiles()
    {
        if(Main.dedServ||Main.gameMenu)return;
        var p=Main.LocalPlayer;
        var listener=p.GetModPlayer<Navigator>();
        bool hud=listener.Solo>=0&&!p.dead&&!p.ghost&&!Main.mapFullscreen;
        if(next==0&&important==0&&!hud)return;
        bool effect=false;
        for(int i=0;i<splashes.Length;i++)if(splashes[i].Length>0){effect=true;break;}
        if(!effect&&!hud)return;
        var b=Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.LinearClamp,null,null,null,Main.GameViewMatrix.TransformationMatrix);
        for(int i=0;i<splashes.Length;i++) {
            ref var d=ref splashes[i];
            if(d.Length==0)continue;
            DrawWave(b,d.P-Main.screenPosition,d.Color,d.Kind,d.Age/(float)d.Length,d.Seed,d.Scale);
        }
        if(hud)DrawNotes(b,p.Center-Main.screenPosition+new Vector2(0,p.height*.5f+14),listener.Charge,listener.Rest,listener.Glint,Main.GlobalTimeWrappedHourly,listener.Need);
        b.End();
    }
    internal static void DrawNotes(SpriteBatch b,Vector2 p,int n,int rest,int glint,float time,int need=Navigator.Full)
    {
        float v=rest>0?.24f:.81f;
        int slots=Math.Clamp(need,1,Navigator.Full);
        float half=(slots-1)*.5f;
        bool ready=n>=slots;
        for(int i=0;i<slots;i++){
            Vector2 x=p+new Vector2((i-half)*9,3-Abs(i-half)*1.7f);
            bool active=i<n;
            float k=ready?.5f+.5f*Cos(i*.73f+time*5):0;
            Color c=active?(ready?honey:clear):new Color(120,153,166);
            float l=active?2.1f+.46f*k:1.3f;
            var d=new Vector2(0,l*1.4f);
            Ink.Line(b,x-d-new Vector2(0,1),x+d+new Vector2(0,1),l+2,new Color(8,18,30)*v);
            Ink.Line(b,x-d,x+d,l,c*(active?1:v));
            if(active){
                Ink.Haze(b,x,c,.42f+v*.17f*k,9+k*3);
                if(ready||i==n-1&&glint>0)Ink.Cross(b,x,foam,5+k*4+glint*.44f,.84f,time*.42f);
            }
        }
        if(rest>0) {
            Vector2 a=p+new Vector2(-22,7);
            Ink.Line(b,a,a+new Vector2(44,0),2.5f,new Color(8,24,46)*.77f);
            Ink.Line(b,a,a+new Vector2(44*(1-rest/270f),0),1.4f,clear*.91f);
        }
    }
    internal static void DrawWave(SpriteBatch b,Vector2 p,Color c,int kind,float age,float seed,float scale)
    {
        float left=1-age,rise=1-left*left*left;
        float a=left*Glass.Flash;
        if(kind==0){
            Ink.Haze(b,p,c,.77f*a,scale*(46+rise*12));
            Ink.Cross(b,p,foam,scale*34*left,.93f*a,seed+age*.81f);
            Glass.Swash(b,p,c,a,scale*(8+rise*23),seed+age*3.6f);
            if(Glass.Quiet)return;
            for(int i=0;i<5;i++){
                var d=(seed+Tau*i/5).ToRotationVector2();
                Glass.Stroke(b,p+d*scale*rise*17,p+d*scale*rise*(29+14*Sin(seed+i)),c,a,4);
            }
            return;
        }
        if(kind==1){
            Glass.Wave(b,p,c,.85f*a,16+24*left,.74f);
            Ink.Cross(b,p-new Vector2(0,28+rise*18),c,9+left*17,.85f*a,seed+.9f*age);
            return;
        }
        bool victory=kind==3;
        float rad=scale*(victory?(14+143*rise):(10+218*(1-Pow(left,5))));
        float t=seed+age*1.76f;
        Glass.Wave(b,p,foam,a*1.05f,rad);
        Glass.Froth(b,p,c,a*.93f,rad*1.04f,t);
        for(int i=0;i<(victory?5:3);i++){
            float theta=t+i*Tau/(victory?5:3);
            Glass.Swash(b,p,i%2==0?clear:honey,a*.85f,rad*.97f,theta);
        }
        Ink.Haze(b,p,c,.42f*a,rad*.9f);
        if(victory)Ink.Cross(b,p,foam,160*left,.85f*a,t+age);
        if(Glass.Quiet)return;
        for(int i=0;i<28;i++){
            float angle=t*.23f+i*2.39996f,f=.11f*Cos(i*.84f);
            var d=angle.ToRotationVector2();
            Vector2 z=p+d*rad*(.99f+f)+new Vector2(0,(victory?-135:19)*age*age);
            Color pearl=i%3==0?honey:c;
            if(i%3==1)Ink.Cross(b,z,pearl,11+12*left,a*1.18f,t+i);
            Glass.Stroke(b,z-d*rad*.15f,z,pearl,a*.67f,3+i%3);
        }
    }
}
