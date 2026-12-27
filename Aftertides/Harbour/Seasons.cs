using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Chat;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

public abstract class HarbourSignal : HarbourItem
{
    internal abstract Watch Event { get; }
    public override void SetDefaults()
    {
        Item.width = 34; Item.height = 32;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useTime = Item.useAnimation = 36;
        Item.UseSound = Event == Watch.Rain ? SoundID.Item35 : SoundID.Item37;
        Item.rare = Event switch { Watch.Fog => ItemRarityID.Green, Watch.Rain => ItemRarityID.Pink, _ => ItemRarityID.Lime };
        Item.value = Item.sellPrice(silver:20);
    }
    public override bool CanUseItem(Player player) => HarbourWorld.Period(Event,player);
    public override bool? UseItem(Player player)
    {
        if (Main.myPlayer == player.whoAmI)
            HarbourWorld.Request(player, Event switch { Watch.Fog => Dispatch.Fog, Watch.Rain => Dispatch.Rain, _ => Dispatch.Lights });
        return true;
    }
}
public sealed class FogHorn : HarbourSignal
{
    internal override Watch Event => Watch.Fog;
    public override void AddRecipes() => CreateRecipe().AddIngredient<BrineShell>(4).AddIngredient<SaltAzurite>(4)
        .AddTile(TileID.Anvils).AddCondition(Condition.DownedEyeOfCthulhu).Register();
}
public sealed class RainChime : HarbourSignal
{
    internal override Watch Event => Watch.Rain;
    public override void AddRecipes() => CreateRecipe().AddIngredient<CloudDown>(5).AddIngredient<SonorousCopper>(5)
        .AddTile(TileID.Anvils).AddCondition(Condition.Hardmode).Register();
}
public sealed class GhostStandard : HarbourSignal
{
    internal override Watch Event => Watch.Lights;
    public override void AddRecipes() => CreateRecipe().AddIngredient(ItemID.Silk,5).AddIngredient<HangingDew>(3)
        .AddIngredient(ItemID.SoulofNight,5).AddTile(TileID.MythrilAnvil).AddCondition(Condition.DownedPlantera).Register();
}

public sealed partial class HarbourWorld
{
    internal static Watch Season { get; private set; }
    internal static int Wave { get; private set; }
    internal static int Points { get; private set; }
    internal static int Remaining { get; private set; }
    internal static int Goal => Season switch {
        Watch.Fog => 42, Watch.Rain => 60, Watch.Lights => Wave == 1 ? 18 : Wave == 2 ? 26 : 34, _ => 1
    };
    internal static bool Final => Season != Watch.Calm && Points >= Goal && (Season != Watch.Lights || Wave == 3);
    internal static KeeperKind Commander => Season switch {
        Watch.Fog => KeeperKind.Salvager, Watch.Rain => KeeperKind.Cruiser, _ => KeeperKind.Captain
    };
    const int FleetBytes = 11;
    static int breathe, spawnClock, chestClock, nextSailor, idle, slack;
    // The commander can disappear when the last player leaves the surface,
    // during an invasion or on save. Restore his health, not an extra loot roll.
    static int savedLife;
    internal static void Remember(SeaWarden boss)
    {
        if (Authority && Final && boss.Kind==Commander && boss.NPC.life>0)
            savedLife=boss.NPC.life;
    }

    internal static bool Target(NPC n, bool surface)
    {
        float nearest = 1950f*1950f;
        int who=Main.maxPlayers;
        foreach (var p in Main.ActivePlayers) {
            if (surface ? !OnDeck(p) : !Live(p)) continue;
            float length=Vector2.DistanceSquared(n.Center,p.Center);
            if (length>=nearest) continue;
            nearest=length;
            who=p.whoAmI;
        }
        if (who==Main.maxPlayers) return false;
        if (who!=n.target && Authority) n.netUpdate=true;
        n.target=who;
        return true;
    }
    internal static bool Paused { get; private set; }
    internal static bool OnDeck(Player p) => Live(p) && p.Center.Y/16 < Main.worldSurface + 25;
    internal static bool InSky(Vector2 v) => v.Y < Main.worldSurface*16*.64;
    internal static int Signal(Watch w) => w switch {
        Watch.Fog => ItemType<FogHorn>(), Watch.Rain => ItemType<RainChime>(), Watch.Lights => ItemType<GhostStandard>(), _ => -1
    };
    internal static string Title(Watch kind) => Language.GetTextValue("Mods.Aftertides.Harbour." + kind);
    internal static Color Colour => Season switch {
        Watch.Fog => new Color(249,203,122), Watch.Rain => new Color(136,229,255), _ => new Color(116,243,207)
    };
    static bool Conflict => Main.invasionType != 0 || Main.pumpkinMoon || Main.snowMoon || Main.eclipse ||
        Main.bloodMoon || Crossing.Running || Atlas.Busy() || Terraria.GameContent.Events.DD2Event.Ongoing;

