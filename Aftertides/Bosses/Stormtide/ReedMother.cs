using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
using static Aftertides.ReedlightArt;

namespace Aftertides;

// 02. A siphonophore contracts, vents and coasts. Two vulnerable bells
// stake out a passage. Break either during the warning to open that lane
// and interrupt the corresponding hand of the mother's answering volley.
internal sealed class ReedMother : StormFight
{
    const int Procession=1, Skimming=2, Rain=3, Plumb=4;
    const int Dart=57;
    internal static readonly Color Honey=new(255,188,74);
    static readonly Color Dusk=new(205,156,255);
    static readonly string[] Palette={"Dewfall","Dewstop","Seed","Sigh","Gilt","Pulse","Quench"};
    protected override string[] Materials=>Palette;
    int broken,stun,passage;
    float breath,sweep,bend,surge,kick,throb,drift;
    Vector2 destination,rest;
    internal override float Radius=>23;
    internal ReedMother(TideLord owner):base(owner) { }
    protected override int Opening()=>Phase==0?Procession:Plumb;
    protected override void Reset()
    {
        broken=stun=passage=0;
        kick=breath=throb=drift=0;
        destination=C;
        rest=C;
    }
    protected override void Entry()
    {
        Look();
        FloatTo(P+Local(-151,-164),8.2f);
        if (Time==-34) {
            kick=.8f;
            StormStage.Play("Stormtide/Tinkle",C,.47f);
        }
    }
    protected override void Start()
    {
        Face=Hand;
        passage=Side;
        if (Act is Procession or Plumb) broken=0;
        if (Act==Procession) passage=Running?RunTo:((Turn&2)==0?-Hand:Hand);
        if (Act==Skimming) {
            passage=Running?RunTo:Side;
            if (Running && Abs(D.X)>348 && RunTo==Side) passage=-RunTo;
        }
    }
    internal void BreakLamp(int port,Vector2 where)
    {
        int mask=port<0?1:2;
        if ((broken&mask)!=0) return;
        broken|=mask;
        stun=Math.Max(stun,34);
        StormStage.Hit("Stormtide/Quench","Stormtide/Glass",where,Vector2.UnitX,.85f,1.23f,.72f);
        Sync();
    }
    void FloatTo(Vector2 point,float cap)
    {
        float drive=Max(0,Sin(Gait));
        float force=.091f+.088f*drive*drive;
        Glide(point+X(0,8*Cos(Gait)),cap*(.77f+.38f*drive),force,.079f);
    }
    protected override void Conduct()
    {
        if (stun>0) { --stun; Open(broken==3?1.42f:1.26f); }
        switch(Act) {
            case Procession: Hang(); break;
            case Skimming: Skim(); break;
            case Rain: Sowing(); break;
            case Plumb: Sound(); break;
        }
    }

