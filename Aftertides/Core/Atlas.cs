using System;
using System.IO;
using System.Collections.Generic;
using Terraria;
using Terraria.ID;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Microsoft.Xna.Framework;

namespace Aftertides;

public sealed partial class Aftertides : Mod
{
    internal const byte CallBoss = 1;
    internal const byte Tune = 2;
    public override void HandlePacket(BinaryReader reader, int whoAmI)
    {
        if(reader.BaseStream.Length<=reader.BaseStream.Position)return;
        int opcode=reader.ReadByte();
        if(HarbourWorld.Receive(reader,opcode,whoAmI))return;
        if(Moonfall.Receive(reader,opcode))return;
        if(Whalesong.Receive(reader,opcode,whoAmI))return;
        if(Othersea.Receive(reader,opcode,whoAmI))return;
        if(WhalebinderWorld.Receive(reader,opcode,whoAmI))return;
        if(Crossing.Receive(reader,opcode,whoAmI))return;
        if(IsletPost.ReadPacket(reader,opcode,whoAmI))return;
        if(KarstWorld.ReadPacket(reader,opcode,whoAmI))return;
        if(Cloudbank.ReadPacket(reader,opcode,whoAmI))return;
        if(Landfall.Packet(reader,opcode,whoAmI))return;
        if(ShoreBook.Receive(reader,opcode,whoAmI))return;
        if(Main.netMode==NetmodeID.MultiplayerClient){ ReadUpbeat(reader,opcode);return; }
        if(Main.netMode!=NetmodeID.Server||(uint)whoAmI>=Main.maxPlayers)return;
        Player player=Main.player[whoAmI];
        if(!player.active || player.dead || player.ghost)return;
        if(opcode==Tune){player.GetModPlayer<Navigator>().Answer();return;}
        if(opcode!=CallBoss||reader.BaseStream.Length<=reader.BaseStream.Position)return;
        int index=reader.ReadByte();
        if(index>=Atlas.Count)return;
        if (!player.HasItem(ModContent.ItemType<TideAtlas>())) return;
        var voyager = player.GetModPlayer<Navigator>();
        if (voyager.Throttle > 0) return;
        voyager.Throttle = 30;
        if (opcode == CallBoss) Atlas.TryCall(player,index);
    }
}

