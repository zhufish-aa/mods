using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
using static Aftertides.GaleKiteArt;

namespace Aftertides;

// 03. The kite lays a field of flight feathers. A plunge onto one of
// those shafts breaks its footing. Otherwise the first recovery stroke
// wrenches the whole field upward from the ground, one feather at a time.
internal sealed partial class SailHawk : StormFight
{
    const int Squall=1,Deposit=2,Stoop=3,Snatch=4;
    const int Cast=43, Fold=57,Reach=51;
    int diveTime,skips;
    bool broken;
    float twitch,yank;
    Vector2 landing,heading,landLine;
    float power,recovery;
    internal override float Radius=>20;
    static readonly string[] Palette={"Barb","Draft","Pinion","Keelwind","Buckle","Scree"};
    protected override string[] Materials=>Palette;
    internal bool Fell=>broken;
    internal SailHawk(TideLord lord):base(lord) { }
    protected override void Reset()
    {
        skips=diveTime=0;
        broken=false;
        twitch=yank=Tilt=power=recovery=0;
        landing=landLine=C;
        heading=Vector2.UnitX*Face;
    }
    protected override int Opening()=>Phase==0?Squall:Deposit;
    protected override void Entry()
    {
        Look();
        Cruise(P+Local(-204,-139),11.8f);
        if (Time==-43) StormStage.Play("Stormtide/Cry",C,.53f);
    }
    void Cruise(Vector2 goal,float cap)
    {
        float effort=.81f+.19f*Sin(Gait-.54f);
        Glide(goal+X(0,11*Cos(Gait)),cap*effort,.19f,.11f);
    }
    protected override void Start()
    {
        Face=Hand;
        if (Act==Deposit) {
            if (Running) Face=Hand=RunTo;
            ClearPins();
            broken=false;
        }
        if (Act==Stoop) diveTime=26;
        if (Act==Snatch && Running) Hand=Face=RunTo;
        if (Act!=Snatch) skips=0;
    }
    protected override void Conduct()
    {
        switch(Act) {
            case Squall: FanWind();break;
            case Deposit: Shed();break;
            case Stoop: Plunge();break;
            case Snatch: Rake();break;
        }
    }

    // Lift, slight compression and a downbeat. The first throw directs a
    // single point at the player. The returning wing leaves a centre gap.
    void FanWind()
    {
        int interval=Phase==0?44:36;
        int second=Cast+interval;
        if (Time<Cast-20) {
            Look();
            Cruise(P+Local(-216,-155),13);
        } else if(Time<second-21 && Time>Cast+4) {
            Cruise(P+Local(-199,-236),12.6f);
            Look();
        } else Brake(.82f);
        for(int i=0;i<2;++i) {
            int t=Time-(Cast+interval*i);
            if(t==-21) {
                Face=Side;
                Commit(Lead(Running?49:22,281,.32f));
                StormStage.Play("Stormtide/Lift",C,.58f);
                Sync();
            }
            if(t is >=-20 and <0) Prime(Smooth((t+20)/17f));
            if(t!=0) continue;
            var at=Chest(C)+Local(24,4);
            var axis=UnitVector(Mark-at);
            int n=3+i+(Phase>0 && i==0?2:0);
            float speed=7.68f+i*.63f+Mode*.29f;
            float fan=Phase==0?.327f:.288f;
            // Preserve the clear slot between the central pair when
            // viewed at Terraria scale, including player half-height.
            for(int j=0;j<n;j++) {
                float a=(j-(n-1)*.5f)*fan;
                var v=axis.RotatedBy(a)*speed;
                StormRound.Fire(Lord,StormAmmo.Down,at+v*1.42f,v,7.2f,98,.8f);
            }
            Speed=-axis*5.45f;
            twitch=1;
            StormStage.Hit("Stormtide/Pinion","Stormtide/Flick",at,axis,.94f,1.07f,.74f);
        }
        if (Time>second+7) Open(1.18f);
        if (Time>=second+35-Mode*3) Begin(Deposit);
    }

