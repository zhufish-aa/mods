using System;
using Terraria;
using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

public sealed partial class Echo
{
    bool DrawBroadside(Vector2 pos)
    {
        if(LowSheet.Read(Trait)==Broadside.Native)return false;
        var path=Score with { Home=home-Main.screenPosition };
        Surge.StormInk(Projectile,path,pos,Age,Clock);
        return true;
    }
}

internal static partial class Surge
{
    // The pale open shaft advances along the very same spline as the
    // cutting edge. Every barb has its own pickup, pin flash and release.
    static void BroadsideLead(Projectile note,LowPitch curve,int age,int clock)
    {
        int left=clock-age;
        int cue=curve.Id==2?21:24;
        if(left>cue)return;
        int seen=cue+1-left;
        var ink=Voices[curve.Id];var haze=Forecast(ink);
        float sweep=EaseOutExpo(seen/17f);
        float tension=EaseInCubic(seen/(float)cue);
        float flow=.058f*seen+R(NoteKey(note,0));
        float reach=sweep*(.86f+.13f*tension);
        Span<Vector2> edge=stackalloc Vector2[25];
        for(int i=0;i<edge.Length;i++){
            float t=i/24f;
            edge[i]=curve.At(reach*(1-t)*curve.Span);
        }
        var p=curve.Home;
        var d=curve.Tangent(0);
        float a=d.ToRotation();
        var head=p-d*(9+14*(1-tension));
        var pick=curve.At(curve.Span*(.096f+.079f*sweep));
        float shaft=curve.Id==2?19:22;
        TideFX.Wisp(edge,shaft*(1.12f-.24f*tension),haze,
            (.39f+.4f*tension)*sweep,-flow,.16f-.1f*tension,shoulder:.19f);
        TideFX.Stamp(Sigil.SmokePuff,head,X(81,57),a,ink,.75f*sweep,-flow,.19f);
        var crest=curve.Id switch{0=>Sigil.Crest,1=>Sigil.Wick,3=>Sigil.Crazing,4=>Sigil.Furnace,_=>Sigil.Leeward};
        TideFX.Infuse(crest,head,X(38,34)*(1.1f-.26f*tension),a+.76f+.16f*Sin(3*flow),
            haze,.9f*sweep,seen,.27f-.15f*tension,false,.92f,Current.Vein);
        Notice(p,3-left,ink,34,.92f,a);
        Notice(pick,3-left,Brass,26,.79f,curve.Tangent(.16f*curve.Span).ToRotation());
        if(left<=3)TideFX.Spray(NoteKey(note,822),p,-d*2,Grain(curve.Id),haze,3,2.5f,14,9,.05f);
    }

