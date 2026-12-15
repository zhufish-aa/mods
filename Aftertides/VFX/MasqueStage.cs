using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
namespace Aftertides;

public sealed partial class Echo
{
    internal void ReadReed(int host,ref LipPair pair,int side,bool answer)
    {
        if(started&&index==13&&Owner==host&&MasqueVoice)
            pair.Hear(MasqueLine,MasqueStep,side,answer);
    }
}

public abstract partial class TideLord
{
    partial void MasqueInk(Vector2 camera,bool front)
    {
        // Tick==1 is the exit from the prologue; the first Dance has not
        // supplied a mark yet. Never issue a forecast for the wrong phase.
        if(Tick<2||Index is <13 or >15||Phase is <0 or >2)return;
        Surge.MasquePerformance(NPC,camera,front,MasqueTime.At(Index,Phase,Tick-1),Mark,SoloCard,Keel,dash);
    }
}

internal static partial class Surge
{
    internal static void MasquePerformance(NPC actor,Vector2 camera,bool front,MasqueTime m,Vector2 mark,
        DanceCard card,float radius,bool dash)
    {
        var p=actor.Center-camera;
        var run=MasqueRun.Read(m);
        if(!front){
            if(m.Id==13&&m.Act is 0 or 3)PipeMouths(actor.whoAmI,camera);
            if(run.Exists)OpenFloor(mark-camera,m,run,radius,dash);

        }
        if(front&&m.Id==13&&m.Act==0)Keybed(actor.whoAmI,mark,camera,m);
        if(front&&m.Id==13&&m.Act==1&&m.Age>=m.Seal&&m.Age<m.Return+21)
            EngraveRest(actor.whoAmI,camera,m,card);
        if(front&&card.Here(m))ShowCall(camera,m,card);
        if(!Near(p,348))return;
        int since=m.Age<m.Return-m.Hold?m.Age-m.Climax:m.Age-m.Return;
        float pull=since<0?EaseInCubic(1+since/(float)m.Hold):0;
        float kick=since<0?0:1-EaseInOutQuint(since/25f);
        float hush=1-EaseInOutQuint((m.Age-m.Rest+9)/28f);
        float breath=.19f+.81f*hush;
        float score=m.Base+m.Age;
        float pulse=Tau*m.Age*12/m.Length;
        int key=unchecked(0x78B8A7+m.Id*4873+m.Part*3643+m.Phase*17191+actor.whoAmI*277);
        int face=actor.spriteDirection==1?-1:1;
        var c=Voices[m.Id];
        var wash=Forecast(c);
        float room=Room(p,127);
        float bank=actor.rotation;
        // Physical clothing, independent of the luminous airway which has
        // already been cut into the floor. No full-bright fringe over the
        // hero, even if she takes the hit and slides under the boss.
        if(!front){
            float open=breath*(.42f+.58f*room)*(Glass.Quiet?.68f:1);
            switch(m.Id){
                case 13:Conduct(p,bank,score,pulse,m,open,pull,kick);break;
                case 14:WaltzSkirt(p,face,bank,score,pulse,actor.velocity,open,pull,kick);break;
                case 15:InverseBloom(p,bank,score,pulse,m,open,pull,kick);break;
            }
            return;
        }
        if(dash&&run.Charging(m.Age)){
            int stride=m.Age-run.Release+1;
            var lead=(run.At(stride)-run.At(stride-1)).SafeNormalize(Vector2.UnitX);
            var brow=p+lead*radius;
            var bossCuff=m.Id==13?Sigil.DoubleReed:m.Id==14?Sigil.CourtClasp:Sigil.Moonbud;
            float roll=m.Id==15?1.27f:0;
            TideFX.Infuse(bossCuff,brow,X(radius*1.23f,radius*1.07f),
                lead.ToRotation()+roll,c,Room(brow,55)*.87f,score,force:.82f,motion:Season(m.Id));
            Peak(brow,stride-1,c,radius*1.62f,.91f);
        }
        float mount=radius*(m.Id==14?.77f:.68f);
        Vector2 spot=m.Id switch{
            13=>p+X(3,9+mount*.55f).RotatedBy(bank),
            14=>p+X(-face*17,mount*1.08f).RotatedBy(bank),
            _=>p+X(4,mount*.81f).RotatedBy(bank)
        };
        var emblem=m.Id switch{13=>Sigil.Cantor,14=>Sigil.CourtClasp,_=>Sigil.Binate};
        float alpha=Room(spot,81)*(.33f+.58f*pull+.58f*kick)*breath;
        float size=m.Id==14?44:36;
        float curl=bank+.097f*Cos(score*.14f);
        TideFX.Infuse(emblem,spot,X(size*(.94f+.37f*kick),size*(1-.19f*pull)),curl,
            since<0?wash:c,alpha,score,force:.74f,motion:Season(m.Id));
        if(m.Age>=m.Rest)return;
        float arm=m.Id==13?-.8f:m.Id==15?-PI*.5f:face>0?PI:0;
        if(since is >=-3 and <0){
            Notice(spot,3+since,c,42,.8f,arm);
            if(since==-3)TideFX.Spray(key+m.Age,spot,-U(arm)*1.73f,Grain(m.Id),c,3,2.7f,15,7,Buoyancy(m.Id));
        }
        Peak(spot,since,c,85,.84f);
        if(since==0)TideFX.Spray(key+m.Age,spot,U(arm)*2.1f+actor.velocity*.14f,Grain(m.Id),c,Glass.Quiet?4:10,5,25,8,Buoyancy(m.Id));
    }

