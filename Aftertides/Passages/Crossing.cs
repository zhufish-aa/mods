using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Audio;
using Terraria.DataStructures;
using System;
using System.IO;
using System.Collections.Generic;
using static System.MathF;
namespace Aftertides;

// In-world expeditions. No tile writes, temporary zones, teleports or forced boss spawns.
// Badge records are world-wide; a launch belongs to a player, steers from actual player
// positions, and never accepts coordinates, progress, time or rewards from a client.
public sealed partial class Crossing:ModSystem
{
    const int UntilTide=1120;
    const byte Start=61, Report=62, Landed=63, Leave=64, Return=65, Denial=66;
    static readonly byte[] rank=new byte[20];
    static readonly int[] record=new int[20];
    static readonly int[] voyages=new int[20];
    static readonly Vector2[] Quays=new Vector2[5];
    static readonly bool[] crew=new bool[Main.maxPlayers];
    static int stamp,orphaned,lockout;
    static int acknowledgedAge=-1;
    internal static bool Offshore{get;private set;}
    internal static int Route{get;private set;}=-1;
    internal static int Captain{get;private set;}
    internal static bool Running=>Route>=0;
    internal static int Stars(int i)=>(uint)i<20?rank[i]:0;
    public static int Completed=>Array.FindAll(rank,x=>x>0).Length;
    public static int Gold=>Array.FindAll(rank,x=>x==3).Length;
    internal static int Total(int i)=>voyages[i];
    internal static string Fastest(int i)=>record[i]==0?"--:--":$"{record[i]/3600:00}:{record[i]/60%60:00}.{record[i]%60/6}";
    internal static int Age,Step,Elapsed,Errors,Direction,Stock,Value,Other,Marker,Seed;
    internal static int Remain=>Running?Math.Max(0,Cap-Age):0;
    internal static int Cap=>Soundings.At(Route).Seconds*(Storm?44:60);
    internal static bool Storm;
    internal static bool Near(Vector2 at)=>Running&&Vector2.DistanceSquared(at,Center)<UntilTide*UntilTide;
    internal static Vector2 Center=>Quays[2];
    internal static int Chapter=>Route/5;
    internal static int Session=>stamp;
    internal static int Goal=>Soundings.At(Route).Steps;
    internal static string Banner(int i)=>Atlas.L("第 "+(i+1).ToString("00")+" 航线","Passage "+(i+1).ToString("00"));
    static bool AtSea(Player p)=>p!=null&&p.active&&!p.ghost&&!p.dead&&Near(p.Center);
    static int ownerDelay;
    internal static int Carrier{get;private set;}=255;
    public override void ClearWorld()
    {
        Recipient=Letter=Grove=-1;Route=-1;Offshore=false;Carrier=255;stamp=ownerDelay=lockout=orphaned=0;acknowledgedAge=-1;Array.Clear(rank);Array.Clear(record);Array.Clear(voyages);Array.Clear(crew);
        TideHud.ForgetPassage();
        LastOffshore=false;AnchorNotice=0;LastReturn=-1;shoreMusic=-1;
    }
    public override void SaveWorldData(TagCompound tag)
    {
        List<TagCompound> days=new();
        for(int i=0;i<20;i++)if(rank[i]>0)
            days.Add(new TagCompound{["key"]=Atlas.Data[i].Key,["medal"]=(int)rank[i],["fastest"]=record[i],["count"]=voyages[i]});
        if(Grove>=0)tag["orchard"]=Grove;
        if(Letter>=0)tag["letter"]=Letter;
        if(days.Count>0)tag["passages.v1"]=days;
    }
    public override void LoadWorldData(TagCompound tag)
    {
        Array.Clear(rank);Array.Clear(record);Array.Clear(voyages);
        Letter=tag.ContainsKey("letter")&&((uint)tag.GetInt("letter")<=1)?tag.GetInt("letter"):-1;
        Grove=tag.ContainsKey("orchard")&&((uint)tag.GetInt("orchard")<=4)?tag.GetInt("orchard"):-1;
        foreach(var row in tag.GetList<TagCompound>("passages.v1")){
            int i=Array.FindIndex(Atlas.Data,a=>a.Key==row.GetString("key"));
            if(i<0)continue;
            rank[i]=(byte)Math.Clamp(row.GetInt("medal"),0,3);record[i]=Math.Clamp(row.GetInt("fastest"),0,20000);
            voyages[i]=Math.Clamp(row.GetInt("count"),0,ushort.MaxValue);
        }
    }
    public override void NetSend(BinaryWriter w)
    {
        for(int i=0;i<20;i++){w.Write(rank[i]);w.Write((ushort)record[i]);w.Write((ushort)voyages[i]);}
        w.Write((sbyte)Grove);w.Write((sbyte)Letter);
        WriteWave(w,true);
    }
    public override void NetReceive(BinaryReader r)
    {
        for(int i=0;i<20;i++){rank[i]=(byte)Math.Min(3,(int)r.ReadByte());record[i]=r.ReadUInt16();voyages[i]=r.ReadUInt16();}
        Grove=r.ReadSByte();if((uint)Grove>4)Grove=-1;
        Letter=r.ReadSByte();if((uint)Letter>1)Letter=-1;
        AcceptWave(r,false);
    }
    internal static bool LastOffshore;
    internal static int AnchorNotice,LastReturn=-1,LastTier,LastReward,LastTime;
    internal static void Invitation(int i)
    {
        if(Main.dedServ||Main.gameMenu)return;
        LastOffshore=false;AnchorNotice=535;LastReturn=i;LastTier=-1;LastReward=LastTime=0;
        SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/SurgeVictory"){Volume=.54f,MaxInstances=1});
    }
    internal static void Arrival(int i,Vector2 at){
        if(Main.netMode==NetmodeID.Server){
            ModPacket p=NewPacket(Landed);p.Write((byte)i);p.Write(at.X);p.Write(at.Y);p.Send();
        } else if(Vector2.DistanceSquared(Main.LocalPlayer.Center,at)<3000*3000)Invitation(i);
    }
    static ModPacket NewPacket(byte code){var p=ModContent.GetInstance<Aftertides>().GetPacket();p.Write(code);return p;}
    static void WriteWave(BinaryWriter w,bool complete)
    {
        w.Write((sbyte)Route);if(!Running)return;
        w.Write((ushort)stamp);w.Write((byte)Captain);w.Write(Storm);w.Write((byte)(Seed|(Offshore?128:0)));
        w.Write((ushort)Age);w.Write((byte)Step);w.Write((short)Elapsed);w.Write((ushort)Errors);
        w.Write((short)Stock);w.Write((short)Value);w.Write((short)Other);w.Write((short)Marker);w.Write((byte)Carrier);
        if(Route==19)w.Write((sbyte)Recipient);
        w.Write(complete);
        if(complete)foreach(var v in Quays){w.Write(v.X);w.Write(v.Y);}
    }
    static void ReadWave(BinaryReader r)=>AcceptWave(r,true);
    static void AcceptWave(BinaryReader r,bool standalone)
    {
        // A packet carries exactly one report. The world snapshot is an embedded
        // report, followed by other mod data. Consume no part of the following mod.
        long left=r.BaseStream.Length-r.BaseStream.Position;
        if(left<1)return;
        int n=r.ReadSByte();
        if(n==-1){
            if(standalone&&left!=1)return;
            Route=-1;Offshore=false;Recipient=-1;acknowledgedAge=-1;return;
        }
        int header=n==19?24:23;
        if((uint)n>=20||left<header)return;
        int epoch=r.ReadUInt16(),captain=r.ReadByte(),difficulty=r.ReadByte(),seed=r.ReadByte();
        bool hard=difficulty==1;
        int age=r.ReadUInt16(),step=r.ReadByte(),passed=r.ReadInt16(),bad=r.ReadUInt16();
        int stock=r.ReadInt16(),value=r.ReadInt16(),other=r.ReadInt16(),mark=r.ReadInt16(),holder=r.ReadByte();
        int to=n==19?r.ReadSByte():-1;
        int kind=r.ReadByte();
        bool full=kind==1;
        if(kind>1||difficulty>1||!standalone&&!full)return;
        int expected=header+(full?40:0);
        if(left<expected||standalone&&left!=expected)return;
        // Stage the five anchors on the stack. A report cannot move the existing
        // deck by sending a plausible starboard quay and a bad port-side marker.
        Span<Vector2> proposed=stackalloc Vector2[5];
        bool valid=true;
        if(full)for(int j=0;j<5;j++){
            float a=r.ReadSingle(),b=r.ReadSingle();
            valid &= float.IsFinite(a)&&float.IsFinite(b)&&a>=0&&b>=0&&a<Main.maxTilesX*16&&b<Main.maxTilesY*16;
            proposed[j]=new(a,b);
        }
        if(!valid||captain>=Main.maxPlayers||epoch is 0 or 65535||step>=Soundings.At(n).Steps)return;
        int deadline=Soundings.At(n).Seconds*(hard?44:60);
        if(age>=deadline||passed < -180||passed>deadline||to is < -1 or > 1)return;
        bool joined=Route!=n||epoch!=stamp;
        // Our projected age may be several frames ahead of the server. Compare
        // against the previous authoritative stamp, not the locally animated age.
        if(!joined&&age<acknowledgedAge||joined&&!full)return;
        if(stamp!=0&&joined&&standalone){
            int distance=(epoch-stamp+65534)%65534;
            if(distance==0||distance>32767)return;
        }
        if(n==0&&(stock<0||stock>(((step&1)==0)?0:step/2)||mark< -1||mark>Main.maxPlayers+1))return;
        if(n==7&&(stock<0||other<0||stock+other!=step/2||mark is < -1 or > 1))return;
        if(n==9&&(step&1)==0){
            int sails=Math.Clamp(1+step/2,1,3);
            if(other!=(1<<sails)-1||stock<0||stock>other||mark< -1||mark>=sails)return;
        }
        if(n==19&&((step>=4)!=(to>=0)))return;
        if(full)proposed.CopyTo(Quays);
        acknowledgedAge=age;
        bool scored=!joined&&Step<step;
        bool faulted=!joined&&Errors<bad;
        Route=n;Captain=captain;Storm=hard;stamp=epoch;Seed=seed&127;Offshore=(seed&128)!=0;Direction=Seed%2==0?1:-1;
        Recipient=to;Age=age;Step=step;Elapsed=passed;Errors=bad;Stock=stock;Value=value;Other=other;Marker=mark;Carrier=holder;
        if(joined){AnchorNotice=0;Songbook.Pause();}
        if(scored||faulted)Ring(!faulted);
    }
    static void Broadcast(bool full=false){
        if(Main.netMode!=NetmodeID.Server)return;
        var p=NewPacket(Report);WriteWave(p,full);p.Send();
    }
    static void Refuse(int who,string why)
    {
        if(Main.netMode==NetmodeID.Server){if(Netplay.Clients?[who]?.Socket?.IsConnected()!=true)return;var p=NewPacket(Denial);p.Write(why);p.Send(who);}
        else Main.NewText(why,new Color(248,192,128));
    }
    internal static bool Receive(BinaryReader r,int op,int who)
    {
        if(op<Start||op>Denial)return false;
        int bytes=(int)(r.BaseStream.Length-r.BaseStream.Position);
        if(Main.netMode==NetmodeID.Server){
            if((uint)who>=Main.maxPlayers||!Main.player[who].active)return true;
            Player p=Main.player[who];
            if(op==Start&&bytes>=2){
                var nav=p.GetModPlayer<Navigator>();
                if(nav.Throttle>0)return true;
                nav.Throttle=38;int address=r.ReadByte();StartFrom(p,address&127,r.ReadBoolean(),(address&128)!=0);
            }else if(op==Leave&&Running&&Captain==who&&crew[who]&&bytes>=2&&r.ReadUInt16()==stamp)Finish(false);
        }else if(Main.netMode==NetmodeID.MultiplayerClient){
            if(op==Report&&bytes>=1)ReadWave(r);
            else if(op==Landed&&bytes>=9){
                int i=r.ReadByte();Vector2 at=new(r.ReadSingle(),r.ReadSingle());
                if(i<20&&Vector2.DistanceSquared(Main.LocalPlayer.Center,at)<3000*3000)Invitation(i);
            }else if(op==Return&&bytes>=5){
                int i=r.ReadByte(),grade=r.ReadByte(),earn=r.ReadByte(),ticks=r.ReadUInt16();
                if(i<20&&grade<=3)ArrangeReturn(i,grade,earn,ticks);
            }else if(op==Denial&&bytes>0)Main.NewText(r.ReadString(),new Color(248,192,128));
        }
        return true;
    }
    internal static void Request(Player p,int index,bool hard,bool field=false)
    {
        if(Main.netMode==NetmodeID.MultiplayerClient){
            var msg=NewPacket(Start);msg.Write((byte)(index|(field?128:0)));msg.Write(hard);msg.Send();
        }else StartFrom(p,index,hard,field);
    }
    internal static void Withdraw(Player p){
        if(!Running||Captain!=p.whoAmI)return;
        if(Main.netMode==NetmodeID.MultiplayerClient){var packet=NewPacket(Leave);packet.Write((ushort)stamp);packet.Send();}
        else Finish(false);
    }
    internal static bool Launch(Player p,int i,bool hard)=>StartFrom(p,i,hard,false);
    public static bool StartFrom(Player p,int i,bool hard,bool field)
    {
        if(Main.netMode==NetmodeID.MultiplayerClient ||(uint)i>=20||!Voyage.Cleared(i)||!p.active||p.dead||p.ghost||!p.HasItem(ModContent.ItemType<TideAtlas>()))return false;
        bool Deny(string cn,string en){Refuse(p.whoAmI,Atlas.L(cn,en));return false;}
        if(Running||Atlas.Busy()||Main.invasionType>0||Main.pumpkinMoon||Main.snowMoon||Main.eclipse)
            return Deny("风浪太大。等首领、远征或入侵结束再出海。","Wait for the boss, crossing or invasion to end.");
        if(lockout>0)return Deny("帆还没收好，请稍候。","Still furling the sail. Try again shortly.");
        if(Landfall.OnAnotherTrip(p))return Deny("请先完成或离开手头的驿务。","Finish or leave the current assignment first.");
        if(hard&&rank[i]==0)return Deny("先完成一次顺风远征。","Finish the normal passage first.");
        Vector2 origin=p.Center;
        if(field&&(!Landfall.Site(i,out origin)||!Landfall.Here(origin,p.Center)))
            return Deny("请先前往海图上标记的实地码头。","First reach the landing marked on your chart.");
        if(field&&!Landfall.SafeLanding(p,origin))return Deny("码头有障碍。请清出落脚处或选就地航线。","The berth is obstructed. Clear it or try the local passage.");
        if(!LayQuays(origin,i))return Deny("水道太窄。站到一段开阔的地面或平台上再出发。","Find an open stretch of ground or platforms, then set sail.");
        Route=i;Captain=p.whoAmI;Storm=hard;Offshore=field;Seed=Main.rand.Next(128);
        Direction=Seed%2==0?1:-1;stamp=stamp%65534+1;acknowledgedAge=-1;
        Age=Step=Errors=Value=Stock=Other=orphaned=ownerDelay=AnchorNotice=0;
        Recipient=-1;Marker=-1;Carrier=255;Elapsed=-66;
        if(i==9)SetSails();
        Array.Clear(crew);crew[Captain]=true;
        Songbook.Pause();Broadcast(true);
        if(!Main.dedServ)Soundboard.Chime(Center,2);
        return true;
    }
    static bool LayQuays(Vector2 start,int i)
    {
        // Snap to the local surface, never excavate. A scalar tower of air at each stop
        // gives early players a navigable route without requiring wings or a mined arena.
        int width=i==0?124:i<5?94:i<10?124:152;
        for(int j=-2;j<=2;j++){
            var spot=start+new Vector2(j*width,0);
            if(!WorldGen.InWorld((int)spot.X/16,(int)spot.Y/16,26))return false;
            bool valid=false;
            int depth=i<5?5:11;
            for(int off=0;off<=depth;off++){
                var u=spot-new Vector2(0,16*off);
                if(Collision.SolidCollision(u-new Vector2(12,24),24,40))continue;
                if(Collision.SolidCollision(u-new Vector2(10,54),20,27))continue;
                // The local ground may fall away at this lane, or be the upper face
                // of a platform. Probe every tile (TileCollision can skip thin floors
                // for long deltas), never push a lane below an impassable ledge.
                int fall=i<5?4:6;
                Vector2 feet=u;
                for(int d=0;d<fall;d++){
                    var drop=Collision.TileCollision(feet-new Vector2(10,21),new Vector2(0,16),20,42);
                    if(drop.Y<0||Abs(drop.X)>0)break;
                    var low=feet+drop;
                    if(Collision.SolidCollision(low-new Vector2(12,24),24,40))break;
                    feet=low;
                    if(drop.Y<15.99f){u=feet;break;}
                }
                Quays[j+2]=u;valid=true;break;
            }
            if(!valid)return false;
        }
        return true;
    }
    internal static Vector2 At(float lane,float height=0){
        float a=Math.Clamp(lane*Direction+2,0,4);
        int lo=(int)a;
        return Vector2.Lerp(Quays[lo],Quays[Math.Min(4,lo+1)],a-lo)-new Vector2(0,height);
    }
    static void ArrangeReturn(int i,int tier,int earn,int ticks){
        if(Main.dedServ)return;
        LastOffshore=Offshore;AnchorNotice=445;LastReturn=i;LastTier=tier;LastReward=earn;LastTime=ticks;
        if(tier>0){
            Soundboard.Chime(Main.LocalPlayer.Center,5);
            Flourish.Gather(Main.LocalPlayer.Center,5);
        }else SoundEngine.PlaySound(SoundID.MenuClose);
    }
    static void Finish(bool success)
    {
        if(!Running||Main.netMode==NetmodeID.MultiplayerClient)return;
        int i=Route;
        int medal=success? Storm?(Errors<=2?3:2):(Errors<=1&&Age<=Cap*.75?2:1):0;
        int reward=success?3+medal+(Storm?2:0):0;
        if(success){
            rank[i]=Math.Max(rank[i],(byte)medal);
            if(Offshore){
                if(i==7&&Stock+Other==4)Grove=Stock;
                if(i==19&&(uint)Recipient<=1)Letter=Recipient;
                Landfall.Stamp(i);
            }
            record[i]=record[i]>0?Math.Min(Age,record[i]):Age;
            voyages[i]=Math.Min(ushort.MaxValue,voyages[i]+1);
        }
        foreach(var n in Main.ActiveNPCs)if(n.ModNPC is UndertowShade&&n.ai[0]==stamp){
            n.active=false;if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,n.whoAmI);
        }
        foreach(var p in Main.ActivePlayers){
            if(!crew[p.whoAmI]||!Near(p.Center))continue;
            if(success&&!p.dead&&!p.ghost){
                p.QuickSpawnItem(new EntitySource_WorldEvent(),Soundings.Spool(i/5),reward);
                if(Offshore)p.QuickSpawnItem(new EntitySource_WorldEvent(),Heritage.Seal(i),Storm?2:1);
                if(medal==3)p.QuickSpawnItem(new EntitySource_WorldEvent(),ModContent.ItemType<HarmonicShard>());
            }
            if(Main.netMode==NetmodeID.Server){
                if(Netplay.Clients?[p.whoAmI]?.Socket?.IsConnected()!=true)continue;
                var packet=NewPacket(Return);packet.Write((byte)i);packet.Write((byte)medal);packet.Write((byte)reward);packet.Write((ushort)Age);packet.Send(p.whoAmI);
            }else if(p.whoAmI==Main.myPlayer)ArrangeReturn(i,medal,reward,Age);
        }
        Route=-1;Offshore=false;Recipient=-1;lockout=100;
        Broadcast();
        if(success&&Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.WorldData);
    }
    internal static void Ring(bool okay){
        if(Main.dedServ||!Near(Main.LocalPlayer.Center))return;
        if(okay){
            Soundboard.Chime(Main.LocalPlayer.Center,1+Math.Max(0,Step-1)%5);
            Flourish.Gather(Main.LocalPlayer.Center,1+Math.Max(0,Step-1)%5);
        }else SoundEngine.PlaySound(Soundboard.Touch(1) with{Pitch=-.39f,Volume=.32f},Main.LocalPlayer.Center);
    }
    public override void PostUpdateEverything(){
        if(Main.gameMenu)return;
        if(lockout>0)--lockout;
        if(AnchorNotice>0)--AnchorNotice;
        if(!Running)return;
        if(Main.netMode==NetmodeID.MultiplayerClient){
            Age++;Elapsed++;Rehearse();return;
        }
        Advance();
    }
    // Slots are recycled. Revoke both prior contributions and live NPC credits before
    // the next player can assume the same slot. Elect only a contributor on shore.
    internal static void Detach(int who){
        if(Main.netMode!=NetmodeID.Server||(uint)who>=Main.maxPlayers||!Running)return;
        crew[who]=false;
        // A disconnected rider cannot donate a plate to the next player in the slot.
        if(Route==0&&(Step&1)!=0&&Marker==who+2)Marker=1;
        foreach(var n in Main.ActiveNPCs)if(n.ModNPC is UndertowShade&&n.ai[0]==stamp)n.playerInteraction[who]=false;
        if(Carrier==who||Captain==who)AssignBridge();
    }
    static bool AssignBridge(){
        int replacement=-1;
        if((uint)Captain<Main.maxPlayers&&crew[Captain]&&AtSea(Main.player[Captain]))replacement=Captain;
        else foreach(var p in Main.ActivePlayers)if(crew[p.whoAmI]&&AtSea(p)){replacement=p.whoAmI;break;}
        // Keep the old number only for the wire format during the rescue grace period.
        // It has no authority while crew[Captain] is false.
        if(replacement<0)return false;
        Captain=replacement;
        if(Carrier<Main.maxPlayers&&(!crew[Carrier]||!AtSea(Main.player[Carrier])))Carrier=replacement;
        Broadcast(true);return true;
    }
    internal static void Advance(){
        if(!Running||Main.netMode==NetmodeID.MultiplayerClient)return;
        if(++Age>=Cap||Atlas.Busy()||Main.invasionType>0||Main.eclipse||Main.pumpkinMoon||Main.snowMoon){Finish(false);return;}
        if((!crew[Captain]||!AtSea(Main.player[Captain])||
           Carrier<Main.maxPlayers&&(!crew[Carrier]||!AtSea(Main.player[Carrier])))&&!AssignBridge()){
            if(++orphaned>130)Finish(false);
            return;
        }
        orphaned=0;
        Elapsed++;
        if(ownerDelay>0)--ownerDelay;
        Rehearse();
        if(Elapsed<0){if(Age%12==0)Broadcast(Age%240==0);return;}
        int prev=Step,miss=Errors,old=Stock,flag=Marker;
        Conduct();
        if(!Running)return;
        if(Step>=Goal){Finish(true);return;}
        bool changed=prev!=Step||miss!=Errors||old!=Stock||flag!=Marker;
        if(prev!=Step||miss!=Errors)Ring(prev<Step);
        if(changed||Age%12==0)Broadcast(Age%240==0);
    }
}
