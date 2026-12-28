using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides.Effects;
using static System.MathF;

namespace Aftertides;

// 13. The same barb is a joint, a projectile and the vulnerable part.
// It only hurts during travel. The frozen interval is a real opportunity
// to cross the point and shear it off before the current reverses.
internal sealed partial class SecondHand : StormFight
{
    const int Wake=5, Rewind=6;
    const int Barb=1, Passage=2, Shoal=3, Hunt=4;
    static readonly string[] Opal={"Ghostwing",
        "Scaleglass","Flint","Fry","Gorge","Recede","Skipjack","Spindrift",
        "TemperPoint","Hibernate","Outrush","PointBreak","Wingbeat","Spur"
    };
    protected override string[] Materials=>Opal;
    internal static readonly Color Aqua=new(57,233,217), Gold=new(255,176,61),
        White=new(232,255,245), Dusk=new(61,119,179);
    internal SecondHand(TideLord boss):base(boss){}

    int flight,cut,turns,sweep;
    Vector2 stream,previous,point,anchor,far,from,other;
    float heave,bank,arch,trim,twitch;
    EffectInstance tail,wind;
    int playing,accent;
    int VolleyAt=>67-4*Phase-2*Mode;
    int Silence=>38-3*Phase-Mode;
    int RestAt=>VolleyAt+flight;
    int RecallAt=>RestAt+Silence;
    int Retrieved=>RecallAt+flight;
    bool Alive=>Age>0 && !Returning;
    bool Cast=>Act==Barb && Alive && flight>0 && cut==0 && Time<Retrieved;
    internal int CastAt=>VolleyAt;
    internal bool Stopped=>Cast && Time>=RestAt && Time<RecallAt;
    internal Vector2 Dart=>point;
    internal bool Snapped=>Act==Barb && cut!=0;
    internal bool LiveBarb=>Cast && Time>VolleyAt && (Time<RestAt || Time>=RecallAt);
    protected override int Opening()=>Barb;
    protected override int Reprise()=>Phase==1?Wake:Rewind;
    protected override int AfterChase()=>Form!=0 ? Barb : Act switch {
        Barb=>Shoal, Shoal=>Passage, Passage=>Hunt, _=>Barb
    };
    protected override void Reset()
    {
        cut=flight=turns=sweep=playing=0;
        point=previous=anchor=from=far=other=C;
        stream=Vector2.Zero;
        yaw=finYaw=heave=bank=arch=trim=twitch=0;
        accent=-1;
    }
    protected override void Release()
    {
        wind?.Stop();wind=null;
        tail?.Stop();tail=null;playing=0;
    }
    protected override void Entry()
    {
        GlideAt(X(FarSide*495,-104),47,.23f);
        Face=-Side;
        if(Time==-34)StormStage.Play("Stormtide/Pelagic",C,.69f);
    }
    protected override void Start()
    {
        Release();
        if(Act!=Passage)Chain=0;
        cut=flight=sweep=0;
        Face=Act==Barb?-Hand:Hand;
        if(Act==Barb)++turns;
    }
    protected override void Conduct()
    {
        switch(Act) {
            case Wake: case Rewind: Slipstream();break;
            case ShoalStop: case SplitSecond: Pendulum();break;
            case Barb:Harpoon();break;
            case Passage:Reverse();break;
            case Shoal:Fold();break;
            case Hunt:RunDown();break;
        }
    }
    void Flank(float reach,float height,float cap=42,float response=.24f)
    {
        // Lunge across the course. For a firing pass keep the occupied
        // side. Repeatedly crossing a reversing player would fire a wall
        // at point blank range, without a useful warning.
        bool lateral=Act==Shoal || Act==Hunt;
        int side=lateral?(Abs(D.X)<59?-Face:-Side):FarSide;
        GlideAt(X(side*(reach+(lateral?19:73)*WakeVelocity),height),cap,response);
        Look(49);
    }
    void Coast(float transfer=.81f)
    {
        // A player who reversed on the tell earns a clean miss. Stop
        // drifting offscreen, never turn the committed shot after them.
        if(Distance>611 && Vector2.Dot(D,stream-Course)<0)
            DriftWith(Course+LimitLength(D*.037f,20),.52f);
        else DriftWith(stream*transfer,.63f);
    }
    void Strafe(float heave,float follow)
    {
        // The animal can bank as a broadside passes it. The launch
        // course and the point locked at the fin lift do not change.
        var v=stream*follow+X(0,heave);
        float err=Math.Clamp((Distance-485)*.012f,0,1);
        if(err>0) {
            var intercept=Course+LimitLength(D*.05f,25);
            v=Mix(v,intercept,err);
        }
        DriftWith(v,.53f);
    }
    void Harpoon()
    {
        int now=Time;
        int lockAt=VolleyAt-24;
        if(cut>0) {
            int t=Time-cut;
            if(t<29 || Distance<480)Brake(.84f);
            else GlideAt(X(FarSide*263,-95),43,.23f);
            if(t<55)Open(1.66f);
            if(t>=64)Begin(Form switch {1=>ShoalStop,2=>SplitSecond,_=>Shoal});
            return;
        }
        if(now<lockAt) {
            float height=Form switch {1=>-212,2=>-72-112*Ease(0,lockAt),_=>-126};
            GlideAt(X(FarSide*(Form==2?397:494),height),47,.22f);
            if(Abs(D.X)>97)Face=-Side;
            if(now==lockAt-15)StormStage.Play("Stormtide/RatchetFin",C,.68f);
            return;
        }
        if(now==lockAt) {
            stream=Course;
            Face=-Side;
            // The tail extends while the body banks away. Give a runner
            // room to go *through* the stopped barb on the far side.
            var foot=Estimate(42,881,.73f);
            float floor=StormMath.FloorAt(foot.X,Target.Bottom.Y-4,24,384);
            if(float.IsFinite(floor))foot.Y=Min(foot.Y,floor-24);
            var goal=foot+X(-Face*(90+Phase*6),0);
            Commit(goal);
            Aim=UnitVector(goal-(C+stream*17));
        }
        if(now<=VolleyAt) {
            Coast(.68f);
            Prime(Ease(lockAt,VolleyAt-3));
            if(now<VolleyAt)return;
            anchor=point=previous=Spike;
            far=Mark;
            var delta=far-anchor;
            Aim=UnitVector(delta);
            flight=Math.Clamp((int)Ceiling(delta.Length()/(20.8f+Phase*1.75f+Mode*1.01f)),15,29);
            Speed=stream*.61f-Aim*7.2f;
            StormStage.Hit("Stormtide/Spur","Stormtide/BarbShot",anchor,Aim,1,2.3f);
            Sync();
            return;
        }
        if(flight==0)return;
        if(now<=RestAt+6) {
            if(Distance>568 || Sailing)GlideAt(X(FarSide*430,-158),48,.22f);
            else Brake(.89f);
        } else {
            if(now<RecallAt-12 || now>=Retrieved) {
                Flank(384,-171,46);
            } else Coast();
        }
        previous=point;
        if(now<RestAt) {
            float f=Ratio(VolleyAt,RestAt,now);
            point=Mix(anchor,far,f*(1.18f-.18f*f));
            if(now==VolleyAt+1) StormLimb.Reach(Lord,1,flight-1,1.17f);
        } else if(now<RecallAt) {
            point=far;
            if(now==RestAt) {
                StormStage.Hit("Stormtide/Hibernate","Stormtide/Standstill",point,-Aim,.89f,.73f);
                Sync();
            }
            if(now==RecallAt-16) {
                stream=Course;
                Commit(Estimate(16,408,.87f));
                StormStage.Play("Stormtide/IntakeGills",C,.67f);
            }
            if(now>=RecallAt-16)Prime(Ease(RecallAt-16,RecallAt-1));
            if(Host && now>=RestAt+1 && now<RecallAt-3)TryCut();
        } else if(now<=Retrieved) {
            float f=Ratio(RecallAt,Retrieved,now);
            point=Mix(far,anchor,f*(.82f+.18f*f));
            if(now==RecallAt) {
                StormLimb.Reach(Lord,1,flight,1.22f);
                StormStage.Hit("Stormtide/Outrush","Stormtide/Kickback",far,-Aim,.92f,1.66f);
                // A missed catch opens the near side of the incoming wave.
                // Its second threat comes from the gills, not the same point.
                var muzzle=Jaw;
                var direct=UnitVector(Mark-muzzle);
                int n=6+Phase+Mode;
                for(int i=-n;i<=n;i++) {
                    if(i==-2*Face||i==-3*Face)continue;
                    var angle=direct.RotatedBy(i*1.29f/n);
                    StormRound.Fire(Lord,StormAmmo.Fry,muzzle,
                        LaunchVelocity(angle*(13.8f+Mode+.64f*Phase),stream*.85f),7.6f,108);
                }
                StormStage.Hit("Stormtide/Gorge","Stormtide/Slit",muzzle,direct,1.1f,1.02f);
            }
        } else if(now>=Retrieved+17-3*Phase)Begin(Form switch {1=>ShoalStop,2=>SplitSecond,_=>Shoal});
    }
    void TryCut()
    {
        foreach(var p in Main.ActivePlayers) {
            if(p.dead || p.ghost || p.velocity.LengthSquared()<7.84f)continue;
            if(!StormMath.Test(p.Center,p.Size*.5f,point-Aim*14,point+Aim*11,18))continue;
            // Claim only THIS passage. All clients receive the exact time
            // and position even if the player isn't the current boss target.
            cut=Time;
            Countered=true;
            Speed=-UnitVector(point-C)*11;
            Open(1.66f);
            Sync();
            return;
        }
    }
    internal override bool Limb(int part,out Vector2 a,out Vector2 b,out float r)
    {
        if(part==1) {
            var u=Time>=RecallAt?-Aim:Aim;
            a=previous-u*14;b=point+u*14;r=9.4f;
            return LiveBarb;
        }
        a=b=C;r=0;
        return false;
    }
}
