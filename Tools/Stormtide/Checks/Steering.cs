using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;
public sealed partial class Studio
{
    partial void TestOther(int id)
    {
        if(id==1) Hop();
        else if(id==3) Lure();
        else Maneuver(id);
    }
    partial void Maneuver(int serial);

    void Hop()
    {
        foreach(int side in new[]{1,-1}) {
            for(int action=0;action<2;action++) {
                var n=FightAt(1,side,0);
                for(int t=0;t<174;t++) {
                    Keys(0,action>0 && t>=115 && t<129);
                    AdvanceCast(true);Bounds();
                }
                Log($"Toll side {side} jump {action} hits {hurt.Count}");
                Check(hurt.Count==1-action,"ordinary iron jump");
            }
        }
    }

    void GiveWay()
    {
        foreach(int side in new[]{1,-1}) {
            int runHits=-1;
            foreach(int action in new[]{0,1}) {
                var n=FightAt(2,side,1);
                bool turned=false;
                int turn=-1;
                for(int t=0;t<320;t++) {
                    if (!turned && T.npc.Any(a=>a.active && a.ModNPC is ReedLamp && a.ai[1]>=31)) {
                        turned=true;
                        turn=t;
                    }
                    Keys((action==1 && turned?1:-1)*side,false);
                    AdvanceCast(true);Bounds();
                    if (State(n,"Count")>=2)break;
                }
                Log($"Dodge side {side} reverse {action} light {turn} hits {hurt.Count} at {string.Join(',',hurt.Select(x=>x[0]))}");
                Check(turned,"lamp failed to settle");
                if(action==0)runHits=hurt.Count;
                else Check(hurt.Count<runHits,"the visible tell did not leave an exit");
            }
        }
    }

    void Lure()
    {
        foreach(int s in new[]{1,-1}) foreach(int p in new[]{0,1})
        foreach(int mode in new[]{0,1,2}) {
            var n=FightAt(3,s,p);
            int peak=0, up=0, window=0, locked=-1, snap=-1;
            float proximity=9999;
            bool broken=false;
            for(int t=0;t<575;t++) {
                int move=State(n,"MoveIndex"), clock=State(n,"Frame");
                // Move after the bird commits to the pin locations. Running
                // through every hit can knock the player BACK onto a pin.
                // Keep that run as a separate geometry check (input 2).
                int step=mode==2 || mode==1 && (move==2&&clock>=22 || move==3)?-s:0;
                if(mode==0 && move is 2 or 3) {
                    float target=0;
                    foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is GroundQuill pin) {
                        float dx=((Vector2)typeof(GroundQuill).GetProperty("Point",All).GetValue(pin)).X-sailor.Center.X;
                        if (target==0 || Math.Abs(dx)<Math.Abs(target)) target=dx;
                    }
                    if (move!=3 || clock<29) step=Math.Abs(target)<13 ? 0 : Math.Sign(target);
                    else step=-s;
                }
                Keys(step,false);
                AdvanceCast(true);Bounds();
                if(sailor.statLife<108) sailor.statLife=sailor.statLifeMax2;
                int count=0;
                foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is GroundQuill pin) {
                    count++;
                    if ((bool)typeof(GroundQuill).GetProperty("Leaving",All).GetValue(pin)) up++;
                    if (move==3 && clock==29)
                        proximity=Math.Min(proximity,Math.Abs(n.ai[2]-((Vector2)typeof(GroundQuill).GetProperty("Point",All).GetValue(pin)).X));
                }
                peak=Math.Max(peak,count);
                if(move==3 && clock==29)locked=t;
                var fight=Fight(n);
                if ((bool)fight.GetType().GetProperty("Fell",All).GetValue(fight)) {
                    broken=true; if(snap<0)snap=t;
                }
                if ((float)TypeOf("StormFight").GetProperty("Exposure",All).GetValue(fight)>=1.45f)window++;
                if (move==4 && clock>28)break;
            }
            Log($"Lure side {s} phase {p} input {mode} pins {peak} lock {locked} distance {proximity:F1} break {snap} opened {window} reflectedFrames {up}");
            Check(peak==3+p && locked>0,"missing quills");
            if(mode==0) Check(broken && window>=55 && up==0,"lure failed to stagger");
            else if(mode==1)Check(!broken && up>0 && window==0 && proximity>51,"return stroke");
            else Check(broken==(proximity<=51) && (broken?window>=55 && up==0:window==0 && up>0),"unexpected result at measured pin distance");
        }
    }
}
