using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    void PrintPaint(Spectrum fur,Spectrum clockwork){
        float crouch=Charge(13),dash=Crest(13),step=Charge(43,15),lap=Crest(43);
        var home=On(stand);
        var flash=Route==1?clockwork:fur;
        float recalled=Route==1?Crest(signal):0;
        for(int i=0;i<marksUsed;i++){
            if(i>0&&Near(marks[i],marks[i-1],18))continue;
            float t=FoldOut(37+i,11);
            if(t<=0)continue;
            var pad=On(marks[i])+Y*14;
            float w=i==0?39+19*recalled:19;
            var pitch=(i%2==0?.31f:-.26f)*side;
            Shade(pad,w*1.14f,w*.61f,fur,.54f*t,pitch);
            Motif(Sigil.ChoirPrint,pad,w,w,pitch,i==0?flash:fur,(i==0?.77f:.38f)*t,
                side<0,Current.Vein,.32f,-.71f,1-t);
        }
        if(Route==1&&Age-signal<12){
            Light(Age-signal,home,clockwork,52);
            Glitter(1211,home,-Y*2,Sigil.Feather,clockwork,2.7f);
        }
        var hip=At-X*17;
        Shade(At,63,49,fur,.52f*Sigh);
        var ash=hip-X*(31+33*dash+37*lap)-Y*(29+12*Sin(Clock*.3f));
        SweepInk(Sigil.ChoirPrint,hip,ash,37+12*lap,side*(19+11*step),
            1.31f,flash,.73f,Current.Fall,side<0);
        Palm(Lean+side*(.15f*step-.23f*lap),.13f*crouch-.15f*dash+.16f*step-.13f*lap,Age<43?side<0:pick.X<LastPrint.X);
        Motif(Sigil.TimeEye,At+X*19-Y*12,25+9*lap,17+8*step,-.18f*side,fur,.67f);
        Break(13,On(TimeGate-X*99+Y*23),X,fur,Sigil.Feather,Sigil.SlashArc);
        Break(43,On(LastPrint),pick-LastPrint,flash,Sigil.SharpSpark,Sigil.TimeEye,Route==1?81:49);
    }
    void PipePaint(Spectrum stream,Spectrum foam){
        int k=Math.Clamp((Age-12)/19,0,2);
        int on=12+k*19;
        float intake=Charge(Age>on+9&&k<2?on+19:on,8);
        float hit=Crest(on);
        Shade(At,81,41,stream,.61f*Sigh);
        Palm(Lean+side*Sin(Clock*.26f)*.12f,.14f*intake-.24f*hit,side<0);
        for(int i=0;i<3;i++){
            var mouth=On(Mouth(i));
            int when=12+i*19;
            if(Age<when-8||Age>when+18)continue;
            float brace=Charge(when,8),go=Kick(when),loss=EaseInCubic(U(Age,when+9,when+18));
            var c=i==1?foam:stream;
            var d=i==1?stream:foam;
            float pitch=(i-1)*.21f+.15f*Sin(Clock*.32f);
            var throat=mouth+X*((i-1)*7)-Y*(17+7*go);
            Motif(Sigil.ChoirPipe,throat,37+13*go,51+17*brace,pitch,c,.47f+.35f*brace,
                i==2,Current.Fall,.63f,1.27f,loss);
            Break(when,mouth,-Y,c,Sigil.Foam,Sigil.Crest,55);
            if(Age<when)continue;
            var top=On(Spring(i,U(Age,when-1,when+9)));
            var residue=U(Age,when+9,when+17);
            var jet=Mix(mouth,top,S(residue)*.82f);
            var valve=SweepInk(Sigil.ChoirPipe,jet,top,43+12*hit,9*Sin(Clock*.21f+i),
                1.47f,c,(1-residue)*.83f,Current.Spill,i==1,8*i,loss);
            if(!Quiet)Feather(jet-X*7,top,24,side*14,-15,d,(1-residue)*.56f,-Clock*.93f,Current.Breaker,false,loss);
            Motif(Sigil.Crest,top,39+16*hit,31+8*hit,pitch,d,.72f*(1-residue),i==0,Current.Breaker,.81f,1.6f,loss);
            if(Age<=when+10)Glitter(1300+i,valve,-Y*2+X*(i-1),Sigil.Foam,d,2.9f,.23f);
        }
    }
    void QuillPaint(Spectrum petunia,Spectrum ochre){
        var hub=On(Pin);
        float fan=Charge(13),flare=Crest(13),fold=Charge(39,9),shoot=Crest(39);
        var d=(pick-Pin).SafeNormalize(X);
        Shade(hub,78,72,petunia,.66f*Sigh);
        Palm(Lean+.28f*side*(fold-shoot),.11f*fan-.2f*flare+.13f*fold-.17f*shoot,Age>=39?d.X<0:side<0);
        // Each eye opens just after the preceding quill. Its pose is reconstructed
        // from the real height swept at that beat, not from a static fan sprite.
        for(int j=0;j<5;j++){
            int when=11+j*5;
            float a=Kick(when,10)*FoldOut(35+j,8);
            if(a<.01f||Quiet&&j%2==1)continue;
            var feather=Mix(hub,On(Fan(j/4f)),a);
            SweepInk(Sigil.ChoirQuill,hub,feather,29+13*a,(j-2)*8,.78f+j*.075f,j==2?ochre:petunia,
                .58f*a,Current.Vein,j<2,j*6,1-a);
        }
        Motif(Sigil.ChoirQuill,At-X*16-Y*17,32+8*flare,57+19*fold,-side*(.41f-.17f*fold),
            petunia,.68f,side<0,Current.Vein,.68f);
        if(Hot){
            var spike=On(To);
            var c=Note==2?ochre:petunia;
            var end=SweepInk(Sigil.ChoirQuill,hub,spike,Note==2&&Route==1?27:46,9*side,1.29f,c,
                Note==2?.72f:.51f,Current.Vein,side<0);
            var direction=(To-From).SafeNormalize(X);
            Motif(Sigil.ChoirQuill,spike,Note==2&&Route==0?51:24,Note==2&&Route==0?73:41,
                direction.ToRotation()+1.15f,c,.81f,side<0,Current.Vein,.43f);
            Glitter(1413,end,Normal(direction)*side*2,Sigil.Feather,c,2.5f,.057f);
        }
        Break(13,On(Fan(0)),Y,petunia,Sigil.Feather,Sigil.SlashArc,60);
        Break(39,hub,d,ochre,Sigil.Feather,Route==1?Sigil.SharpSpark:Sigil.Calyx,66);
    }
    void LotusPaint(Spectrum violet,Spectrum dew){
        var stem=On(Bulb);
        float bud=Charge(13),open=Kick(Bloom),dormant=Age<Bloom?.5f+.5f*Sin(Clock*.29f):0;
        float atRest=U(Age,0,12)*FoldOut(Bloom+30,15);
        float pressure=EaseInCubic(U(Age,12,21))*(1-EaseOutExpo(U(Age,Bloom,Bloom+5)));
        var seed=stem-Y*(33-26*pressure)+X*(3*Sin(Clock*.31f));
        Shade(stem,108,47,violet,.61f*atRest);
        Motif(Sigil.Crest,stem,91+29*open,26+9*dormant,.13f*side,dew,
            .58f*atRest,side<0,Current.Breaker,.81f,-.67f);
        Palm(Lean+.09f*Sin(Clock*.23f),.09f*bud-.21f*Crest(Bloom),side<0,.85f);
        var crown=At-Y*(17+11*open);
        if(pressure>.01f){
            Shade(seed,26,22,violet,.47f*pressure);
            Motif(Sigil.Ghostlight,seed,15+7*dormant,19+12*pressure,.1f*side,dew,.72f*pressure,
                side<0,Current.Fall,.72f,-1.24f);
            if(Age%7==0&&!Quiet)Scatter(1551,seed,-Y*1.8f,Sigil.Petal,dew,2,1.5f,-.032f);
        }
        Motif(Sigil.ChoirLotus,crown,41+9*dormant+25*open,56+9*bud,.09f*Sin(Clock*.27f),
            violet,.71f-.22f*open,side<0,Current.Spill,.61f);
        for(int i=0;i<3;i++){
            int start=Bloom+i*11;
            if(Age<start-3||Age>start+21)continue;
            var c=i==0?dew:violet;
            var d=Petal(i,1)-Bulb;
            Break(start,stem,d,c,Sigil.Petal,Sigil.Calyx,i==0?58:47);
            if(Age<start)continue;
            float span=U(Age,start-1,start+9);
            float back=S(U(Age,start+9,start+21));
            var top=Mix(On(Petal(i,span)),stem,back);
            var pollen=SweepInk(Sigil.ChoirLotus,stem,top,44+9*Sin(span*PI),i==0?6:i==1?-17:17,
                1.08f,c,.59f*(1-back),Current.Vein,i==2,7*i,back*back);
            Motif(Sigil.Petal,top,29+11*span,41,d.ToRotation()+1.41f,c,.63f*(1-back),
                i==1,Current.Vein,.55f,1.24f,back*back);
            if(back<.1f&&span>.42f)Glitter(1522+i,pollen,-Y*1.5f,Sigil.Petal,dew,2,-.04f);
        }
    }
}
