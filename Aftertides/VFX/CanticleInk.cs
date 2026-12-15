using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

public abstract partial class TideLord
{
    // Called only from CuePocket's player-side collection. Sample the same
    // visible course; an answer must not carve a phantom swim back home.
    internal void PinSwim(Vector2 camera)
    {
        int t=Tick-1;
        if(Index!=12||t<1||escaping!=0||NPC.IsABestiaryIconDummy||NPC.Opacity<.02f)return;
        var m=CanticleTime.Read(Index,Phase,t);
        if(m.Act!=1||m.Open||m.Age<m.Q(5)||cantorPart!=m.Part||cantorStage!=Phase)return;
        CanticleLight.Traverse(NPC,m,CanticleArc(m),camera,Keel,cantorAnswer!=0,true);
    }

    partial void CanticleInk(Vector2 camera,bool front)
    {
        int t=Tick-1;
        if(t<1||escaping!=0||NPC.IsABestiaryIconDummy||NPC.Opacity<.02f)return;
        var m=CanticleTime.Read(Index,Phase,t);
        bool inTime=cantorPart==m.Part&&cantorStage==Phase;
        int answer=inTime?cantorAnswer:0;
        CanticleLight.Actor(NPC,m,camera,front,answer,m.Age-cantorSince);
        if(m.Open||!inTime)return;
        if(m.Duet&&cantorAt>=0&&!cantorLost)
            CanticleLight.Solo(NPC,m,camera,front,cantorPrint,cantorAt,cantorGravity,
                answer,cantorSince,cantorAnswerAt,cantorHold);
        if(Index!=12)return;
        if(m.Act==1&&!front&&m.Age>=m.Q(5))
            CanticleLight.Traverse(NPC,m,CanticleArc(m),camera,Keel,answer!=0);
        if(m.Act!=2||front)return;
        int played=HeardPrints();
        for(int k=0;k<4;k++)
            if((played&(1<<k))!=0)
                CanticleLight.Footfall(m,k,PriorPrint(k)-camera,PrintAxis(k),camera);
    }
}
internal static partial class CanticleLight
{
    // Offsets measured at each of the 16 authored cels (screen pixels at
    // 1.70 visual size). In particular the saint's lamps are not the wrists.
    static readonly Vector2[] iris={new(8,-19),new(4,-19),new(1,-15),new(-1,-12),new(-1,-11),new(-1,-11),
        new(1,-13),new(4,-14),new(8,-15),new(13,-14),new(15,-12),new(17,-11),new(18,-11),
        new(17,-12),new(15,-15),new(12,-18)};
    static readonly Vector2[] port={new(-81,-6),new(-79,-3),new(-78,-2),new(-77,-2),new(-76,-1),new(-77,-1),
        new(-78,-2),new(-79,-3),new(-81,-6),new(-83,-10),new(-84,-13),new(-84,-14),new(-84,-16),
        new(-84,-14),new(-84,-13),new(-83,-9)};
    static readonly Vector2[] starboard={new(84,-3),new(86,-7),new(87,-11),new(88,-14),new(89,-14),
        new(88,-14),new(87,-11),new(86,-7),new(84,-2),new(82,1),new(81,5),new(80,4),
        new(79,3),new(80,4),new(81,4),new(82,2)};
    static Vector2 Joint(NPC n,Vector2 p,Vector2 local,Vector2 scale)
        =>p+(local*scale*n.scale).RotatedBy(n.rotation);

