using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.GameInput;
using System.IO;
using System.Collections.Generic;
namespace Aftertides;

// One note is earned when a moving note has actually passed a player, not just when it
// gets close. A single returning projectile cannot pay the same listener twice.
// Reflections erase only live ordinary notes belonging to that encounter, never a boss,
// beam, dash, seed or warning. All measurements and the erase happen on the authority.
public sealed partial class Aftertides
{
    internal const byte Meter=3, Reply=4, SipOfSpring=5;
    internal static ModKeybind Resonance;
    public override void Load() {
        Resonance=KeybindLoader.RegisterKeybind(this,"Countertide","V");
    }
    internal static string Bound {
        get {
            // A dedicated host has no input profile. A client reloading packs may briefly lack this entry.
            if(Main.dedServ)return "V";
            try{
                var keys=Resonance?.GetAssignedKeys();
                if(keys!=null&&keys.Count>0)return keys[0];
            }catch(KeyNotFoundException){}
            return Atlas.L("需绑定","Unbound");
        }
    }
    static void ReadUpbeat(BinaryReader reader,int opcode)
    {
        if(opcode==SipOfSpring){
            if(reader.BaseStream.Length-reader.BaseStream.Position!=1||Main.myPlayer>=Main.maxPlayers)return;
            int life=reader.ReadByte();
            if(life>0&&life<=24&&Main.LocalPlayer.active&&!Main.LocalPlayer.dead&&!Main.LocalPlayer.ghost)
                Navigator.Drink(Main.LocalPlayer,life);
            return;
        }
        if(opcode==Meter){
            if(reader.BaseStream.Length-reader.BaseStream.Position<2||Main.myPlayer>=Main.maxPlayers)return;
            int n=reader.ReadByte(),bars=reader.ReadByte();
            if(n<=Navigator.Full)Main.LocalPlayer.GetModPlayer<Navigator>().Receive(n,bars);
        }
        if(opcode==Reply){
            if(reader.BaseStream.Length-reader.BaseStream.Position<9)return;
            var p=new Vector2(reader.ReadSingle(),reader.ReadSingle());
            int i=reader.ReadByte();
            if((uint)i<Atlas.Count&&float.IsFinite(p.X+p.Y))Flourish.ReplyAt(p,i);
        }
    }
}
public sealed partial class Navigator:ModPlayer
{
    internal const int Full=5;
    internal bool Resonant=>Solo>=0&&Solo<Main.maxNPCs&&Main.npc[Solo].active&&Main.npc[Solo].ModNPC is TideLord lord&&lord.Homeground;
    internal int Need=>Resonant?4:Full;
    const int Wait=270;
    internal int Solo=-1,Charge,Rest,Glint;
    int gather,sendLock;
    // Only keep five references per listener; each projectile receives a distinct ModProjectile instance.
    static bool Listens(Projectile h,int owner)=>h.ModProjectile is StormHazard foam ? foam.Answerable(owner) :
        h.ModProjectile is Echo e?e.Answerable(owner):
        h.ModProjectile is CantataNote k&&(int)h.ai[0]==owner&&k.Clearable&&k.Live&&h.hostile&&h.damage>0;
    ModProjectile[] heard;
    public override void Initialize()=>heard=new ModProjectile[Full];
    bool Connected=>(uint)Player.whoAmI<Main.maxPlayers&&Netplay.Clients?[Player.whoAmI]?.Socket?.IsConnected()==true;
    void Sync()
    {
        if(Main.netMode!=NetmodeID.Server||!Player.active||!Connected)return;
        var p=Mod.GetPacket();
        p.Write(Aftertides.Meter);p.Write((byte)Charge);p.Write((byte)((Rest+1)/2));p.Send(Player.whoAmI);
    }
    internal void Receive(int amount,int rest)
    {
        if(!Main.dedServ && Player.whoAmI==Main.myPlayer&&amount>Charge)Chime(amount);
        Charge=amount;Rest=rest*2;
    }
    void Chime(int amount){
        Glint=22;
        Soundboard.Chime(Player.Center,amount>=Need?Full:amount);
        Flourish.Gather(Player.Center,amount,Need);
    }
    internal void ResetBar(bool signal=true)
    {
        bool active=Charge!=0||Rest!=0;
        Rest=Charge=Glint=gather=sendLock=0;
        Array.Clear(heard);Solo=-1;
        if(active&&signal)Sync();
    }
    int Nearby()
    {
        const int cut=2450*2450;
        if(!Player.active||Player.dead||Player.ghost)return -1;
        foreach(var npc in Main.ActiveNPCs)
            if(npc.ModNPC is TideLord && Vector2.DistanceSquared(npc.Center,Player.Center)<cut)return npc.whoAmI;
        return -1;
    }
    public override void OnEnterWorld()=>ResetBar(false);
    public override void PlayerDisconnect()
    {
        if(Main.netMode!=NetmodeID.Server)return;
        Crossing.Detach(Player.whoAmI);
        ResetBar(false);Throttle=0;
    }
    public override void UpdateDead(){if(Solo>=0||Charge>0||Rest>0)ResetBar();}
    public override void PostUpdate()
    {
        bool client=Main.netMode==NetmodeID.MultiplayerClient;
        if(client&&Player.whoAmI!=Main.myPlayer)return;
        if(sendLock>0)--sendLock;
        if(Rest>0)--Rest;
        if(Glint>0)--Glint;
        int leader=Nearby();
        if(leader!=Solo){
            if(!client)ResetBar();
            Solo=leader;
        }
        int need=Need;
        if(Charge>need)Charge=need;
        if(client||leader<0||Charge>=need||Rest>0)return;
        if(gather>0){--gather;return;}
        if(Player.immune)return;
        float reach=HarbourPlayer.Reach(Player);
        foreach(var h in Main.ActiveProjectiles){
            if(!Listens(h,leader))continue;
            var e=h.ModProjectile;
            var d=h.Center-Player.Center;
            float gap=d.LengthSquared();
            if(gap<1156f||gap>reach*reach||Vector2.Dot(d,h.velocity-Player.velocity)<=0)continue;
            if(Player.Hitbox.Intersects(h.Hitbox)||Array.IndexOf(heard,e)>=0)continue;
            heard[Charge++]=e;
            gather=23;
            if(!Main.dedServ)Chime(Charge);
            Sync();return;
        }
    }
    public override void ProcessTriggers(TriggersSet triggersSet)
    {
        if(!Aftertides.Resonance.JustPressed||Charge<Need||Solo<0||Rest>0||sendLock>0||Player.dead)return;
        if(Main.netMode==NetmodeID.MultiplayerClient){
            sendLock=18;
            var packet=Mod.GetPacket();packet.Write(Aftertides.Tune);packet.Send();
        } else Answer();
    }
    internal static void Drink(Player p,int life){
        int amount=Math.Min(life,p.statLifeMax2-p.statLife);
        if(amount>0)p.Heal(amount);
    }
    internal bool Answer()
    {
        if(Main.netMode==NetmodeID.MultiplayerClient||Solo<0||Nearby()!=Solo||Charge<Need||Rest>0)return false;
        TideLord conductor=(TideLord)Main.npc[Solo].ModNPC;
        int i=conductor.Index;
        Charge=0;Rest=Wait;Glint=gather=0;Array.Clear(heard);
        int radius=228;
        if(conductor.Sip(Player.whoAmI)){
            int warm=Crossing.Grove,cool=4-warm;
            radius+=22*cool;
            if(cool==4)Charge=1;
            if(warm>0){
                int amount=Math.Min(warm*6,Player.statLifeMax2-Player.statLife);
                if(amount>0){
                    if(Main.netMode==NetmodeID.Server && Connected){
                        var h=Mod.GetPacket();h.Write(Aftertides.SipOfSpring);h.Write((byte)amount);h.Send(Player.whoAmI);
                    }else Drink(Player,amount);
                }
            }
        }
        foreach(var h in Main.ActiveProjectiles){
            if(Listens(h,Solo)&&Vector2.DistanceSquared(h.Center,Player.Center)<=radius*radius){
                conductor.InDuet=true;
                if(!Main.dedServ)Flourish.Bloom(h.Center,Atlas.Data[i].Pearl,1);
                if(i==15)conductor.RecallDew(Player,h);
                h.Kill();
            }
        }
        SkyRelay.OnCounter(Player,conductor);
        Sync();
        if(Main.netMode==NetmodeID.Server){
            if(!Connected)return true;
            var p=Mod.GetPacket();p.Write(Aftertides.Reply);p.Write(Player.Center.X);p.Write(Player.Center.Y);p.Write((byte)i);p.Send();
        } else Flourish.ReplyAt(Player.Center,i);
        return true;
    }
}
