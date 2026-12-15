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
        // Lotus calyx. The white jewel stays in the flower and is never
        // duplicated as a second projectile. Actual pods handle their own rip.
        void Calyx(bool front)
        {
            int part=Mod(t,762),bar=part%100;
            bool garden=t>=0&&part<300;
            int maturity=garden?bar-45:1000;
            int breakage=garden?bar-72:1000;
            float seal=garden?EaseInCubic((bar-23)/22f)*(1-EaseInOutQuint((bar-45)/17f)):load;
            float release=garden&&breakage>=0?1-EaseInOutQuint(breakage/16f):0;
            var nacre=Tint(c,Voices[14],.62f);
            var pearl=A(.011f,-.328f);
            var throat=A(.021f,.084f);
            var stem=A(.181f,.607f+.091f*Cos(cycle+.47f));
            int bloom=breakage is >=0 and <20?breakage:epoch;
            if(front){
                Finger(pearl,nacre,Dir(.04f),51,.83f);
                Flare(throat,Dir(1.42f),29+31*seal,c,o*(.23f+.59f*seal),wind);
                Peak(throat,maturity,c,37,.81f*o,2);
                Peak(pearl,breakage,c,48,.74f*o,3);
                if(t>=0&&part>=522)Finger(stem,c,Dir(-.17f),31,.77f);
            }else{
                TideFX.Stamp(Sigil.SmokePuff,throat,X(r*2.11f,r*.98f),tilt,c,o*(.44f+.38f*power),wind);
                var tail=stem+Local(.32f,.17f)*r;
                var drop=tail+Local(-.31f,.28f+.13f*Sin(beat))*r-actor.velocity*1.89f;
                Plume(stem,tail,drop,drop+Local(-.51f,-.13f)*r,29,c,.41f*o,wind);
                Breath(stem,c,r*1.97f,r*.61f,tilt,.61f);
                Shed(921,stem,Local(.51f,2.19f),Sigil.Foam,c,5,3.73f,25,9,.08f,14);
            }
            for(int s=-1;s<=1;s+=2){
                var tip=s<0?A(-.70f+.078f*Cos(cycle-1.77f),-.742f+.092f*Cos(cycle-2.67f)):
                    A(.851f+.094f*Cos(cycle+1.56f),-.721f+.107f*Cos(cycle-2.69f));
                var lip=A(s*(.87f+.051f*Sin(beat*2.17f+s)),-.13f+.11f*Sin(cycle+.73f*s));
                var axis=Local(.23f*s,-.41f);
                int lag=bloom-(s==1?3:0);
                float gain=EaseOutExpo((lag+1)/19f);
                float burn=EaseInOutQuint((lag-5)/16f);
                if(front){
                    Flare(tip,Dir(-1.64f+s*.37f),23+29*power,nacre,o*(.32f+.38f*power),beat);
                    if(seal>.01f){
                        var seam=Vector2.Lerp(tip,pearl,.31f+.59f*seal);
                        Plume(seam,seam-axis*31,tip+Local(-.19f*s,-.14f)*r,tip,
                            13+9*seal,nacre,o*.68f*seal,-wind);
                    }
                    Scatter(923+s,tip,axis*6.53f,Sigil.SharpSpark,nacre,9,3.58f,21,6,-.11f,lag);
                }else{
                    // The lower petals hinge against the throat. Their
                    // narrowing before the split is not a second explosion.
                    float draw=seal*(1-.22f*s);
                    float bend=s*(.36f+.29f*release-.31f*draw+.067f*Sin(cycle+s));
                    var cheek=A(.54f*s,-.034f);
                    var veil=X(.48f+.14f*release-.12f*draw,.69f+.17f*release)*r;
                    Ply(Sigil.Sepal,cheek,X(102,199),X(207,58),veil,
                        tilt+face*bend,s*face<0,nacre,o*(.35f+.16f*draw+.21f*release),
                        t+s*7,.53f+.42f*release,.11f);
                    var curl=tip+Local(s*(.60f-.52f*seal),-.23f-.16f*power)*r;
                    var wall=lip+Local(.25f*s,.18f)*r;
                    Plume(tip,curl,wall,wall+Local(-.28f*s,.52f)*r-actor.velocity*2,41+16*release,
                        c,o*(.29f+.39f*power+.17f*release),-wind*s,.13f);
                    if(lag is >=0 and <21){
                        var reach=lip+Local((.22f*gain-.32f)*s,-.51f-.14f*gain)*r;
                        var span=r*(.37f+.69f*gain);
                        var nib=Ply(Sigil.Calyx,lip,X(89,170),X(207,62),X(span*.79f,span*.94f),
                            Dir((s<0?PI:0)-s*(.16f+.37f*gain))+.74f,false,
                            Tint(c,nacre,.21f),.76f*o,t+5*s,.74f,burn);
                        Scatter(9421+s,nib,axis*4.18f,Sigil.Petal,nacre,5,3.61f,29,11,.069f,lag-4);
                        Plume(lip,wall,reach,tip+axis*78,37,nacre,.77f*o,beat,burn);
                    }
                    Scatter(927+s,lip,Local(4.37f*s,-1.63f),Sigil.Petal,c,10,5.7f,36,14,.154f,lag);
                    Shed(930+s,tip,Local(1.15f*s,-1.04f),Sigil.Petal,nacre,3,1.73f,32,9,-.036f,18);
                }
            }
        }

        // Compass angular motion follows the server's 20..38 smooth step;
        // only the housing continues to recoil during the locked hold.
        void Sextant(bool front)
        {
            int part=Mod(t,864),bar=part%88;
            bool compass=t>=0&&part<352;
            float sign=part/88%2==0?1:-1;
            float tick=bar-14;
            float seek=compass?MathHelper.SmoothStep(0,1,Unit((tick-20)/18f)):0;
            float turn=sign*.285f*seek*(1-EaseInOutQuint((bar-69)/18f));
            float pin=compass?EaseInCubic((tick-28)/12f)*(1-EaseInOutQuint((tick-46)/15f)):load;
            int stop=compass?bar-52:1000;
            var eye=A(.161f,-.045f-.02f*Sin(cycle));
            var disc=A(.032f,-.043f);
            var crown=A(.084f,-.879f);
            var amber=Tint(Brass,c,.15f);
            if(front){
                Flare(eye,Dir(turn),26+26*pin,c,o*(.36f+.52f*pin),wind);
                // The Compass pivot can have separated from the eye.
                // Its Fire event owns the white peak; keep this pupil quiet.
                if(!compass)Peak(eye,epoch,c,42,o*.84f);
                if(stop is >=0 and <5)
                    Flare(crown,Dir(-PI*.5f),19,Forecast(amber),.38f*o,beat);
                Finger(crown,amber,Dir(-PI*.5f),47,.71f);
                if(compass&&bar is >=34 and <62){
                    float moving=1-Unit((bar-52)/10f);
                    var hinge=Rad(-.46f+turn,.72f);
                    Rill(disc,Dir(turn-.44f),-.61f*sign,r*.76f,r*.65f,.95f,
                        18,c,o*.66f*moving,wind);
                    Flare(hinge,Dir(turn+.62f),33,amber,o*.67f*moving,beat);
                }
            }else{
                float heading=tilt+turn;
                float roll=compass?(-.17f*load*sign+turn*1.89f):wind*.64f;
                TideFX.Stamp(Sigil.SmokePuff,disc,X(r*2.43f,r*2.14f),heading,c,o*(.33f+.48f*power),wind);
                // Expose a widening register as the pointer rotates. The
                // metal is rigid; only the reflection crawls across its teeth.
                float stopLift=compass?EaseOutExpo((bar-14)/31f):1;
                float register=compass?.13f+.16f*stopLift+.19f*kick:.31f+.42f*power;
                float step=compass?-.25f+1.48f*EaseInOutQuint((bar-14)/46f):1.44f*Fract(t/54f)-.21f;
                Inlay(Sigil.RuneCircle,disc,X(r*(2.47f-.29f*pin),r*(2.24f+.12f*pin)),
                    heading+roll+wind*.13f,false,c,o*register,t,.25f-.16f*power,step);
                if(!quiet&&(!compass||bar>=61)){
                    // The two uneven copper bearings face one another rather
                    // than closing into a full rim. Turn, latch, then slip back.
                    float recoil=compass?EaseOutExpo((bar-60)/9f)*(1-EaseInOutQuint((bar-70)/17f)):kick;
                    float bank=turn+sign*(.14f*pin-.27f*recoil);
                    float dial=tilt+.17f*Sin(beat*.58f)+bank;
                    var span=X((3.64f-.37f*pin+.41f*recoil)*r,(2.69f+.36f*pin)*r);
                    float glint=compass?-.18f+1.31f*EaseOutExpo((bar-61)/23f):-.21f+1.4f*Fract(t/27f);
                    Inlay(Sigil.Meridian,disc,span,dial-.36f,false,amber,
                        o*(compass?.25f*recoil:.32f+.45f*power),-t,.13f,glint);
                    Inlay(Sigil.Meridian,disc+Local(-.07f,.04f)*r,span*.89f,
                        tilt+.45f-bank*.81f,true,c,o*(compass?.27f*recoil:.28f+.46f*power),t,.19f,1-glint);
                    var needle=disc+X(span.X*.32f,-span.Y*.046f).RotatedBy(dial-.36f);
                    var tangent=U(dial+.91f)*sign;
                    if(compass){
                        if(bar is >=61 and <66)
                            Flare(needle,dial+.91f,23,amber,o*.68f,wind);
                        Scatter(9453,needle,tangent*5.7f,Sigil.Shard,amber,6,4.68f,24,8,.18f,bar-61);
                    }
                }
                Breath(disc,c,r*2.46f,r*1.63f,heading-.21f,.64f);
                Scatter(935,crown,Local(-sign*2.71f,-4.1f),Sigil.SharpSpark,c,14,5.71f,23,7,-.064f);
            }
            for(int s=-1;s<=1;s+=2){
                var shoe=s>0?A(.813f,.865f+.055f*Cos(cycle-1.38f)):
                    A(-.838f,.858f+.054f*Cos(cycle-1.80f));
                var pivot=A(s*.659f,-.03f);
                float bearing=Dir(turn+(s==1?.06f:PI-.29f));
                var tangent=U(bearing+sign*PI*.5f);
                if(front){
                    Finger(shoe,amber,bearing-.33f*s,27,.71f);
                    Flare(pivot,bearing,25+23*power,c,o*(.33f+.51f*power),beat);
                }else{
                    Rill(disc,bearing,-sign*(.91f+.63f*power),r*.93f,r*(1.34f+.17f*s),
                        .92f,38,c,o*(.33f+.39f*power),wind,.13f);
                    if(epoch<23){
                        var hinge=disc+U(bearing)*(r*(.69f+.43f*open));
                        TideFX.Stamp(Sigil.SlashArc,hinge,X(r*(.64f+.58f*open),r*.66f),
                            bearing+.52f*sign,amber,(compass?.39f:.73f)*o,beat,ash,true);
                    }
                    Plume(shoe,shoe+Local(.19f*s,.13f)*r,shoe+tangent*27,shoe+tangent*71-actor.velocity*2,
                        23,amber,o*(.35f+.32f*power),-wind);
                    Scatter(940+s,pivot,tangent*4.9f,Sigil.Shard,amber,11,6.19f,32,11,.21f);
                    Shed(944+s,shoe,Local(s*1.7f,2.51f),Sigil.SharpSpark,c,4,3.1f,16,6,.19f,14);
                }
            }
        }
    }
}
