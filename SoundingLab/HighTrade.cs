using System;
using System.Reflection;
using Aftertides;
using Terraria;
using Microsoft.Xna.Framework;
namespace SoundingLab;

public sealed partial class Probe
{
    // Optional physical input fixture. During the invitation the same
    // preparation (put feet down on the last clear bar) is used on both
    // tracks. No movement, gravity or timing state is ever written here.
    string tinesMode;
    int tinesReported;
    int tinesClosed;
    int tinesFirst;
    int tinesPrev;
    int tinesSlot;
    int tinesGesture;
    int tinesRound;
    int tinesSamples;
    const BindingFlags TinesRead=BindingFlags.NonPublic|BindingFlags.Public|BindingFlags.Instance;
    static readonly Type tinesTime=typeof(TideLord).Assembly.GetType("Aftertides.HighTime");
    static readonly MethodInfo tinesRead=tinesTime?.GetMethod("Read",BindingFlags.NonPublic|BindingFlags.Static);
    static readonly PropertyInfo tinesCall=typeof(TideLord).GetProperty("StepReply",TinesRead);
    static T TinesMember<T>(object obj,string key)=>(T)obj.GetType().GetProperty(key,TinesRead).GetValue(obj);

    // A second trace attempts to read the actual gaps using held/released
    // keys only. No future player samples, damage state or hostile slots.
    // "lace" takes the same route, but on a deliberately later reaction.
    float tinesRail,tinesHeel;
    internal static int Tread(float x,Player hero)
    {
        float desire=Math.Clamp((x-hero.Center.X)*.09f,-4.15f,4.15f);
        float error=desire-hero.velocity.X;
        return MathF.Abs(error)<.36f?0:Math.Sign(error);
    }
    void TinesLink(int id,int tick,Player hero,object time,object reply,ref int horizontal,ref bool rising)
    {
        int act=TinesMember<int>(time,"Act"),now=TinesMember<int>(time,"Age");
        int rest=TinesMember<int>(time,"Rest"),c=TinesMember<int>(time,"Climax");
        int flow=TinesMember<int>(time,"Flow");
        int pulse=TinesMember<int>(time,"PulseAt");
        int wait=tinesMode=="lace"?14:8;
        int side=TinesMember<int>(reply,"Side");
        var root=TinesMember<Vector2>(reply,"Origin");
        if(now==0){
            tinesHeel=hero.Center.X;
            Write(FormattableString.Invariant($"BRAID start id={id+1} act={act} t={tick-1} x={hero.Center.X:F1} y={hero.Center.Y:F1} side={flow} wait={wait}"));
        }
        if(act==0&&id==6){
            // First missing tooth opens along the boards. When the second
            // wheel coils, change tack and lift above its descending hub.
            var q=time.GetType().GetMethod("Q",TinesRead);
            int returnAt=(int)q.Invoke(time,new object[]{30})-46;
            int first=c-46;
            horizontal=0;rising=false;
            if(now>=first+wait&&now<returnAt-26)horizontal=flow;
            if(now>=returnAt+wait&&now<returnAt+101){
                horizontal=-flow;
                rising=now>=returnAt+wait+6&&now<returnAt+wait+49;
            }
        }else if(act==0&&id==8){
            // Refuse the chase. Stay between the marked jaws, and move
            // only once the body itself has picked a place to dive.
            rising=false;
            horizontal=now>=pulse-49+wait&&now<pulse+26?-flow:0;
        }else if(act==1&&now>=TinesMember<int>(time,"AnswerBy")){
            int dt=now-TinesMember<int>(time,"AnswerBy");
            if(id==5){
                horizontal=dt>=wait?Tread(root.X+24*flow,hero):0;
                rising=false;
            }else if(id==7||id==8||id==9){
                horizontal=id==9?Tread(root.X+side*118,hero):0;
                rising=false;
            }
        }else if(id==9&&act==2&&now>=rest){
            horizontal=0;rising=false;
        }else if(id==9&&act==3){
            // Walk the three openings by the old street, one at a time.
            int leave=c-40,pass=now-leave;
            if(pass==0)tinesHeel=hero.Center.X;
            int offset=pass<wait?0:pass<99?-75:pass<160?-21:32;
            horizontal=Tread(tinesHeel+offset,hero);rising=false;
        }
        float delta=hero.Center.X-tinesRail;
        if(Math.Abs(delta)>622&&Math.Sign(delta)==horizontal)horizontal=0;
        if(now==c||now==pulse||now==rest)
            Write(FormattableString.Invariant($"BRAID land id={id+1} act={act} t={tick-1} a={now} x={hero.Center.X:F1} y={hero.Center.Y:F1} dx={hero.Center.X-root.X:F1} dy={hero.Center.Y-root.Y:F1} key={horizontal},{(rising?1:0)}"));
    }

