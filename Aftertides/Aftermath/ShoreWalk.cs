using System;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

// A packet cannot supply any of these observations. The host measures the player's
// motion and looks up real tiles and people only when a page actually needs them.
// No virtual lanes, item consumption, NPC spawning or edits to the destination.
internal struct ShoreView
{
    internal Vector2 P, V, Near, Water, Extra, Half;
    internal int Face, Person, Glare, Marks;
    internal bool Ground, Wet, Submerged, Cart, Backed, Missing;
}

internal enum ShoreBeat : byte
{
    None, Open, Step, Win, Fold, Wear, Refused, Away, Wait, Need, Space, Dry, Face,
    Lost, Douse, Early, Late, Retry, Hot, Cold, Brake, Pair, Pattern, Again,
    Center, Narrow, Far, Break, Turn, Note, Recall, Mark, Here, Back, First,
    Widen, Mist, Discarded, Changed
}

// The journey is private and short-lived. Only the world plate earned at the end
// is permanent. X/Y are world pixels, not mouse coordinates or tile array indices.
internal sealed partial class ShoreWalk
{
    internal int Page = -1, Step, Age, Seed, Count, Other, Bits;
    internal float Amount, Extra;
    internal Vector2 A, B, C, Last, Secret;
    internal bool Paused;
    internal bool AtSea => Page >= 0 && !Paused;
    internal static bool Found(Vector2 p) => p.X > 0 && p.Y > 0;
    internal static bool Close(Vector2 a, Vector2 b, float r) => Vector2.DistanceSquared(a,b) <= r*r;
    internal static int Tiles(float d) => (int)Ceiling(Abs(d)/16f);
    internal static float Ease(float x) { float u = Math.Clamp(x,0,1); return u*u*(3-2*u); }
    internal void Set(int i, int seed, Vector2 p)
    {
        Page=i; Seed=seed&255; Step=Age=Count=Other=Bits=0; Amount=Extra=0;
        A=B=C=Secret=Vector2.Zero; Last=p; Paused=false;
    }
    ShoreBeat StepTo(int s, ShoreBeat response=ShoreBeat.Step)
    {
        Step=s; Age=0;
        return response;
    }
    internal ShoreBeat Again(Vector2 p, ShoreBeat cause)
    {
        Set(Page,Seed,p);
        return cause;
    }
    internal ShoreBeat Tap(in ShoreView v)
    {
        if(!AtSea)return ShoreBeat.Refused;
        if(v.Missing)return Again(v.P,ShoreBeat.Changed);
        if(Step>0 && NeedsPath && !Close(v.P,Last,216))return Again(v.P,ShoreBeat.Break);
        return Page switch {
            0=>Release(v),      1=>Bridge(v),      2=>String(v),       3=>Fire(v),       4=>Temper(v),
            5=>Snow(v),         6=>Train(v),       7=>Graft(v),        8=>Print(v),      9=>Letter(v),
            10=>DrawRay(v),      11=>Visit(v),      12=>Race(v),        13=>Play(v),      14=>Dance(v),
            15=>Lantern(v),     16=>Survey(v),     17=>Beam(v),        18=>Turn(v),      19=>Return(v),
            _=>ShoreBeat.Refused
        };
    }
    bool NeedsPath => Page is 2 or 4 or 5 or 6 or 9 or 10 or 12 or 14 or 15 or 17;
    internal ShoreBeat Advance(in ShoreView v)
    {
        if(!AtSea)return ShoreBeat.None;
        var delta=v.P-Last;
        Last=v.P;
        if(Step>0 && NeedsPath && delta.LengthSquared()>216*216) return Again(v.P,ShoreBeat.Break);
        // Only short loops use Age. Preserve the rhythm after long AFK periods.
        Age=Age>=3600000?1800000:Age+1;
        switch(Page) {
            case 2 when Step==1:
                // Keep one tile of grace for a stair or network correction.
                // Landing seven tiles away after a hover is not a run-up.
                if(v.Ground && Abs(delta.Y)<17)Amount=Min(112,Amount+Min(Abs(delta.X),24));
                if(v.Ground && Amount>=96 && Abs(v.P.X-A.X)>=112){B=v.P;return StepTo(2);}
                break;
            case 2 when Step==2:
                if(v.Ground)B=v.P;
                break;
            case 4 when Step==1:
                Amount=Math.Max(0,Amount-Min(delta.Length(),32)*.25f);
                if(Amount<=0)return Again(v.P,ShoreBeat.Cold);
                break;
            case 5 when Step>0 && v.Ground:
                Amount=Min(SnowSpan,Amount+Min(Abs(delta.X),32));
                break;
            case 6 when Step>0:
                if(!v.Cart)return Again(v.P,ShoreBeat.Break);
                if(Step==1 && Abs(v.P.X-A.X)>=448){B=v.P;return StepTo(2);}
                break;
            case 9 when Step==2 && Age>396:
                return StepTo(1,ShoreBeat.Late);

            case 12 when Step==1 && Age>3600:return Again(v.P,ShoreBeat.Late);
            case 12 when Step==3 && Age>Count+67:return StepTo(2,ShoreBeat.Late);
            case 13 when Step==1 && Age>=Briefing: return StepTo(2);
            case 14 when Step>0: return Coil(v.P-delta,v.P);
            case 15 when Step==3: return Shadow(v);
        }
        return ShoreBeat.None;
    }

