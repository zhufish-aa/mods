using System;
using System.Reflection;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    static bool running;
    static bool CombatLog => false;
    static bool daylight => true;
    static bool wallTest => false;
    static void Check(bool pass,string what)
    {
        if (!pass) throw new Exception("FAILED: "+what);
    }
    static readonly Type Harbour = typeof(HarbourWorld);
    static object Value(string name) => Harbour.GetProperty(name,All) is PropertyInfo prop ?
        prop.GetValue(null) : Harbour.GetField(name,All).GetValue(null);
    static void Set(string name,object val)
    {
        if (Harbour.GetProperty(name,All) is PropertyInfo prop) prop.SetValue(null,val);
        else Harbour.GetField(name,All).SetValue(null,val);
    }
    static object Key(string group,string part) => Enum.Parse(TypeOf(group),part);
    static object SiteKey(string part) => Key("ChartPoint",part);
    static Point Site(string key) => (Point)Call("HarbourWorld","Site",SiteKey(key));
    static object Invoke(string name,params object[] args) => Call("HarbourWorld",name,args);

    static void Survey(bool old)
    {
        var cabin = Site("Cabin"); var grotto=Site("Salt"); var pool=Site("Sky");
        Log($"World {T.worldName} {T.maxTilesX}x{T.maxTilesY}: ship {cabin}, cave {grotto}, sky {pool}.");
        Log($"Karst {KarstWorld.Entrance}, mouth {DeepReef.Mouth}.");
        if (old) {
            Check(cabin==default && grotto==default && pool==default,"old save untouched");
            return;
        }
        Check(cabin!=default && grotto!=default && pool!=default,"all three landings");
        void Relic(Point q,int w,int h,int id)
        {
            for (int u=0;u<w;u++)
            for (int v=0;v<h;v++) {
                var tile=T.tile[q.X+u,q.Y+v];
                Check(tile.HasTile && tile.TileType==id && tile.TileFrameX==18*u && tile.TileFrameY==18*v,"relic on disk "+q);
            }
        }
        Relic(cabin,3,2,ModContent.TileType<CaptainsLock>());
        Relic(grotto,4,3,ModContent.TileType<MotherSalt>());
        for(int row=-1;row<=7;row++) {
            var rung=T.tile[cabin.X+23,cabin.Y+row];
            Check(rung.HasTile && rung.TileType==ModContent.TileType<Rungs>() &&
                T.tileRope[rung.TileType] && !T.tileSolid[rung.TileType],
                $"usable hatch ladder r={row} exists={rung.HasTile} type={rung.TileType} expected={ModContent.TileType<Rungs>()}");
        }
        foreach(var deck in new[]{(cabin,3,2),(grotto,4,3)}) {
            (Point p,int w,int h)=deck;
            for(int k=0;k<w;k++)Check(WorldGen.SolidTile(p.X+k,p.Y+h),"undercut relic");
        }
        int count=0;
        bool hold=false,shelf=false;
        foreach(var ch in T.chest) if (ch!=null && ch.item[2]?.ModItem is InletCrate) {
            var pos=new Point(ch.x,ch.y);
            if(pos==cabin+new Point(14,6))hold=ch.item[0].ModItem is TideCockle;
            if(pos==grotto+new Point(-22,0))shelf=ch.item[0].ModItem is SaltBlindfish;
            Log("Side cache "+ch.x+","+ch.y);
            count++;
        }
        Check(count>=2 && hold && shelf,"separate side caches and their supplies");
        foreach(var at in new[]{pool,new Point(grotto.X-19,grotto.Y+6)}) {
            int fishable=0, cols=0;
            for(int x=at.X-17;x<=at.X+17;x++){
                if(T.tile[x,at.Y].LiquidAmount==0)continue;
                cols++;
                int y=at.Y;
                while(y<at.Y+30&&T.tile[x,y].LiquidAmount>0 && !WorldGen.SolidTile(x,y)){
                    fishable++; y++;
                }
            }
            Check(fishable>=300 && cols>=25,"full fishing power at "+at);
            Check(Call("Fisheries","At",at.X,at.Y).ToString()==(at==pool?"Sky":"Karst"),"fishery address");
            Log("Fishing "+at+" columns="+cols+" ordinary water="+fishable+" site="+Call("Fisheries","At",at.X,at.Y));
        }
        Log("Full sites "+(cabin!=default && grotto!=default && pool!=default && count>=2));
    }
    partial void Run()
    {
        string mode=Environment.GetEnvironmentVariable("HARBOUR_MODE");
        // Older reef saves predate the ship ladder. This mode only exercises their mineral upgrade.
        if(mode=="marrow"){WhaleBeds();return;}
        Survey(mode=="legacy");
        if(mode=="play"||mode=="legacy") Test(mode=="legacy");
        if(mode=="stage") { Init(); Film(); }
        if(mode=="contact") TestContact();
        if(mode=="dodge" && Environment.GetEnvironmentVariable("HARBOUR_COUNTER")=="1")Counterfire(false);
        else if(mode=="dodge") Evasion();
        if(mode=="pier") Scaffolds();
    }
    partial void Test(bool old);
    partial void Film();
}
