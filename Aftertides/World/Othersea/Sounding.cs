using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Audio;
using static Aftertides.Atlas;

namespace Aftertides;

internal enum ReachOrder : byte { Inspect, Moor, Travel, Shade, Ring }
internal enum Letter : byte { Clue, Chime, Lit, Drift, Look, Order, Hidden, Closed, Beacon, Need, Stay, Mark, Busy, Later, Unlit, Latch, Moon, Vault, Garden, Seek }

public sealed partial class Othersea
{
    const byte OrderCode=211,MessageCode=212,StateCode=213;
    internal static int Flames;
    internal static ulong Shells;
    // Keep the verse.v1 save and packet slots for old, half-finished
    // bell and escort routes. Their counters no longer gate discovery.
    static readonly byte[] Beats;
    internal static readonly Vector2[] Posts=new Vector2[6];
    static readonly int[] Pending;
    internal static int Tier=>Voyage.Cleared(14)?3:Voyage.Cleared(13)?2:1;
    internal static int Radius=>Tier==3?216:Tier==2?169:128;
    internal static bool IsLit(int i)=>(uint)i<Ports.Length&&(Flames&(1<<i))!=0;
    internal static int Count(int region=-1){
        int n=0;
        for(int i=0;i<Ports.Length;i++)if(IsLit(i)&&(region<0||Ports[i].Region==region))n++;
        return n;
    }
    internal static int Echoes=>System.Numerics.BitOperations.PopCount(Shells);
    internal static bool Whole=>IsLit(End)&&Voyage.Cleared(19);
    // The former 3 + 2 + 2 route still qualifies. The same seven stops can
    // now be made on either shore. Never count the sanctuary as its own key.
    internal const int SanctuaryGoal=7;
    internal static int Discoveries=>System.Numerics.BitOperations.PopCount((uint)(Flames&~(1<<End)))+
        System.Numerics.BitOperations.PopCount((uint)(Reflection.Saved&65534));
    internal static bool CanOpen=>Tier==3&&Discoveries>=SanctuaryGoal;
    internal static bool Fighting(int i)=>Pending[i]>0;
    public override void ClearWorld(){
        Reflection.Clear();TwoShores.Forget();Active=false;Opened=0;Flames=0;Shells=0;Array.Clear(Beats);Array.Clear(Pending);Array.Clear(Posts);
    }
    // Keep personal rewards in physical drops. Only one authority unlocks each cache.
    public override void SaveWorldData(TagCompound t){
        if(Reflection.Saved!=0)t["restored.v1"]=Reflection.Saved;
        if(Reflection.Here){
            var sites=new int[Reflection.Sites.Length];
            for(int i=1;i<sites.Length;i++){var p=Reflection.Sites[i];sites[i]=(p.X<<16)|p.Y;}
            t["habitats.v1"]=sites;
            t["shared.v2"]=true;t["recovered.v2"]=Reflection.Recovered;
        }
        if(!Active&&Flames==0&&Shells==0)return;
        t["vaults.v1"]=Opened;t["beacons.v1"]=Flames;t["glass.v1"]=(long)Shells;
        t["verse.v1"]=(byte[])Beats.Clone();
        t["lights.v1"]=new List<Vector2>(Posts);
    }
    static Vector2 SafeLight(Vector2 v)=>v.X>640&&v.X<(Main.maxTilesX-40)*16&&v.Y>640&&v.Y<(Main.maxTilesY-40)*16?v:default;
    public override void LoadWorldData(TagCompound t){
        Reflection.Saved|=t.GetInt("restored.v1")&65534;
        var sites=t.GetIntArray("habitats.v1");
        Reflection.Recovered=t.GetInt("recovered.v2");
        if(sites.Length>0&&Reflection.IsWorld&&!t.GetBool("shared.v2"))Reflection.UpgradeGround();
        for(int i=1;i<Math.Min(sites.Length,Reflection.Sites.Length);i++){
            int x=sites[i]>>16,y=sites[i]&65535;
            if(WorldGen.InWorld(x,y,42))Reflection.Sites[i]=new Point(x,y);
        }
        Opened=t.GetInt("vaults.v1")&((1<<Ports.Length)-1);
        Flames=t.GetInt("beacons.v1")&((1<<Ports.Length)-1);
        Shells=(ulong)t.GetLong("glass.v1")&((1UL<<Islets.Length)-1);
        byte[] beats=t.GetByteArray("verse.v1");
        var posts=t.GetList<Vector2>("lights.v1");
        for(int i=0;i<Beats.Length;i++)
            Beats[i]=(byte)(i<beats.Length&&beats[i]<=2?beats[i]:0);
        for(int i=0;i<Posts.Length;i++)Posts[i]=i<posts.Count?SafeLight(posts[i]):default;
        Array.Clear(Pending);
    }
    public override void NetSend(BinaryWriter w){
        w.Write(Reflection.Saved);w.Write(Reflection.Recovered);
        foreach(var s in Reflection.Sites){w.Write((short)s.X);w.Write((short)s.Y);}
        w.Write(Opened);w.Write(Flames);w.Write(Shells);w.Write(Beats);
        foreach(var v in Posts){w.Write(v.X);w.Write(v.Y);}
        for(int group=0;group<32;group++){
            int mask=0;
            for(int j=0;j<8;j++){
                int k=group*8+j;if(k<Main.maxPlayers&&Main.player[k].active&&Main.player[k].GetModPlayer<Lightkeeper>().Lowered)mask|=1<<j;
            }
            w.Write((byte)mask);
        }
    }
    public override void NetReceive(BinaryReader r){
        Reflection.Saved=r.ReadInt32()&65534;Reflection.Recovered=r.ReadInt32()&65535;
        for(int n=0;n<Reflection.Sites.Length;n++)Reflection.Sites[n]=new Point(r.ReadInt16(),r.ReadInt16());
        Opened=r.ReadInt32()&((1<<Ports.Length)-1);
        Flames=r.ReadInt32()&((1<<Ports.Length)-1);Shells=r.ReadUInt64();
        for(int i=0;i<Beats.Length;i++)Beats[i]=(byte)Math.Min(2,(int)r.ReadByte());
        for(int i=0;i<Posts.Length;i++)Posts[i]=SafeLight(new Vector2(r.ReadSingle(),r.ReadSingle()));
        for(int group=0;group<32;group++){
            int mask=r.ReadByte();
            for(int j=0;j<8;j++){
                int k=group*8+j;
                if(k<Main.maxPlayers&&Main.player[k].active)Main.player[k].GetModPlayer<Lightkeeper>().Lowered=(mask&(1<<j))!=0;
            }
        }
    }
    static void Publish(){
        if(Main.netMode!=NetmodeID.Server)return;
        var system=ModContent.GetInstance<Othersea>();
        var w=system.Mod.GetPacket();w.Write(StateCode);system.NetSend(w);w.Send();
    }
    internal static bool HasLamp(Player p)=>p.active&&!p.dead&&!p.ghost&&p.HasItem(ModContent.ItemType<InnerLantern>());
    internal static bool Shining(Player p)=>HasLamp(p)&&!p.GetModPlayer<Lightkeeper>().Lowered;
    internal static int Range(Player p){
        int reach=Radius+(int)MathHelper.SmoothStep(0,346,p.GetModPlayer<Lightkeeper>().Focus/78f);
        return p.HasBuff<ClearSong>() ? reach*6/5 : reach;
    }
    internal static Vector2 Flame(Player p)=>p.MountedCenter+(p.HeldItem.pick>0?
        new Vector2(-21*p.direction,-10*p.gravDir):new Vector2(24*p.direction,-26*p.gravDir));
    // The same light function supplies combat, hidden platforms and exploration.
    internal static bool Bright(Vector2 target){
        foreach(var p in Main.ActivePlayers)if(Vector2.DistanceSquared(target,p.Center)<724*724&&Shining(p)){
            float radius=Range(p);if(Vector2.DistanceSquared(target,Flame(p))<radius*radius)return true;
        }
        foreach(var post in Posts)if(post!=default&&WithinBeacon(post,target))return true;
        if(Reflection.Here){
            for(int k=1;k<=Reflection.Bands;k++)if(Reflection.Sites[k]!=default&&Reflection.Lit(k)&&Vector2.DistanceSquared(target,Reflection.Centre(k))<281*281)return true;
        }
        for(int i=0;i<Ports.Length;i++)if(IsLit(i)&&Vector2.DistanceSquared(target,Ports[i].At)<155*155)return true;
        return false;
    }
    internal static int NearLandmark(Vector2 v){
        for(int i=0;i<Ports.Length;i++){
            var port=Ports[i];
            if(IsLit(i)||Vector2.DistanceSquared(v,port.At)>1180*1180)continue;
            for(int part=0;part<3;part++){
                if(!port.Landmark(part))continue;
                var at=port.Find(part);
                if(Vector2.DistanceSquared(v,at)<92*92&&Bright(at))return i;
            }
        }
        return -1;
    }
    internal static Vector2 Bottle(int i)=>Islets[i].ToVector2()*16+new Vector2(8,-17);
    internal static int NearBottle(Vector2 v,float range){
        int id=-1;
        for(int j=0;j<Islets.Length;j++)if((Shells&(1UL<<j))==0){
            float d=Vector2.DistanceSquared(v,Bottle(j));if(d<range*range){range=MathF.Sqrt(d);id=j;}
        }
        return id;
    }
    internal static void Request(ReachOrder action,int id=0){
        if(!Active||Main.dedServ)return;
        if(Main.netMode==NetmodeID.SinglePlayer){Act(Main.LocalPlayer,action,id);return;}
        var w=ModContent.GetInstance<Aftertides>().GetPacket();w.Write(OrderCode);w.Write((byte)action);w.Write((byte)id);w.Send();
    }
    internal static bool Receive(BinaryReader r,int code,int sender){
        if(code!=OrderCode&&code!=StateCode&&code!=MessageCode)return false;
        if(!Active)return true;
        long left=r.BaseStream.Length-r.BaseStream.Position;
        if(Main.netMode==NetmodeID.Server){
            if(code==OrderCode&&left==2&&(uint)sender<Main.maxPlayers)
                Act(Main.player[sender],(ReachOrder)r.ReadByte(),r.ReadByte());
        } else if(Main.netMode==NetmodeID.MultiplayerClient){
            if(code==StateCode&&left==56+Reflection.Sites.Length*4+Beats.Length+Posts.Length*8)ModContent.GetInstance<Othersea>().NetReceive(r);
            if(code==MessageCode&&left==2){
                var message=(Letter)r.ReadByte();int i=r.ReadByte();
                if(i<Ports.Length&&message<=Letter.Seek)OtherseaUI.Message(message,i);
            }
        }
        return true;
    }
    static void Tell(Player p,Letter msg,int i=0){
        if(Main.netMode!=NetmodeID.Server){OtherseaUI.Message(msg,i);return;}
        var w=ModContent.GetInstance<Aftertides>().GetPacket();w.Write(MessageCode);w.Write((byte)msg);w.Write((byte)i);
        w.Send(p?.whoAmI??-1);
    }
    static void Give(Player p,int type,int amount){
        // World item, so a full inventory cannot silently destroy a discovery.
        Item.NewItem(p.GetSource_Misc("Aftertides/Othersea"),p.getRect(),type,amount);
    }
    static void Light(Player p,int i,bool fromVault=false){
        if(IsLit(i)||Main.netMode==NetmodeID.MultiplayerClient)return;
        Flames|=1<<i;Beats[i]=0;Pending[i]=0;
        Give(p,ModContent.ItemType<WindowGlass>(),i==End?12:Ports[i].Kind==Inquiry.Siege?7:4);
        if(i==End)Give(p,ModContent.ItemType<SeaOfStars>(),1);
        // An opening from below publishes both flags together in Unseal.
        if(!fromVault){Publish();Tell(null,Letter.Lit,i);}
    }
    internal static void Act(Player p,ReachOrder action,int target){
        if(!Active||Main.netMode==NetmodeID.MultiplayerClient||!HasLamp(p)||p.frozen||p.stoned||!NPC.downedMoonlord)return;
        var hand=p.GetModPlayer<Lightkeeper>();
        if(hand.Delay>0)return;
        hand.Delay=12;
        var v=p.Center;
        if(action==ReachOrder.Ring){
            if(p.HeldItem.ModItem is SplitBell)Moonfall.Start(p);
            return;
        }
        if(action==ReachOrder.Shade){
            hand.Lowered=!hand.Lowered;hand.Focus=0;Publish();return;
        }
        if(action==ReachOrder.Moor){
            if(Tier<2){Tell(p,Letter.Later);return;}
            int slot=-1;
            for(int n=0;n<Posts.Length;n++){
                if(Posts[n]==default){if(slot==-1)slot=n;continue;}
                if(CanRetrieve(v,Posts[n])){
                    Posts[n]=default;Publish();Tell(p,Letter.Mark);return;
                }
            }
            if(slot==-1){Tell(p,Letter.Stay);return;}
            var light=SafeLight(Flame(p));
            int chest=Reflection.Here?-1:NearVault(v,VaultReach);
            if(chest>=0&&NeedsPost(chest))
                light=SafeLight(Stand(chest,v.X<Vault(chest).X?1:-1));
            if(light!=default){Posts[slot]=light;Publish();Tell(p,Letter.Beacon);}
            return;
        }
        if(Reflection.Here){
            if(action==ReachOrder.Inspect&&Moonfall.Open(p))return;
            int k=Reflection.Nearest(v);
            if(k==0||action!=ReachOrder.Inspect)return;
            Vector2 seed=Reflection.Centre(k);
            if(Vector2.DistanceSquared(seed,v)>100*100||!Bright(seed)){
                Tell(p,Letter.Seek,Reflection.Nearest(v,true));return;
            }
            if(!Reflection.Lit(k)){
                Reflection.Saved|=1<<k;
                Give(p,ModContent.ItemType<WindowGlass>(),6);
                if(System.Numerics.BitOperations.PopCount((uint)Reflection.Saved)==3)Give(p,ModContent.ItemType<WindPennon>(),1);
                Publish();
            }
            Tell(p,Letter.Garden,k);return;
        }
        int i=Nearest(v,100);
        if(action==ReachOrder.Travel){
            if(!IsLit(target)||!IsLit(i)||Busy()||p.mount.Active||p.grappling[0]>=0||p.pulley||
                p.CCed||p.velocity.LengthSquared()>24){Tell(p,Letter.Closed);return;}
            Vector2 to=Ports[target].Floor-new Vector2(p.width*.5f,p.height+2);
            if(Collision.SolidCollision(to,p.width,p.height)){Tell(p,Letter.Closed);return;}
            if(Main.netMode==NetmodeID.Server)RemoteClient.CheckSection(p.whoAmI,to);
            p.velocity=Vector2.Zero;p.Teleport(to,TeleportationStyleID.RodOfDiscord);
            p.fallStart=(int)(to.Y/16);hand.Delay=60;
            if(Main.netMode==NetmodeID.Server)
                NetMessage.SendData(MessageID.TeleportEntity,-1,-1,null,0,p.whoAmI,to.X,to.Y,TeleportationStyleID.RodOfDiscord);
            return;
        }
        if(action!=ReachOrder.Inspect)return;
        int vault=NearVault(v,VaultReach);
        if(vault>=0){Unseal(p,vault);return;}
        int bottle=NearBottle(v,88);
        if(bottle>=0&&Bright(Bottle(bottle))){
            Shells|=1UL<<bottle;
            Give(p,ModContent.ItemType<WindowGlass>(),2);
            Give(p,bottle%3==0?ItemID.SpelunkerPotion:bottle%3==1?ItemID.GravitationPotion:ItemID.FeatherfallPotion,2);
            Publish();Tell(p,Letter.Drift);return;
        }
        if(i>=0){
            if(IsLit(i)){Tell(p,Letter.Lit,i);return;}
            if(!Bright(Ports[i].At))return;
            switch(Ports[i].Kind){
                case Inquiry.Dawn: if(CanOpen)Light(p,i);else Tell(p,Letter.Need,i);break;
                case Inquiry.Siege: BeginWatch(p,i);break;
                default: Light(p,i);break;
            }
            return;
        }
        int side=NearLandmark(v);
        if(side>=0)Light(p,side);
        else Tell(p,Letter.Look);
    }

