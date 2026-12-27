using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
using static Aftertides.BellbackArt;

namespace Aftertides;

// 01. Read the elbow, the bell and the take-off. A plated shell over an
// ordinary jump height is a safe overpass. No wings or sprint boots needed.
internal sealed class BellDiver : StormFight
{
    const int Knock=1, Pounce=2, Lob=3, Tongs=4, Clatter=5;
    const int Tongue=49, Clamp=44, Leap=40, Throw=46;
    static readonly Color Amber=new(255,181,66), Salt=new(130,244,220);
    int struck=-1, airTicks, unseated;
    float bellSwing, momentum, crouch, thrust, lift, mouth, pitch, recoil, tip, rocking;
    float flight;
    float brace,drawBack,breathe,raised,coil,spread;
    bool escapingPit;
    float overtaking;
    bool Planted => Land && Abs(Speed.Y)<11;
    int Toll => Phase>0 ? Tongue-5 : Tongue;
    int Drop => (int)flight+Leap;
    internal override float Radius => 23;
    static readonly string[] Palette={"Seabed","Breakwater","Bite","Spit","Quartz"};
    protected override string[] Materials => Palette;

    internal BellDiver(TideLord owner) : base(owner) { }
    protected override void Reset()
    {
        momentum=bellSwing=rocking=0;
        struck=-1;
        unseated=airTicks=0; escapingPit=false; overtaking=0;
    }
    protected override int Opening() => Phase==0 ? Knock : Tongs;
    protected override void Entry()
    {
        Look();
        Skate(P.X-Face*208,Phase==0 ? 4.6f:6.2f);
        if (Impact>3) {
            Kick(Impact);
            StormStage.Play("Stormtide/Crust",Body.Bottom,.41f);
        }
        if (Time==-31) {
            momentum=.128f*Face;
            StormStage.Play(Phase==0?"Stormtide/Copper":"Stormtide/Chime",C,.58f);
        }
    }
    void Kick(float force)
    {
        momentum+=Face*Min(.24f,.012f*force);
        recoil=Min(1,force*.067f);
    }
    protected override void Start()
    {
        struck=-1;
        flight=0;
        Face=Side;
        if (Act==Pounce) airTicks=0;
        if (Act==Knock) Aim=Local(1,0);
        else overtaking=0;
    }
    void Next(int plan)
    {
        if (Act!=Clatter && Abs(D.X)>311 && V.X*Side>2.45f && Abs(D.Y)<138) plan=Clatter;
        else if (Distance>430 && Act!=Pounce && Act!=Lob) plan=Pounce;
        else if ((D.Y < -110 || Running && Distance>265) && Act!=Lob && Act!=Pounce) plan=Lob;
        else if (plan==Tongs && Abs(D.X)>345) plan=Pounce;
        Begin(plan);
    }
    protected override void Conduct()
    {
        if (escapingPit || unseated>66 && D.Y < -170) {
            // Lost the arena down a shaft. Surface without a contact hit.
            if (!escapingPit) { escapingPit=true; Cancel(); Sync(); }
            Glide(P+Local(-185,-91),14,.18f);
            if (C.Y<P.Y-45) { unseated=0; escapingPit=false; Begin(Lob); }
            return;
        }
        switch (Act) {
            case Knock: StrikeBell(); break;
            case Tongs: Snap(); break;
            case Pounce: Hurdle(); break;
            case Lob: Cast(); break;
            case Clatter: CloseGap(); break;
        }
    }
    // A straight platform can outrun the short claw. Catch up on foot,
    // brake beside the player, then commit to a single low strike. Feet
    // are unarmed throughout the approach. No teleport or contact trap.
    void CloseGap()
    {
        Look();
        Skate(P.X-Face*110,Min(15.5f,Abs(V.X)+7.3f),1.04f);
        if (Time>0 && Time%14==3 && Planted) {
            StormStage.Fx("Harbour/Skid",Body.Bottom,0,.48f,EffectRenderLayer.BehindNPCs,-Face);
            StormStage.Play("Stormtide/Rattle",C,.27f);
        }
        if (Time<132 && (Abs(D.X)>163 || !Land)) return;
        if (!Land || Abs(D.Y)>162) { Begin(Lob); return; }
        float pace=Math.Clamp(V.X*Face,0,8);
        Begin(Knock);
        overtaking=pace;
        Time=Toll-31;
        Sync();
    }
    void StrikeBell()
    {
        int t=Time-Toll;
        bool twice=Phase>0 && overtaking<.1f;
        bool second=twice && t>=22;
        int strike=second?t-45:t;
        if (t< -30) {
            Look();
            Skate(P.X-Face*208,4.9f);
        } else Skate(C.X,0,1.2f);
        if (t==-30) {
            StormStage.Play("Stormtide/Copper",C,.59f);
            momentum=-Face*.104f;
            Commit(new(C.X+Face*73,Body.Bottom.Y));
        }
        if (second && strike==-22) {
            StormStage.Play("Stormtide/Copper",C,.42f);
            momentum=-Face*.092f;
        }
        if (strike is >=-27 and <0) Prime(Smooth((strike+27)/26f));
        if (strike==0) {
            if (!Land) { Next(Lob); return; }
            var edge=Body.Bottom+Speed;
            var place=StormMath.Foot(edge+Local(69,-10),19,44);
            Kick(14);
            StormStage.Hit("Stormtide/Seabed","Stormtide/Chime",place,Vector2.UnitX,second?.88f:1,2.7f);
            StormLimb.Reach(Lord,0,5,.93f);
            foreach (int s in new[]{-1,1}) {
                float v=Max(second?7.6f:6.75f,overtaking+3.68f);
                StormRound.Fire(Lord,StormAmmo.Roller,place+X(s*4,-12),X(s*(v+Mode*.34f),0),12,overtaking>0?124:91,.83f);
            }
        }
        int finish=twice?45:0;
        if (t>finish+5) Open(1.21f);
        if (t>=finish+43-Mode*3) {
            if (overtaking>0) Begin(Phase>0?Pounce:Lob);
            else Next(Phase>0?Pounce:Tongs);
        }
    }

