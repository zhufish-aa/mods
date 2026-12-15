using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
namespace Aftertides;

// Client only. No Main.rand calls, no draw-dependent changes to gameplay. Simulation
// uses game ticks, not render frames. A key denotes a single burst, including the
// 3-frame head of a flash at high or irregular render rates.
internal static class CustomParticleSystem
{
    struct Bit {
        internal Vector2 center,velocity;
        internal float scale,turn,angle,gravity,drag,seed;
        internal int age,life;
        internal Sigil shape;
        internal Spectrum hue;
        internal bool ambient;
    }
    const int Limit=1536;
    static readonly Bit[] bits=new Bit[Limit];
    static readonly Dictionary<int,uint> emitted=new(1024);
    static readonly List<int> expire=new(1024);
    static readonly int[] first=new int[Enum.GetNames<Sigil>().Length],other=new int[Limit];
    static readonly VertexPositionColorTexture[] cards=new VertexPositionColorTexture[Limit*6];
    static int top;
    static uint stamp;
    static bool started,hasAmbient;
    internal static int Alive=>top;
    static float Draw(ref uint seed){
        unchecked{seed=seed*1664525u+1013904223u;}
        return (seed>>8)*(1f/16777216f);
    }
    static void ToNow(){
        uint now=Main.GameUpdateCount;
        if(started&&now==stamp)return;
        uint delta=unchecked(now-stamp);
        if(!started||delta>180){Reset();started=true;stamp=now;return;}
        stamp=now;
        if(emitted.Count>384||(now&7)==0){
            expire.Clear();
            foreach(var pair in emitted)if(unchecked(now-pair.Value)>4)expire.Add(pair.Key);
            foreach(int i in expire)emitted.Remove(i);
        }
        for(int i=top-1;i>=0;i--){
            ref Bit b=ref bits[i];
            if(b.age+delta>=b.life){bits[i]=bits[--top];continue;}
            for(int tick=0;tick<delta;tick++){
                b.age++;b.center+=b.velocity;b.velocity*=b.drag;b.velocity.Y+=b.gravity;
                b.angle+=b.turn;b.turn*=.965f;
            }
        }
    }
    internal static void Emit(int key,Vector2 at,Vector2 drift,Sigil sigil,Spectrum hue,int count,float speed,int life,float size,float gravity) =>
        Push(key,at,drift,sigil,hue,count,speed,life,size,gravity,false);

