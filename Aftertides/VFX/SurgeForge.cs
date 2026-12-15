using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{

    // The flame has a blunt lip and a slender upper tip. The
    // head remains on the actual curve. The large brush is a *trailing*
    // overhang and never extends the true reach of this vent's strike.
    static void FlueLead(Projectile note,Vector2 home,Vector2 shot,int age,int delay)
    {
        var course=new LowPitch(4,home,shot,LowPitch.ScoreLength(4,note.ai[2]));
        var dir=course.Tangent(0);
        var side=N(dir);
        var color=Voices[4];
        var soot=Forecast(color);
        int key=NoteKey(note,1);
        float lift=EaseOutExpo(age/16f),drop=EaseInCubic(age/(float)delay);
        float ash=.21f*(1-drop);
        float rho=age*.056f+R(key)*1.32f;
        float reach=.88f+.12f*drop;
        float gain=(.51f+.38f*drop)*lift;
        float lip=Room(home)*gain;
        float roll=dir.ToRotation();
        var seal=home-dir*(12+7*(1-drop));
        TideFX.Stamp(Sigil.SmokePuff,seal,X(64,44),roll,soot,.78f*lip,-rho,ash);
        float flame=.18f*Cos(3*rho)*(1-drop);
        var nib=Ply(Sigil.Furnace,seal,X(61,143),X(207,91),
            X(43+8*drop,39+12*(1-drop)),roll+.35f+flame,false,soot,lip,age+R(key)*20,
            .86f,ash,Current.Spill);
        if(!Glass.Quiet)
            Draft(nib,nib+side*17-dir*14,seal-side*25,seal,
                14,Forecast(Brass),lip*.63f,-rho,.19f);
        Span<Vector2> hollow=stackalloc Vector2[23];
        for(int j=0;j<hollow.Length;j++){
            float u=j/22f,sample=course.Span*((1-u)*reach*lift);
            float shift=(1-drop)*Sin(PI*u)*(4+5*Sin(9*u+rho*2));
            hollow[j]=course.At(sample)+N(course.Tangent(sample))*shift;
        }
        TideFX.Wisp(hollow,22-5*drop,Tint(soot,Forecast(Brass),.17f),.85f*gain,
            -rho,ash,shoulder:.35f);
        int cue=age-delay+3;
        Notice(home,cue,color,23,.78f,roll);
        if((uint)cue<3)
            TideFX.Spray(NoteKey(note,701),home,-dir*2.08f,Sigil.SharpSpark,soot,3,2.67f,15,8,.04f);
    }

    readonly partial struct Rig
    {
        void HeatMap(TideLord lord)
        {
            int turn=Mod(t,648);
            if(turn is >=241 and <=342){
                // Every tooth has its own 20-tick foreglow. Its closest point
                // is the FIRST harmful age of that ember, not the actor itself.
                for(int left=20;left>0;left--){
                    var hit=new BellowsPitch(turn+left,phase,Main.expertMode);
                    if(hit.Live)PilotFlame(hit,left);
                }
            }
            var course=new FurnaceRun(t,phase,mark);
            if(!course.Armed)return;
            int age=turn-course.Warn;
            float inhale=EaseInCubic((age+1)/24f);
            float lead=EaseOutExpo((age+1)/14f);
            float gain=lead*(.48f+.41f*inhale)*o;
            var dye=Forecast(c);
            Span<Vector2> throat=stackalloc Vector2[25];
            for(int bank=-1;bank<=1;bank+=2){
                float seed=age*.074f+.61f*bank;
                float tilt=1.68f*Sin(2*seed);
                for(int j=0;j<throat.Length;j++){
                    float u=j/24f;
                    float step=course.Count*(1-u)*lead;
                    var axis=(course.At(step+.63f)-course.At(step-.63f)).SafeNormalize(-Vector2.UnitY);
                    float bulge=(1-inhale)*(17+7*Sin(8*u+seed)+tilt)*Sin(PI*u);
                    throat[j]=course.At(step)+N(axis)*(bank*(lord.Keel+bulge));
                }
                TideFX.Wisp(throat,bank==course.Hand?34:27,dye,gain,-seed,
                    .16f-.09f*inhale,shoulder:bank<0?.25f:.39f);
                var joint=throat[bank<0?11:15];
                var fire=(throat[9]-throat[16]).SafeNormalize(-Vector2.UnitY);
                TideFX.Stamp(Sigil.SmokePuff,joint,X(104,57),fire.ToRotation(),
                    dye,.81f*gain,-seed,.22f);
                var upper=Ply(Sigil.Furnace,joint,X(61,143),X(207,91),X(68,66),
                    fire.ToRotation()+.33f+bank*.116f,false,dye,gain*Room(joint),age+bank*5,
                    .94f,.19f,Current.Spill);
                Notice(upper,age-21,c,29,.78f*o,fire.ToRotation());
                Scatter(1511+bank,upper,fire*2.35f+N(fire)*bank,Sigil.SharpSpark,dye,4,3.56f,15,7,.15f,age-21);
            }
        }
        void PilotFlame(BellowsPitch hit,int left)
        {
            int age=BellowsPitch.Forecast-left;
            float build=EaseOutExpo((age+1)/16f),constrict=EaseInCubic((age+1)/20f);
            var axis=U(hit.Angle);
            var normal=N(axis)*(hit.Echo?-1:1);
            var ink=Forecast(hit.Echo?Tint(c,Brass,.39f):c);
            var root=p+hit.Stream*BellowsPitch.Distance(5);
            var end=p+hit.Stream*BellowsPitch.Distance(BellowsPitch.Span);
            var moving=Vector2.Lerp(root,end,build);
            float flow=.093f*age+hit.Rank*.252f;
            float alpha=(.36f+.43f*constrict)*build*o*(hit.Echo?.85f:1);
            float plume=(1-constrict)*(19+9*Sin(2.8f*flow));
            var first=Vector2.Lerp(root,moving,.24f)+normal*plume;
            var last=Vector2.Lerp(root,moving,.82f)-normal*(plume*.52f);
            Draft(moving,last,first,root,hit.Echo?15:21,ink,alpha,-flow,.09f,shoulder:.32f);
            if(left<13){
                var wind=moving-axis*31;
                Ply(Sigil.Furnace,wind,X(61,143),X(207,91),X(34,30),hit.Angle+.35f,
                    false,ink,alpha*Room(wind),age,.86f,.22f,Current.Spill);
            }
            var near=p+axis*91;
            Notice(near,3-left,c,16,.65f,hit.Angle);
            Scatter(1541+hit.Rank*2+(hit.Echo?1:0),near,axis*2.23f,Sigil.SharpSpark,
                ink,2,1.56f,14,6,.068f,3-left);
        }

        void Quench(LowCall stamp)
        {
            int age=stamp.Age;
            int a=stamp.Since;
            bool scored=a>=0;
            var home=stamp.Home-camera;
            var soot=Forecast(Brass);
            if(!scored){
                float rise=EaseOutBack((age+1)/19f);
                float fall=Ramp(89,104,age);
                if(fall>.995f)return;
                float iron=EaseInCubic(age/37f);
                float lip=(1-.61f*fall)*o;
                var vent=home+X(0,24);
                TideFX.Stamp(Sigil.SmokePuff,vent,X(124,58),-.06f,c,.77f*lip,-beat,fall);
                Inlay(Sigil.Fissure,vent,X(51,81+36*rise),PI*.5f+.03f*Sin(beat),false,
                    soot,.94f*lip,age,fall,Fract(.027f*age)*1.36f-.19f);
                for(int side=-1;side<=1;side+=2){
                    var foot=vent+X(side*(21+23*rise),0);
                    var axis=X(-side*.74f,-.68f);
                    var end=Ply(Sigil.Furnace,foot,X(61,143),X(207,91),X(38,34+13*rise),
                        axis.ToRotation()+.34f+.18f*Sin(beat*4+side),false,soot,
                        lip,age+side*7,.83f,fall+.13f*(1-iron),Current.Spill);
                    if(!quiet&&age<37)
                        Shed(1562+side,end,axis*1.2f,Sigil.SharpSpark,soot,2,1.69f,16,6,-.021f,12);
                }
                return;
            }
            int low=stamp.AnswerBeat(1);
            float bloom=EaseOutExpo((a+1)/15f);
            float seam=Ramp(8,36,a);
            var gold=Tint(Brass,c,.18f);
            var flank=home+X(0,23);
            if(a<36){
                float weight=(1-.48f*seam)*o;
                TideFX.Stamp(Sigil.SmokePuff,flank,X(60+149*bloom,53+92*bloom),
                    -.28f,c,.93f*weight,-beat,seam);
                Inlay(Sigil.Fissure,flank,X(93,61+174*bloom),PI*.5f+.17f*bloom,
                    stamp.Answer<0,gold,.93f*weight,a,seam,bloom);
                Peak(home,a,gold,108,weight,3);
                for(int side=-1;side<=1;side+=2){
                    var root=flank+X(35*side,1);
                    var point=root+X(side*(49+51*bloom),-33*bloom);
                    Plume(root,point+X(-56*side,-41),point+X(side*63,-106*bloom),
                        point+X(side*21,-19),41,c,.78f*weight,-beat+side,seam);
                    Rill(root,-1.11f+1.67f*side,side*2.93f,17+62*bloom,
                        31+61*bloom,.65f,26,gold,.72f*weight,beat,seam,-side*.4f);
                    Scatter(1568+side,root,X(6*side,-4),Sigil.Shard,c,9,5.21f,32,12,.32f,a);
                }
            }
            var jaw=A(-.83f,-.16f);
            float old=Ramp(low+9,low+29,a);
            if(a>=low-22&&old<1){
                float slow=EaseOutBack((a-low+23)/22f);
                Inlay(Sigil.Fissure,jaw,X(49,84*slow),tilt+.43f,face<0,gold,
                    .78f*o,a,old,1.14f-slow);
                Peak(jaw,a-low,gold,56,.74f*o,2);
                Scatter(1572,jaw,Local(-1.93f,1.7f),Sigil.Shard,gold,8,3.21f,27,11,.33f,a-low);
            }
        }
    }
}

