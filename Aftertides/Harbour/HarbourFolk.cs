using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent.Bestiary;
using Terraria.GameContent.Personalities;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;
using static Aftertides.Atlas;

namespace Aftertides;

internal enum Calling { Light, Maps, Song, Mail }

public abstract class HarbourFolk : ModNPC
{
    internal abstract Calling Job { get; }
    bool Visitor => Job == Calling.Mail;
    public override string Texture => "Aftertides/Assets/Harbour/" + Name;
    public override void SetStaticDefaults()
    {
        Main.npcFrameCount[Type] = 25;
        TownNPCStayingHomeless = Visitor;
        NPCID.Sets.ExtraFramesCount[Type] = 9;
        NPCID.Sets.AttackFrameCount[Type] = 4;
        NPCID.Sets.DangerDetectRange[Type] = 545;
        NPCID.Sets.AttackType[Type] = 0;
        NPCID.Sets.AttackTime[Type] = 60;
        NPCID.Sets.AttackAverageChance[Type] = 30;
        NPCID.Sets.HatOffsetY[Type] = 4;
        NPCID.Sets.NoTownNPCHappiness[Type] = Visitor;
        NPCID.Sets.TownNPCBestiaryPriority.Add(Type);
        if (Visitor) return;
        NPC.Happiness.SetBiomeAffection<OceanBiome>(AffectionLevel.Like);
        if (Job == Calling.Light) NPC.Happiness.SetNPCAffection(NPCID.Angler, AffectionLevel.Love);
        if (Job == Calling.Maps) NPC.Happiness.SetNPCAffection(NPCID.Pirate, AffectionLevel.Love);
        if (Job == Calling.Song) NPC.Happiness.SetNPCAffection(NPCID.PartyGirl, AffectionLevel.Love);
    }

    public override void SetDefaults()
    {
        NPC.width = 20;
        NPC.height = 42;
        NPC.townNPC = NPC.friendly = true;
        NPC.aiStyle = NPCAIStyleID.Passive;
        NPC.damage = 13;
        NPC.defense = 18;
        NPC.lifeMax = 260;
        NPC.knockBackResist = .52f;
        NPC.HitSound = SoundID.NPCHit1;
        NPC.DeathSound = SoundID.NPCDeath1;
        NPC.homeless = true;
        AnimationType = NPCID.Guide;
    }

    public override void SetBestiary(BestiaryDatabase database, BestiaryEntry entry)
    {
        entry.Info.Add(BestiaryDatabaseNPCsPopulator.CommonTags.SpawnConditions.Biomes.Ocean);
        entry.Info.Add(new FlavorTextBestiaryInfoElement("Mods.Aftertides.Bestiary." + Name));
    }

    public override bool CanTownNPCSpawn(int numTownNPCs) => HarbourWorld.Home && Job switch {
        Calling.Light => Voyage.Cleared(0),
        Calling.Maps => HarbourWorld.CanMoveIn,
        Calling.Song => ReefWorld.Voices != 0,
        _ => false
    };
    public override List<string> SetNPCNameList() => Job switch {
        Calling.Light => new() { L("老汀","Old Finn"), L("阿汐伯","Uncle Tide"), L("桐叔","Keeper Tom") },
        Calling.Maps => new() { L("洛珂","Lorca"), L("织湾","Vela"), L("缇娜","Tina") },
        Calling.Song => new() { L("铃音","Rin"), L("弦月","Lyra"), L("依莎","Isa") },
        _ => new() { L("小满","Max"), L("阿桅","Pip"), L("飞舟","Flynn") }
    };
    public override bool CanChat() => true;
    public override void TownNPCAttackStrength(ref int damage, ref float knockback)
    {
        damage = Main.hardMode ? 35 : 15;
        knockback = 4;
    }
    public override void TownNPCAttackCooldown(ref int cooldown, ref int randExtraCooldown)
    { cooldown = 35; randExtraCooldown = 20; }
    public override void TownNPCAttackProj(ref int projType, ref int attackDelay)
    { projType = ProjectileID.ThrowingKnife; attackDelay = 12; }
    public override void TownNPCAttackProjSpeed(ref float multiplier, ref float gravityCorrection, ref float randomOffset)
    { multiplier = 10; randomOffset = .4f; gravityCorrection = 1.6f; }

