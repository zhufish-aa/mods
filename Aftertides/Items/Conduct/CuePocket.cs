using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// A spatial carve-out, entirely cosmetic. Only opted-in player submissions read it.
// Coordinates are the same absolute pre-game-view screen space used by Surge.Rig.
internal static class CuePocket
{
    static readonly ScreenFrieze field=new();
    static uint tick;
    static int width,height;
    static Vector2 camera;
    static double clock;
    static bool ready,live;
    static TideLord witness;
    internal static bool HasWitness=>witness?.NPC is { active:true, life:>0 } actor&&actor.ModNPC==witness;
    internal static void Reset(){ready=live=false;witness=null;}
    static bool SameView()=>ready&&tick==Main.GameUpdateCount&&clock==Main.timeForVisualEffects&&
        width==Main.screenWidth&&height==Main.screenHeight&&camera==Main.screenPosition;
    internal static bool Current=>live&&SameView();
    internal static void Collect(){
        if(SameView())return;
        ready=true;live=false;witness=null;tick=Main.GameUpdateCount;clock=Main.timeForVisualEffects;
        width=Main.screenWidth;height=Main.screenHeight;camera=Main.screenPosition;
        if(width<1||height<1||width>16384||height>16384)return;
        foreach(var npc in Main.ActiveNPCs){
            if(npc.ModNPC is not TideLord lord||npc.IsABestiaryIconDummy||npc.Opacity<.015f||
                (uint)lord.Index>=Atlas.Count||npc.life<=0)continue;
            if(!live){field.Clear(width,height);live=true;witness=lord;}
            if (lord.HasStorm) { lord.Storm.Protect(camera); continue; }
            Surge.PinCues(lord,camera);
            if(lord.Index==12)lord.PinSwim(camera);
        }
        if(!live)return;
        foreach(var p in Main.ActiveProjectiles){
            if (p.ModProjectile is StormHazard energy) energy.Protect(camera);
            else if(p.ModProjectile is Echo echo)echo.PinCue(camera);
            else if(p.ModProjectile is CantataNote ch)ch.Protect(camera);
        }
        if(field.Blank)live=false;
    }
    internal static void Guard(Vector2 a,Vector2 b,float radius,float power)
        =>field.Stroke(a.X,a.Y,b.X,b.Y,radius,power);
    internal static void Eye(Vector2 a,float radius,float power)=>Guard(a,a,radius,power);
    // The nearest approved client's draw scope calls Collect; no point has a scene scan.
    internal static float Amount(Vector2 q)=>live?field.Read(q.X,q.Y):0;
    internal static float Amount(Vector3 q)=>live?field.Read(q.X,q.Y):0;
    internal static float Body(Vector2 q)=>1-.76f*Amount(q);
    internal static int Loose(Vector2 q,int total)=>total<2?total:Math.Max(1,(int)(total*(1-.82f*Amount(q))+.5f));
}

public sealed partial class Echo
{
    internal void PinCue(Vector2 camera){
        if(!started||(uint)index>=Atlas.Count||(uint)Owner>=Main.maxNPCs||
            !Main.npc[Owner].active||Main.npc[Owner].ModNPC is not TideLord lord||lord.Index!=index)return;
        var q=Projectile.Center-camera;
        if(Laser){
            var d=Bearing().ToRotationVector2();
            CuePocket.Guard(q,q+d*1270,22,Age>=Clock?.98f:.86f);
            CuePocket.Eye(q,35,.92f);
        }else if(Kind==EchoMode.Tell){
            var u=Projectile.velocity.SafeNormalize(Vector2.UnitX);
            var n=new Vector2(-u.Y,u.X)*lord.Keel;
            var end=q+u*lord.ForecastLength;
            CuePocket.Guard(q+n,end+n,23,.89f);
            CuePocket.Guard(q-n,end-n,23,.89f);
        }else if(Kind==EchoMode.Lance&&Age<Clock){
            var prev=q;
            if(Pitched&&index==4){
                Surge.PinFlue(Projectile,q,shot,Age,Clock);
            }else if(Pitched){
                var route=Score;
                prev=route.At(0)-camera;
                for(int i=1;i<=12;i++){
                    var at=route.At(route.Span*(i/12f))-camera;
                    CuePocket.Guard(prev,at,21,.82f);prev=at;
                }
            }else if(HighVoice){
                var route=HighLine;
                prev=route.At(0)-camera;
                for(int i=1;i<=12;i++){
                    var at=route.At(route.Span*(i/12f))-camera;
                    CuePocket.Guard(prev,at,21,.82f);prev=at;
                }
            }else CuePocket.Guard(q,q+shot*Min(140,Clock-Age),22,.78f);
        }else{
            var v=Projectile.velocity;
            bool muted=Quiet;
            var w=Min(12,(float)Projectile.width*.36f);
            CuePocket.Guard(q-v*1.8f,q+v*.5f,16+w,muted?.66f:.98f);
        }
    }
}