    // A second, lower row of valves depresses an eighth note after the
    // wrists. The stem stays with the body as the socket rolls open.
    static void Conduct(Vector2 p,float bank,float score,float pulse,MasqueTime m,float open,float pull,float kick)
    {
        var c=Voices[13];var wash=Forecast(c);
        Span<Vector2> crook=stackalloc Vector2[11];
        for(int i=0;i<4;i++){
            int side=i%2==0?-1:1;
            int low=i/2;
            float beat=Cos(pulse*.5f+side*m.Flow*1.03f-low*PI*.5f);
            float length=132+20*beat+32*kick-19*pull+21*low;
            float clock=score+i*11;
            for(int j=0;j<crook.Length;j++){
                float q=j/10f;
                crook[j]=p+X(side*(24+length*q),-37+49*low+
                    q*(24+29*low-12*beat+38*kick)+Sin(PI*q)*(-23+19*low+7*beat)).RotatedBy(bank);
            }
            TideFX.Warp(Sigil.Whistle,crook,84+10*beat-22*pull+19*kick,wash,open*(.68f+.24f*kick),
                clock*.024f,0,flipX:side<0,landscape:true,glint:Fract(clock*.044f),flex:.2f);
        }
    }

    // Curtsy: warp an entire hand-painted train along a raised, changing
    // hem. One front comes to rest before the lining does. Its clasp and
    // the travelling highlights share that hem, not screen-space motion.
    static void WaltzSkirt(Vector2 p,int face,float bank,float score,float beat,Vector2 motion,
        float open,float pull,float kick)
    {
        var c=Voices[14];
        Span<Vector2> hem=stackalloc Vector2[18];
        for(int layer=0;layer<2;layer++){
            float age=score-7*layer,skirt=Cos(.11f*age+.27f*Cos(beat));
            float spread=172+24*skirt+Min(50,Abs(motion.X)*2.9f)+37*kick-34*pull-42*layer;
            // The tassels trail the body; the shoulder is at the right of
            // the original silhouette, so sample from body to tassels.
            for(int j=0;j<hem.Length;j++){
                float q=j/17f;
                float lag=q*q*(1-.55f*pull);
                float drag=lag*Math.Clamp(-motion.Y*4,-65,59);
                float lace=Sin(PI*q)*(.19f*spread+21*Sin(8*q-.12f*age));
                hem[j]=p+X(face*(15+q*spread),14+28*layer-22*kick+drag+
                    (31-23*layer+29*skirt)*q+lace).RotatedBy(bank*.93f);
            }
            TideFX.Warp(layer==0?Sigil.RuchedTrain:Sigil.HibiscusTrain,hem,
                (layer==0?151:81)*(1+.12f*skirt-.26f*pull+.17f*kick),
                layer==0?c:Forecast(c),open*(layer==0?.77f:.58f),
                age*.017f,0,true,face<0,refuge:HighRefuge,radius:103,
                landscape:true,glint:Fract(age*.023f),flex:.24f);
        }
    }

