using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader.IO;
using Aftertides;
using static Terraria.ModLoader.ModContent;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    // The normal-world route must work with Subworld Library absent.
    static void WhaleBeds(){
        Check(DeepReef.Present,"this seed needs a deep reef");
        var beds=GetInstance<MarrowBeds>();
        T.netMode=NetmodeID.SinglePlayer;
        T.hardMode=NPC.downedMoonlord=true;
        var area=DeepReef.Extent;
        int bone=TileType<WhaleBone>(),ore=TileType<MarrowVein>();
        var before=new int[area.Width,area.Height];
        for(int x=0;x<area.Width;x++)for(int y=0;y<area.Height;y++){
            Tile t=T.tile[x+area.Left,y+area.Top];
            before[x,y]=t.HasTile?t.TileType:-1;
        }
        void Song(bool yes)=>typeof(DeepReef).GetProperty("Chorus",All).SetValue(null,yes);
        void Locked(string name){
            for(int i=0;i<area.Width;i++)beds.PostUpdateWorld();
            var tag=new TagCompound();beds.SaveWorldData(tag);
            Check(tag.Count==0,name);
        }
        Mark(0x3fff);
        Song(false);Locked("Orchestra before chorus");
        typeof(DeepReef).GetProperty("Upwelling",All).SetValue(null,true);
        Call("DeepReef","Answer",true);
        Check(DeepReef.Chorus,"all three original ribs answer");
        Mark(0x1fff);Locked("chorus before Orchestra");
        Mark(0x3fff);
        for(int i=0;i<area.Width;i++)beds.PostUpdateWorld();
        int count=0;Point at=default;
        for(int x=0;x<area.Width;x++)for(int y=0;y<area.Height;y++){
            Tile t=T.tile[x+area.Left,y+area.Top];
            if(before[x,y]==(t.HasTile?t.TileType:-1))continue;
            Check(t.HasTile&&t.TileType==ore&&before[x,y]==bone,"only ossuary rock changes");
            count++;at=new Point(x+area.Left,y+area.Top);
        }
        Log($"Whale beds {area} yield {count} cells");
        Check(count>=23,"enough for one full set, accessory and instrument");
        for(int i=0;i<3;i++)Check((bool)Call("DeepReef","Survives",DeepReef.Rib(i),2),"choir platforms preserved");
        var tag=new TagCompound();beds.SaveWorldData(tag);
        int initial=Loot<AbyssalMarrow>();
        WorldGen.KillTile(at.X,at.Y);
        Check(Loot<AbyssalMarrow>()==initial+1,"harvest in home world");
        beds.ClearWorld();beds.LoadWorldData(tag);
        for(int i=0;i<area.Width;i++)beds.PostUpdateWorld();
        Check(!T.tile[at.X,at.Y].HasTile,"empty after reloading frontier");
        Log("Real deep reef choir, mineral host, drops and saved frontier passed");
    }
}
