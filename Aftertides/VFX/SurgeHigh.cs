using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

// All strokes sample actual paths. Colour and emissive material are resolved
// by the existing two-pass bed/fire shader, never by restarting SpriteBatch.
internal static partial class Surge
{
    static Sigil Scrollwork(int id)=>id switch{
        5=>Sigil.Crestveil,6=>Sigil.Rackstay,7=>Sigil.Graftseal,8=>Sigil.Umbrastake,_=>Sigil.Portico
    };
    static Sigil Scar(int id)=>id switch{
        5=>Sigil.Boreal,6=>Sigil.Remontoire,7=>Sigil.Calyx,8=>Sigil.SunTalon,_=>Sigil.Viaduct
    };
    static Sigil Chips(int id)=>id switch {
        5=>Sigil.Shard,6=>Sigil.SharpSpark,7=>Sigil.Petal,8=>Sigil.Furnace,_=>Sigil.Foam
    };
    static float FallOf(int id)=>id switch {5=>.13f,6=>.19f,7=>.046f,8=>-.044f,_=>.16f};
    static Vector2 HighRefuge=>
        (uint)Main.myPlayer<Main.maxPlayers&&Main.player[Main.myPlayer] is {active:true} q?
            q.Center-Main.screenPosition:new(-4096,-4096);

    // A pearl's approach uses the same parameterisation as its eventual
    // motion. Even before the brass tooth has rotated to its home, the
    // departure notch and the lane itself are already locked.
    internal static void Unfurl(Projectile projectile,int id,HighPitch h,int left,int warn)
    {
        Vector2 at=projectile.Center-Main.screenPosition;
        var origin=h.Home-Main.screenPosition;
        if(!Near(at,780)&&!Near(origin,800))return;
        var c=Voices[id];var wash=Forecast(c);
        float u=Unit(1-(left-1f)/warn),pull=EaseInCubic(u),born=EaseOutExpo(u*2.83f);
        int key=NoteKey(projectile,97);
        float roll=(warn-left)*.034f+R(key);
        bool quiet=Glass.Quiet;
        bool leaf=h.Leaf,branch=h.FromBranch(warn);
        float aperture=Room(at,63);
        var d=(h.At(1)-h.Home).SafeNormalize(Vector2.UnitY);
        var rib=N(d);
        // A narrow, hollow casing: no exposed white head until release.
        float cap=born*(.85f+.15f*pull)*(.27f+.73f*aperture);
        float size=(id==6?34:id==9?36:h.Bud?49:32)*(1.13f-.35f*pull);
        float spin=h.Wheel?roll*1.81f:d.ToRotation()+(1-pull)*.31f;
        if(id==7)spin+=PI*.5f;
        if(!branch){
            TideFX.Stamp(Sigil.SmokePuff,at,X(size*1.24f,size*.85f),spin,c,.44f*cap,roll);
            TideFX.Stamp(leaf?Sigil.Sepal:Scar(id),at,X(size,size*(id==9?.70f:.93f)),spin,wash,cap,-roll,.05f*(1-pull));
        }
        if(h.Wheel&&Vector2.DistanceSquared(at,origin)>15){
            Span<Vector2> windup=stackalloc Vector2[9];
            for(int j=0;j<windup.Length;j++){
                int ago=left*j/8;
                windup[j]=h.Before(ago,warn)-Main.screenPosition;
            }
            TideFX.Trail(windup,7+3*pull,wash,cap*.49f,-roll*.41f,.06f,false,HighRefuge,64);
        }

        // The more crowded the roster, the less each etching asks from
        // the background. The moving ribs are inside its real corridor.
        Span<Vector2> arc=stackalloc Vector2[15];
        float far=h.Wheel?.61f:(h.Bud||id==9)?.94f:id==8?.88f:.83f;
        float portion=far*(.67f+.33f*born);
        for(int j=0;j<arc.Length;j++)
            arc[j]=h.At(h.Span*portion*j/(arc.Length-1))-Main.screenPosition;
        float fill=born*(id==6?.28f:leaf?.28f:id==8?.45f:.39f)*(.84f+.51f*pull);
        float wide=(id==9?32:id==8?39:h.Bud?42:32)*(1.05f-.32f*pull);
        TideFX.Warp(Scrollwork(id),arc,wide,wash,fill,roll*.62f,.077f*(1-pull),
            refuge:HighRefuge,radius:72,landscape:true,glint:.25f+.76f*u,flex:.16f);
        if(!quiet)
            TideFX.Trail(arc,6+4*(1-pull),wash,.53f*fill,-roll*.36f,.09f,false,HighRefuge,71);
        // All cues remain, including low-flash mode. Only their emissions
        // and optional secondary wakes change.
        if(left<=3){
            var slit=branch?origin+d*10:origin;
            Peak(slit,3-left,c,branch?23:29,branch?.56f:.76f);
            if(left==3)TideFX.Spray(key+1,slit,d*1.65f+rib*S(key),Chips(id),c,quiet?1:3,2.6f,16,5.7f,FallOf(id));
        }
    }