    public override void AI()
    {
        if (!Visitor) return;
        // Do not send the travelling skipper to the spare room at the other
        // end of the world. He keeps his allotted port until he sails.
        NPC.homeless = true;
        if (HarbourWorld.MailAt == default) {
            if (!Main.dayTime) HarbourWorld.Dismiss(NPC);
            return;
        }
        Vector2 home = HarbourWorld.MailAt.ToWorldCoordinates(8,-21);
        if (Math.Abs(NPC.Center.X-home.X) > 116 && NPC.velocity.Y == 0) {
            NPC.direction = NPC.spriteDirection = Math.Sign(home.X-NPC.Center.X);
            NPC.velocity.X = 1.25f * NPC.direction;
        }
    }

    public override void AddShops()
    {
        var shop = new NPCShop(Type, "Pier");
        void Offer(int type, int price, params Condition[] conditions) =>
            shop.Add(new Item(type) { shopCustomPrice = price }, conditions);
        if (Job == Calling.Light) {
            Offer(ItemID.Torch, 50);
            Offer(ItemID.Glowstick, 65);
            Offer(ItemID.ShinePotion, Item.buyPrice(silver:22));
            Offer(ItemID.MiningHelmet, Item.buyPrice(gold:3));
            Offer(ItemType<SurveyBeacon>(), Item.buyPrice(silver:85));
            Offer(ItemType<WatchConch>(), Item.buyPrice(gold:2));
            Offer(ItemType<FogHorn>(), Item.buyPrice(gold:1), Condition.DownedEyeOfCthulhu);
            Offer(ItemType<RainChime>(), Item.buyPrice(gold:2), Condition.Hardmode);
            Offer(ItemType<GhostStandard>(), Item.buyPrice(gold:3), Condition.DownedPlantera);
            Offer(ItemType<InnerLantern>(), Item.buyPrice(gold:1), Condition.DownedMoonLord);
        } else if (Job == Calling.Maps) {
            Offer(ItemType<DiveChart>(), Item.buyPrice(gold:1));
            Offer(ItemType<WatchConch>(), Item.buyPrice(gold:2));
            Offer(ItemType<SoundingLead>(), Item.buyPrice(silver:80));
            Offer(ItemID.SpelunkerPotion, Item.buyPrice(silver:33));
            Offer(ItemID.Rope, 10);
            Offer(ItemID.Flipper, Item.buyPrice(gold:1));
            Offer(ItemID.SonarPotion, Item.buyPrice(silver:19));
            Offer(ItemID.FishingPotion, Item.buyPrice(silver:23));
        } else if (Job == Calling.Song) {
            Offer(ItemID.Harp, Item.buyPrice(gold:2));
            Offer(ItemID.Bell, Item.buyPrice(gold:1));
            Offer(ItemID.DrumSet, Item.buyPrice(gold:2));
            for (int i = 0; i < Count; i++) {
                int k = i;
                Offer(Box(i), Item.buyPrice(gold:5+i/5),
                    new Condition(Language.GetText("Mods.Aftertides.WakeConditions."+Data[i].Key), () => Voyage.Cleared(k)));
            }
        } else {
            Offer(ItemType<Undelivered>(), Item.buyPrice(silver:35));
            Offer(ItemType<BoatPaint>(), Item.buyPrice(silver:24));
            Offer(ItemID.Paintbrush, Item.buyPrice(gold:1));
            Offer(ItemID.PaintRoller, Item.buyPrice(gold:1));
            Offer(ItemID.DeepTealPaint, 55);
            Offer(ItemID.SkyBluePaint, 45);
            Offer(ItemID.OrangePaint, 45);
            Offer(ItemID.LivingFlameDye, Item.buyPrice(gold:2), Condition.Hardmode);
        }
        shop.Register();
    }

