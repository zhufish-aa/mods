using System;
using Microsoft.Xna.Framework;
using static System.MathF;
namespace Aftertides;

public abstract partial class TideLord
{
    // A natural world contact, not a tile manufactured by the encounter.
    // Solid and sloped ground, platform drop-through and the gravity timer
    // belong to GroundPace. The only authored flight is the charge itself.
    float hoofDistance;
    int hoofThaw=99,hoofTurn=-1,hoofAttack=-1;
    bool hoofVault,hoofAir,hoofPress,hoofSalvo;
    Vector2 hoofStrike;

    void HartStep(HighTime m,HighRun arc)
    {
        int t=m.Age,c=m.Climax,s=m.Flow;
        if(hoofThaw<99)hoofThaw++;
        if(t==0){
            hoofVault=hoofAir=hoofSalvo=false;
            hoofAttack=-1;hoofTurn=-1;
        }
        hoofPress=false;
        if(arc.Exists&&t>=arc.First&&t<arc.End){
            if(t==arc.First){
                // Commit on this particular patch of snow. Preserve a
                // possible runway even if the hero is over a ravine.
                float centre=P.X+Math.Clamp(V.X*12,-131,131);
                float budget=(arc.Go-arc.First-7)*9.3f;
                float stride=Math.Clamp(centre+arc.From.X-C.X,-budget,budget);
                Trace(X(C.X+stride-arc.From.X,C.Y-arc.From.Y));
            }
            if(t<arc.Go){
                var bank=Mark+arc.From;
                int left=arc.Go-t;
                GroundWalk(bank.X,m.Late?14:12,1.39f,7);
                // A broken ledge may lie under an already announced
                // launch. The last short pickup honours the fixed target.
                if(left<=7&&Vector2.DistanceSquared(C,bank)>6*6){
                    Dock(bank,left);
                    Grounded=false;GroundImpact=0;
                }else if(left<=7)hoofPress=true;
            }else{
                hoofAir=true;
                Grounded=false;GroundImpact=0;
                Traverse(Mark+arc.At(arc.Step(t)/(float)arc.Count),t==arc.Go,arc.Sign);
            }
        }else{
            if(hoofAir){
                hoofAir=false;
                NPC.velocity.Y=Math.Clamp(NPC.velocity.Y,3,15);
                NPC.velocity.X*=.63f;
            }
            float pace=m.Late?10.8f:8.7f;
            float x=P.X+Math.Clamp(V.X*11,-95,95);
            if(m.Act==3){
                int strike=t<=c+17?c:m.Q(31);
                float height=m.Late?12:11;
                int step=strike-(HeelFlight(height)-11);
                int foot=takeoffSign(t,c,s);
                if(t>=step-9&&t<step)hoofPress=true;
                if(!hoofVault&&t==step&&Grounded){
                    hoofVault=true;hoofAttack=strike;
                    Trace(X(C.X+Math.Clamp(x-C.X,-pace*34,pace*34),C.Y));
                    GroundLeap(height);
                }
                if(hoofVault){
                    x=Mark.X;
                    if(t==hoofAttack)NPC.velocity.Y=18.6f;
                    pace+=1.9f;
                }else x-=foot*158;
            }else if(m.Act==1){
                // Follow the chosen hoofprint, then cross through to the
                // far side as the antler catches the player's answer.
                if(t<=m.AnswerBy){
                    x=StepReply.Origin.X-137*s;
                    if(t>m.AnswerBy-10)hoofPress=true;
                }else x+=s*(StepReply.Won?241:108);
            }else{
                int hand=m.Act==2?-s:s;
                x+=hand*((t&127)<69?174:-118);
            }
            if(m.Open){x=P.X+Math.Sign(C.X-P.X)*117;pace=5.2f;}
            GroundWalk(x,hoofPress?3.7f:pace,.79f,8.9f);
            if(hoofVault&&t>=hoofAttack&&!m.Open){
                if(GroundImpact>4||!Grounded&&NPC.velocity.Y>5)Run();
            }
            // A roof or a taller block can end a leap early. Only
            // swept collision is allowed to create a fracture.
            if(hoofVault&&(Grounded||t>hoofAttack+22))hoofVault=false;
        }
        if(Grounded)hoofDistance=(hoofDistance+Abs(NPC.velocity.X))%103.2f;
        if(GroundImpact>3.2f){
            hoofStrike=C+NPC.velocity+X(0,NPC.height*.5f);
            hoofThaw=0;
            hoofSalvo=m.Act==3&&t>=hoofAttack-8&&hoofAttack>=0&&t<hoofAttack+22&&GroundImpact>5;
            if(hoofSalvo&&hoofTurn!=hoofAttack){
                hoofTurn=hoofAttack;
                if(Authority)BreakRime(m,hoofStrike);
            }
            if(!Terraria.Main.dedServ)RimeBeat(hoofStrike,hoofSalvo);
        }
        static int takeoffSign(int when,int first,int side)=>when<=first+17?side:-side;
    }

    partial void RimeBeat(Vector2 sole,bool strike);

    void BreakRime(HighTime m,Vector2 sole)
    {
        // Two jagged fractures run outward from the actual collision.
        // Their tips are individual, delayed, damaging forked ice.
        int n=m.Late?9:7;
        for(int i=0;i<n;i++){
            for(int side=-1;side<=1;side+=2){
                int warning=27+3*i+(side==m.Flow?0:4);
                float u=i/(n-1f);
                var heel=sole+X(side*(26+507*u),-4-9*Sin(u*11));
                var barb=X(side*(89-128*u),-173-96*Sin(PI*u)-43*Cos(u*9));
                ScoreShot(m,heel,barb,(i&1)==0?Figure.Fork:Figure.Backtine,
                    m.Age+warning,warning,43,.98f);
            }
        }
    }
}