    // The bud opens bottom first. The outer bank retains last beat's
    // pressure while the inner pair have already closed to the next rain.
    static void InverseBloom(Vector2 p,float bank,float score,float beat,MasqueTime m,float open,float pull,float kick)
    {
        var c=Voices[15];
        Span<Vector2> vein=stackalloc Vector2[13];
        for(int i=0;i<5;i++){
            int side=i==4?0:i%2==0?-1:1;
            int row=i/2;
            float clock=score+7*side-10*row;
            float bud=Cos(beat/3f-.84f*row+side*m.Flow*.72f);
            float tilt=bank+side*(1.04f-.33f*row+.16f*bud-.54f*pull+.22f*kick);
            for(int j=0;j<vein.Length;j++){
                float q=j/12f;
                float lip=17*Sin(q*5-clock*.105f);
                var off=X(side*(13+lip*(1-q)-17*Sin(PI*q)),(q-1)*(157+18*bud+31*kick-39*pull));
                vein[j]=p+X(0,55)+off.RotatedBy(tilt);
            }
            TideFX.Surfing(Sigil.Moonbud,vein,106+12*row+19*kick-36*pull,c,open*(row==2?.39f:.61f),
                clock,flipX:side<0,force:.84f,motion:Current.Spill);
        }
    }

    // Two carved lips under the boots, not the upright jump key from
    // the next phrase. No invitation on top of a live pipe. In particular
    // the second stop cannot show until the last of the first rank is gone.
    static void Keybed(int host,Vector2 world,Vector2 camera,MasqueTime m)
    {
        bool echo=m.Age>=m.Return-45;
        int strike=echo?m.Return:m.Climax;
        int start=echo?Math.Max(m.Return-43,m.Climax+m.Q(5)+(Main.expertMode?36:32)):m.Climax-43;
        int stop=echo?m.Rest-21:m.Return-45;
        if(m.Age<start||m.Age>=stop||!PrimitiveTrail.Finite(world))return;
        var centre=world-camera;
        if(!Near(centre,146))return;
        // The anchor travels with the normal NPC packet. Until the
        // corresponding rank arrives, keep the instrument folded shut.
        bool present=false;
        foreach(var q in Main.ActiveProjectiles){
            if(q.ModProjectile is not Echo e||!e.OrganBell(host,out var d,out _))continue;
            float dx=Abs(q.Center.X-world.X);
            if(dx<32||Abs(d.X)>.01f)return;
            if(dx<529)present=true;
        }
        if(!present)return;
        int age=m.Age-start,to=m.Age-strike;
        float clock=m.Age+m.Base;
        float opened=EaseOutExpo((age+1)/11f);
        float fade=EaseInOutQuint(1-(stop-m.Age)/14f);
        float press=to<0?EaseInCubic(1+to/12f):1-EaseInOutQuint(to/26f);
        float move=10*press-7*(1-opened);
        var colour=echo?Tint(Voices[13],Cold,.43f):Tint(Invitation,Voices[13],.14f);
        float weight=opened*(1-.47f*fade);
        var foot=centre+X(0,31+move);
        Span<Vector2> wing=stackalloc Vector2[13];
        int key=OriginKey(foot,host*23+1589);
        for(int hand=-1;hand<=1;hand+=2){
            for(int j=0;j<wing.Length;j++){
                float u=j/12f;
                float reed=Sin(PI*u)*(6+3*Sin(clock*.12f+u*6));
                wing[j]=foot+X(hand*(53-48*u-4*press),reed-10*(1-u)*(1-u)*(1+press));
            }
            TideFX.Warp(Sigil.DoubleReed,wing,27+7*press,colour,.91f*weight,
                .018f*clock,fade,landscape:true,glint:Fract(.042f*clock),flex:.22f);
            if(to==0)TideFX.Spray(key+hand,wing[7],X(hand*.85f,-1.9f),Sigil.Foam,
                colour,3,2.6f,17,6,-.08f);
        }
        TideFX.Infuse(Sigil.Whistle,foot+X(0,8),X(49+6*press,21-6*press),
            -PI*.5f,colour,.85f*weight,clock,fade,motion:Current.Vein);
        if(to is >=0 and <3)Peak(foot,to,colour,35,.53f);
    }