    int page, choice;
    public override string GetChat()
    {
        page = choice = 0;
        bool after = NPC.downedMoonlord;
        bool late = NPC.downedPlantBoss;
        if (Job == Calling.Light) {
            if (after && !Main.LocalPlayer.GetModPlayer<HarbourPlayer>().HeardTruth) {
                Main.LocalPlayer.GetModPlayer<HarbourPlayer>().HeardTruth = true;
                return L("我守的这盏灯，是从外面带回来的。月亮把我们的家封在里头了。你看见的那些废墟，才是陆地如今的样子。",
                    "I brought this lamp in from outside. The moon sealed our home inside it. Those ruins are what the land looks like now.");
            }
            if (after) return L("今早我给对岸也点了灯。那边的我，手脚怕是慢了。","I lit the lamp on the far side too. I expect I'm getting slow over there.");
            if (HarbourWorld.Season == Watch.Fog) return L("雾里那口箱子，跟着潮跑的可以撬，横着走的会咬人。","A box that drifts with the tide is yours. One that walks sideways bites.");
            if (late) return L("船队又撞上那片空海了。你听，他们喊的是咱们的名字。","The fleet hit empty sea again. Listen. They're calling our names.");
            if (Main.hardMode) return L("从前雨是落进海里的。现在轮到海回去了。","Rain used to fall into the sea. Now the sea has somewhere to be.");
            return Main.dayTime ? L("潮痕每天都停在第七级台阶。我都快忘了淹到膝盖是什么滋味。","The tide stops at the seventh step every day. I miss getting my knees wet.") :
                L("睡不着就坐一会儿。我等一艘没写归期的船。","Sit with me if you can't sleep. I'm waiting for a ship with no return date.");
        }
        if (Job == Calling.Maps) {
            if (after) return L("我把两张地图对着灯一照，连你在家门口挖的小坑都对上了。","I held both charts to the light. Even that hole by your door matched.");
            if (late) return L("每次画到边界，墨水都会从纸背渗回来。","Whenever I draw the rim, the ink seeps back through the other side.");
            if (HarbourWorld.SaltRoom == default) return L("这儿的石层太薄，结不出大盐晶。带上守潮螺，到地下吹一声试试。","No room for a great crystal in this rock. Try a watch conch below ground.");
            return L("船长把钥匙挂在螃蟹身上。图纸画得再准，也架不住它会跑。","The captain tied the key to a crab. Try charting that.");
        }
        if (Job == Calling.Song) {
            if (after) return L("你推开那扇门，一首曲子才算有了第二声部。","When you opened that door, our song found its second voice.");
            return Main.hardMode ? L("铜管里能听到鲸声。再低一个八度，好像还有人说话。","A whale sings in the brass. An octave lower, I can almost make out words.") :
                L("潮谣螺歇一口气的时候，远处总有一声回唱。它也在听。","When the shell pauses, there's always an answer. It listens, too.");
        }
        return after ? L("总算能把两边的回信一起送了。邮费还是一份。","At last I can deliver both replies. One stamp will do.") :
            L("同一条街、同一扇门、两位收件人。算了，先交给你吧。","One street, one door, two addressees. Perhaps you could take this one.");
    }

    public override void SetChatButtons(ref string button, ref string second)
    {
        button = page == 0 ? Language.GetTextValue("LegacyInterface.28") : page switch {
            1 => L("洗练", "Recast"), 2 => L("兑换", "Trade"), 3 => L("合拍", "Cadence"),
            4 => L("买下", "Buy"), _ => L("确定","Confirm")
        };
        second = page == 0 ? Job switch {
            Calling.Light => L("今日悬赏","Bounty"), Calling.Maps => L("宝珠与航印","Jewels & seals"),
            Calling.Song => L("点曲","Request"), _ => L("限量货","Special")
        } : page switch {
            1 => L("换航印","Seals"), 2 => L("返回","Back"), 3 => L("明灯","Lamplight"),
            4 => L("返回","Back"), _ => L("下一件","Next")
        };
    }

