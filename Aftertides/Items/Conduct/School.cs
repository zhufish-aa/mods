// Ordinary conducting table 14G.  Flash timings, collision and brush samples are
// measured in simulation ticks. In particular draw frequency cannot steer a familiar.
using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal sealed partial class Lead
{
    // Do not read static fields from other partial declarations in an initializer.
    internal static Spectrum SchoolHue(int n)=>n switch{3=>Brass,39=>Cobalt,79=>Pulse,_=>ColorOf(n)};
    internal static Spectrum SchoolFoil(int n)=>CounterHue(n);
}

public sealed partial class WakeFriend
{
    // One moving tip or one live curved fibre per rill. Buffers are filled
    // head-first for both kinds; contacts never use an afterglow as a hit box.
    sealed class Rill {
        internal readonly Vector2[] Spine=new Vector2[16];
        internal int Count,Still,Touched;
        internal bool Fibre;
        internal float Width;
        internal void Clear(){Count=Still=Touched=0;Fibre=false;Width=0;}
        internal Vector2 Head=>Spine[0];
        internal Vector2 Tangent=>Count<2?Vector2.UnitX:(Head-Spine[1]).SafeNormalize(Vector2.UnitX);
    }
    Rill[] school;
    Vector2[] tracks;
    Vector2 schoolPose,elbow,hammer,imprint,startLight;
    int schoolCount,schoolBeat,schoolCut,schoolRest,schoolSpan,schoolPart,schoolTime;
    bool schoolLive,chiming,lightOn,phraseReady;
    float schoolGather,schoolStrike,schoolDim,wing;
    float Phase=>CurrentAge*.078f;
    int Rank=>Seat>>1;
    float Rake=>((Rank%3)-1)*.16f;
    Vector2 Actor=>Projectile.Center;
    Vector2 Accompany=>new(Hand*(Rank%4)*8,(Rank%3-1)*15);
    void RestSchool(){
        schoolCount=schoolTime=0;chiming=lightOn=phraseReady=false;
        if(school!=null)foreach(var b in school)b.Clear();
    }
    static Vector2 Bow(Vector2 a,Vector2 b,Vector2 c,float u)
        =>Vector2.Lerp(Vector2.Lerp(a,b,u),Vector2.Lerp(b,c,u),u);
    // One real previous position per tick. No reconnect through a teleport.
    void Roll(int index,Vector2 tip,float diameter,bool hot,int sustain=0,int keep=10){
        var s=school[index];
        if(s.Count!=0&&Vector2.DistanceSquared(s.Head,tip)>102*102)s.Clear();
        var previous=s.Count>0?s.Head:tip;
        int n=Math.Min(s.Count,keep-1);
        if(n!=0)Array.Copy(s.Spine,0,s.Spine,1,n);
        s.Spine[0]=tip;s.Count=n+1;s.Fibre=false;s.Still=0;s.Width=diameter;s.Touched=Frame;
        if(!hot)return;
        if(sustain==0){Thread(previous,tip,diameter,index);return;}
        // Only the snail's explicitly hot charred wake is allowed to linger.
        for(int i=0;i<Math.Min(s.Count-1,sustain);i++)
            Thread(s.Spine[i+1],s.Spine[i],diameter*(1-i*.092f),index);
    }
    // u=0 is root, u=1 is tip. Each sampled fold is shared by shader and collision.
    void Sweep(int lane,Vector2 from,Vector2 through,Vector2 tip,float d,float fraction,bool hot=true){
        var s=school[lane];
        if(Vector2.DistanceSquared(from,tip)>350*350||
           Vector2.DistanceSquared(from,through)>295*295){s.Clear();return;}
        s.Fibre=true;s.Width=d;s.Still=0;s.Touched=Frame;
        var u=Unit(fraction);
        s.Count=u<.02f?0:Math.Max(3,(int)(u*11)+1);
        for(int j=0;j<s.Count;j++){
            float t=u*(1-j/(float)(s.Count-1));
            s.Spine[j]=Bow(from,through,tip,t);
            if(j>0&&hot)Thread(s.Spine[j-1],s.Spine[j],d*(1-j*.019f),lane,tipFirst:true);
        }
    }
    // Delay is in the present verse. End refers to the last registration tick;
    // the break between verses is a musical breath, not another possible hit.
    void Articulate(int delay,int end,int tail=6){
        schoolCut=delay;
        schoolRest=Math.Min(end,schoolSpan);
        int c=schoolBeat;
        schoolGather=EaseInCubic(Portion(c,1,delay));
        schoolStrike=EaseOutExpo(Portion(c,delay-1,delay+6));
        schoolDim=EaseInOutQuint(Portion(c,schoolRest,Math.Min(schoolSpan,schoolRest+tail)));
        schoolTime=c-delay;chiming=schoolTime>=0&&c<=schoolRest;
        lightOn=rallied&&Vector2.DistanceSquared(Actor,Focus)<312*312;
        if(c<=delay)phraseReady=lightOn;
        if(!lightOn)phraseReady=false;
        lightOn&=phraseReady;
        schoolPose=new(1+.08f*schoolGather*(1-schoolStrike),1-.11f*schoolGather*(1-schoolStrike));
        if(!lightOn)chiming=false;
    }
    void Headstrike(Vector2 where){
        if(schoolTime==0&&lightOn)startLight=where;
    }
    void RunSchool(NPC subject,int tick,int frame){
        schoolLive=true;
        school??=new Rill[]{new(),new(),new()};
        bool entry=subject.whoAmI!=ensembleMark||frame!=ensembleFrame+1||frame==1;
        BeginBar(subject,frame);
        if(entry){
            RestSchool();
            hammer=elbow=imprint=startLight=Actor;
        }
        bool pair=Spec.Repeat>0;
        schoolPart=pair?Verse:0;
        schoolBeat=frame-(schoolPart==0?0:Spec.Repeat);
        schoolSpan=pair&&schoolPart==0?Spec.Repeat:Spec.Duration-(schoolPart==0?0:Spec.Repeat);
        if(schoolBeat==1)foreach(var r in school)r.Clear();
        wing=0;
        switch(Slot){
            case 3: Porter();break;
            case 7: Wisp();break;
            case 11: Swallow();break;
            case 19: Snail();break;
            case 23: Hare(tick);break;
            case 27: Sounder();break;
            case 35: Beetle();break;
            case 43: GlassRay();break;
            case 51: Fox();break;
            case 55: Bellows();break;
            case 59: Peacock();break;
            case 67: Tern();break;
            case 75: Homes();break;
        }
        foreach(var b in school){
            if(b.Touched!=Frame&&++b.Still>6)b.Clear();
        }
    }
}

// Only called by the uncommanded WakeFriend. Preserve the engine's swept
// collision and its sight test; close the line test's wholly-contained case.
public abstract partial class WakeFigure
{
    protected bool FamiliarLip(Rectangle target){
        if(lit==0||target.Right<low.X||target.Left>high.X||target.Bottom<low.Y||target.Top>high.Y)return false;
        Vector2 origin=new(target.X,target.Y),far=origin+target.Size();
        for(int i=0;i<count;i++){
            ref var r=ref ribbons[i];
            if(r.Width<=0)continue;
            if(Lead.Lip(r.A,r.Width,origin,far)||Lead.Lip(r.B,r.Width,origin,far))
                return Collision.CanHitLine(eye,1,1,origin,target.Width,target.Height);
        }
        return false;
    }
}
