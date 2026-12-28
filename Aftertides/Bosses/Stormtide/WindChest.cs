using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
using A=Aftertides.FugueArt;
namespace Aftertides;

internal sealed partial class Maestro
{
    int Bars=>Form==2?3:4+Phase;
    int BeatLength=>44-3*Phase-Mode*2;
    int Lift=>27-3*Phase;
    int AirTime=>32-2*Phase-Mode;
    int Register=>Math.Clamp((Time-Lift)/BeatLength,0,Bars-1);
    int PulseTime=>Lift+Register*BeatLength;
    int Desk(int row)=>row%2==0?Hand:-Hand;
    void OrganLoft()
    {
        int row=Register;
        int side=Desk(row);
        int beat=PulseTime;
        Station(379,-189,51);
        if(Time==6)StormStage.Play("Stormtide/OpenCase",C,.77f);
        if(Time==beat) {
            // Set the organ loft ahead of the runner. Every flue is
            // bolted into the same, now fixed, frame of reference.
            stream=Course;
            var at=Estimate(AirTime+9,746,.68f);
            Commit(at);
            gate=at;
            hand=Face;
            bool finale=row==Bars-1;
            bool tilt=finale || Phase>0 && row%3==2;
            var axis=UnitVector(X(-side,tilt?(row%2==0?.43f:-.37f):0));
            int n=Phase==0?3:4;
            if(finale)n++;
            int hole=(row%3) switch {0=>0,1=>-1,_=>1};
            if(round%2==0)hole=-hole;
            float pitch=142-Phase*8;
            // The rank leaves two contiguous clear heights at the
            // opening, then narrows by one in the last passage.
            float setback=561+Phase*45;
            for(int i=-n;i<=n;i++) {
                if(i==hole || row==0 && i==hole-1)continue;
                int order=row%2==0?i+n:n-i;
                float speed=14.8f+.84f*Mode+.76f*Phase;
                var v=LaunchVelocity(axis*speed,X(stream.X*.62f,stream.Y*.41f));
                // Crossing time stays finite even against a long hover.
                if(v.X*side>-8)v.X=-side*8;
                var pos=at-axis*setback+X(0,pitch*i);
                // Align to the original launch, not the current player.
                int delay=AirTime+(order%(finale?3:4))*2;
                // At the final phase a third note follows the outer
                // voices. Keep the two pipes framing the gap quiet on
                // that accent until the final, angled bank.
                bool chord=finale || Phase==2 && row>0 && Abs(i-hole)>1;
                WindChest.Dock(Lord,pos,v,delay,chord?3:2,i,side);
            }
            StormStage.Play("Stormtide/StackOpen",C,.71f);
            Sync();
        }
        Prime(Gate(beat,beat+AirTime-3,beat+AirTime,beat+AirTime+6));
        if(Time>=Lift+(Bars-1)*BeatLength+AirTime+71-Phase*6)Begin(Phase==0?Stop:Reprise());
    }
    // Called after Advance has solved this tick's wrist and mantle.
    // Read the same tip and direction as Paint, including the last bit
    // of vertical recoil. No projectile originates inside the mantle.
    void PlayBeat()
    {
        Gesture(hand,C+Speed,out var wrist,out var d);
        var source=wrist+d*69;
        int n=5+Phase+Mode;
        int open=Register%2==1?2:-2;
        for(int j=-n;j<=n;j++) {
            if(Abs(j-open)<=1)continue;
            var axis=d.RotatedBy(j*hand*1.41f/n);
            StormRound.Fire(Lord,StormAmmo.Ruby,source,LaunchVelocity(axis*(12.4f+Mode),stream*.77f),8.25f,102,1.06f);
        }
        StormStage.Hit("Stormtide/Carillon","Stormtide/StackAttack",source,d,1.17f,2.37f);
    }
}