    // Three pins in the first act. One more and a shorter beat in the
    // second. The bird flies over the ground once. Each feather has a
    // different launch point and its own gravity and surface sample.
    int Pins=>Phase==0?3:4;
    int Beat=>Phase==0?19:16;
    float Space=>Phase==0?135:118;
    int Last=>Cast+Beat*(Pins-1);
    void Shed()
    {
        if (Time<Cast) {
            float reach=(Pins-1)*Space*.5f+77;
            if (Time<18) Cruise(P-X(Hand*(Running?96:reach),189),Running?21.4f:18.2f);
            if (Time==18) {
                // A steady run should meet the *middle* feather on its
                // descent. The apparent gap between planted shafts is
                // quite safe once the downstroke is over.
                float launch=Cast-18+(Last-Cast)*.5f;
                Commit(Lead(Running?launch+22:27,511,.13f));
                StormStage.Play("Stormtide/Lift",C,.62f);
            }
            if (Time>=18) {
                var seat=Mark-X(Hand*reach,177);
                Cruise(seat,Running?23.5f:19.2f);
            }
        } else if(Time<=Last+12) {
            float dx=Space*((Time-Cast+6)/(float)Beat-(Pins-1)*.5f)*Hand;
            Glide(Mark+X(dx,-163+14*Cos(Gait)),14.2f,.24f,.26f);
            int tick=Time-Cast;
            if (tick%Beat==0 && Time<=Last) {
                int i=tick/Beat;
                var start=Chest(C)+X(-Face*3,19);
                var point=Mark+X((i-(Pins-1)*.5f)*Space*Hand,22);
                point=StormMath.Foot(point,48,243);
                GroundQuill.Drop(Lord,start,point,i);
                StormStage.Fx("Stormtide/Keelwind",start,(point-start).ToRotation(),.54f);
                StormStage.Play("Stormtide/Flick",start,.47f);
                yank=.88f;
            }
        } else {
            Brake(.87f);
            Open(1.1f);
        }
        if (Time>=Last+27-Mode*2) Begin(Stoop);
    }

    void ClearPins()
    {
        if(!Host)return;
        foreach(var q in Main.ActiveProjectiles)
            if(q.ModProjectile is GroundQuill pin && pin.Belongs(Lord)) pin.Clear();
    }
    void JudgeLanding()
    {
        if(!Host)return;
        foreach(var q in Main.ActiveProjectiles) {
            if(q.ModProjectile is not GroundQuill pin || !pin.Belongs(Lord) || !pin.Buried)continue;
            // The beak can catch the exposed half of the shaft. This also
            // works in a suspended field above a deep open shaft.
            var delta=pin.Point-landing;
            if(Abs(delta.X)<=51 && Abs(delta.Y)<=48) {
                broken=true;
                break;
            }
        }
        if (broken) ClearPins();
        else foreach(var q in Main.ActiveProjectiles) {
            if(q.ModProjectile is not GroundQuill pin || !pin.Belongs(Lord)) continue;
            float away=Math.Clamp((P.X-pin.Point.X)*.014f,-3.6f,3.6f);
            pin.Pull(30+(int)q.ai[1]*6,X(away,-8.41f-Phase*.48f));
        }
        Sync();
    }
    void Plunge()
    {
        int t=Time-Fold;
        if (t< -28) {
            Look();
            var perch=Running ? X(RunTo*128,-215):Local(-153,-231);
            Cruise(P+perch,Running?21.7f:17.4f);
        } else if (t<0) {
            if (t==-28) {
                Face=Side;
                // Measure the travel before the feet turn. A sprint can
                // bait the dive forward, then reverse or jump. A player
                // holding a pin can make the bird break it on the spot.
                diveTime=(int)Math.Clamp(Distance/15.3f,19,32);
                float lead=Running?diveTime+22:9;
                var place=StormMath.Foot(Lead(lead,Running?342:61,.10f)+X(0,20),55,155);
                Commit(place);
                Face=Mark.X>=C.X ? 1:-1;
                landing=Mark;
                Seat=C;
                landLine=landing-Local(13,32);
                heading=UnitVector(landLine-Seat);
                diveTime=Math.Max(diveTime,(int)Math.Clamp(Ceiling(Vector2.Distance(Seat,landLine)/14.4f),19,42));
                StormStage.Play("Stormtide/Cry",C,.73f);
                Sync();
            }
            var rise=Seat-heading*(24*Gate(Fold-28,Fold-15,Fold-4,Fold));
            Speed=Mix(C,rise,.39f)-C;
            Prime(Ease(Fold-28,Fold-8));
        } else if (t<diveTime) {
            if(t==0) {
                StormStage.Hit("Stormtide/Pinion","Stormtide/Slice",C,-heading,.99f,.83f,.77f);
            }
            float f=(t+1)/(float)diveTime;
            float dive=.32f*f+.68f*f*f;
            Speed=Mix(Seat,landLine,dive)-C;
            Arm(t>=2);
            if (t==4) StormLimb.Reach(Lord,0,diveTime-4,.89f);
        } else {
            int landed=t-diveTime;
            if(landed==0) {
                JudgeLanding();
                twitch=1;
                if(!broken) StormLimb.Reach(Lord,1,4,.92f);
                StormStage.Hit(broken?"Stormtide/Buckle":"Stormtide/Scree",
                    broken?"Stormtide/Snap":"Stormtide/Rake",landing,Vector2.UnitX,
                    broken?1.16f:.97f,broken?3.3f:2.2f);
            }
            int stop=broken?61:18;
            if(landed<stop) {
                float drag=Min(9,landed);
                Speed=Mix(C,landLine+Local(drag*.82f,broken?7:2),.42f)-C;
                if(landed>=1)Open(broken?1.53f:1.09f);
            } else {
                if (landed==stop) {
                    Speed=Local(3,-9);
                    StormStage.Play("Stormtide/Lift",C,.72f);
                }
                Speed*=.935f;
                if (landed>=stop+23-Mode*2) Begin(Snatch);
            }
        }
    }

