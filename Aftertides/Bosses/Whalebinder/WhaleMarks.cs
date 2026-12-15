using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using static System.MathF;
using static Aftertides.VFXEasing;
using static Aftertides.WhalePaint;

namespace Aftertides;

internal static class WhaleVoices
{
    static SoundStyle Cue(string file,float gain)=>new("Aftertides/Sounds/Whalebinder/"+file)
    {Volume=gain,PitchVariance=0,MaxInstances=1,SoundLimitBehavior=SoundLimitBehavior.ReplaceOldest};
    internal static readonly SoundStyle Wake=Cue("Wake",.51f),Draw=Cue("Draw",.35f),
        Strike=Cue("Strike",.54f),Knot=Cue("Knot",.56f),Turn=Cue("Turn",.39f),Loose=Cue("Loose",.47f),
        Deep=Cue("Deep",.48f),Near=Cue("Near",.55f),Answer=Cue("Answer",.61f),Twine=Cue("Twine",.25f),
        Shear=Cue("Shear",.29f) with {MaxInstances=3},
        Weft=Cue("Weft",.24f) with {MaxInstances=3},
        Reed=Cue("Reed",.26f) with {MaxInstances=3},
        Page=Cue("Page",.25f) with {MaxInstances=3},
        Hoist=Cue("Hoist",.41f),Hush=Cue("Hush",.36f),
        Open=Cue("Open",.52f),Settle=Cue("Settle",.22f);
}

