using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ObjectData;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;
public sealed partial class Probe
{
    void CheckHabitat(){
        var reef=ModContent.GetInstance<ReefWorld>();
        var hidden=BindingFlags.Static|BindingFlags.NonPublic|BindingFlags.Public;
        var kind=typeof(ReefWorld);
        List<Point> pins=(List<Point>)kind.GetField("Survey",hidden).GetValue(null);
        int Voices()=>(int)kind.GetProperty("Voices",hidden).GetValue(null);
        bool Inside(Vector2 v)=>(bool)kind.GetMethod("InRange",hidden).Invoke(null,new object[]{v});
        bool natural=pins.Count>0;
        bool newIsles=T.worldName is "Driftglass07" or "Driftglass08" or "Driftglass09";
        if(newIsles)InspectLofts(pins);
        if(T.worldName is "Driftglass04" or "Driftglass05" or "Driftglass06")Check(natural,"fresh survey data");
        var cradle=natural?pins[0]:new Point(150,54);
        if(!natural){
            for(int j=0;j<62;j++){
                Tile tile=T.tile[cradle.X+j%14,cradle.Y+j/14];
                tile.HasTile=true;tile.TileType=(ushort)Id("Seam",j%4);
                if(j==60)Check(!Inside(cradle.ToVector2()*16),"threshold below 62");
            }
        }
        Write("Reef: "+pins.Count+" sites; origin "+cradle.X+","+cradle.Y+"; voices "+Voices());
        int count=pins.Count;
        foreach(var point in pins)Check(Inside(point.ToVector2()*16),"reef pin "+point);
        Check(Voices()==0,"voices initially reset");
        for(int v=0;v<4;v++){
            actor.Center=cradle.ToVector2()*16-new Vector2(0,50);actor.velocity=Vector2.Zero;
            foreach(var it in T.ActiveItems)it.active=false;
            Check(Inside(actor.Center),"habitat active");
            for(int j=0;j<222;j++)reef.PostUpdateNPCs();
            var n=T.npc.First(x=>x.active&&x.ModNPC is Chorister);
            var b=(Chorister)n.ModNPC;
            Check((Voices()&(1<<b.Voice))==0,"fresh visitor");
            for(int j=0;j<220;j++){
                actor.Center=n.Center;
                n.AI();n.position+=n.velocity;
                if(device!=null){
                    b.FindFrame(maps["Reef/"+b.Name].Width);
                    if(j==75){
                        device.SetRenderTarget(target);
                        device.Clear(new Color(18,34,57));
                        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                        T.screenPosition=n.Center-new Vector2(W,H)*.5f;
                        TideWindow.Clouds(batch,W,H,T.screenPosition,12,1,b.Voice%2==0);
                        if(newIsles)PaintIsles(cradle);
                        n.ModNPC.PreDraw(batch,T.screenPosition,Color.White);
                        Save("Reef_"+b.Name);
                    }
                }
                if(!n.active)break;
            }
            Check(!n.active,"bird departure");
            Check((Voices()&(1<<b.Voice))!=0,"bird inscribed");
            Check(T.item.Any(i=>i.active&&i.ModItem is HarmonicShard),"shard drop");
            Check(T.item.Any(i=>i.active&&i.type==Id("Material",b.Voice)),"ore drop");
        }
        var tag=new TagCompound();reef.SaveWorldData(tag);reef.ClearWorld();Check(Voices()==0&&pins.Count==0,"biome blank");
        reef.LoadWorldData(tag);Check(Voices()==15&&pins.Count==count,"save visits");
        using var buf=new MemoryStream();
        using(var bw=new BinaryWriter(buf,System.Text.Encoding.UTF8,true))reef.NetSend(bw);
        reef.ClearWorld();buf.Position=0;using(var br=new BinaryReader(buf))reef.NetReceive(br);
        Check(Voices()==15&&pins.Count==count,"network visits");
        Write("Reef: four singing encounters, global registry, ore and shards, departures and saves PASS.");
        if(newIsles)LoftSalvage(pins[0]);
        int stand=87,start=140;
        for(int x=start-1;x<start+65;x++)for(int y=stand-3;y<=stand;y++){
            Tile t=T.tile[x,y];t.HasTile=y==stand;t.TileType=TileID.Stone;
        }
        var hinge=typeof(WorldGen).GetMethod("SwitchMB",hidden);
        int type=ModContent.TileType<ReefCases>();
        for(int i=0;i<20;i++){
            var box=new Item(Id("Box",i));
            Check(box.createTile==type&&box.placeStyle==i,"case style "+i);
            Check(T.recipe.Take(Recipe.numRecipes).Any(r=>r.createItem.type==box.type&&r.requiredItem.Any(x=>x.type==Id("Trinket",i))),"music box recipe "+i);
            int x=start+i*3;
            WorldGen.PlaceObject(x,stand-1,type,true,i);
            Tile src=T.tile[x,stand-2];
            Check(src.HasTile&&src.TileType==type&&src.TileFrameX==0&&src.TileFrameY==i*36,"object placement "+i+" "+src.TileFrameX+","+src.TileFrameY);
            Check(TileObjectData.GetTileStyle(src)==i,"closed index "+i);
            hinge.Invoke(null,new object[]{x+1,stand-1});
            for(int dx=0;dx<2;dx++)for(int dy=0;dy<2;dy++){
                var t=T.tile[x+dx,stand-2+dy];
                Check(t.TileFrameX==36+dx*18,"music started "+i+" x "+t.TileFrameX);
                Check(TileObjectData.GetTileStyle(t)==i,"open index "+i);
            }
            hinge.Invoke(null,new object[]{x,stand-2});
            Check(src.TileFrameX==0,"stopped "+i);
            foreach(var drop in T.ActiveItems)drop.active=false;
            WorldGen.KillTile(x+1,stand-2);
            Check(T.item.Any(t=>t.active&&t.type==box.type),"box pickup "+i+" "+string.Join(",",T.item.Where(t=>t.active).Select(t=>t.type)));
        }
        Write("All 20 music box recipes, placements, native toggle twice and pick-ups PASS.");
    }
}
