using Microsoft.Xna.Framework;
using System;
using Terraria;
using static System.MathF;

namespace Aftertides;
internal sealed partial class Windlass
{
    void Round(Vector2 start,Vector2 dir,float velocity,bool heavy=false)
    {
        StormRound.Fire(Lord,heavy?StormAmmo.Shell:StormAmmo.Ball,start,dir*velocity,
            heavy?11.5f:6.7f,118,heavy?1.22f:.95f);
    }
    void Volley()
    {
        // Load high for a solid shot. The barrel snubs down under
        // recoil, then opens a short buckshot pattern across the lane.
        int spacing=Phase==0?45:37;
        int t=Time-Salvo;
        int salvo=t<=8?0:t<=spacing+8?1:t<=spacing*2+8?2:3;
        int last=1+Phase;
        if(t<-24) {
            Look();
            Rudder(Lead(Running?22:6,158,.42f)+Local(-358,-136),Running?33:21);
            Train(P+X(0,-168));
        } else if(salvo<=last) {
            int local=t-spacing*salvo;
            bool heavy=salvo==0 || salvo==2;
            int set=salvo==0?-24:-19;
            if(Running && RunTo==Face) {
                Speed=Mix(Speed,X(V.X*(Abs(D.X)>370?1.69f:.92f),0),.23f);
                Tilt*=.73f;
            } else Park();
            if(local<=set) {
                Look(24);
                Train(P+(heavy?X(0,-146):X(0,43)));
            }
            if(local==set) {
                float speed=(heavy?15.4f:10.36f)+Mode*.68f+Phase*.74f;
                int windup=-set;
                float flight=Max(10,(Distance-89-Speed.X*Face*windup)/Max(speed-V.X*Face,5.8f));
                Commit(Lead(windup+flight,Running?555:224,.41f));
                Face=Mark.X>C.X?1:-1;
                StormStage.Play("Stormtide/Capstan",C,.68f);
            }
            if(local>=set && local<0) {
                Train(Mark,.31f);
                Prime(Ratio(set,-3,local));
                if(local==-11)StormStage.Play("Stormtide/Dog",Muzzle,.78f);
            }
            if(local==0) {
                var at=Muzzle;
                var d=Gun;
                if(heavy) {
                    StormStage.Hit("Stormtide/Lug","Stormtide/Howitzer",at,d,1.14f,3.1f);
                    Round(at,d,15.4f+Mode*.68f+Phase*.74f,true);
                } else {
                    StormStage.Hit("Stormtide/Scattershot","Stormtide/Grape",at,d,.95f,2.17f);
                    int qty=Phase==0?5:6;
                    for(int j=0;j<qty;j++) {
                        float f=j-.5f*(qty-1);
                        Round(at,d.RotatedBy(f*(.215f-.012f*Mode)),
                            10.36f+Mode*.68f+Phase*.74f-Abs(f)*.38f);
                    }
                }
                recoil=13;
                Speed=-d*(heavy?8.3f:5.4f);
                Tilt-=.12f;
                Sync();
            }
        } else {
            Park();
            if(Time>Salvo+spacing*last+25)Begin(Field);
        }
    }

    int Mines=>Phase==0?3:4;
    void Lay()
    {
        // The side planes spread, carrying the hull over the last stretch
        // of ground. Each charge keeps its release point and independent fuse.
        int start=Drop-18, finish=Drop+(Mines-1)*15;
        if(Time<start) {
            Look();
            Rudder(Lead(Running?22:5,177,.2f)+Local(-299,-214),26);
            Train(P);
        } else {
            if(Time==start) {
                Face=Hand=Side;
                Commit(Lead(Running?51:22,404,.19f));
                Seat=C;
                StormStage.Play("Stormtide/Stall",C,.66f);
                Sync();
            }
            helm+=(.73f-helm)*.17f;
            if(Time<=finish+4) {
                float mid=Time-Drop;
                float sign=mid/15-(Mines-1)*.5f;
                var goal=Mark+Local(sign*139,-215+12*Sin(Time*.16f));
                Rudder(goal,24);
                Prime(.91f);
                if(Time>=Drop && (Time-Drop)%15==0) {
                    int index=(Time-Drop)/15;
                    var position=Mark+Local(sign*139,17);
                    var floor=StormMath.FloorAt(position.X,position.Y,58,207);
                    if(float.IsFinite(floor))position.Y=floor-15;
                    if(Phase>0 && (index&1)>0)position.Y-=91;
                    var hatch=Keel;
                    BrassCharge.Drop(Lord,hatch,position,index,Phase);
                    StormStage.Play("Stormtide/Dog",hatch,.93f);
                    StormStage.Fx("Stormtide/Lanyard",hatch,PI*.5f,.53f);
                    recoil=6;
                }
            } else {
                Rudder(Mark+Local(362,-116),19);
                if(Time>=finish+46)Begin(Ram);
            }
        }
    }

