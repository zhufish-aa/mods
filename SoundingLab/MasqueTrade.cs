using System;
using System.Reflection;
using Aftertides;
using Microsoft.Xna.Framework;
using Terraria;
namespace SoundingLab;

public sealed partial class Probe
{
    // An optional second musician. Only the ordinary movement keys may
    // change. Item use, position, clock, gravity, damage and V belong to
    // the same OpenSea call as a completely unattended attempt.
    string masqueMode;
    float masqueRail,masqueStop;
    bool masqueUnder;
    int masqueLastAsk,masqueClosed,masquePrior,masqueStart;
    const BindingFlags MRead=BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance;
    static readonly Type mChrono=typeof(TideLord).Assembly.GetType("Aftertides.MasqueTime");
    static readonly MethodInfo mAt=mChrono?.GetMethod("At",BindingFlags.Static|BindingFlags.NonPublic);
    static T MQ<T>(object box,string member)=>(T)box.GetType().GetProperty(member,MRead).GetValue(box);
    static int ToSeat(Player hero,float x)
    {
        float desired=Math.Clamp((x-hero.Center.X)*.104f,-4.38f,4.38f);
        float error=desired-hero.velocity.X;
        return Math.Abs(error)<.25f?0:Math.Sign(error);
    }
    partial void MasqueHands(int tick,int id,Player hero,NPC boss,ref int horizontal,ref bool rising)
    {
        if(id is <13 or >15)return;
        if(tick==0){
            masqueRail=hero.Center.X;
            masqueMode=Environment.GetEnvironmentVariable("AFTERTIDES_MASQUE");
            masqueLastAsk=masqueClosed=masquePrior=masqueStart=0;
        }
        if(masqueMode is not ("answer" or "refuse" or "see" or "late" or "read" or "wait" or "play"))return;
        Check(mAt!=null,"Masque public staging hook installed");
        if(!boss.active||boss.ModNPC is not TideLord lord)return;
        int phase=(int)boss.ai[1],actual=(int)boss.ai[0]-1;
        if(actual<1){
            if(masqueClosed!=masqueLastAsk){
                Write($"MASQUE cut id={id+1} mode={masqueMode} t={tick-1} phase={phase} ask={masqueLastAsk}");
                masqueClosed=masqueLastAsk;
            }
            return;
        }
        var m=mAt.Invoke(null,new object[]{id,phase,actual});
        int act=MQ<int>(m,"Act"),age=MQ<int>(m,"Age"),flow=MQ<int>(m,"Flow");
        int rest=MQ<int>(m,"Rest"),climax=MQ<int>(m,"Climax"),answer=MQ<int>(m,"Return");
        if(age==0)
            Write(FormattableString.Invariant($"MASQUE turn id={id+1} t={tick-1} phase={phase} act={act} side={flow} C={climax} R={answer} rest={rest} x={hero.Center.X:F2} y={hero.Center.Y:F2}"));
        if(act==0&&id==13){
            // Use only the actual projected stop on the lower manual.
            // The upper is unknown until it is published in the boss AI.
            if(age==climax-43)masqueStop=boss.ai[2];
            if(age==answer-45){
                float offset=boss.ai[2]-masqueStop;
                bool held=Math.Abs(offset)<.2f;
                Check(held||Math.Abs(offset+flow*(Terraria.Main.expertMode?132:146))<.2f,"second stop under the first or two notes away");
                Write(FormattableString.Invariant($"MASQUE register id=14 mode={masqueMode} t={tick-1} phase={phase} first={masqueStop:F1} second={boss.ai[2]:F1} held={(held?1:0)}"));
            }
            if(masqueMode=="play"&&age>=climax-33&&age<rest){
                bool ready=age<answer-45||age>=answer-31;
                float target=age>=answer-31?boss.ai[2]:masqueStop;
                horizontal=ToSeat(hero,target);
                rising=ready&&age<answer-45&&hero.Center.Y-boss.ai[3]>75;
                return;
            }
        }
        if(act==0&&age>=rest&&masqueMode!="see"){
            rising=false;horizontal=0;
            return;
        }
        bool read=masqueMode is "read" or "wait" or "play";
        if(read&&id==14&&act==1&&age>=rest){
            // Put the boots on the pier when the reverse dance is coming.
            horizontal=0;rising=false;
            return;
        }
        if(read&&id==14&&act==2){
            // A bowed diagonal enters low and leaves high. Step toward
            // its low side, ascend, let go, then vault over the return.
            // Two delays; neither case asks for any extra jumps/flight.
            int pause=masqueMode=="wait"?17:10;
            if(age==0)masqueUnder=false;
            if(age<pause)return;
            int first=climax+pause-26; 
            int second=answer+pause-38;
            horizontal=age<climax+6?-flow:age<answer-47?flow:age<answer+18?-flow:flow;
            rising=age>=first&&age<first+44||age>=second&&age<second+46;
            if(age==answer-32){
                // Observe only the visible shoulder: a fast run can
                // place the curtsy's return above us rather than ahead.
                var shoulder=boss.Center-hero.Center;
                masqueUnder=shoulder.Y< -88&&Math.Abs(shoulder.X)<174;
                Write(FormattableString.Invariant($"MASQUE read-return id=15 phase={phase} t={tick} shoulder={shoulder.X:F1},{shoulder.Y:F1} low={(masqueUnder?1:0)}"));
            }
            if(masqueUnder&&age>=answer-32&&age<answer+26){
                horizontal=flow;
                rising=false;
            }
            if(age>=rest||Math.Abs(hero.Center.X-masqueRail)>608&&Math.Sign(hero.Center.X-masqueRail)==horizontal)
                horizontal=0;
            if(age==climax-1||age==climax+18||age==answer-1||age==answer+21||age==rest)
                Write(FormattableString.Invariant($"MASQUE vault id=15 phase={phase} mode={masqueMode} t={tick} age={age} xy={hero.Center.X:F1},{hero.Center.Y:F1} v={hero.velocity.X:F1},{hero.velocity.Y:F1} key={horizontal},{(rising?1:0)}"));
            return;
        }
        if(act!=1)return;
        object card=MQ<object>(lord,"SoloCard");
        int side=MQ<int>(card,"Side");
        if(side==0||MQ<int>(card,"Bar")!=MQ<int>(m,"Base")||MQ<int>(card,"Phase")!=phase)return;
        int seal=MQ<int>(m,"Seal"),bits=MQ<int>(card,"Marks");
        int ask=MQ<int>(lord,"MasqueAsks"),won=MQ<int>(lord,"MasqueWins");
        int at=MQ<int>(card,"At"),then=MQ<int>(card,"Then");
        var root=MQ<Vector2>(card,"Origin");
        var delta=hero.Center-root;
        if(ask!=masqueLastAsk){
            masqueLastAsk=ask;masquePrior=0;masqueStart=tick-1;
            Write(FormattableString.Invariant($"MASQUE begin id={id+1} mode={masqueMode} phase={phase} ask={ask} t={tick-1} x={root.X:F2} y={root.Y:F2} side={side} seal={seal}"));
        }
        bool harvested=(bool)card.GetType().GetMethod("Won",MRead).Invoke(card,new object[]{id});
        if((harvested||age>=seal)&&masqueClosed!=ask){
            masqueClosed=ask;
            var a=MQ<Vector2>(card,"First")-root;
            var b=MQ<Vector2>(card,"Second")-root;
            bool legal=(bool)card.GetType().GetMethod("Legal",MRead).Invoke(card,new[]{m});
            Check(legal&&at<seal&&then<seal,"accepted samples in bounds; nothing retroactive");
            Write(FormattableString.Invariant($"MASQUE end id={id+1} mode={masqueMode} phase={phase} ask={ask} t={tick-1} first={masqueStart} age={age} a={at}:{a.X:F1},{a.Y:F1} b={then}:{b.X:F1},{b.Y:F1} bits={bits} seal={seal} won={(harvested?1:0)} total={won}/{ask}"));
        }
        if(masqueMode=="play"&&id==15&&harvested&&age>=seal&&age<rest){
            // A filled pair of sockets makes a refuge the player can use.
            // This remains an ordinary control decision, not immunity.
            horizontal=ToSeat(hero,root.X);rising=false;
            return;
        }
        if(age>=seal)return;
        if(masqueMode!="see"){
            horizontal=0;rising=false;
            int pause=masqueMode is "late" or "wait"?13:6;
            if(masqueMode=="refuse"){
                // Be still for first two invitations. Leave the two drops
                // without skimming either one in the third.
                if(id==15&&age>pause&&age<49)
                    horizontal=root.X>masqueRail?-1:1;
            }else if(age>=pause&&!harvested){
                if(id==13){
                    horizontal=ToSeat(hero,root.X+side*86);
                    rising=age>=pause+13&&age<pause+29;
                }else if(id==14){
                    horizontal=root.X>masqueRail? -1:1;
                    rising=age<pause+10;
                }else{
                    // Do not clear, pull or arm a projectile for the test.
                    // Keeping the original centre leaves a 48px side skim.
                    horizontal=ToSeat(hero,root.X);
                }
            }
            float rail=hero.Center.X-masqueRail;
            if(Math.Abs(rail)>624&&Math.Sign(rail)==horizontal)horizontal=0;
        }
        if(age%11==0||bits!=masquePrior)
            Write(FormattableString.Invariant($"MASQUE key id={id+1} t={tick} phase={phase} age={age} d={delta.X:F1},{delta.Y:F1} v={hero.velocity.X:F2},{hero.velocity.Y:F2} input={horizontal},{(rising?1:0)} immune={(hero.immune?1:0)} bits={bits}"));
        masquePrior=bits;
    }
}