    // Two hollow bells set into the neighbouring pipes. They lift off
    // just before the live reeds arrive. On the return a missing stop is
    // conditional: seeing two outer notes before the others arrive is not
    // authorisation to draw an opening.
    static void EngraveRest(int host,Vector2 camera,MasqueTime m,DanceCard card)
    {
        bool answer=m.Age>=m.Return-12;
        if(answer&&(!card.Here(m)||!card.Won(13)))return;
        LipPair pair=default;
        foreach(var q in Main.ActiveProjectiles)
            if(q.ModProjectile is Echo e)e.ReadReed(host,ref pair,m.Flow,answer);
        if(!pair.Read(answer,out int age,out int strike))return;
        float clock=m.Base+m.Age;
        float open=EaseOutExpo((age+1)/14f);
        float press=EaseInOutQuint((strike+17)/23f);
        float ash=EaseInOutQuint((strike-(answer?1:6))/12f);
        var inlay=Tint(Voices[13],Invitation,answer?.65f:.59f);
        Span<Vector2> cheek=stackalloc Vector2[13];
        for(int hand=-1;hand<=1;hand+=2){
            pair.Wind(cheek,hand,answer,camera,clock,press,open);
            if(!Near(cheek[6],113))continue;
            float weight=open*(.96f-.39f*ash);
            TideFX.Warp(Sigil.Whistle,cheek,(60+7*open-15*press),inlay,
                weight,clock*.019f,ash,flipX:(hand<0)!=answer,refuge:HighRefuge,radius:47,
                landscape:true,glint:Fract(.038f*age),flex:.24f);
        }
    }

    // Organ mouths are bound to live beam emitters, including late joins.
    // No duplicate line: the established hollow warning and two travelling
    // pressure fronts already use the emitter's own angle and firing clock.
    static void PipeMouths(int host,Vector2 camera)
    {
        var c=Voices[13];
        var wash=Forecast(c);
        Span<Vector2> stock=stackalloc Vector2[9];
        foreach(var q in Main.ActiveProjectiles){
            if(q.ModProjectile is not Echo e||!e.OrganBell(host,out var d,out int t))continue;
            var at=q.Center-camera;
            if(!Near(at,180))continue;
            var normal=N(d);
            int key=NoteKey(q,791);
            float clock=t+46+31*R(key);
            float spread=EaseOutExpo((t+46)/21f),seal=t<0?EaseInCubic((t+26)/26f):0;
            float flare=t>=0?1-EaseInOutQuint(t/19f):0;
            float ash=EaseInOutQuint(1-q.timeLeft/12f);
            float reach=(82+29*R(key+17))*(.75f+spread*.25f-.18f*seal+.19f*flare);
            float drift=Cos(clock*.121f)*7;
            for(int j=0;j<stock.Length;j++){
                float x=j/8f;
                stock[j]=at+d*(reach*(x-.81f))+normal*(drift*(1-x)*(1-x)+2*Sin(clock*.17f+x*7));
            }
            float width=69-19*seal+13*flare;
            float level=spread*Room(at,97)*(t<0?.68f:.89f);
            TideFX.Warp(Sigil.Whistle,stock,width,t<0?wash:c,level,.017f*clock,ash,
                landscape:true,glint:Fract(.045f*clock),flex:.18f);
            if(t is >=-3 and <=0&&t!=0)Notice(at,t+3,c,24,.66f,d.ToRotation());
            if(t is -3 or 0)TideFX.Spray(key+t,at,d*(t==0?3.1f:1.4f),Sigil.Foam,c,
                t==0?5:2,2.68f,17,5.6f,-.06f);
        }
    }
}
