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
        void Lamp(bool front)
        {
            // The lamp is below the bell, not at the centre of the umbrella.
            // Its weight pulls the luminous filaments and the spots of pollen
            // in different directions as the lamp reverses at its two extremes.
            var crown=A(-.382f+.029f*Cos(cycle-.66f),-.478f+.021f*Cos(cycle-.73f));
            var eye=A(-.827f,.01f+.021f*Cos(2*cycle-2.93f));
            var bulb=A(-.506f+.077f*Cos(cycle+3.07f),.508f+.054f*Cos(cycle-1.52f));
            var ray=A(.89f+.18f*Sin(cycle-.24f),.77f+.08f*Cos(cycle-1.02f));
            if(front){
                Finger(eye,Brass,Dir(2.8f),31,.74f);
                Finger(bulb,Brass,Dir(1.27f),43,.91f);
                Finger(crown,c,Dir(-1.36f),43,.76f);
                Pendulum(bulb);
                return;
            }
            var shade=crown+Local(.31f,.28f)*r;
            TideFX.Stamp(Sigil.SmokePuff,shade,X(r*1.92f,r*1.17f),tilt-.4f,c,o*(.45f+.31f*load),beat);
            if(power>.07f||epoch<24){
                var v=epoch<24?open:.7f*(1-load);
                var rotor=epoch<24?ash:0;
                TideFX.Stamp(Sigil.RuneCircle,crown,X(r*(1.11f+.54f*v),r*(.71f+.39f*v)),
                    tilt+beat*.28f,c,.68f*o,wind,.19f+.65f*rotor,true);
                Rill(crown,Dir(3.46f+v*.3f),face*2.7f,r*.57f,r*(.79f+.37f*v),.79f,31,
                    Brass,o*(.45f+.33f*power),-beat,rotor,tilt);
            }
            for(int k=0;k<3;k++){
                if(quiet&&k==1)continue;
                var start=k switch {0=>bulb,1=>eye,_=>ray};
                float sway=Sin(beat*1.13f+k*1.42f);
                float s=k==2?1:-1;
                float drift=k==2?.57f:k==1?.43f:.77f;
                var bend=start+Local((.29f+.11f*sway)*s,-.07f)*r;
                var back=start+Local((.46f-.18f*load)*s,.36f+.13f*sway)*r;
                var end=start+Local((.09f+.19f*sway)*s,.16f+drift+.29f*power)*r-actor.velocity*1.36f;
                Plume(start,bend,back,end,k==1?15:24,c,o*(.41f+.42f*power),wind+k*.12f);
                if(epoch<25)
                    Plume(start,bend+Local(.13f*s,-.22f)*r,back+Local(.46f*s,0)*r,
                        end+Local(.11f*s,.27f)*r,21,Brass,.68f*o,-wind,ash);
                Scatter(730+k,start,Local(s*1.19f,4.93f),Sigil.Petal,c,11,3.45f,32,11,.16f);
                Shed(737+k,bend,Local(-.33f,-1.21f),Sigil.SharpSpark,Brass,3,1.7f,26,5,-.06f,21);
            }
            Breath(bulb,c,124,51,tilt-.36f);
        }

        void Kite(bool front)
        {
            var run=new EbbRun(2,t,phase,Main.expertMode,mark);
            int b=run.Local;
            bool dive=run.Enabled;
            float fold=run.Warn?EaseInCubic((b-43)/24f):load;
            var left=A(-.716f+.053f*Cos(cycle+1.36f),-.928f+.136f*Cos(cycle+1.48f));
            var right=A(.821f+.039f*Cos(cycle*2-2.84f),-.37f+.167f*Cos(cycle+1.59f));
            var beak=A(-.673f+.05f*Cos(cycle+1.09f),.079f+.065f*Cos(cycle+1.37f));
            var keel=A(.856f+.101f*Cos(cycle-2.59f),.951f+.049f*Cos(cycle*2-1.19f));
            if(front){
                Finger(beak,Brass,Dir(PI),33,.64f);
                Finger(left,c,Dir(-.97f),52,.91f);
                Finger(right,c,Dir(.6f),44,.88f);
                return;
            }
            var after=actor.velocity*2.76f;
            for(int k=0;k<2;k++){
                var tip=k==0?left:right;
                float s=k==0?-1:1;
                var sweep=tip+Local(.38f+.11f*power,-.22f-.21f*fold)*r;
                var spread=tip+Local(.94f-.23f*fold,s*.48f)*r;
                var tail=spread+Local(.23f,1.14f+.27f*s)*r-after;
                float opacity=o*(.31f+.48f*power+(dash?.13f:0));
                Plume(tip,sweep,spread,tail,29+14*power,c,opacity,-wind+s);
                bool diving=dash&&dive&&b is >=68 and <101;
                Pinion(tip,k,diving?b-68:epoch,diving);
                if(epoch<24){
                    Rill(tip,Dir(s*.61f),-face*s*1.74f,r*.38f,r*(.73f+open*.34f),.80f,
                        22,Brass,.69f*o,-beat,ash);
                }
                var tangent=Local(4.7f*s,-2.9f);
                Scatter(745+k,tip,tangent,Sigil.Feather,c,15,7.2f,30,14,.12f);
                Shed(748+k,tip,tangent*.42f,Sigil.Feather,c,3,2.13f,31,12,.096f,dash?7:20);
            }
            Breath(keel,c,131,65,Dir(.85f));
            Plume(keel,keel+Local(.13f,.27f)*r,keel+Local(.51f,.33f)*r-after,
                keel+Local(.76f,.19f)*r-after,19,Brass,o*(.31f+.42f*power),beat);
        }

        void Porcelain(bool front)
        {
            int q=Mod(t,624);
            bool throws=q>=288&&q<432;
            var heart=A(-.117f,-.179f);
            float swing=Sin(cycle);
            for(int k=0;k<2;k++){
                float side=k==0?-1:1;
                var top=k==0?A(-.774f+.075f*swing,-.812f-.095f*Cos(cycle)):
                    A(.773f-.078f*swing,-.935f-.095f*Cos(cycle));
                var foot=k==0?A(-.638f+.069f*Cos(cycle-1.42f),.538f+.072f*Cos(cycle+2.77f)):
                    A(.731f+.035f*Cos(cycle+1.29f),.683f+.078f*Cos(cycle+2.95f));
                float strain=R(k+3)*.18f+.24f+.57f*power;
                if(front){
                    Finger(top,c,Dir(side*1.31f),40);
                    Finger(foot,Brass,Dir(.23f+side*.63f),34,.68f);
                    if(epoch<18){
                        var vein=Vector2.Lerp(top,heart,.23f+.15f*open);
                        TideFX.Stamp(Sigil.Fissure,vein,X(51,43),side*.56f+tilt,Brass,o*.80f,wind,
                            EaseInOutQuint(epoch/18f),false,k==0);
                    }
                    continue;
                }
                float j=(throws?.39f:.17f)*Sin(beat*2.59f+side*1.66f);
                var beyond=top+Local(side*(.59f-.26f*load+j),.32f)*r;
                var arc=foot+Local(side*(.67f-.31f*load),-.22f+j)*r;
                Plume(top,beyond,arc,foot,26,c,o*strain,-wind+side);
                Plume(foot,arc+Local(side*.14f,.25f)*r,beyond,top,16,Brass,o*strain*.66f,beat);
                if(epoch<23){
                    Enamel(Vector2.Lerp(foot,top,.44f)+Local(side*.18f,.05f)*r,k,throws);
                }
                Scatter(757+k,top,Local(side*4.1f,-3.5f),Sigil.Shard,c,14,6.1f,28,13,.21f);
                Scatter(765+k,foot,Local(side*2.7f,3.1f),Sigil.SharpSpark,Brass,9,4.2f,19,8,.18f,epoch-2);
                Shed(769+k,foot,Local(side,-.29f),Sigil.Shard,c,3,2.36f,20,9,.14f,23);
            }
            if(front)Finger(heart,Brass,tilt,41);
            else{
                TideFX.Stamp(Sigil.SmokePuff,heart,X(r*1.9f,r*1.27f),tilt,c,o*.52f,beat);
                Breath(heart,c,r*2.82f,r*1.16f,tilt+.42f);
            }
        }
        void Furnace(bool front)
        {
            int part=Mod(t,648);
            bool breath=t>=0&&part is >=241 and <=372;
            int flame=part-261;
            bool active=breath&&flame is >=0 and <=84;
            int pulse=active?flame%5:1000;
            float press=breath?EaseInCubic((flame+20)/20f)*(1-EaseInOutQuint((flame-83)/28f)):power;
            var jaw=A(-.961f+.051f*Cos(cycle+.8f),-.186f+.091f*Cos(cycle-.11f));
            var throat=A(-.479f+.049f*Cos(cycle+2.64f),-.114f+.048f*Cos(cycle-.14f));
            var crown=A(.49f+.052f*Cos(cycle-2.87f),-.841f+.085f*Cos(cycle-2.55f));
            var mane=A(.384f+.06f*Cos(cycle-2.82f),-.587f+.09f*Cos(cycle-2.41f));
            // Embers depart from the physical centre. The snout is allowed
            // to breathe, not to draw a fictitious persistent damage cone.
            var aim=breath?U(new BellowsPitch(Math.Clamp(part,261,341),phase,Main.expertMode).Angle):
                dash?actor.velocity.SafeNormalize(-Vector2.UnitY):Local(-1,-.09f);
            var cheek=N(aim);
            if(front){
                Finger(crown,Brass,Dir(-1.38f),46,.73f);
                Plume(mane,A(.55f,-.70f),crown+Local(-.09f,.16f)*r,crown+Local(.12f,-.17f)*r,
                    12+7*press,Brass,o*(.39f+.27f*press),-.61f*beat);
                Finger(throat,c,Dir(-2.91f),45,.9f);
                Flare(jaw,aim.ToRotation(),19+34*press,Brass,o*(.17f+.59f*press),beat);
                if(breath){
                    Peak(jaw,flame,c,69,.81f*o,3);
                    if(active)Bellows(flame,pulse);
                    else if(press>.08f){
                        var lips=Vector2.Lerp(throat,jaw,.71f);
                        Plume(lips,throat+Local(-.29f,-.14f)*r,throat+Local(-.03f,.17f)*r,throat,
                            21,c,press*o*.72f,-wind);
                    }
                }
                return;
            }
            TideFX.Stamp(Sigil.SmokePuff,throat,X(r*1.45f,r*1.21f),tilt,c,o*(.33f+.49f*press),beat);
            float lean=Sin(beat*1.91f);
            var plume=crown+Local(.47f,-.33f)*r;
            var windward=plume+Local(.23f+.28f*lean,-.14f-.23f*press)*r-actor.velocity*1.39f;
            Plume(crown,crown+Local(-.04f,-.49f)*r,plume,windward,39+16*press,c,o*(.41f+.46f*press),-wind);
            if(!quiet)Plume(crown,plume+Local(.02f,.14f)*r,windward,windward+Local(.21f,-.47f)*r,
                21,Brass,o*(.34f+.37f*press),beat);
            Shed(792,crown,Local(.97f,-2.78f),Sigil.SharpSpark,Brass,5,3.3f,30,7,-.056f,11);
            if(press>.04f){
                var pivot=jaw-aim*(17*press);
                for(int k=-1;k<=1;k+=2){
                    var outflow=jaw+aim*(r*(.29f+.13f*k)*press)+cheek*(k*16);
                    var spill=outflow+cheek*(k*(14+lean*7));
                    var pull=jaw+cheek*(k*39)-aim*27;
                    Plume(pivot,outflow,spill,pull,33+8*k,c,.81f*o*press,wind+k*.27f);
                    TideFX.Stamp(Sigil.Fissure,pull,X(31,47),aim.ToRotation()+k*.63f,c,.67f*press*o,beat);
                }
            }
            if(!breath||flame<21){
                Breath(jaw,c,137,88,aim.ToRotation(),.75f);
                Scatter(794,jaw,aim*6.41f,Sigil.Shard,c,17,6.3f,30,13,.25f);
                Scatter(795,jaw,aim*8.23f,Sigil.SharpSpark,Brass,16,9.3f,21,7,-.13f);
            }
        }

        void Stag(bool front)
        {
            if(actor.ModNPC is TideLord stag&&stag.RimeInk(camera,front))return;
            var m=HighTime.Read(id,phase,t);
            var run=HighRun.For(m);
            int stride=m.Age-run.Go;
            bool gallop=t>0&&dash&&run.Dashing(m.Age);
            bool pair=t>0&&m.Act is 1 or 3&&!m.Open;
            var hoof=A(-.707f,.531f+.103f*Cos(cycle-2.07f));
            var tail=A(.889f+.054f*Cos(cycle-1.42f),.578f+.088f*Cos(cycle-1.13f));
            var muzzle=A(-.548f,-.083f);
            if(front){
                Finger(muzzle,c,Dir(-2.93f),33,.63f);
                Finger(hoof,Cold,Dir(1.28f),41,.82f);
                if(gallop&&m.Act==0&&stride<=37){
                    int step=stride%5;
                    var frozen=mark+run.At((stride-step+1)/(float)run.Count)+X(0,68);
                    float burst=EaseOutExpo((step+1)/7f);
                    TideFX.Stamp(Sigil.Fissure,frozen,X(46+38*burst,21+14*burst),tilt,c,.79f*o,
                        wind,EaseInOutQuint(step/5f));
                    Scatter(801,frozen,-actor.velocity*.11f-X(0,1),Sigil.Shard,Forecast(c),3,2.1f,18,6,.19f,step);
                }
            }else{
                var wake=Local(.44f,-.03f)*r-actor.velocity*2.1f;
                Plume(tail,tail+Local(.32f,.28f)*r,tail+wake+Local(.24f,-.56f)*r,
                    tail+wake+Local(.53f,.04f)*r,26,c,.41f*o+.37f*power*o,-wind);
                if(gallop){
                    TideFX.Stamp(Sigil.SmokePuff,hoof,X(r*1.16f,r*.45f),tilt,Cold,.66f*o,wind);
                    Shed(803,hoof,-actor.velocity*.24f,Sigil.Shard,c,6,4.8f,19,10,.26f,7);
                }
            }
            for(int k=0;k<2;k++){
                float side=k==0?-1:1;
                var tine=k==0?A(-.829f-.039f*Sin(cycle),-.65f+.041f*Sin(cycle)):
                    A(.604f+.065f*Cos(cycle+2.6f),-.864f);
                if(front){
                    Finger(tine,c,Dir(-1.48f+.47f*side),54,.87f);
                    if(pair&&epoch<20){
                        var root=p+X(50*side,-48);
                        Peak(root,epoch,c,55,o*.88f);
                        Plume(root,root+X(5*side,-17),tine+X(16*side,0),tine,19,c,
                            o*.74f,beat,EaseInOutQuint(epoch/19f));
                    }
                    continue;
                }
                var d=Local(side*(.34f+.15f*Sin(2*beat+k)),-.92f);
                float fold=1-.37f*load;
                var ridge=tine+d*r*(.2f+.16f*power)*fold;
                var tooth=N(d)*side*face;
                Plume(tine,ridge+tooth*11,ridge+d*14,ridge+tooth*52-actor.velocity*2,24,c,
                    (.44f+.36f*power)*o,wind);
                if(epoch<25||load>.11f){
                    float fall=epoch<25?ash:0;
                    var shard=tine+d*(14+19*power);
                    TideFX.Stamp(Sigil.Shard,shard,X(34,41+42*power),d.ToRotation()+.87f,c,o*.77f,beat,fall);
                    TideFX.Stamp(Sigil.Fissure,ridge,X(46+33*power,49+36*power),tilt+side*.47f,Cold,
                        o*.68f,-wind,fall,false,k==1);
                }
                Breath(tine,c,119,69,tilt+side*.57f,.6f);
                Scatter(811+k,tine,d*5.2f,Sigil.Shard,c,15,7.3f,32,14,.26f);
                Shed(815+k,tine,d*1.47f,Sigil.SharpSpark,c,3,2.95f,23,5,.14f,16);
            }
        }
    }
}

