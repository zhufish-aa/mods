using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    void PodPaint(Spectrum leaf,Spectrum silk){
        float hang=Charge(11),drop=Crest(11),grow=Charge(44,17),flower=Crest(44);
        float rooted=U(Age,21,26)*FoldOut(45,13);
        var bed=Age<44?At:On(root);
        var axis=(pick-root).SafeNormalize(-Y);
        Shade(At,68,61,leaf,.61f*Sigh);
        if(rooted>0){
            float length=26+26*grow;
            var exposed=feature!=0?silk:leaf;
            Shade(bed,78,29,leaf,.51f*rooted);
            for(int k=-1;k<=1;k+=2){
                var foot=bed+new Vector2(k*length,11+6*Sin(Clock*.13f*k));
                SweepInk(Sigil.Mangrove,bed,foot,31,k*13,.41f,exposed,.58f*rooted,Current.Fall,k<0);
            }
            if(feature!=0){
                Motif(Sigil.Calyx,bed-Y*7,52+19*grow,43+22*grow,.16f*side*grow,
                    silk,.58f*rooted,side<0,Current.Vein,.75f); 
                Glitter(710,bed,-Y*2,Sigil.Petal,silk,2,-.06f);
            }
        }
        Palm(Lean+side*(.22f*hang-.27f*flower),.12f*hang-.11f*drop+.16f*grow-.19f*flower,side<0,.87f);
        var tassel=At-X*14-Y*(13+14*grow);
        Motif(Sigil.ChoirPod,tassel,44+24*flower,51+21*grow+.9f*Sin(Clock*.31f),
            -.21f*side*grow+.14f*Sin(Clock*.3f),leaf,.78f,side<0,Current.Fall,.71f);
        if(Route==2&&Age<44){
            var next=(pick-here).SafeNormalize(X);
            float bud=EaseOutExpo(U(Age,signal-1,44));
            var leafMark=On(pick)-next*(19-11*bud);
            Shade(leafMark,41,24,leaf,.5f*bud,next.ToRotation());
            Motif(Sigil.Petal,leafMark,29+10*bud,18+6*bud,next.ToRotation()+.29f*side,
                silk,.68f*bud,next.X<0,Current.Vein,.49f);
            SweepInk(Sigil.Petal,tassel,tassel+next*(20+17*grow),26,6,1,silk,.72f);
        }
        Break(11,On(SeedBed-Y*142-X*37),Y,leaf,Sigil.Petal,Sigil.Calyx);
        if(Age>=43)Break(44,On(root),axis,silk,Sigil.Petal,Sigil.Calyx,78);
    }
    void SunPaint(Spectrum ember,Spectrum gold){
        float kick=Crest(12),speed=Charge(12),press=Charge(32,7),leap=Crest(32);
        var hand=Route==2?-SunHand:SunHand;
        var tangent=(here-lastBody).SafeNormalize(Vector2.UnitX*hand);
        float shunt=Route==2?1-2*S(U(Age,29,32)):1;
        var heat=At+Y*7+SunX*(16*shunt);
        var heel=heat+Y*18;
        var roll=SunHand*(Clock*.19f+1.67f*kick+press)+hand*2*leap;
        if(Route==2)roll-=SunHand*Max(0,Clock-30)*.38f;
        Shade(heel,71,31,ember,.65f*Sigh);
        Motif(Sigil.Fissure,heel,72,27,.16f*Sin(roll),ember,.49f,false,Current.Vein,.31f);
        Palm(Lean+SunHand*(.13f*speed-.21f*kick),-.09f*speed+.16f*kick-.11f*press+.13f*leap,hand<0);
        float r=41+9*speed+6*press;
        Motif(Sigil.ChoirSun,heat,r*1.18f,r,roll,ember,.81f,false,Current.Breaker,.43f);
        if(Hot){
            var wax=heat-tangent*(22+32*leap+15*kick)-Y*(14+11*Sin(roll));
            var edge=SweepInk(Sigil.Ghostlight,heat,wax,21+9*leap,8*hand,-1.3f,gold,.78f,Current.Fall);
            Glitter(810,edge,-1.8f*tangent-Y,Sigil.SharpSpark,gold,2.7f,.19f);
        }
        Break(12,On(Noon-SunX*137-Y*8),SunX,ember,Sigil.SharpSpark,Sigil.Ghostlight,63);
        Break(32,On(Ledge),SunRoll,gold,Sigil.Shard,Sigil.TornRing,69);
    }
    void LensPaint(Spectrum iris,Spectrum glint){
        float prime=Charge(14),launch=Crest(14),pull=Charge(32,9),refract=Crest(32);
        var pane=On(Hinge);
        var n=signal>0?(pick-Hinge).SafeNormalize(X):X;
        float flare=U(Age,3,13)*FoldOut(35,12);
        Shade(pane,49+9*prime,94,iris,.62f*flare,n.ToRotation());
        var upper=pane-Normal(n)*49;
        var lower=pane+Normal(n)*49;
        SweepInk(Sigil.ChoirLens,lower,upper,42+15*pull,-13*side,-.75f,iris,.72f*flare,Current.Vein,n.X<0);
        if(signal>0){
            var echo=Reflect;
            var gleam=pane+echo*(17+21*pull);
            Motif(Sigil.Shard,gleam,27+10*pull,13,echo.ToRotation(),glint,.69f*flare);
            Glitter(1010,gleam,echo*1.7f,Sigil.Shard,glint,1.7f,.07f);
        }
        Shade(At,62,43,iris,.58f*Sigh);
        Palm(Lean+.19f*side*refract,.15f*prime-.14f*launch+.1f*pull-.16f*refract,Age>=32?Reflect.X<0:side<0);
        var ray=At+(Age<32?-X:-Reflect)*19-Y*9;
        Motif(Sigil.ChoirLens,ray,47+22*launch,38+15*refract,Lean-.28f*Sin(Clock*.21f),
            Age<32?iris:glint,.61f,side<0,Current.Vein,.64f);
        Break(14,On(WingStart),Hinge-WingStart,iris,Sigil.Shard,Sigil.Glasswing,53);
        Break(32,pane,Reflect,glint,Sigil.Shard,Sigil.SlashArc,72);
    }
    void ShrinePaint(Spectrum scarlet,Spectrum amber){
        float first=Charge(10,9),second=Charge(27,7),third=Charge(45,8);
        float tuck=first+second+third-2,flight=Crest(10)+Crest(27)+Crest(45);
        var flame=On(Flame);var bridge=On(EmberBridge);
        if(Route==1&&feature==1&&Age>=39){
            float markLight=EaseOutExpo(U(Age,38,45))*FoldOut(46,9);
            var at=On(LastOil);
            Shade(at,39,31,scarlet,.54f*markLight);
            Motif(Sigil.Wick,at,23,30+9*markLight,.11f*Sin(Clock*.4f),amber,.73f*markLight,side<0,Current.Fall,.58f);
        }
        Shade(At,65,68,scarlet,.57f*Sigh);
        float seat=U(Age,8,20)*FoldOut(46,12),relay=U(Age,26,38)*FoldOut(42,12);
        Motif(Sigil.ChoirShrine,flame,37,48+8*second,.07f*side,scarlet,.61f*seat,side<0,Current.Fall,.32f);
        Motif(Sigil.ChoirShrine,bridge,34,44+9*third,-.11f*side,amber,.56f*relay,side>0,Current.Fall,.32f,-.93f);
        Palm(Lean+.12f*Sin(Clock*.32f),.08f*tuck-.11f*flight,Age>=45?LastOil.X<EmberBridge.X:side<0,.86f);
        var lintel=At-Y*(18+9*flight);
        var c=Note==2?amber:scarlet;
        Motif(Sigil.ChoirShrine,lintel,45+12*flight,61+9*flight,.16f*Sin(Clock*.23f),
            c,.75f,side<0,Current.Fall,.41f);
        var draft=lintel-Y*(23+26*flight)+X*(9*Sin(Clock*.33f));
        var lip=SweepInk(Sigil.Ghostlight,lintel,draft,24,8*side,1.29f,amber,.71f,Current.Spill);
        Glitter(1105,lip,-Y*1.9f,Sigil.Petal,c,1.7f,-.07f);
        Break(10,On(FirstOil),Flame-FirstOil,scarlet,Sigil.Petal,Sigil.Belfry);
        Break(27,flame,EmberBridge-Flame,amber,Sigil.SharpSpark,Sigil.Ghostlight);
        Break(45,bridge,LastOil-EmberBridge,scarlet,Sigil.Petal,Sigil.TornRing,71);
    }
}
