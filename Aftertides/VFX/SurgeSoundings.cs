using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{

    readonly partial struct Rig
    {
        // In the first movement a blink is a *recording* of the player's
        // last position. The eye under the upper arcade moves on its own cel;
        // only the pupils in the outer wall are allowed to follow the mark.
        void Cistern(bool front)
        {
            int part=Mod(t,780);
            int bar=part%118,close=bar-48;
            bool well=t>=0&&part<362;
            bool crossed=t>=0&&part>=570;
            var eye=A(.064f+.079f*Cos(cycle+1.57f),-.101f+.03f*Cos(cycle*2-3.12f));
            var drain=A(-.005f+.027f*Sin(cycle*2),.894f);
            var glint=Tint(Voices[12],c,.14f);
            float pinch=well?EaseInCubic((close+24)/24f)*(1-EaseInOutQuint(close/17f)):load;
            float roll=well?.12f*Sin(beat):crossed?.19f*Cos(beat):.32f*Sin(beat*.5f);
            if(front){
                float iris=1-.74f*pinch;
                TideFX.Stamp(Sigil.SoftGlow,eye,X((19+power*8)*iris,28+12*power),tilt,glint,o*(.41f+.48f*power),wind);
                Flare(eye,tilt+PI*.5f,31+pinch*19,glint,o*(.26f+.49f*pinch),beat);
                Peak(eye,epoch,glint,51,o*.84f);
                if(well)Notice(eye,close+3,glint,21,o*.65f);
                for(int s=-1;s<=1;s+=2){
                    var canthus=eye+Local(.442f*s,.065f)*r;
                    var root=eye+Local(-.38f*s,.07f)*r;
                    var arc=Local(.12f*s,.31f*iris*s)*r;
                    Plume(canthus,eye+arc,eye+Local(-.21f*s,.31f*iris*s)*r,root,12+6*pinch,
                        c,o*(.31f+power*.28f+pinch*.27f),wind*s);
                    Scatter(880+s,canthus,Local(2.69f*s,-1.4f),Sigil.Shard,c,5,3.73f,23,10,.17f);
                }
                if(!well)Finger(drain,glint,Dir(1.43f),43,.68f);
                return;
            }
            float gate=1-.25f*pinch;
            TideFX.Stamp(Sigil.SmokePuff,eye,X(r*2.34f,r*1.48f),tilt,c,o*(.37f+.45f*power),-beat);
            for(int s=-1;s<=1;s+=2){
                var shelf=eye+Local((1.09f-.19f*pinch)*s,.03f)*r;
                var lip=eye+Local(.05f,-.69f*s*gate)*r;
                var rim=eye+Local(-.94f*s,.11f)*r;
                var tangent=Local(.29f*s,-1.21f*s)*r*gate;
                float phase=wind*(s==1?1.37f:-.81f);
                Plume(shelf,lip+tangent,eye+Local(-.52f*s,-1.08f*s*gate)*r,rim,38+12*power,
                    c,o*(.29f+.47f*power),phase,.14f);
                Plume(shelf,eye+Local(.83f*s,.75f*s)*r,drain,drain+Local(.32f*s,.27f)*r,16,
                    glint,o*(.21f+.39f*power),-phase);
                Rill(eye,roll+(s==1?0:PI),s*1.74f,r*(.73f+.62f*open),r*(1.42f+.11f*s),
                    .78f,58,c,.83f*o,wind,ash,tilt);
                if(epoch<22)
                    TideFX.Stamp(Sigil.SlashArc,shelf,X(84+72*open,99+89*open),tilt+s*roll,c,
                        o*.69f,phase,ash,true,s<0);
                Scatter(883+s,shelf,Local(.9f*s,-5.4f*s),Sigil.Shard,c,11,6.73f,32,14,.22f);
                Shed(886+s,drain,Local(-.9f*s,2.83f),Sigil.Foam,glint,5,2.73f,24,9,.19f,17);
            }
            Breath(eye,glint,r*2.26f,r*1.41f,tilt+roll,.57f);
            if(!well&&epoch<24)
                Rill(drain,wind,-3.73f,87-39*open,29+10*open,.58f,34,glint,.77f*o,beat,ash,tilt);
        }

        // The hand that throws hunters is not the hand that will light on
        // the *next* downbeat. The inactive lantern stays dark for the phrase.
        void Censer(bool front)
        {
            int part=Mod(t,742),bar=part%48;
            bool wall=t>=0&&part<384;
            int hand=(part/48)%2==0?-1:1;
            int age=wall?bar-39:epoch;
            bool paired=t>=0&&part>=384;
            for(int k=-1;k<=1;k+=2){
                var palm=k<0?A(-.646f+.03f*Sin(cycle),-.05f+.062f*Sin(cycle)):
                    A(.669f+.036f*Sin(cycle),-.025f-.077f*Sin(cycle));
                var bowl=palm+Local(.013f*k,.395f)*r;
                bool own=paired||k==hand;
                bool next=wall&&k!=hand&&part<336&&bar>43;
                if(!own&&!next)continue;
                float pull=EaseInCubic((bar-1)/38f);
                float hot=age>=0?1-EaseInOutQuint((age-2)/8f):0;
                float bright=own?wall?.17f+.29f*pull+.53f*hot:power:.21f;
                float reach=(.58f+.22f*Sin(wind*5+k))*r;
                var flame=bowl+Local(.11f*Sin(beat*2.1f+k)+.04f*k,-.44f-bright*.29f)*reach;
                var wick=bowl+Local(.1f*k,-.17f)*r;
                var amber=Tint(c,Brass,.64f);
                var world=p+X(k*(wall?96:part<616?93:85),wall?-13:part<616?-2:8);
                if(front){
                    Plume(bowl,wick+Local(.04f*k,-.14f)*r,flame+Local(-.11f*k,.27f)*r,flame,
                        21+18*bright,amber,(.35f+.54f*bright)*o,wind*1.37f,.13f);
                    TideFX.Stamp(Sigil.Petal,wick,X(17+12*bright,33+21*bright),-.67f+.13f*k,
                        c,.72f*o*bright,-wind,.11f);
                    if(own){
                        // A real but very small hand salvo leaves now. Only
                        // the curtain's actual b39 release can wrench its lamp.
                        if(wall){
                            Notice(bowl,age+3,amber,21,.51f*o);
                            Peak(world,bar-1,amber,23,.43f*o,2);
                        }
                        Peak(bowl,age,amber,51,o*.84f);
                        if(age<20&&age>=0){
                            var heat=world+X(9*k,-24);
                            Plume(world,heat,palm+X(-11*k,-17),palm,22,c,o*.63f,wind,
                                EaseInOutQuint((age-2)/16f));
                        }
                        Scatter(890+k,world,X(k*2.89f,-1.6f),Sigil.SharpSpark,amber,13,5.77f,24,8,-.13f,age);
                        Shed(893+k,bowl,X(.93f*k,-2.19f),Sigil.Petal,c,3,2.73f,26,10,-.064f,13);
                    }
                }else{
                    var rise=bowl+Local(.14f*k,-.54f)*r;
                    var stove=r*(.48f+.42f*bright);
                    TideFX.Stamp(Sigil.SmokePuff,bowl,X(stove,stove*1.21f),tilt,c,
                        (.33f+.51f*bright)*o,wind);
                    var drag=rise+Local(.37f*k+.17f*Cos(beat),-.59f)*r-actor.velocity*2.54f;
                    Plume(bowl,bowl+Local(.53f*k,-.19f)*r,rise+Local(-.43f*k,-.37f)*r,drag,
                        46+14*bright,c,o*(.23f+.56f*bright),-wind,.12f);
                    if(!own)continue;
                    if(age is >=0 and <23){
                        float e=EaseOutExpo((age+1)/17f),burn=EaseInOutQuint((age-5)/18f);
                        var lip=bowl+X(k*e*21,-e*13);
                        TideFX.Stamp(Sigil.SlashArc,lip,X(51+82*e,57+68*e),-.37f*k,c,
                            .84f*o,wind,burn,true,k<0);
                        Rill(lip,tilt+(k<0?PI:0),-k*2.19f,39+e*39,51,.86f,31,amber,.79f*o,beat,burn);
                    }
                    Scatter(896+k,bowl,X(k*3.22f,-3.15f),Sigil.Shard,c,9,4.63f,33,12,.22f,age);
                }
            }
            if(front)return;
            if(paired&&part>=616)Breath(p,c,r*2.19f,r*1.47f,tilt,.61f);
        }

        // Only the grains in the *actual* hourglass reverse; a stopped echo
        // carries its own sand. Later movements have other stop clocks.
        void Sandglass(bool front)
        {
            int part=Mod(t,713);
            // The fifth ring was fired at A264: it still has to brake
            // and come home at A319/343, even after this AI section ends.
            bool dial=t>=0&&part<=374;
            int pause=dial?part-63-64*Math.Clamp((part-49)/64,0,4):1000;
            bool stopped=dial&&pause is >=0 and <24;
            float switchback=stopped?EaseInOutQuint((pause-5)/15f):dial&&pause>=24?
                1-EaseInOutQuint((pause-24)/20f):0;
            var centre=A(-.009f,-.009f);
            var turn=A(-.055f,.358f);
            var ochre=Tint(Brass,c,.11f);
            float angle=tilt-.073f+switchback*PI;
            var grain=U(angle+PI*.5f);
            var top=centre-grain*(r*.19f);
            var low=centre+grain*(r*.237f);
            if(front){
                Plume(top,centre+N(grain)*9,centre-N(grain)*6,low,12+6*power,ochre,
                    o*(.38f+.35f*power),wind*(stopped?-1:1));
                Finger(centre,ochre,angle,48,.79f);
                if(stopped){
                    Flare(turn,angle+PI*.5f,30+13*switchback,c,.68f*o,wind);
                    Scatter(901,low,-grain*1.88f,Sigil.SharpSpark,ochre,9,2.94f,15,5,-.059f,pause);
                }
                return;
            }
            TideFX.Stamp(Sigil.SmokePuff,centre,X(r*1.79f,r*1.27f),tilt,c,o*(.39f+.38f*power),wind);
            for(int s=-1;s<=1;s+=2){
                var fin=A(s<0?-.729f:.683f,s<0?-.116f+.137f*Sin(cycle):.273f+.113f*Cos(cycle));
                var tangent=Local(s*(.22f+.08f*Cos(cycle)),s<0?-.66f:.71f);
                HourWing(fin,s,pause,dial,c,ochre);
                float roll=tilt+1.18f*switchback+.23f*Sin(beat*.61f);
                var dye=s<0?ochre:c;
                float fold=stopped?.9f-.27f*switchback:.92f;
                float start=s>0?.25f:PI+.62f;
                if(power>.09f||stopped)
                    Rill(centre,start+wind*.44f,-1.61f*(1-.51f*switchback),
                        r*(.84f+.17f*power)*fold,r*(1.18f+.09f*s),.89f,14+13*power,dye,
                        o*((stopped?.23f:0)+.38f*power),wind*s,.11f,roll);
                if(epoch<24){
                    float delay=EaseOutExpo((epoch+(s<0?1:-3))/18f);
                    Rill(turn,start+.87f*open,-2.12f,r*(.49f+.71f*delay),r*1.51f,.79f,
                        50,c,o*.76f,beat*s,ash,tilt);
                }
                Scatter(904+s,fin,tangent*6.12f,Sigil.Shard,dye,10,5.37f,25,10,.15f);
                Shed(907+s,fin+tangent*r*.31f,Local(s*1.7f,1.18f),Sigil.SharpSpark,ochre,4,2.4f,19,6,.11f,15);
            }
            Breath(centre,c,r*1.96f,r*1.49f,tilt,.61f);
        }

        void Court(bool front)
        {
            int part=Mod(t,840);
            bool opening=t>=0&&part<366;
            bool fan=t>=0&&part>=622;
            int period=Main.expertMode?23:27;
            int stroke=opening?part/period:fan?(part-622)/99:(part-366)/128;
            int hand=(stroke&1)==0?1:-1;
            var waist=A(-.057f,.121f);
            var gold=Tint(Brass,c,.29f);
            if(!front)
                TideFX.Stamp(Sigil.SmokePuff,waist,X(2.11f*r,1.36f*r),tilt,c,.43f*o+.31f*power*o,-beat);
            for(int s=-1;s<=1;s+=2){
                var coral=s<0?A(-.81f+.019f*Cos(cycle-2.75f),-.646f+.047f*Cos(cycle-1.19f)):
                    A(.698f+.029f*Cos(cycle),-.752f+.049f*Cos(cycle-.74f));
                var cuff=s<0?A(-.668f,.038f):A(.754f,-.348f+.07f*Sin(cycle));
                var train=s<0?A(-.768f+.11f*Sin(cycle),.45f+.074f*Cos(cycle-.58f)):
                    A(.817f+.076f*Cos(cycle-2.66f),.656f+.079f*Cos(cycle-1.71f));
                bool lead=hand==s;
                float weight=lead?1:.61f;
                int at=epoch-(lead?0:4);
                float spread=EaseOutExpo((at+1)/17f),bleach=EaseInOutQuint((at-4)/20f);
                float lift=power*weight;
                if(front){
                    Flare(coral,Dir(-1.51f+s*.51f),29+27*lift,gold,o*(.28f+.41f*lift),wind);
                    Peak(coral,at,gold,37,.76f*o,2);
                    Peak(cuff,at,c,46,.87f*o,2);
                    if(at is >=0 and <18){
                        var hook=cuff+Local(.19f*s,-.17f)*r;
                        Plume(cuff,hook,coral+Local(.38f*s,.32f)*r,coral,18+13*weight,c,
                            o*.74f,beat,bleach);
                    }
                    Scatter(912+s,cuff,Local(4.1f*s,-1.91f),Sigil.SharpSpark,gold,7,4.37f,17,6,-.057f,at);
                    continue;
                }
                var tangent=Local(.48f*s,.19f+.11f*Sin(beat+1.07f*s));
                var hook2=train+Local(s*(.38f+.17f*lift),-.19f-.51f*lift)*r;
                var outflow=hook2+Local(-.16f*s,-.36f)*r-actor.velocity*2.95f;
                Plume(train,train+tangent*r,hook2,outflow,43+18*lift,c,
                    (.29f+.44f*lift)*o,-wind*weight,.13f);
                if(!quiet)
                    Plume(coral,coral+Local(.31f*s,.07f)*r,coral+Local(.38f*s,-.25f)*r,
                        coral+Local(-.11f*s,-.32f)*r,19+11*lift,gold,o*(.19f+.49f*lift),beat,.12f);
                if(at is >=0 and <24){
                    float lean=tilt+s*(.78f-.85f*spread);
                    var pull=waist+Local(.48f*s*spread,.11f+.29f*spread)*r;
                    TideFX.Stamp(Sigil.SlashArc,pull,X(r*(.57f+1.29f*spread),r*(.73f+1.06f*spread)*weight),
                        lean,c,.79f*weight*o,wind,bleach,true,s*face<0);
                    Rill(waist,s>0?.66f:2.35f,-1.61f*s,r*(.53f+.74f*spread),r*1.41f,.87f,
                        37*weight,gold,.77f*o,-wind,bleach,tilt);
                }
                Scatter(916+s,train,tangent*11,Sigil.Petal,c,lead?13:6,6.04f,37,15,.13f,at);
                Shed(919+s,coral,Local(s*1.42f,-1.14f),Sigil.Petal,c,3,2.45f,33,12,.14f,19);
            }
            if(!front&&fan)Breath(waist,c,r*2.4f,r*.84f,tilt,.57f);
        }
    }
}

