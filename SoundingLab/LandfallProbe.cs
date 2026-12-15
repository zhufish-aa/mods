using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe
{
    static void FieldSnapshot(Crossing path,int i)
    {
        using var bytes=new MemoryStream();
        using(var w=new BinaryWriter(bytes,System.Text.Encoding.UTF8,true))path.NetSend(w);
        int old=ActiveStat("Seed");
        Check(bytes.Length==(i==19?166:165)&&(bytes.ToArray()[107]&128)!=0&&old is >=0 and <128,"field packet shape "+i);
        bytes.Position=0;
        using var reader=new BinaryReader(bytes);
        path.NetReceive(reader);
        Check((bool)GetPass("Offshore")&&old==ActiveStat("Seed")&&ActiveStat("Route")==i&&
              ActiveStat("Elapsed")==-66,"field packet echo "+i);
    }
    void ChartRoundtrip(Landfall coast,int charted)
    {
        Check(!Landfall.Site(-1,out _)&&!Landfall.Site(20,out _)&&!Landfall.Has(31),"bounded survey");
        Check(Landfall.Stamps==charted,"all field stamps");
        uint mask=Landfall.Passport;
        var book=new TagCompound();
        coast.SaveWorldData(book);coast.ClearWorld();
        Check(Landfall.Stamps==0,"passport reset");
        coast.LoadWorldData(book);
        Check(Landfall.Passport==mask,"passport save");
        using var b=new MemoryStream();
        using(var w=new BinaryWriter(b,System.Text.Encoding.UTF8,true))coast.NetSend(w);
        coast.ClearWorld();b.Position=0;
        using(var r=new BinaryReader(b,System.Text.Encoding.UTF8,true))coast.NetReceive(r);
        Check(Landfall.Passport==mask&&b.Length==4+2*Landfall.Samples,"survey network roundtrip");
        var spawn=new Vector2(T.spawnTileX*16+8,T.spawnTileY*16-21);
        actor.Center=spawn;actor.velocity=Vector2.Zero;
        Check(!Landfall.SafeLanding(actor,Vector2.Zero)&&!Landfall.SafeLanding(actor,new Vector2(float.NaN)),"bad landing");
        for(int i=0;i<20;i++){
            if(!Landfall.Has(i))continue;
            Check(Landfall.Site(i,out var site)&&!Landfall.At(i,spawn),"field destination valid "+i);
            Check(Landfall.Berth(actor)&&Landfall.CanFerry(actor,i),"board from spawn "+i);
            actor.hostile=true;Check(!Landfall.CanFerry(actor,i),"no PvP escape");actor.hostile=false;
            actor.Center=site;Check(!Landfall.CanFerry(actor,i),"same berth");
            actor.Center=spawn;
        }
        // A forged wake never sets progress. A real trip needs a connected socket.
        var nav=actor.GetModPlayer<Navigator>();
        var throttle=typeof(Navigator).GetField("Throttle",System.Reflection.BindingFlags.Instance|
             System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Public);
        var old=throttle.GetValue(nav);
        try{
            foreach(var p in new byte[]{67,68}){JipSend(0,p);JipSend(0,p,225);JipSend(0,p,0);}
            throttle.SetValue(nav,0);
            var path=ModContent.GetInstance<Crossing>();
            for(int s=0;s<111;s++)path.PostUpdateEverything();
            JipSend(0,61,128,0);
            Check(!(bool)GetPass("Running")&&actor.Center==spawn&&Landfall.Passport==mask,"forged ferry and remote field launch");
        }finally{throttle.SetValue(nav,old);}
        Write($"Landfall: {charted}/20 site launches, passports, bonus stacks, world and network save, start refusals, port and ferry checks. Simulated server only.");
    }
}