    internal static bool Period(Watch kind,Player p) =>
        Season == Watch.Calm && Home && OnDeck(p) && !Conflict && !StandingGuard() && kind switch {
            Watch.Fog => NPC.downedBoss1, Watch.Rain => Main.hardMode, Watch.Lights => NPC.downedPlantBoss && !Main.dayTime,
            _ => false
        };
    static void ResetFleet()
    {
        Season = Watch.Calm;
        Wave = Points = Remaining = spawnClock = chestClock = nextSailor = idle = breathe = slack = savedLife = 0;
        Paused = false;
    }
    static void SaveFleet(TagCompound tag)
    {
        if (Season == Watch.Calm) return;
        if (Final) foreach (var n in Main.ActiveNPCs) if (n.ModNPC is SeaWarden boss) Remember(boss);
        tag["tide"] = new int[] { (int)Season,Wave,Points,Remaining,breathe,savedLife };
        tag["standby"] = Paused;
        tag["flotsam"] = chestClock;
        tag["afloat"] = idle;
    }
    static void LoadFleet(TagCompound tag)
    {
        var v = tag.GetIntArray("tide");
        if (v.Length is not (5 or 6) || v[0] is < 1 or > 3 || v[3] <= 0) return;
        Season = (Watch)v[0];
        Wave = Season == Watch.Lights ? Math.Clamp(v[1],1,3) : 1;
        Remaining = Math.Min(9*3600,v[3]);
        Points = Math.Clamp(v[2],0,Goal);
        breathe = Math.Clamp(v[4],0,300);
        savedLife = v.Length == 6 && Final ? Math.Max(0,v[5]) : 0;
        Paused = tag.GetBool("standby");
        idle = Math.Clamp(tag.GetInt("afloat"),0,9*3600);
        chestClock = Math.Clamp(tag.GetInt("flotsam"),0,365);
        spawnClock = 90;
    }

    static void WriteFleet(BinaryWriter w)
    {
        w.Write((byte)Season); w.Write((byte)Wave); w.Write((ushort)Points);
        w.Write(Remaining); w.Write((ushort)breathe); w.Write(Paused);
    }

    static void ReadFleet(BinaryReader r)
    {
        Watch current = (Watch)r.ReadByte();
        int wave = r.ReadByte(), score = r.ReadUInt16(), time = r.ReadInt32(), pause = r.ReadUInt16();
        bool asleep = r.ReadBoolean();
        if ((uint)current > 3 || wave > 3 || time is < 0 or > 32400 || pause > 300) return;
        Season = current; Wave = wave; Remaining = time;
        Points = Math.Min(Goal,score); breathe = pause; Paused = asleep;
    }
    static void PredictFleet()
    {
        if (Paused || Season == Watch.Calm) return;
        if (breathe > 0) --breathe;
        if (Remaining > 0) --Remaining;
    }
    static void SendFleet()
    {
        if (Main.netMode != NetmodeID.Server) return;
        var m = GetInstance<Aftertides>().GetPacket();
        m.Write(WeatherReport);
        WriteFleet(m);
        m.Send();
    }
    internal static void Announce(string line, Color tint)
    {
        string name = "Mods.Aftertides.Harbour." + line;
        if (Main.netMode == NetmodeID.Server) ChatHelper.BroadcastChatMessage(NetworkText.FromKey(name),tint);
        else Main.NewText(Language.GetTextValue(name),tint);
    }
    internal static bool StartFleet(Watch kind,Player captain)
    {
        if (!Authority || !Period(kind,captain)) return false;
        ResetFleet();
        Season = kind;
        Wave = 1;
        // Six to eight minutes of engaged play. Going mining, a vanilla
        // invasion, or a tide-lord encounter never costs the crew their score.
        Remaining = kind == Watch.Lights ? 28800 : 21600;
        spawnClock = 40; chestClock = 10;
        Announce(kind+"Start",Colour);
        SendFleet();
        return true;
    }

    static void BreakWatch(bool victory)
    {
        if (Season == Watch.Calm) return;
        Announce(victory ? Season+"Won" : "Depart",Colour);
        ResetFleet();
        slack = 3600;
        SendFleet();
    }

    internal static void Score(Watch from,int amount)
    {
        if (!Authority || Season == Watch.Calm || from != Season || Paused || breathe > 0 || Final || amount <= 0) return;
        Points = Math.Min(Goal,Points+amount);
        if (Points >= Goal) {
            if (Final) { breathe = 110; Announce(Season+"Boss",Colour); }
            else { ++Wave; Points = 0; breathe = 205; Announce(Wave == 2 ? "Vanguard" : "Flagship", Colour); }
        }
        SendFleet();
    }

