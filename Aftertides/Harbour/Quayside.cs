using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static Terraria.ModLoader.ModContent;
using static Aftertides.Atlas;

namespace Aftertides;

public sealed partial class HarbourPlayer
{
    internal bool HeardTruth;
    internal Point BountyAt;
    internal int BountyDay = -1;
    public override void SaveData(TagCompound t) { if (HeardTruth) t["break"] = true; }
    public override void LoadData(TagCompound t) => HeardTruth = t.GetBool("break");
    public override void OnEnterWorld() { BountyDay = -1; BountyAt = default; }
}

public sealed partial class HarbourWorld
{
    // Captain's current port and manifest are world state, not a fresh roll on
    // every conversation or client. A named receipt expires on the following dawn.
    internal static Point MailAt { get; private set; }
    internal static int Lot { get; private set; }
    static int deliveryTime, missed, bountyType;
    static Point destination;
    static bool arrived;
    static readonly string[] JobZh = { "搁浅沉船", "盐晶洞", "悬潮礁天池", "汐肺窟", "悬河埠", "深礁河口", "邮驿", "回潮滩", "海岸" };
    static readonly string[] JobEn = { "the wreck", "the salt grotto", "the sky pool", "the karst", "Hanging River", "the deep reef", "a post station", "a strand", "the shore" };
    internal static string JobName => (Zh ? JobZh : JobEn)[bountyType];
    internal static string OfferName => L($"今日只这一件。{Lang.GetItemNameValue(CargoType(Lot))}　{Price(Lot)} 金",
        $"One per traveller. {Lang.GetItemNameValue(CargoType(Lot))}   {Price(Lot)} gold");
    static int Price(int which) => which switch { 0 => 6, 1 => 3, 2 => 5, 3 => 4, _ => 12 };
    static int CargoType(int which) => which switch {
        0 => ItemType<CrabSaddle>(), 1 => ItemType<GlowJar>(), 2 => ItemType<LetterPistol>(),
        3 => ItemType<Letterwhistle>(), _ => ItemType<GhostDinghy>()
    };

    static void ResetMail()
    {
        MailAt = destination = default;
        Lot = deliveryTime = bountyType = missed = 0;
        arrived = false;
    }
    static void SaveMail(TagCompound t)
    {
        t["mail"] = new int[] { MailAt.X, MailAt.Y, Lot, deliveryTime, missed, arrived ? 1 : 0 };
        t["job"] = new int[] { destination.X, destination.Y, bountyType };
    }
    static void LoadMail(TagCompound t)
    {
        var data = t.GetIntArray("mail");
        if (data.Length == 6) {
            MailAt = Safe(data[0],data[1]); Lot = Math.Clamp(data[2],0,4);
            deliveryTime = Math.Clamp(data[3],-1,52999); missed = Math.Clamp(data[4],0,3);
            arrived = data[5] == 1;
        }
        var job = t.GetIntArray("job");
        if (job.Length == 3) {
            destination = Safe(job[0],job[1]);
            bountyType = Math.Clamp(job[2],0,8);
        }
    }
    static void WriteMail(BinaryWriter w)
    {
        w.Write((ushort)MailAt.X); w.Write((ushort)MailAt.Y); w.Write((byte)Lot);
        w.Write((ushort)destination.X); w.Write((ushort)destination.Y); w.Write((byte)bountyType);
    }
    static void ReadMail(BinaryReader r)
    {
        MailAt = Safe(r.ReadUInt16(),r.ReadUInt16()); Lot = Math.Min(4,(int)r.ReadByte());
        destination = Safe(r.ReadUInt16(),r.ReadUInt16()); bountyType = Math.Min(8,(int)r.ReadByte());
    }

    static Point Beach(bool east)
    {
        int edge = Math.Min(330,Main.maxTilesX/5);
        for (int k = 238; k < edge+45; k+=2) {
            int x = east ? Main.maxTilesX-k : k;
            for (int y = 64; y < Main.worldSurface+25; y++) {
                if (!WorldGen.SolidTile(x,y)) continue;
                if (Main.tile[x,y-1].LiquidAmount == 0 && CanStand(x,y)) return new Point(x,y);
                break;
            }
        }
        return default;
    }

