using Aftertides;
using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using T=Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe {
    void Witness(){
        var ledger=ModContent.GetInstance<ReefLedger>();
        Check(ReefLedger.Adornments==1&&ReefLedger.InTune(0)&&!ReefLedger.InTune(3),"Countertide grants one seal even on first victory");
        for(int i=0;i<20;i++)Check(ReefLedger.Wins(i)==1&&ReefLedger.Best(i)>0,"charted record "+i);
        var first=new TagCompound();
        ledger.SaveWorldData(first);
        ledger.ClearWorld();Check(ReefLedger.Wins(4)==0&&ReefLedger.Adornments==0,"ledger reset");
        ledger.LoadWorldData(new TagCompound());Check(ReefLedger.Wins(19)==0,"legacy save");
        ledger.LoadWorldData(first);
        Check(ReefLedger.Adornments==1&&ReefLedger.Wins(7)==1,"ledger archive");
        var won=typeof(ReefLedger).GetMethod("WriteVictory",BindingFlags.Static|BindingFlags.NonPublic);
        int best=ReefLedger.Best(0);
        won.Invoke(null,new object[]{0,best+60,false});
        Check(ReefLedger.Best(0)==best&&ReefLedger.Wins(0)==2,"slower win");
        won.Invoke(null,new object[]{0,best-30,true});
        Check(ReefLedger.Best(0)==best-30&&ReefLedger.Wins(0)==3&&ReefLedger.Adornments==1,"faster win");
        for(int i=1;i<20;i++)won.Invoke(null,new object[]{i,4489+i,true});
        Check(ReefLedger.Adornments==20,"all duets");
        using var bytes=new MemoryStream();
        using(var w=new BinaryWriter(bytes,System.Text.Encoding.UTF8,true))ledger.NetSend(w);
        ledger.ClearWorld();bytes.Position=0;
        using(var r=new BinaryReader(bytes))ledger.NetReceive(r);
        Check(ReefLedger.Adornments==20&&ReefLedger.Wins(0)==3&&ReefLedger.Best(0)==best-30,"ledger network");
        ledger.LoadWorldData(first);
        Item crown=new Item(ModContent.ItemType<Diadem>());
        var layer=ModContent.GetInstance<Wreath>();
        var d=new PlayerDrawSet{drawPlayer=actor};
        var nav=actor.GetModPlayer<Navigator>();
        nav.ResetEffects();crown.ModItem.UpdateAccessory(actor,true);Check(!layer.GetDefaultVisibility(d),"hidden vanity");
        crown.ModItem.UpdateVanity(actor);Check(layer.GetDefaultVisibility(d),"vanity visible");
        nav.ResetEffects();Check(!layer.GetDefaultVisibility(d),"vanity unequip");
        int[] counts={0,1,5,10,15,20};
        if(device!=null){
            device.SetRenderTarget(target);
            device.Clear(new Color(18,34,57));
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            for(int k=0;k<counts.Length;k++)for(int frame=0;frame<8;frame++){
                int amt=counts[k];var cache=new List<DrawData>();
                Check(Wreath.Row(amt)==k,"stages of crown");
                Wreath.Compose(cache,new Vector2(125+frame*146,80+100*k),amt,frame,0,1);
                foreach(var item in cache)item.Draw(batch);
            }
            Save("Wreath-validation");
        }
        Write("Records: best times and duets, legacy save, rematch, network, diadem stages & equip/hide PASS.");
    }
}