    void Lamp(int port,float x,float height)
    {
        if (!Host) return;
        Vector2 at=Socket(port);
        Vector2 q=new(x,P.Y-height);
        // The escape route stays legible when a sky bridge has a roof.
        for(int j=0;j<9 && Collision.SolidCollision(q-X(12,12),24,24);j++) q.Y+=12;
        StormEscort.Issue<ReedLamp>(Lord,at,q,port);
    }
    void SetDown(int port,float x,float height)
    {
        Lamp(port,x,height);
        kick=.67f;
        StormStage.Play("Stormtide/Tinkle",Socket(port),.66f);
    }
    void Hang()
    {
        // The mobile lamp goes ahead of a runner. The second remains
        // walkable on the way out, so reversing is always an option.
        int difference=Phase>0?19:27;
        int first=21,second=first+difference;
        if (Time<=second) {
            if (Time<=first) FloatTo(P+X(-45*passage,-193),9.3f);
            else FloatTo(rest,11);
            if (Time==first) {
                float dx=V.X*passage;
                float ahead=dx>2.4f ? Math.Clamp(dx*80,144,506) : 116;
                destination=X(P.X+ahead*passage,P.Y);
                rest=X(destination.X-passage*116,P.Y-190);
                SetDown(passage,destination.X,160);
                Sync();
            }
            if (Time==second) {
                float x=P.X-passage*(Phase>0?93:113);
                if (Abs(x-destination.X)<135) x=destination.X-passage*135;
                rest=X(.5f*(x+destination.X),Min(P.Y,destination.Y)-190);
                SetDown(-passage,x,132);
                Sync();
            }
        } else {
            // Leave vertical air between the crown and each small lamp.
            // Keep a moving player in reach after the two stakes lock.
            float follow=Unit(Max((Distance-410)/194,Rise(117,139)));
            FloatTo(Mix(rest,P+X(-99*Hand,-188),follow),8.9f);
        }
        if (Time==60) {
            Commit(Lead(19,105,.3f));
            StormStage.Play("Stormtide/Breath",Belly,.55f);
        }
        if (Time>=60 && Time<87) Prime(Ease(60,86));
        if (Time==87) {
            Fire(Belly,Mark,6.55f+Mode*.32f,true);
            ReleaseJet(Belly,Mark-Belly,.7f);
        }
        // Both hands answer after their own lamp ignites. A hit at any
        // point in either warning can still cancel the corresponding seed.
        for(int i=0;i<2;i++) {
            int side=i==0?passage:-passage;
            if ((broken&(side<0?1:2))!=0) continue;
            int tick=Time-(i==0?first:second)-78;
            if(tick==-10) StormStage.Play("Stormtide/Breath",Socket(side),.30f);
            if(tick==0) {
                var socket=Socket(side);
                var aim=Mark+X(side*65,0);
                Fire(socket,aim,6.66f+Mode*.31f,false);
                ReleaseJet(socket,aim-socket,.52f);
            }
        }
        if (Time>=126) Open(1.14f);
        if (Time>=156-Mode*4) Begin(Skimming);
    }
    void Skim()
    {
        int t=Time-Dart;
        if (t< -25) {
            Vector2 goal=P-X(passage*(222+Min(90,Abs(V.X)*9)),34);
            FloatTo(goal,15.8f);
        } else if(t<0) {
            if (t==-25) {
                Face=passage=Side;
                // A runner has the full brace and most of the pass to react.
                // Only increase range before the commitment, never steer.
                float lead=V.X*Side>2?Math.Clamp(V.X*Side*(Phase>0?51:43),30,308):0;
                float distance=Math.Clamp(Abs(D.X)+lead+123,304,622);
                Commit(new(C.X+distance*Side,Math.Clamp(P.Y-(lead>0?22:32),C.Y-64,C.Y+60)));
                Seat=C;
                Aim=UnitVector(Mark-C);
                StormStage.Play("Stormtide/Breath",C,.72f);
                Sync();
            }
            // Compact, then lean in the locked direction. Leave no collision
            // during the draw-back or the acceleration out of it.
            var brace=Seat-Aim*(11*Gate(Dart-25,Dart-10,Dart-5,Dart));
            Speed=Mix(C,brace,.53f)-C;
            Prime(Ease(Dart-25,Dart-2));
        } else if (t<34) {
            if(t==0) {
                kick=1;
                StormStage.Fx("Stormtide/Pulse",C,Aim.ToRotation()+PI,.83f,EffectRenderLayer.BehindNPCs);
                StormStage.Play("Stormtide/Jet",C,.69f);
            }
            // Author distance along the locked vector, not against P.
            // Start and finish with the body outside of contact.
            float q=(t+1)/34f;
            float progress=.56f*q+.44f*Smooth(q);
            Speed=Mix(Seat,Mark,progress)-C;
            Arm(t>=2 && t<33);
            if (Phase>0 && (t==11 || t==24)) {
                var at=Belly+Speed;
                StormRound.Fire(Lord,StormAmmo.Dew,at,X(-Face*1.25f,-3.6f),7,77,.82f,.16f);
            }
        } else {
            Brake(.83f);
            if (t<54) Open(1.22f);
            if (t>=55-Mode*3) Begin(Phase>0 && (Turn&2)==0 ? Plumb:Rain);
        }
    }
    void Sowing()
    {
        Look();
        if (Time<32) FloatTo(P+X(-144*Hand,-228),14.3f);
        else FloatTo(P+X(138*Hand,-205),10.8f);
        int span=Phase>0 ? 30:39;
        int i=Time-40;
        int count=Phase>0?3:2;
        for(int e=0;e<count;e++) {
            int t=i-span*e;
            if (t is < -19 or >0) continue;
            int side=(e%2==0?1:-1)*Hand;
            if (t==-19) {
                float dx=V.X*34;
                Commit(P+X(Math.Clamp(dx,-238,238),0));
                StormStage.Play("Stormtide/Tinkle",Socket(side),.47f);
            }
            Prime(Smooth(1+t/19f));
            if (t==0) {
                var hand=Socket(side);
                var dir=UnitVector(Mark-hand);
                int seeds=e==1?4:3;
                for(int j=0;j<seeds;j++) {
                    var v=dir.RotatedBy((j-(seeds-1)*.5f)*.346f)*(6.46f+Mode*.32f);
                    StormRound.Fire(Lord,j==1?StormAmmo.Dew:StormAmmo.Violet,hand,v,7,100,.84f);
                }
                ReleaseJet(hand,dir,.79f);
            }
        }
        if (i>=(count-1)*span+27) Open(1.24f);
        if (i>=(count-1)*span+48-Mode*4) Begin(Phase==0 ? Procession:Plumb);
    }
    void Sound()
    {
        // Phase two alternates the high and low hands. Breaking a lamp
        // cancels its light column AND the matching aimed follow-through.
        if (Time<=16) FloatTo(P+X(-74*Hand,-211),12.6f);
        else FloatTo(Mix(rest,P+X(-Hand*157,-159),Max(Rise(119,143),Unit((Distance-425)/196))),11.6f);
        if (Time==16 || Time==51) {
            int port=Time==16 ? Hand:-Hand;
            float dx=Math.Clamp(V.X*(Abs(V.X)>2.5f?82:44),-509,509);
            float x=P.X+dx+(Abs(dx)<95?port*65:0);
            if(Time==16) {
                destination=X(x,P.Y-181);
                rest=destination-X(port*117,28);
            } else {
                if(Abs(x-destination.X)<151) {
                    float dir=Running?RunTo:port;
                    x=destination.X+dir*151;
                }
                rest=X(.5f*(x+destination.X),Min(P.Y-191,destination.Y-21));
            }
            SetDown(port,x,port==Hand?181:127);
            Sync();
        }
        for(int j=0;j<2;j++) {
            int s=j==0?Hand:-Hand;
            if ((broken&(s<0?1:2))!=0) continue;
            int t=Time-94-35*j;
            if (t==-19) {
                Commit(Lead(23,133,.45f));
                StormStage.Play("Stormtide/Breath",Socket(s),.52f);
            }
            if(t is >=-18 and <=0) Prime(Smooth(1+t/18f));
            if(t==0) {
                var hand=Socket(s);
                Fire(hand,Mark,7.1f,true);
                Fire(hand,Mark+X(s*97,0),6.42f,false);
                ReleaseJet(hand,Mark-hand,.86f);
            }
        }
        if(Time>=144) Open(1.23f);
        if(Time>=163-Mode*4) Begin(Skimming);
    }

