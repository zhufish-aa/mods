using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

public sealed partial class WakeFriend
{
    void Porter(){
        Articulate(9,37,5);
        float stamp=Ease(Portion(Frame,8,21)),home=Ease(Portion(Frame,24,38));
        float z=stamp-home;
        // Double-beat sideways walk, a single contact note even on the return.
        Follow(Focus+new Vector2(Hand*(-85-14*schoolGather*(1-schoolStrike)+174*z),
            7+9*Sin(z*PI)*(home>0?-1:1)+3*Cos(Phase*5)+Rake*40),27,.68f);
        angle+=Hand*(.13f*Cos(Phase*5)-.15f*schoolGather*(1-schoolStrike));
        schoolPose.X+=.16f*Sin(z*PI);
        elbow=Actor+new Vector2((Frame<24?Hand:-Hand)*10,-4).RotatedBy(angle);
        Headstrike(elbow);
        wing=.67f*Sin(PI*Portion(Frame,15,36))+.24f*Sin(Phase*4);
        if(!chiming)return;
        Roll(0,Actor,31,true,0,7);
    }
    void Wisp(){
        Articulate(9,29,7);
        float drift=Hand*(17+Rank%4*17)+11*Cos(Phase*.93f);
        Follow(Focus+new Vector2(drift,-105-17*Sin(Phase)-Rank%3*13+11*schoolGather*(1-schoolStrike)),23,.32f);
        elbow=Actor+new Vector2(-Hand*4,8+5*schoolStrike).RotatedBy(angle);
        Headstrike(elbow);
        angle-=.26f*Hand*schoolGather*(1-schoolStrike);
        if(!chiming)return;
        float drop=Portion(Frame,8,24);
        float fall=drop*drop*(1.65f-.65f*drop);
        // Lamp fluid accelerates. Reeds first bow out, then centre the falling seed.
        var tail=Focus+new Vector2(-.17f*drift,52+9*Cos(Phase));
        var bend=Vector2.Lerp(elbow,Focus,.73f)+new Vector2(Hand*Sin(Phase*1.42f)*7-10*Hand,0);
        Sweep(0,elbow,bend,tail,19,fall,Frame>11);
        wing=.36f*Sin(Phase*1.7f);
    }
    void Swallow(){
        Articulate(13,34,8);
        var arc=new Vector2(116*Hand,109+Rake*45);
        float dive=Ease(Portion(Frame,12,33)),lift=Ease(Portion(Frame,32,48));
        var crest=Focus-arc+new Vector2(7*Sin(Phase),-19*schoolGather*(1-schoolStrike));
        var landing=Focus+arc;
        var path=Vector2.Lerp(crest,landing,dive)-Vector2.UnitY*(14*Sin(PI*dive));
        var arcHome=Vector2.Lerp(landing,Focus+new Vector2(117*Hand,-111),lift)
            +new Vector2(Hand*33*Sin(lift*PI),0);
        Follow(Frame>=33?arcHome:path,37,.67f);
        float fold=Sin(dive*PI);
        wing=1.09f*(1-fold)+.34f*Cos(Phase*5)*(1-.94f*fold);
        angle=Hand*(fold*.63f-.13f-Cos(PI*lift)*.034f)-Hand*lift*.48f;
        schoolPose+=new Vector2(.16f*fold,-.12f*fold);
        elbow=Actor-new Vector2(Hand*9,6);
        Headstrike(Actor+arc*.054f);
        if(!chiming)return;
        Roll(0,Actor,36,true,0,10);
        var span=new Vector2(Hand,-1)*(8+9*wing);
        Roll(1,elbow+span,9,false,0,8);
        Roll(2,elbow-span*.73f,7,false,0,6);
    }
    void Snail(){
        Articulate(6,Verse==0?16:22);
        float t=Tau*U*Hand+Rake+PI*.56f;
        var orbit=new Vector2(85*Cos(t),69*Sin(t));
        Follow(Focus+orbit+Accompany*.5f,27,.47f);
        angle+=.32f*Cos(t);
        elbow=Actor-(Actor-Focus).SafeNormalize(Vector2.UnitY)*14;
        wing=.32f*Cos(t*2);
        Headstrike(elbow);
        if(!chiming)return;
        // The glowing tip, not the shell, crosses the mark. Carbon remains hot
        // for five real samples only; curled vapour further back is harmless.
        float melt=Ease(Portion(schoolBeat,5,14));
        var aim=Focus-orbit*.44f;
        var mouth=Vector2.Lerp(startLight,aim,.42f)+new Vector2(-Hand*12,-21);
        var ember=Bow(startLight,mouth,aim,melt);
        Roll(0,ember,23,schoolBeat>=8,5,13);
        if(schoolBeat>=12)imprint=ember;
    }
    void Hare(int tick){
        Articulate(25,33,6);
        float side=Hand*(((tick/Spec.Duration)&1)==0?1:-1);
        float leap=Portion(Frame,6,25),stamp=EaseOutExpo(Portion(Frame,24,30));
        float relax=Ease(Portion(Frame,26,38)),coil=EaseInCubic(Portion(Frame,1,6))*(1-Ease(Portion(Frame,6,12)));
        var pos=Focus+new Vector2(side*(119*(1-leap)-103*relax),9-Sin(leap*PI)*(105+Rank%3*13)+8*coil+Rake*24);
        Follow(pos,34,.63f);
        float compression=coil*.12f+.22f*stamp*(1-relax);
        schoolPose=new Vector2(1+compression-.07f*Sin(PI*leap),1-compression+.15f*Sin(PI*leap));
        angle+=side*Sin(leap*Tau)*.24f;
        elbow=Actor+new Vector2(side*5,10);
        Headstrike(elbow);
        if(Frame<=25&&Frame>=9&&lightOn)Roll(2,elbow,12,false,0,7);
        if(!chiming)return;
        if(Frame==25)imprint=elbow;
        float bloom=EaseOutExpo(Portion(Frame,24,34));
        // A low crown follows the stamp site. It cannot move after the enemy.
        Sweep(0,imprint,imprint+new Vector2(-29*side,-3),imprint+new Vector2(-60*side,-41),22,bloom);
        Sweep(1,imprint,imprint+new Vector2(14*side,-29),imprint+new Vector2(41*side,-23),18,
            EaseOutExpo(Portion(Frame,25,34)));
        if(Frame<=27)Thread(imprint,imprint-Vector2.UnitY*16,34);
    }
    void Sounder()=>CastSounder();
    void Beetle(){
        Articulate(5,Verse==0?17:20,6);
        float u=Ease(Portion(schoolBeat,4,schoolRest));
        float side=Verse==0?Hand:-Hand;
        float twist=Hand*U*Tau+Rake;
        Follow(Focus+new Vector2(97*Cos(twist),63*Sin(twist)),28,.47f);
        angle=.42f*Sin(twist*2);
        elbow=Actor+new Vector2(-side*10,1);
        wing=twist+u*5*side;
        if(schoolBeat==5)hammer=elbow;
        Headstrike(hammer);
        if(!chiming)return;
        if(school[0].Count>0&&Vector2.DistanceSquared(school[0].Head,Focus)>261*261)return;
        var dock=Focus+new Vector2(-90*side,24);
        var mid=Focus+(Focus-hammer)*.55f-(dock-Focus)*.55f;
        // A new push always leaves a real horn, even after losing a fast mark.
        var sun=Bow(hammer,mid,dock,u);
        Roll(0,sun,39,true,0,9);
    }
}