    void Snap()
    {
        int t=Time-Clamp;
        if (t< -23) {
            Look();
            Skate(P.X-Face*194,6.5f);
        } else if (t<0) {
            if (t==-23) {
                Face=Side;
                Commit(C+Local(Math.Clamp(Abs(D.X)-35,106,192),0));
                StormStage.Play("Stormtide/Wind",C,.68f);
            }
            Skate(C.X-Face*7,1,1.2f);
            Prime(Ease(Clamp-23,Clamp-3));
        } else if (t<16) {
            if (t==0) {
                momentum=-Face*.167f;
                StormStage.Play("Stormtide/Rattle",C,.76f);
                StormStage.Fx("Harbour/Skid",Body.Bottom,0,.62f,EffectRenderLayer.BehindNPCs,-Face);
            }
            Skate(Mark.X,12+Mode,.1f+(t<2 ? 5 : 2.7f),0,0);
            Arm(t>=2 && Land);
            if (t==3) StormLimb.Reach(Lord,1,13,1.03f);
            if (t==8) {
                Pose();
                var end=Jaw(C+Speed,pitch);
                StormStage.Hit("Stormtide/Bite","Stormtide/Shears",end,Local(1,-.05f),1,1.8f);
            }
        } else {
            Skate(C.X,0,1.35f);
            if (t>=18 && t<42) Open(1.28f);
            if (t>=49-Mode*3) Next(Phase>0?Lob:Pounce);
        }
    }

