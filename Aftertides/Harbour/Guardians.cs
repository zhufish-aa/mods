using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

public sealed class WatchConch : HarbourItem
{
    public override void SetDefaults()
    {
        Item.width = Item.height = 32;
        Item.useStyle = ItemUseStyleID.HoldUp;
        Item.useAnimation = Item.useTime = 38;
        Item.rare = ItemRarityID.Green;
        Item.UseSound = SoundID.Item37;
        Item.value = Item.sellPrice(silver:32);
    }

    public override void ModifyTooltips(System.Collections.Generic.List<TooltipLine> lines)
    {
        if (Main.gameMenu || Main.dedServ || !HarbourWorld.Home || Main.myPlayer >= Main.maxPlayers) return;
        if (HarbourWorld.Waterway(Main.LocalPlayer) is KeeperKind kind)
            lines.Add(new TooltipLine(Mod,"Hears",Lang.GetNPCNameValue(SeaWarden.TypeOf(kind))) { OverrideColor = new Color(128,236,209) });
    }

    public override bool? UseItem(Player player)
    {
        if (player.whoAmI != Main.myPlayer) return true;
        if (HarbourWorld.Waterway(player) is KeeperKind k)
            HarbourWorld.Request(player,(Dispatch)((int)Dispatch.Wreck+(int)k));
        else Main.NewText(Atlas.L("这里没有回声。","No echo here."),new Color(153,193,202));
        return true;
    }

    public override void AddRecipes() => CreateRecipe().AddIngredient<BrineShell>(6)
        .AddIngredient<SaltAzurite>(6).AddTile(TileID.Anvils).Register();
}

public sealed partial class HarbourWorld
{
    static readonly int[] shoreRest = new int[4];
    static void RestGuardians() => Array.Clear(shoreRest);

    internal static bool StandingGuard()
    {
        foreach (var n in Main.ActiveNPCs) if (n.ModNPC is SeaWarden) return true;
        return false;
    }

    // Missing/destroyed landmarks must never require world regeneration.
    // A naturally present site still gets its first encounter in context.
    internal static KeeperKind? Waterway(Player p)
    {
        if (!Home || !Live(p)) return null;
        var q = p.Center.ToTileCoordinates();
        bool coast = Fisheries.Shore(q);
        if (Main.hardMode && (Cloudbank.Visiting(p) ||
            (Cloudbank.Anchor == default || Defeated(KeeperKind.Clock) || NPC.downedPlantBoss) && InSky(p.Center)))
            return KeeperKind.Clock;
        if (Main.hardMode && p.wet && q.Y > Main.worldSurface &&
            (DeepReef.Upwelling && DeepReef.ZoneAt(p.Center) == 1 || !DeepReef.Present ||
             Defeated(KeeperKind.Moray) || NPC.downedPlantBoss && !DeepReef.LiveSpring()))
            return KeeperKind.Moray;
        if (Fisheries.Near(q,SaltRoom,43,26) || KarstWorld.Inside(p.Center) ||
            q.Y > Main.worldSurface && !coast && (SaltRoom == default || Claimed(ChartPoint.Salt) || NPC.downedBoss2))
            return KeeperKind.Spiral;
        if (coast && (Wreck == default || Claimed(ChartPoint.Cabin) || NPC.downedBoss2)) return KeeperKind.Pincer;
        return null;
    }

    static void RecallWarden(Player player, KeeperKind which)
    {
        if (Waterway(player) != which) { Tell(player,11); return; }
        if (!Summon(which,player,player.Center+new Vector2(265*player.direction,-68))) Tell(player,1);
    }

    static bool Summon(KeeperKind kind, Player p, Vector2 near)
    {
        if (!Authority || !Live(p) || !Home || StandingGuard() || Conflict ||
            (kind >= KeeperKind.Salvager ? !Final || Commander != kind : Season != Watch.Calm)) return false;
        near.X = Math.Clamp(near.X,480,Main.maxTilesX*16-480);
        near.Y = Math.Clamp(near.Y,480,Main.maxTilesY*16-480);
        // Start in a clear pocket, never overlapping the instigator. Finite
        // samples on either side also handle a chamber excavated from behind.
        int type = SeaWarden.TypeOf(kind);
        var sample = ContentSamples.NpcsByNetId[type];
        var half = new Vector2(sample.width, sample.height)*.5f;
        Vector2 at = near;
        bool clear = false;
        for (int i = 0; i < 65; i++) {
            if (i > 0) at = p.Center + new Vector2((i%2==0 ? 1 : -1)*(115+(i%11)*19), (i%9-5)*32);
            if (WorldGen.InWorld((int)at.X/16,(int)at.Y/16,26) &&
                Vector2.DistanceSquared(at,p.Center) >= 104*104 &&
                !Collision.SolidCollision(at-half,sample.width,sample.height)) {
                clear = true; break;
            }
        }
        if (!clear) return false;
        int id = NPC.NewNPC(new EntitySource_Misc("Aftertides:Watchkeeper"), (int)at.X,(int)at.Y,
            type,0,0,0,0,0,p.whoAmI);
        if ((uint)id >= Main.maxNPCs) return false;
        var guard = Main.npc[id];
        guard.Center = at;
        if (kind >= KeeperKind.Salvager && savedLife > 0)
            guard.life = Math.Min(guard.lifeMax,savedLife);
        guard.netUpdate = true;
        if (kind < KeeperKind.Salvager) shoreRest[(int)kind] = 3600;
        if (Main.netMode == NetmodeID.Server) NetMessage.SendData(MessageID.SyncNPC,-1,-1,null,id);
        return true;
    }

    static void WakeSnail()
    {
        if (SaltRoom == default || shoreRest[1] > 0 || !Claimed(ChartPoint.Salt) || Defeated(KeeperKind.Spiral)) return;
        foreach (var p in Main.ActivePlayers) {
            if (!Live(p) || !Fisheries.Near(p.Center.ToTileCoordinates(),SaltRoom,42,25)) continue;
            Summon(KeeperKind.Spiral,p,SaltRoom.ToWorldCoordinates(10,-10));
            break;
        }
    }

    static void UpdateGuardians()
    {
        for (int i=0; i<4; ++i) if (shoreRest[i] > 0) --shoreRest[i];
        if (Season != Watch.Calm || Main.GameUpdateCount%90 != 0 || StandingGuard() || Conflict) return;
        WakeSnail();
        foreach (Player p in Main.ActivePlayers) {
            if (!Live(p)) continue;
            Point q = p.Center.ToTileCoordinates();
            if (!Defeated(KeeperKind.Pincer) && Claimed(ChartPoint.Cabin) && shoreRest[0] == 0 &&
                Fisheries.Near(q,Wreck,41,22)) {
                Summon(KeeperKind.Pincer,p,Wreck.ToWorldCoordinates(157,-16)); return;
            }
            if (!Main.hardMode) continue;
            if (Cloudbank.Visiting(p) && shoreRest[2] == 0 &&
                (!Defeated(KeeperKind.Clock) || Main.rand.NextBool(40))) {
                Summon(KeeperKind.Clock,p,p.Center+new Vector2(482,-185)); return;
            }
            if (DeepReef.Upwelling && shoreRest[3] == 0 && p.wet && DeepReef.ZoneAt(p.Center) == 1 &&
                (!Defeated(KeeperKind.Moray) || Main.rand.NextBool(32))) {
                Summon(KeeperKind.Moray,p,p.Center+new Vector2(304,60)); return;
            }
        }
    }
}
