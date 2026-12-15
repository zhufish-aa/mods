using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
namespace Aftertides;

internal enum Stitch {
    None, Reed, Heel, Wrist, Treble,
    Flounce, Underfold, Baste, Dart, Hem,
    Dew, TwinLow, TwinHigh, Pollen, Involute, Evert,
    Undertone, AnswerPipe, Floodbud, Ebbbud
}

// Only the host writes this small score into the existing Echo.ai slots.
// The integer part remains exactly the game's normal windup clock, while
// 5 shape bits and 7 duration bits fit in the next 12 binary places.
// Bit 4 is appended below the old 11-bit score: existing stamps keep their
// exact IEEE value. Even at lead 96 no timing or shape bit is rounded.
internal readonly record struct MasquePitch(Vector2 O,Vector2 D,Stitch Cut,int Span)
{
    static float Code(int code)=>.5f+((code&2047)*2+(code>>11))/8192f;
    internal static float Script(int lead,int span,Stitch shape)
    {
        if(lead is <28 or >96||span is <22 or >126||shape is <=Stitch.None or >Stitch.Ebbbud)
            throw new ArgumentOutOfRangeException(nameof(lead),"Invalid turn of the masque.");
        return (lead+1)+Code(((int)shape<<7)|span);
    }
    static int Token(float trait)
    {
        int word=(int)((trait-(int)trait)*8192)-4096;
        return (word>>1)|((word&1)<<11);
    }
    internal static bool Belongs(int id,float trait)
    {
        if(id is <13 or >15||trait is <29 or >=98||!float.IsFinite(trait))return false;
        int code=Token(trait);
        if(code<0||(code&127) is <22 or >126||trait!=(int)trait+Code(code))return false;
        Stitch f=(Stitch)(code>>7);
        return id switch{
            13=>f is >=Stitch.Reed and <=Stitch.Treble or Stitch.Undertone or Stitch.AnswerPipe,
            14=>f is >=Stitch.Flounce and <=Stitch.Hem,
            _=>f is >=Stitch.Dew and <=Stitch.Evert or Stitch.Floodbud or Stitch.Ebbbud
        };
    }
    internal static MasquePitch Read(Vector2 origin,Vector2 shot,float trait)
    {
        int code=Token(trait);
        return new(origin,shot*100,(Stitch)(code>>7),code&127);
    }
    internal int Lens=>Cut switch{Stitch.TwinLow=>1,Stitch.TwinHigh=>2,_=>0};
    internal Vector2 At(float step)
    {
        float q=Math.Clamp(step/Span,0,1);
        float u=q-.022f*Sin(Tau*q),k=Sin(PI*u),wave=Sin(Tau*u);
        float side=D.X<0?-1:1;
        Vector2 n=new Vector2(-D.Y,D.X).SafeNormalize(Vector2.UnitX);
        return Cut switch{
            // Tongues bend in, turn back under the pipes, then snap out.
            Stitch.Reed=>O+D*u+n*(19*wave-37*k),
            Stitch.Heel=>O+new Vector2(D.X*u+side*54*wave,D.Y*u-46*k),
            Stitch.Wrist=>O+new Vector2(D.X*u+24*k,D.Y*(.76f*u+.24f*u*u)-27*wave),
            Stitch.Treble=>O+D*u+n*(29*k-16*wave),
            // Two horizontal pedals answer the oblique organ. A delayed
            // tongue opens towards its own side before making the crossing.
            Stitch.Undertone=>O+new Vector2(D.X*(u-.017f*wave),D.Y*u+41*wave-19*k),
            Stitch.AnswerPipe=>O+new Vector2(D.X*u,D.Y*u-28*wave+31*k),
            // Bias the outer silk toward its moving edge, not a fixed radius.
            Stitch.Flounce=>O+D*u+n*(71*k+18*wave),
            Stitch.Underfold=>O+D*u-n*(71*k+18*wave),
            Stitch.Baste=>O+new Vector2(D.X*(u+.053f*wave),D.Y*u+56*k+19*wave),
            Stitch.Dart=>O+new Vector2(D.X*(u-.044f*wave),D.Y*u-43*k+23*wave),
            Stitch.Hem=>O+new Vector2(D.X*u,D.Y*u+32*wave+11*k),
            // A rain bead is slow at the root and fast through the air.
            // The two lenses are identifiable even at their closest pass.
            Stitch.Dew=>O+new Vector2(D.X*u+side*17*wave,D.Y*(.69f*q+.31f*q*q)),
            Stitch.TwinLow=>O+D*u+new Vector2(-4*k,4*wave),
            Stitch.TwinHigh=>O+D*u+new Vector2(4*k,-4*wave),
            Stitch.Pollen=>O+D*u+n*(28*wave-9*k),
            Stitch.Involute=>O+D*(q+.026f*wave)+n*(62*k-41*wave),
            Stitch.Evert=>O+D*(q-.029f*wave)-n*(49*k+29*wave),
            // Paired nursery petals turn over the lip, linger, and shear
            // away in opposite directions. The corridor turns with them.
            Stitch.Floodbud=>O+D*(q+.035f*wave)+n*(84*k-44*wave),
            Stitch.Ebbbud=>O+D*(q-.026f*wave)-n*(62*k+39*wave),
            _=>O
        };
    }
    // Trim from the bright tip by actual distance; no fixed-orientation
    // arrow or inert previous glow is allowed to masquerade as another hit.
    internal int Imprint(Span<Vector2> points,int step,Vector2 camera,float inset)
    {
        Vector2 aft=At(step);
        int stop=Math.Max(0,step-points.Length+1);
        int fill=0;
        for(int t=step-1;t>=stop;t--){
            Vector2 behind=At(t);
            if(fill==0){
                float gap=Vector2.Distance(aft,behind);
                if(gap>inset+.001f)points[fill++]=Vector2.Lerp(aft,behind,inset/gap)-camera;
                else inset=Math.Max(0,inset-gap);
            }
            if(fill!=0)points[fill++]=behind-camera;
            aft=behind;
        }
        return fill;
    }
}