    internal static void Unbind(Projectile p,int id,HighPitch h,int age)
    {
        var where=p.Center-Main.screenPosition;
        if(!Near(where))return;
        var d=(h.At(h.Span)-h.At(h.Span-1)).SafeNormalize(Vector2.UnitY);
        float u=EaseOutExpo(age/7f),ash=EaseInOutQuint(age/5f);
        var full=Voices[id];var c=Forecast(full);
        if(age==1)TideFX.Spray(NoteKey(p,98),where,d*1.77f,Chips(id),full,4,3.1f,16,6.4f,FallOf(id));
        var point=where+d*u*8;
        TideFX.Stamp(Scar(id),point,X(18+19*u,20-8*u),d.ToRotation()+.37f*u,c,.54f*Room(point),-.109f*age,ash);
        if(!Glass.Quiet)
            TideFX.Stamp(Chips(id),point-N(d)*u*6,X(9+7*u,18),d.ToRotation()-.83f*u,c,.52f*Room(point),.11f*age,ash);
    }

    readonly partial struct Rig
    {
        internal void HighPass(TideLord lord)
        {
            if(t<=0||away||o<.02f)return;
            var m=HighTime.Read(id,phase,t);
            UpperGallery();
            if(m.Act==1&&lord.StepReply.In(m))DuetSign(m,lord.StepReply);
            var run=HighRun.For(m);
            if(!run.Exists||m.Age<run.First||m.Age>=run.End+9)return;
            float span=lord.Keel;
            int age=m.Age-run.Go;
            var pale=Forecast(c);
            float pull=EaseInCubic((m.Age-run.First+1f)/(run.Go-run.First));
            float body=EaseOutExpo((m.Age-run.First+1f)/14);
            if(age<0){
                Span<Vector2> mid=stackalloc Vector2[33];
                Span<Vector2> high=stackalloc Vector2[33];
                Span<Vector2> low=stackalloc Vector2[33];
                float curve=1.14f-.14f*pull;
                for(int i=0;i<mid.Length;i++){
                    float q=i/(float)(mid.Length-1);
                    Vector2 where=mark+run.At(q);
                    var d=(run.At(q+.015f)-run.At(q-.015f)).SafeNormalize(Vector2.UnitX);
                    var rib=N(d)*span;
                    mid[i]=where;
                    high[i]=where+rib*curve;
                    low[i]=where-rib*curve;
                }
                var opacity=body*o*(.71f+.28f*pull);
                float sweep=Fract((m.Age-run.First)/31f);
                // One engraved directional panel with separated lips. The
                // last three frames converge on the actual hit diameter.
                TideFX.Warp(Scrollwork(id),mid,span*1.99f,pale,.91f*opacity,wind*.46f,
                    .068f*(1-pull),flipX:run.Sign>0,refuge:HighRefuge,radius:64,landscape:true,glint:sweep,flex:.09f);
                TideFX.Trail(high,14+8*pull,c,.73f*opacity,wind,.062f,false,HighRefuge,62);
                TideFX.Trail(low,17+6*pull,c,.72f*opacity,-wind*.81f,.053f,false,HighRefuge,62);
                int k=Math.Clamp((int)Round(32*sweep),1,31);
                var v=(mid[k+1]-mid[k-1]).SafeNormalize(Vector2.UnitX);
                TideFX.Stamp(Scar(id),high[k],X(50,27),v.ToRotation(),pale,opacity*Room(high[k]),wind);
                if(!quiet)TideFX.Stamp(Scar(id),low[k],X(37,24),v.ToRotation()-.3f,pale,
                    .79f*opacity*Room(low[k]),-wind);
                if(age>=-3){
                    Peak(mid[0],3+age,c,span*1.98f,.90f*o);
                    Scatter(1749,mid[0],(mid[1]-mid[0])*.066f,Chips(id),c,8,4,18,8,FallOf(id),3+age);
                }
                return;
            }
            if(age<3&&dash){
                Peak(mark+run.From,age,c,span*2.8f,o);
                Scatter(1750,mark+run.From,-actor.velocity*.22f,Chips(id),c,15,6.1f,24,11,FallOf(id),age);
            }
            // Wake: only points already traversed. No collision after End.
            float soot=EaseInOutQuint((age-run.Count+1)/10f);
            int step=Math.Min(age+1,run.Count);
            if(step<2)return;
            Span<Vector2> wake=stackalloc Vector2[18];
            int steps=Math.Min(step,17);
            for(int k=0;k<=steps;k++)wake[k]=mark+run.At((step-k)/(float)run.Count);
            float power=EaseOutExpo(step/16f)*o;
            var section=wake[..(steps+1)];
            TideFX.Trail(section,span*(1.31f+.37f*soot),c,.44f*power,-wind,.06f+.94f*soot,false,HighRefuge,84);
            TideFX.Warp(Scrollwork(id),section,span*(1.36f-.31f*soot),c,.64f*power,wind*1.38f,
                soot,reversed:true,flipX:run.Sign<0,refuge:HighRefuge,radius:93,landscape:true,glint:Fract(age*.066f),flex:.20f);
        }

        // Invitations are carved with the same vocabulary, but sit upright
        // on the ground and carry a hollow paired mark instead of a travelling
        // luminous core. The target's physical response changes the press.
        void DuetSign(HighTime m,HighReply a)
        {
            int since=a.Won?m.Age-a.WonAt:-1;
            if((!a.Won&&m.Age>=m.AnswerBy+10)||since>=25)return;
            float lift=EaseOutExpo((m.Age+1)/15f);
            float leave=EaseInOutQuint(a.Won?since/25f:(m.Age-m.AnswerBy)/10f);
            float pulse=.5f+.5f*Sin(m.Age*.17f);
            var ink=Forecast(c);
            var where=a.Origin-camera;
            var chosen=a.Where(m)-camera;
            if(!Near(where,260))return;
            var cap=lift*(.89f+.1f*pulse)*o;
            float grow=EaseOutExpo((since+1)/19f);
            float size=id==9?69:62;
            float lean=0;
            Sigil sign;
            switch(id){
                case 5:
                    sign=Sigil.ChoirPrint;
                    lean=.11f*Sin(beat);
                    if(!a.Won){
                        float q=Fract(m.Age*.026f);
                        var hinge=where+X(0,9-58*Sin(PI*q));
                        TideFX.Stamp(Sigil.Boreal,hinge+X(24*a.Side,0),X(26,41),-.55f+q,c,.68f*cap,wind,leave);
                    }
                    break;
                case 6:
                    sign=Sigil.Remontoire;
                    lean=wind*a.Side*(a.Stage==0?1:-1);
                    if(!a.Won){
                        var pivot=where+X((a.Stage==0?0:67)*a.Side,22);
                        TideFX.Stamp(Sigil.Rackstay,pivot+X((a.Stage==0?1:-1)*a.Side*39,0),
                            X(82,29),0,c,.82f*cap,wind,leave,false,(a.Stage!=0)==(a.Side>0));
                    }
                    break;
                case 7:
                    sign=Sigil.ChoirPod;
                    if(!a.Won){
                        for(int j=-1;j<=1;j+=2){
                            var point=where+X(j*74,1);
                            float opening=a.Stage==j?EaseOutBack(a.Progress/12f):.09f*pulse;
                            TideFX.Stamp(Sigil.Calyx,point,X(46+14*opening,50+24*opening),
                                j*(.37f-.24f*opening),ink,cap,-j*wind,leave);
                            TideFX.Stamp(Sigil.Mangrove,point+X(0,23),X(52,21+12*opening),
                                .13f*j,c,.79f*cap,wind,leave);
                        }
                        if(a.Stage==0)return;
                        size=26+11*a.Progress/12f;
                    }
                    break;
                case 8:
                    sign=Sigil.Meridian;
                    size=77;
                    lean=.21f*Sin(beat);
                    if(!a.Won){
                        TideFX.Stamp(Sigil.SmokePuff,chosen,X(81,72),lean,c,.8f*cap,wind,leave);
                        TideFX.Stamp(Sigil.Meridian,chosen,X(79,79),lean+PI-.45f+.45f*a.Progress/15f,
                            c,.76f*cap,-wind,leave);
                    }
                    break;
                default:
                    sign=Sigil.ChoirBeacon;
                    if(!a.Won){
                        var lintel=where+X(a.Side*91,0);
                        TideFX.Stamp(Sigil.Portico,lintel+X(0,9),X(161,52),0,ink,.78f*cap,wind,leave,false,a.Side<0);
                        var second=where+X(a.Side*(a.Stage==0?129:52),-1);
                        TideFX.Stamp(sign,second,X(31,43),-.05f,a.Stage==0?ink:c,.75f*cap,wind,leave);
                    }
                    break;
            }
            var pt=a.Won?a.Foot-camera:chosen;
            float scale=lift*(1+.26f*grow);
            TideFX.Stamp(sign,pt,X(size*(1+.059f*pulse),size)*scale,lean,
                a.Won?c:ink,cap,wind*.77f,leave);
            if(!a.Won)return;
            Peak(pt,since,c,79,o);
            Scatter(1751,pt,X(a.Answer*1.08f,-3.3f),Chips(id),c,13,4.2f,31,9,FallOf(id),since);
            for(int k=-1;k<=1;k+=2){
                float distance=k*(15+48*grow);
                var seal=pt+X(distance,-15*grow);
                TideFX.Stamp(Scrollwork(id),seal,X(51+49*grow,19+23*grow),-k*(.14f+.63f*grow),
                    c,cap*.89f,k*wind,leave,false,k<0);
            }
        }
    }
}
