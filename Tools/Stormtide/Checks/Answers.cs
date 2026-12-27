using System;
using Terraria;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    void TestSentinels()
    {
        foreach(int face in new[]{-1,1}) foreach(int phase in new[]{0,1})
        foreach(int time in new[]{28,56,70}) foreach(int choice in new[]{0,1,2,3}) {
            var n=FightAt(4,face,phase);
            int strikes=0,pelts=0,weak=0,teeth=0,turned=0,attacks=0;
            int expected=choice==0?0:choice==3?2:1;
            for(int t=0;t<660;t++) {
                Keys(0,false);
                sailor.statLife=sailor.statLifeMax2;
                AdvanceCast(true); Bounds();
                int count=State(n,"Count");
                if(count==1) turned+=Shatter(4,choice,time);
                var score=Fight(n);
                if((float)TypeOf("StormFight").GetProperty("Exposure",All).GetValue(score)>1.47f)weak++;
                foreach(var unit in T.ActiveNPCs) if(unit.ModNPC is KilnGuardian && unit.ai[1]==1)attacks++;
                foreach(var shot in T.ActiveProjectiles) if (shot.ai[2]==0) {
                    if(shot.ModProjectile is StormLimb)strikes++;
                    if(shot.ModProjectile is StormRound&&count==1)pelts++;
                    if(shot.ModProjectile is KilnTooth)teeth++;
                }
                if(count==4)break;
            }
            Log($"Guards phase {phase} direction {face} flag {choice} timing {time} summoned {attacks} turns {turned} paws {strikes} pellets {pelts} opened {weak} teeth {teeth}");
            Check(attacks==2 && turned==expected && strikes==2-expected && pelts==2-expected,"guard contact survived reversal");
            Check(expected==0?weak==0:weak>=40,"counter opening");
            Check(teeth==5+phase,"incomplete press");
        }
    }
}
