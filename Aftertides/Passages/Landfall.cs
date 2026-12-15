using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.ID;
using Terraria.Map;
using Terraria.UI;
using Terraria.Audio;
using static Aftertides.Atlas;

namespace Aftertides;

// The chart records actual lighthouses in THIS world. No fake islands on imported saves.
// Arriving alone is not enough to earn a passage stamp: the full event must be completed
// on its own landing, under the same server authority as an ordinary passage.
public sealed class Landfall:ModSystem
{
    const byte Ferry=67, Wake=68;
    public static uint Passport{get;private set;}
    internal static int Tracked=-1;

    public static int Stamps=>System.Numerics.BitOperations.PopCount(Passport);
    public static bool Has(int i)=>(uint)i<20&&(Passport&(1u<<i))!=0;
    internal static void Stamp(int i){
        if(Main.netMode==NetmodeID.MultiplayerClient||!Voyage.Cleared(i)||Crossing.Stars(i)==0)return;
        Passport|=1u<<i;
        if(!Main.dedServ&&Tracked==i)Tracked=-1;
    }
    public override void ClearWorld(){ Passport=0;Tracked=-1;chartFresh=false;Array.Clear(Survey); }
    public override void SaveWorldData(TagCompound t){if(Passport!=0)t["landfalls.1"]=(int)Passport;}
    public override void LoadWorldData(TagCompound t){Passport=(uint)t.GetInt("landfalls.1")&0xfffffu;}
    public const int Samples=158;
    internal static readonly ushort[] Survey=new ushort[Samples];
    bool chartFresh;
    // A coarse skyline only. Sampling from the surface upwards avoids revealing
    // chests, ores, tunnels, connected player builds, liquids or unexplored rooms.
    void ReadCoast(){
        if(chartFresh||Main.netMode==NetmodeID.MultiplayerClient||Main.maxTilesX<400||Main.worldSurface<24)return;
        int top=Math.Max(24,(int)(Main.worldSurface*.54));
        int bottom=Math.Min(Main.maxTilesY-28,(int)Main.worldSurface+48);
        for(int j=0;j<Samples;j++){
            int x=Math.Clamp((int)((j+.5f)*Main.maxTilesX/Samples),26,Main.maxTilesX-26);
            int floor=(int)Main.worldSurface;
            for(int y=top;y<bottom;y++){
                if(!WorldGen.SolidTile(x,y)||!WorldGen.SolidTile(x,y+1)||!WorldGen.SolidTile(x,y+3))continue;
                floor=y;break;
            }
            Survey[j]=(ushort)floor;
        }
        chartFresh=true;
    }
    public override void PostUpdateWorld()=>ReadCoast();
    public override void NetSend(BinaryWriter w){ReadCoast();w.Write(Passport);foreach(ushort i in Survey)w.Write(i);}
    public override void NetReceive(BinaryReader r){
        for(int j=-1;j<Samples;j++){
            if(j<0){
                uint a=r.ReadUInt32()&0xfffffu;
                if(!Has(Tracked)&&Tracked>=0&&(a&(1u<<Tracked))!=0)Tracked=-1;
                Passport=a;
            }else Survey[j]=(ushort)Math.Clamp((int)r.ReadUInt16(),0,Main.maxTilesY);
        }
        chartFresh=true;
    }