    void Fire(Vector2 at,Vector2 to,float speed,bool gilt)
    {
        var v=UnitVector(to-at)*speed;
        StormRound.Fire(Lord,gilt?StormAmmo.Dew:StormAmmo.Violet,at,v,gilt?8:7,116,gilt?.94f:.83f);
    }
    void ReleaseJet(Vector2 at,Vector2 direction,float size)
    {
        kick=.9f;
        StormStage.Fx("Stormtide/Sigh",at,direction.ToRotation(),size);
        StormStage.Play("Stormtide/Rush",at,.7f);
    }
    protected override void Advance()
    {
        Gait+=.095f+Min(.09f,Speed.Length()*.006f);
        kick*=.8f;
        throb=Sin(Gait)*.5f+.5f;
        float press=Act==Skimming && Age>0?Gate(Dart-25,Dart-9,Dart+29,Dart+52):0;
        // Point the *whole* bell down the locked dive. Even with all
        // lighting disabled the crown, feeding arms and two rear lobes
        // describe the upcoming direction for a full nine ticks.
        float nose=MathHelper.WrapAngle(Aim.ToRotation()+PI*.5f);
        float regular=Math.Clamp(Speed.X*.019f,-.22f,.22f);
        Tilt=(regular+(nose-regular)*press)*Face;
        drift+=(-Speed.X*.79f-drift)*.16f;
        sweep=.85f*press+.38f*Charge;
        surge=press;
        breath=throb*.12f-kick*.1f-sweep*.135f;
        bend=Sin(Gait-.73f)*.11f;
    }
    float Angle=>Tilt*Face;
    Vector2 Offset(float x,float y)=>X(x,y).RotatedBy(Angle);
    Vector2 Pivot => C+Offset(0,-24+throb*4);
    Vector2 Belly => C+Offset(0,14-2*kick);
    float Raise(int side)
    {
        if (Age<=0 || Returning) return 0;
        float Reach(int t) => Gate(t-19,t-8,t-2,t+6);
        switch (Act) {
            case Procession:
                int release=side==passage ? 21:21+(Phase>0?19:27);
                return Max(Reach(release),(broken&(side<0?1:2))==0?Reach(release+78):0);
            case Plumb:
                int point=side==Hand ? 16:51;
                return Max(Reach(point),(broken&(side<0?1:2))==0?Reach(point+78):0);
            case Rain:
                int span=Phase>0 ? 30:39;
                if (side!=Hand) return Reach(40+span);
                return Max(Reach(40),Phase>0?Reach(40+2*span):0);
        }
        return 0;
    }
    Vector2 Socket(int side)
    {
        float up=Raise(side);
        float gathered=Age>0 && Act==Procession?Gate(60,73,83,90):0;
        return C+Offset(side*(36+26*up-16*surge-13*gathered),
            40+4*Sin(Gait+side*.8f)-up*43+surge*12-gathered*10)+X(drift*1.38f*(1-surge),0);
    }
    internal override bool Collides(Vector2 p,Vector2 half)
        => Touch && StormMath.Test(p,half,C-Speed+X(0,7),C+X(0,7),Radius);
    void Sash(StormPen p,int side,bool near)
    {
        float k=near?1:.72f;
        var tint=near?Color.White:new Color(141,97,174);
        var a=Pivot+Offset(side*(near?37:24),10);
        var z=near?Socket(side):Socket(side)+Offset(-13*side,16-11*surge+Raise(side)*18);
        var elbow=Mix(a,z,.53f)+Offset(side*(5+Sin(Gait+side*.8f)*4)+drift*(1-surge),2.4f+13*Raise(side));
        p.Bone(Lobe,a,elbow,side,tint,k);
        p.Bone(Link,elbow,z,-side,tint,k);
        float sway=side*.19f+bend+drift*.031f;
        float signal=Raise(side);
        var tip=z+Offset(Sin(sway)*19+drift*1.42f*(1-surge)+13*side*signal,(near?24:14)-25*signal);
        if (near && signal>.02f) p.Shine(z,Honey,signal*.72f,19);
        p.Bone(Tip,z,tip,side,tint,k*.77f);
        if (near && Charge>.05f) p.Shine(z,Honey,Charge*.49f,18);
    }
    protected override void Paint(StormPen pen)
    {
        if (Act==Skimming && Time>=Dart-22 && Time<Dart && Age>0)
            StormCue.DrawIn(pen.Batch,Pivot+Aim*31-pen.Camera,Aim,Radius*1.41f,Dusk,Rise(Dart-22,Dart));
        for(int i=-1;i<=1;i+=2) Sash(pen,i,false);
        pen.Part(ReedlightArt.Gills,Pivot+Offset(0,13),Angle*.92f,1.05f,-1,
            stretch:X(1-breath*.64f,1+breath*.66f));
        for(int i=-1;i<=1;i+=2) Sash(pen,i,true);
        pen.Part(Crown,Pivot,Tilt*Face,.99f,-1,stretch:X(1-breath-.39f*surge,1+breath*.76f+.21f*surge));
        pen.Shine(Belly,Honey,.23f+kick*.32f+Charge*.42f,28);
        if (stun>0) pen.Shine(Pivot,Dusk,.51f*(stun/34f),38);
    }
    protected override void Write(BinaryWriter w)
    {
        w.Write((byte)broken);w.Write((byte)stun);w.Write((sbyte)passage);
        w.Write(destination.X);w.Write(destination.Y);w.Write(rest.X);w.Write(rest.Y);
        w.Write(kick);w.Write(drift);
        w.Write(surge); w.Write(breath); w.Write(throb); w.Write(bend);
        w.Write(sweep);
    }
    protected override void Read(BinaryReader r)
    {
        broken=r.ReadByte();stun=r.ReadByte();passage=r.ReadSByte();
        destination=new(r.ReadSingle(),r.ReadSingle());rest=new(r.ReadSingle(),r.ReadSingle());
        kick=r.ReadSingle();drift=r.ReadSingle();
        surge=r.ReadSingle(); breath=r.ReadSingle(); throb=r.ReadSingle(); bend=r.ReadSingle();
        sweep=r.ReadSingle();
    }
}
