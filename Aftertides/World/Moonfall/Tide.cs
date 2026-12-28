using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static Aftertides.Wildlife.Species;

namespace Aftertides;

// Only the invitation and the unopened cache survive leaving the mainland.
// Live counts come from tagged NPCs. A despawn frees a slot without awarding a kill.
public sealed partial class Moonfall : ModSystem
{
    const byte StateCode=214;
    static readonly Wildlife.Species[][] Surf={
        new[]{Moth,Frog,Owl,Scorpion,Moth,Owl},
        new[]{Hound,Cap,Warden,Owl,Hound,Eel,Scorpion,Warden,Eel}
    };
    static bool offered;
    static int wave,kills,wait,absence,scout,lead=-1,serial;
    static Point cache;
    internal static bool Running=>wave>0&&Reflection.Here;
    internal static bool Duel=>wave==3&&Reflection.Here;
    internal static string Status=>Duel?Atlas.L("裂月巨螯","Lunar Breaker"):
        Atlas.L("月裂残潮","Moonbreak")+"   "+wave+"/2    "+kills+" / "+Surf[wave-1].Length;
    internal static Vector2 Treasure=>cache==default?default:new Vector2(cache.X*16+8,cache.Y*16-15);
    public override void ClearWorld(){
        dusk=rift=0;offered=false;wave=kills=wait=absence=scout=serial=0;lead=-1;cache=default;
    }
    public override void SaveWorldData(TagCompound t){
        if(offered)t["invitation.v1"]=true;
        if(cache!=default)t["pit.v1"]=(cache.X<<16)|cache.Y;
    }
    public override void LoadWorldData(TagCompound t){
        offered=t.GetBool("invitation.v1");
        cache=ReadPit(t.GetInt("pit.v1"));
    }
    static Point ReadPit(int value){
        int x=value>>16,y=value&65535;
        return WorldGen.InWorld(x,y,10)?new Point(x,y):default;
    }
    public override void NetSend(BinaryWriter w){
        w.Write((byte)wave);w.Write((byte)kills);w.Write((cache.X<<16)|cache.Y);
    }
    public override void NetReceive(BinaryReader r){
        int next=r.ReadByte(),count=r.ReadByte();var chest=ReadPit(r.ReadInt32());
        if(next>3||next is 1 or 2&&count>Surf[next-1].Length)return;
        wave=next;kills=count;cache=chest;
    }
    internal static bool Receive(BinaryReader r,int code){
        if(code!=StateCode)return false;
        if(Main.netMode==NetmodeID.MultiplayerClient&&Reflection.Here&&r.BaseStream.Length-r.BaseStream.Position==6)
            ModContent.GetInstance<Moonfall>().NetReceive(r);
        return true;
    }
    static void Publish(){
        if(Main.netMode!=NetmodeID.Server)return;
        var system=ModContent.GetInstance<Moonfall>();
        var w=system.Mod.GetPacket();w.Write(StateCode);system.NetSend(w);w.Send();
    }
    static bool Outdoors(Player p){
        if(!Othersea.HasLamp(p)||p.Center.Y>16*(Main.worldSurface+8))return false;
        var pt=p.Center.ToTileCoordinates();
        if(!WorldGen.InWorld(pt.X,pt.Y,24))return false;
        // Allow tree crowns, background walls and platforms, but not a cave roof.
        for(int y=pt.Y-2;y>pt.Y-24;y--)if(WorldGen.SolidTile(pt.X,y))return false;
        return true;
    }
    internal static bool CanRing(Player p)=>Reflection.Here&&NPC.downedMoonlord&&!Running&&
        !Atlas.Busy()&&Outdoors(p);
    internal static void Start(Player p){
        if(Main.netMode==NetmodeID.MultiplayerClient||!CanRing(p))return;
        offered=true;wave=1;lead=p.whoAmI;wait=70;kills=serial=absence=0;
        Publish();
    }
    public override void PostUpdateEverything(){
        if(Main.netMode!=NetmodeID.MultiplayerClient&&Reflection.Here&&NPC.downedMoonlord)Tick();
    }
    static void Tick(){
        if(!Running){
            if(offered||Atlas.Busy())return;
            foreach(var p in Main.ActivePlayers){
                if(Math.Abs(p.Center.X-Main.spawnTileX*16)<380||!Outdoors(p))continue;
                if(++scout>=420)Start(p);
                break;
            }
            return;
        }
        if(Atlas.Busy()){Stop();return;}
        Player target=lead>=0?Main.player[lead]:null;
        if(target==null||!Othersea.HasLamp(target)||target.Center.Y>16*(Main.worldSurface+26)){
            target=null;
            foreach(var p in Main.ActivePlayers)if(Outdoors(p)){target=p;lead=p.whoAmI;break;}
            if(target==null){if(++absence>240)Stop();return;}
        }
        absence=0;
        if(wait>0){wait--;return;}
        int alive=0;
        foreach(var n in Main.ActiveNPCs){
            if(n.ModNPC is MoonClaw)return;
            if(n.ModNPC is Forager {InSurge:true}){
                if(Vector2.DistanceSquared(n.Center,target.Center)>2100*2100){
                    n.active=false;
                    if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,n.whoAmI);
                }else alive++;
            }
        }
        if(Duel){
            var at=MoonClaw.Perch(target.Center+new Vector2(target.direction*340,-24));
            int slot=NPC.NewNPC(target.GetSource_Misc("Moonbreak"),(int)at.X,(int)at.Y+32,
                ModContent.NPCType<MoonClaw>(),Target:target.whoAmI);
            if(slot<Main.maxNPCs){Main.npc[slot].netUpdate=true;wait=20;}
            return;
        }
        var list=Surf[wave-1];
        if(alive>=wave+3||kills+alive>=list.Length)return;
        var species=list[kills+alive];
        // A blocked approach must not strand a ground hunter behind a cliff.
        int sign=(serial++%2==0?1:-1);
        for(int i=0;i<10;i++){
            var type=i<4?species:Owl;
            var at=target.Center+new Vector2(sign*(384+Main.rand.Next(180)),-Main.rand.Next(80,200));
            sign=-sign;
            if(!WorldGen.InWorld((int)at.X/16,(int)at.Y/16,24))continue;
            if(!Wildlife.Airborne(type))at=MoonClaw.Perch(at)+new Vector2(0,25);
            if(Collision.SolidCollision(at-new Vector2(26,22),52,44)||
               !Collision.CanHitLine(at,1,1,target.Center,1,1))continue;
            int slot=NPC.NewNPC(target.GetSource_Misc("Moonbreak"),(int)at.X,(int)at.Y,
                Wildlife.Id(type),Target:target.whoAmI);
            if(slot>=Main.maxNPCs)break;
            var n=Main.npc[slot];
            ((Forager)n.ModNPC).InSurge=true;n.netUpdate=true;
            wait=wave==1?32:21;
            return;
        }
        wait=15;
    }
    internal static void Credit(){
        if(Main.netMode==NetmodeID.MultiplayerClient||!Running||Duel)return;
        if(++kills>=Surf[wave-1].Length){wave++;kills=0;wait=Duel?80:53;}
        Publish();
    }
    internal static void Stop(){
        wave=kills=wait=absence=0;lead=-1;
        foreach(var n in Main.ActiveNPCs)if(n.life>0&&n.ModNPC is (MoonClaw or Forager {InSurge:true})){
            n.active=false;
            if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,n.whoAmI);
        }
        foreach(var q in Main.ActiveProjectiles)
            if(q.ModProjectile is MoonShaft or ClawJet or SkipMine or TideGlass or MoonRain or MoonShard or MoonSpine or WildShot {FromSurge:true})q.Kill();
        Publish();
    }
}

public abstract partial class Forager
{
    internal bool InSurge;
    public override void SendExtraAI(BinaryWriter writer)=>writer.Write(InSurge);
    public override void ReceiveExtraAI(BinaryReader reader)=>InSurge=reader.ReadBoolean();
    public override void OnKill(){if(InSurge)Moonfall.Credit();}
}