    void Hurdle()
    {
        int t=Time-Leap;
        if (t<0) {
            if (t< -22) Look();
            Skate(C.X,0,.96f);
            if (t==-22) {
                momentum=-.068f*Face;
                float dx=Math.Clamp(D.X+V.X*14,-413,413);
                var floor=StormMath.Foot(C+X(dx,D.Y+16),22,220);
                Commit(floor);
                StormStage.Play("Stormtide/Wind",C,.84f);
            }
            Prime(Ease(Leap-24,Leap));
            return;
        }
        if (t==0) {
            if (!Land) { Next(Lob); return; }
            float height=Math.Clamp(10.85f-(Mark.Y-Body.Bottom.Y)*.019f,9.2f,15.6f);
            float drop=Mark.Y-Body.Bottom.Y;
            float v=height-.245f;
            flight=Ceiling((v+Sqrt(Max(49,v*v+.98f*drop)))/.49f);
            Face=Mark.X>C.X?1:-1;
            Aim=X(Math.Clamp((Mark.X-C.X)/Max(1,flight),-10.2f,10.2f),height);
            Skate(Mark.X,Abs(Aim.X),5,height);
            StormStage.Fx("Harbour/Chalk",Body.Bottom,0,.7f,EffectRenderLayer.BehindNPCs,-Face);
            StormStage.Play("Stormtide/Rattle",C,.8f);
            Sync();
            return;
        }
        if (struck<0) {
            Skate(Mark.X,Min(12,Abs(Aim.X)+1.1f),2.7f,0,0);
            airTicks++;
            Arm(!Land && Speed.Y>2.9f && Abs(Mark.X-C.X)<135);
            if (Land && airTicks>2) {
                struck=Time;
                var foot=Body.Bottom+Speed;
                Kick(Max(13,Impact));
                StormStage.Hit("Stormtide/Seabed","Stormtide/Crust",foot,Vector2.UnitX,1.22f,3.1f,.97f);
                StormLimb.Reach(Lord,2,5,1.07f);
                if (Phase>0) {
                    for (int side=-1;side<=1;side+=2)
                        StormRound.Fire(Lord,StormAmmo.Salt,foot+X(side*36,-18),X(side*5.6f,-5.6f),7,82,.77f,.185f);
                }
                Sync();
            } else if (t>76 || (Land && airTicks==2)) Next(Lob);
        } else {
            Skate(C.X,0,1.8f);
            if (Time-struck>=6) Open(1.30f);
            if (Time-struck>=39-Mode*3) Next(Phase>0 ? Tongs : Lob);
        }
    }
    void Cast()
    {
        int t=Time-Throw;
        if (t< -24) {
            Look();
            Skate(P.X-Face*244,4.9f);
        } else {
            Skate(C.X,0,1.1f);
            if (t==-24) {
                var target=Lead(23,159,.32f);
                Commit(target);
                Aim=UnitVector(target-C);
                StormStage.Play("Stormtide/Copper",C,.53f);
                momentum=Face*.092f;
                Sync();
            }
            if (t<0) Prime(Smooth((t+24)/23f));
            if (t==0) {
                Pose();
                var from=Jaw(C+Speed,pitch);
                var dir=Mark-from;
                float duration=Math.Clamp(dir.Length()/(7.4f+Mode*.33f),13,62);
                float gravity=.145f;
                var v=dir/duration-X(0,(duration+1)*gravity*.5f);
                v=UnitVector(v)*Math.Clamp(v.Length(),5.9f,10.6f);
                int count=Phase==0?3:4;
                for(int i=0;i<count;i++) {
                    float j=i-(count-1)*.5f;
                    var shot=v.RotatedBy(j*.345f)* (1-Abs(j)*.08f);
                    StormRound.Fire(Lord,StormAmmo.Salt,from,shot,6.8f,113,.81f,gravity,Abs(j)<.7f ? 0 : 1);
                }
                StormStage.Hit("Stormtide/Spit","Stormtide/Crack",from,v,.68f,1.1f);
                momentum=-Face*.13f;
            }
            if (t>=6 && t<24) Open(1.13f);
            if (t>=47-Mode*3) Next(Knock);
        }
    }