internal static partial class Surge
{
    // Echo.PreDraw calls FlueLead with a screen-local home. Framing uses
    // the same leading edge that has already grown into view, no unseen trail.
    internal static void PinFlue(Projectile note,Vector2 origin,Vector2 shot,int age,int delay){
        if(delay<=0)return;
        var course=new LowPitch(4,origin,shot,LowPitch.ScoreLength(4,note.ai[2]));
        float lift=EaseOutExpo(age/16f),drop=EaseInCubic(age/(float)delay);
        float rho=age*.056f+R(NoteKey(note,1))*1.32f;
        float end=course.Span*(.88f+.12f*drop)*lift;
        var axis=course.Tangent(0);
        var lip=origin-axis*(12+7*(1-drop));
        CuePocket.Guard(lip,origin+axis*14,32,.94f*lift);
        var prev=course.At(end);
        for(int j=1;j<=22;j++){
            float u=j/22f,sample=(1-u)*end;
            float tilt=(1-drop)*Sin(PI*u)*(4+5*Sin(9*u+rho*2));
            var next=course.At(sample)+N(course.Tangent(sample))*tilt;
            CuePocket.Guard(prev,next,28-3*drop,(.91f+.07f*drop)*lift);
            prev=next;
        }
    }
    internal static void PinCues(TideLord lord,Vector2 camera){
        var rig=new Rig(lord,camera,Ink.Art("Boss/"+Atlas.Data[lord.Index].Key).Width);
        if(!rig.away)rig.PinCues(lord);
    }
    readonly partial struct Rig
    {
        // Never use the actor hit rectangle as a catch-all mask. Local(), through A(),
        // accounts for actor mirroring, lift, animation cel, recoil, tilt and scale.
        internal void PinCues(TideLord lord){
            float amount=lord.Bill.Arrest?.95f:lord.Bill.Open?.49f:t<0&&phase>0?.87f:.75f;
            float scale=Math.Clamp(r*.34f,22,44);
            if(id==4){BellowsWindow(lord);return;}
            if(id==7)MangroveEyes();
            else if(id==18){
                CuePocket.Eye(Rad(cycle-2.73f+2.26f,.33f),scale,amount);
                CuePocket.Eye(Rad(cycle+.15f+2.26f,.33f),scale,amount);
            }else{
                var socket=id switch {
                    0=>A(-.76f,-.10f+.042f*Sin(cycle)),
                    1=>A(-.506f+.077f*Cos(cycle+3.07f),.508f+.054f*Cos(cycle-1.52f)),
                    2=>A(-.673f+.05f*Cos(cycle+1.09f),.079f+.065f*Cos(cycle+1.37f)),
                    3=>A(-.117f,-.179f),
                    5=>A(-.548f,-.083f),
                    6=>A(-.187f+.034f*Cos(cycle+3.1f),-.134f+.047f*Cos(cycle+.23f)),
                    8=>A(.034f,-.628f),
                    9=>A(-.952f,-.017f+.05f*Cos(cycle-1.27f)),
                    10=>A(.064f+.079f*Cos(cycle+1.57f),-.101f+.03f*Cos(cycle*2-3.12f)),
                    11=>(Mod(t,742)/48)%2==0?A(-.646f+.03f*Sin(cycle),-.05f+.062f*Sin(cycle)):
                        A(.669f+.036f*Sin(cycle),-.025f-.077f*Sin(cycle)),
                    12=>A(-.009f,-.009f),
                    13=>A(.03f,-.858f+.046f*Cos(2*cycle-2.66f)),
                    14=>A(-.057f,.121f),
                    15=>A(.011f,-.328f),
                    16=>A(.161f,-.045f-.02f*Sin(cycle)),
                    17=>A(.168f+.021f*Cos(cycle+1.5f),-.694f+.018f*Cos(cycle+2.94f)),
                    _=>A(.036f,-.384f)
                };
                CuePocket.Eye(socket,scale,amount);
            }
            if(id<5||id>9||t<=0)return;
            var m=HighTime.Read(id,phase,t);
            var run=HighRun.For(m);
            if(!run.Exists||m.Age<run.First||m.Age>=run.Go)return;
            for(int side=-1;side<=1;side+=2){
                var from=mark;
                for(int i=0;i<=24;i++){
                    float q=i/24f;
                    var d=(run.At(q+.015f)-run.At(q-.015f)).SafeNormalize(Vector2.UnitX);
                    var to=mark+run.At(q)+N(d)*(side*lord.Keel);
                    if(i>0)CuePocket.Guard(from,to,23,.84f);
                    from=to;
                }
            }
        }
        // Bright red eye clusters in the 16 actual RootOracle cels (166×166).
        // The gap between the eyes belongs to the mask, but not the tree crown.
        void MangroveEyes(){
            ReadOnlySpan<byte> ink=[
                76,64,83,64, 76,63,83,62, 76,62,83,61, 76,62,83,60,
                76,61,83,60, 76,62,83,60, 76,62,83,61, 76,63,83,62,
                76,64,83,64, 76,65,83,65, 76,66,84,65, 76,66,83,66,
                76,66,84,66, 76,66,83,66, 76,66,84,65, 76,65,83,65
            ];
            int at=((int)actor.frameCounter&15)<<2;
            const float unit=1f/(166*.42f);
            var a=A((ink[at]-83)*unit,(ink[at+1]-83)*unit);
            var b=A((ink[at+2]-83)*unit,(ink[at+3]-83)*unit);
            CuePocket.Guard(a,b,Math.Clamp(r*.255f,21,37),1);
            var lip=(a+b)*.5f+Local(.01f,.164f)*r;
            CuePocket.Guard((a+b)*.5f,lip,Math.Clamp(r*.191f,18,28),.87f);
        }
        // Coordinates of the iris on the 16 original 173 x 173 cels.
        // Rig.A converts back to the current view after flip, squash and tilt.
        // Sample the ACTUAL discrete cel, not the next fractional animation pose.
        Vector2 CalderaIris(){
            ReadOnlySpan<byte> ink=[
                64,50, 64,48, 63,46, 63,45, 61,45, 60,45, 59,46, 58,48,
                57,50, 58,53, 59,56, 60,57, 62,57, 63,56, 64,54, 64,52
            ];
            int at=((int)actor.frameCounter&15)<<1;
            const float unit=1f/(173*.42f);
            return A((ink[at]-86)*unit,(ink[at+1]-86)*unit);
        }
        void BellowsWindow(TideLord lord){
            // Same sockets as SurgeShore; the Ember projectile starts at p, not the jaw.
            var jaw=A(-.961f+.051f*Cos(cycle+.8f),-.186f+.091f*Cos(cycle-.11f));
            var throat=A(-.479f+.049f*Cos(cycle+2.64f),-.114f+.048f*Cos(cycle-.14f));
            var brow=A(-.726f+.042f*Cos(cycle+.8f),-.349f+.071f*Cos(cycle-.11f));
            var iris=CalderaIris();
            var lip=iris+Local(-.185f,.125f)*r;
            CuePocket.Guard(iris,lip,Math.Clamp(r*.32f,28,44),1f);
            CuePocket.Guard(lip,throat,Math.Clamp(r*.29f,24,38),.98f);
            CuePocket.Guard(jaw,throat,Math.Clamp(r*.40f,32,60),.99f);
            CuePocket.Guard(brow,jaw,Math.Clamp(r*.31f,27,54),.98f);
            if(t<0||dash)return;
            int turn=Mod(t,648);
            if(turn is >=241 and <=342){
                // During the active blast the ignition sits at the sternum.
                // This is not an extra hit area; it protects only the seed
                // beneath the short, already-visible tongue and its inhalation.
                float breathe=EaseOutExpo((turn-240)/12f)*(1-EaseInOutQuint((turn-339)/4f));
                CuePocket.Eye(p,Math.Clamp(r*.28f,27,38),.83f*breathe);
                for(int left=20;left>0;left--){
                    var hit=new BellowsPitch(turn+left,phase,Main.expertMode);
                    if(!hit.Live)continue;
                    int age=BellowsPitch.Forecast-left;
                    float grow=EaseOutExpo((age+1)/16f),press=EaseInCubic((age+1)/20f);
                    var axis=U(hit.Angle);
                    var normal=N(axis)*(hit.Echo?-1:1);
                    var root=p+hit.Stream*BellowsPitch.Distance(5);
                    var end=p+hit.Stream*BellowsPitch.Distance(BellowsPitch.Span);
                    var moving=Vector2.Lerp(root,end,grow);
                    float phaseTick=.093f*age+hit.Rank*.252f;
                    float plume=(1-press)*(19+9*Sin(2.8f*phaseTick));
                    var first=Vector2.Lerp(root,moving,.24f)+normal*plume;
                    var last=Vector2.Lerp(root,moving,.82f)-normal*(plume*.52f);
                    var a=root;
                    for(int j=1;j<=6;j++){
                        float u=j/6f,v=1-u;
                        var b=root*(v*v*v)+first*(3*u*v*v)+last*(3*u*u*v)+moving*(u*u*u);
                        CuePocket.Guard(a,b,hit.Echo?18:21,.72f+.24f*press);a=b;
                    }
                    CuePocket.Eye(root,30,.98f);
                    if(left<=3)CuePocket.Eye(p+axis*91,23,.96f);
                }
            }
            var course=new FurnaceRun(t,phase,mark);
            if(!course.Armed)return;
            int frame=turn-course.Warn;
            float inhale=EaseInCubic((frame+1)/24f);
            float lead=EaseOutExpo((frame+1)/14f);
            for(int bank=-1;bank<=1;bank+=2){
                float seed=frame*.074f+.61f*bank;
                var a=mark;
                for(int j=0;j<=24;j++){
                    float u=j/24f;
                    float step=course.Count*(1-u)*lead;
                    var axis=(course.At(step+.63f)-course.At(step-.63f)).SafeNormalize(-Vector2.UnitY);
                    float bulge=(1-inhale)*(17+7*Sin(8*u+seed)+1.68f*Sin(2*seed))*Sin(PI*u);
                    var b=course.At(step)+N(axis)*(bank*(lord.Keel+bulge));
                    if(j>0)CuePocket.Guard(a,b,27,.95f);
                    a=b;
                }
            }
        }
    }
}

