using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    partial void Validate(string mode)
    {
        if(mode=="motion") {
            if(ReadNum("TEMPO",0)!=0)Tempo();
            else foreach(var id in Actors) Trial(id);
            return;
        }
        Audit(mode);
    }
    partial void Audit(string mode);
    void Trial(int id)
    {
        switch(id) {
            case 2: TestLanterns(); GiveWay(); break;
            case 4: TestSentinels(); break;
            default: TestOther(id); break;
        }
    }
    partial void TestOther(int id);

    // Strike the live escort through Terraria. A direct hit isolates the
    // branch from projectile travel time. Never set AI bits on the boss.
    static void Strike(NPC n,int power)
    {
        Check(!n.dontTakeDamage && n.active && n.chaseable,"escort closed");
        n.StrikeNPC(new NPC.HitInfo {Damage=power,Knockback=0,HitDirection=1,Crit=false});
    }
    int Shatter(int id,int mask,int frame=54)
    {
        if (mask==0) return 0;
        int count=0;
        foreach(var n in T.ActiveNPCs) {
            if(n.ModNPC is not StormEscort || n.dontTakeDamage || n.ai[1]!=frame) continue;
            int side=(int)typeof(StormEscort).GetProperty("Place",All).GetValue(n.ModNPC);
            if ((mask & (side<0 ? 1:2))==0) continue;
            Strike(n,n.lifeMax+80);
            if(n.ModNPC is KilnGuardian)
                Check(n.active && n.dontTakeDamage && n.life==1,"lion did not turn");
            else Check(!n.active,"escort survived lethal hit");
            count++;
        }
        return count;
    }
    void TestLanterns()
    {
        foreach(int s in new[]{-1,1}) foreach(int p in new[]{0,1})
        foreach(int choice in new[]{0,1,2,3}) foreach(int time in new[]{8,40,77}) {
            int count=0,shots=0,rays=0,expected=choice==3?2:choice==0?0:1;
            float opening=1;
            var boss=FightAt(2,s,p);
            for(int t=0;t<330;t++) {
                Keys(0,false);
                AdvanceCast(true); Bounds();
                count+=Shatter(2,choice,time);
                foreach(var q in T.ActiveProjectiles) if (q.ai[2]==0) {
                    if(q.ModProjectile is StormRay) rays++;
                    if(q.ModProjectile is StormRound) shots++;
                }
                var score=Fight(boss);
                opening=Math.Max(opening,(float)TypeOf("StormFight").GetProperty("Exposure",All).GetValue(score));
                if(State(boss,"Count")>=2)break;
            }
            Log($"Lamps direction {s} phase {p} choice {choice} at {time} hits {hurt.Count} broken {count} rays {rays} shots {shots} max {opening}");
            Check(count==expected && rays==2-expected,"column did not match lamp");
            Check(shots==(p==0 ? 3-expected:4-2*expected),"reply not interrupted");
            Check(expected==0 || opening>=(expected==2?1.41f:1.25f),"weakness did not open");
        }
    }
}
