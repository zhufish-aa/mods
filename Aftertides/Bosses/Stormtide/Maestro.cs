using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
namespace Aftertides;

// 14. The floating stop is genuine cover. The player's motion aims the
// conductor's own air cannon into it. A broken wind chest can't sustain
// either the jet or the answering ranks behind the first impact.
internal sealed partial class Maestro : StormFight
{
    const int Stop=1,Answer=2,Press=3,Full=4;
    internal static readonly Color Ivory=new(125,251,238), Carmine=new(255,99,92),
        Honey=new(255,207,117), Bronze=new(178,113,70);
    static readonly string[] Brass={"Reed","Ruby","Vent","Tongue","Piston","Headwind","SplinterStop",
        "Backfire","WickAir","Sforzando","CopperSeal","PipeDust","PressureDrop","BowStroke","Carillon"};
    protected override string[] Materials=>Brass;
    internal Maestro(TideLord boss):base(boss){}

    int hand,round,travel,success;
    bool broken;
    float length;
    Vector2 chest,toss,gun,stream,gate,passFrom,passTo,lip,lower,oldLip,oldLower;
    float weight,sway,pressure,skirt,clasp;
    int spark=-1;
    EffectInstance mist,upperJet,lowerJet;
    bool OnStage=>Age>0 && !Returning;
    internal bool Muted=>Act==Stop && broken;
    internal int Exits=>success;
    internal Vector2 Bell=>chest;
    internal Vector2 Socket=>gun;
    internal Vector2 Seam=>gun+Aim*length;
    internal Vector2 Direction=>Aim;
    internal int ReadAt=>81-Phase*5-Mode*2;
    internal int ShotAt=>ReadAt+25-Phase*2;
    int Elevate=>19;
    int Falling=>ShotAt+23-Phase;
    float TubeRadius=>23+Phase*2;
    bool Dressed=>Act==Stop && OnStage && Time>=Elevate &&
        (broken?Time<ShotAt+14:Time<LastAnswer+20);
    int EchoCount=>2+Phase;
    int EchoStep=>29-2*Phase-Mode;
    int LastAnswer=>Falling+(EchoCount-1)*EchoStep;

    protected override int Opening()=>Stop;
    protected override int Reprise()
    {
        // The final intake belongs to the organ. If its first ranks
        // have just sounded, follow with jaws instead of doubling them.
        if(Phase==2 && Act!=Full)return Full;
        if(Act==Full)return Time<84?Full:Press;
        if(Act==Answer && Time<48)return Answer;
        if(Act==Press && Chain==0 && Time<48)return Press;
        return AfterChase();
    }
    protected override int AfterChase()=>Act switch {
        Stop=>Answer,Answer=>Press,Press=>Full,_=>Stop
    };
    protected override void Reset()
    {
        Release();
        hand=Face;
        success=round=travel=0;
        length=0;broken=false;
        weight=sway=pressure=skirt=clasp=0;
        chest=toss=gun=gate=passFrom=passTo=C;
        oldLip=oldLower=lip=lower=C;
        stream=Vector2.Zero;
        spark=-1;
    }
    protected override void Release()
    {
        mist?.Stop();mist=null;
        upperJet?.Stop();upperJet=null;
        lowerJet?.Stop();lowerJet=null;
    }
    protected override void Entry()
    {
        GlideAt(X(FarSide*514,-143),44,.19f);
        Look(55);
        if(Time==-39 && Phase==0)StormStage.Play("Stormtide/Hull",C,.79f);
    }
    protected override void Start()
    {
        Release();
        hand=Face=Hand;
        if(Act!=Press)Chain=0;
        travel=0;
        if(Act==Stop) {
            ++round;
            broken=false;length=0;
        }
    }
    protected override void Conduct()
    {
        switch(Act) {
            case Stop:Overload();break;
            case Answer:Staccato();break;
            case Press:Scissor();break;
            case Full:OrganLoft();break;
        }
    }
    void Station(float distance,float elevation,float speed=46)
    {
        // Preserve a firing side during a short pass. Only take the lead
        // on a long crossing. No active hand tracks the player.
        int side=Abs(D.X)>76?-Side:-hand;
        GlideAt(X(side*distance,elevation),speed,.285f);
        Look(51);
    }