public sealed class Voyage : ModSystem
{
    internal static void MergeCharts(uint mask) => Completed |= mask & 0xfffffu;
    public static uint Completed {get; private set;}
    public static bool Cleared(int i) => i >= 0 && i < Atlas.Count && (Completed & (1u<<i))!=0;
    public static int Progress => System.Numerics.BitOperations.PopCount(Completed);
    public static void Record(int index)
    {
        if (Main.netMode == NetmodeID.MultiplayerClient || Cleared(index)) return;
        Completed |= 1u<<index;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.WorldData);
        string msg = index == 19 ?
            Atlas.L("海平面不再上升。你听见每一条河，终于抵达大海。","The water stops rising. Every river has reached the sea.") :
            Atlas.L($"潮汐图志记下了新的航迹  ·  {Progress}/20", $"A new course is inked in the Atlas  ·  {Progress}/20");
        var tint = Atlas.Data[index].Pearl;
        if (Main.netMode == NetmodeID.Server) ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(msg),tint);
        else Main.NewText(msg,tint);
    }
    public override void ClearWorld() { Completed = 0; }
    public override void SaveWorldData(TagCompound tag)
    {
        var list = new List<string>();
        for(int i=0;i<Atlas.Count;i++) if(Cleared(i))list.Add(Atlas.Data[i].Key);
        tag["charted"]=list;
    }
    public override void LoadWorldData(TagCompound tag)
    {
        Completed=0;
        var list=tag.GetList<string>("charted");
        for(int i=0;i<Atlas.Count;i++) if(list.Contains(Atlas.Data[i].Key))Completed|=1u<<i;
    }
    public override void NetSend(BinaryWriter writer)=>writer.Write(Completed);
    public override void NetReceive(BinaryReader reader)=>Completed=reader.ReadUInt32()&0xfffffu;
}
internal sealed record Tide(string Key,string Zh,string En,int Health,int Armor,int Contact,int Width,int Height,
    Color Depth,Color Crest,Color Pearl,string SongCN,string SongEN,string HintCN,string HintEN,string LoreCN,string LoreEN)
{
    public string Name=>Atlas.L(Zh,En);
    public string Song=>Atlas.L(SongCN,SongEN);
    public string Hint=>Atlas.L(HintCN,HintEN);
    public string Lore=>Atlas.L(LoreCN,LoreEN);
}
internal sealed record Cargo(string Key,string Zh,string En,string Group,int Power,int Interval,int Speed,int Mana,
    string Note,string NoteEn,string RelicKey,string RelicZh,string RelicEn,string Passive,string PassiveEn)
{
    public string Name=>Atlas.L(Zh,En);
    public string Relic=>Atlas.L(RelicZh,RelicEn);
    public string Tip=>Atlas.L(Note,NoteEn);
    public string Perk=>Atlas.L(Passive,PassiveEn);
    public DamageClass Class=> Group switch { "Melee"=> DamageClass.Melee, "Ranged"=> DamageClass.Ranged, "Magic"=>DamageClass.Magic,_=>DamageClass.Summon };
}
internal static partial class Atlas
{
    internal const int Count=20;
    internal static bool Zh => Language.ActiveCulture.Name.StartsWith("zh",StringComparison.OrdinalIgnoreCase);
    internal static string L(string zh,string en)=>Zh?zh:en;
    public static string Volume(int v)=>v switch {
        0=>L("潮汐初醒","First Sounding"),1=>L("失落的航路","Lost Passage"),
        2=>L("井中月","Moon in the Well"),_=>L("归海之时","Homecoming")
    };
    public static string Stage(int v)=>v switch{
        0=>L("困难模式前","Pre-Hardmode"),1=>L("困难模式 · 月前","Before the Moon"),_=>L("月后","After the Moon")
    };
    // In every chapter the two middle channels can be charted in either order.
    public static uint Required(int index)
    {
        int start=index-index%5;
        return (index%5) switch
        {
            0=>start==0?0:1u<<(start-1),1 or 2=>1u<<start,
            3=>3u<<(start+1),_=>1u<<(start+3)
        };
    }
    public static string Gate(int i)
    {
        if (Voyage.Cleared(i)) return "";
        uint need=Alternate(i)?0:Required(i)&~Voyage.Completed;
        if(need!=0)
        {
            string names="";
            for(int c=0;c<Count;c++) if((need&(1u<<c))!=0)
                names+=(names==""?"":" + ")+Data[c].Name;
            return L("先击败：","Defeat: ")+names;
        }
        return i switch
        {
            1 or 2 when !NPC.downedBoss1=>L("击败克苏鲁之眼","Defeat the Eye of Cthulhu"),
            3 when !NPC.downedBoss2=>L("击败世界吞噬怪或克苏鲁之脑","Defeat the Eater or the Brain"),
            4 when !NPC.downedBoss3=>L("击败骷髅王","Defeat Skeletron"),
            5 when !Main.hardMode=>L("进入困难模式","Enter Hardmode"),
            6 or 7 when !NPC.downedMechBossAny=>L("击败任一机械 Boss","Defeat any mechanical boss"),
            8 when !NPC.downedPlantBoss=>L("击败世纪之花","Defeat Plantera"),
            9 when !NPC.downedGolemBoss=>L("击败石巨人","Defeat Golem"),
            10 when !NPC.downedMoonlord=>L("击败月亮领主","Defeat the Moon Lord"),
            _=>""
        };
    }
    public static int Next()
    {
        // If a shorter passage is open, favour the furthest live chapter.
        // The defeated mark of a skipped guardian stays empty, with loot and rematch intact.
        for(int j=18;j>=8;j-=5)
        {
            if(!TookCut(j))continue;
            if(!Voyage.Cleared(j)&&Gate(j)=="")return j;
            if(Voyage.Cleared(j)&&!Voyage.Cleared(j+1)&&Gate(j+1)=="")return j+1;
            if(Voyage.Cleared(j+1))
                for(int x=j+2;x<Count;x++)if(!Voyage.Cleared(x)&&Gate(x)=="")return x;
        }
        int first=-1;
        for(int i=0;i<Count;i++)if(!Voyage.Cleared(i))
        {
            if(first<0)first=i;
            if(Gate(i)=="")return i;
        }
        return first<0?Count-1:first;
    }
    public static bool Busy()
    {
        foreach(var n in Main.ActiveNPCs) if(n.boss||n.ModNPC is TideLord)return true;
        return false;
    }
    public static void RequestCall(Player player,int i)
    {
        if ((uint)i>=Count||player.dead||player.ghost||!player.HasItem(ModContent.ItemType<TideAtlas>()))return;
        string reason=Crossing.Running?L("请先收帆。","End the passage first."):Gate(i);
        if(reason!=""||Busy()) {
            Main.NewText(reason!=""?reason:L("已有首领在场。","A boss is already present."),Data[i].Pearl);
            SoundEngine.PlaySound(SoundID.MenuClose);return;
        }
        if(Main.netMode==NetmodeID.MultiplayerClient) {
            var packet = ModContent.GetInstance<Aftertides>().GetPacket();
            packet.Write(Aftertides.CallBoss);packet.Write((byte)i);packet.Send();
        } else TryCall(player,i);
    }
    public static bool OnHomeground(int i, Vector2 pos)
    {
        if ((uint)i >= Count) return false;
        if (Othersea.Active) return true;
        return Landfall.Site(i, out var site) && Vector2.DistanceSquared(pos, site) <= 1200f * 1200f;
    }
    internal static bool TryCall(Player player,int i)
    {
        if (Main.netMode==NetmodeID.MultiplayerClient||(uint)i>=Count||!player.active||player.dead||player.ghost||Crossing.Running||Busy()||Gate(i)!="") return false;
        var at=player.Center+new Vector2(player.direction*(i<5?280f:425f),i<5?-165f:-235f);
        at.X=MathHelper.Clamp(at.X,320f,(Main.maxTilesX-20)*16f);
        at.Y=MathHelper.Clamp(at.Y,320f,(Main.maxTilesY-22)*16f);
        int id=NPC.NewNPC(player.GetSource_ItemUse(player.inventory[Math.Max(0,player.FindItem(ModContent.ItemType<TideAtlas>()))]),
            (int)at.X,(int)at.Y,Enemy(i),1,0f,0f,0f,0f,player.whoAmI);
        if(id<0||id>=Main.maxNPCs)return false;
        if(Main.npc[id].ModNPC is TideLord lord && OnHomeground(i,player.Center)){
            lord.Homeground=true;
            string note=L("「实地共鸣」：主场回潮仅需 4 枚音符，胜利额外掉落 +2 航印与 +1 纺轴。",
                          "Landmark Resonance: Countertide charges in 4 notes; victory grants +2 Seals and +1 Spool.");
            if(Main.netMode==NetmodeID.Server)ChatHelper.BroadcastChatMessage(NetworkText.FromLiteral(note),Data[i].Pearl);
            else Main.NewText(note,Data[i].Pearl);
        }
        Main.npc[id].netUpdate=true;
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,id);
        return true;
    }
}
public sealed class TideAtlas:ModItem
{
    public override string Texture=>"Aftertides/Assets/Gear/TideAtlas";
    public override void SetDefaults()
    {
        Item.width=38;Item.height=36;Item.rare=ItemRarityID.Blue; Item.maxStack=1;
        Item.useStyle=ItemUseStyleID.HoldUp;Item.useTime=20;Item.useAnimation=20;
        Item.UseSound=SoundID.MenuOpen; Item.consumable=false;Item.value=0;
    }
    public override bool? UseItem(Player player)
    {
        if(player.whoAmI==Main.myPlayer && !Main.dedServ) TideHud.Open();
        return true;
    }
    public override void AddRecipes()=>CreateRecipe().AddRecipeGroup(RecipeGroupID.Wood,8)
        .AddIngredient(ItemID.Torch,2).AddTile(TileID.WorkBenches).Register();
}
public sealed partial class Navigator:ModPlayer
{
    public int Throttle;
    public override void PreUpdate(){if(Throttle>0)--Throttle;}
    public override IEnumerable<Item> AddStartingItems(bool mediumCoreDeath)
    {
        if(!mediumCoreDeath) yield return new Item(ModContent.ItemType<TideAtlas>());
    }
}
