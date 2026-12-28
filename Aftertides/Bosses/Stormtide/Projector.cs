using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
namespace Aftertides;

// A sustained cast can outlive one turn of its local material. Restart at
// the same sample on a trace server as on a client (trace handles do not
// expire). Absolute time, lock and collision always come from StormHazard.
public abstract class ConcertHazard : StormHazard
{
    protected static float Ease(float x) { x=Math.Clamp(x,0,1); return x*x*(3-2*x); }
    protected static Vector2 Unit(float a)=>new(Cos(a),Sin(a));
    private protected static bool Show(ref EffectInstance fx,string name,int tick,int period,
        Vector2 at,float angle,float x,float y,Color tint,int seed,
        EffectRenderLayer layer=EffectRenderLayer.BehindProjectiles)
    {
        if(!StormStage.Presents)return false;
        if(tick%period==0 || fx?.IsAlive()!=true) {
            fx?.Stop();
            fx=StormStage.Emit("Stormtide/"+name,at,layer,8,seed);
        }
        if(fx?.IsAlive()!=true)return false;
        fx.SetPosition(at).SetRotation(angle).SetScale(new Vector3(x,y,1))
            .SetColor(Glass.Flash<1?tint*.79f:tint);
        return true;
    }
    // Light travelling along a committed bearing, with a dark back in
    // daylight. Early parts travel first, the tip does not track the target.
    protected static void Tell(SpriteBatch b,Vector2 from,Vector2 d,float length,
        Color ink,float charge,float width)
    {
        for(int i=0;i<9;i++) {
            float q=charge*1.16f-.055f*i;
            if(q<=0)continue;
            var p=from+d*(length*(.058f+i*.108f));
            float k=Min(1,q*3)*(.63f+.33f*charge);
            StormCue.Glow(b,p,d.ToRotation(),length*.19f,width,ink,.28f*k);
            StormCue.Spark(b,p-d*9,d,11+8*q,2.6f,ink,k);
        }
    }
    protected static void Solid(SpriteBatch b,Vector2 a,Vector2 z,float radius,Color shade,Color ink)
    {
        Ink.Line(b,a,z,radius*2,shade);
        Ink.Line(b,a,z,radius*1.6f,ink);
        Ink.Line(b,a,z,Max(2,radius*.36f),StormCue.Light);
    }
}
