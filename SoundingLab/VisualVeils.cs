using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        // No teleport or pose override. At the genuine visit, STOP the clock,
        // observe one controlled gap and its repair in a pristine lab pocket,
        // then restore every tile's backing fields before continuing the walk.
        // The live input, bench and hammer test is separate (CraftVeils).
        partial void ObserveMend(string stop)
        {
            if(Environment.GetEnvironmentVariable("AFTERTIDES_VEILS")!="2")return;
            int band=stop switch{"mouth"=>0,"spring"=>1,"heart"=>2,_=>-1};
            if(band<0)return;
            Check(host.fieldRequested && ReefFixtureReady() && T.myPlayer==255 && T.GameUpdateCount==(uint)tick &&
                actor==T.player[0] && actor.velocity.Y==0 && actor.active && !actor.dead,
                "field repair requires natural station and running clock");
            Point at=band switch {0=>DeepReef.Mouth,1=>DeepReef.Vent,_=>DeepReef.Heart};
            Vector2 target=new Vector2(at.X*16+8,at.Y*16+8);
            Check(Vector2.Distance(target,actor.Center)<285,"reader in range");
            var survey=ModContent.GetInstance<DeepReef>();
            var bytes=JipBytes(survey.NetSend);
            int x=at.X,y=at.Y,id=PanelIds()[band],wall=T.tile[x,y].WallType;
            var prior=T.item;
            var kept=new List<SavedPatch>();
            for(int i=x-6;i<=x+6;i++)for(int j=y-6;j<=y+6;j++)
                kept.Add(SavedPatch.Get(new Point(i,j)));
            Point Notice()
            {
                var cue=Call(typeof(DeepReef),"Prompt",actor);
                return (Point)cue.GetType().GetProperty("MendAt",BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.Public).GetValue(cue);
            }
            Check(wall>0 && Notice()==default,"intact arrival at "+stop);
            try
            {
                T.item=Enumerable.Range(0,prior.Length).Select(i=>new Item{whoAmI=i}).ToArray();
                WorldGen.KillWall(x,y);
                Check(T.tile[x,y].WallType==0 && Notice()==at,"tap names actual repair cell");
                var drop=T.item.Single(t=>t!=null&&t.active&&t.type==id&&t.stack==1);
                var cue=Call(typeof(DeepReef),"Prompt",actor);
                bool Mark(Item tool)=>(bool)Call(typeof(DeepReef),"RepairReady",cue,tool);
                Check(Mark(drop) && Mark(new Item(ItemID.GoldHammer)) &&
                    !Mark(new Item(PanelIds()[(band+1)%3])) && !Mark(new Item(ItemID.WoodPlatform)) &&
                    !Mark(new Item(ItemID.WoodFishingPole)) && !Mark(new Item(ModContent.ItemType<TideAtlas>())),
                    "matching wall and hammer keep the mark; unrelated tools clear it");
                string caption=$"Downsea_{T.worldName}_{stop}_";
                host.FieldFrame(caption+$"broken_{tick:000000}",-1,-5,target,actor);
                WorldGen.PlaceWall(x,y,drop.createWall);
                Check(T.tile[x,y].WallType==wall && Notice()==default,"mended cue leaves immediately");
                host.FieldFrame(caption+$"intact_{tick:000000}",-1,-5,target,actor);
                Check(!(bool)Call(typeof(DeepReef),"RepairReady",Call(typeof(DeepReef),"Prompt",actor),drop),
                    "restored material no longer requests the implement");
            }
            finally
            {
                T.item=prior;
                foreach(var cell in kept)cell.Restore();
            }
            Check(kept.All(s=>s==SavedPatch.Get(s.At)) && T.GameUpdateCount==(uint)tick && ReefFixtureReady()
                && JipBytes(survey.NetSend).SequenceEqual(bytes),"snapshot after repair");
            Write($"VEIL-PAIR stop={stop} role=controlledWallGap click=false foot={actor.Bottom/16} target={at} t={tick} fingerPrintSame=true tools=2+5");
        }
    }
}
