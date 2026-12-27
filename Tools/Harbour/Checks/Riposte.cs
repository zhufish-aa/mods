// Use a prior event's drop against the later captain. The input provides
// aim and trigger timing only. Both sides resolve contacts in Terraria.
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;

public sealed partial class Studio
{
    void Counterfire(bool film)
    {
        if(film && !Take("w27"))return;
        T.autoSave=false;
        if(film)SetPier();
        else Flat();
        onFoot=true;
        const int length=451;
        var n=Duel(14,false);
        // Cross the halfway point by actually shooting during the first
        // move. A change in tempo must wait until the *next* approach.
        int start=n.life=n.lifeMax/2+1;
        var dealt=new List<int[]>();
        int attempts=0;
        var run=Controls(14);
        void Return(int tick)
        {
            int mode=T.netMode;
            try {
                T.netMode=NetmodeID.SinglePlayer;
                if(tick is 16 or 59 or 110 or 159 or 208 or 251 or 297 or 340 or 395) {
                    var delta=n.Center-sailor.MountedCenter;
                    var lead=n.velocity*Math.Clamp(delta.Length()/24f+4,4,16)-sailor.velocity*4;
                    var aim=(delta+lead).SafeNormalize(Vector2.UnitX);
                    Fire(Terraria.ModLoader.ModContent.ItemType<RainHarpoon>(),aim);
                    attempts++;
                }
                foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is ShoulderGun)q.Update(q.whoAmI);
                foreach(var q in T.ActiveProjectiles) {
                    if(q.ModProjectile is not DeckRound)continue;
                    int before=n.life;
                    q.Update(q.whoAmI);
                    if(before>n.life) {
                        dealt.Add(new[]{tick,before-n.life,n.life});
                        Log($"Counter {tick} hit {before-n.life}, remaining {n.life}, beat {n.ai[0]}.");
                    }
                }
            } finally { T.netMode=mode; }
        }
        void Cycle(int tick)
        {
            run.Input(tick);
            AdvanceCast(true);
            Return(tick);
            Check(n.active && !sailor.dead,$"counterfire t={tick}");
            if(n.ai[0]<1)Check(n.ai[0]==0,"mid-attack phase switch");
            if(film)View(tick,2,()=>{DrawPier(2);DrawActors(tick);});
            else Bounds();
        }
        if(film) {
            Clip("w27",length,Cycle);
            File.WriteAllText(FxRoot+"w27.dealt",JsonSerializer.Serialize(dealt));
        }
        else {
            PrepareTarget();
            for(int i=0;i<length;i++)Cycle(i);
            marks.Clear();
        }
        Log($"Counterfire {attempts} trigger pulls, {dealt.Count} contacts, damage {start-n.life}, captain {n.ai[0]} and player {sailor.statLife}.");
        Check(attempts==9 && dealt.Count>=4 && dealt[0][0]<128 && n.ai[0]>=4.5f && n.life<start,"counterfire");
        ClearActors();
        onFoot=false;
    }
}
