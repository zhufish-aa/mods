using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

// 04. One hand calls a temple lion. The order of the hands and the sound
// of their feet are the entire telegraph. There are no marionette lines.
internal sealed partial class KilnMistress : StormFight
{
    const int Duet=1,Needles=2,Press=3,Procession=4;
    const int First=17,Shuttle=49,StampAt=54;
    static readonly string[] Palette={"Frit","Fireclay","Slipcast","Stonejaw","Craze","Cobalt","Enamel"};
    protected override string[] Materials=>Palette;
    internal static readonly Color Ivory=new(167,207,255),Heart=new(255,149,52);
    internal override float Radius=>27;
    int baton,interrupted,replies,convoy;
    bool crossed;
    Vector2 forecast,targetA,targetB;
    float kick,spasm;
    internal KilnMistress(TideLord lord):base(lord) { }
    protected override void Reset()
    {
        kick=spasm=Tilt=0;
        interrupted=replies=convoy=0;
        crossed=false;
        forecast=targetA=targetB=C;
    }
    protected override int Opening()=>Duet;
    protected override void Entry()
    {
        Glide(P+X(-Face*92,-187),10.8f,.13f);
        Look();
        if(Time==-32) StormStage.Play("Stormtide/China",C,.61f);
    }
    protected override void Start()
    {
        Face=Hand;
        baton=Running ? RunTo : Hand;
        if(Act==Duet || Act==Procession) {
            crossed=Act==Procession;
            baton=(convoy++&1)==0?baton:-baton;
            replies=0;
        }
    }
    int Second=>First+(crossed?33:Phase==0?58:48)-Mode*2;
    int Midbeat=>Phase==0?45:38;
    int Roll=>Phase==0?5:6;
    int FireHand(int sign)=>sign==baton?First:Second;
    int HandDrop(int sign)=>FireHand(sign)+KilnGuardian.Launch-1;
    protected override void Conduct()
    {
        if(interrupted>0) {
            --interrupted;
            Open(1.49f);
        }
        switch(Act) {
            case Duet: case Procession: Call();break;
            case Needles: Weft();break;
            case Press: Strike();break;
        }
    }

    void Call()
    {
        Look(46);
        bool rush=Running;
        var reach=rush ? X(128*RunTo,-148) : X(-Hand*54,-181);
        Glide(P+reach,13.3f,.145f,.078f);
        int call=Time==First?baton:Time==Second?-baton:0;
        if (call!=0) {
            float shift=crossed?190:162;
            float lead=rush?Math.Clamp(V.X*46,-267,267):Math.Clamp(V.X*12,-38,38);
            var foot=StormMath.Foot(P+X(call*shift+lead,20),68,272);
            var spot=foot-X(0,22);
            var finger=Finger(call);
            var piece=StormEscort.Issue<KilnGuardian>(Lord,finger,spot,call);
            piece?.Order(crossed && call==baton);
            StormStage.Hit("Stormtide/Slipcast","Stormtide/China",finger,UnitVector(spot-finger),.66f,0,.47f);
            Sync();
        }
        foreach(int sign in Both) {
            int t=Time-HandDrop(sign);
            if(t is >=-26 and <=-1) Prime(Max(Charge,Gate(Time-t-26,Time-t-10,Time-t-3,Time-t+1)));
            if(t==-22 && !Reflected(sign)) StormStage.Play("Stormtide/Key",Finger(sign),.54f);
            // The indicated hand also controls the accompanying aimed pellet.
            // A counter cancels that hand only. Its partner keeps its own clock.
            if(t==-11) {
                var aim=Lead(19,119,.38f);
                if(sign==baton)targetA=aim;else targetB=aim;
                Sync();
            }
            if(t==5 && !Reflected(sign)) {
                var point=sign==baton?targetA:targetB;
                Spindle(sign,point,1,8.9f,true);
            }
        }
        if (Time>=Second+KilnGuardian.Launch+62-Mode*2)
            Begin(Act==Procession ? Press:Needles);
    }
    static readonly int[] Both={-1,1};
    int Flag(int port)=>port<0 ? 1 : 2;
    bool Reflected(int side)=>(replies&Flag(side))!=0;
    internal void Defy(int side)
    {
        if(!Host)return;
        replies |= Flag(side);
        Sync();
    }
    internal void Stumble(int side)
    {
        if(Host) {
            interrupted=42;
            Speed+=X(-side*3,-3.7f);
            Sync();
        }
        spasm=1;
        kick=1;
        StormStage.Hit("Stormtide/Craze","Stormtide/Shiver",C+X(0,-5),X(-side*.37f,-1),1.12f,3.3f);
    }