    public static string Place(int i)=>i switch{
        0=>L("潮池","Tidal Nursery"), 1=>L("苇灯驿 · 初访","Reedlight · Arrival"), 2=>L("燕帆驿","Swallows' Eyrie"),
        3=>L("金缮窑庭","Mended Kiln"), 4=>L("热炉","Cinder Kiln"), 5=>L("雪鹿浅滩","Frosthart Strand"),
        6=>L("翻水楼","Reversing Mill"), 7=>L("红树","Mangrove Vault"),8=>L("日蚀石林","Eclipse Grove"),
        9=>L("西帆渡","Sail Quay"),10=>L("下镜井","Under-Mirror Well"),11=>L("眠鲸驿","Sleeping Whale"),
        12=>L("星轨驿","Starwheel Post"),13=>L("声管","Resonance Hall"),14=>L("蔷薇露台","Rose Terrace"),
        15=>L("苇灯驿 · 重访","Reedlight · Return"),16=>L("问星台","Star Terrace"),17=>L("守夜白塔","Vigil Tower"),
        18=>L("东衡坊","East Weighhouse"),19=>L("水灯","Lantern Depths"),_=>""
    };
    internal static int Region(int i)=>i switch {
        0 or 4 or 7 or 13 or 19=>0, 1 or 2 or 11 or 12 or 15=>1, 6 or 9 or 10 or 16 or 18=>2,_=>3
    };
    public static string Area(int i)=>Region(i) switch{
        0=>L("汐肺窟","Breathing Karst"),1=>L("云上邮路","Sky Posts"),
        2=>L("悬河埠","Hanging River"),_=>L("回潮滩","Returning Strand")
    };
    public static bool Site(int i,out Vector2 feet){
        feet=default;
        if((uint)i>=20)return false;
        bool located=Region(i) switch {
            0=>KarstWorld.Destination(i,out feet),
            1=>RelayLandfall.Destination(i,out feet),
            2=>Cloudbank.Destination(i,out feet),
            _=>Strand.Destination(i,out feet)
        };
        return located&&float.IsFinite(feet.X)&&float.IsFinite(feet.Y)&&
               WorldGen.InWorld((int)feet.X/16,(int)feet.Y/16,26);
    }
    internal static bool Here(Vector2 p,Vector2 s)=>MathF.Abs(p.X-s.X)<=112&&MathF.Abs(p.Y-s.Y)<=90;
    public static bool At(int i,Vector2 p)=>Site(i,out var a)&&Here(p,a);
    // First guidance is to the natural entrance, not a drill line through
    // unexplored rock. Once on the access rope, steer towards the room instead.
    internal static bool Approach(Player player,int i,out Vector2 aim){
        aim=default;
        if(Region(i)!=0||!KarstWorld.Present||Has(i)||KarstWorld.Inside(player.Center))return false;
        var mouth=KarstWorld.Entrance.ToVector2();
        var delta=player.Center/16-mouth;
        if(MathF.Abs(delta.X)<=6&&delta.Y>=-4)return false;
        if(delta.Y>=8&&MathF.Abs(delta.X)<110)return false;
        aim=mouth*16+new Vector2(8,-5);
        return true;
    }
    internal static string EntranceLabel=>KarstWorld.Buried?L("浅埋井口","Buried wellhead"):L("海岸吊索","Coastal rope");
    internal static bool Track(Player p,int i){
        if(i==Tracked){Tracked=-1;return true;}
        if(!Site(i,out var at))return false;
        Tracked=i;Crossing.AnchorNotice=0;
        return true;
    }
    internal static string Direction(Player player,Vector2 at){
        var v=(at-player.Center)/16;
        if(Here(at,player.Center))return L("已靠岸 · 打开图志启航","Docked · open the Atlas");
        int x=(int)MathF.Round(MathF.Abs(v.X)), y=(int)MathF.Round(MathF.Abs(v.Y));
        string a=x==0?"":(v.X<0?L("西","W "):L("东","E "))+x;
        string b=y==0?"":(v.Y<0?L("上","Up "):L("下","Down "))+y;
        return a+((x>0&&y>0)?"   ":"")+b+L(" 格"," tiles");
    }
    // Travel is deliberately opt-in. Depart only from the spawn pier or a certified
    // landmark; a house post or a crafted Atlas is never a free escape from a fight.
    public static bool Berth(Player p){
        if(Vector2.DistanceSquared(p.Bottom,new Vector2(Main.spawnTileX*16+8,Main.spawnTileY*16))<16*16*16*16)return true;
        for(int j=0;j<20;j++)if(Has(j)&&At(j,p.Center))return true;
        return false;
    }
    internal static bool OnAnotherTrip(Player p)=>p.GetModPlayer<SkyCrew>().Mission>=0||p.GetModPlayer<PostHand>().Route>=0||
        p.GetModPlayer<HomeGuide>().Leg>=0||p.GetModPlayer<KarstDiver>().Stage!=0||p.GetModPlayer<RainJourney>().Dock>=0;
    public static bool CanFerry(Player p,int i){
        if(p==null||!p.active||p.dead||p.ghost||p.hostile||p.mount.Active||p.grapCount>0||p.pulley||
           p.gravDir<0||p.frozen||p.stoned||p.webbed||p.noItems||!p.HasItem(ModContent.ItemType<TideAtlas>()))return false;
        if(!Has(i)||!Voyage.Cleared(i)||Crossing.Stars(i)==0||Crossing.Running||Busy()||Main.invasionType>0||
           Main.pumpkinMoon||Main.snowMoon||Main.eclipse)return false;
        if(OnAnotherTrip(p))return false;
        if(!Site(i,out var point)||Here(point,p.Center)||!Berth(p))return false;
        foreach(var n in Main.ActiveNPCs){
            if(n.friendly||n.townNPC||n.damage<=0||n.dontTakeDamage)continue;
            if(Vector2.DistanceSquared(n.Center,p.Center)<300*300||Vector2.DistanceSquared(n.Center,point)<196*196)return false;
        }
        return true;
    }
    public static bool SafeLanding(Player p,Vector2 point){
        int width=p.width,height=p.height;
        if(width<12||height<26||height>80||width>80)return false;
        Vector2 top=point+new Vector2(-width*.5f,21-height);
        if(!float.IsFinite(point.X)||!float.IsFinite(point.Y)||!WorldGen.InWorld((int)point.X/16,(int)point.Y/16,26)||
            Collision.SolidCollision(top,width,height)||Collision.LavaCollision(top,width,height)||
            Collision.WetCollision(top,width,height))return false;
        if(Collision.TileCollision(top,new Vector2(0,3),width,height).Y>1f)return false;
        for(int x=(int)top.X/16;x<=(int)(top.X+width-1)/16;x++)
        for(int y=(int)top.Y/16;y<=(int)(top.Y+height+1)/16;y++){
            var tile=Main.tile[x,y];
            if(tile.HasUnactuatedTile && (tile.TileType is TileID.Spikes or TileID.WoodenSpikes or TileID.LandMine or TileID.Hellstone or TileID.Meteorite||
               TileID.Sets.TouchDamageHot[tile.TileType]||TileID.Sets.TouchDamageImmediate[tile.TileType]>0))return false;
        }
        return true;
    }
    public static bool Sail(Player p,int i){
        if(Main.netMode==NetmodeID.MultiplayerClient||!CanFerry(p,i)||!Site(i,out var point)||!SafeLanding(p,point))return false;
        Vector2 goal=point+new Vector2(-p.width*.5f,21-p.height);
        if(Main.netMode==NetmodeID.Server){
            if(Netplay.Clients?[p.whoAmI]?.Socket?.IsConnected()!=true)return false;
            RemoteClient.CheckSection(p.whoAmI,goal,1);
        }
        p.velocity=Vector2.Zero;
        p.Teleport(goal,TeleportationStyleID.RodOfDiscord);
        p.fallStart=p.fallStart2=(int)(goal.Y/16);
        if(Main.netMode==NetmodeID.Server){
            NetMessage.SendData(MessageID.TeleportEntity,-1,-1,null,0,p.whoAmI,goal.X,goal.Y,TeleportationStyleID.RodOfDiscord);
            NetMessage.SendData(MessageID.PlayerControls,-1,-1,null,p.whoAmI);
            WakeMessage(p,i);
        }else{
            Tracked=i;
            Soundboard.Chime(point,3);
        }
        return true;
    }
    static void WakeMessage(Player p,int i){
        if(Netplay.Clients?[p.whoAmI]?.Socket?.IsConnected()!=true)return;
        var m=ModContent.GetInstance<Aftertides>().GetPacket();
        m.Write(Wake);m.Write((byte)i);m.Send(p.whoAmI);
    }
    internal static string CannotSail=>L("在出生点或已盖印的站点乘船。先下坐骑，并确认两端没有危险。",
        "Board at spawn or a stamped port. Dismount and check that both ends are safe.");
    internal static void Request(Player p,int i){
        if(Main.netMode==NetmodeID.MultiplayerClient){
            var m=ModContent.GetInstance<Aftertides>().GetPacket();m.Write(Ferry);m.Write((byte)i);m.Send();
        }else if(!Sail(p,i))Main.NewText(CannotSail,Color.SandyBrown);
    }
    internal static bool Packet(BinaryReader r,int op,int who){
        if(op!=Ferry&&op!=Wake)return false;
        if(r.BaseStream.Position>=r.BaseStream.Length)return true;
        int i=r.ReadByte();
        if(Main.netMode==NetmodeID.MultiplayerClient&&op==Wake){
            if(i<20){Tracked=i;Main.LocalPlayer.velocity=Vector2.Zero;Soundboard.Chime(Main.LocalPlayer.Center,3);}
            else Main.NewText(CannotSail,Color.SandyBrown);
        }
        if(Main.netMode==NetmodeID.Server&&op==Ferry&&(uint)who<Main.maxPlayers){
            Player p=Main.player[who];
            if(!p.active||p.dead||p.ghost||i>=20)return true;
            var n=p.GetModPlayer<Navigator>();
            if(n.Throttle>0)return true;
            n.Throttle=75;
            if(!Sail(p,i))WakeMessage(p,255);
        }
        return true;
    }
}

public sealed class LandfallLayer:ModMapLayer
{
    public override void Draw(ref MapOverlayDrawContext context,ref string text)
    {
        int i=Landfall.Tracked;
        if(Main.gameMenu||Main.dedServ||!Landfall.Site(i,out var post))return;
        var player=Main.LocalPlayer;
        bool approach=Landfall.Approach(player,i,out var entry);
        if(approach)post=entry;
        var result=context.Draw(Ink.Art("Heritage/"+Data[i].Key),post/16-new Vector2(0,6),Alignment.Center);
        if(result.IsMouseOver)text=Landfall.Area(i)+" · "+(approach?Landfall.EntranceLabel:Landfall.Place(i))+"\n"+Landfall.Direction(player,post);
    }
}