    // Offer an exact input and output before confirming. Never take a favourite,
    // an equipped jewel or a stack that moved while the dialogue was on screen.
    readonly record struct Deal(int Slot, int Product, bool Gem, int Source)
    {
        public int Code => Slot * 512 + Product * 5 + Source;
        public string Summary(Player p)
        {
            Item original = p.inventory[Slot];
            int result = Gem ? JewelBook.For(Product/4,Product%4) : Heritage.Seal(Product);
            return Gem ? L($"{original.Name} → {Lang.GetItemNameValue(result)}　50 银",
                            $"{original.Name} → {Lang.GetItemNameValue(result)}   50 silver") :
                L($"{original.Name} ×2 → {Lang.GetItemNameValue(result)}", $"2 {original.Name} → {Lang.GetItemNameValue(result)}");
        }
    }
    List<Deal> offers;

    void SelectDeals(bool gems)
    {
        var player = Main.LocalPlayer;
        offers = new List<Deal>();
        choice = 0;
        for (int s = 0; s < 50; s++) {
            Item item = player.inventory[s];
            if (item.IsAir || item.favorited) continue;
            if (gems && item.ModItem is TideJewel jewel) {
                for (int i = 1; i < 4; i++) offers.Add(new Deal(s,jewel.Slot/4*4+(jewel.Slot+i)%4,true,jewel.Slot%4));
            }
            if (!gems && item.stack >= 2 && item.ModItem is Warrant seal) {
                for (int i = 1; i < 5; i++) {
                    int target = seal.Index/5*5+(seal.Index+i)%5;
                    if (Voyage.Cleared(target)) offers.Add(new Deal(s,target,false,seal.Index%5));
                }
            }
        }
        page = gems ? 1 : 2;
        Main.npcChatText = offers.Count == 0 ? (gems ?
            L("要洗练的宝珠放在背包里。收藏过的，我不碰。","I can recut a jewel in your pack. Favourites stay put.") :
            L("两枚相同航印，换同卷已击败潮主的另一枚。","Two matching seals for another defeated lord's seal in the same volume.")) :
            L($"挑一笔生意？　{offers.Count} 种","Choose a trade.   "+offers.Count+" available");
    }

    void Preview()
    {
        page = 5;
        Main.npcChatText = $"{choice+1} / {offers.Count}    " + offers[choice].Summary(Main.LocalPlayer);
    }

    public override void OnChatButtonClicked(bool first, ref string shopName)
    {
        var p = Main.LocalPlayer;
        void Ask(Dispatch action, int variant = -1) => HarbourWorld.Request(p,action,NPC.whoAmI,variant);
        SoundEngine.PlaySound(SoundID.MenuTick);
        switch (page) {
            case 0:
                if (first) { shopName = "Pier"; return; }
                switch (Job) {
                    case Calling.Light: Ask(Dispatch.Bounty); break;
                    case Calling.Maps: SelectDeals(true); break;
                    case Calling.Song:
                        page = 3;
                        Main.npcChatText = L("一曲 1 金，余音 30 分钟。合拍拓宽两成擦弹范围，明灯照远两成。",
                            "1 gold · 30 min. Cadence adds 20% graze range. Lamplight adds 20% lantern reach.");
                        break;
                    case Calling.Mail:
                        page = 4;
                        Main.npcChatText = HarbourWorld.OfferName;
                        break;
                }
                return;
            case 1:
            case 2:
                if (first && offers.Count > 0) { Preview(); return; }
                if (page == 1 && !first) { SelectDeals(false); return; }
                break;
            case 3: page = 0; Ask(first ? Dispatch.Tune : Dispatch.Shine); return;
            case 4: if (first) { page = 0; Ask(Dispatch.Gift, HarbourWorld.Lot); return; } break;
            case 5:
                if (first) {
                    var d = offers[choice];
                    page = 0;
                    Ask(d.Gem ? Dispatch.Reroll : Dispatch.Trade, d.Code);
                    return;
                }
                if (++choice < offers.Count) { Preview(); return; }
                break;
        }
        Main.npcChatText = GetChat();
    }
}

[AutoloadHead]
public sealed class OldWick : HarbourFolk { internal override Calling Job => Calling.Light; }
[AutoloadHead]
public sealed class WreckSurveyor : HarbourFolk { internal override Calling Job => Calling.Maps; }
[AutoloadHead]
public sealed class PitchKeeper : HarbourFolk { internal override Calling Job => Calling.Song; }
[AutoloadHead]
public sealed class PostSkipper : HarbourFolk { internal override Calling Job => Calling.Mail; }
