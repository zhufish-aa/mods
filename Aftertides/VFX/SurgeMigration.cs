using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static partial class Surge
{

    // A fish's eye is the actual collision centre. Read the new displacement
    // before Behind() shortens the ribbon; older bends pull only the tail.
    // Across a reversal the body never ties an additive knot through its face.
    static float Migrant(Projectile owner,ReadOnlySpan<Vector2> wake,Vector2 d,
        bool moon,EchoMode kind,int age,int spent,float scroll,
        float soft,float loss,Spectrum hue)
    {
        const int ribs=11;
        // Normalized 256 px masks face right; these are luminous medallions,
        // not the pointed noses. Texel centres are in the [0,256] interval.
        float eyeX=moon?160.5f:168.5f,eyeY=moon?132.5f:131.5f;
        float seat=(.825f-eyeX/256f)/.65f;
        var p=wake[0];
        var normal=N(d);
        bool turn=kind==EchoMode.Turn,fast=kind==EchoMode.Lance;
        float phase=R(NoteKey(owner,651))*Tau;
        float surging=EaseOutExpo((spent+1)/11f);
        float open=EaseOutBack((spent+1)/14f);
        float bank=turn?EaseInCubic((age-28)/9f)*(1-EaseOutExpo((age-37)/11f)):0;
        float swim=Sin(phase+age*(moon?.326f:.279f));
        float extent=fast?71:turn?48:kind==EchoMode.Ember?51:57;
        float length=extent*(.63f+.37f*surging)*(1-.17f*bank)*(1-.12f*loss);
        float depth=length*(moon?.697f:.728f)*(.58f+.42f*open+.083f*swim+.26f*bank);
        Span<Vector2> spine=stackalloc Vector2[ribs];
        Span<float> arc=stackalloc float[ribs];
        arc[0]=0;
        int leg=1;
        float advanced=0;
        for(int j=0;j<ribs;j++){
            float t=j/(ribs-1f);
            float aft=(t-seat)*length;
            float bend=0;
            if(aft>0){
                Vector2 trace=wake[^1];
                while(leg<wake.Length){
                    float step=Vector2.Distance(wake[leg-1],wake[leg]);
                    if(advanced+step>aft){
                        trace=Vector2.Lerp(wake[leg-1],wake[leg],(aft-advanced)/step);
                        break;
                    }
                    advanced+=step;leg++;
                }
                float amplitude=Unit((t-seat)/(1-seat));
                float flex=Sin(phase+age*(moon?.38f:.31f)-amplitude*3.7f);
                // Preserve the live displacement while letting the fork
                // articulate about the peduncle, independent of the head.
                float fromHistory=Math.Clamp(Vector2.Dot(trace-p,normal)/length,-.113f,.113f);
                bend=fromHistory+amplitude*amplitude*(.081f+.027f*bank)*flex;
            }
            spine[j]=p-d*aft+normal*(bend*length);
            if(j!=0)arc[j]=arc[j-1]+Vector2.Distance(spine[j],spine[j-1]);
        }
        // Warp's UVs are measured by *arc length*. The fin stroke changes
        // that length, so pin the exact mapped texel, not just a fixed rib.
        float station=arc[^1]*seat;
        int end=1;
        while(end<ribs-1&&arc[end]<station)end++;
        var axis=(spine[0]-spine[^1]).SafeNormalize(d);
        var socket=Vector2.Lerp(spine[end-1],spine[end],
            (station-arc[end-1])/Max(.0001f,arc[end]-arc[end-1]));
        var lift=p-socket-N(axis)*((eyeY-128)/(.65f*256f)*depth);
        for(int i=0;i<ribs;i++)spine[i]+=lift;
        // Head visibility never depends on the opacity of the decorative
        // trailing wake or proximity to an actor.
        const float scale=.95f;
        float burn=.21f*loss;
        float course=Fract(phase/Tau+age/(moon?24f:19f));
        float glint=-.22f+1.44f*course;
        TideFX.Warp(moon?Sigil.Lunafish:Sigil.Solfish,spine,depth,hue,
            scale,scroll*.29f,burn,true,true,.282f,landscape:true,glint:glint,flex:moon?.19f:.153f);
        // Keep the sun a burning pupil, the moon a pierced crescent.
        // No generic bolt is drawn through either engraved body.
        if(!moon)TideFX.Stamp(Sigil.SoftGlow,p,X(10,9),d.ToRotation(),
            hue,scale*(.83f+.11f*swim),scroll);
        if(!Glass.Quiet&&soft>.42f&&Mod(spent+owner.identity,19)<3){
            var tail=spine[8]+normal*(swim*depth*.21f);
            TideFX.Spray(NoteKey(owner,284),tail,normal*(swim*2.07f)-d*1.28f,
                moon?Sigil.Shard:Sigil.Petal,hue,3,2.53f,17,7,.069f);
        }
        return length*(moon?.315f:.405f);
    }

    // The seven moving lanes all have a known origin. The two absent lanes
    // never call this function. Their negative space stays free of ornaments.
    readonly partial struct Channel
    {
        void Migration()
        {
            // The first crossing is exactly 542 px from this anchored
            // emitter. Another three pairs of closed lips used to cover
            // the centre. Now only a turned rib and a lagging slit reach it.
            float sign=lunar?-1:1;
            float rise=EaseOutExpo((age+1)/21f);
            float slow=EaseInOutQuint((age-5)/31f);
            float sway=(1-tension)*(1-.61f*slow);
            float seed=R(key+764)*Tau;
            float breath=Sin(flow*4.39f+seed);
            int cue=age-clock+3;
            var dye=Forecast(c);
            var bank=n*sign;
            float intensity=rise*(.50f+.22f*tension);
            var mark=p+d*542;
            var crossing=mark+d*((52*breath-21)*sway);
            if(Near(crossing,312)){
                float depth=11+22*sway+5*breath;
                float lengthIn=(lunar?138:117)+32*breath-17*tension;
                float light=intensity*(.61f+.39f*Cover(crossing));
                var nose=crossing+d*lengthIn-bank*(depth*.48f);
                var throat=crossing+d*(lengthIn*.46f)+bank*(depth*(1.62f+.22f*breath));
                var baseAt=crossing-d*(174+56*breath)+bank*(depth*.71f);
                var heel=crossing-d*116-bank*(depth*(1.51f+.23f*breath));
                Draft(nose,throat,heel,baseAt,31,dye,light,-flow,.14f-.08f*tension,body,shield,.31f);
                var fold=crossing+d*(44+13*breath)-bank*(depth*.57f);
                var seam=crossing-d*(53+22*breath);
                Draft(fold,fold-d*47-bank*depth,seam+d*19-bank*depth,seam,
                    23,dye,light*.81f,flow*.63f,.14f,body,shield,.44f);
                if(cue is >=0 and <3){
                    Notice(mark,cue,c,24,.72f*Cover(mark),heading);
                    TideFX.Spray(unchecked(key+491),mark,d*3.62f-bank*1.61f,
                        Sigil.SharpSpark,c,4,3.17f,13,6,.037f);
                }
            }

            // A fluted gill rides downstream from the mouth. The cleft in
            // Elver is negative water, not the silhouette of a live fish.
            // Its two prongs are not hard-coded sprite-space emission points.
            float pressure=Sin(flow*3.57f+seed*.68f);
            float step=.24f*slow+.62f*u+.14f*tension;
            float swivel=(.11f+.18f*sway)*pressure;
            float foldAngle=heading-(lunar?.79f:2.35f)+sign*swivel;
            var lip=p+d*(117+233*step+39*pressure*sway)-bank*(1+7*sway);
            float size=(lunar?102:86)+17*pressure-16*tension;
            if(Near(lip,211)){
                float gain=intensity*(.60f+.4f*Cover(lip));
                var shroud=Ply(Sigil.Elver,lip,X(49,204),X(197,58),
                    X(size,size*(.81f+.13f*breath)),foldAngle,lunar,dye,
                    .87f*gain,age+3*seed,.52f,.14f,Current.Vein);
                Draft(lip+d*32,lip-d*33+bank*(18+14*sway),shroud+bank*14,
                    shroud-d*67,24,dye,.78f*gain,-flow,.12f,body,shield,.39f);
                if(!Glass.Quiet&&Mod(age+(int)(R(key+17)*23),23)<3)
                    TideFX.Spray(unchecked(key+6273),shroud,d*2.37f+bank*1.27f,
                        Sigil.Foam,c,3,2.43f,17,7,.053f);
            }
            // A distant unlit undertow keeps the lee side legible even
            // after the camera passes the mark. Never fill absent rows.
            var far=p+d*(871+61*Sin(seed+flow*1.73f)-65*slow);
            if(Near(far,197)){
                var v=bank*(11+13*sway+5*breath);
                Draft(far+d*107,far+d*38-v*1.62f,far-d*76+v*.86f,far-d*132,
                    24,dye,.57f*intensity,-flow*.84f,.19f,body,shield,.21f);
            }
            if(!Near(p,143))return;
            float gauge=rise*(.67f+.22f*tension)*Cover(p);
            float inhale=1-tension;
            var vent=p-d*(12+21*inhale);
            var gill=vent+bank*(7+17*inhale);
            TideFX.Stamp(Sigil.SmokePuff,vent,X(89,61),heading,dye,.63f*gauge,flow);
            var hook=p+d*15;
            var flap=vent-d*37+bank*11;
            Draft(hook,gill+d*13,gill,flap,27,dye,.89f*gauge,flow);
            Draft(p-bank*5,vent-bank*34,gill-d*39,vent-d*54,
                22,dye,.83f*gauge,-flow);
            Notice(p,cue,c,25,.78f*gauge,heading);
            if(cue is >=0 and <3)
                TideFX.Spray(unchecked(key+852),p,d*2.17f,Sigil.Foam,c,6,3.33f,19,8,.057f);
        }
    }

    // Two incorporeal fish leave the shared pearl. No bright pupil and
    // no hostile wake: this short, rising epilogue never looks like fire.
    // The departing dorsal fins lead; their tails still touch the pearl.
    static void Afterglow(Vector2 pearl,int age,int key)
    {
        const int ribs=12;
        Span<Vector2> spine=stackalloc Vector2[ribs];
        for(int s=-1;s<=1;s+=2){
            bool moon=s<0;
            int a=age-(moon?6:4);
            if(a<0||a>40)continue;
            float turn=EaseOutExpo((a+1)/32f);
            float lift=EaseInCubic(a/41f);
            float rise=EaseInOutQuint((a+1)/13f);
            float leave=Unit((a-14)/27f);
            float fade=1-MathHelper.SmoothStep(0,1,leave);
            float burn=.075f+.72f*Unit((a-19)/23f)+.23f*(1-rise);
            var flank=X(s*turn*(105+87*lift),-39*turn-73*lift);
            var at=pearl+flank.RotatedBy(s*.51f*(1-turn));
            float roll=-s*(.11f+.32f*turn+.63f*lift)+.14f*Sin(PI*a/41f);
            var d=U(roll)*s;
            var n=N(d)*s;
            float length=81+88*turn-41*lift;
            float phase=a*(moon?.352f:.306f)+s;
            for(int i=0;i<ribs;i++){
                float u=i/(ribs-1f);
                float lean=.095f*Sin(phase-u*3.79f)*u*u;
                float dip=.091f*Sin(PI*u)*(1-.53f*turn);
                spine[i]=at+d*((.51f-u)*length)+n*(length*(lean+dip));
            }
            var dye=moon?Cold:Voices[18];
            float wing=length*(.44f+.29f*rise+.041f*Sin(phase));
            float glint=-.19f+1.43f*Unit((a-6)/21f);
            TideFX.Warp(moon?Sigil.Lunafish:Sigil.Solfish,spine,wing,dye,
                .83f*Room(at)*rise*fade,s*a*.029f,burn,true,!moon,.282f,
                landscape:true,glint:glint,flex:.18f);
            if(!Glass.Quiet&&a is >=12 and <15)
                TideFX.Spray(unchecked(key+855+s),spine[8]-n*(.19f*wing),
                    d*1.67f-n*2.9f,moon?Sigil.Shard:Sigil.Petal,dye,6,3.12f,17,8,.084f);
        }
    }
}