    // A broken line of china is fired across the arena from opposite wrists.
    // The gap of the first shot is deliberately filled by the second hand.
    void Weft()
    {
        int shots=Phase==0?2:3;
        int last=Shuttle+(shots-1)*Midbeat;
        int pass=Math.Clamp((Time-Shuttle+Midbeat-22)/Midbeat,0,shots-1);
        int side=(pass&1)==0?baton:-baton;
        int t=Time-Shuttle-pass*Midbeat;
        if (t < -19) {
            Look();
            float lead=Running?RunTo*171:0;
            Glide(P+X(-Hand*245+lead,-(side==baton?99:166)),17,.22f,.14f);
        } else Brake(.79f);
        if(t==-20) {
            forecast=Lead(Mode+32,206,.43f);
            Commit(forecast);
            StormStage.Play("Stormtide/Key",Finger(side),.52f);
        }
        if (t is >=-20 and <0) Prime(Smooth((t+20)/19f));
        if (t==0) Spindle(side,forecast,pass==1 ? 4 : Phase==0?3:5,9.2f+.37f*Mode+.41f*Phase,false);
        if(Time>=last+8)Open(1.23f);
        if(Time>=last+33-Mode*2)Begin(Press);
    }
    void Spindle(int sign,Vector2 point,int count,float speed,bool fired)
    {
        var start=Finger(sign);
        var forward=UnitVector(point-start);
        float angle=forward.ToRotation();
        float space=Math.Clamp(62f/Max(150,(point-start).Length()),.154f,.31f);
        for(int i=0;i<count;i++) {
            float d=i-(count-1)*.5f;
            var axis=Axis(angle+d*space);
            bool hot=fired||d==0;
            StormRound.Fire(Lord,hot?StormAmmo.Fireclay:StormAmmo.Glaze,start,axis*(speed-.39f*Abs(d)),
                hot?8:7,109,hot?.96f:.84f);
        }
        StormStage.Hit("Stormtide/Slipcast","Stormtide/Shear",start,forward,fired?.72f:1,.89f,.62f);
        kick=.82f;
    }

    void Strike()
    {
        int t=Time-StampAt;
        if(t< -25) {
            Look();
            Glide(Lead(Running?34:12,228,.22f)+X(-Hand*175,-125),16.7f,.23f);
        } else if(t<0) Brake(.81f);
        else Glide(P+X(-Hand*66,-155),8.3f,.13f);
        if(t==-25) {
            float s=Running?RunTo:Side;
            forecast=Lead(Running?39:21,313,.29f)+X(0,20);
            Aim=X(s,0);
            Commit(forecast);
            StormStage.Play("Stormtide/Key",C,.66f);
        }
        if(t is >=-26 and <0) Prime(Smooth((t+26)/22f));
        if(t==-18) {
            for(int i=0;i<Roll;i++) {
                float dx=Aim.X*(i-2)*45;
                var foot=StormMath.Foot(forecast+X(dx,0),95,186);
                KilnTooth.Plant(Lord,foot,(int)Aim.X,18+i*(5-Mode/2),i);
            }
        }
        if(t==0) {
            Speed+=X(-Aim.X*2.9f,4.5f);kick=1;
            StormStage.Hit("Stormtide/Enamel","Stormtide/Gavel",Finger(baton),Vector2.UnitY,.83f,2.15f);
        }
        if(t==14 && Phase>0) Spindle(-baton,Lead(16,119),3,8.25f,false);
        if(t>=24)Open(1.21f);
        if(t>=58-Mode*2) {
            if (Phase>0 && (convoy&1)==1) Begin(Procession);
            else Begin(Duet);
        }
    }

    internal override bool Limb(int part,out Vector2 a,out Vector2 b,out float r)
    {
        a=b=C;r=0;
        return (uint)part<Main.maxNPCs && Main.npc[part].active &&
            Main.npc[part].ModNPC is KilnGuardian lion && lion.Follows(Lord) && lion.Maw(out a,out b,out r);
    }
    protected override void Write(BinaryWriter w)
    {
        w.Write((sbyte)baton);w.Write((byte)interrupted);w.Write((byte)replies);w.Write(convoy);w.Write(crossed);
        w.Write(forecast.X);w.Write(forecast.Y);w.Write(targetA.X);w.Write(targetA.Y);w.Write(targetB.X);w.Write(targetB.Y);
        w.Write(kick);w.Write(spasm);w.Write(drape);w.Write(bob);w.Write(incline);w.Write(flap);
    }
    protected override void Read(BinaryReader r)
    {
        baton=r.ReadSByte();interrupted=r.ReadByte();replies=r.ReadByte();convoy=r.ReadInt32();crossed=r.ReadBoolean();
        forecast=new(r.ReadSingle(),r.ReadSingle());targetA=new(r.ReadSingle(),r.ReadSingle());targetB=new(r.ReadSingle(),r.ReadSingle());
        kick=r.ReadSingle();spasm=r.ReadSingle();drape=r.ReadSingle();bob=r.ReadSingle();incline=r.ReadSingle();flap=r.ReadSingle();
    }
}
