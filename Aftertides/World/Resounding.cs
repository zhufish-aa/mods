using System;
using System.Collections.Generic;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.Chat;
using Terraria.Localization;

namespace Aftertides;

// This is a communal ledger for this world. A dedicated server adjudicates all marks;
// no user identifiers, per-character statistics or universal "leaderboard" are kept.
public sealed class ReefLedger : ModSystem
{
    static readonly int[] fastest = new int[Atlas.Count];
    static readonly ushort[] wins = new ushort[Atlas.Count];
    static uint songs;
    public static int Adornments => System.Numerics.BitOperations.PopCount(songs);
    public static bool InTune(int i)=>(uint)i<Atlas.Count&&(songs&(1u<<i))!=0;
    public static int Best(int i)=>fastest[i];
    public static int Wins(int i)=>wins[i];
    public static string Clock(int i) {
        int value=Best(i);
        return value==0?"--:--":$"{value/3600:00}:{value/60%60:00}.{value%60/6}";
    }
    public override void ClearWorld() {
        songs=0;
        Array.Clear(fastest);
        Array.Clear(wins);
    }

    internal static void WriteVictory(int i,int elapsed,bool countered) {
        if(Main.netMode==NetmodeID.MultiplayerClient||(uint)i>=Atlas.Count)return;
        if(wins[i]<ushort.MaxValue)wins[i]++;
        bool firstStamp=countered&&!InTune(i);
        if(countered)songs|=1u<<i;
        if(elapsed>0&&(fastest[i]<=0||elapsed<fastest[i]))fastest[i]=elapsed;
        // Voyage.Record broadcasts new world data for the first clear.
        if(Main.netMode==NetmodeID.Server&&Voyage.Cleared(i)) NetMessage.SendData(MessageID.WorldData);
        if(!firstStamp)return;
        string text=Adornments==20
            ? Atlas.L("二十声和鸣。你的浮光冠上，最后一只船也已归港。","Twenty voices. The last vessel returns to the Diadem.")
            : Atlas.L($"收下了「{Atlas.Data[i].Name}」的和鸣印记  ·  {Adornments}/20",
                      $"A duet with {Atlas.Data[i].Name}  ·  {Adornments}/20");
        var colour=Atlas.Data[i].Pearl;
        if(Main.netMode==NetmodeID.Server)ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(text),colour);
        else Main.NewText(text,colour);
    }
    public override void SaveWorldData(TagCompound tag) {
        var obs=new List<TagCompound>();
        for(int i=0;i<Atlas.Count;i++)if(wins[i]!=0)obs.Add(new TagCompound {
            ["key"]=Atlas.Data[i].Key,["wins"]=(int)wins[i],["best"]=fastest[i],["duet"]=InTune(i)
        });
        if(obs.Count!=0)tag["encounters"]=obs;
    }
    public override void LoadWorldData(TagCompound tag) {
        ClearWorld();
        foreach(var row in tag.GetList<TagCompound>("encounters")){
            int i=Array.FindIndex(Atlas.Data,def=>def.Key==row.GetString("key"));
            if(i<0)continue;
            wins[i]=(ushort)Math.Clamp(row.GetInt("wins"),0,ushort.MaxValue);
            fastest[i]=Math.Max(0,row.GetInt("best"));
            if(wins[i]!=0&&row.GetBool("duet"))songs|=1u<<i;
        }
    }
    public override void NetSend(BinaryWriter writer) {
        writer.Write(songs);
        for(int i=0;i<Atlas.Count;i++){writer.Write(wins[i]);writer.Write(fastest[i]);}
    }
    public override void NetReceive(BinaryReader reader) {
        songs=reader.ReadUInt32()&0xfffffu;
        for(int i=0;i<Atlas.Count;i++){wins[i]=reader.ReadUInt16();fastest[i]=Math.Max(0,reader.ReadInt32());}
    }
}

public abstract partial class TideLord
{
    int elapsed;
    internal bool InDuet;
    internal bool Homeground;
    public override void OnKill(){
        ReefLedger.WriteVictory(Index,elapsed,InDuet);
        if(Homeground&&Main.netMode!=NetmodeID.MultiplayerClient){
            int seal=Heritage.Seal(Index), spool=global::Aftertides.Soundings.Spool(Index/5);
            string spoolName=global::Aftertides.Soundings.SpoolName(Index/5);
            Item.NewItem(NPC.GetSource_Loot(),NPC.getRect(),seal,2);
            Item.NewItem(NPC.GetSource_Loot(),NPC.getRect(),spool,1);
            string bonus=Atlas.L($"实地共鸣犒赏：额外获得 {Lang.GetItemNameValue(seal)} ×2、{spoolName} ×1",
                                 $"Landmark Resonance bonus: +2 {Lang.GetItemNameValue(seal)}, +1 {spoolName}");
            var tint=Atlas.Data[Index].Pearl;
            if(Main.netMode==NetmodeID.Server)ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(bonus),tint);
            else Main.NewText(bonus,tint);
        }
        if(!Voyage.Cleared(Index)&&Main.netMode!=NetmodeID.MultiplayerClient)Crossing.Arrival(Index,NPC.Center);
        Voyage.Record(Index);
    }
}