    static void BeginWatch(Player p,int i){
        if(Busy()||Fighting(i)){Tell(p,Letter.Busy,i);return;}
        int count=Ports[i].Region+2;
        for(int k=0;k<count;k++) {
            Vector2 loc=Ports[i].At+new Vector2(k%2==0?318:-318,-124-55*k);
            int n=NPC.NewNPC(p.GetSource_Misc("Othersea/Watch"),(int)loc.X,(int)loc.Y,
                ModContent.NPCType<DuskRay>(),0,i+1,k*29,0,0,p.whoAmI);
            if(n<Main.maxNPCs){Pending[i]++;Main.npc[n].netUpdate=true;}
        }
        Tell(p,Letter.Hidden,i);
    }
    internal static void Fell(NPC npc){
        int i=(int)npc.ai[0]-1;
        if(!Active||Main.netMode==NetmodeID.MultiplayerClient||(uint)i>=Ports.Length||!Fighting(i))return;
        if(--Pending[i]>0)return;
        foreach(var p in Main.ActivePlayers)if(HasLamp(p)&&Vector2.DistanceSquared(p.Center,Ports[i].At)<1450*1450){
            Light(p,i);break;
        }
    }
    public override void PostUpdateEverything(){
        if(!Active||Main.netMode==NetmodeID.MultiplayerClient||Main.GameUpdateCount%60!=0)return;
        // A despawn must never pay out, nor leave an encounter permanently locked.
        for(int i=0;i<Pending.Length;i++)if(Pending[i]>0){
            bool alive=false;
            foreach(var n in Main.ActiveNPCs)if(n.ModNPC is DuskRay&&(int)n.ai[0]==i+1){alive=true;break;}
            if(!alive)Pending[i]=0;
        }
    }
}