    internal static void StormInk(Projectile note,LowPitch curve,Vector2 p,int age,int clock)
    {
        if(age<clock){BroadsideLead(note,curve,age,clock);return;}
        int live=age-clock;
        if(!Near(p,192))return;
        var hue=Voices[curve.Id];
        float open=EaseOutExpo((live+1)/9f);
        float melt=EaseInOutQuint(1-note.timeLeft/12f);
        float flow=.076f*age+R(NoteKey(note,0));
        float energy=1-.26f*melt;
        var d=note.velocity.SafeNormalize(curve.Tangent(live+1));
        var n=N(d);float angle=d.ToRotation();
        // Draw from exact history, taper only the back. The contact point
        // stays on the most recently integrated world-space blade position.
        Span<Vector2> path=stackalloc Vector2[10];
        int amount=Travel(note,note.oldPos,Main.screenPosition,path,Math.Min(8,live+1));
        amount=Behind(path,amount,4);
        if(amount>1){
            TideFX.Trail(path[..amount],(16+10*open)*energy,hue,.94f,-flow,.68f*melt);
        }
        var root=curve.Home;
        if(live<13){
            float lift=EaseOutExpo((live+1)/12f);
            float burn=EaseInOutQuint((live+1)/13f);
            float roll=angle-.42f+.7f*lift;
            TideFX.Stamp(Sigil.TornRing,root,X(84,114)*lift,roll,hue,.84f,-flow,burn,true);
            Peak(root,live,hue,73,.98f,3);
            if(live<3)TideFX.Spray(NoteKey(note,824),root,d*4.21f,Grain(curve.Id),hue,5,4.1f,21,12,.091f);
        }
        float drift=Sin(flow*3.1f);
        float face=curve.Arc is Broadside.Downwash or Broadside.SicklePort or Broadside.TailStarboard?-1:1;
        float scale=(.59f+.41f*open)*energy;
        if(curve.Id==0){
            bool fold=curve.Arc is Broadside.BellFoam or Broadside.BellPearl;
            var surf=Tint(hue,Brass,fold?.63f:.18f);
            var wash=p-d*(17+10*open)+n*(5*drift);
            var pearl=p+d*3;
            TideFX.Infuse(fold?Sigil.Foam:Sigil.Crest,wash,X(51,36)*scale,
                angle+.18f*drift,hue,.94f,age,.11f+.4f*melt,false,.97f,Current.Breaker);
            TideFX.Stamp(Sigil.TornRing,p-d*3,X(36,25)*scale,angle+.48f*drift,
                surf,.86f,flow,.062f+.29f*melt,true);
            TideFX.Stamp(Sigil.ImpactStar,pearl,X(26,19)*scale,angle-.12f,surf,1,flow);
            if(Mod(live+note.identity,12)<3)
                TideFX.Spray(NoteKey(note,830),wash,-d*2.8f+n*drift,Sigil.Foam,hue,3,2.6f,17,10,.14f);
            return;
        }
        if(curve.Id==1){
            bool knot=curve.Arc is Broadside.KnottedRise or Broadside.KnottedFall;
            var candle=Tint(hue,Brass,knot?.68f:.22f);
            var flame=p-d*(2+3*drift);
            float roll=angle+PI*.5f+.12f*drift;
            var point=Ply(Sigil.Wick,flame,X(128,114),X(129,201),
                X(69,61)*scale,roll,false,candle,1,age,.86f,.47f*melt,Current.Fall);
            var lower=p-d*13+n*(7+4*drift);
            TideFX.Infuse(Sigil.Petal,lower,X(26,41)*scale,angle+.96f,
                hue,.89f,age+8,.11f+.32f*melt,true,.82f,Current.Fall);
            TideFX.Stamp(Sigil.ImpactStar,p,X(28,19)*scale,angle,candle,.96f,-flow);
            if(Mod(live+note.identity,15)<3)
                TideFX.Spray(NoteKey(note,833),point,n*(drift*2.2f)-d*1.7f,Sigil.Petal,hue,3,2.1f,21,10,.085f);
            return;
        }
        if(curve.Id==3){
            bool splinter=curve.Arc is Broadside.SpallHigh or Broadside.SpallLow;
            var gold=Tint(hue,Brass,splinter?.7f:.23f);
            var lip=p+d*6;
            float turn=angle+1.07f+.13f*drift;
            var foot=Ply(Sigil.Crazing,lip,X(178,56),X(117,202),
                X(31,44)*scale,turn,false,hue,1,age,.71f,.37f*melt,Current.Vein);
            var next=foot+d*6+n*8*drift;
            TideFX.Stamp(Sigil.Shard,next,X(24,31)*scale,turn+.26f*drift,gold,.94f,flow,.12f+.46f*melt);
            TideFX.Stamp(Sigil.SharpSpark,p,X(34,12)*scale,angle,gold,1,-flow);
            if(Mod(live+note.identity,14)<3)
                TideFX.Spray(NoteKey(note,835),foot,n*drift-d*1.3f,Sigil.Shard,gold,2,2.16f,16,10,.079f);
            return;
        }
        if(curve.Id==4){
            bool heavy=curve.Arc is Broadside.FaultFore or Broadside.FaultAft;
            bool steam=curve.Arc is Broadside.ChimneyEast or Broadside.ChimneyWest;
            float pitch=angle+.31f+.17f*drift;
            var fire=Tint(hue,Brass,steam?.69f:.29f);
            var rock=Ply(Sigil.Furnace,p+d*5,X(207,91),X(61,143),
                X(heavy?66:52,steam?52:39)*scale,pitch,false,fire,1,age,.98f,.36f*melt,Current.Spill);
            TideFX.Stamp(Sigil.Shard,p-d*5,X(heavy?31:24,heavy?33:23)*scale,
                pitch+1.12f+drift*.4f,hue,.94f,-flow,.19f*melt);
            TideFX.Stamp(Sigil.ImpactStar,p,X(37,20)*scale,angle,Brass,.98f,flow);
            if(Mod(live+note.identity,13)<3)
                TideFX.Spray(NoteKey(note,839),rock,n*(2.7f*drift)-d*3.4f,
                    heavy?Sigil.Shard:Sigil.SharpSpark,fire,3,2.72f,17,11,.22f);
            return;
        }
        var tip=p+d*5;
        // Keep the sharp point on the head while the plume and streamers
        // curl in the slipstream. The mirrored wing changes bend, not aim.
        Ply(Sigil.Leeward,tip,X(192,52),X(47,197),X(35,34)*scale,
            angle+.77f+.091f*drift,false,hue,1f,age,.97f,.54f*melt);
        var brush=p-d*(18+6*open)+n*face*(5+drift*3);
        TideFX.Infuse(Sigil.Feather,brush,X(20,33)*scale,angle+.73f+face*(.16f+.16f*drift),
            hue,.94f,age+11,.06f+.42f*melt,false,.77f,Current.Vein);
        TideFX.Stamp(Sigil.SharpSpark,p,X(31,13)*scale,angle,hue,1,flow);
        if(Mod(live+note.identity,16)<3&&!Glass.Quiet)
            TideFX.Spray(NoteKey(note,826),brush,n*(face*1.96f)-d*1.1f,Sigil.Feather,hue,2,2.2f,15,9,.07f);
    }
}
