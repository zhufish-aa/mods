// Try the common straight skybridge run with a shield. Observe the first
// exchange and two replies without directing the player at any attack.
using System;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Microsoft.Xna.Framework;
using T=Terraria.Main;

namespace HarbourCheck;

public sealed partial class Studio
{
    void Causeway()
    {
        T.autoSave=false;
        Flat();
        for(int i=anchor-830;i<=anchor+830;i++) {
            for(int y=pier-52;y<=pier;y++)T.tile[i,y].ClearEverything();
            var tile=T.tile[i,pier];
            tile.HasTile=true;
            tile.TileType=TileID.WoodBlock;
        }
        SetPier(830);
    }

    void LongPier()
    {
        Causeway();
        foreach(int id in new[]{14,13,15}) {
            int legs=id==14?4:3;
            foreach(int direction in new[]{-1,1})
            foreach(bool fast in new[]{false,true})
            foreach(bool half in new[]{false,true}) {
                var n=Duel(id,half);
                PrepareTarget();
                sailor.armor[3]=new Item(ItemID.CobaltShield);
                if(fast)sailor.armor[4]=new Item(ItemID.LightningBoots);
                int tick=0;
                int[] counts=new int[3];
                var log=new List<string>();
                while(tick<1720 && (int)n.ai[0]<legs*3) {
                    int beat=(int)n.ai[0];
                    Keys(direction,false);
                    if(sailor.statLife<170)sailor.statLife=500;
                    int prior=hurt.Count;
                    AdvanceCast(true);
                    Bounds();
                    Check(n.active && !sailor.dead && Math.Abs(sailor.Bottom.Y-pier*16)<1,$"intercept {id} t{tick} active {n.active} x {sailor.Center.X} bottom {sailor.Bottom.Y-pier*16} beat {n.ai[0]}");
                    if(hurt.Count>prior){
                        counts[beat/legs]++;
                        log.Add(tick+"-"+ReadMove(n)+"."+hurt[^1][1]);
                    }
                    tick++;
                }
                Check(n.ai[0]>=legs*3,"lost target "+id+" at "+n.ai[0]);
                Check(counts[1]>0 && counts[2]>0,$"straight run trivialized w{id} direction={direction} boots={fast} half={half}");
                Log($"Skybridge w{id} vx {sailor.velocity.X:F1} {(half?"low":"high")} counts {string.Join(",",counts)} at {string.Join(" ",log)}");
                ClearActors();marks.Clear();hurt.Clear();
            }
        }
    }

    // Same opening, equipment and rightward run. A jump after the
    // cutlass goes up is the sole change between these two takes.
    void Skirmish(bool film)
    {
        Causeway();
        onFoot=true;
        foreach(int id in new[]{33,34}) {
            if(!Take("w"+id))continue;
            var n=Duel(14,true);
            PrepareTarget();
            sailor.armor[3]=new Item(ItemID.CobaltShield);
            sailor.armor[4]=new Item(ItemID.LightningBoots);
            const int lead=164,length=194;
            void Run(int tick) {
                Keys(1,id==34 && tick>=255 && tick<275);
                AdvanceCast(true);
                Check(n.active && !sailor.dead,"sprint actors");
            }
            for(int t=0;t<lead;t++){Run(t);Bounds();}
            Check(sailor.statLife==500 && !sailor.immune,"run-up");
            marks.Clear();hurt.Clear();
            int locked=-1;
            float height=0;
            void Frame(int tick) {
                // Set the camera before the update so both attached and
                // detached effects see the same view on their birth tick.
                float look=MathHelper.SmoothStep(0,134,Math.Clamp((tick-89)/44f,0,1));
                T.screenPosition=new Vector2(MathF.Round(sailor.Center.X-461-look),pier*16-447);
                Run(lead+tick);
                height=Math.Max(height,pier*16-sailor.Bottom.Y);
                if(locked<0 && ReadMove(n)=="Cleave" && ReadMove(n,"Phase")=="Warn")locked=tick;
                if(!film){Bounds();return;}
                View(tick,2,()=>{DrawPier(2);Avatar();DrawActors(tick);});
            }
            if(film)Clip("w"+id,length,Frame,true);
            else for(int t=0;t<length;t++)Frame(t);
            Log($"Sprint w{id}: raised {locked}, jump {height}, life {sailor.statLife}, contacts {hurt.Count}.");
            Check(locked>=0 && locked+lead<255,"jump follows the warning");
            Check(id==33 ? hurt.Count>0 && height<1 : sailor.statLife==500 && height>80,"sprint response");
            ClearActors();marks.Clear();hurt.Clear();
        }
        onFoot=false;
    }
}