    Vector2 Barrel=>X(hand*154,-54);
    Vector2 Port=>C+Barrel;
    // The instrument, its cover and the barrel travel together in a
    // steady horizontal current. Lock before the wind-up. A later turn or
    // dash by the target cannot bend the shot or drag the cover along.
    Vector2 GlideRail(Vector2 sample)=>X(sample.X,0);
    Vector2 TargetPoint=>Estimate(11+12*WakeVelocity,587,.21f);
    Vector2 Sight=>TargetPoint-GlideRail(Course)*(ShotAt-ReadAt);
    static bool Stops(Vector2 source,Vector2 bearing,Vector2 plug,out float dist)
    {
        var along=plug-source;
        float d=Vector2.Dot(along,bearing);
        float gap=Abs(along.X*bearing.Y-along.Y*bearing.X);
        dist=d-8;
        return d>53 && d<1210 && gap<43;
    }
    bool Covered=>Time>=ReadAt?broken:Stops(Port+Aim*47,Aim,chest,out _);
    void Overload()
    {
        int now=Time;
        if(now<Elevate) {
            GlideAt(X(FarSide*516,-111),49,.26f);
            Look(63);
            hand=Face;
            if(now==4)StormStage.Play("Stormtide/Rigging",C,.62f);
            return;
        }
        if(now==Elevate) {
            toss=C+X(0,-71);
            hand=Face=Side;
            stream=Course;
            // The player can see where the valve will come to rest
            // before the barrel locks. Vertical jukes never move it.
            gate=Estimate(23,531,.57f)+X(-hand*151,-153);
            StormStage.Hit("Stormtide/PipeDust","Stormtide/Eject",toss,UnitVector(gate-toss),.93f,1.06f);
            Sync();
        }
        if(now<ReadAt) {
            float u=Ease(Elevate,Elevate+23);
            chest=Mix(toss,gate,u)-X(0,87*Sin(PI*u))+GlideRail(stream)*Max(0,now-Elevate-23);
            if(now<ReadAt-15) {
                Station(504,-118);
                hand=Face;
                if(now==ReadAt-16)StormStage.Play("Stormtide/BellowsOpen",Port,.75f);
            } else {
                DriftWith(GlideRail(Course),.53f);
                if(Abs(D.X)>240)hand=Face=Side;
            }
            Aim=UnitVector(Sight-Port);
            if(now>=ReadAt-26)Prime(.58f*Ease(ReadAt-26,ReadAt-2));
            return;
        }
        if(now==ReadAt) {
            Commit(Sight);
            Aim=UnitVector(Mark-Port);
            stream=Course;
            gun=Port+Aim*47;
            broken=Stops(gun,Aim,chest,out float stop);
            length=broken?stop:1160+93*Phase;
            StormStage.Play(broken?"Stormtide/BoltLock":"Stormtide/DeepLock",broken?chest:gun,.72f);
            Sync();
        }
        if(now<ShotAt) {
            Speed=GlideRail(stream);
            chest+=Speed;
            gun=Nozzle(C+Speed);
            Prime(.58f+.42f*Ease(ReadAt,ShotAt-3));
            return;
        }
        int t=now-ShotAt;
        if(t==0) {
            if(Host)PneumaticBlast.Fire(Lord,gun,Aim,length,TubeRadius,broken);
            Speed=-Aim*(broken?11.3f:6.2f)+GlideRail(stream)*.65f;
            StormStage.Hit("Stormtide/Vent","Stormtide/FireValve",gun,Aim,broken?.82f:1.12f,3.6f,broken?.68f:.84f);
            if(broken)success++;
            Sync();
        }
        if(broken) {
            if(t<24 && Distance<543)Brake(.835f);
            else Station(316,-86,48);
            if(t>=2 && t<60)Open(1.72f);
            if(t>=69)Begin(Answer);
            return;
        }
        if(t<7 && Distance<561)Brake(.73f);
        else Station(409,-131,52);
        // Succession comes from two distinct sources. The fixed vent
        // first answers into the old lane, then the upper wrist responds
        // into the next. The gap is never refilled on the same beat.
        int k=Time-Falling;
        int row=(k+EchoStep-1)/EchoStep;
        int beat=Falling+row*EchoStep;
        if(row<EchoCount) {
            bool origin=row%2==0;
            if(Time==beat-14 && row>0) {
                stream=Course;
                Commit(Estimate(16,433,.65f));
                hand=Face;
                StormStage.Play("Stormtide/PressKey",C,.57f);
            }
            if(Time<beat)Prime(Ease(beat-14,beat-1));
            if(Time==beat) {
                var src=origin?chest:Upper(hand,C+Speed);
                var thru=UnitVector(Mark+stream*3-src);
                int n=6+Phase+Mode;
                // The echo clears a generous slot across the old sight
                // line at each reply. The fixed valve and the moving
                // wrist take opposite edges of that opening.
                int hole=origin?(row==0?-2:1)*hand:0;
                for(int i=-n;i<=n;i++) {
                    if(Abs(i-hole)<=1)continue;
                    var axis=thru.RotatedBy(i*(1.33f/n));
                    var v=LaunchVelocity(axis*(13.8f+.72f*Phase+Mode+(Abs(i)%2)*.68f),stream*.8f,32);
                    StormRound.Fire(Lord,origin?StormAmmo.Ruby:StormAmmo.Reed,src,v,7.9f,112,1.03f);
                }
                StormStage.Hit(origin?"Stormtide/Sforzando":"Stormtide/Tongue",
                    origin?"Stormtide/SpitValve":"Stormtide/SpitHorn",src,thru,1,1.95f);
            }
        }
        if(Time==LastAnswer+15)StormStage.Hit("Stormtide/PipeDust","Stormtide/Spent",chest,Vector2.UnitY,.79f,.46f,.53f);
        if(Time>=LastAnswer+35-3*Phase)Begin(Answer);
    }
    internal override void Protect(Vector2 camera)
    {
        base.Protect(camera);
        if(Dressed)CuePocket.Eye(chest-camera,38,.86f);
        if(!Cutting)return;
        CuePocket.Guard(oldLip-camera,lip-camera,34,.98f);
        CuePocket.Guard(oldLower-camera,lower-camera,34,.98f);
    }
    protected override void Write(BinaryWriter w)
    {
        w.Write((sbyte)hand);w.Write(round);w.Write((byte)travel);
        w.Write(success);w.Write(broken);w.Write(length);
        void Put(Vector2 p){w.Write(p.X);w.Write(p.Y);}
        Put(chest);Put(toss);Put(gun);Put(stream);Put(gate);Put(passFrom);Put(passTo);
        Put(lip);Put(lower);Put(oldLip);Put(oldLower);
        w.Write(weight);w.Write(sway);w.Write(pressure);w.Write(skirt);w.Write(clasp);
    }
    protected override void Read(BinaryReader r)
    {
        hand=r.ReadSByte();round=r.ReadInt32();travel=r.ReadByte();
        success=r.ReadInt32();broken=r.ReadBoolean();length=r.ReadSingle();
        Vector2 Get()=>new(r.ReadSingle(),r.ReadSingle());
        chest=Get();toss=Get();gun=Get();stream=Get();gate=Get();passFrom=Get();passTo=Get();
        lip=Get();lower=Get();oldLip=Get();oldLower=Get();
        weight=r.ReadSingle();sway=r.ReadSingle();pressure=r.ReadSingle();skirt=r.ReadSingle();clasp=r.ReadSingle();
    }
}
