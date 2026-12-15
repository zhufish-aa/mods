using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    static bool VeilsEnabled => Environment.GetEnvironmentVariable("AFTERTIDES_VEILS")=="1";
    static int[] PanelIds()=>new[]{
        ModContent.ItemType<RootVeilPanel>(),
        ModContent.ItemType<LagoonVeilPanel>(),
        ModContent.ItemType<OssuaryVeilPanel>()
    };
    static int[] BedIds()=>new[]{
        ModContent.ItemType<RootReefBlock>(),
        ModContent.ItemType<BreathstoneBlock>(),
        ModContent.ItemType<WhaleBoneBlock>()
    };
    readonly record struct SavedPatch(Point At,TileTypeData Type,WallTypeData Wall,
        LiquidData Water,TileWallWireStateData Shape,TileWallBrightnessInvisibilityData Coating)
    {
        internal static SavedPatch Get(Point n)
        {
            Tile t=T.tile[n.X,n.Y];
            return new(n,t.Get<TileTypeData>(),t.Get<WallTypeData>(),t.Get<LiquidData>(),
                t.Get<TileWallWireStateData>(),t.Get<TileWallBrightnessInvisibilityData>());
        }
        internal void Restore()
        {
            Tile t=T.tile[At.X,At.Y];
            t.Get<TileTypeData>()=Type;
            t.Get<WallTypeData>()=Wall;
            t.Get<LiquidData>()=Water;
            t.Get<TileWallWireStateData>()=Shape;
            t.Get<TileWallBrightnessInvisibilityData>()=Coating;
        }
    }

    // A geometry-only negative control on a named laboratory world, after
    // its normal survey has run. The actual input test is CraftVeils below.
    partial void PatchVeils()
    {
        if(MarginsWanted)CheckMargins(false);
        if(!VeilsEnabled)return;
        Check(ReefFixtureReady() && T.myPlayer==255 && !T.hardMode &&
            !DeepReef.Chorus && !DeepReef.Upwelling,"untouched repair fixture");
        Type reef=typeof(DeepReef);
        var system=ModContent.GetInstance<DeepReef>();
        byte[] prior=JipBytes(system.NetSend);
        bool Lives(Point tile,int band)=>band==1?(bool)Call(reef,"LiveSpring"):(bool)Call(reef,"Survives",tile,band);
        var anchors=new[]{DeepReef.Mouth,DeepReef.Vent,DeepReef.Heart};
        var ids=PanelIds();
        var originalItems=T.item;
        var focus=actor.Center;
        int net=T.netMode;
        bool hard=T.hardMode;
        var keep=new List<SavedPatch>();
        foreach(var p in anchors)
        for(int i=p.X-6;i<=p.X+6;i++)
        for(int j=p.Y-6;j<=p.Y+6;j++)
            keep.Add(SavedPatch.Get(new Point(i,j)));
        try
        {
            T.item=Enumerable.Range(0,originalItems.Length).Select(i=>new Item{whoAmI=i}).ToArray();
            for(int layer=0;layer<3;layer++)
            {
                Point p=anchors[layer];
                int x=p.X,y=p.Y;
                var natural=T.tile[x,y];
                int initial=natural.WallType;
                Item use=new(ids[layer]);
                Check(initial>0 && use.createWall==initial && use.consumable &&
                    !T.wallHouse[initial] && Lives(p,layer),"initial original wall "+layer);
                int recovered=0;
                Check(WallLoader.Drop(x,y,initial,ref recovered) && recovered==use.type,"server drop lookup");
                try
                {
                    // The predictive client may not claim panels, the spring,
                    // the final song or travel. No socket or fake packet.
                    T.netMode=NetmodeID.MultiplayerClient;
                    int forged=use.type;
                    Check(!WallLoader.Drop(x,y,initial,ref forged)&&forged==0,"no client drop");
                    T.hardMode=true;
                    Call(reef,"Answer",false);Call(reef,"Answer",true);
                    Check(JipBytes(system.NetSend).SequenceEqual(prior),"no client unlock");
                    Check(!(bool)Call(reef,"SailBack",actor,true)&&actor.Center==focus,
                        "no client-only return");
                }
                finally{T.netMode=net;T.hardMode=hard;}
                WorldGen.KillWall(x,y);
                var drops=T.item.Where(a=>a!=null && a.active && a.type==use.type && a.stack>0).ToArray();
                Check(drops.Length==1 && drops[0].stack==1 && natural.WallType==0 && !Lives(p,layer),
                    $"single normal wall drop and disabled site {layer} {drops.Length}");
                // Probe text only, not a claim of player movement to this site.
                var reader=new Player{active=true,whoAmI=0,Center=new Vector2(x*16+8,y*16-6)};
                var cue=Call(reef,"Prompt",reader);
                var binding=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
                string label=(string)cue.GetType().GetProperty("Text",binding).GetValue(cue);
                Point focusAt=(Point)cue.GetType().GetProperty("MendAt",binding).GetValue(cue);
                Check(focusAt==p && label.Contains(use.Name),"wrong repair prompt "+label+" at "+p);
                WorldGen.PlaceWall(x,y,drops[0].createWall);
                Check(natural.WallType==initial && Lives(p,layer) && !T.wallHouse[initial],"wall restored "+layer);
                Write($"VEIL-ANCHOR band={layer} tile={p} item={use.Name} drop=1 clientDrop=0 cue={label} restored=true");
            }
            Check(JipBytes(system.NetSend).SequenceEqual(prior) && actor.Center==focus,
                "restoring a wall may not grant progression or move anyone");
        }
        finally
        {
            T.netMode=net;T.hardMode=hard;T.item=originalItems;
            foreach(var cell in keep)cell.Restore();
            if(!JipBytes(system.NetSend).SequenceEqual(prior))
                JipRead(prior,system.NetReceive,"restore original reef data");
        }
        Check(keep.All(s=>s==SavedPatch.Get(s.At)) && ReefFixtureReady(),"original tiles and authority restored");
        Write($"VEIL-ANCHOR-PASS normalDrops=3 clientRefusals=3 locations=3 restoredTiles={keep.Count} socket=0 saves=0");
    }

    sealed partial class Trek
    {
        partial void CraftVeils()
        {
            if(MarginsWanted && T.worldName=="DriftglassTrail")host.CheckMargins(true);
            if(!VeilsEnabled)return;
            Check(T.dedServ && T.netMode==NetmodeID.Server && T.myPlayer==255 &&
                T.worldName=="DriftglassTrail" && !T.ActiveWorldFileData.IsCloudSave &&
                Path.GetFullPath(T.ActiveWorldFileData.Path).Equals(Path.Combine(Lab,"Worlds","DriftglassTrail.wld"),
                    StringComparison.OrdinalIgnoreCase) && !DeepReef.Present &&
                Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true,
                "hand-crafted wall test requires pristine sealed legacy fixture");
            int old=actor.selectedItem,tx=Player.tileTargetX,ty=Player.tileTargetY,mx=T.mouseX,my=T.mouseY;
            int hand=9;
            Check(actor.inventory[hand].IsAir,"reserved free hammer slot");
            int[] ids=PanelIds(),beds=BedIds();
            int startX=(int)(actor.Center.X/16),y=(int)Math.Round(actor.Bottom.Y/16)-1;
            int x=startX-1;
            int before=Count(ItemID.WoodPlatform);
            Check(!T.tile[x,y].HasTile && T.tile[x,y].WallType==0 && T.tile[x,y+1].HasTile,
                "clear platform-backed repair target");
            void Click()
            {
                for(int n=0;n<60 && (actor.itemTime>0 || actor.itemAnimation>0 || !actor.releaseUseItem);n++)Pulse();
                Player.tileTargetX=x;Player.tileTargetY=y;
                T.mouseX=(int)(x*16+8-T.screenPosition.X);
                T.mouseY=(int)(y*16+8-T.screenPosition.Y);
                actor.controlUseItem=true;
                Owner(()=>actor.ItemCheck());
                actor.controlUseItem=false;
                Pulse();
            }
            try
            {
                actor.inventory[hand]=new Item(ItemID.GoldHammer);
                Write($"VEIL-TOOLS explicit extra inputs=1+1+1 substrate, gold hammer; actual placement target={x},{y}");
                for(int n=0;n<3;n++)
                {
                    int id=ids[n],stock=beds[n],stockBefore=Count(stock);
                    Check(stockBefore==64 && Count(id)==0,"uncrafted substrate baseline");
                    var recipe=T.recipe.Take(Recipe.numRecipes).Single(r=>r.createItem.type==id);
                    Check(recipe.createItem.stack==4 && recipe.requiredItem.Count==1 &&
                        recipe.requiredItem[0].type==stock && recipe.requiredItem[0].stack==1 &&
                        recipe.requiredTile.SequenceEqual(new[]{(int)TileID.WorkBenches}),"wall conversion amount");
                    Owner(()=>
                    {
                        var left=actor.GetItem(actor.whoAmI,new Item(stock),GetItemSettings.InventoryUIToInventorySettingsShowAsNew);
                        Check(left.IsAir && Count(stock)==65,"explicit single spare");
                        actor.AdjTiles();Recipe.FindRecipes();
                        Check(actor.adjTile[TileID.WorkBenches],"real bench in reach");
                        CraftFromCursor(recipe);
                    });
                    int found=Array.FindIndex(actor.inventory,item=>item.type==id&&item.stack>0);
                    Check(Count(stock)==64 && Count(id)==4 && found>=0 && found<10,"four recoverable wall plates");
                    int wall=actor.inventory[found].createWall;
                    actor.selectedItem=found;
                    Click();
                    Check(T.tile[x,y].WallType==wall && Count(id)==3,
                        $"native wall placement {n} at {x},{y} wall={T.tile[x,y].WallType}/{wall} stock={Count(id)}");
                    actor.selectedItem=hand;
                    for(int clicks=0;T.tile[x,y].WallType!=0 && clicks<12;clicks++)Click();
                    int Ground()=>T.item.Where(t=>t!=null && t.active && t.type==id).Sum(t=>t.stack);
                    Check(T.tile[x,y].WallType==0 && Count(id)+Ground()==4 && T.tile[x,y+1].HasTile,
                        $"real hammer break {n} wall={T.tile[x,y].WallType} bag={Count(id)} ground={Ground()}");
                    actor.selectedItem=0;Rest(16);Haul();Land(new Vector2(startX*16+8,(y+1)*16-21),7,quiet:true);
                    Check(Count(id)==4 && Ground()==0 && Count(stock)==64,"actual ground pickup");
                    Write($"VEIL-HANDS band={n} t={tick} bench=1 cost=1 count=0>4>3>4 dropped=1 reusedGround=true");
                    int vault=34+n;
                    Check(actor.inventory[vault].IsAir,"spare pack cell");
                    (actor.inventory[vault],actor.inventory[found])=(actor.inventory[found],actor.inventory[vault]);
                }
                Check(Count(ItemID.WoodPlatform)==before && beds.All(d=>Count(d)==64),"bed supplies intact");
            }
            finally
            {
                actor.controlUseItem=false;actor.selectedItem=old;
                Player.tileTargetX=tx;Player.tileTargetY=ty;T.mouseX=mx;T.mouseY=my;
                if(actor.inventory[hand].type==ItemID.GoldHammer)
                {
                    Check(actor.inventory[37].IsAir,"hammer storage");
                    (actor.inventory[hand],actor.inventory[37])=(actor.inventory[37],actor.inventory[hand]);
                }
            }
            Write("VEIL-HANDS-PASS craftFromCursor=3 ownerItemCheck=3 hammer=3 pickup=3 fixtureInputs=true saves=0");
        }
    }
}