    // 01. Let the crab go. The reply is deliberate: no spam on the first wave.
    internal bool CrabBeat => Age%132 is >=56 and <=117;
    ShoreBeat Release(in ShoreView v)
    {
        if(Step==0){
            if(!Found(v.Water))return ShoreBeat.Need;
            A=v.Water;
            return StepTo(1);
        }
        if(v.Wet || !v.Ground || Abs(v.P.X-A.X)<64)return ShoreBeat.Dry;
        if(!Close(v.P,A,380))return ShoreBeat.Far;
        if((A.X-v.P.X)*v.Face<=0)return ShoreBeat.Face;
        if(!CrabBeat)return ShoreBeat.Wait;
        return Step==1?StepTo(2):ShoreBeat.Win;
    }

    // 02. The builder chooses the bank, orientation and span. A moved torch
    // cannot stand in for three; all three fixtures must still be lit together.
    ShoreBeat Bridge(in ShoreView v)
    {
        if(!Found(v.Near))return ShoreBeat.Need;
        if(Step==0){A=v.Near;return StepTo(1);}
        if(Step==1) {
            if(Abs(v.Near.X-A.X)<64 || v.Near.Y>A.Y-32)return ShoreBeat.Space;
            B=v.Near;return StepTo(2);
        }
        if((v.Near.X-B.X)*Math.Sign(B.X-A.X)<64 || v.Near.Y<B.Y+32)return ShoreBeat.Space;
        C=v.Near;
        return ShoreBeat.Win;
    }

    // 03. A vanilla jump is enough; measuring from the last actual footing
    // avoids granting flight by descending a cliff or by starting in mid-air.
    ShoreBeat String(in ShoreView v)
    {
        if(Step==0) {
            if(!v.Ground)return ShoreBeat.Dry;
            A=v.P;
            return StepTo(1);
        }
        if(Step==1)return ShoreBeat.Widen;
        if(Step==2){
            if(v.Ground || B.Y-v.P.Y<40)return ShoreBeat.Early;
            C=v.P;
            return StepTo(3);
        }
        return v.Ground ? ShoreBeat.Win:ShoreBeat.Dry;
    }

    // 04. The glaze must be signed once on the way up and once on cooling.
    // Missing a band lets the same kiln cycle again without losing the blank.
    internal int Kiln => Age%300<=150?Age%300:300-Age%300;
    internal bool FireNow=>Step==2?Age%300 is >=79 and <=137:Age%300 is >=193 and <=252;
    ShoreBeat Fire(in ShoreView v)
    {
        if(Step<2){
            if(!Found(v.Near))return ShoreBeat.Need;
            if(Step==0){A=v.Near;return StepTo(1);}
            B=v.Near;return StepTo(2);
        }
        if(!Close(v.P,B,78))return ShoreBeat.Back;
        if(!FireNow)return ShoreBeat.Wait;
        if(Step==2){Step=3;return ShoreBeat.Step;}
        return ShoreBeat.Win;
    }