    protected override void Advance()
    {
        unseated=Land ? 0 : unseated+1;
        if (Planted) Gait+=Speed.X*Face;
        momentum=(momentum-bellSwing*.164f)*.845f;
        bellSwing=Math.Clamp(bellSwing+momentum,-.59f,.59f);
        recoil*=.82f;
        Pose();
    }
    void Pose()
    {
        crouch=recoil*6;
        pitch=.042f;
        mouth=.12f;
        lift=0; thrust=0; tip=0;
        brace=drawBack=breathe=raised=coil=spread=0;
        rocking=Land ? Sin(Gait*.204f)*.025f:Math.Clamp(Speed.Y*.016f,-.2f,.2f);
        if (Age>0 && !Returning) {
            if (Act==Clatter) {
                thrust=-9;
                lift=6+3*Sin(Gait*.128f);
                pitch+=.11f; rocking+=.081f; crouch+=1.3f;
            } else if (Act==Knock) {
                int t=Time-Toll;
                if (Phase>0 && t>=22) t-=45;
                float pull=Smooth((t+34)/22f), snap=Smooth((t+6)/6f);
                float held=1-Smooth((t-7)/20f);
                lift=(pull*51-snap*61)*held;
                pitch+=(-.98f*pull+1.28f*snap)*held;
                mouth+=.21f*snap*held;
                thrust=(snap*6-pull*2)*held;
                tip=(pull*1.5f-snap*2.1f)*held;
                rocking+=(-pull*.115f+snap*.21f)*held;
            } else if (Act==Tongs) {
                // Supinate the open claw horizontally, out of the line of
                // the eyes. The rear legs take the load while the body draws
                // back. The tooth reaches its old contact pose at Clamp+3.
                drawBack=Gate(8,29,41,47);
                float jab=Gate(42,49,57,72),squeeze=Gate(49,52,64,73);
                lift=3*drawBack-jab*2;
                pitch+=.007f*drawBack+.13f*jab;
                thrust=-14*drawBack+29*jab;
                mouth+=-.20f*drawBack-.39f*jab+.69f*squeeze;
                crouch+=drawBack*7;
                rocking+=.118f*drawBack+.08f*jab;
                brace=Gate(12,28,40,44);
                spread=brace*.61f;
            } else if (Act==Pounce) {
                // Sixteen ticks into a low crouch, hold, two ticks to leave
                // the deck. Fold the pincers underneath, flare the knees.
                coil=Gate(8,24,36,40);
                float tuck=struck<0?Ease(Leap,Leap+9):1-Ease(struck-1,struck+5);
                thrust=-17*tuck-14*coil;
                mouth+=.32f*tuck+.38f*coil;
                lift=-7*tuck+7*coil;
                pitch+=.39f*coil;
                tip=tuck*.5f+1.28f*coil;
                spread=coil;
                crouch+=13*coil-4*Gate(36,41,45,52);
                rocking+=.12f*coil;
            } else if (Act==Lob) {
                // A silhouette unlike the low wind-up for a rush. Tilt
                // the carapace back and raise BOTH hands as a salt lens
                // grows between the teeth. Retract before the recoil.
                breathe=Gate(10,30,41,48);
                raised=Gate(14,31,41,46);
                float pull=Gate(13,33,47,58);
                pitch+=-.14f*pull-.23f*raised;
                lift=15*pull+9*raised;
                mouth+=-.56f*pull-.22f*raised+.69f*Gate(44,47,53,60);
                thrust=13*Gate(37,46,47,56)-8*Gate(47,53,55,67)+11*raised;
                rocking+=-.091f*pull-.18f*raised;
                crouch-=9.5f*raised;
                tip-=2*raised;
            }
        }
        Tilt=rocking;
    }
    Vector2 ShellAt(Vector2 center) => center+Local(-9*brace,-5+crouch+Sin(Age*.085f)*.85f);
    Vector2 Wrist(Vector2 center) {
        var wrist=ShellAt(center)+Local(43+thrust,15-lift);
        // The forward tooth, not the hinge, is the low point of the bite.
        // It stops at the top of the stone even as the thorax compresses.
        float bottom=center.Y+Body.height*.5f;
        wrist.Y=Min(wrist.Y,bottom-17.8f-Max(0,32*Sin(pitch)));
        return wrist;
    }
    Vector2 Jaw(Vector2 center,float angle) => Wrist(center)+Local(30*Cos(angle),30*Sin(angle)+3);
    internal override bool Limb(int part,out Vector2 a,out Vector2 b,out float r)
    {
        if (part==2) {
            a=Body.Bottom+X(-39,-12);
            b=a+X(78,0);
            r=12;
            return Act==Pounce && struck>=0;
        }
        a=Wrist(C)+Local(6,1);
        b=Jaw(C,pitch);
        r=part==1?12:14;
        return part==1 ? Act==Tongs : Act==Knock;
    }

