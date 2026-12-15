using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;
public sealed partial class Probe {
    Point Tower(Point site) {
        int type=ModContent.TileType<TideLoft>();
        for(int i=site.X-20;i<=site.X;i++){
            Tile t=T.tile[i,site.Y-3];
            if(t.HasTile&&t.TileType==type&&t.TileFrameX==54)return new Point(i,site.Y-3);
        }
        throw new Exception("No lighthouse near "+site);
    }
    void InspectLofts(List<Point> pins) {
        int type=ModContent.TileType<TideLoft>();
        Write($"Waylights: surveying {pins.Count} groups");
        Check(pins.Count==T.maxTilesX/1680,"landmark count");
        foreach(var pt in pins) {
            var at=Tower(pt);
            for(int u=0;u<7;u++)for(int v=0;v<10;v++){
                Tile t=T.tile[at.X-3+u,at.Y-9+v];
                Check(t.HasTile&&t.TileType==type&&t.TileFrameX==u*18&&t.TileFrameY==v*18,"tower cell "+at+" "+u+","+v);
            }
        }
        var key=new Item(ModContent.ItemType<LoftKey>());
        Check(key.createTile==type&&T.recipe.Take(Recipe.numRecipes).Any(x=>x.createItem.type==key.type),"tower recipe");
        var site=Tower(pins[0]);var loft=ModContent.GetInstance<TideLoft>();
        int mode=T.netMode,prev=T.myPlayer;bool oldFall=actor.noFallDmg;
        float jump=actor.jumpSpeedBoost;
        try{
            T.netMode=NetmodeID.SinglePlayer;T.myPlayer=0;
            actor.Center=site.ToVector2()*16;actor.noFallDmg=false;
            Check(loft.RightClick(site.X,site.Y),"right click");
            int boost=ModContent.BuffType<Waylight>(),slot=actor.FindBuffIndex(boost);
            Check(slot>=0&&actor.buffTime[slot]==18000,"waylight buff");
            ModContent.GetInstance<Waylight>().Update(actor,ref slot);
            Check(actor.noFallDmg&&actor.jumpSpeedBoost>jump+1,"lighthouse buff");
            actor.ClearBuff(boost);
        }finally{
            actor.noFallDmg=oldFall;actor.jumpSpeedBoost=jump;
            T.netMode=mode;T.myPlayer=prev;
        }
        Write("Waylights: 7x10, all naturally generated, duration, fall protection, jump and recipe PASS.");
    }
    void LoftSalvage(Point site) {
        Point at=Tower(site);
        foreach(var item in T.ActiveItems)item.active=false;
        WorldGen.KillTile(at.X,at.Y-4);
        int keys=T.item.Count(x=>x.active&&x.type==ModContent.ItemType<LoftKey>());
        Check(keys==1,"tower pickup count "+keys);
        WorldGen.PlaceObject(at.X,at.Y,ModContent.TileType<TideLoft>(),true,0);
        Check(Tower(site)==at,"tower replace");
        Write("Lighthouse disassembly and placement PASS.");
    }
    void PaintIsles(Point p) {
        int a=Id("Seam",0),b=Id("Seam",1),c=Id("Seam",2),d=Id("Seam",3),l=ModContent.TileType<TideLoft>();
        for(int i=p.X-45;i<=p.X+45;i++)for(int j=p.Y-28;j<=p.Y+28;j++){
            var t=T.tile[i,j];if(!t.HasTile)continue;
            var id=t.TileType;
            var key=id==l?"TideLoft":id==a?"Reef0":id==b?"Reef1":id==c?"Reef2":id==d?"Reef3":"";
            if(key=="")continue;
            var sheet=maps["Tiles/"+key];int y=t.TileFrameY+(id==l?180*3:0);
            short tx=t.TileFrameX,ty=(short)y;
            int width=16,offset=0,height=16;
            if(id!=l)TileLoader.GetTile(id).SetDrawPositions(i,j,ref width,ref offset,ref height,ref tx,ref ty);
            var src=new Rectangle(tx,ty,16,16);
            Check(src.X>=0&&src.Y>=0&&src.Right<=sheet.Width&&src.Bottom<=sheet.Height,"tile source "+key+" "+src);
            batch.Draw(sheet,new Vector2(i*16,j*16)-T.screenPosition,src,Color.White);
            if(id!=l)Vein.Meadow(batch,i,j,new Vector2(i*16,j*16)-T.screenPosition,Color.White,12);
        }
    }
}
