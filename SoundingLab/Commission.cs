using System;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe {
    // One isolated player, one previous tier. A simulated input pilot clears Bellback
    // and its crossing. The only source of ingredients is a real item entity.
    void Gather(Vector2 home,int clock){
        foreach(var d in T.item.Where(x=>x!=null&&x.active&&x.ModItem!=null).ToArray()){
            Write($"FIND {d.Name} x{d.stack} at={d.Center} player={actor.Center}");
            int k=0;
            while(d.active&&k++<620){
                AdvanceClock(k+clock);
                float dx=d.Center.X-actor.Center.X;
                actor.controlLeft=dx< -7;actor.controlRight=dx>7;
                if(actor.velocity.X*dx>0&&Math.Abs(dx)<Math.Abs(actor.velocity.X)*Math.Abs(actor.velocity.X)*1.22f)
                    actor.controlLeft=actor.controlRight=false;
                actor.controlDown=d.Center.Y>actor.Center.Y+36&&Math.Abs(dx)<52;
                actor.controlJump=d.Center.Y<actor.Center.Y-35&&(k%105<18||k%105>=28&&k%105<46);
                if(k%100==1)Write($"path {k}: actor={actor.Center} pickup={d.Center}");
                actor.controlUseItem=false;
                T.myPlayer=255;actor.Update(0);
                foreach(var x in T.item)if(x!=null&&x.active&&x.ModItem!=null)x.UpdateItem(x.whoAmI);
                if(!d.active)break;
                if(d.noGrabDelay>0||!actor.Hitbox.Intersects(d.Hitbox))continue;
                int worldID=Array.IndexOf(T.item,d);Check(worldID>=0,"real world slot");
                int type=d.type,before=actor.CountItem(type,9999),qty=d.stack;
                T.myPlayer=0;
                var left=actor.GetItem(0,d,GetItemSettings.InventoryEntityToPlayerInventorySettings);
                T.myPlayer=255;
                Check(left.IsAir,"world item fits inventory");
                d.active=false;
                // GetItem can move the same instance. The world array must drop its reference.
                T.item[worldID]=new Item();
                Check(actor.CountItem(type,9999)==before+qty,"world pickup delta "+type);
            }
            actor.controlDown=false;
            Check(!d.active,$"cannot reach {d.Name} at {d.Center}, actor {actor.Center} after {k}");
        }
        for(int k=1;k<480;k++){
            bool higher=actor.Center.Y>home.Y+8;
            actor.controlDown=false;
            actor.controlJump=higher&&(k%105<18||k%105>=28&&k%105<46);
            actor.controlRight=actor.Center.X<home.X-30;actor.controlLeft=actor.Center.X>home.X+30;
            T.myPlayer=255;actor.Update(0);
            if(Math.Abs(home.X-actor.Center.X)<40&&Math.Abs(home.Y-actor.Center.Y)<3&&actor.velocity.Y==0)break;
        }
        Check(Math.Abs(home.Y-actor.Center.Y)<8,"back on pier "+actor.Center);
        Write("HAUL "+string.Join(" / ",actor.inventory.Where(x=>x.ModItem!=null).Select(x=>x.Name+" x"+x.stack)));
    }
    void Commission(Vector2 home,int branch){
        int boss=0;
        Check(branch>=0&&branch<4,"choose school");
        Check(!actor.dead && Voyage.Cleared(boss)&&(int)C("Total",boss)==1,"earned encounter and crossing");
        var book=ProgramType("WakeBook");
        int sigil=Heritage.Seal(boss),stone=Id("Material",0),cloth=(int)Call(book,"Mat",0);
        int weapon=(int)Call(book,"For",boss,branch);
        int Count(int type)=>actor.CountItem(type,9999);
        int original=Count(stone);
        Check(Count(sigil)==4&&original>=7&&Count(cloth)>=1&&Count(Id("Tool",0))==1,"physical materials: loot and crossing");
        int x=(int)(home.X/16),y=(int)((home.Y+21)/16)-1;
        Check(WorldGen.PlaceObject(x,y,TileID.Anvils,true)||T.tile[x,y].HasTile&&T.tile[x,y].TileType==TileID.Anvils,"anvil on planks");
        for(int k=0;k<250;k++){
            AdvanceClock(11000+k);
            actor.controlJump=actor.controlUseItem=false;
            actor.controlRight=actor.Center.X<home.X-30;actor.controlLeft=actor.Center.X>home.X+30;
            T.myPlayer=255;actor.Update(0);
        }
        T.myPlayer=0;actor.AdjTiles();
        Check(actor.adjTile[TileID.Anvils],"actual anvil adjacency at "+actor.Center);
        Write($"WORKSHOP at {actor.Center} anvil={x},{y} branch={branch} seals={Count(sigil)} ore={original} silk={Count(cloth)}");
        bool Available(int id)=>T.availableRecipe.Take(T.numAvailableRecipes).Contains(id);
        int Make(int type){
            Recipe.FindRecipes();
            int idx=Array.FindIndex(T.recipe,r=>r!=null&&r.createItem.type==type&&
                (type!=weapon||r.requiredItem.All(i=>i.type!=sigil)));
            Check(idx>=0,"missing pattern "+type);
            var recipe=T.recipe[idx];
            string name=recipe.createItem.Name;
            Check(Available(idx),$"unavailable {name}, index={idx} visible={T.numAvailableRecipes} near={actor.adjTile[TileID.Anvils]}");
            var ledger=recipe.requiredItem.Select(i=>(i.type,i.stack,had:Count(i.type))).ToArray();
            Check(ledger.All(x=>x.had>=x.stack)&&recipe.requiredTile.Contains(TileID.Anvils)&&recipe.Conditions.All(x=>x.IsMet()),"affordable "+name);
            int prior=Count(type);
            recipe.Create();
            foreach(var line in ledger)Check(Count(line.type)==line.had-line.stack,"material consumed "+line.type);
            Item output=recipe.createItem.Clone();
            var extra=actor.GetItem(0,output,GetItemSettings.InventoryEntityToPlayerInventorySettings);
            Check(extra.IsAir&&Count(type)==prior+1,"crafted item transfer "+name);
            Write($"CRAFT {name} materials={string.Join(" + ",ledger.Select(i=>Lang.GetItemNameValue(i.type)+" ×"+i.stack))} remaining={Count(sigil)}/{Count(stone)}/{Count(cloth)}");
            return type;
        }
        int Slot(int type)=>Array.FindIndex(actor.inventory,item=>item.type==type&&item.stack>0);
        void Wear(int type,int equip){
            int index=Slot(type);
            Check(index>=0,"no inventory token "+type);
            (actor.armor[equip],actor.inventory[index])=(actor.inventory[index],actor.armor[equip]);
        }
        if(weapon!=Id("Tool",boss))Make(weapon);
        int ix=Slot(weapon);
        Check(ix>=0,"usable prize");
        (actor.inventory[1],actor.inventory[ix])=(actor.inventory[ix],actor.inventory[1]);
        for(int part=0;part<3;part++)Wear(Make(global::Aftertides.Wardrobe.Piece(boss,branch,part)),part);
        Wear(Make(JewelBook.For(boss,branch)),5);
        Check(Count(sigil)==0,"complete outfit including jewel consumes exactly 4 seals");
        T.myPlayer=255;
        actor.selectedItem=1;
        for(int k=0;k<100;k++){
            AdvanceClock(11500+k);actor.controlRight=k>=42;actor.controlLeft=false;actor.controlJump=k>=70&&k<82;
            actor.controlUseItem=false;actor.Update(0);
            if(k==20||k==62||k==85){
                Check(actor.head>0&&actor.body>0&&actor.legs>0&&actor.HeldItem.type==weapon,"native functional slots");
                Check(actor.setBonus==global::Aftertides.Wardrobe.Perk(boss,branch),"equipped set");
                ActorTest(null,1000+100*branch+k,boss,true,true);
            }
        }
        Write($"FITTED boss={boss+1} school={branch} hand={actor.HeldItem.Name} head={actor.armor[0].Name} coat={actor.armor[1].Name} boots={actor.armor[2].Name} ring={actor.armor[5].Name} defence={actor.statDefense} dmg={actor.GetWeaponDamage(actor.HeldItem)} bonus={actor.setBonus}");
    }
}
