using System;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

internal sealed partial class Maestro
{
    const int Canon=7, Counterpoint=8;
    // The final movement first drives long runners back with the claws.
    // A stopped cannon removes the partner from the next exchange.
    int AfterCannon=>Form switch {
        1=>Canon, 2 when !Countered && (Running || Flying)=>Press,
        2=>Counterpoint, _=>Answer
    };
    int Measures=>Act==Canon?3:4;
    int Metre=>Act==Canon?74:62;
    int Bar=>Math.Clamp((Time-5)/Metre,0,Measures-1);
    int LeadHand=>(Bar%2==0?1:-1)*Hand;
    int Downstroke=>43+Metre*Bar;

    void Antiphon()
    {
        int side=LeadHand, t=Time-Downstroke;
        // The baton gives both the side and the height. He crosses
        // above the opening while the ranks play from fixed sockets.
        bool high=(Bar+round)%2==0;
        if(t<1) {
            Look();
            float x=Act==Canon?-side*304:side*182;
            GlideAt(X(x,high?-224:-94),48,.26f);
            Prime(Ease(Downstroke-38,Downstroke-7));
        } else if(t==1)Speed=X(side*6,-7);
        else if(t<14)Brake(.8f);
        else GlideAt(X(side*91,-253),46,.23f);
        if(t==-38) {
            stream=Course;
            gate=Estimate(58,727,.62f);
            float floor=StormMath.FloorAt(gate.X,Target.Bottom.Y-23,22,417);
            gate.Y+=high?-105:46;
            if(float.IsFinite(floor))gate.Y=Min(gate.Y,floor-(high?179:49));
            Commit(gate);
            // A silent pipe is a physical gap. Both banks use the same
            // centre, leaving a common passage even on their overlap.
            for(int lane=-4;lane<=4;lane++) {
                if(lane==0 || Countered && Abs(lane)==1)continue;
                int bank=Act==Canon?side:lane<0?side:-side;
                if(Countered && bank!=side)continue;
                var at=gate+X(bank*437,lane*103);
                if(float.IsFinite(floor) && at.Y>floor+26)continue;
                WindChest.Dock(Lord,at,X(-bank*(17+Mode),0),
                    38+(bank==side?0:13),2,lane,bank);
            }
            // When the conductor lifts two hands the second voice
            // blocks one shoulder, never the height marked by the rest.
            if(!Countered) {
                int other=-side;
                var socket=gate+X(other*432,high?219:-219);
                if(high && float.IsFinite(floor) && socket.Y>floor+92)socket.Y=gate.Y-219;
                ChoirBank.Raise(Lord,socket,other,51,true);
            }
            StormStage.Play("Stormtide/OpenCase",C,.74f);
            Sync();
        }
        if(Bar==Measures-1 && t>=45) {
            Open(Countered?1.66f:1.27f);
            if(t>=78) {
                if(Countered)Begin(Reprise());
                else if(Act==Canon)Begin(Running?Press:Answer);
                else Begin(Flying?Full:Answer);
            }
        }
    }

    void CueBank()
    {
        int t=Time-Downstroke;
        if(t!=0 && (Countered || t!=13))return;
        int side=t==0?LeadHand:-LeadHand;
        var at=StickTip(side,C+Speed);
        StormStage.Hit("Stormtide/Carillon",t==0?"Stormtide/Stroke":"Stormtide/PressKey",
            at,UnitVector(gate-at),1.11f,t==0?1.48f:.63f,.7f);
    }
}
