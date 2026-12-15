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
        void Capstan(bool front)
        {
            var m=HighTime.Read(id,phase,t);
            int tooth=m.Age-m.Climax+48;
            bool spool=t>0&&!m.Open&&tooth is >=0 and <=101;
            float s=m.Flow;
            float engage=spool&&tooth>=13?(tooth<48?.34f*EaseInCubic((tooth-12)/36f):1-Ramp(83,99,tooth)):0;
            float windup=spool?EaseInCubic((tooth-12)/36f):load;
            float spring=spool?EaseOutExpo((tooth-89)/17f):kick;
            var eye=A(-.187f+.034f*Cos(cycle+3.1f),-.134f+.047f*Cos(cycle+.23f));
            var shell=A(.405f,-.343f);
            var hinge=A(.819f,-.505f);
            var arm=A(-.909f+.043f*Cos(cycle+2.1f),.535f+.081f*Cos(cycle+1.03f));
            var mint=Tint(Voices[12],c,.14f);
            if(front){
                Finger(hinge,Brass,Dir(-.8f),46,.76f);
                Finger(eye,mint,Dir(3.01f),33);
                Finger(arm,c,Dir(2.47f),28,.71f);
                if(spool&&tooth>=13){
                    Peak(shell,tooth-48,mint,44,.9f*o);
                    Peak(hinge,tooth-90,Brass,61,.86f*o);
                    if(tooth is >=90 and <=99)
                        TideFX.Stamp(Sigil.Fissure,hinge,X(56,43),Dir(-.47f+spring*.9f),c,.69f*o,
                            wind,EaseInOutQuint((tooth-91)/8f));
                }
                return;
            }
            // The escapement belongs to the shell, never to the full firing
            // circle: the two empty positions between the Orbit shots stay empty.
            var size=r*(.61f+.21f*power+.22f*windup*engage);
            float rotation=Dir(beat*.29f+s*(windup*1.37f-spring*.55f));
            TideFX.Stamp(Sigil.SmokePuff,shell,X(2.09f*size,1.83f*size),tilt,c,.57f*o,wind);
            TideFX.Stamp(Sigil.RuneCircle,shell,X(2.15f*size,1.88f*size),rotation,c,
                o*(.36f+.49f*engage+.15f*power),wind,.22f,true);
            Rill(shell,Dir(-1.82f+s*spring*.33f),s*face*1.93f,size*.87f,size*1.29f,
                .93f,31,mint,o*(.34f+.37f*power+.26f*engage),-wind,.1f);
            if(!quiet&&epoch<23)
                Rill(shell,Dir(.84f-s*open*.43f),-s*face*1.73f,size*1.24f,size*(.91f+.31f*open),
                    .86f,22,c,o*.74f,beat,ash);
            var flex=Local(-.16f+.21f*Sin(beat*2.03f),.34f+.21f*power)*r;
            var back=arm+Local(.53f,.73f)*r-actor.velocity*1.4f;
            Plume(arm,arm+flex,back,back+Local(.62f,-.27f)*r,23,c,o*(.35f+.44f*power),-beat);
            Breath(arm,mint,107,43,Dir(.56f));
            Scatter(820,hinge,Local(4.38f,-3.9f),Sigil.Shard,c,16,6.2f,31,13,.18f);
            if(spool){
                Scatter(821,eye,Local(-3.53f,.05f),Sigil.SharpSpark,mint,13,4.1f,19,8,.036f,tooth-48);
                Scatter(822,hinge,Local(5.3f,-1.9f),Sigil.SharpSpark,c,17,8.11f,22,7,.083f,tooth-90);
            }
            Shed(823,arm,Local(-1,.24f),Sigil.Shard,mint,3,1.7f,24,8,.16f,19);
        }

        void Mangrove(bool front)
        {
            var m=HighTime.Read(id,phase,t);
            bool raise=t>0&&!m.Open&&m.Age>=m.Climax-37;
            var crown=A(.014f,-.928f-.039f*Sin(cycle));
            var knot=A(-.066f,-.31f);
            var berry=Dye(0x301C28,0xF96623,0xFFFBC5);
            if(front){
                Finger(knot,berry,Dir(-2.92f),31,.68f);
                Finger(crown,c,Dir(-1.73f),54,.81f);
            }else{
                TideFX.Stamp(Sigil.SmokePuff,knot,X(r*1.82f,r*1.31f),tilt,c,o*(.38f+.36f*load),wind);
                if(epoch<23){
                    TideFX.Stamp(Sigil.TornRing,crown,X(r*(.61f+1.01f*open),r*(.22f+.58f*open)),
                        tilt-.28f+.32f*open,c,.71f*o,wind,ash,true);
                    Rill(knot,Dir(-2.53f),1.88f,r*.71f,r*(.89f+.39f*open),.84f,23,c,.74f*o,-beat,ash);
                }
                Shed(830,crown,X(.7f,-2.11f),Sigil.Petal,c,4,2.9f,41,11,.12f,16);
            }
            for(int k=0;k<2;k++){
                float s=k==0?-1:1;
                // Roots reach at different rates. The left palm comes to rest
                // lower, so the fingers are never reflected copies.
                var hand=k==0?A(-.735f+.037f*Cos(cycle-1.32f),.207f+.069f*Sin(cycle-.28f)):
                    A(.661f+.046f*Cos(cycle),.163f+.073f*Sin(cycle-.48f));
                if(front){
                    Finger(hand,c,Dir(s*.57f+1.12f),47,.81f);
                    if(epoch<19){
                        var blossom=hand+Local(.09f*s,.09f)*r;
                        TideFX.Stamp(Sigil.Petal,blossom,X(22+13*open,28+15*open),tilt+s*(.75f+open*.53f),
                            berry,o*.71f,wind,EaseInOutQuint(epoch/19f));
                    }
                    continue;
                }
                RootSong(hand,k,raise);
            }
        }

        void Eclipse(bool front)
        {
            var m=HighTime.Read(id,phase,t);
            int tick=m.Age-m.Climax+53;
            bool wheel=t>0&&!m.Open&&tick is >=8 and <=96;
            float hand=m.Flow;
            float twist=wheel?hand*.58f*Unit((tick-53)/40f):.21f*Sin(beat*.97f);
            var sun=A(.034f,-.628f);
            var lobe=A(-.744f+.08f*Cos(cycle-2.2f),-.522f+.049f*Cos(cycle+1.56f));
            var wing=A(.761f+.089f*Cos(cycle+.93f),-.537f+.057f*Cos(cycle+1.49f));
            var black=Dye(0x150F26,0xC64321,0xFFF1BB);
            if(front){
                Finger(lobe,c,Dir(-1.99f),49);
                Finger(wing,c,Dir(-.78f),47,.83f);
                // Leave the eclipsed centre completely black. The short-lived
                // hot rim follows the direction of the real rotating volley.
                var socket=sun+U(-.87f+twist)*r*.232f;
                Flare(socket,.61f+twist,23+18*power,c,o*(.36f+.46f*power),beat);
                Peak(socket,epoch,c,31,.82f*o);
                return;
            }
            TideFX.Stamp(Sigil.SmokePuff,sun,X(1.37f*r,1.07f*r),tilt,black,o*.68f,wind);
            float heat=wheel?(tick<53?.33f*EaseInCubic((tick-8)/45f):1-Ramp(79,95,tick)):power;
            float total=Max(power,heat);
            Rill(sun,-2.83f+twist,-hand*1.69f,.39f*r,r*(.61f+.21f*total),.84f,37,c,
                o*(.52f+.31f*total),wind,.09f);
            Rill(sun,-1.85f-twist*.61f,hand*1.91f,.48f*r,r*(.67f+.19f*total),.92f,21,Brass,
                o*(.47f+.29f*total),-wind,.18f);
            int rays=phase==0?5:6;
            for(int k=0;k<rays;k++){
                float phi=m.Act*.52f+k*Tau/rays+twist;
                var v=U(phi);
                var tangent=N(v)*hand;
                float scale=.47f+.22f*total+.09f*Sin(beat+3.19f*k);
                var foot=sun+v*(.28f*r);
                var jet=sun+v*scale*r+tangent*(.22f*r);
                var windward=jet+tangent*(.36f*r)-v*(.16f*r);
                if(total>.15f&&(!wheel||tick>=53))Plume(foot,foot+v*r*.31f,jet,windward,
                    26,c,o*(.31f+.57f*total),-wind+.28f*k);
                Scatter(850+k,foot,tangent*5.23f+v*1.83f,Sigil.SharpSpark,Brass,7,5.3f,23,7,.09f);
            }
            Breath(sun,c,188,122,tilt+twist,.62f);
            Scatter(858,lobe,Local(-4.7f,-2.51f),Sigil.Shard,black,12,5.4f,28,12,.16f);
            Scatter(859,wing,Local(3.27f,-2.66f),Sigil.Shard,c,12,6.3f,31,11,.19f);
        }
        void KeelCity(bool front)
        {
            var m=HighTime.Read(id,phase,t);
            var run=HighRun.For(m);
            bool cutting=t>0&&dash&&run.Dashing(m.Age);
            bool arch=t>0&&!m.Open&&m.Age>=m.Climax-41;
            int gate=m.Act==0?10:8;
            int blow=cutting?Mod(m.Age-run.Go,gate):1000;
            var brow=A(-.952f,-.017f+.05f*Cos(cycle-1.27f));
            var fin=A(.846f+.218f*Cos(cycle-1.86f),.76f+.074f*Cos(cycle+1.99f));
            var tail=A(.926f+.197f*Cos(cycle+1.59f),-.648f+.063f*Cos(cycle+1.88f));
            var city=A(-.023f+.024f*Cos(cycle+.08f),-.224f+.033f*Cos(cycle+1.41f));
            var vent=A(-.18f,-.26f);
            if(front){
                Finger(brow,c,Dir(3.06f),49,.9f);
                Finger(city,Brass,Dir(-.18f),31,.76f);
                Finger(tail,c,Dir(-1.08f),39,.72f);
                if(cutting){
                    Peak(vent,blow,c,44,.77f*o,2);
                    Scatter(866,vent,X(-face,-5.9f),Sigil.Foam,c,10,5.1f,24,11,.25f,blow);
                }
                return;
            }
            var belly=A(-.09f,.36f);
            TideFX.Stamp(Sigil.SmokePuff,belly,X(r*2.16f,r*.84f),tilt,c,o*(.36f+.33f*power),wind);
            var drift=-actor.velocity*(cutting?2.77f:1.31f);
            var crest=brow+Local(-.09f,-.12f)*r;
            var breast=belly+Local(-.62f,.06f)*r;
            var back=belly+Local(.21f,.52f+.12f*Sin(beat*1.49f))*r+drift;
            float mass=cutting?1:.27f+.59f*power;
            Plume(crest,brow+Local(-.29f,.25f)*r,breast+Local(-.18f,.15f)*r,
                back,54,c,mass*.89f*o,-wind);
            Plume(breast,breast+Local(.31f,.35f)*r,back,
                fin+Local(.51f,.21f)*r+drift,33,c,(.36f+.5f*mass)*o,beat);
            if(mass>.39f){
                var rolled=brow+Local(-.04f,-.08f)*r;
                var browLip=SaltLip(rolled,X(r*(.67f+.45f*mass),r*(.52f+.28f*mass)),
                    tilt-.09f*face,face<0,c,mass*.89f*o,t,.44f+.52f*mass,.04f);
                if(!quiet){
                    var foot=breast+Local(.21f,.04f)*r;
                    TideFX.Infuse(Sigil.Crest,foot,X(r*.99f,r*.53f),tilt+.31f*face,
                        c,mass*.71f*o,t-7,.14f,face<0,.62f+.31f*mass,Current.Spill);
                }
                Shed(868,browLip,Local(-2,-3.63f)+drift*.10f,Sigil.Foam,c,8,5.13f,29,12,.28f,8);
            }
            var reach=tail+Local(.49f,-.24f)*r;
            var notch=reach+Local(.24f,.15f)*r+drift;
            Plume(tail,reach,notch,notch+Local(.19f,.51f)*r,28,c,o*(.42f+.39f*power),wind);
            Breath(tail,c,187,102,Dir(-.45f));
            Breath(fin,c,135,51,Dir(.61f),.53f);
            Scatter(869,tail,Local(4.1f,-2.33f),Sigil.Foam,c,17,6.21f,35,11,.25f);
            Scatter(870,city,Local(.31f,-2.74f),Sigil.SharpSpark,Brass,9,3.1f,17,6,-.06f);
            if(arch||cutting){
                float thrust=cutting?1-EaseInOutQuint(blow/(float)gate):power;
                if(thrust>.03f){
                    var lip=vent-X(0,r*(.45f+.31f*thrust));
                    Plume(vent,vent+X(6,-37),lip+X(-22,-17),lip+drift+X(11,-18),
                        43,c,o*thrust*.81f,-wind);
                    TideFX.Infuse(Sigil.Foam,lip,X(31,47+23*thrust),tilt-.81f,c,o*.72f*thrust,
                        -t,force:.81f,motion:Current.Fall);
                }
            }
        }
    }
}