    // Ambient is an explicit opt-in for the harbour, reef and optional
    // scenery. A boss entrance retires only these, not a weapon already
    // being used, another mod's drawing, or a burst from the new scene.
    internal static void Ambient(int key,Vector2 at,Vector2 drift,Sigil shape,Spectrum color,int count,float speed,int life,float size,float gravity=0)
    {
        if(!PrimitiveTrail.Finite(at)||!PrimitiveTrail.Finite(drift)||!float.IsFinite(speed+size+gravity)||!TideFX.InRange(at,320)||size<=0)return;
        Push(key,at,drift,shape,color,count,speed,life,size,gravity,true);
    }
    static void Push(int key,Vector2 at,Vector2 drift,Sigil sigil,Spectrum hue,int count,float speed,int life,float size,float gravity,bool ambient)
    {
        ToNow();
        if((emitted.TryGetValue(key,out var last)&&unchecked(stamp-last)<4)||count<1)return;
        emitted[key]=stamp;
        int limit=Glass.Quiet?Limit/3:Limit;
        count=Math.Min(Math.Min(96,Glass.Quiet?(count+2)/3:count),limit-top);
        if(count>0&&ambient)hasAmbient=true;
        uint rng=unchecked((uint)(key*10979)^stamp*1099087573u^0xe01704cdu);
        float start=6.283185f*Draw(ref rng);
        for(int i=0;i<count;i++){
            float a=start+2.399963f*i+.68f*Draw(ref rng),e=Draw(ref rng);
            Vector2 axis=new(Cos(a),Sin(a));
            Vector2 velocity=drift*(.62f+.68f*Draw(ref rng))+axis*speed*(.24f+.97f*e*e);
            ref Bit b=ref bits[top++];
            b.ambient=ambient;
            b.center=at+Main.screenPosition+axis*(Draw(ref rng)*size*.54f);
            b.velocity=velocity;b.seed=Draw(ref rng)*6.283185f;b.hue=hue;b.shape=sigil;
            b.life=Math.Clamp((int)((.64f+.49f*Draw(ref rng))*life),4,158);b.age=0;
            b.turn=(.4f*Draw(ref rng)-.2f);b.angle=b.seed;b.drag=.876f+.088f*Draw(ref rng);
            b.gravity=gravity*(.58f+.72f*Draw(ref rng));b.scale=size*(.35f+.75f*Draw(ref rng));
        }
    }
    internal static void Index(){
        ToNow();Array.Fill(first,-1);
        // One room check at most per front pass, outside the particle
        // loop. Compact before linking; this also preserves draw order.
        bool curtain=hasAmbient&&Atlas.Busy();
        hasAmbient=false;
        int live=0;
        for(int j=0;j<top;j++){
            if(bits[j].ambient){
                if(curtain)continue;
                hasAmbient=true;
            }
            if(live!=j)bits[live]=bits[j];
            int shape=(int)bits[live].shape;
            other[live]=first[shape];first[shape]=live++;
        }
        top=live;
    }
    internal static void Flush(GraphicsDevice g,int pass)
    {
        if(top==0)return;
        for(int index=0;index<first.Length;index++){
            Sigil kind=(Sigil)index;
            int cursor=0;
            if(first[index]<0||(kind==Sigil.SmokePuff&&pass==1))continue;
            float weight=pass==0?1.27f:1;
            for(int id=first[index];id>=0;id=other[id]){
                ref Bit b=ref bits[id];
                Vector2 p=b.center-Main.screenPosition;
                if(!TideFX.InRange(p,b.scale*6))continue;
                float ratio=(float)b.age/b.life;
                float dim=(1-VFXEasing.EaseInCubic(ratio))*(.84f+.16f*Sin(b.age*.41f+b.seed*6.283f));
                float age=VFXEasing.EaseOutExpo(ratio);
                float swell=kind==Sigil.SmokePuff?.48f+.69f*age:1-.78f*ratio*ratio;
                float s=b.scale*swell*weight;
                float v=b.velocity.Length(),spin=Atan2(b.velocity.Y,b.velocity.X);
                bool silk=kind is Sigil.SharpSpark or Sigil.Crest;
                float w=s*(silk?1.55f+Min(4.2f,v*.39f):1),h=s*(silk?.70f:1+Min(.68f,v*.028f));
                float a=silk?spin:kind==Sigil.Foam?spin-1.5708f:b.angle;
                Color dye=pass==0?b.hue.Edge:Color.Lerp(b.hue.Body,b.hue.Core,(1-age)*.62f);
                dye.A=(byte)(255*VFXEasing.Unit(dim*(pass==0?.9f:1)));
                Vector2 u=new Vector2(Cos(a),Sin(a))*(.79f*w),t=new Vector2(-Sin(a),Cos(a))*(.79f*h);
                int k=cursor;
                cards[k]=new(new Vector3(p-u-t,0),dye,Vector2.Zero);
                cards[k+1]=new(new Vector3(p+u-t,0),dye,Vector2.UnitX);
                cards[k+2]=new(new Vector3(p-u+t,0),dye,Vector2.UnitY);
                cards[k+3]=cards[k+2];cards[k+4]=cards[k+1];
                cards[k+5]=new(new Vector3(p+u+t,0),dye,Vector2.One);cursor+=6;
            }
            if(cursor==0)continue;
            VFXShaders.Apply(g,pass,kind,new Spectrum(new Color(16,14,36),Color.White,Color.White),
                new Vector4((stamp%360)/360f,0,0,0),kind==Sigil.SmokePuff?.71f:.93f,-.98f);
            g.DrawUserPrimitives(PrimitiveType.TriangleList,cards,0,cursor/3);
        }
    }
    internal static void Reset(){top=0;started=hasAmbient=false;emitted.Clear();expire.Clear();}
}
