using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{

    readonly partial struct Channel
    {
        // Live direction comes from Echo.Bearing, including the 20..38
        // survey and exact stationary hold. No independently simulated aim.
        // The ruled quadrant is welded to the world origin of the salvo,
        // never to an eye which has since started moving.
        void Quadrant(int live,float fade)
        {
            if(!firstFoot||!Near(p,225))return;
            float kick=EaseOutExpo((live+1)/11f);
            float spring=Sin(PI*Unit((live+1)/17f));
            float radius=151+42*kick+18*spring;
            float tilt=heading-PI*.5f+.13f*spring;
            float flash=1.49f*Fract((live+2)/23f)-.22f;
            float freedom=shield>0?Ramp(34,129,Vector2.Distance(body,p)):1;
            float power=(.25f+.75f*freedom)*Room(p,90)*fade;
            var metal=Tint(Brass,c,.09f);
            var axis=U(tilt);
            var normal=N(axis);
            // Limb is a 166×102 engraving; the knot under its sliding
            // index is at (127,164) in the 256px source. Keep it on p.
            var bed=p+axis*(radius/166.4f)-normal*(radius*36/166.4f);
            TideFX.Stamp(Sigil.SmokePuff,bed,X(radius*1.06f,radius*.73f),tilt,c,.89f*power,-flow);
            Inlay(Sigil.Limb,bed,X(radius,radius),tilt,false,metal,.99f*power,age,.05f,flash);
            var swivel=p+normal*(25-10*spring);
            float brace=tilt-.38f-.17f*kick;
            Inlay(Sigil.Meridian,swivel,X(89+23*spring,101),brace,true,
                c,.76f*power,-age,.16f,1.24f-flash);
            if(!Glass.Quiet){
                var tooth=bed+axis*(radius*.47f)-normal*(radius*.25f);
                Flare(tooth,tilt+.73f,21+19*spring,metal,.87f*power,flow);
                if(live is >=2 and <5)
                    TideFX.Spray(unchecked(key+9573),tooth,axis*3.8f-normal*2.37f,
                        Sigil.SharpSpark,metal,7,3.74f,22,6,.11f);
            }
            // Fire already supplies the only 2-frame flash for the hub.
            // The silhouette remains through the final damaging frame.
        }

        // Interrupted soundings. At 60 Hz these furrows close toward the
        // true strike axis, never become that axis. A single angled tick of
        // copper slides toward the centre to show the direction of travel.
        void Chart(bool rear)
        {
            float seed=R(key+155)*Tau;
            float spread=EaseOutExpo(age/33f);
            float latch=EaseInOutQuint((age-27)/17f);
            float open=1-.78f*latch;
            float reach=91+(length-91)*spread;
            int signal=age-clock+3;
            var surface=Forecast(c);
            var bronze=Tint(Forecast(Brass),surface,.18f);
            float breath=Sin(.21f*age+seed);
            if(rear){
                float from=Min(61,reach*.26f);
                for(int j=0;j<5;j++){
                    float wave=Sin(seed+2.1f*j+flow*3.6f);
                    float next=j==4?reach:reach*(.2f*(j+1)+wave*.037f);
                    float span=next-from;
                    if(span>8){
                        float side=((j&1)==0?1:-1)*(S(key+871)<0?-1:1);
                        float phase=Sin(flow*5.3f+j+seed);
                        float edge=5.1f+open*(10+phase*3);
                        var bend=n*side;
                        var lower=p+d*from;
                        var upper=p+d*next;
                        var a=lower+d*(span*.17f)+bend*(1.54f*edge);
                        var b=upper-d*(span*(.32f+.11f*wave))+bend*(edge*(1+.37f*wave));
                        float alpha=(.37f+.19f*tension)*(.86f+.14f*phase)*spread;
                        if(Direct(lower,upper,42)){
                            // The flanks keep a dark groove, including when
                            // the bearing stops. No luminous pre-fire core.
                            Draft(lower+bend*4,a,b,upper+bend*6,19+4*wave,
                                surface,alpha,-flow,.15f,body,shield,.38f);
                            var heel=lower+d*(span*(.35f+.11f*phase))-bend*6;
                            var tip=upper+d*Min(18,span*.1f)-bend*4;
                            Draft(tip,tip-d*(span*.19f)-bend*edge,heel+d*(span*.26f)-bend*edge,
                                heel,15,((j&1)==0?bronze:surface),.88f*alpha,
                                flow+.21f*j,.19f,body,shield,.54f);
                        }
                    }
                    from=next;
                }
                return;
            }
            // On the housing the pivot is a negative cut. The solid brass
            // rule only appears at age 47, once CanDamage is open.
            if(firstFoot&&Near(p)){
                float feel=Cover(p)*(.36f+.31f*tension)*spread;
                MeridianStart(feel);
                Notice(p,signal,c,24,.73f,heading);
            }
            float phaseA=R(key+41);
            float distance=Min(reach,137+(1-u)*(172+phaseA*228)+phaseA*211);
            var foot=p+d*distance;
            if(!Near(foot,105))return;
            float alphaA=(.42f+.25f*tension)*Cover(foot)*spread;
            var rim=foot+n*(7+7*open+breath*3);
            Draft(foot+d*51,rim+d*22,rim-d*32,foot-d*53,16,bronze,
                alphaA,flow,.12f,shoulder:.42f);
            if(signal is >=0 and <3){
                Notice(foot,signal,c,21,alphaA,heading+.47f);
                TideFX.Spray(unchecked(key+745),rim,-d*2.41f,Sigil.SharpSpark,
                    bronze,3,2.42f,13,6,.054f);
            }
        }

        // The 4 cardinal broadsides are 118 px apart. Each retains its
        // true 534 px aiming plane; a movable, skewed slot (not a diamond)
        // marks the approach. The open column is a real absence of shots.
        void Almanac()
        {
            var wash=Forecast(c);
            var amber=Tint(Forecast(Brass),wash,.29f);
            float seed=Tau*R(key+34);
            float first=EaseOutExpo((age+1)/20f);
            float latch=EaseInOutQuint((u-.18f)/.73f);
            float slack=1-.73f*latch;
            float beat=Sin(flow*4.7f+seed);
            float drift=Sin(flow*2.93f+seed*1.63f);
            float sign=S(key+379)<0?-1:1;
            var v=sign*n;
            float station=534;
            float offset=(109*beat+64*S(key+56))*(1-.73f*latch);
            float half=(65+39*R(key+21))*(.67f+.33f*first);
            var peg=p+d*station;
            var root=peg+d*offset;
            var toe=root+d*(half*(.61f+.33f*latch))+v*(6*slack);
            var knee=root+v*((22+8*drift)*slack);
            var rear=root-d*(half*(1.41f+.23f*drift))-v*(7+8*slack);
            var throat=root-d*(half*.61f);
            float power=(.46f+.26f*tension)*first;
            Draft(toe,knee+d*26,throat, rear,25+4*drift,wash,power,
                flow,.11f,body,shield,.41f);
            var lip=toe-d*(.51f*half)-v*6;
            var socket=throat-d*9-v*(6*slack);
            Draft(lip,root-v*(7+21*slack),socket+d*18-v*(11*slack),socket,16,
                amber,power*.86f,-flow,.14f,body,shield,.57f);
            float wait=138+83*R(key+12)+52*beat;
            float reach=wait*first;
            var heel=p+d*reach;
            var bow=p+d*(reach*.56f);
            Draft(p-v*5,bow-v*(11+17*slack),bow+v*(13*slack),heel+v*(6*slack),
                21,wash,power*.83f,-flow,.16f,body,shield);
            if(!Glass.Quiet){
                var pinch=peg+d*(257+112*drift);
                Draft(pinch+d*52-v*4,pinch+v*15,pinch-d*31-v*16,pinch-d*87,
                    18,wash,power*.59f,flow,.18f,body,shield);
            }
            int cue=age-clock+3;
            if(cue is >=0 and <3){
                Notice(peg,cue,c,19,.69f*Cover(peg),heading);
                TideFX.Spray(unchecked(key+2259),peg+v*3,-d*2.1f,Sigil.SharpSpark,amber,3,
                    1.86f,12,5,.047f);
            }
        }
    }

    // Spacing belongs to gameplay; the alternating long and short teeth
    // only change the used portion of the real history. The fractional
    // last sample avoids a one-step pop as the engraved scale breathes.
    static float Graduation(Projectile shot,float age)
    {
        int index=shot.identity&3;
        float rank=index==0?.945f:index==2?.665f:.435f;
        return rank+.051f*Sin(.194f*age+(shot.identity&7)*1.129f);
    }
    static int ToothTrail(Span<Vector2> history,int count,float fraction)
    {
        if(count<3)return count;
        float tip=(count-1)*fraction;
        int edge=(int)tip;
        if(edge>=count-1)return count;
        if(edge<1)return 2;
        history[edge+1]=Vector2.Lerp(history[edge],history[edge+1],tip-edge);
        return edge+(tip-edge>.055f?2:1);
    }

    // Only the real Hit dispatch can open a broken sector. The point of
    // contact stays in world space; the arm swings out, across the line of
    // impact, so it reads even with a returning tether in the same axis.
    static void ShearedLimb(Vector2 edge,Vector2 d,int key,int age,
        float t,float burn,Spectrum hue)
    {
        float handed=(key&1)==0?1:-1;
        var side=N(d)*handed;
        float kick=EaseOutBack((age+1)/8f);
        float pull=EaseInCubic((age-4)/10f);
        var toe=edge+side*(7+12*kick)-d*(5+10*kick+16*pull);
        var claw=edge-side*(2+6*kick)-d*9;
        var ink=new Spectrum(new Color(49,31,50),new Color(252,161,70),new Color(255,250,232));
        float turn=d.ToRotation()+handed*(.33f+.58f*kick+.79f*pull);
        float strength=1-EaseInOutQuint((age-3)/10f);
        TideFX.Stamp(Sigil.SmokePuff,toe,X(50,35+14*kick),turn,ink,.75f*strength,-t,burn);
        Inlay(Sigil.Limb,toe,X(31+14*kick,40+9*kick),turn,handed<0,ink,
            .98f*strength,age,burn,1.51f*t-.09f);
        Draft(claw,edge-d*(22+9*kick),toe-side*9,toe,19,hue,.84f*strength,-t,burn);
        if(age is >=2 and <5)
            TideFX.Spray(key+869,toe,side*4.01f-d*1.71f,Sigil.SharpSpark,ink,5,
                2.77f,13,6,.14f);
    }

    // Compass needles slide through a carriage. The near needle takes
    // its one steering sample at age 37; its paired, slower needle does
    // not come home until after the 24-tick stationary latch.
    static void CompassNeedle(Projectile shot,EchoMode kind,Vector2 p,Vector2 d,Vector2 n,
        float angle,float flow,float alpha,int age,int spent,float trait,Vector2 origin)
    {
        float lift=Sin(2.43f*flow);
        float side=(shot.identity&1)==0?-1:1;
        var hue=Voices[16];
        var amber=Tint(Brass,hue,.12f);
        float tick=Fract(age/18f+R(NoteKey(shot,832)));
        if(kind==EchoMode.Lance){
            float tooth=Graduation(shot,age);
            float flex=.73f+.27f*lift;
            float lay=PI*.5f+side*(1-tooth)*.68f;
            var latch=p-d*(7+11*tooth+2*flex);
            Inlay(Sigil.Limb,latch,X(16+20*tooth,16+17*tooth),angle+lay,side<0,
                amber,alpha*(.79f+.21f*tooth),age,.04f,1.37f*tick-.18f);
            if(spent<19){
                float e=EaseOutExpo((spent+1)/17f);
                var baseAt=origin-d*(14*e)+n*(side*(12+11*e));
                Rill(origin,angle+.29f*side,-side*1.91f,12+26*e,31+19*e,.73f,21,amber,
                    .71f*Room(origin),flow,EaseInOutQuint(spent/18f));
                if(!Glass.Quiet&&spent<3)
                    TideFX.Spray(NoteKey(shot,1311),baseAt,n*side*2.62f-d*1.43f,
                        Sigil.SharpSpark,amber,4,2.21f,13,5,.156f);
            }
            return;
        }
        if(kind==EchoMode.Reverse){
            int at=age-(int)trait;
            float clamp=EaseInCubic((at+13)/13f)*(1-EaseOutExpo((at-24)/4f));
            float span=16+8*clamp;
            float swivel=.19f*lift+.37f*side*(1-clamp);
            var toe=p-d*8;
            var dye=at>=24?Brass:at>=0?Tint(hue,amber,.47f+.49f*clamp):amber;
            Inlay(Sigil.Meridian,toe,X(span*1.56f,span*1.24f),angle+swivel,
                side<0,dye,.93f*alpha,age,.05f,1.37f*tick-.18f);
            if(at is >=0 and <24){
                var peg=p+d*(13+7*clamp);
                var socket=p-d*8+n*(side*8);
                Draft(peg,p+n*(side*17),socket,socket-d*6,14,amber,.87f*alpha,flow);
                Notice(peg,at-21,amber,21,.76f*alpha,angle);
            }
            return;
        }
        if(kind==EchoMode.Turn){
            float hinge=EaseInCubic((age-22)/15f)*(1-EaseOutExpo((age-37)/6f));
            var fin=p-d*(8+4*hinge)+n*(side*(3+8*hinge));
            float angleA=angle+side*(.67f-.47f*hinge);
            TideFX.Branch(BranchLaw.Spur,Sigil.Shard,fin,X(18+6*hinge,24+4*lift),
                angleA,hue,.87f*alpha,flow,.07f,flipX:side<0,load:hinge);
            Notice(p+d*6,age-34,amber,20,.81f*alpha,angle);
        }else{
            var tooth=p-d*8+n*(4*side);
            TideFX.Branch(BranchLaw.Spur,Sigil.Feather,tooth,X(14,24),
                angle+.94f+.43f*lift,hue,.79f*alpha,flow,.08f,flipX:side<0,load:.7f);
        }
    }
}