    static bool CanStand(int x, int y) =>
        WorldGen.InWorld(x,y,25) && WorldGen.SolidTile(x,y) &&
        !Collision.SolidCollision(new Vector2(x*16-4,y*16-45),24,45) &&
        !Collision.WetCollision(new Vector2(x*16-4,y*16-45),24,44);
    static Point FindHarbour()
    {
        int first = Main.rand.Next(7);
        for (int attempt = 0; attempt < 7; ++attempt) {
            int n = (first + attempt) % 7;
            if (n < 5) {
                Point q = n == 4 ? Cloudbank.Anchor : IsletPost.Origin(n);
                if (q == default) continue;
                for (int i = 0; i <= 22; i++)
                for (int j = -8; j < 16; j++) {
                    int x = q.X + (i%2 == 0 ? i/2 : -(i+1)/2), y = q.Y+j;
                    if (CanStand(x,y)) return new Point(x,y);
                }
            } else {
                var a = Beach(n == 6);
                if (a != default) return a;
            }
        }
        return default;
    }

    static string Berth(Point site)
    {
        // The sky signs and coast trading points have stable addresses.
        // Keep the arrival message localisable even on a dedicated server.
        for (int n=0;n<5;n++) {
            Point q = n==4 ? Cloudbank.Anchor : IsletPost.Origin(n);
            if (q!=default && Math.Abs(site.X-q.X)<=11 && site.Y-q.Y is >=-8 and <16)
                return "Mail"+n;
        }
        return site.X<Main.maxTilesX/2 ? "MailWest" : "MailEast";
    }

    static void UpdateMail(bool dawn,bool dusk)
    {
        if (dawn || deliveryTime == 0 && !arrived && Main.dayTime) {
            destination = default;
            deliveryTime = (missed >= 2 || Main.rand.NextBool(2)) ? Main.rand.Next(2700,23800) : -1;
            arrived = false;
            if (deliveryTime < 0) missed++;
            Sync();
        }
        if (dusk || (!Main.dayTime && MailAt != default)) {
            MailAt = default;
            Sync();
        }
        if (!Main.dayTime || deliveryTime <= 0 || Main.time < deliveryTime || arrived ||
            Main.invasionType > 0 || Busy() || Season != Watch.Calm || Main.GameUpdateCount%60 != 0) return;
        if (NPC.AnyNPCs(NPCType<PostSkipper>())) { arrived = true; return; }
        Point site = FindHarbour();
        if (site == default) { deliveryTime = -1; ++missed; return; }
        int id = NPC.NewNPC(new Terraria.DataStructures.EntitySource_Misc("Aftertides:Mailboat"),
            site.X*16+8,site.Y*16,NPCType<PostSkipper>());
        if ((uint)id >= Main.maxNPCs) return;
        MailAt = site;
        Lot = Main.rand.Next(NPC.downedPlantBoss ? 5 : 4);
        arrived = true;
        missed = 0;
        Main.npc[id].netUpdate = true;
        Sync();
        Announce(Berth(site),new Color(255,205,129));
    }

    static void PickJob()
    {
        if (destination != default) return;
        List<(Point point,int type)> goals = new();
        void Add(Point q,int kind) { if (WorldGen.InWorld(q.X,q.Y,20)) goals.Add((q,kind)); }
        Add(Wreck,0);
        Add(SaltRoom,1);
        Add(Site(ChartPoint.Sky),2);
        Add(KarstWorld.Entrance,3);
        if (Main.hardMode) Add(Cloudbank.Anchor,4);
        if (NPC.downedBoss3) Add(DeepReef.Mouth,5);
        for (int i=0;i<4;++i) Add(IsletPost.Origin(i),6);
        for (int i=0;i<5;++i) Add(Strand.Position(i),7);
        Add(Beach(days%2==0),8);
        // Even a completely mined-out old map has two reachable coastal coordinates.
        if (goals.Count == 0) Add(new Point(days%2==0 ? 225 : Main.maxTilesX-225,(int)Main.worldSurface-10),8);
        (destination,bountyType) = goals[(int)((uint)(Main.worldID+days)%goals.Count)];
        Sync();
    }

    static void Job(Player p)
    {
        if (receipts.Contains("B"+p.name)) { Tell(p,4); return; }
        PickJob();
        receipts.Add("A"+p.name);
        var h = p.GetModPlayer<HarbourPlayer>();
        h.BountyDay = days;
        h.BountyAt = destination;
        Tell(p,3,bountyType);
    }

