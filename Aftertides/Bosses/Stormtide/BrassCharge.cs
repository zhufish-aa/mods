using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
namespace Aftertides;

public sealed class BrassCharge : StormHazard
{
    const int Flight=24;
    int spread;
    Vector2 rest;
    float Blink=>Math.Clamp((Frame+Warning-Flight)/(float)(Warning-Flight),0,1);
    internal static void Drop(TideLord lord,Vector2 source,Vector2 end,int layer,int phase)
    {
        var bomb=Spawn<BrassCharge>(lord,source,Vector2.Zero,layer,1.16f,Flight+42-5*phase,6,41);
        if(bomb==null)return;
        bomb.rest=end; bomb.spread=phase;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write(rest.X);w.Write(rest.Y);w.Write((byte)spread);
    }
    protected override void Unpack(BinaryReader r)
    {
        rest=new(r.ReadSingle(),r.ReadSingle());spread=r.ReadByte();
    }
    protected override void Step()
    {
        if(Frame<0) {
            int t=Frame+Warning;
            float u=Math.Clamp(t/(float)Flight,0,1);
            var p=Vector2.Lerp(Origin,rest,u*(.34f+.66f*u));
            V=p-Here;
            Here=p;
            if(t==Flight) {
                StormStage.Fx("Stormtide/Lanyard",Here,-PI*.5f,.54f);
                StormStage.Play("Stormtide/BiteSteel",Here,.41f);
            }
            if(Frame is -22 or -9)StormStage.Play("Stormtide/Dog",Here,.42f);
            return;
        }
        V=Vector2.Zero;
        if(Frame==0) {
            StormStage.Hit("Stormtide/RivetCloud","Stormtide/Depth",Here,-Vector2.UnitY,1.01f,2.43f);
            float bias=(Kind%2==0?1:-1)*.19f;
            for(int i=0;i<3+spread;i++) {
                float s=(i-1-spread*.5f)*.43f+bias;
                var dir=new Vector2(Sin(s),-Cos(s));
                StormRound.Fire(Captain,StormAmmo.Ball,Here+dir*4,dir*(7.8f+.28f*(Kind%2)+.86f*spread),6.5f,70,.9f);
            }
        }
    }
    internal override bool Hits(Vector2 p,Vector2 half)=>StormMath.Test(p,half,Here,Here,Radius);
    internal override void Protect(Vector2 camera)=>CuePocket.Eye(Here-camera,Radius+6,Frame<0?.55f:.96f);
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        if(Frame<0) {
            var brush=new StormPen(batch,camera,Number,1,1,Color.White);
            float f=Blink;
            float watch=.22f+.45f*f+f*.26f*Sin(27*f*f);
            brush.Part(NautarchArt.Bomb,Here,(.17f*Min(Flight,Frame+Warning))-.61f,.93f);
            StormCue.Incandesce(batch,Here-camera,new Color(253,84,39),watch,23+12*f);
            if(Frame>=-12) StormCue.DrawIn(batch,Here-camera,-Vector2.UnitY,28,Windlass.Brass,1+Frame/12f);
        } else if(!Effects.EffectManager.CanRun) {
            StormCue.Incandesce(batch,Here-camera,Windlass.Brass,1-Frame/7f,66);
        }
    }
}
