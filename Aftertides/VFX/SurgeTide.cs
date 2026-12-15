using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{
    // A marked point with a receding shoreline, never a damaging diameter.
    // The back of the eddy is below the actor. Its near lip and first droplets
    // sit in front, so a crab landing directly on the mark cannot erase the wave.
    internal static void Landing(SpriteBatch _,Vector2 p,int id,int age,int clock)
    {
        if(id!=0||!Near(p,210))return;
        if(clock!=BellVault.Stamp)Shore(p,age,true);
    }
    static void Shore(Vector2 p,int age,bool front)
    {
        float f=EaseInCubic(age/32f);
        float late=EaseInCubic((age-39)/15f);
        float life=EaseOutExpo((age+1)/13f);
        float diameter=(134+76*life-49*f)*(1-.55f*late);
        float turbulent=age*.033f;
        float alpha=(.32f+.68f*life)*(.79f+.21f*Room(p));
        var water=age<32?Forecast(Voices[0]):Voices[0];
        var centre=p+X(0,6+3*Sin(age*.13f));
        if(!front){
            TideFX.Stamp(Sigil.SmokePuff,centre,X(diameter*.92f,38+9*life),-.012f,
                water,alpha*.57f,turbulent,late*.49f);
            TideFX.Stamp(Sigil.SmokePuff,centre+X(3,1),X(diameter*.89f,35+7*life),.024f,
                water,alpha*.45f,-turbulent,late*.49f,false,true);
            TideFX.Stamp(Sigil.TornRing,centre,X(diameter*1.16f,55+10*life),.018f,
                water,alpha*.78f,-turbulent,.072f+.15f*f,true);
            Rill(centre,3.4f+turbulent*.5f,3.27f,diameter*.49f,diameter*.24f,.26f,23,
                water,.77f*alpha,-turbulent);
            return;
        }
        // Winding brine runs into the bell's reflection in the still recess.
        Rill(centre,.4f+turbulent*.28f,2.16f,diameter*.50f,diameter*.35f,.22f,15+6*f,
            water,alpha*.88f,turbulent,late*.52f);
        if(!Glass.Quiet){
            Rill(p,1.9f-turbulent*1.52f,-2.74f,diameter*.19f,diameter*.10f,.38f,
                9,Brass,.45f*alpha,-turbulent);
            if(age%7<3){
                float a=age/7*2.6f;
                var offset=X(Cos(a)*diameter*.39f,Sin(a)*diameter*.08f);
                TideFX.Spray(OriginKey(p,357+age/7),p+offset,-offset*.05f-X(0,2.68f),
                    Sigil.Foam,water,8,2.4f,18,7,.29f);
            }
        }
        float fall=(29-25*f)*(1-late);
        var crown=p-X(0,fall);
        TideFX.Infuse(Sigil.Foam,crown,X(13+7*f,15+6*f),.11f*Sin(age*.23f),Brass,alpha*.84f,
            age,force:.52f,motion:Current.Fall);
        Flare(crown,-.22f,15+14*f,Brass,.35f+.53f*f,turbulent);
        if(age is >=29 and <=31) {
            Notice(p,age-29,Voices[0],30,.72f);
            TideFX.Spray(OriginKey(p,710),p,X(0,-2.6f),Sigil.Foam,water,4,2.7f,13,6,.28f);
        }
    }

    readonly partial struct Rig
    {
        void Water(bool front)
        {
            int f=new Foreshore(t,phase,Main.expertMode).Knock;
            int answer=actor.ModNPC is TideLord musician?musician.Call?.Answer??0:0;
            int high=-1,low=-1,stamp=-1,foam=0;
            Vector2 one=default,two=default,point=default;
            // The server creates the stamp at the swept sole's first true
            // contact. The released rollers have their own clocks, even on
            // a stepped floor or a delayed answer. Never advance by drawing.
            foreach(var p in Main.ActiveProjectiles){
                if((int)p.ai[0]!=actor.whoAmI||p.ModProjectile is not Echo pulse)continue;
                int ring=pulse.StampAge;
                if(ring>=0){stamp=ring;point=pulse.LandingPoint-camera;continue;}
                int life=pulse.RollingAge;
                if(life<0)continue;
                if(pulse.HighRoll){high=life;one=pulse.LandingPoint-camera;}
                else{
                    low=life;two=pulse.LandingPoint-camera;
                    foam|=p.velocity.X<0?1:2;
                }
            }
            if(high>=0)Breaker(one,high,front,0,0);
            if(low>=0)Breaker(two,low,front,1,foam==1?1:foam==2?-1:0);
            if(stamp>=0)Quake(point,stamp,front);
            if(f<48||f>192)return;
            if(stamp<0&&(high>=0||f>=147))return;
            if(stamp<0&&f>=56&&Near(mark,500)){
                // The tide is an anticipation, not a stand-in for impact.
                int age=Math.Clamp(f-56,1,49);
                Shore(mark,age,front);
            }
            bool first=stamp<4;
            int remaining=first?(stamp>=0?4-stamp:Math.Max(5,116-f)):Math.Max(24-stamp,132-f);
            int lead=first?21:8;
            if(remaining<1||remaining>lead)return;
            {
                var phrase=new SaltLipScore(first,phase>0);
                var seat=stamp>=0?point:mark;
                float lockIn=EaseInCubic(1-remaining/(float)(lead+1));
                float grow=EaseOutExpo((1+lead-remaining)/(lead*.97f));
                Span<Vector2> curl=stackalloc Vector2[14];
                var hollow=Forecast(c);
                for(int side=-1;side<=1;side+=2){
                    if(!first&&side==answer)continue;
                    if(front){
                        // The body covers the receding rear lip on the
                        // penultimate update. Keep a tiny front curl at
                        // either cheek, never a premature standing wave.
                        if(remaining<=4){
                            var wet=seat+X(side*(88-26*lockIn),13+2*side);
                            var pull=wet+X(side*(31-12*lockIn),-5);
                            Plume(wet,wet+X(11*side,6),pull+X(7*side,-3),pull,
                                13,hollow,o*(.43f+.31f*lockIn),-beat);
                            Notice(wet,3-remaining,c,19,.68f*o);
                        }
                        continue;
                    }
                    // From the lagging cheek to each physical lip; a swelling
                    // water surface, never a superimposed debug segment.
                    float roll=Sin(beat*4+side*.72f);
                    for(int j=0;j<curl.Length;j++){
                        float u=1-j/13f;
                        float step=3+grow*u*(phrase.Span-3);
                        var knot=seat+phrase.At(side,step);
                        float tug=Sin(u*PI)*(1-lockIn)*(5+7*roll+6*Sin(u*7+beat*3));
                        curl[j]=knot-X(0,tug);
                    }
                    var rim=curl[10];
                    var vent=curl[3];
                    TideFX.Wisp(curl,(phrase.First?23:19)*(1-.26f*lockIn),hollow,
                        o*(.48f+.34f*lockIn)*grow,beat,.17f,shoulder:.34f);
                    TideFX.Infuse(Sigil.Foam,vent,X(34+7*lockIn,17),.25f*roll*side,
                        hollow,o*(.51f+.24f*lockIn)*grow,lead-remaining,.14f,side<0,.82f,Current.Spill);
                    Notice(rim,3-remaining,c,23,.56f*o);
                }
            }
        }
        void Quake(Vector2 point,int age,bool front)
        {
            if(age>=39)return;
            float u=(age+1)/39f;
            float burst=EaseOutExpo(u*1.84f);
            float dissolve=EaseInOutQuint((u-.2f)/.79f);
            float surge=Sin(PI*Pow(u,.66f));
            var lip=point+X(0,12);
            var hue=Tint(c,Brass,.24f);
            if(front){
                Peak(lip,age,c,153,o,3);
                for(int side=-1;side<=1;side+=2){
                    var at=lip+X(side*(18+123*burst),12-38*surge);
                    var pop=lip+X(side*(16+33*burst),-22*surge);
                    var root=lip+X(side*24,1);
                    TideFX.Infuse(Sigil.Foam,at,X(62+94*surge,56+67*surge),
                        .53f*side*(u-1),c,.88f*o,age+9*side,dissolve,side<0,.93f,Current.Breaker);
                    Plume(at,at-X(side*64,97*surge),pop,root,57*surge+14,c,.78f*o,beat*side,dissolve);
                    Scatter(1431+side,root,X(9.2f*side,-7.7f),Sigil.Foam,c,17,6.7f,25,16,.45f,age);
                    Scatter(1434+side,at,X(7.6f*side,-7.24f),Sigil.Shard,Brass,10,7.4f,30,10,.55f,age-3);
                }
                return;
            }
            float width=133+651*burst;
            TideFX.Stamp(Sigil.SmokePuff,lip,X(width,95+126*surge),-.07f,c,.89f*o,-beat,dissolve);
            TideFX.Stamp(Sigil.Fissure,lip,X(width,67+96*surge),.019f,hue,.91f*o,beat,dissolve);
            TideFX.Stamp(Sigil.TornRing,lip,X(width*1.14f,width*.31f),-.16f+.21f*surge,c,.96f*o,-beat,dissolve,true);
            if(age>=4){
                float roll=EaseOutExpo((age-3)/21f);
                TideFX.Stamp(Sigil.TornRing,lip-X(0,36*surge),X(width*.91f*roll,178*roll),
                    .23f-.31f*surge,hue,.92f*o,beat+.3f,dissolve,true);
            }
        }
        void Breaker(Vector2 origin,int age,bool front,int echo,int reclaimed)
        {
            // The first strike lifts a wall of brine. The lower, faster backwash
            // pushes through its gaps; the second cue is ONLY at the two lips.
            bool low=echo!=0;
            var rolling=new SaltLipScore(!low,phase>0);
            int duration=rolling.Span;
            if(age>=duration)return;
            int burst=age;
            float q=(age+1f)/duration;
            float leap=EaseOutExpo(q*.84f);
            float distance=EaseOutBack(q*1.21f);
            float decay=EaseInOutQuint((q-.18f)/.82f);
            float h=Sin(PI*Pow(q,.69f));
            float force=(low?.73f:1)*o*(.67f+.33f*Room(origin));
            var rise=low?Tint(c,Brass,.31f):c;
            float spread=reclaimed==0?1:.54f;
            var seat=origin-X(reclaimed*77*leap,0);
            if(!front){
                TideFX.Stamp(Sigil.SmokePuff,seat,X((95+223*leap)*spread,33+54*h),.04f,rise,
                    .58f*force,beat,decay);
                TideFX.Stamp(Sigil.TornRing,seat,X((75+315*distance)*spread,25+53*leap),-.056f+.04f*q,
                    rise,.77f*force,wind,decay,true);
            }else{
                if(!low)Peak(origin+X(0,9),burst,rise,92,force,4);
                var lip=seat+X((-11+26*leap)*spread,37+4*Sin(q*7));
                TideFX.Infuse(Sigil.Crest,lip,X((47+153*leap)*spread,18+27*h),-.06f-.06f*q,
                    rise,.61f*force,age+17*echo,decay,low,.79f,Current.Spill);
                Plume(lip+X(50*leap*spread,-8),lip+X(16,5),lip+X(-65*spread,7),lip+X(-78*leap*spread,-12),
                    20+15*h,rise,force*.57f,wind*1.4f,decay);
                return;
            }
            for(int side=-1;side<=1;side+=2){
                if(side==reclaimed)continue;
                float s=side;
                int delay=(side<0)==low?2:0;
                if(age<delay)continue;
                float t=Unit((age-delay+1f)/(duration-delay));
                float climb=EaseOutExpo(t*(low?1.12f:.8f));
                float arc=Sin(PI*Pow(t,side>0?.60f:.76f));
                // Roll the foam behind the projectile, not through the
                // opening between it and the player. Only its pearl hurts.
                float reach=rolling.Speed*(age+1)+arc*(side>0?11:7);
                float height=(low?47:106)*(side>0?.83f:1.09f)*arc;
                float fall=EaseInCubic((t-.23f)/.72f);
                float curl=Sin(PI*t)*22;
                float strength=force*(.24f+.76f*climb);
                var root=origin+X(s*31,0);
                var foot=origin+X(s*(reach-22*arc),8+3*s);
                var brow=origin+X(s*(reach+12*arc),-height*.78f);
                var tip=origin+X(s*(reach-curl+16*fall),-height);
                var shape=Vector2.Lerp(foot,brow,.57f);
                // Orient the Japanese-style roller by the wave's surface, not
                // its travel vector: the left crest must never turn upside down.
                float waterAge=age+echo*13+side*4;
                var roll=SaltLip(shape,X(48+110*arc,32+height*1.02f),
                    s*(.08f+.23f*t-.15f*arc),side<0,rise,.95f*strength,
                    waterAge,.62f+.39f*arc,decay);
                // Bury the thick root in the surf. Only the finely tapered
                // far tip leaves the painted wave, avoiding a sliced-off crest.
                Plume(foot,brow+X(s*63,12),tip+X(s*29,-9),tip-X(s*24,-11),
                    (low?21:30)*(1+.34f*arc),rise,strength*.68f,beat*s,decay);
                var catchAt=origin+X(s*(reach+24*arc),-height*.27f);
                Plume(Vector2.Lerp(foot,root,.39f),foot+X(s*45,9),catchAt,brow,27+8*arc,rise,
                    strength*.64f,-beat,decay);
                if(low)Peak(foot,burst,Brass,48,force,2);
                if(!quiet){
                    var spray=roll+X(s*9*arc,-height*.043f);
                    TideFX.Infuse(Sigil.Foam,spray,X(37+25*arc,25+23*arc),s*(-.14f+.39f*t),
                        rise,.59f*strength,waterAge+5,decay,side<0,.84f,Current.Breaker);
                    if(arc>.39f&&age<duration*.57f)
                        Shed(287+7*echo+side,roll,X(s*2.8f,-4.66f),Sigil.Foam,rise,4,2.73f,21,8,.41f,9);
                }
                // Weight classes: broken sheets, salt fibres and late skipping
                // drops. They leave on different beats and obey different drag.
                Scatter(240+side+echo*9,root+X(s*19,3),X(s*10.1f,-10.9f+s),Sigil.Foam,rise,
                    low?11:17,7.8f,31,low?11:14,.66f,age-delay);
                Scatter(243+side+echo*9,roll,X(s*7.9f,-5.7f),Sigil.SharpSpark,rise,
                    11,6.1f,24,6,.48f,burst-delay);
                Scatter(246+side+echo*9,foot,X(s*8.3f,-3.8f),Sigil.Foam,rise,
                    low?9:16,5.3f,22,10,.41f,burst-4);
                if(!low)Scatter(256+side,brow,X(s*4.1f,-3.2f),Sigil.Shard,Brass,
                    6,4.7f,23,10,.39f,burst-2);
            }
        }
        void Bell(bool front)
        {
            var rim=A(.15f,-.087f);
            var knob=A(.48f,-.765f-.042f*Cos(cycle));
            var jaw=A(-.76f,-.10f+.042f*Sin(cycle));
            float ringing=.30f+.70f*power;
            if(front){
                Finger(knob,Brass,tilt,34,.77f);
                Finger(jaw,c,Dir(-.71f),50);
                if(epoch<19){
                    float change=EaseInOutQuint(epoch/19f);
                    TideFX.Stamp(Sigil.SlashArc,jaw,X(29+49*open,30+39*open),Dir(-2.26f-open*.94f),
                        Brass,.82f*o,wind,change,true);
                }
                return;
            }
            Breath(rim,Brass,225,132,tilt,.64f);
            for(int k=-1;k<=1;k+=2)
            {
                float round=Sin(beat*1.86f+1.1f*k);
                var spout=A(.06f+.43f*k,.44f+.046f*Cos(cycle+k));
                var heel=spout+Local(k*(.27f+.18f*ringing)+.11f*round,.25f+.22f*power)*r;
                var slip=heel+Local(.15f*k-.18f*Sin(beat+k),.16f+.12f*power)*r;
                Plume(spout,spout+Local(k*.29f,.025f)*r,heel,slip,14+13*ringing,c,
                    o*(.25f+.32f*ringing),-wind+k*.1f,.1f);
                if(!quiet){
                    TideFX.Infuse(Sigil.Foam,Vector2.Lerp(spout,heel,.52f),X(22+14*power,24+15*power),
                        .4f*k+.16f*round,c,o*(.38f+.34f*power),t+k*6,.1f,face*k<0,.71f,Current.Fall);
                    Shed(332+k,heel,Local(1.12f*k,1.93f),Sigil.Foam,c,4,1.64f,22,8,.29f,9);
                }
                if(epoch<22){
                    float angle=Dir(k>0?-.37f:PI+.28f);
                    Rill(rim,angle,face*k*1.4f,54+34*open,81+60*open,.84f,18,
                        Brass,.77f*o,wind,ash,tilt*.28f);
                }
                Scatter(339+k,rim,Local(6.45f*k,-4.83f),Sigil.Foam,c,12,5,24,11,.39f);
            }
        }
    }
}
