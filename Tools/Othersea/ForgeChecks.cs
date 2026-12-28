using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.GameContent.ItemDropRules;
using Aftertides;
using T=Terraria.Main;
using static Terraria.ModLoader.ModContent;

namespace OtherseaCheck;
public sealed partial class Studio
{
    static int InventoryFloor(int type)=>T.item.Where(z=>z!=null&&z.active&&z.type==type).Sum(z=>z.stack);
    static readonly Point Kiln=new(2417,637);
    static void ForgeChecks(Player p){
        int kiln=TileType<MirrorForgeTile>();
        var recipes=T.recipe.Take(Recipe.numRecipes).ToArray();
        var craft=recipes.Where(r=>r.requiredTile.Contains(kiln)).ToArray();
        bool Amount(Recipe r,int type,int n)=>r.requiredItem.Any(z=>z.type==type&&z.stack==n);
        foreach(int forge in new[]{ItemID.AdamantiteForge,ItemID.TitaniumForge})
            Require(recipes.Any(r=>r.createItem.type==ItemType<MirrorForge>()&&Amount(r,forge,1)&&
                Amount(r,ItemType<WindowGlass>(),10)&&Amount(r,ItemType<OctaveInk>(),8)),"upgrade forge "+forge);
        Require(craft.Any(r=>r.createItem.type==ItemType<WindowGlass>()&&r.createItem.stack==4&&
            Amount(r,ItemType<MirrorDust>(),1)&&Amount(r,ItemType<DewJade>(),3)&&Amount(r,ItemType<CinderAmber>(),3)
            &&Amount(r,ItemID.Glass,2)),"double glass recipe");
        var whale=craft.Where(r=>Amount(r,ItemType<AbyssalMarrow>(),2)||Amount(r,ItemType<AbyssalMarrow>(),4)||
            Amount(r,ItemType<AbyssalMarrow>(),9)).ToArray();
        Require(whale.Select(r=>r.createItem.type).Distinct().Count()==14&&whale.Count(r=>Amount(r,ItemType<PhosphorSac>(),3))==4&&
            whale.All(w=>recipes.Any(r=>r.createItem.type==w.createItem.type&&r.requiredTile.Contains(TileID.MythrilAnvil)&&
            r.requiredItem.Any(i=>i.type==ItemType<WhalebinderScale>()))),"14 whale crafts and original scale routes");
        Require(TileLoader.GetTile(kiln).AdjTiles.Contains((int)TileID.AdamantiteForge)&&craft.Length==17,"furnace inheritance and recipe count");
        // Build a wooden loft clear of the shifting stairs above Saltbell.
        for(int x=-9;x<=5;x++){
            var floor=T.tile[Kiln.X+x,Kiln.Y+1];
            if(floor.HasTile)throw new Exception("Occupied test loft");
            floor.ResetToType((ushort)TileType<HeartTimberTile>());
        }
        WorldGen.PlaceObject(Kiln.X,Kiln.Y,kiln,true);
        var baseCell=T.tile[Kiln.X,Kiln.Y];
        Require(baseCell.HasTile&&baseCell.TileType==kiln,"forge placed in generated world");
        for(int x=0;x<4;x++)for(int y=0;y<3;y++){
            var cell=T.tile[Kiln.X+x-1,Kiln.Y+y-2];
            if(!cell.HasTile||cell.TileType!=kiln||cell.TileFrameX!=18*x||cell.TileFrameY!=18*y)
                throw new Exception($"Incorrect forge frame {x} {y}");
        }
        Require(true,"12 forge frames");
        var origin=p.Center;
        p.Center=new Vector2(145*16,1090*16);
        int dust=0,sacs=0,scouts=0;
        foreach(object k in Enum.GetValues(TypeOf("Wildlife+Species"))){
            int type=(int)Call("Wildlife","Id",k);
            var rules=T.ItemDropsDB.GetRulesForNPCID(type,false);
            var info=new DropAttemptInfo{player=p,npc=new NPC()};
            info.npc.SetDefaults(type);
            info.npc.Center=p.Center;
            var drops=new List<(IItemDropRule rule,DropRateInfo rate)>();
            foreach(var rule in rules){
                var rates=new List<DropRateInfo>();
                rule.ReportDroprates(rates,new DropRateInfoChainFeed(1));
                foreach(var rate in rates)
                    if(rate.itemId==ItemType<MirrorDust>()||rate.itemId==ItemType<PhosphorSac>())drops.Add((rule,rate));
            }
            if(info.npc.dontTakeDamage){
                Require(drops.Count==0,"guide cannot be farmed "+k);
                scouts++;continue;
            }
            float Rate()=>drops.Where(d=>d.rule.CanDrop(info)).Sum(d=>d.rate.dropRate);
            SetLight(p,false);float dark=Rate();
            SetLight(p,true);float bright=Rate();
            info.npc.SpawnedFromStatue=true;
            Require(drops.Count==2&&dark==.25f&&bright==.50f&&Rate()==0,"exclusive 1:2 rolls and statue denial "+k);
            if(drops[0].rate.itemId==ItemType<PhosphorSac>())sacs++;else dust++;
        }
        Require(dust==18&&sacs==6&&scouts==3,"all journal species accounted for");
        SetLight(p,true);p.Center=origin;
        typeof(Lightkeeper).GetField("Focus",All).SetValue(p.GetModPlayer<Lightkeeper>(),0);
        var beds=GetInstance<MarrowBeds>();
        beds.PostUpdateWorld();
        var tag=new TagCompound();beds.SaveWorldData(tag);
        Require(tag.Count==0,"no mineral growth before Orchestra");
    }

