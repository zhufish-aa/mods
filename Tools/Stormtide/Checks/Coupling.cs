using System;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using Microsoft.Xna.Framework;
using T=Terraria.Main;
namespace HarbourCheck;
public sealed partial class Studio
{
    partial void DeepTrial(int serial)
    {
        if(serial==7) Coupling();
        else BranchTrial(serial);
    }
    partial void BranchTrial(int serial);
    void Rope(NPC n,int choice,ref int move,ref bool jump)
    {
        int aim=Math.Sign(n.Center.X-sailor.Center.X);
        int t=State(n,"Frame"),act=State(n,"MoveIndex");
        if(act==1) {
            jump= t is >=53 and <80 || choice==0 && t is >=128 and <163;
        }
        if(act==2) {
            if(t>=23 && t<=51)move=aim;
            jump=t is >=39 and <69 or >=96 and <122;
        }
        if(act==3) {
            if(t>=30 && t<92)move=aim;
            jump=t is >=75 and <100;
        }
        if(act==4) {
            jump=t is >=37 and <65;
            if(t>21 && t<49)move=aim;
        }
    }
    int lineHits;
    void FireLine(NPC n,int tick)
    {
        var before=T.netMode;
        try {
            T.netMode=NetmodeID.SinglePlayer;
            if(tick==0)lineHits=0;
            NPC target=null;
            foreach(var actor in T.ActiveNPCs)if(actor.ModNPC is ClutchBlock && !actor.dontTakeDamage)target=actor;
            if(target!=null && (int)target.ai[1] is 3 or 29) {
                var delta=target.Center-sailor.MountedCenter;
                var aim=delta+target.velocity*(4+delta.Length()/24f)-sailor.velocity*4;
                Fire(ModContent.ItemType<RainHarpoon>(),aim.SafeNormalize(Vector2.UnitY));
                Log($"Trigger at {tick} lock {target.ai[1]} range {delta.Length():F1} HP {target.life}");
            }
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is ShoulderGun)q.Update(q.whoAmI);
            foreach(var q in T.ActiveProjectiles)if(q.ModProjectile is DeckRound) {
                int old=target?.life??0;
                q.Update(q.whoAmI);
                if(target!=null && target.life<old) {
                    ++lineHits;
                    Log($"Harpoon hit {tick} left {target.life} active {target.active}");
                }
            }
        } finally {T.netMode=before;}
    }
    void Harpoon()
    {
        foreach(int s in new[]{1,-1})foreach(int phase in new[]{0,1}) {
            var n=FightAt(7,s,phase);
            int opens=0;
            for(int t=0;t<412;t++) {
                bool jump=false;int step=0;
                Rope(n,3,ref step,ref jump);
                Keys(step,jump);
                AdvanceCast(true);
                FireLine(n,t);
                Bounds();
                if(Exposure(n)>1.5f)opens++;
                if(State(n,"Count")>1)break;
            }
            Log($"Winch side {s} phase {phase} player fire: hits {lineHits} open {opens}");
            Check(lineHits>0 && opens>=60,"two real harpoons did not stop the hull");
        }
    }
    void Coupling()
    {
        Harpoon();
        foreach(int s in new[]{-1,1})foreach(int phase in new[]{0,1}) {
            foreach(int stop in new[]{0,1,19,phase==0?68:57}) {
                var n=FightAt(7,s,phase);
                int unlocked=0,opens=0,spikes=0,shells=0,delays=0,charges=0,clutch=0;
                float gap=0,vertical=0;
                for(int t=0;t<860;t++) {
                    int move=0;bool jump=false;
                    Rope(n,stop,ref move,ref jump);
                    Keys(move,jump);
                    sailor.statLife=sailor.statLifeMax2;
                    AdvanceCast(true); Bounds();
                    int act=State(n,"MoveIndex");
                    if(act==1 && State(n,"Count")!=1)break;
                    if(Exposure(n)>1.5f)opens++;
                    foreach(var unit in T.ActiveNPCs)if(unit.ModNPC is ClutchBlock && !unit.dontTakeDamage) {
                        clutch++;
                        var d=unit.Center-sailor.Center;
                        gap=Math.Max(gap,Math.Abs(d.X));
                        vertical=Math.Max(vertical,Math.Abs(d.Y));
                        if(clutch==1 && stop!=1) {
                            int old=unit.life;
                            Strike(unit,1);
                            Check(unit.life==old-1 && unit.active,"light touch destroyed the cable");
                        }
                    }
                    if(stop!=0)unlocked+=Shatter(7,3,stop);
                    foreach(var shot in T.ActiveProjectiles) {
                        if(shot.ModProjectile is BrassCharge) {
                            if(shot.ai[2]<0) delays++;
                            if(shot.ai[2]==0) charges++;
                        }
                        if(shot.ai[2]!=0)continue;
                        if(shot.ModProjectile is StormLimb && act==1)spikes++;
                        if(shot.ModProjectile is StormRound && act==2)shells++;
                    }
                }
                Log($"Cable {s} P{phase} cut {stop} frames {clutch} dx {gap:F0} dy {vertical:F0} ram {spikes} open {opens} volleys {shells} charges {charges} warning {delays}");
                Check(clutch==(stop==0?phase==0?68:57:stop),"release window");
                Check(gap<=117,"unreachable clutch");
                Check(stop==0 ? unlocked==0 && opens==0 && spikes==2:unlocked==1 && opens>=60 && spikes==1,"cut did not abort haul");
                Check(shells==(phase==0?6:8),"missing artillery pass");
                Check(delays>122 && charges==3+phase,"unwarned depth charge");
            }
        }
    }
}