    internal static void Actor(NPC actor,CanticleTime m,Vector2 camera,bool front,int answer,int since)
    {
        Vector2 p=actor.Center-camera;
        if(!TideFX.InRange(p,445))return;
        var reserve=Protected(camera);
        int t=m.Age,id=m.Id,cel=(int)actor.frameCounter&15;
        int strike=t-m.Climax;
        float wind=(m.Base+t)*.064f;
        float load=EaseInCubic(1+strike/(float)m.Hold)*(1-EaseOutExpo(strike/8f));
        float open=strike<0?0:EaseOutExpo(strike/14f);
        float kick=open*(1-EaseInOutQuint((strike-4)/18f));
        float opacity=actor.Opacity*Limit(p,reserve,60,155);
        float pull=m.Open?0:1-EaseInOutQuint(1+(t-m.Rest)/24f);
        Vector2 scale=new(1-.124f*load+.084f*kick,1+.09f*load-.046f*kick);
        int key=unchecked(0x220301+actor.whoAmI*9193+m.Base*229+m.Phase*2939);
        var color=Paint(id);var inner=Paint(id,true);
        if(id==10){
            var pupil=Joint(actor,p,iris[cel],scale);
            float pinch=1-.81f*load;
            if(front){
                TideFX.Stamp(Sigil.SoftGlow,pupil,new Vector2(23+14*kick,9+31*pinch),actor.rotation,
                    color,opacity*(.39f+.38f*load),wind);
                TideFX.Stamp(Sigil.SharpSpark,pupil,new Vector2(26*pinch+4,6),actor.rotation+PI*.5f,
                    color,opacity*(.35f+.36f*load),-wind);
                Strike(key,strike,pupil,-Vector2.UnitY,10,color,63,.76f*opacity);
                return;
            }
            if(pull<=0)return;
            TideFX.Stamp(Sigil.SmokePuff,pupil,new Vector2(336,174),actor.rotation,inner,
                (.34f+.31f*load)*opacity*pull,wind);
            Span<Vector2> limb=stackalloc Vector2[16];
            for(int k=-1;k<=1;k+=2){
                float shut=answer==k?1-EaseInOutQuint((since-7)/26f):0;
                float lift=(1-.71f*shut)*pinch;
                for(int i=0;i<limb.Length;i++){
                    float u=i/15f;
                    var off=new Vector2((1-2*u)*166,k*(99+37*kick)*Sin(PI*u)*lift);
                    limb[i]=pupil+off.RotatedBy(actor.rotation+.11f*m.Flow*Cos(wind*.57f));
                }
                TideFX.Trail(limb,19+17*kick,inner,opacity*pull*(.29f+.38f*load),wind*k,.09f,false,reserve,83);
                float tilt=.16f*Sin(wind+k);
                var brow=pupil+new Vector2(k*(136+11*kick),-4+18*Cos(wind*.65f+k)).RotatedBy(actor.rotation);
                Icon(10,brow,76+28*kick,tilt,.48f+.61f*lift,color,opacity*pull*(.47f+.43f*load),t,.07f,k>0);
            }
        }else if(id==11){
            int hand=t<m.Q(m.Act==2?18:16)?m.Flow:t<m.Q(24)?-m.Flow:m.Flow;
            for(int s=-1;s<=1;s+=2){
                var lamp=Joint(actor,p,s<0?port[cel]:starboard[cel],scale);
                int act=m.Act==2?(hand==m.Flow&&t>=m.Q(24)?24:hand==m.Flow?12:18):
                    hand==m.Flow?(t>=m.Q(24)?24:8):16;
                int age=t-m.Q(act);
                bool silent=answer!=0&&s==-m.Flow&&t<m.Q(24);
                bool both=m.Act==3&&t>=m.Q(24)+7&&t<m.Q(30);
                if(both&&s==-m.Flow)age=t-m.Q(24)-7;
                float awake=(both||hand==s)&&!silent?1:0;
                float breathe=(.17f+.63f*awake+.19f*load)*pull;
                if(front){
                    if(awake>0)Strike(key+s*137+act,age,lamp,new Vector2(s*.46f,-.9f),id,color,59,.77f*opacity);
                    if(silent){
                        TideFX.Stamp(Sigil.SmokePuff,lamp,new Vector2(49,66),s*.21f,inner,.84f*opacity*pull,wind);
                        continue;
                    }
                    Ink(Sigil.Ghostlight,lamp-new Vector2(0,9*breathe),new Vector2(20+22*breathe,29+29*breathe),
                        .18f*Sin(2*wind+s),color,.81f*breathe*opacity,t,0,s<0,Current.Breaker);
                }else if(pull>0){
                    float swing=(.21f*Sin(wind*1.43f+s)+.19f*s*load);
                    var bow=lamp+new Vector2(s*(37+31*breathe),31+22*Cos(wind+s));
                    TideFX.Stamp(Sigil.SmokePuff,bow,new Vector2(124,136),swing,inner,
                        opacity*(.27f+.38f*breathe)*pull,-wind);
                    Ink(Sigil.Thurible,bow,new Vector2(59+28*breathe,91+38*breathe),
                        swing,inner,opacity*(.18f*pull+.35f*breathe),t,.16f,s>0,Current.Spill);
                }
            }
        }else{
            bool stopped=m.Act==1&&t>=m.Freeze&&t<m.Replay;
            bool goingBack=m.Act==1&&m.Homebound&&answer==0;
            float flip=m.Act==1?EaseInOutQuint((t-m.Freeze)/23f):.16f*Sin(wind);
            var throat=Joint(actor,p,new Vector2(0,4),scale);
            if(front){
                TideFX.Stamp(Sigil.SoftGlow,throat,new Vector2(22,47),actor.rotation,color,
                    (.2f+.57f*load)*opacity,wind);
                Strike(key,strike,throat,new Vector2(m.Flow,0),12,color,56,.79f*opacity);
                if(goingBack)Strike(key^21931,t-m.Replay,throat,new Vector2(-m.Flow,0),12,color,69,.73f*opacity);
                return;
            }
            if(pull<=0)return;
            for(int s=-1;s<=1;s+=2){
                var tip=Joint(actor,p,new Vector2(108*s,21*s+18*Sin(wind+s)),scale);
                float angle=.29f*s+.18f*Sin(wind+s)+flip*PI;
                float fold=stopped?.39f+.33f*flip:1;
                var basePoint=tip+new Vector2(22*s,-3);
                TideFX.Stamp(Sigil.SmokePuff,basePoint,new Vector2(98,65),angle,inner,.39f*opacity*pull,wind);
                Ink(Sigil.Glasswing,basePoint,new Vector2(93+42*kick,(54+45*load)*fold),angle,color,
                    (.44f+.32f*load+.17f*kick)*opacity*pull,goingBack?-t:t,.11f,s>0);
                if(!stopped)continue;
                Ink(Sigil.TimeEye,tip,new Vector2(62,49),angle,inner,.53f*opacity*pull,t,.08f,s<0,Current.Vein);
            }
        }
    }