internal static class WhaleMarks
{
    internal enum Cause : byte { Chip, Fiber, Strike, Snap, Sink, Scute, Bite, Breach, Sweep }
    readonly record struct Mark(Vector2 At,Vector2 Axis,Cause Type,int Owner,uint Start,int Span,int Lag)
    {
        public int Age=>(int)(Main.GameUpdateCount-Start)-Lag;
    }
    static readonly Mark[] book=new Mark[60];
    static int next;
    internal static void Clear(){Array.Clear(book);next=0;}
    internal static void Add(Vector2 at,Vector2 axis,Cause type,int owner,int lag=0)
    {
        if(!SurgeFragments.Observe)return;
        if(type is Cause.Chip or Cause.Fiber or Cause.Strike)
        {
            int live=0;
            foreach(var old in book)
            {
                if(old.Type!=type || old.Span==0 || old.Age>=6)continue;
                if(old.Owner==owner || ++live>=4)return;
            }
        }
        var dir=WhaleCable.Towards(axis,Vector2.UnitX);
        int span=type switch {
            Cause.Chip=>13,Cause.Fiber=>17,Cause.Sink=>34,Cause.Snap=>36,Cause.Scute=>18,
            Cause.Breach=>30,Cause.Strike=>18,Cause.Sweep=>24,_=>23
        };
        book[next]=new Mark(at,dir,type,owner,Main.GameUpdateCount,span,lag);
        next=(next+1)%book.Length;
        if(type==Cause.Fiber && !Main.dedServ)
            SoundEngine.PlaySound(WhaleVoices.Twine,at);
        if(!Main.dedServ && lag==0 && (type is Cause.Snap or Cause.Bite or Cause.Sink) &&
            Glass.Flash>.7f && !Glass.Quiet && Vector2.DistanceSquared(Main.LocalPlayer.Center,at)<950*950)
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(at,dir,
                type==Cause.Snap?1.8f:1.13f,5.2f,9,1030,"Aftertides.Whalebinder"));
    }

    internal static void Submit(Vector2 camera)
    {
        for(int i=0;i<book.Length;i++)
        {
            ref readonly var e=ref book[i];
            int age=e.Age;
            if(e.Span==0 || age<0 || age>=e.Span)continue;
            Vector2 p=e.At-camera;
            if(!TideFX.InRange(p,190))continue;
            if(e.Type==Cause.Sink)
            {
                // Let the last breath travel along the vanished spine.
                // Fragments drift down while the bright bubbles rise.
                int seed=unchecked((int)e.Start*4099+e.Owner*7);
                float u=age/(float)e.Span;
                var drift=e.Axis*(1.5f+Sin(i))+WhaleCable.Across(e.Axis)*(4.1f*Sin(i*2.4f));
                float fade=EaseInCubic(u);
                TideFX.Infuse(Sigil.WhaleShed,p+drift*age,new(49,39),e.Axis.ToRotation()+u*3*Cos(i*2.4f),
                    Gold,.83f*(1-fade),age+i,fade,i%2==0,motion:Current.Vein);
                if(age<3)
                {
                    TideFX.Spray(seed,p,drift,Sigil.WhaleShed,Gold,5,5.1f,31,22,.22f);
                    TideFX.Spray(seed+1,p,drift-Vector2.UnitY*4,Sigil.SoftGlow,WhalePaint.Wake,14,8,40,13,-.07f);
                    TideFX.Spray(seed+2,p,-drift,Sigil.Foam,WhalePaint.Wake,10,6,25,20,.16f);
                }
                continue;
            }
            bool snap=e.Type==Cause.Snap;
            bool flying=e.Type is Cause.Scute or Cause.Chip or Cause.Fiber;
            var hue=e.Type switch {
                Cause.Fiber or Cause.Snap => Gold,
                Cause.Chip or Cause.Breach => WhalePaint.Wake,
                _=>Ember
            };
            var medium=e.Type switch {
                Cause.Snap=>Sigil.WhaleKnot,Cause.Bite=>Sigil.WhaleGape,
                Cause.Breach or Cause.Sweep=>Sigil.Spindrift,
                _=>Sigil.WhaleShed
            };
            float bearing=e.Axis.ToRotation(),a=age/(float)e.Span;
            float f=EaseOutExpo((age+1)/(float)e.Span);
            float dissolve=EaseInCubic(a),gain=1-EaseInOutQuint(a);
            float r=e.Type switch {
                Cause.Snap=>118,Cause.Bite=>98,Cause.Sweep=>106,Cause.Breach=>110,
                Cause.Strike=>56,Cause.Scute=>33,Cause.Fiber=>39,_=>28
            };
            var dir=e.Axis;
            float q=r*(.21f+.79f*f);
            Vector2 o=p+dir*(r*.19f*f);
            // L1: the shadow grows across the pressure axis, not across the
            // entire image. All current layers are applied by the shared queue.
            TideFX.Stamp(Sigil.SmokePuff,o,new(q*1.54f,q*.96f),bearing-.22f*f,hue,
                .74f*gain,a*.33f,dissolve);
            var law=e.Type switch {
                Cause.Snap=>BranchLaw.Clasp,Cause.Bite=>BranchLaw.Jaw,Cause.Breach or Cause.Sweep=>BranchLaw.Fin,
                _=>BranchLaw.Flint
            };
            TideFX.Branch(law,medium,o,new(q,q*(snap?1.16f:.83f)),bearing-.37f+.52f*f,hue,
                .78f*gain,-a*.69f,dissolve,load:1-a);
            if(age<3)
            {
                int key=unchecked((int)e.Start*193^0x124ad73^i*83);
                TideFX.Flash(p,r*.88f,hue,age,.79f);
                TideFX.Spray(key,p,dir*(flying?1.8f:3.2f),snap?Sigil.WhaleShed:Sigil.Foam,hue,
                    flying?4:snap?14:9,snap?6.3f:3.6f,snap?33:17,snap?17:10,.11f);
                TideFX.Spray(key+1,p,dir*1.2f,Sigil.SharpSpark,hue,flying?3:7,snap?7:4,13,7,.04f);
            }
            if(Glass.Quiet || flying)continue;
            var shift=WhaleCable.Across(dir)*(q*.31f*Sin(PI*a));
            TideFX.Infuse(Sigil.Spindrift,o+shift,new(q,q*.67f),bearing+.72f*a,
                snap?WhalePaint.Wake:hue,.57f*gain,age,dissolve,motion:Current.Breaker);
        }
    }
}
