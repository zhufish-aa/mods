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
        void Organ(bool front)
        {
            int bar=Mod(t,128),stage=Mod(t,768)/128;
            int index=bar/32;
            bool pipes=stage is 0 or 1 or 3 or 4;
            var brass=Tint(Brass,c,.11f);
            var crown=A(.03f,-.858f+.046f*Cos(2*cycle-2.66f));
            if(!front){
                TideFX.Stamp(Sigil.SmokePuff,crown,X(116+64*power,61+38*power),tilt,c,.44f*o,wind);
                for(int side=-1;side<=1;side+=2){
                    var mount=A(side*(.378f+.034f*Cos(cycle+side)),side<0?-.146f:-.093f);
                    Canticle(side,mount,pipes,stage,bar,brass);
                }
                return;
            }
            if(t<0)return;
            // The two original gilded pipe sockets are on the actor, not
            // duplicated into another row of floating organ tips.
            if(pipes){
                int side=stage is 0 or 3?-1:1;
                var mouth=A(.018f+.21f*side,-.66f+.04f*Cos(2*cycle-2.66f));
                float draw=EaseInCubic((bar-5)/46f)*(1-EaseOutExpo((bar-51)/9f));
                Flare(mouth,Dir(-PI/2),19+26*draw,brass,o*(.08f+.63f*draw),wind);
                Notice(mouth,bar-48,brass,23,.53f*o);
                Peak(mouth,bar-51,c,46,.83f*o,2);
            }else return;
            int armSide=index%2==0?1:-1;
            var hand=p+X(armSide*(56+7*index),48);
            int response=bar%32-9;
            if(index is 0 or 3||index==2&&Main.expertMode){
                Peak(hand,response,c,51,.81f*o);
                if(response is >=0 and <15){
                    float e=EaseOutExpo(response/18f);
                    TideFX.Infuse(Sigil.Crest,hand+X(armSide*11,13*e),X(30+56*e,28+47*e),tilt+armSide*.32f,
                        c,o*.74f,t,EaseInOutQuint(response/15f),armSide<0,.87f,Current.Breaker);
                }
                Scatter(396+armSide,hand,Local(2.8f*armSide,3.17f),Sigil.Foam,c,11,3.5f,19,8,.10f,response);
            }
        }

        void Fishes(bool front)
        {
            // The sheets contain the fish, not their wakes. Colour centroids
            // advance by 2pi/20 per frame. Luminous flukes lead, then split into
            // two opposing plumes; neither side crosses the shared pearl.
            int run=Mod(t,800);
            int line=run>=314&&run<570?(run-314)%64:-1;
            bool closing=line is >=27 and <43;
            float pass=closing?EaseInCubic((line-26)/16f):0;
            for(int k=0;k<2;k++){
                int s=k==0?1:-1;
                float a=cycle+(k==0?-2.73f:.15f);
                var dye=k==0?c:Cold;
                var jaw=Rad(a+2.26f,.33f);
                var side=Rad(a+.5f,.68f);
                var tip=Rad(a-.91f,.79f);
                if(front){
                    Flare(jaw,Dir(a+PI/2),19+22*power,dye,o*(.18f+.47f*power),beat);
                    Peak(jaw,epoch,dye,29,.66f*o,2);
                    Flare(side,Dir(a+1.38f),16+32*power,dye,o*(.39f+.26f*power),wind);
                    Peak(side,epoch,dye,51,.77f*o,2);
                    continue;
                }
                float wobble=Sin(beat*1.73f+k*.94f);
                float crest=.08f*kick+.045f*wobble;
                var knot=Rad(a+.09f,.72f+crest);
                var out1=Rad(a-.51f,1.18f+crest+.13f*power);
                var out2=Rad(a-1.16f,1.12f+.11f*Cos(beat+k));
                var end=Rad(a-1.68f-.13f*power,1.07f+.21f*kick);
                var drag=actor.velocity*(dash?2.41f:1.83f);
                // The bent silk fans widen during the release, not a constant ring.
                float alpha=(.54f+.32f*power)*o;
                Plume(knot,out1,out2-drag*.6f,end-drag,r*(.26f+.14f*power),dye,alpha,-wind-.08f*k);
                if(!quiet){
                    // With the body travelling clockwise the tail streams
                    // backwards, further from the pearl. The two sides lag
                    // differently. A secondary fin replaces the second ring.
                    var outwards=Rad(a-1.69f-.16f*power,1.37f+.13f*wobble)-drag*.82f;
                    var axis=(outwards-tip).SafeNormalize(U(Dir(a-1.62f)));
                    float fan=axis.ToRotation()+.73f+.13f*wobble;
                    var nib=Ply(Sigil.Mantle,tip,X(54,198),X(202,53),X(.61f+.19f*kick,.58f+.15f*power)*r,
                        fan,false,dye,o*(.56f+.22f*kick),t-11*k,.72f+.23f*power,.09f);
                    Shed(615+k,nib,axis*3.18f,Sigil.Petal,dye,3,2.94f,22,7,.055f,13);
                }
                if(epoch<22){
                    var root=Rad(a-.17f,.77f+.12f*open);
                    var w=r*(.41f+.68f*open);
                    TideFX.Stamp(Sigil.SlashArc,root,X(w,w*.74f),Dir(a-.44f+open*.37f),
                        dye,o*(.69f-.41f*ash),-wind,ash,true);
                }
                var drift=U(Dir(a-1.66f));
                Scatter(589+k,knot,drift*6.4f,Sigil.Petal,dye,14,5.62f,28,11,.045f);
                Scatter(595+k,tip,U(Dir(a-1.03f))*6.1f,Sigil.SharpSpark,dye,10,5.8f,20,6,.047f);
                if(closing){
                    var arm=Rad(a-.15f,1.03f-pass*.38f);
                    Plume(arm,Rad(a-.56f,1.41f-pass*.45f),Rad(a-1.01f,1.29f),Rad(a-1.51f,1.29f+pass*.19f),
                        28+17*pass,dye,o*(.32f+.51f*pass),wind+s);
                }
            }
        }
    }
}