public sealed partial class Echo
{
    bool MasqueVoice=>Kind==EchoMode.Lance&&MasquePitch.Belongs(index,Trait);
    MasquePitch MasqueLine=>MasquePitch.Read(home,shot,Trait);
    int MasqueStep=>Age-Clock+1;
    bool MasqueRest=>MasqueVoice&&MasqueStep>MasqueLine.Span;
    void SetMasqueLife()
    {
        if(MasqueVoice)Projectile.timeLeft=Clock-1+MasqueLine.Span+6;
    }
    bool StepMasque()
    {
        if(!MasqueVoice)return false;
        int t=MasqueStep;
        var s=MasqueLine;
        Projectile.Center=s.At(t);
        Projectile.velocity=t>0?Projectile.Center-s.At(t-1):Vector2.Zero;
        if(t==1&&SurgeFragments.Observe)
            SurgeFragments.Spawn(home,Projectile.velocity,index,SurgeFragments.Fire,Owner);
        return true;
    }
    // Only the two live measurement drops, never their ghost or another
    // boss's hit, count. The target's collision/retreat is checked upstream.
    internal int GlassBead(int host)
    {
        if(!started||index!=15||Owner!=host||!MasqueVoice||!Answerable(host))return 0;
        return MasqueLine.Lens;
    }
    internal bool OrganBell(int host,out Vector2 direction,out int time)
    {
        direction=default;time=0;
        if(!started||index!=13||Owner!=host||Kind!=EchoMode.Beam)return false;
        direction=Bearing().ToRotationVector2();
        time=Age-Clock;
        return true;
    }
    void DrawMasque()
    {
        var p=MasqueLine;
        int n=MasqueStep;
        if(n<=0)Surge.MasqueCue(Projectile,index,p,1-n,Clock-1);
        else Surge.MasqueHead(Projectile,index,p,n);
    }
}
