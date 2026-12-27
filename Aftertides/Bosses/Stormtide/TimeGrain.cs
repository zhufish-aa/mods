using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
namespace Aftertides;

// A thin sheet of suspended scales. It retraces the exact world-space
// segment cast by the fin, even if the player or camera has turned around.
// The opposing turquoise fish keep travelling straight through the gaps.
public sealed class TimeGrain : StormHazard
{
    int travel,wait;
    Vector2 last,delta;
    EffectInstance strip;
    int mode;
    protected override bool Ordinary=>true;
    internal bool Still=>Frame>=travel && Frame<travel+wait;
    protected override bool Live=>base.Live && Launched && !Still;
    internal static void Release(TideLord owner,Vector2 source,Vector2 speed,int ticks,int stop,float size=7.65f)
    {
        var g=Spawn<TimeGrain>(owner,source,speed,0,1.035f,0,2*ticks+stop,size);
        if(g==null)return;
        g.travel=ticks;
        g.wait=stop;
        g.delta=speed*ticks;
        g.last=source;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write((byte)travel);w.Write((byte)wait);
        w.Write(last.X);w.Write(last.Y);w.Write(delta.X);w.Write(delta.Y);
    }
    protected override void Unpack(BinaryReader r)
    {
        travel=r.ReadByte();wait=r.ReadByte();
        last=new(r.ReadSingle(),r.ReadSingle());
        delta=new(r.ReadSingle(),r.ReadSingle());
    }
    protected override void Step()
    {
        last=Here;
        int state=Frame<travel?1:Still?2:3;
        // The brake takes a few ticks. The hold and release remain
        // deterministic so a late packet never changes the old lane.
        float u=state==1?(Frame+1f)/travel:state==2?1:(Span-1f-Frame)/travel;
        float d=u*(1.17f-.17f*u);
        Here=Origin+delta*d;
        V=Here-last;
        var dir=delta.SafeNormalize(Vector2.UnitX);
        float heading=(state==1?dir:-dir).ToRotation();
        Projectile.rotation=heading;
        if(!EffectManager.CanRun)return;
        if(mode!=state || strip==null || !strip.IsAlive()) {
            strip?.Stop();mode=state;
            string key=state==2?"Flint":state==1?"Scaleglass":"Recede";
            strip=StormStage.Emit("Stormtide/"+key,Here,EffectRenderLayer.BehindProjectiles,6,Projectile.identity);
        }
        float scale=Radius/7.5f;
        strip?.SetPosition(Here).SetRotation(heading).SetScale(scale);
    }
    protected override void Finish()=>strip?.Stop();
    internal override bool Hits(Vector2 at,Vector2 half)=>StormMath.Test(at,half,last,Here,Radius);
    internal override void Protect(Vector2 camera)=>CuePocket.Guard(last-camera,Here-camera,Radius+9,Still?.59f:.94f);
    protected override void Render(SpriteBatch b,Vector2 camera)
    {
        var at=Here-camera;
        if(Still) {
            // Cold grains are inert. Warm along the exit face before any
            // reversal. Small amber grains cannot be broken by walking.
            float f=Math.Clamp(1-(travel+wait-Frame)/11f,0,1);
            StormCue.Incandesce(b,at,SecondHand.Gold,f,12);
        }
        if(strip?.IsAlive()==true)return;
        var u=delta.SafeNormalize(Vector2.UnitX)*(Frame<travel?1:-1);
        var n=new Vector2(-u.Y,u.X);
        var hue=Still?SecondHand.Dusk:SecondHand.Gold;
        for(int i=-7;i<=7;i++) {
            float width=(8-Abs(i))*(Still?1:1.24f);
            var p=at+n*i;
            Ink.Line(b,p-u*(width*(Still?1:1.7f)+1),p+u*(width+1),1.5f,StormCue.Black);
            Ink.Line(b,p-u*width,p+u*width,1.37f,Color.Lerp(hue,SecondHand.White,(7-Abs(i+2))*.08f));
        }
    }
}
