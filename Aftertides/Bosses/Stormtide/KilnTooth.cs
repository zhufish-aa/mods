using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;

namespace Aftertides;

// Only the front that has already crossed the floor can damage. A row
// resolves in order even on stairs, with one terrain sample per tooth.
public sealed class KilnTooth : StormHazard
{
    int serial;
    int Direction=>Kind<0?-1:1;
    float Lift=>Math.Clamp((Frame+1)*.32f,0,1)*Math.Clamp((12-Frame)*.31f,0,1);
    Vector2 Tip=>Here+new Vector2(14*Direction,-57)*Lift;
    protected override bool Live=>Frame>=0 && Frame<11;
    EffectInstance blade;
    internal static void Plant(TideLord lord,Vector2 at,int direction,int delay,int number)
    {
        var q=Spawn<KilnTooth>(lord,at,Vector2.Zero,direction,.95f,delay,20,10);
        if(q!=null) q.serial=number;
    }
    protected override void Pack(BinaryWriter w)=>w.Write((byte)serial);
    protected override void Unpack(BinaryReader r)=>serial=r.ReadByte();
    internal override void Protect(Vector2 camera)
    {
        if (Frame<12) CuePocket.Guard(Here-camera,Tip-camera,13,Frame>=0?.96f:.37f);
    }
    internal override bool Hits(Vector2 point,Vector2 half)=>StormMath.Test(point,half,Here,Tip,Radius);
    protected override void Step()
    {
        if(Frame!=0)return;
        blade=StormStage.Fx("Stormtide/Cobalt",Here,0,1,EffectRenderLayer.BehindProjectiles,Direction);
        if((serial&1)==0) StormStage.Play("Stormtide/Crock",Here,serial==0?.62f:.39f);
    }
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        if(Frame<0) {
            if(Frame>=-22)StormCue.Settle(batch,Here-camera,10,KilnMistress.Ivory,1+Frame/22f);
            return;
        }
        if (blade?.IsAlive()==true || Frame>=12) return;
        var end=Tip-camera;
        for(int k=0;k<17;k++) {
            float u=k/16f, w=(1-u)*9;
            var p=Vector2.Lerp(Here-camera,end,u);
            var left=p-new Vector2(w+1,0);
            var right=p+new Vector2(w+1,0);
            Ink.Line(batch,left,right,4,StormCue.Black);
            Ink.Line(batch,left+Vector2.UnitX,p,3.7f,new Color(55,94,191));
            Ink.Line(batch,p,right-Vector2.UnitX,3.7f,KilnMistress.Ivory);
        }
    }
    protected override void Finish()=>blade?.Stop();
}