    internal static void Solo(NPC npc,CanticleTime m,Vector2 camera,bool front,Vector2 centre,
        int start,int gravity,int side,int answered,Vector2 at,int held)
    {
        int t=m.Age-start,id=m.Id;
        int age=m.Age-answered;
        if(t<0||side!=0&&age>=32||side==0&&m.Age>=m.ReplyEnd)return;
        var hue=Paint(id);var shade=Paint(id,true);
        Vector2 anchor=centre-camera;
        float rise=EaseOutExpo((t+1)/12f);
        float onset=EaseInCubic(t/(float)(m.ReplyEnd-start));
        int key=unchecked(0x4181010+npc.whoAmI*197+m.Base*103+m.Phase*9573);
        if(side!=0){
            if(!front)return;
            Vector2 p=at-camera;
            var axis=(npc.Center-at).SafeNormalize(-Vector2.UnitY);
            float k=EaseInOutQuint(age/25f),ash=EaseInOutQuint((age-16)/15f);
            Vector2 tip=Vector2.Lerp(p,npc.Center-camera,k)+Normal(axis)*(side*54*Sin(k*PI));
            Span<Vector2> trace=stackalloc Vector2[11];
            for(int i=0;i<trace.Length;i++){
                float u=EaseInOutQuint((age-i)/25f);
                trace[i]=Vector2.Lerp(p,npc.Center-camera,u)+Normal(axis)*(side*54*Sin(u*PI));
            }
            TideFX.Trail(trace,23,hue,.72f,.08f*t,ash,false,Protected(camera),36);
            float angle=id==11?1.91f*k:axis.ToRotation()+.61f*k;
            Icon(id,tip,53+16*k,angle,id==10?1-.82f*k:1,hue,.89f,t,ash);
            Strike(key,age,p,axis,id,hue,79,.89f);
            if(age>=23)Strike(key^7118,age-23,tip,axis,id,hue,48,.55f);
            return;
        }
        if(front)return;
        if(id==10){
            for(int k=-1;k<=1;k+=2){
                var p=anchor+new Vector2(97*k,0);
                float eyelid=.74f+.17f*Sin(.18f*t+k);
                TideFX.Stamp(Sigil.SmokePuff,p,new Vector2(98,86),k*.17f,shade,.68f*rise,t*.031f);
                Icon(id,p,85-13*onset,0,eyelid,hue,.84f*rise,t,.13f,k>0);
            }
        }else if(id==11){
            var baseMark=anchor+new Vector2(0,26*gravity);
            var tilt=Sin(t*.169f)*.11f;
            var lever=new Vector2(0,-1*gravity);
            TideFX.Stamp(Sigil.SmokePuff,anchor,new Vector2(135,91),tilt,shade,.63f*rise,t*.036f);
            Icon(id,anchor,74+9*onset,tilt,1,hue,.86f*rise,t,.15f,m.Flow<0);
            for(int s=-1;s<=1;s+=2){
                var guide=baseMark+new Vector2(s*42,0);
                Ink(Sigil.Ghostlight,guide+lever*(48*onset+14),new Vector2(19,33),tilt,
                    hue,.64f*rise,t,.17f,s<0,Current.Fall);
            }
        }else{
            float q=Unit(held/8f);
            TideFX.Stamp(Sigil.SmokePuff,anchor,new Vector2(130,79),.15f,shade,.67f*rise,t*.032f);
            Icon(id,anchor+new Vector2(0,-47),73-16*q,-.4f+.4f*q,.91f,hue,.86f*rise,t,.08f);
            Ink(Sigil.TimeEye,anchor,new Vector2(84-38*q,57-18*q),PI*(onset-.83f*q),shade,.66f*rise,t,.26f);
        }
    }