    void Leg(StormPen p,Vector2 seat,int i,bool far)
    {
        float x=-33+19*i+(far?5:0);
        float t=Gait/47+i*.51f+(far?.49f:0);
        t-=Floor(t);
        const float hold=.61f;
        float stride=t<hold ? (.5f*hold-t)*47 : (Smooth((t-hold)/(1-hold))-.5f)*47*hold;
        float swing=t<hold?0:Sin(PI*(t-hold)/(1-hold))*9;
        float f=Land?1f:.3f;
        float ground=Body.Bottom.Y;
        float fx=C.X+Face*(x*(1.34f+.38f*spread)+stride*f);
        if (Land) {
            var floor=StormMath.FloorAt(fx,ground,13,13);
            if (float.IsFinite(floor)) ground=floor;
        }
        float y=Land ? ground-swing*f : C.Y+26+Sin(Age*.23f+i)*4;
        var toe=X(fx,y);
        var hip=seat+Local(x,18-Abs(x)*.18f);
        var knee=StormMath.Elbow(hip,toe,18,26,(x>0?-1:1)*Face);
        knee+=Local((x>0?1:-1)*5*spread,-4.3f*spread);
        var shadow=far?new Color(139,110,138):new Color(242,219,204);
        int side=x>0?-Face:Face;
        p.Bone(Shin,knee,toe,side,shadow,far?.82f:.97f);
        p.Bone(Thigh,hip,knee,side,shadow,far?.8f:.95f);
    }
    void Pincer(StormPen p, Vector2 shell, bool far)
    {
        Color tint=far?new Color(161,127,142):Color.White;
        var wrist=far ? shell+Local(43+thrust*.24f+6*brace-10*raised,
            -5-lift*.14f+8*brace-19*raised+8*coil):Wrist(C);
        float scale=far?.63f:1;
        var baseAt=shell+Local(12,15)+(far?Local(8*raised,-14*raised):Vector2.Zero);
        var elbow=StormMath.Elbow(baseAt,wrist,23,26,Face);
        p.Bone(BellbackArt.Arm,baseAt,elbow,Face,tint,scale);
        p.Bone(BellbackArt.Arm,elbow,wrist,Face,tint,scale);
        float rot=(far ? -.39f+Sin(Age*.14f)*.09f+.21f*brace-.18f*raised+.28f*coil : pitch)*Face;
        var knuckle=wrist+(Local(11,-4.8f)*scale).RotatedBy(rot);
        p.Part(Palm,wrist,rot,scale,tint:tint);
        p.Part(Snip,knuckle,rot+Face*(far?.13f-.09f*drawBack:mouth),scale,tint:tint);
    }
    protected override void Paint(StormPen p)
    {
        var shell=ShellAt(C);
        if (Time>=Leap-22 && Act==Pounce && struck<0 && Age>0) {
            float remaining=Time<Leap?Rise(Leap-22,Leap)*.45f:.45f+.55f*Rise(Leap,Max(Leap+1,Drop));
            StormCue.Settle(p.Batch,Mark-p.Camera,51,Amber,remaining);
        }
        for (int i=0;i<4;i++) Leg(p,shell,i,true);
        Pincer(p,shell,true);
        var rim=shell+Local(-14+tip*2,-17-tip*4-3*coil);
        p.Part(Bell,rim,rocking*Face+bellSwing+(.21f*coil-.17f*raised)*Face,1.08f);
        p.Part(Hammer,rim+X(0,-4),-bellSwing*.95f);
        for(int i=0;i<4;i++) Leg(p,shell,i,false);
        p.Part(Shell,shell,Face*rocking,stretch:X(1+.045f*coil,1-.10f*coil));
        Pincer(p,shell,false);
        if (Charge>.01f) {
            if (Act==Tongs) {
                var bottom=Body.Bottom-p.Camera;
                var tip=Jaw(C,pitch)-p.Camera;
                StormCue.DrawIn(p.Batch,tip,Local(1,-.09f),31,Amber,Rise(Clamp-23,Clamp));
                // Teeth close on the last four frames. The rear foot slips
                // backward in two short beats as the weight comes forward.
                for(int i=0;i<2;i++) {
                    float q=Rise(Clamp-21+i*8,Clamp-7+i*7);
                    var spot=bottom+Local(-24-q*33,-2);
                    StormCue.Glow(p.Batch,spot,-.09f*Face,26+q*21,7+7*q,Amber,.61f*Sin(PI*q));
                    StormCue.Spark(p.Batch,spot+X(0,-3*Sin(PI*q)),Local(-1,.05f),5,1.8f,Amber,.82f*Sin(PI*q));
                }
            } else if (Act==Lob) {
                var nozzle=Jaw(C,pitch)-p.Camera;
                StormCue.DrawIn(p.Batch,nozzle,Local(1,-.04f),23,Salt,Rise(Throw-24,Throw));
                StormCue.Incandesce(p.Batch,nozzle+Local(-2,-3),Salt,breathe*Charge,20);
            }
            else if(Act==Knock)
                StormCue.Incandesce(p.Batch,rim+X(0,-29)-p.Camera,Amber,Charge,24);
        }
    }
    protected override void Write(BinaryWriter w)
    {
        w.Write((short)struck); w.Write((short)airTicks); w.Write((short)unseated);
        w.Write(overtaking); w.Write(escapingPit); w.Write(flight); w.Write(momentum); w.Write(bellSwing); w.Write(recoil);
        w.Write(crouch); w.Write(thrust); w.Write(lift); w.Write(mouth);
        w.Write(pitch); w.Write(tip); w.Write(rocking); w.Write(brace);
        w.Write(drawBack); w.Write(breathe); w.Write(raised); w.Write(coil);
        w.Write(spread);
    }
    protected override void Read(BinaryReader r)
    {
        struck=r.ReadInt16(); airTicks=r.ReadInt16(); unseated=r.ReadInt16();
        overtaking=r.ReadSingle(); escapingPit=r.ReadBoolean(); flight=r.ReadSingle(); momentum=r.ReadSingle(); bellSwing=r.ReadSingle(); recoil=r.ReadSingle();
        crouch=r.ReadSingle(); thrust=r.ReadSingle(); lift=r.ReadSingle(); mouth=r.ReadSingle();
        pitch=r.ReadSingle(); tip=r.ReadSingle(); rocking=r.ReadSingle(); brace=r.ReadSingle();
        drawBack=r.ReadSingle(); breathe=r.ReadSingle(); raised=r.ReadSingle(); coil=r.ReadSingle();
        spread=r.ReadSingle();
    }
}
