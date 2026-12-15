using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// A read-only presentation snapshot, shared by the two world passes.
public abstract partial class TideLord
{
    internal (int tick,int phase,Vector2 mark,float note,bool rush,bool away) SprayCue
        =>(Tick>=0?Math.Max(0,Tick-1):Tick,Phase,Mark,note,dash,escaping!=0);
    // A preview is centred on the destination. CanHitPlayer() uses the
    // actual player's current location, which may be several tiles away.
    // Project the same round keelline onto an *unmoved*, hypothetical body.
    internal bool CoversCue(Vector2 candidate,Vector2 half)
    {
        if(!contact||Tick<=0||escaping!=0)return false;
        Vector2 nearest=Vector2.Clamp(C,candidate-half,candidate+half);
        return Vector2.DistanceSquared(C,nearest)<=Keel*Keel;
    }
}

internal static partial class Surge
{
    static float Fract(float x)=>x-Floor(x);
    static int Mod(int x,int m)=>((x%m)+m)%m;
    static float Ramp(float a,float b,float x)=>EaseInOutQuint((x-a)/(b-a));
    static Vector2 X(float x,float y)=>new(x,y);
    static Vector2 U(float angle)=>new(Cos(angle),Sin(angle));
    static Vector2 N(Vector2 v)=>new(-v.Y,v.X);
    static float R(int seed)
    {
        uint x=unchecked(((uint)seed+1)*0x9e3779b9u);
        x^=x>>16;x=unchecked(x*0x7feb352du);x^=x>>15;
        x=unchecked(x*0x846ca68bu);x^=x>>16;
        return (x>>8)*(1f/16777216f);
    }
    static float S(int seed)=>2*R(seed)-1;
    static bool Near(Vector2 p,float reach=128)=>TideFX.InRange(p,reach);
    static bool Direct(Vector2 p,Vector2 q,float m=84)
    {
        float w=Max(1280,Main.screenWidth),h=Max(720,Main.screenHeight);
        return Max(p.X,q.X)>=-m-w*.32f&&Max(p.Y,q.Y)>=-m-h*.32f
            &&Min(p.X,q.X)<=w*1.32f+m&&Min(p.Y,q.Y)<=h*1.32f+m;
    }
    static float Room(Vector2 p,float distance=58)
    {
        if((uint)Main.myPlayer>=Main.maxPlayers||Main.player[Main.myPlayer] is not {active:true} who)return 1;
        return .22f+.78f*Ramp(14,distance,Vector2.Distance(who.Center-Main.screenPosition,p));
    }
    static int OriginKey(Vector2 p,int salt)
    {
        Vector2 w=p+Main.screenPosition;
        return unchecked((int)Round(w.X)*31469+(int)Round(w.Y)*46171+salt*930931+0x28000000);
    }
    static int NoteKey(Projectile p,int salt)
        =>unchecked(0x47000000+p.identity*19423+p.whoAmI*8699+salt*48611);
    static Color RGB(int hex)=>new((byte)(hex>>16),(byte)(hex>>8),(byte)hex);
    static Spectrum Dye(int edge,int body,int core)=>new(RGB(edge),RGB(body),RGB(core));
    static Spectrum Tint(Spectrum s,Spectrum target,float f)=>new(
        Color.Lerp(s.Edge,target.Edge,f),Color.Lerp(s.Body,target.Body,f),Color.Lerp(s.Core,target.Core,f));
    static readonly Spectrum Brass=Dye(0x32162A,0xFFB440,0xFFFBDA);
    static readonly Spectrum Cold=Dye(0x101E4D,0x309FFF,0xE7FBFF);
    static readonly Spectrum[] Voices={
        Dye(0x08243D,0x26D4E4,0xF2FFEF),Dye(0x291847,0xAC79FF,0xFFFADE),
        Dye(0x092840,0x20CFC4,0xFAFFE0),Dye(0x152350,0x509EFF,0xFFF7E4),
        Dye(0x400E24,0xFF6C1C,0xFFFFD6),Dye(0x112452,0x67CEFF,0xF5FFFE),
        Dye(0x321B2C,0xF4A24B,0xE8FFFB),Dye(0x152F28,0x98D440,0xFFF3CA),
        Dye(0x311830,0xFF9922,0xFFFAD1),Dye(0x122A50,0x439EF4,0xEFFAFF),
        Dye(0x190F37,0x9355FF,0xECFFF8),Dye(0x3A0C22,0xFF7033,0xFFF4C5),
        Dye(0x0A2638,0x21D4C3,0xF6FFF1),Dye(0x0B2442,0x28BED0,0xF5FFED),
        Dye(0x390F2C,0xF5386C,0xFFF3E0),Dye(0x092E3B,0x29DFBE,0xFEFFF0),
        Dye(0x101D40,0x4DAFFF,0xF8FFF7),Dye(0x2E1B2B,0xFF883E,0xFFF0CF),
        Dye(0x44172C,0xFF8B28,0xFFFADE),Dye(0x121C47,0x738BFF,0xFFFFDF)
    };
    static Sigil Grain(int id)=>id switch {
        0 or 9 or 13=>Sigil.Foam,
        1 or 7 or 14 or 15 or 18=>Sigil.Petal,
        2 or 19=>Sigil.Feather,
        8 or 10 or 11 or 12 or 16=>Sigil.SharpSpark,
        _=>Sigil.Shard
    };
    static bool Lunar(EchoMode kind,float trait,Vector2 velocity,int identity=0)=>kind switch{
        EchoMode.Curl=>trait<0,
        EchoMode.Lance=>velocity.X<-.1f||Abs(velocity.X)<=.1f&&velocity.Y>0,
        EchoMode.Turn=>velocity.Y<velocity.X*.17f,
        EchoMode.Ember=>(identity&1)==1,
        _=>velocity.Y<0
    };
    // Break at a warp, so tails never bridge a despawn, orbit discontinuity or
    // a jump-in-progress. oldPos is the only source for travelled projectile trails.
    static int Travel(Entity actor,Vector2[] past,Vector2 camera,Span<Vector2> line,int limit)
    {
        int count=1;line[0]=actor.Center-camera;
        if(past==null)return count;
        var origin=actor.Size*.5f-camera;
        for(int i=0;i<past.Length&&count<line.Length&&count<=limit;i++){
            if(past[i]==Vector2.Zero)break;
            var pt=past[i]+origin;
            float d=Vector2.DistanceSquared(pt,line[count-1]);
            if(d>54*54||!float.IsFinite(d))break;
            if(d<.1f)continue;
            line[count++]=pt;
        }
        return count;
    }
    // A varying-radius ribbon for the peripheral body motion, never an attack
    // path substitute. Off-centre wakes follow the *real* arms, jaws and shells.
    static void Plume(Vector2 at,Vector2 control1,Vector2 control2,Vector2 tail,
        float width,Spectrum dye,float alpha,float scroll,float burn=0)
    {
        if(width<1||alpha<.018f||burn>=1)return;
        const int n=14;
        Span<Vector2> path=stackalloc Vector2[n];
        for(int i=0;i<n;i++){
            float f=i/(n-1f),b=1-f;
            path[i]=at*(b*b*b)+control1*(3*b*b*f)+control2*(3*f*f*b)+tail*(f*f*f);
        }
        TideFX.Trail(path,width,dye,alpha,scroll,burn);
    }
    static void Rill(Vector2 at,float start,float sweep,float radius,float outer,
        float flat,float width,Spectrum dye,float alpha,float scroll,float burn=0,float roll=0)
    {
        if(alpha<.018f||burn>=1||width<1)return;
        const int n=22;
        Span<Vector2> path=stackalloc Vector2[n];
        float x=Cos(roll),y=Sin(roll);
        for(int i=0;i<n;i++){
            float f=i/(n-1f),angle=start+sweep*f;
            float r=(radius+(outer-radius)*f)*(1+.038f*Sin(f*8+scroll*3.47f)+.018f*Cos(angle*7+scroll));
            var v=X(Cos(angle)*r,Sin(angle)*r*flat);
            path[i]=at+X(v.X*x-v.Y*y,v.X*y+v.Y*x);
        }
        TideFX.Trail(path,width,dye,alpha,scroll,burn);
    }
    static void Flare(Vector2 where,float a,float length,Spectrum c,float power,float flow=0)
    {
        if(power<.02f)return;
        float v=Room(where)*power*Glass.Flash;
        TideFX.Stamp(Sigil.SharpSpark,where,X(length,length*.33f),a,c,v,flow);
        if(length>35&&!Glass.Quiet)
            TideFX.Stamp(Sigil.SoftGlow,where,X(length*.88f,length*.78f),a,c,v*.48f,flow);
    }
    static void Peak(Vector2 at,int age,Spectrum dye,float diameter,float strength=1,int frames=3)
    {
        if((uint)age>=(uint)frames)return;
        TideFX.Flash(at,diameter,dye,age,strength*Room(at));
    }
}

