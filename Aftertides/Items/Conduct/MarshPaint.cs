using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    void ReedPaint(Spectrum marsh,Spectrum nectar){
        bool passed=Age>=32&&Route==1;
        float fall=Charge(13),lash=Crest(13),spring=Crest(35),reach=Charge(35,7);
        var n=passed?nectar:marsh;
        var water=On(WaterSeat);
        var haft=At-X*17-Y*11;
        var pendant=haft+Y*(32-9*fall+12*lash)+X*(7*Sin(Clock*.23f)-5*spring);
        float reflection=U(Age,2,10)*FoldOut(36,12);
        Shade(water,95,34,marsh,.61f*reflection);
        Motif(Sigil.Crest,water+Y*6,69+24*reach,21+16*spring,.07f*Sin(Clock*.2f),
            marsh,.42f*reflection,side<0,Current.Breaker,.76f,-.8f);
        Shade(At,62,58,n,.53f*Sigh);
        Palm(Lean+side*(lash-spring)*.18f,.09f*fall-.2f*lash+.13f*reach-.17f*spring,side<0);
        float pitch=side*(.18f*Sin(Clock*.32f)+.28f*lash-.41f*spring);
        Motif(Sigil.ChoirReed,haft+Y*9,43+8*reach,53+14*lash,pitch,n,
            .57f+.29f*fall+.13f*reach,side<0,Current.Fall,.72f);
        var filament=SweepInk(Sigil.Ghostlight,haft,pendant,22+6*reach,9*side,.82f,
            passed?marsh:nectar,.74f,Current.Fall);
        Glitter(171,filament,passed?X*2-Y:Y*1.8f,Sigil.Foam,n,1.7f,.17f);
        Break(13,On(Wick),Y,marsh,Sigil.Foam,Sigil.Crest);
        if(Age>=30)Break(35,passed?On(root):water,Flicker(.15f)-Flicker(0),n,Sigil.SharpSpark,Sigil.TornRing,61);
        if(passed&&Age is >=30 and <=34){
            var catchPoint=On(root);
            Motif(Sigil.Ghostlight,catchPoint,24+16*reach,35+15*reach,-.3f*side,nectar,.73f);
            Glitter(173,catchPoint,Bound(At-catchPoint,3),Sigil.SharpSpark,marsh,1.5f);
        }
    }
    void KitePaint(Spectrum azure,Spectrum jade){
        float grip=Charge(20),fly=Crest(20),glide=Sin(Clock*.48f);
        var d=signal>0?Beak:(X+Y*.55f).SafeNormalize(X);
        float sweep=d.ToRotation();
        var n=Normal(d);
        Shade(At,71,32+10*grip,azure,.61f*Sigh,sweep);
        float span=40-23*grip+34*fly+4*glide;
        for(int sign=-1;sign<=1;sign+=2){
            float delay=Sin(Clock*.41f+sign*.61f);
            var wingtip=At+n*(sign*span)-d*(17+22*grip+9*delay);
            var barb=SweepInk(Sigil.ChoirKite,At-d*7,wingtip,24+13*fly,sign*(5+11*delay),
                -1.14f,sign==1?azure:jade,.68f,Current.Vein,sign>0);
            if(Hot)Glitter(200+sign,barb,-d*3+n*sign,Sigil.Feather,azure,2,.08f);
        }
        Palm(Lean+side*(.31f*grip-.37f*fly),-.13f*grip+.15f*fly,d.X<0);
        Motif(Sigil.ChoirKite,At+d*(19+8*grip),37+17*fly,36+6*fly,
            sweep-2.43f,azure,.7f+.21f*grip,false,Current.Vein,.37f);
        if(signal>0)Break(20,On(Flight(0)),d,azure,Sigil.Feather,Sigil.SlashArc,71);
        if(Age>=43){
            float u=U(Age,43,duration);
            Motif(Sigil.Feather,At-d*29-Y*Sin(u*PI)*18,29,51,sweep-.88f+u*1.7f,jade,.54f,
                side<0,Current.Fall,.81f,-.87f,u*u);
        }
    }
    void MothPaint(Spectrum glaze,Spectrum gold){
        float close=Charge(13),open=Crest(13),set=Charge(47,13),shut=Crest(47);
        var seat=On(Seam);
        var slit=(Route==1?pick-ReturnGlaze:Seam-ReturnGlaze).SafeNormalize(Y);
        float rise=U(Age,9,14)*FoldOut(47,15);
        Shade(seat,108,65,glaze,.33f*rise,.18f*side);
        Motif(Sigil.Fissure,seat,101,32+16*set,.25f*side,glaze,.55f*rise,side<0,
            Current.Vein,.26f,.63f);
        Shade(At,67,68,glaze,.53f*Sigh);
        Palm(Lean+side*(open-shut)*.24f,-.12f*close+.15f*open-.1f*set+.15f*shut,Age>=43?slit.X<0:side<0,.87f);
        for(int sign=-1;sign<=1;sign+=2){
            float delay=.5f+.5f*Sin(Clock*.24f+sign*.83f);
            float unfurl=.34f*delay+(sign==side?open:shut)+.47f*(1-Crest(sign==side?9:41));
            var baseWing=At+new Vector2(sign*13,-5);
            var edge=baseWing+new Vector2(sign*(16+29*unfurl),-39+26*delay);
            var c=sign==side?glaze:gold;
            var wick=SweepInk(Sigil.ChoirMoth,baseWing,edge,35+11*unfurl,sign*14,
                sign*.91f,c,.74f,Current.Vein,sign<0);
            if(Hot)Glitter(314+sign,wick,new Vector2(sign*1.35f,-1.23f),Sigil.Shard,c,2.4f);
        }
        if(Route==1){
            float light=Charge(47,7)*FoldOut(47,9);
            float flex=EaseOutExpo(U(Age,signal-1,47))*FoldOut(ShearEnd-6,8);
            var nick=On(Mix(root,pick,EaseInOutQuint(U(Age,signal,48))));
            Shade(nick,45,32,glaze,.41f*flex,slit.ToRotation());
            Motif(Sigil.Glasswing,nick,27+11*flex,19+6*flex,slit.ToRotation()-.28f*side,gold,
                .63f*flex,side>0,Current.Vein,.54f,-.81f);
            Motif(Sigil.Shard,At+slit*36,20+13*light,12,slit.ToRotation(),gold,.85f*light);
        }
        Break(13,On(LeftGlaze),X,glaze,Sigil.Shard,Sigil.SlashArc,58);
        Break(47,On(ReturnGlaze),slit,gold,Sigil.Shard,Sigil.SlashArc,69);
    }
    void KilnPaint(Spectrum ember,Spectrum honey){
        float load=Charge(31,18),burst=Crest(31);
        var floor=On(Vent);
        // Scars sit on the sampled footprints even after the leading furnace departs.
        for(int i=0;Age>=10&&i<marksUsed;i++){
            if(i>0&&(!Laid||Near(marks[i-1],marks[i],19)))continue;
            var anchor=floor+(marks[i]-stand)*.77f;
            int baked=31+i*3;
            float coals=Crest(baked),print=FoldOut(baked+8,11)*EaseOutExpo(U(Age,10,21));
            if(print<=0)continue;
            float a=Laid&&i<marksUsed-1?(marks[i+1]-marks[i]).ToRotation():0;
            Shade(anchor,43+27*coals,24,ember,.61f*print,a);
            Motif(Sigil.Fissure,anchor,39+20*coals,19+11*coals,a,ember,(.37f+.37f*coals)*print,
                side<0,Current.Vein,.43f,.51f);
            if(Age==baked&&!Quiet)Scatter(400+i,anchor,-Y*2.6f,Sigil.Shard,honey,4,2.2f,.23f);
        }
        if(Route==2&&Age is >=30 and <=49){
            float rollIn=EaseOutExpo(U(Age,29,37)),cool=EaseInOutQuint(U(Age,39,50));
            var meander=floor+new Vector2(FireHand()*(18+11*rollIn),-4-16*rollIn);
            Motif(Sigil.Fissure,meander,41+13*rollIn,13+9*rollIn,
                -FireHand()*(.35f+.66f*rollIn),honey,.66f*rollIn*(1-cool),FireHand()<0,Current.Vein,.35f,-.67f);
            if(Age==34&&!Quiet)Scatter(439,meander,new Vector2(-FireHand()*2,-3),Sigil.Shard,honey,3,2.3f,.22f);
        }
        float roll=Age<31?.13f*Clock:.24f*Clock;
        var throat=At+X*(13+6*Sin(Clock*.31f))-Y*(7+11*load);
        Shade(At,67,57,ember,.69f*Sigh);
        Palm(Lean-.19f*side*Sin(roll),.12f*load-.19f*burst,side<0);
        Motif(Sigil.ChoirKiln,throat,43+9*burst,48+8*load,.29f*Sin(roll)*side,
            ember,.59f+.25f*load,side<0,Current.Breaker,.63f);
        float stair=U(Age,30,50);
        float crown=BackDraft(stair);
        var ventDir=Laid&&marksUsed>=2?Trace(stair)-Trace(U(Age-3,30,50)):Vector2.Zero;
        var tongue=new Vector2(-Math.Clamp(ventDir.X*.65f,-27f,27f)-FireHand()*crown*24,0);
        var heat=throat-Y*(21+15*load+(Route==0?35:19)*burst+11*crown)+X*(9*Sin(roll))+tongue;
        float lean=side*13+FireHand()*crown*16;
        var ash=SweepInk(Sigil.Ghostlight,throat,heat,19+9*load+crown*7,lean,1.71f-.78f*crown,
            honey,.73f-.12f*crown,Current.Spill);
        Glitter(408,ash,-Y*2.5f-X-Vector2.UnitX*FireHand()*crown,Sigil.SharpSpark,honey,2.2f,.16f);
        Break(31,floor,-Y,ember,Sigil.Shard,Sigil.Fissure,70);
    }
    void JackPaint(Spectrum frost,Spectrum ice){
        float crouched=Charge(27,9),land=Crest(27),thaw=Crest(39),lift=Charge(39,5);
        var solePoint=On(JackDrop);
        var toe=At+Y*(17-8*lift);
        float chilling=U(Age,15,25)*FoldOut(41,13);
        Shade(solePoint,96,34,frost,.59f*chilling);
        Motif(Sigil.Hoarfrost,solePoint,71+56*lift,28+16*lift,.05f*side,
            ice,.64f*chilling,side<0,Current.Vein,.31f,.57f);
        Shade(toe,58,48,frost,.59f*Sigh);
        Palm(Lean+side*.19f*land,.16f*crouched-.18f*land+.12f*lift-.12f*thaw,
            Route==0?side<0:Route<0);
        var crown=At-Y*(19+7*crouched)+X*12;
        Motif(Sigil.ChoirJack,crown,44+8*land,52+13*thaw,Lean-.25f*side*thaw,
            frost,.67f+.15f*crouched,side<0,Current.Vein,.37f);
        var chisel=Route==0?-Y:Vector2.UnitX*Route;
        if(Age>=34){
            if(IceBow>0&&Age<=54){
                var crest=U(Age,38,54);
                var bed=toe+Y*Uplift(crest);
                float wedge=EaseOutExpo(U(Age,34,41))*FoldOut(46,8);
                Shade(bed,58,22,frost,.57f*wedge);
                var curl=SweepInk(Sigil.Hoarfrost,bed-chisel*23,toe+chisel*11-Y*4,33+8*thaw,
                    Route*(11+7*thaw),1.19f,ice,.81f*wedge,Current.Breaker,Route<0);
                if(Hot&&Age<47)Glitter(559,curl,-chisel*2.1f-Y*2.3f,Sigil.Shard,frost,3.2f,.13f);
            }
            var spur=toe+chisel*(11+25*thaw);
            SweepInk(Sigil.Hoarfrost,toe,spur,29,4,.79f,ice,.67f,Current.Spill);
            if(Hot)Glitter(505,toe,-chisel*1.6f-Y*2.1f,Sigil.Shard,ice,2.2f,.17f);
        }
        Break(27,On(CloudFoot),Y,frost,Sigil.Shard,Sigil.Hoarfrost);
        Break(39,solePoint,chisel,ice,Sigil.Shard,Sigil.Fissure,76);
    }
}
