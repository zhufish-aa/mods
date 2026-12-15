using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Chat;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace Aftertides;

public sealed class WhalebinderScale : ModItem
{
    public override string Texture=>"Aftertides/Assets/Whalebinder/Unbound";
    public override void SetStaticDefaults()=>Item.ResearchUnlockCount=24;
    public override void SetDefaults()
    {
        Item.width=34;Item.height=36;
        Item.rare=ItemRarityID.Red;Item.maxStack=Item.CommonMaxStack;
        Item.value=Item.sellPrice(gold:1);
    }
}

public sealed class WhalebinderCall : ModItem
{
    public override string Texture=>"Aftertides/Assets/Whalebinder/Whistle";
    public override void SetDefaults()
    {
        Item.width=40;Item.height=32;Item.rare=ItemRarityID.Red;
        Item.useAnimation=36;Item.useTime=36;Item.useStyle=ItemUseStyleID.HoldUp;
        Item.consumable=false;Item.maxStack=1;Item.autoReuse=false;
        Item.value=Item.sellPrice(silver:85);
    }
    public override bool? UseItem(Player player)
    {
        if(!Main.dedServ && player.whoAmI==Main.myPlayer)WhalebinderWorld.Request(player);
        return true;
    }
    public override void AddRecipes()
    {
        CreateRecipe().AddIngredient<OctaveInk>(6).AddIngredient<HarmonicShard>(3)
            .AddTile(TileID.MythrilAnvil).Register();
        // Legacy worlds have no submerged survey and may not contain choir
        // territory. No later mainline boss, world conversion or shrine needed.
        CreateRecipe().AddIngredient<OctaveInk>(6).AddIngredient(ItemID.SoulofFlight,3)
            .AddTile(TileID.MythrilAnvil)
            .AddCondition(Language.GetText("Mods.Aftertides.Whalebinder.Legacy"),()=>!DeepReef.Present).Register();
    }
}

public sealed class WhalebinderWorld : ModSystem
{
    public static bool Downed {get;private set;}
    const string Flag="whalebinder.v1";
    const string Prefix="Mods.Aftertides.Whalebinder.";
    const byte Whistle=121,Refusal=122;
    static readonly Color Accent=new(250,208,138);
    static int next;
    internal static uint Pass;
    public override void ClearWorld(){Downed=false;next=0;Pass=0;WhaleMarks.Clear();}
    public override void OnWorldUnload()=>ClearWorld();
    public override void SaveWorldData(TagCompound tag){if(Downed)tag[Flag]=true;}
    public override void LoadWorldData(TagCompound tag)=>Downed=tag.GetBool(Flag);
    public override void NetSend(BinaryWriter writer)=>writer.Write(Downed);
    public override void NetReceive(BinaryReader reader)=>Downed=reader.ReadBoolean();

    // One draw stamp per real scene pass, not per simulation tick. A visible
    // tail segment can paint the whole body even if the head was culled.
    public override void PostDrawTiles()
    {
        Pass++;
        if(SurgeFragments.Observe && !Main.gameMenu && !NPC.AnyNPCs(ModContent.NPCType<Whalebinder>()))
            WhaleMarks.Submit(Main.screenPosition);
    }
    internal static void Say(string key)
    {
        if(Main.netMode==NetmodeID.Server)
            ChatHelper.BroadcastChatMessage(NetworkText.FromKey(Prefix+key),Accent);
        else if(Main.netMode==NetmodeID.SinglePlayer)Main.NewText(Language.GetTextValue(Prefix+key),Accent);
    }
    internal static void Record()
    {
        if(Main.netMode==NetmodeID.MultiplayerClient || Downed)return;
        Downed=true;Say("End");
        if(Main.netMode==NetmodeID.Server)NetMessage.SendData(MessageID.WorldData);
    }