    partial void HighHands(int tick,int id,Player hero,NPC boss,ref int horizontal,ref bool rising)
    {
        if(id is <5 or >9)return;
        if(tick==0){
            tinesRail=hero.Center.X;
            tinesMode=Environment.GetEnvironmentVariable("AFTERTIDES_TINES");
            tinesReported=tinesClosed=tinesFirst=tinesPrev=tinesSlot=tinesGesture=tinesRound=tinesSamples=0;
        }
        bool traverse=tinesMode is "read" or "lace";
        if(!traverse&&tinesMode is not ("try" or "pass" or "see"))return;
        Check(tinesCall!=null&&tinesRead!=null,"HighWater 17 cues installed");
        if(!boss.active||boss.ModNPC is not TideLord lord)return;
        int phase=(int)boss.ai[1];
        int actual=(int)boss.ai[0]-1;
        if(actual<=0){
            if(traverse&&id is 6 or 8){horizontal=0;rising=false;}
            if(tinesReported!=tinesClosed){
                Write($"TINES cut id={id+1} mode={tinesMode} phase={phase} t={tick} reason=movement change");
                tinesClosed=tinesReported;
            }
            return;
        }
        object time=tinesRead.Invoke(null,new object[]{id,phase,actual});
        int act=TinesMember<int>(time,"Act");
        int now=TinesMember<int>(time,"Age");
        int rest=TinesMember<int>(time,"Rest");
        if(traverse)TinesLink(id,tick,hero,time,tinesCall.GetValue(lord),ref horizontal,ref rising);
        if(act==0&&now>=rest&&tinesMode!="see"){
            // Wait for the next cue on the ordinary platform.
            horizontal=0;rising=false;
            return;
        }
        if(act!=1)return;
        object reply=tinesCall.GetValue(lord);
        if(TinesMember<int>(reply,"Phase")!=phase||TinesMember<int>(reply,"Base")!=TinesMember<int>(time,"Base"))return;
        int side=TinesMember<int>(reply,"Side"); if(side==0)return;
        int deadline=TinesMember<int>(time,"AnswerBy");
        int stage=TinesMember<int>(reply,"Stage"), hold=TinesMember<int>(reply,"Progress");
        int answer=TinesMember<int>(reply,"Answer"),wonAt=TinesMember<int>(reply,"WonAt");
        Vector2 root=TinesMember<Vector2>(reply,"Origin"),d=hero.Center-root;
        int asks=TinesMember<int>(lord,"HighAsks"),wins=TinesMember<int>(lord,"HighWins");
        var spot=(Vector2)reply.GetType().GetMethod("Where",TinesRead).Invoke(reply,new object[]{time});
        if(now==0||asks>tinesReported){
            tinesReported=asks;tinesFirst=tick;tinesPrev=0;tinesSlot=side;
            tinesGesture=0;tinesRound++;tinesSamples=0;
            Write(FormattableString.Invariant($"TINES begin id={id+1} mode={tinesMode} phase={phase} t={tick} origin={root.X:F1},{root.Y:F1} side={side} window={deadline} ask={asks}"));
        }
        bool success=answer!=0;
        if(tinesClosed!=asks&&(success||now>=deadline)){
            tinesClosed=asks;
            Check(!success||wonAt<deadline&&wonAt>=0,"answer inside advertised gesture");
            Write(FormattableString.Invariant($"TINES end id={id+1} mode={tinesMode} phase={phase} t={tick} first={tinesFirst} elapsed={now} deadline={deadline} stage={stage} hold={hold} won={answer} when={wonAt} total={wins}/{asks} delta={d.X:F1},{d.Y:F1} led={tinesGesture} age={tinesSamples}"));
        }
        if(now>=deadline)return;
        if(tinesMode!="see"){
            // Hold the rest of this invitation equally long on both sides,
            // then hand controls back to the normal OpenSea controller.
            rising=false;horizontal=0;
            if((tinesMode=="try"||traverse)&&!success&&now>=7){
                if(id==5)rising=now<17;
                if(id==6)horizontal=stage==0?side:-side;
                if(id==7){
                    float target=tinesSlot*74;
                    float desired=Math.Clamp((target-d.X)*.095f,-3.7f,3.7f);
                    float error=desired-hero.velocity.X;
                    horizontal=MathF.Abs(error)<.38f?0:Math.Sign(error);
                }
                if(id==8){
                    float desired=Math.Clamp((117-d.X*side)*.072f,0,4.1f)*side;
                    if(d.X*side>70)desired=Math.Clamp((spot.X-hero.Center.X)*.13f,-2.4f,3.8f);
                    horizontal=MathF.Abs(hero.velocity.X-desired)<.4f?0:Math.Sign(desired-hero.velocity.X);
                }
                if(id==9)horizontal=side;
            }
        }
        if(horizontal!=0||rising)tinesGesture++;
        tinesSamples++;
        if(now%12==0||stage!=tinesPrev)
            Write(FormattableString.Invariant($"TINES step id={id+1} mode={tinesMode} phase={phase} age={now} d={d.X:F1},{d.Y:F1} at={spot.X-root.X:F1},{spot.Y-root.Y:F1} v={hero.velocity.X:F2},{hero.velocity.Y:F2} input={horizontal},{(rising?1:0)} stage={stage} hold={hold}"));
        tinesPrev=stage;
    }
}
