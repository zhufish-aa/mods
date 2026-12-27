using System;
using Terraria;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;

public sealed partial class Studio
{
    partial void BranchTrial(int serial)
    {
        if(serial==8) { Gaps(); Grove(); ShoeTrial(); }
        else SunTrial(serial);
    }
    partial void SunTrial(int serial);
    static void SeedSteps(NPC boss,int way,int wait,ref int walk,ref bool jump)
    {
        int act=State(boss,"MoveIndex"),t=State(boss,"Frame");
        int side=Math.Sign(boss.Center.X-sailor.Center.X);
        bool late=boss.ai[1]>0;
        if(act==1) {
            if(t<(way==3?44:wait))return;
            if(Math.Abs(way)==1) {
                float d=boss.ai[2]+way*105-sailor.Center.X;
                float intent=d-sailor.velocity.X*4.5f;
                if(Math.Abs(intent)>6 && Math.Abs(d)>5)walk=Math.Sign(intent);
            }
            if(way==2 && t>=(late?84:94) && t<(late?129:139))jump=true;
            if(way==3) {
                int lift=(late?119:127)+(wait>=80?wait-100:3);
                if(t<lift) {
                    float gap=boss.ai[2]+side*51-sailor.Center.X;
                    if(Math.Abs(gap)>5)walk=Math.Sign(gap-sailor.velocity.X*4.5f);
                }
                if(t>=lift && t<lift+42)jump=true;
                if(t>lift+3 && t<lift+36)walk=side;
            }
        }
        if(act==2) {
            jump=t>=(late?20:31) && t<(late?46:60);
            if(t>=23 && t<=42)walk=side;
        }
        if(act==3) {
            if(t>=12 && t<=47)walk=-side;
            if(t>=30 && t<=54)jump=true;
        }
        if(act==4) {
            if(t>=34 && t<79)walk=side;
            if(t>=40 && t<92)jump=true;
        }
    }
    void Gaps()
    {
        foreach(int side in new[]{1,-1}) foreach(int phase in new[]{0,1}) {
            int best=0,narrow=0,first=-1,last=-1;
            for(int p=-6;p<=35;p++) {
                var boss=FightAt(8,side,phase);
                for(int t=0;t<312;t++) {
                    bool jump=false;int walk=0;
                    SeedSteps(boss,3,100+p,ref walk,ref jump);
                    Keys(walk,jump);
                    AdvanceCast(true);
                    Bounds();
                    if(State(boss,"MoveIndex")==2)break;
                }
                if(hurt.Count==0) {
                    narrow++;
                    if(narrow>best) { first=p-narrow+1;last=p;best=narrow; }
                }else narrow=0;
            }
            Log($"Seed gap {side} P{phase} first {first} last {last} streak {best}");
            Check(best>=9,"jump between the root and fan too tight");
        }
    }
    void ShoeTrial()
    {
        foreach(int shoe in new[]{0,ItemID.HermesBoots,ItemID.LightningBoots})
        foreach(int phase in new[]{0,1})foreach(int side in new[]{1,-1}) {
            int planted=0,escape=0;
            float top=0;
            foreach(int way in new[]{1,3})foreach(int delay in new[]{0,3,6}) {
                var n=FightAt(8,side,phase);
                sailor.armor[3]=shoe==0 ? new Item() : new Item(shoe);
                int opened=0;
                for(int t=0;t<320;t++) {
                    int walk=0;bool jump=false;
                    SeedSteps(n,way,way==1?59+delay:100+delay,ref walk,ref jump);
                    Keys(walk,jump);
                    AdvanceCast(true); Bounds();
                    top=Math.Max(top,Math.Abs(sailor.velocity.X));
                    if(Exposure(n)>1.49f)opened++;
                    if(State(n,"MoveIndex")==2)break;
                }
                if(way==1 && opened>=50 && hurt.Count==0)planted++;
                if(way==3 && opened==0 && hurt.Count==0)escape++;
            }
            Log($"Footwear {shoe} side {side} P{phase} grafted {planted}/3 threaded {escape}/3 speed {top:F2}");
            Check(planted>0 && escape>0,"no clean option in this footwear");
        }
    }
    void Grove()
    {
        foreach(int direction in new[]{-1,1})foreach(int phase in new[]{0,1})
        foreach(int way in new[]{0,1,-1,2,3})
        foreach(int start in Math.Abs(way)==1 ? new[]{36,45,51,57,59,62,66,68,72,79}:new[]{43}) {
            var n=FightAt(8,direction,phase);
            int planted=0,opening=0,kernels=0,spear=0,thorns=0,punch=0,barrage=0,losses=0;
            for(int t=0;t<748;t++) {
                int run=0;bool jump=false;
                SeedSteps(n,way,start,ref run,ref jump);
                Keys(run,jump);
                sailor.statLife=sailor.statLifeMax2;
                AdvanceCast(true);
                Bounds();
                int act=State(n,"MoveIndex");
                bool next=act==1 && State(n,"Count")>1;
                if(next && State(n,"Frame")>=9)break;
                if(act==1 && !next)losses=hurt.Count;
                if(Exposure(n)>1.48f)opening++;
                foreach(var p in T.ActiveProjectiles) {
                    if(p.ModProjectile is BriarStand && p.ai[1] is 1 or -1 && p.ai[2]==-5)planted++;
                    if(p.ai[2]!=0)continue;
                    if(p.ModProjectile is BriarStand) {
                        if(act==1 && !next && p.ModProjectile.CanDamage()!=false)spear++;
                        if(act==4 || next)thorns++;
                    }
                    if(p.ModProjectile is StormRound) { if(act==1)kernels++; else barrage++; }
                    if(p.ModProjectile is StormLimb)punch++;
                }
            }
            Log($"Grove {direction} P{phase} way {way} t{start} buds {planted} pruned {5-spear} open {opening} fan {kernels} beat {punch} thorns {thorns} seeds {barrage} sown hits {losses}");
            if(Math.Abs(way)==1 && start<=59)Check(losses==0 && opening>=52,"reached bud at landing");
            if(way==3)Check(losses==0 && opening==0,"could not thread the gap without tending");
            if(way==0)Check(losses>0,"centre seam is harmless");
            Check(planted==2,"lost a bud");
            Check(opening>0 ? spear==4 && kernels==0 && opening>=52 : spear==5 && kernels==5+phase*2,"pod ownership");
            Check(thorns==6+2*phase && punch==2+phase && barrage==9+phase*4,"missing blow");
        }
    }
}