// A temporary brass instrument, never a tile or a hostile hitbox.
// Only the shells which have actually left its mouth can hurt a player.
public sealed class WindChest : StormHazard
{
    Vector2 launch;
    int count,lane,side;
    protected override bool Live=>false;
    internal static void Dock(TideLord boss,Vector2 port,Vector2 direction,int prep,int n,int line,int face)
    {
        var q=Spawn<WindChest>(boss,port,Vector2.Zero,0,1,prep,15+7*n,19);
        if(q==null)return;
        q.launch=direction;q.count=n;q.lane=line;q.side=face;
    }
    internal override bool Hits(Vector2 at,Vector2 half)=>false;
    internal override void Protect(Vector2 camera)
        => CuePocket.Eye(Here-camera,23,Frame<4?.66f:.29f);
    protected override void Pack(BinaryWriter w)
    {
        w.Write(launch.X);w.Write(launch.Y);w.Write((byte)count);w.Write((sbyte)lane);w.Write((sbyte)side);
    }
    protected override void Unpack(BinaryReader r)
    {
        launch=new(r.ReadSingle(),r.ReadSingle());
        count=r.ReadByte();lane=r.ReadSByte();side=r.ReadSByte();
    }
    float Rise=>MathHelper.SmoothStep(0,1,Math.Clamp((Frame+Warning)/12f,0,1));
    float Tuck=>MathHelper.SmoothStep(0,1,Math.Clamp(1-(Span-Frame)/13f,0,1));
    Vector2 Heading=>launch.SafeNormalize(Vector2.UnitX);
    float BackPressure=>Math.Clamp((Frame+Warning-8f)/(Warning-9),0,1);
    protected override void Step()
    {
        var ahead=Heading;
        int frame=Frame;
        float kick=frame>=0 && frame<count*7?Sin((frame%7)*PI/7)*8:0;
        Here=Origin-ahead*((1-Rise+Tuck)*74+kick);
        if(frame<0 || frame%7!=0 || frame/7>=count)return;
        int index=frame/7;
        float offset=index==0?0:side*(lane%2==0?-1:1)*(index==1?.051f:-.079f);
        if(Host)StormRound.Fire(Captain,StormAmmo.Reed,Here,launch.RotatedBy(offset)*(1-index*.039f),7.91f,130,1.03f);
        StormStage.Fx("Stormtide/Tongue",Here,ahead.ToRotation(),.86f);
        if(lane==side*2 && index==0)
            StormStage.Play("Stormtide/Forte",Here,.55f);
    }
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        var lead=Heading;
        float q=Rise*(1-Tuck);
        if(q<.006f)return;
        var p=new StormPen(batch,camera,13,-1,q,Color.White);
        p.Part(A.Organ,Here,lead.ToRotation()+PI/2,.78f,stretch:new Vector2(1,.44f+.56f*q));
        if(Frame<0)
            StormCue.DrawIn(batch,Here-camera,lead,24,Maestro.Ivory,BackPressure);
    }
}

public sealed class PneumaticBlast : StormHazard
{
    float distance;
    Vector2 end,back;
    EffectInstance air,crest;
    bool Blocked=>Kind!=0;
    protected override bool Live=>base.Live && Frame<Span-3;
    float Breadth=>Radius*Math.Clamp((Span-Frame-2)*.26f,.1f,1);
    internal static void Fire(TideLord boss,Vector2 port,Vector2 dir,float length,float width,bool shorted)
    {
        var shot=Spawn<PneumaticBlast>(boss,port,dir,shorted?1:0,1.27f,0,shorted?7:18,width);
        if(shot==null)return;
        shot.distance=length;
        shot.end=shot.back=port;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write(distance);w.Write(back.X);w.Write(back.Y);w.Write(end.X);w.Write(end.Y);
    }
    protected override void Unpack(BinaryReader r)
    {
        distance=r.ReadSingle();back=new(r.ReadSingle(),r.ReadSingle());end=new(r.ReadSingle(),r.ReadSingle());
    }
    protected override void Step()
    {
        float head=Math.Min(1,(Frame+1)/(Blocked?2f:6f));
        head*=1.29f-.29f*head;
        float tail=Math.Clamp((Frame-(Span-7f))/7,0,.99f);
        back=Origin+V*(distance*tail*tail);
        end=Origin+V*(distance*head);
        Here=(back+end)*.5f;
        if(!EffectManager.CanRun)return;
        air??=StormStage.Emit("Stormtide/Piston",back,EffectRenderLayer.BehindProjectiles,9,Projectile.identity);
        air?.SetPosition(back).SetRotation(V.ToRotation())
            .SetScale(new Vector3((end-back).Length()/520f,Breadth/24,1));
        // End the jet with the rounded face of the actual swept capsule.
        // Stretching it with the barrel would flatten the short parry
        // and exaggerate the leading edge of a full 1300 px discharge.
        crest??=StormStage.Emit("Stormtide/Headwind",end,EffectRenderLayer.BehindProjectiles,9,Projectile.identity);
        crest?.SetPosition(end).SetRotation(V.ToRotation()).SetScale(Breadth/24);
    }
    protected override void Finish()
    {
        air?.Stop();
        crest?.Stop();
    }
    internal override bool Hits(Vector2 point,Vector2 half)=>StormMath.Test(point,half,back,end,Breadth);
    internal override void Protect(Vector2 camera)=>CuePocket.Guard(back-camera,end-camera,Breadth+10,.98f);
    protected override void Render(SpriteBatch batch,Vector2 camera)
    {
        if(air?.IsAlive()==true)return;
        StormCue.BeamBody(batch,back-camera,end-camera,2*Breadth,Maestro.Ivory,
            Frame>=Span-3?(Span-Frame)*.24f:1);
    }
}