    internal static void Traverse(NPC npc,CanticleTime m,CanticleSwim swim,Vector2 camera,float keel,bool answered,bool pin=false)
    {
        if(answered&&m.Age>=m.Freeze)return;
        if(pin&&(m.Outbound||m.Homebound)){
            // No advance protection along the now invisible portion of the
            // course: only the physical stroke the eye has just crossed.
            int previous=m.Outbound?m.Age-m.Climax:m.Swim-(m.Age-m.Replay);
            CuePocket.Guard(swim.Step(previous,m.Swim)-camera,npc.Center-camera,25,.84f);
            return;
        }
        bool reverse=m.Age>=m.Freeze;
        int go=reverse?m.Replay:m.Climax;
        int lead=reverse?m.Replay-m.ReplyEnd:m.Climax-m.Q(5);
        int until=go-m.Age;
        if(until<=0||until>lead)return;
        float load=EaseInCubic(1-until/(float)lead);
        float rise=EaseOutExpo((lead-until+1)/14f);
        var hue=Paint(12);
        Span<Vector2> path=stackalloc Vector2[43];
        int count=m.Swim;
        for(int i=0;i<=count;i++)
            path[i]=swim.Step(reverse?i:count-i,count)-camera;
        var refuge=Protected(camera);
        if(pin){
            // Guard the axis, not the width of the water. The character is
            // already in front of this pass. Leave room for impact on the lip.
            for(int i=1;i<=count;i++){
                var a=path[i-1];var b=path[i];
                float near=refuge.HasValue?1-EaseInOutQuint(
                    (Vector2.Distance((a+b)*.5f,refuge.Value)-54)/135f):0;
                float power=(.68f+.11f*near+.05f*load)*rise;
                CuePocket.Guard(a,b,21+4*near,power);
            }
            return;
        }
        var origin=path[count];var tip=path[0];
        var direction=(path[count-1]-origin).SafeNormalize(Vector2.UnitX);
        var exit=(tip-path[1]).SafeNormalize(direction);
        TideFX.Wisp(path[..(count+1)],keel*(2.5f-.42f*load),hue,
            rise*(.45f+.32f*load),m.Age*.069f,.09f,refuge,24,.17f);
        Icon(12,tip,84-18*load,exit.ToRotation(),.85f,hue,.67f*rise,m.Age,.2f);
        if(until<=3){
            TideFX.Flash(origin,53,hue,3-until,.61f);
            Chaff(unchecked(0x29175+m.Part*739+go*239+npc.whoAmI),origin,direction*3,12,hue,7,3-until);
        }
    }
    internal static void Footfall(CanticleTime m,int slot,Vector2 p,Vector2 along,Vector2 camera)
    {
        int a=m.Age-m.Q(2+2*slot),b=m.Age-m.Q(12+(3-slot)*4);
        if(a<0||b>=14)return;
        var hue=Paint(12,true);
        float rise=EaseOutExpo((a+1)/11f);
        float load=EaseInCubic(1+b/19f);
        float ash=EaseInOutQuint(b/13f);
        float spring=EaseOutExpo(b/11f);
        float light=rise*Limit(p,Protected(camera),18,63);
        float span=(49+14*rise-13*load)*(1-.63f*spring);
        float angle=along.ToRotation()+PI*.5f+(.16f*Sin(a*.11f)-.46f)*(1-load)+spring*.76f;
        TideFX.Stamp(Sigil.SmokePuff,p,new Vector2(83,55),angle,hue,.57f*light,.05f*a,ash);
        var waist=p-Axis(angle)*(.03f*span)-Normal(Axis(angle))*(.038f*span);
        Ink(Sigil.Chronolith,waist,new Vector2(span,span),angle,hue,
            (.59f+.28f*load)*light,a,.09f+ash*.91f,false,Current.Vein,.29f);
        if(b<0)return;
        // The old footprint is read at the start of a verse. The actual
        // hazards are still the separate approaching fins, not the print.
        int key=unchecked(0x213B11+slot*7813+m.Base*109+m.Phase*4729);
        Strike(key,b,p,-along,12,hue,39,.52f*light);
    }
}