internal static partial class TideFX
{
    // Wrap the selected player's current submission only: no follower-wide or
    // global gain. A scope contains no heap allocation and never opens a batch.
    internal readonly ref struct Courtesy
    {
        readonly int from;
        readonly uint at;
        readonly bool impact;
        internal Courtesy(bool active,bool impact=false){
            this.impact=impact;
            at=Main.GameUpdateCount;
            from=active&&tick==at?top:0;
            if(active)CuePocket.Collect();
            if(!active||!CuePocket.Current)from=-1;
        }
        public void Dispose(){
            if(from<0||tick!=at||at!=Main.GameUpdateCount||!CuePocket.Current)return;
            for(int i=from;i<top;i++){
                ref readonly var d=ref entries[i];
                int start=d.head,n=d.count;
                if(n<3)continue;
                if(d.flow.W==1&&d.shape==Sigil.NoiseRibbon){
                    // The white core rides midway between strip vertices; protect
                    // it even where it lands between two points of a fat trail.
                    for(int j=start;j+1<start+n;j+=2){
                        var a=page[j].Position;var b=page[j+1].Position;
                        var c=(a+b)*.5f;
                        float m=CuePocket.Amount(c);
                        Fade(j,Max(CuePocket.Amount(a),m));
                        Fade(j+1,Max(CuePocket.Amount(b),m));
                    }
                }else if(n==4){
                    var center=(page[start].Position+page[start+3].Position)*.5f;
                    float m=CuePocket.Amount(center);
                    if(impact){
                        // Also test halfway from the centre to the rim. A turning
                        // spark can otherwise sit directly on an enemy forecast
                        // even when all four corners are quiet.
                        for(int z=0;z<4;z++){
                            int neighbor=z switch{0=>1,1=>3,2=>0,_=>2};
                            var middle=(page[start+z].Position+page[start+neighbor].Position)*.5f;
                            m=Max(m,.79f*CuePocket.Amount(Vector3.Lerp(center,middle,.52f)));
                        }
                        // Only preserve the compact, true 4-tick impact cue. The
                        // delayed ring and overlapping foil are free to recede.
                    }
                    float limit=impact&&d.shape==Sigil.ImpactStar?.56f:1f;
                    for(int j=start;j<start+4;j++)Fade(j,Min(limit,Max(CuePocket.Amount(page[j].Position),m)));
                }else{
                    // Bent lattice: sample each real vertex (including bridges).
                    for(int j=start;j<start+n;j++)Fade(j,CuePocket.Amount(page[j].Position));
                }
            }
        }
        static void Fade(int j,float cover){
            if(cover<=0)return;
            var tint=page[j].Color;
            tint.A=(byte)(tint.A*(1-.91f*cover)+.5f);
            page[j].Color=tint;
        }
    }
}