    static void InspectJob(Player p)
    {
        var h = p.GetModPlayer<HarbourPlayer>();
        if (destination == default) return;
        // A server restart or a visit to the archipelago must not quietly
        // cancel an accepted survey. Resend only this sailor's pin, once.
        if (h.BountyDay != days || h.BountyAt != destination) {
            if (!receipts.Contains("A"+p.name) || receipts.Contains("B"+p.name)) return;
            h.BountyAt = destination;
            h.BountyDay = days;
            Tell(p,12);
        }
        if (Vector2.DistanceSquared(p.Center,destination.ToWorldCoordinates()) > 224*224 ||
            !receipts.Contains("A"+p.name) || !receipts.Add("B"+p.name)) return;
        receipts.Remove("A"+p.name);
        h.BountyDay = -1;
        h.BountyAt = default;
        var src = p.GetSource_Misc("Aftertides:Survey");
        int volume = Fisheries.Volume;
        p.QuickSpawnItem(src, Soundings.Spool(volume), 2);
        p.QuickSpawnItem(src, Material(volume), 8);
        p.QuickSpawnItem(src, ItemID.GoldCoin, 1+volume);
        int boss = Fisheries.Mark(volume);
        if (boss >= 0) p.QuickSpawnItem(src, Heritage.Seal(boss), 2);
        if (NPC.downedPlantBoss && !NPC.downedMoonlord) p.QuickSpawnItem(src,ItemType<UpwellingCoral>(),4);
        Tell(p,5);
    }

    static void SlotChanged(Player p,int s)
    {
        if (Main.netMode == NetmodeID.Server)
            NetMessage.SendData(MessageID.SyncEquipment,-1,-1,null,p.whoAmI,s,p.inventory[s].prefix);
    }

    // Network hosts only have the carried coins. Don't touch a client-side bank.
    // Keep the coins in their existing slots where possible. Change is a
    // normal world pickup if the last inventory slot is occupied.
    static bool Pay(Player p,int price)
    {
        if (Main.netMode == NetmodeID.SinglePlayer) return p.BuyItem(price);
        int Value(Item item) => item.type switch {
            ItemID.PlatinumCoin => 1000000, ItemID.GoldCoin => 10000,
            ItemID.SilverCoin => 100, ItemID.CopperCoin => 1, _ => 0
        };
        long funds = 0;
        for (int i = 0; i < 54; i++) funds += (long)Value(p.inventory[i])*p.inventory[i].stack;
        if (funds < price) return false;
        for (int v = 1; v <= 1000000 && price > 0; v *= 100)
        for (int i = 0; i < 54 && price > 0; i++) {
            var coin = p.inventory[i];
            if (Value(coin) != v) continue;
            int n = Math.Min(coin.stack,(price+v-1)/v);
            price -= n*v;
            coin.stack -= n;
            if (coin.stack == 0) coin.TurnToAir();
            SlotChanged(p,i);
        }
        for (int k = 0; price < 0; k++,price /= 100) {
            int n = (-price)%100;
            if (n > 0) p.QuickSpawnItem(p.GetSource_Misc("Aftertides:Change"),ItemID.CopperCoin+k,n);
        }
        return true;
    }