    void Intercept()
    {
        int fire=Run-(skip==0?0:9);
        int t=Time-fire;
        if(t<-25) {
            Look();
            var behind=Running ? X(RunTo*261,-106):Local(-315,skip==0?-109:-187);
            Rudder(Lead(11,126,.31f)+behind,29.6f);
            helm*=.85f;
        } else if(t<0) {
            if(t==-25) {
                var p=Lead(Running?39:22,278,.21f);
                // If the target is on a platform, intercept with the keel
                // just above it. Fix this height with the aim, never with
                // the player's subsequent jump. The dive flares into a skid.
                float y=StormMath.FloorAt(p.X,p.Y,16,81);
                if(float.IsFinite(y) && y-C.Y>=55 && y-p.Y<67) {
                    shoal=y;
                    p.Y=y-57;
                }
                Face=p.X>=C.X?1:-1;
                Commit(p);
                StormStage.Play("Stormtide/Winch",Axle,.69f);
            }
            var d=Mark-C;
            float pitch=Math.Clamp(Atan2(d.Y,Abs(d.X)),-.71f,.67f);
            Tilt+=(pitch-Tilt)*.29f;
            helm*=.82f;
            Speed=Speed*.62f-UnitVector(d)*.74f;
            Prime(Ease(fire-25,fire-5));
            if(t==-9)StormStage.Play("Stormtide/Dog",Jet,.78f);
        } else {
            if(t==0) {
                Aim=UnitVector(Mark-C);
                Seat=C;
                float distance=(Mark-C).Length();
                transit=(int)Math.Clamp(Ceiling((distance+138)/(21+1.18f*Phase+.7f*Mode)),16,40);
                // Stop through the old lane, even after a sprint reversal.
                nose=C+Aim*Min(distance+138,transit*24);
                if(shoal>0)nose.Y=Min(shoal-51,nose.Y);
                StormStage.Hit("Stormtide/CoalDust","Stormtide/Turbine",Jet,-Aim,1.37f,2);
                StormLimb.Reach(Lord,2,transit,1.24f);
                Sync();
            }
            if(t<transit) {
                float u=(t+1f)/transit;
                float advance=u-.18f*Sin(Tau*u)/Tau;
                var goal=Mix(Seat,nose,advance);
                if(shoal>0) {
                    // Keep the prow out of the deck as the hull pitches.
                    float flare=Smooth(Ratio(.33f,.86f,advance));
                    goal.Y=MathHelper.Lerp(Seat.Y,nose.Y,advance+.28f*advance*(1-advance));
                    Tilt=Atan2(Aim.Y,Max(.15f,Abs(Aim.X)))*(1-flare)*.86f-.028f*flare;
                    if(t==(int)(transit*.76f))
                        StormStage.Fx("Stormtide/Lanyard",X(Prow.X,shoal-3),Local(-1,-.28f).ToRotation(),.51f);
                }
                Speed=goal-C;
                Arm();
            } else {
                if(t==transit) {
                    Speed*=.39f;
                    if(shoal>0) Speed=X(Speed.X,-1.32f);
                    StormStage.Hit("Stormtide/CoalDust","Stormtide/Stall",Prow,Aim,1.02f,1.65f);
                }
                Brake(.80f);
                Tilt*=.81f;
                Open(1.17f);
                if(t>=transit+19) {
                    if(Phase>0 && skip==0) {skip=1;Begin(Ram);}
                    else Begin(Haul);
                }
            }
        }
    }

    internal override bool Collides(Vector2 point,Vector2 half)
        => Touch && StormMath.Test(point,half,C-Speed,C,36);
    internal override bool Limb(int part,out Vector2 a,out Vector2 b,out float r)
    {
        a=b=C;r=0;
        if(part==1 && Act==Haul && cut==0 && Time>=Launch && Time<=Catch) {
            a=hook-Aim*37; b=hook; r=10;
            return true;
        }
        if(part==2 && (Act==Ram || Act==Haul && cut==0)) {
            a=C; b=Prow; r=19;
            return true;
        }
        return false;
    }
}