    static Player Sailor()
    {
        int first = nextSailor;
        for (int i = 0; i < Main.maxPlayers; i++) {
            int id = (first+i)%Main.maxPlayers;
            Player p = Main.player[id];
            if (!OnDeck(p)) continue;
            nextSailor = (id+1)%Main.maxPlayers;
            return p;
        }
        return null;
    }

    static void WeatherRoll(bool dawn, bool dusk, bool rain)
    {
        if (slack > 0 || !(dawn || dusk || rain) || NPC.downedMoonlord) return;
        // Natural events stop after the seal breaks. All three calls still work.
        Watch next = dusk && NPC.downedPlantBoss && Main.rand.NextBool(4) ? Watch.Lights :
            rain && Main.hardMode && Main.rand.NextBool(3) ? Watch.Rain :
            dawn && NPC.downedBoss1 && !Main.hardMode && Main.rand.NextBool(4) ? Watch.Fog : Watch.Calm;
        if (next != Watch.Calm && Sailor() is Player p) StartFleet(next,p);
    }

    static void UpdateFleet(bool dawn, bool dusk, bool rain)
    {
        if (slack > 0) --slack;
        if (Season == Watch.Calm) { WeatherRoll(dawn,dusk,rain); return; }
        if (Season == Watch.Lights && Main.dayTime) { BreakWatch(false); return; }
        if (Main.GameUpdateCount%30 == 0) {
            bool paused = Conflict || Sailor() == null;
            if (paused != Paused) { Paused = paused; SendFleet(); }
            if (Paused) {
                if ((idle += 30) > 9 * 3600 && Sailor() == null) BreakWatch(false);
                return;
            }
            idle = 0;
        }
        if (Paused) return;
        if (--Remaining <= 0) { BreakWatch(false); return; }
        if (Remaining%300 == 0) SendFleet();
        if (breathe > 0) { --breathe; return; }

        if (Final) {
            if (Main.GameUpdateCount%45 != 0 || StandingGuard() || Conflict) return;
            Player victim = Sailor();
            if (victim == null) return;
            int facing = victim.Center.X < Main.maxTilesX*8 ? -1 : 1;
            Summon(Commander,victim,victim.Center + new Vector2(facing*615,Season == Watch.Rain ? -284 : -135));
            return;
        }
        if (Season == Watch.Fog && --chestClock <= 0) {
            chestClock = ScatterBox(Sailor()) ? 365 : 78;
        }
        if (--spawnClock > 0) return;
        spawnClock = Season switch { Watch.Fog => 128, Watch.Rain => 107, _ => 108 - Wave*15 };
        if (Conflict) return;
        int people = 0, living = 0, slots = 0;
        foreach (var p in Main.ActivePlayers) if (OnDeck(p)) people++;
        foreach (var n in Main.ActiveNPCs) {
            slots++;
            if (n.ModNPC is FleetFoe) ++living;
        }
        int room = Math.Min(17, (Season == Watch.Lights ? 6+Wave : 6) + Math.Max(0,people-1)*2)-living;
        room = Math.Min(room,Main.maxNPCs-slots-12);
        if (room <= 0 || people == 0) return;
        int batch = Season == Watch.Lights ? Wave+1 : Season == Watch.Rain ? 2 : 1;
        for (int i=0; i<Math.Min(room,batch); i++) Deploy(Sailor(),i);
    }

    internal static void CommanderDown(KeeperKind kind)
    {
        if (!Authority) return;
        defeated |= 1 << (int)kind;
        if (Season != Watch.Calm && Commander == kind && Final) BreakWatch(true);
        Sync();
    }
}

public sealed partial class HarbourPlayer
{
    void Buoyancy()
    {
        if (HarbourWorld.Season != Watch.Rain || HarbourWorld.Paused || !HarbourWorld.OnDeck(Player) ||
            Player.mount.Active || Player.wet || Player.controlDown || Player.grappling[0] != -1) return;
        Player.gravity *= .68f;
        Player.maxFallSpeed *= .76f;
    }
}

public sealed class SeasonalSpawns : GlobalNPC
{
    public override void EditSpawnRate(Player player,ref int spawnRate,ref int maxSpawns)
    {
        if (HarbourWorld.Season == Watch.Calm || HarbourWorld.Paused || Othersea.Active || !HarbourWorld.OnDeck(player)) return;
        spawnRate = Math.Max(640,spawnRate);
        maxSpawns = Math.Min(4,maxSpawns);
    }
}
