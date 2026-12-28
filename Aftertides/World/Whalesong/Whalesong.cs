using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Aftertides;

// One hunt per world. Store the first encounter, never a half-dead shoal.
// Every wave replaces escaped fish, and credits actual kills only.
public sealed class Whalesong : ModSystem
{
    const byte Call=215, State=216;
    const string Flag="whalesong.heard";
    static int wave, kills, timer, absence, invitation, turn;
    static bool heard;
    static Vector2 centre;
    static readonly int[] targets={0,10,12,16};
    internal static bool Active=>wave!=0;
    internal static bool Finale=>wave==4;
    internal static bool Host=>Main.netMode!=NetmodeID.MultiplayerClient;
    internal static bool Near(Vector2 v)=>Active&&Vector2.DistanceSquared(centre,v)<2700*2700;
    internal static string Label {
        get {
            if(Finale){
                foreach(var n in Main.ActiveNPCs)if(n.ModNPC is LanternMoray)
                    return Atlas.L("深渊提灯巨鳗","Lantern Moray")+"    "+(1+(int)n.ai[3])+" / 3    "+(int)Math.Ceiling(n.life*100d/n.lifeMax)+"%";
                return Atlas.L("深渊提灯巨鳗","Lantern Moray");
            }
            return Atlas.L("深渊鲸歌潮","Whalesong")+$"    {wave} / 3    {kills} / {targets[wave]}";
        }
    }
    public override void ClearWorld(){heard=false;wave=kills=timer=absence=invitation=turn=0;centre=default;}
    public override void SaveWorldData(TagCompound tag){if(heard)tag[Flag]=true;}
    public override void LoadWorldData(TagCompound tag)=>heard=tag.GetBool(Flag);
    public override void NetSend(BinaryWriter w){
        w.Write((byte)wave);w.Write((byte)kills);w.Write(centre.X);w.Write(centre.Y);
    }
    public override void NetReceive(BinaryReader r){
        int next=r.ReadByte(),score=r.ReadByte();
        Vector2 at=new(r.ReadSingle(),r.ReadSingle());
        if(next>4||!float.IsFinite(at.X+at.Y))return;
        wave=next;kills=score;centre=at;
    }
    static void Publish(){
        if(Main.netMode!=NetmodeID.Server)return;
        var msg=ModContent.GetInstance<Aftertides>().GetPacket();
        msg.Write(State);ModContent.GetInstance<Whalesong>().NetSend(msg);msg.Send();
    }
    internal static bool Receive(BinaryReader r,int op,int who){
        var bytes=r.BaseStream.Length-r.BaseStream.Position;
        if(op==State){
            if(bytes==10&&Main.netMode==NetmodeID.MultiplayerClient)ModContent.GetInstance<Whalesong>().NetReceive(r);
            return true;
        }
        if(op!=Call)return false;
        if(Main.netMode==NetmodeID.Server&&bytes==0&&(uint)who<Main.maxPlayers)Request(Main.player[who]);
        return true;
    }
    internal static bool Lit(Vector2 at){
        if(Othersea.Active)return Othersea.Bright(at);
        foreach(var p in Main.ActivePlayers)
            if(Othersea.HasLamp(p)&&Vector2.DistanceSquared(at,p.Center)<240*240)return true;
        return false;
    }
    static bool Quiet=>NPC.downedMoonlord&&Voyage.Cleared(13)&&!Atlas.Busy()&&!Crossing.Running&&
        HarbourWorld.Season==Watch.Calm&&!Moonfall.Running&&!Reflection.Here&&Main.invasionType==0;
    internal static bool CanCall(Player p)=>!Active&&HarbourWorld.Live(p)&&!p.frozen&&!p.stoned&&Quiet&&
        (Othersea.Active?p.Center.Y>920*16:HarbourWorld.Home&&DeepReef.ZoneAt(p.Center)==2);
    internal static void Request(Player p){
        if(p.HeldItem.ModItem is not WhaleHorn||!CanCall(p))return;
        if(Host)Start(p);
        else{
            var msg=ModContent.GetInstance<Aftertides>().GetPacket();
            msg.Write(Call);msg.Send();
        }
    }
    static void Start(Player p){
        centre=p.Center;wave=1;heard=true;kills=turn=absence=invitation=0;timer=55;Publish();
    }
    internal static Player Prey(Vector2 at){
        float best=float.MaxValue;
        Player found=null;
        foreach(var p in Main.ActivePlayers){
            if(!HarbourWorld.Live(p)||!Near(p.Center))continue;
            float distance=Vector2.DistanceSquared(at,p.Center);
            if(distance<best){found=p;best=distance;}
        }
        return found;
    }
    static void Retire(NPC n){
        n.active=false;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,n.whoAmI);
    }
    internal static void Purge(){
        foreach(var s in Main.ActiveProjectiles)if(s.ModProjectile is AbyssCast)s.Kill();
    }
    internal static void End(){
        if(!Host)return;
        wave=kills=timer=absence=0;
        foreach(var n in Main.ActiveNPCs)
            if(n.ModNPC is AbyssShoal or MorayScale or LanternMoray)Retire(n);
        Purge();Publish();
    }
    internal static void Credit(){
        if(!Host||!Active||Finale)return;
        if(++kills>=targets[wave]){
            kills=turn=0;wave++;timer=71;Purge();
        }
        Publish();
    }
    // Any beacon within the Ivory Ribs hunting ground can attract the
    // first school. No requirement to retrieve all six from other islands.
    static bool HeardAtRibs(){
        var ribs=Othersea.Ports[8].At;
        foreach(var p in Main.ActivePlayers){
            if(!Othersea.HasLamp(p)||Vector2.DistanceSquared(p.Center,ribs)>920*920)continue;
            foreach(var post in Othersea.Posts)
                if(post!=default&&Vector2.DistanceSquared(post,p.Center)<510*510){
                    if(++invitation>=300)Start(p);
                    return true;
                }
        }
        return false;
    }
    public override void PostUpdateEverything(){
        if(!Host)return;
        if(!Active){
            if(!heard&&!(Othersea.Active&&Quiet&&HeardAtRibs()))invitation=0;
            return;
        }
        if(!Quiet){End();return;}
        var player=Prey(centre);
        if(player==null){if(++absence>180)End();return;}
        absence=0;
        if(timer>0){timer--;return;}
        int alive=0;
        foreach(var n in Main.ActiveNPCs){
            if(n.ModNPC is LanternMoray)return;
            if(n.ModNPC is not AbyssShoal)continue;
            if(Vector2.DistanceSquared(player.Center,n.Center)>2000*2000)Retire(n);
            else alive++;
        }
        int side=turn%2==0?1:-1;
        var src=player.GetSource_Misc("Whalesong");
        if(Finale){
            int free=0;
            for(int i=1;i<Main.maxNPCs;i++)if(!Main.npc[i].active)free++;
            if(free<LanternMoray.Joints+1)return;
            var at=player.Center+new Vector2(415,-108);
            int slot=NPC.NewNPC(src,(int)at.X,(int)at.Y+30,ModContent.NPCType<LanternMoray>(),1,Target:player.whoAmI);
            if(slot<Main.maxNPCs&&Main.npc[slot].ModNPC is LanternMoray boss)boss.Rig();
            timer=30;
            return;
        }
        if(alive>=5+wave||kills+alive>=targets[wave])return;
        int kind=wave switch{1=>0,2=>turn%3==2?0:1,_=>(turn%4) switch{0=>2,1=>1,_=>0}};
        // Bring a school in from one side, then a second one from below.
        if(kind==0&&wave==1)side=turn%6<3?1:-1;
        var spot=player.Center+new Vector2(side*(412+turn%3*55),(turn*137%383)-205);
        if(!WorldGen.InWorld((int)spot.X/16,(int)spot.Y/16,16))spot=player.Center*2-spot;
        int index=NPC.NewNPC(src,(int)spot.X,(int)spot.Y+18,ModContent.NPCType<AbyssShoal>(),1,
            kind,0,side,turn,player.whoAmI);
        if(index>=Main.maxNPCs)return;
        Main.npc[index].netUpdate=true;
        turn++;timer=wave==1?12:18;
    }
}