    // Deliberately do not count slot 58 (mouse), banks, accessories or a
    // second player's inventory. The host verifies the summoner independently.
    static int Pack(Player player,int type)
    {
        for(int i=0;i<50;i++)
            if(player.inventory[i] is {stack:>0} item && item.type==type)return i;
        return -1;
    }
    static string Missing(Player p)
    {
        if(p==null || !p.active || p.dead || p.ghost || (uint)p.whoAmI>=Main.maxPlayers)return "Quiet";
        if(!NPC.downedMoonlord)return "Moon";
        if(!Voyage.Cleared(13))return "Fugue";
        if(Crossing.Running)return "Passage";
        if(Atlas.Busy())return "Taken";
        if(!DeepReef.Chorus && Pack(p,ModContent.ItemType<Organ>())<0 && Pack(p,ModContent.ItemType<Resonator>())<0)
            return DeepReef.Present?"Chime":"NoSurvey";
        if(Pack(p,ModContent.ItemType<WhalebinderCall>())<0)return DeepReef.Present?"Whistle":"OldWhistle";
        if(Main.netMode!=NetmodeID.MultiplayerClient)
        {
            int open=0;
            for(int i=1;i<Main.maxNPCs;i++)if(!Main.npc[i].active)open++;
            if(open<WhaleCable.Links+1)return "Crowded";
        }
        return "";
    }
    public static string Gate(Player player)
    {
        var key=Missing(player);
        return key==""?"":Language.GetTextValue(Prefix+key);
    }
    static void Explain(string message)
    {
        if(Main.dedServ)return;
        Main.NewText(message,Accent);SoundEngine.PlaySound(SoundID.MenuClose);
    }
    public static bool Request(Player p)
    {
        if(Main.netMode==NetmodeID.Server)return TryCall(p);
        if(p==null || p.whoAmI!=Main.myPlayer)return false;
        string why=Gate(p);
        if(why!=""){Explain(why);return false;}
        if(Main.netMode==NetmodeID.SinglePlayer)
        {
            if(TryCall(p))return true;
            Explain(Language.GetTextValue(Prefix+"Failed"));return false;
        }
        var msg=ModContent.GetInstance<Aftertides>().GetPacket();
        msg.Write(Whistle);msg.Send();
        return true;
    }
    internal static bool Receive(BinaryReader r,int opcode,int who)
    {
        if(opcode!=Whistle && opcode!=Refusal)return false;
        if(r.BaseStream.Position!=r.BaseStream.Length)return true;
        if(opcode==Refusal)
        {
            if(Main.netMode==NetmodeID.MultiplayerClient)
            {
                string why=Gate(Main.LocalPlayer);
                Explain(why!=""?why:Language.GetTextValue(Prefix+"Failed"));
            }
            return true;
        }
        if(Main.netMode!=NetmodeID.Server || (uint)who>=Main.maxPlayers)return true;
        var p=Main.player[who];
        if(!p.active || p.dead || p.ghost)return true;
        var hand=p.GetModPlayer<Navigator>();
        if(hand.Throttle>0)return true;
        hand.Throttle=30;
        if(!TryCall(p))
        {
            var no=ModContent.GetInstance<Aftertides>().GetPacket();
            no.Write(Refusal);no.Send(who);
        }
        return true;
    }
    internal static bool TryCall(Player player)
    {
        if(Main.netMode==NetmodeID.MultiplayerClient || Missing(player)!="")return false;
        var whistle=player.inventory[Pack(player,ModContent.ItemType<WhalebinderCall>())];
        int side=player.Center.X<2560?1:player.Center.X>Main.maxTilesX*16-2560?-1:player.direction<0?-1:1;
        Vector2 at=player.Center+new Vector2(869*side,-208);
        at.Y=Math.Clamp(at.Y,420,(Main.maxTilesY-30)*16);
        if(++next>4_000_000)next=1;
        int id=NPC.NewNPC(player.GetSource_ItemUse(whistle),(int)at.X,(int)at.Y,
            ModContent.NPCType<Whalebinder>(),1,0,0,next,0,player.whoAmI);
        if((uint)id>=Main.maxNPCs)return false;
        NPC head=Main.npc[id];
        if(head.ModNPC is not Whalebinder boss || !head.active || !boss.Rig(at,side))
        {
            if(head.ModNPC is Whalebinder failed)failed.Unrig();
            return false;
        }
        Say("Rise");
        return true;
    }
}