    // 05. Cooling is a function of distance carried, not the world clock.
    // A small house works: walk a circuit, then quench in an actual pool.
    ShoreBeat Temper(in ShoreView v)
    {
        if(Step==0){
            if(!Found(v.Near))return ShoreBeat.Need;
            A=v.Near;Amount=100;
            return StepTo(1);
        }
        if(Amount<35 && Found(v.Near)){Amount=100;A=v.Near;return ShoreBeat.Step;}
        if(!Found(v.Water))return Amount<35?ShoreBeat.Cold:ShoreBeat.Need;
        if(Amount>65)return ShoreBeat.Hot;
        if(Amount<35)return ShoreBeat.Cold;
        B=v.Water;return ShoreBeat.Win;
    }

    // 06. A three-tier snow fawn. Roll the ball on the ground, not by hovering.
    internal int SnowSpan=>Step==1?160:Step==2?112:64;
    ShoreBeat Snow(in ShoreView v)
    {
        if(Step==0){
            if(!Found(v.Near)||!v.Ground)return ShoreBeat.Need;
            A=v.P;C=v.Near;return StepTo(1);
        }
        if(Amount<SnowSpan)return ShoreBeat.Widen;
        if(!Close(v.P,A,54))return ShoreBeat.Back;
        Amount=0;
        return Step==3?ShoreBeat.Win:StepTo(Step+1);
    }

    // 07. Ring the conductor's bell on a moving cart; only the return is slow.
    ShoreBeat Train(in ShoreView v)
    {
        if(!v.Cart)return ShoreBeat.Need;
        if(Step==0){A=v.P;return StepTo(1);}
        if(Step==1)return ShoreBeat.Widen;
        if(Step==2){
            if(Abs(v.P.X-A.X)<400 || Abs(v.V.X)<2)return ShoreBeat.Widen;
            B=v.P;return StepTo(3);
        }
        if(!Close(v.P,A,80))return ShoreBeat.Back;
        return Abs(v.V.X)>2.6f?ShoreBeat.Brake:ShoreBeat.Win;
    }

    // 08. Two living trunks must bracket a real bed. The bed may be planted.
    ShoreBeat Graft(in ShoreView v)
    {
        if(Step==0) {
            if(!Found(v.Near))return ShoreBeat.Need;
            A=v.Near;return StepTo(1);
        }
        if(Step==1) {
            if(!Found(v.Near))return ShoreBeat.Need;
            if(Abs(v.Near.X-A.X) is <128 or >512 || Abs(v.Near.Y-A.Y)>192)return ShoreBeat.Space;
            B=v.Near;return StepTo(2);
        }
        if(!Found(v.Near))return ShoreBeat.Need;
        if(Abs(v.Near.X-(A.X+B.X)*.5f)>40 || Abs(v.Near.Y-(A.Y+B.Y)*.5f)>192)return ShoreBeat.Center;
        C=v.Near;
        return ShoreBeat.Win;
    }

    // 09. A portable camera obscura: the two light paths come from the real
    // tile map; a roof, a hollow tree or a hand-built canopy can make the cut.
    ShoreBeat Print(in ShoreView v)
    {
        if(Step==0) {
            if(v.Glare!=0)return ShoreBeat.Space;
            A=v.P;return StepTo(1);
        }
        if(v.Glare is not (1 or 2))return ShoreBeat.Narrow;
        if((Bits&v.Glare)!=0)return ShoreBeat.Again;
        Bits|=v.Glare;
        if(Bits==3)return ShoreBeat.Win;
        B=v.P;return StepTo(2);
    }

    // 10. A signed, drifting paper plane returns to the exact take-off point.
    internal Vector2 Plane=>PlaneAt(Age);
    internal Vector2 PlaneAt(int age){
        float u=Math.Clamp(age/420f,0,1);
        return Vector2.Lerp(B,A,u)+new Vector2(115*Sin(u*3*PI)*(Seed%2==0?1:-1),-20*Sin(PI*u));
    }
    ShoreBeat Letter(in ShoreView v)
    {
        if(Step==0){
            if(!v.Ground)return ShoreBeat.Dry;
            A=v.P;return StepTo(1);
        }
        if(Step==1){
            if(A.Y-v.P.Y<320||Abs(v.P.X-A.X)>240)return ShoreBeat.Space;
            B=v.P;return StepTo(2);
        }
        if(Age<120)return ShoreBeat.Early;
        if(Age>396)return StepTo(1,ShoreBeat.Late);
        return Close(v.P,Plane,60)&&!v.Ground ? ShoreBeat.Win:ShoreBeat.Here;
    }
}