    static void Serve(Player p, Dispatch action, int index, int option)
    {
        if ((uint)index >= Main.maxNPCs) return;
        var npc = Main.npc[index];
        if (!npc.active || npc.ModNPC is not HarbourFolk folk ||
            Vector2.DistanceSquared(npc.Center,p.Center) > 195*195) return;
        switch (action) {
            case Dispatch.Bounty when folk.Job == Calling.Light:
                Job(p); break;
            case Dispatch.Gift when folk.Job == Calling.Mail:
                if (!Main.dayTime || MailAt == default || option != Lot || receipts.Contains("M"+p.name)) { Tell(p,6); return; }
                if (!Pay(p, Item.buyPrice(gold:Price(Lot)))) { Tell(p,7); return; }
                receipts.Add("M"+p.name);
                p.QuickSpawnItem(p.GetSource_Misc("Aftertides:Consignment"),CargoType(Lot));
                Tell(p,8,CargoType(Lot));
                break;
            case Dispatch.Tune or Dispatch.Shine when folk.Job == Calling.Song:
                if (!Pay(p, Item.buyPrice(gold:1))) { Tell(p,7); return; }
                int effect = action == Dispatch.Tune ? BuffType<TuningFork>() : BuffType<ClearSong>();
                p.AddBuff(effect,30*3600);
                Tell(p,9,effect);
                break;
            case Dispatch.Trade or Dispatch.Reroll when folk.Job == Calling.Maps:
                int slot = option/512, product = (option%512)/5, source = option%512%5;
                if (option < 0 || (uint)slot >= 50) return;
                Item old = p.inventory[slot];
                if (old.favorited || old.IsAir) { Tell(p,10); return; }
                int output;
                if (action == Dispatch.Trade && old.ModItem is Warrant w && w.Index%5 == source && old.stack >= 2 &&
                    product != w.Index && product/5 == w.Index/5 && Voyage.Cleared(product)) {
                    output = Heritage.Seal(product);
                    old.stack -= 2;
                    if (old.stack == 0) old.TurnToAir();
                    p.QuickSpawnItem(p.GetSource_Misc("Aftertides:Exchange"),output);
                } else if (action == Dispatch.Reroll && old.ModItem is TideJewel gem && gem.Slot%4 == source && product < 80 &&
                    gem.Slot != product && product/4 == gem.Slot/4) {
                    if (!Pay(p,Item.buyPrice(silver:50))) { Tell(p,7); return; }
                    output = JewelBook.For(product/4,product%4);
                    int prefix = old.prefix;
                    old.SetDefaults(output);
                    if (prefix != 0) old.Prefix(prefix);
                } else { Tell(p,10); return; }
                SlotChanged(p,slot);
                Tell(p,8,output);
                break;
        }
    }

    // Coordinates ride on the existing success reply. The opening sound
    // and glint occur only after a locked chest really paid out.
    static void OpenedAt(Player p,Vector2 origin)
    {
        Point tile=origin.ToTileCoordinates();
        Tell(p,2,tile.X | tile.Y << 16);
    }

    static void Feedback(Player player, byte key, int data)
    {
        var h = player.GetModPlayer<HarbourPlayer>();
        if (key is 3 or 12) { h.BountyAt = destination; h.BountyDay = days; }
        if (key == 12) return;
        if (key == 5) { h.BountyDay = -1; h.BountyAt = default; }
        if (key == 9 && (data == BuffType<TuningFork>() || data == BuffType<ClearSong>())) {
            if (Main.netMode == NetmodeID.MultiplayerClient) player.AddBuff(data,30*3600);
            SoundEngine.PlaySound(SoundID.Item4, player.Center);
            Soundboard.Chime(player.Center,data == BuffType<TuningFork>() ? 4 : 5);
        }
        if (key==2) {
            var at=new Point(data&65535,data>>16);
            if (WorldGen.InWorld(at.X,at.Y,1)) {
                var lid=at.ToWorldCoordinates(8,0);
                Foredeck.Play("Catch",lid,Vector2.UnitX,.96f);
                DeckSound.Play("Clasp",lid,.8f);
            }
            return;
        }
        string line = key switch {
            1 => L("现在潮势不稳。","The tide is unsettled."),
            3 => L($"替我去{JobName}看一眼。天亮前到，酬劳随船送去。",$"Check {JobName} before dawn. I'll send your pay there."),
            4 => L("今天的工钱已经结了。","We're square for today."),
            5 => L("巡岸归报 · 悬赏已送达","Survey complete · pay delivered"),
            6 => L("这趟已经卖完了。","All sold for this crossing."),
            7 => L("身上的钱还不够。","You're not carrying enough coins."),
            8 when (uint)data < ItemLoader.ItemCount => Lang.GetItemNameValue(data),
            9 => L("听，余音还在。","Hear it linger?"),
            10 => L("这件货变过了，再选一次吧。","The item changed. Choose again."),
            11 => L("到对应的水域再吹螺。","Try the conch at the right waters."),
            _ => ""
        };
        if (line.Length == 0) return;
        if (player.talkNPC >= 0 && key is >= 3 and <= 10 && key != 5) Main.npcChatText = line;
        else Main.NewText(line,new Color(238,212,154));
    }
}