    static List<Point> FindMarrow(Rectangle area){
        var ore=new List<Point>();
        int type=TileType<MarrowVein>();
        for(int x=area.Left;x<area.Right;x++)for(int y=area.Top;y<area.Bottom;y++){
            var t=T.tile[x,y];
            if(t.HasTile&&t.TileType==type)ore.Add(new(x,y));
        }
        return ore;
    }
    static readonly Rectangle Deep=new(80,960,4040,670);
    static Point MineIslands(){
        var beds=GetInstance<MarrowBeds>();
        T.netMode=NetmodeID.MultiplayerClient;
        beds.PostUpdateWorld();
        T.netMode=NetmodeID.SinglePlayer;
        var state=new TagCompound();beds.SaveWorldData(state);
        Require(state.Count==0,"client cannot generate ore");
        var host=new bool[Deep.Width,Deep.Height];
        for(int x=0;x<Deep.Width;x++)for(int y=0;y<Deep.Height;y++){
            var t=T.tile[x+Deep.X,y+Deep.Y];
            host[x,y]=t.HasUnactuatedTile&&t.TileType==TileType<Thalassite>();
        }
        for(int i=0;i<8;i++)beds.PostUpdateWorld();
        beds.SaveWorldData(state);
        beds.ClearWorld();beds.LoadWorldData(state);
        for(int i=0;i<550;i++)beds.PostUpdateWorld();
        var ore=FindMarrow(Deep);
        Require(ore.Count>=68&&ore.All(q=>host[q.X-Deep.X,q.Y-Deep.Y]&&!(bool)Call("Othersea","Reserved",q.X,q.Y)),
            $"deep clusters replace unprotected basalt only ({ore.Count} cells)");
        Point at=ore[0];
        int before=InventoryFloor(ItemType<AbyssalMarrow>());
        WorldGen.KillTile(at.X,at.Y,fail:true);
        Require(T.tile[at.X,at.Y].HasTile&&InventoryFloor(ItemType<AbyssalMarrow>())==before,"unfinished swing");
        WorldGen.KillTile(at.X,at.Y);
        Require(!T.tile[at.X,at.Y].HasTile&&InventoryFloor(ItemType<AbyssalMarrow>())==before+1,"one marrow dropped");
        return at;
    }
    static void VerifyMarrow(Point cut){
        int count=FindMarrow(Deep).Count;
        for(int i=0;i<550;i++)GetInstance<MarrowBeds>().PostUpdateWorld();
        Require(count>0&&count==FindMarrow(Deep).Count&&!T.tile[cut.X,cut.Y].HasTile,"marrow saved and no regrowth on reload");
        Require(T.tile[Kiln.X,Kiln.Y].TileType==TileType<MirrorForgeTile>(),"forge saved");
        int before=InventoryFloor(ItemType<MirrorForge>());
        WorldGen.KillTile(Kiln.X,Kiln.Y);
        Require(!T.tile[Kiln.X+2,Kiln.Y-2].HasTile&&InventoryFloor(ItemType<MirrorForge>())==before+1,"pick up exactly one forge");
        for(int x=-9;x<=5;x++)T.tile[Kiln.X+x,Kiln.Y+1].ClearTile();
    }

    // Capture placed furniture and a naturally generated ore face at 1:1.
    // The harness, like the other island clips, uses fixed ambient lighting.
    void ForgeViews(Player p){
        if(g==null)Init();
        var previous=(T.myPlayer,T.gameMenu,T.dedServ,T.screenPosition,p.Center,p.direction);
        T.myPlayer=0;T.dedServ=T.gameMenu=false;T.BackgroundEnabled=true;T.ColorOfTheSkies=Color.White;
        var light=new Terraria.DataStructures.TileDrawInfo();
        var data=new byte[W*H*4];
        using var output=File.Create(root+"/build/forge.rgba");
        void Shot(Point at,Vector2 player){
            T.screenPosition=at.ToWorldCoordinates()-new Vector2(W/2,H/2);
            p.Center=player;p.direction=1;
            GetInstance<Othersea>().PreUpdatePlayers();
            g.SetRenderTarget(target);g.Clear(Color.Black);
            Call("OtherseaArt","Paint",batch,Matrix.Identity);
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
            Ground(false,p,1,0,0,light);
            batch.End();g.SetRenderTarget(null);
            target.GetData(data);output.Write(data);
        }
        Shot(Kiln,Kiln.ToWorldCoordinates()+new Vector2(-75,-13));
        var deposits=FindMarrow(Deep);
        bool Surface(Point at){
            for(int i=-5;i<=3;i++)for(int j=1;j<=4;j++)
                if(T.tile[at.X+i,at.Y-j].HasUnactuatedTile)return false;
            return WorldGen.SolidTile(at.X-4,at.Y)&&WorldGen.SolidTile(at.X-3,at.Y);
        }
        var face=deposits.Where(Surface).OrderByDescending(q=>deposits.Count(v=>Math.Abs(v.X-q.X)<8&&Math.Abs(v.Y-q.Y)<7)).First();
        Shot(face,face.ToWorldCoordinates()+new Vector2(-60,-29));
        (T.myPlayer,T.gameMenu,T.dedServ,T.screenPosition,p.Center,p.direction)=previous;
        GetInstance<Othersea>().PreUpdatePlayers();
        Require(!(bool)TypeOf("OtherseaArt").GetField("failed",All).GetValue(null),"forge and ore rendered via lamplight shader");
    }
}
