using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    void TernPaint(Spectrum wind,Spectrum indigo){
        float coil=Charge(13),take=Crest(13),catching=Charge(36,9),haul=Crest(36);
        var d=(here-lastBody).SafeNormalize(Ray);
        var n=Normal(d);
        var tint=Age>=36?indigo:wind;
        Shade(At,77,48,tint,.57f*Sigh,Lean);
        Palm(Lean+side*(.11f*coil-.17f*haul),.1f*coil-.17f*take+.14f*catching-.18f*haul,d.X<0);
        var elbow=At-d*14;
        float wing=37+16*take+18*haul;
        Motif(Sigil.ChoirTern,elbow,wing+7,wing,d.ToRotation(),tint,.78f,false,Current.Vein,.78f);
        var foil=elbow-n*(19+9*Sin(Clock*.36f))-d*23;
        SweepInk(Sigil.Feather,elbow,foil,27,13*side,1.36f,wind,.57f);
        if(Age>=32){
            // Soft, slacking pennon at the real cleat. The hot path itself is
            // the swept bill and its regular continuous, curvature-aware wake.
            var pin=On(Prow);
            var direction=Sling?(SailEnd-SailBend).SafeNormalize(Tensile):Tensile;
            float close=Sling?FoldOut(32,6):FoldOut(43,12);
            if(Sling&&Age<=55){
                float crest=EaseOutExpo(U(Age,31,37))*FoldOut(46,9);
                var poise=On(OtherBank);
                var spring=(SailBend-OtherBank).SafeNormalize(Bridle);
                Shade(poise,82,42,indigo,.64f*crest,spring.ToRotation());
                var wingtip=poise+spring*(38+47*catching)-Y*(12*Sin(.21f*Age));
                SweepInk(Sigil.Feather,poise,wingtip,39,Bridle.X*21,1.17f,wind,.68f*crest,
                    Current.Breaker,spring.X<0);
                if(Age is >=36 and <=51){
                    var fold=At-d*20+n*(Bridle.X*12);
                    var pinion=SweepInk(Sigil.ChoirTern,elbow,fold-d*(15+31*haul),32,
                        Bridle.X*(10+15*haul),1.27f,indigo,.62f,Current.Spill,d.X<0);
                    Glitter(1673,pinion,-d*1.4f+Bridle*1.7f,Sigil.Feather,wind,2.1f,.04f);
                }
            }
            var flag=pin+direction*(51+41*catching);
            SweepInk(Sigil.ChoirTern,pin,flag,27,side*(17-11*haul),1.07f,indigo,.6f*close,Current.Fall);
            if(Hot)Glitter(1612,At+d*12,-d*2+n*side,Sigil.Feather,wind,2.6f,.04f);
        }
        Break(13,On(Prow-Ray*172),Ray,wind,Sigil.Feather,Sigil.Crest,61);
        Break(36,On(OtherBank),Sling?SailBend-OtherBank:-Ray,indigo,Sigil.Feather,Sigil.SlashArc,72);
    }
    void BeaconPaint(Spectrum lamp,Spectrum lens){
        var pivot=On(Perch);
        float prime=Charge(19,12),start=Crest(19),back=Crest(42);
        var tilt=Hot?(To-From).ToRotation()-PI*.5f:.19f*side*Sin(Clock*.19f);
        var active=Age>=42?lens:lamp;
        Shade(At,66,59,lamp,.6f*Sigh,tilt);
        Palm(Lean+.11f*side*start-.13f*side*back,.09f*prime-.13f*start+.1f*back,side<0);
        var lantern=At-Y*15-X*13;
        Motif(Sigil.ChoirBeacon,lantern,37+15*prime,59+7*start,tilt*.29f,lamp,.79f,
            side<0,Current.Vein,.27f);
        Break(19,pivot,Y,lamp,Sigil.SharpSpark,Sigil.Ghostlight);
        Break(42,pivot,Y,lens,Sigil.Shard,Sigil.Crest);
        if(feature==1&&Age<54){
            Motif(Sigil.Fissure,On(spur),47,21,.12f*side,lens,.43f*FoldOut(44,10),side<0,Current.Fall,.29f);
        }
        if(!Hot)return;
        // The beam dies where the overlap test stopped, not at an invented floor.
        // The high-velocity white seam is curved only INSIDE this opening.
        var barrel=On(From);var spot=On(To);
        var dir=(spot-barrel).SafeNormalize(Y);var n=Normal(dir);
        float scroll=Clock*.16f;
        float gate=Age<38?U(Age,18,22):U(Age,41,45);
        float close=Age<38?U(Age,35,38):U(Age,56,59);
        float glass=.36f+.64f*(EaseOutExpo(gate)*(1-EaseInCubic(close)));
        Span<Vector2> shell=stackalloc Vector2[11];
        for(int i=0;i<shell.Length;i++){
            float f=i/10f;
            shell[i]=Mix(spot,barrel,f)+n*(Breadth*.13f*Sin(PI*f)*Sin(8*f-scroll*1.4f));
        }
        float edge=.047f+.22f*(1-glass);
        // The sheath leans behind the sweep while the bright seam and the
        // damaging line both stop at the first actual wall.
        SweepInk(Sigil.ChoirKeel,barrel,spot,Breadth*1.72f,side*(Age<38?-6:6),1.37f,active,
            .61f*Force*glass,Current.Spill,Age>=42,0,edge);
        TideFX.Trail(shell,Breadth*.85f,active,.71f*Force*glass,scroll,edge,true);
        if(!Quiet)TideFX.Trail(shell,Breadth*.22f,lens,.75f*glass,-scroll*1.74f,.09f,true);
        SweepInk(Sigil.ChoirBeacon,barrel,barrel+dir*Min(36,(spot-barrel).Length()),34,
            8*side,.79f,active,.68f,Current.Spill);
        Motif(Sigil.ImpactStar,barrel,41+16*start,44+12*back,scroll*.81f,active,.74f,false,Current.Spill,.49f);
        Motif(grounded?Sigil.Fissure:Sigil.Ghostlight,spot,grounded?61:26,grounded?25:31,dir.ToRotation()+PI*.5f,
            active,grounded?.81f:.55f,side<0,Current.Spill,.49f);
        Glitter(1710,spot,-dir*(grounded?3:1),grounded?Sigil.Shard:Sigil.SharpSpark,active,
            grounded?3.4f:1.75f,grounded?.2f:.046f);
    }
    void TwinPaint(Spectrum day,Spectrum night){
        var narrows=On(Strait);
        float windup=Charge(14),white=Crest(14),black=Crest(42),coil=Charge(60,7);
        bool joined=Route==0;
        float whirl=joined?Crest(60):0;
        var d=Note>0?(To-From).SafeNormalize(X):Age>28?-X:X;
        var current=Age<42?day:night;
        float lag=10*Sin(Clock*.24f);
        Shade(At,84,47,current,.61f*Sigh,Lean);
        Palm(Lean+side*(.17f*white-.14f*black),.09f*windup-.19f*white+.14f*black-.16f*whirl,d.X<0);
        var overlap=At-d*(17+lag);
        var aft=overlap-d*(34+24*whirl)+Normal(d)*lag;
        Motif(Sigil.ChoirTwin,overlap,63+24*white,41+18*black,d.ToRotation(),current,.76f,
            false,Current.Breaker,.82f);
        var spine=Feather(overlap,aft,27,12*side,-16*side,current,.61f,Clock*.93f,Current.Fall);
        if(Hot)Glitter(1817,spine,-d*2-Y*.7f,Sigil.Foam,current,2.5f);
        float memory=U(Age,25,32)*FoldOut(41,15);
        if(memory>0){
            var resting=On(Dusk)+Y*lag;
            Motif(Sigil.Lunafish,resting,71,41,-.29f*side,night,.57f*memory,side>0,Current.Breaker,.78f,-.86f);
        }
        if(!joined&&Age>=signal&&Age<CrossingEnd+7){
            var shore=On(Inlet());
            var course=(Inlet()-Dusk).SafeNormalize(-X);
            float rise=EaseOutExpo(U(Age,signal-1,signal+10));
            float lose=EaseInOutQuint(U(Age,CrossingEnd-6,CrossingEnd+7));
            float opacity=rise*(1-lose);
            float slope=course.ToRotation()+.17f*Sin(Clock*.23f);
            Shade(shore,92,49,night,.51f*opacity,slope);
            Motif(Sigil.Lunafish,shore+Normal(course)*lag*.51f-course*(36-29*rise),44+27*rise,34+9*lose,
                slope,night,.61f*opacity,side<0,Current.Breaker,.67f,-1.24f,lose);
            if(feature==1&&Age<57){
                    float tuck=EaseInCubic(U(Age,44,49))*FoldOut(50,7);
                    float wing=SignOr(Vector2.Dot(Normal(course),tip-pick),side);
                    var fin=At+Normal(course)*(wing*12)-course*20;
                    Motif(Sigil.Lunafish,fin,49+13*tuck,22+14*tuck,slope+wing*(.41f+.26f*tuck),
                        day,tuck*.55f,wing<0,Current.Vein,.73f,-1.1f);
                    if(Age==48)Scatter(1873,fin,Normal(course)*wing*2.3f,Sigil.Foam,day,4,1.9f,.08f);
                }
                if(Age>41&&Age<CrossingEnd-4)Glitter(1875,shore,course*.72f,Sigil.Foam,night,1.3f);
        }
        if(joined&&Age>=43){
            float tide=FoldOut(65,12);
            float curl=side*(coil*.7f+whirl*1.22f);
            Shade(narrows,128,68,day,.42f*coil*tide,curl*.29f);
            Motif(Sigil.ChoirTwin,narrows-X*(43-27*whirl)-Y*lag,72+34*whirl,43+23*whirl,curl,
                day,.68f*coil*tide,side<0,Current.Breaker,.97f,1.27f);
            Motif(Sigil.TornRing,narrows,73+81*whirl,49+29*whirl,-curl*.71f,
                night,.61f*coil*tide,side>0,Current.Spill,.81f,-1.47f,1-tide);
            Break(60,On(NightFish(1)),X,day,Sigil.Foam,Sigil.TornRing,89);
        }
        Break(14,On(Dawn),X,day,Sigil.Foam,Sigil.Solfish,67);
        Break(42,On(Dusk),joined?-X:tip-Dusk,night,Sigil.Shard,Sigil.Lunafish,73);
    }
}