    void Rake()
    {
        int t=Time-Reach;
        if(t< -21) {
            var offset=Running?237:189;
            float height=skips==0?48:117;
            Cruise(P-X(Hand*offset,height),19.5f);
        } else if (t<0) {
            if(t==-21) {
                Face=Side;
                Seat=C;
                float length=Math.Clamp(Abs(D.X)+155+Math.Clamp(V.X*Face*48,0,292),308,669);
                float y=P.Y-(skips==0?35:69);
                Commit(C+X(length*Face,Math.Clamp(y-C.Y,-82,110)));
                heading=UnitVector(Mark-Seat);
                StormStage.Play("Stormtide/Lift",C,.79f);
                Sync();
            }
            Brake(.39f);
            Prime(Ease(Reach-22,Reach-5));
        } else if(t<33) {
            if(t==0) {
                StormStage.Play("Stormtide/Slice",C,.78f);
                StormLimb.Reach(Lord,2,32,.87f);
                StormStage.Fx("Stormtide/Pinion",Chest(C),(-heading).ToRotation(),.88f,EffectRenderLayer.BehindNPCs);
            }
            float q=(t+1)/33f;
            float u=.54f*q+.46f*Smooth(q);
            Speed=Mix(Seat,Mark,u)+X(0,4*q*(1-q)*(skips==0?12:-15))-C;
            Arm(t>=2 && t<=30);
            if (Phase>0 && skips==1 && (t==11 || t==22)) {
                var from=Chest(C)+Speed;
                var dir=UnitVector(X(-Face*.35f,1));
                StormRound.Fire(Lord,StormAmmo.Down,from,dir*6.3f,7,69,.77f);
                StormStage.Play("Stormtide/Flick",from,.46f);
            }
        } else {
            if (t==33) {
                StormStage.Play("Stormtide/Lift",C,.52f);
                Speed=Speed*.49f-X(0,6);
            }
            Brake(.88f);
            if(t>=37) Open(1.16f);
            if(t>=54-Mode*2) {
                if (skips==0 && Phase>0) { skips++; Begin(Snatch); }
                else Begin(Squall);
            }
        }
    }
    protected override void Write(BinaryWriter w)
    {
        w.Write((byte)diveTime);w.Write((byte)skips);w.Write(broken);
        w.Write(twitch);w.Write(yank);
        w.Write(landing.X);w.Write(landing.Y);w.Write(heading.X);w.Write(heading.Y);
        w.Write(landLine.X);w.Write(landLine.Y);
        w.Write(power); w.Write(recovery); w.Write(fold); w.Write(wrist);
        w.Write(spread); w.Write(grab); w.Write(neck); w.Write(tail);
        w.Write(stun); w.Write(tiltHead); w.Write(belly);
    }
    protected override void Read(BinaryReader r)
    {
        diveTime=r.ReadByte();skips=r.ReadByte();broken=r.ReadBoolean();
        twitch=r.ReadSingle();yank=r.ReadSingle();
        landing=new(r.ReadSingle(),r.ReadSingle());heading=new(r.ReadSingle(),r.ReadSingle());
        landLine=new(r.ReadSingle(),r.ReadSingle());
        power=r.ReadSingle(); recovery=r.ReadSingle(); fold=r.ReadSingle(); wrist=r.ReadSingle();
        spread=r.ReadSingle(); grab=r.ReadSingle(); neck=r.ReadSingle(); tail=r.ReadSingle();
        stun=r.ReadSingle(); tiltHead=r.ReadSingle(); belly=r.ReadSingle();
    }
}
