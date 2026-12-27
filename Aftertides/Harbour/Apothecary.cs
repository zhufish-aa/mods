using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

public abstract class SeaDraught : HarbourItem
{
    public override void SetStaticDefaults() => Item.ResearchUnlockCount = 20;
    protected abstract int Effect { get; }
    protected virtual int Grade => ItemRarityID.Blue;
    public override void SetDefaults()
    {
        Stack(Grade, Item.sellPrice(silver: 6));
        Item.useStyle = ItemUseStyleID.DrinkLiquid;
        Item.useAnimation = Item.useTime = 17;
        Item.useTurn = true;
        Item.UseSound = SoundID.Item3;
        Item.consumable = true;
        Item.buffType = Effect;
        Item.buffTime = 8 * 3600;
    }

    protected Recipe Brew<T>(int herb) where T : ModItem => CreateRecipe(3)
        .AddIngredient(ItemID.BottledWater, 3).AddIngredient<T>().AddIngredient(herb).AddTile(TileID.Bottles);
}

public sealed class ReturnDraught : SeaDraught
{
    protected override int Effect => BuffType<WiderTide>();
    public override void AddRecipes()
    {
        Brew<SaltBlindfish>(ItemID.Daybloom).AddIngredient<BrineShell>(2).Register();
        Brew<HangingDew>(ItemID.Daybloom).AddIngredient<BrineShell>().Register();
    }
}
public sealed class EchoDraught : SeaDraught
{
    protected override int Effect => BuffType<FirstRefrain>();
    public override void AddRecipes() => Brew<TideCockle>(ItemID.Deathweed).AddIngredient<BrineShell>().Register();
}
public sealed class TailwindDraught : SeaDraught
{
    protected override int Effect => BuffType<FollowingWind>();
    public override void AddRecipes() => Brew<CloudCarp>(ItemID.Blinkroot).AddIngredient<CloudDown>(2).Register();
}
public sealed class GillDraught : SeaDraught
{
    protected override int Effect => BuffType<StillLung>();
    public override void AddRecipes() => Brew<GillEel>(ItemID.Waterleaf).AddIngredient<BrineShell>().Register();
}
public sealed class TowerDraught : SeaDraught
{
    protected override int Grade => ItemRarityID.Lime;
    protected override int Effect => BuffType<TowerShelter>();
    public override void AddRecipes() => Brew<UpwellingCoral>(ItemID.Moonglow).AddIngredient<GhostTimber>(2)
        .AddCondition(Condition.DownedPlantera).Register();
}
public sealed class LanternDraught : SeaDraught
{
    protected override int Grade => ItemRarityID.Cyan;
    protected override int Effect => BuffType<Lamplight>();
    public override void AddRecipes()
    {
        // Either voyage can supply it. A player never has to leave the mainland to find the last fish.
        Brew<MirrorKoi>(ItemID.Moonglow).AddIngredient<WindowGlass>().AddCondition(Condition.DownedMoonLord).Register();
        Brew<StarTang>(ItemID.Moonglow).AddIngredient<WindowGlass>().AddCondition(Condition.DownedMoonLord).Register();
    }
}

public abstract class HarbourBoon : ModBuff
{
    protected abstract string Icon { get; }
    public override string Texture => "Aftertides/Assets/Harbour/" + Icon;
    public override void SetStaticDefaults() => Main.buffNoTimeDisplay[Type] = false;
}
public sealed class WiderTide : HarbourBoon { protected override string Icon => nameof(ReturnDraught); }
public sealed class FirstRefrain : HarbourBoon { protected override string Icon => nameof(EchoDraught); }
public sealed class FollowingWind : HarbourBoon { protected override string Icon => nameof(TailwindDraught); }
public sealed class StillLung : HarbourBoon
{
    protected override string Icon => nameof(GillDraught);
    public override void Update(Player player, ref int buffIndex)
    {
        player.gills = true;
        player.GetModPlayer<HarbourPlayer>().Diver = true;
    }
}
public sealed class TowerShelter : HarbourBoon { protected override string Icon => nameof(TowerDraught); }
public sealed class ShelterBurst : HarbourBoon
{
    protected override string Icon => nameof(ShelterBurst);
    public override void Update(Player player, ref int buffIndex)
    {
        player.statDefense += 16;
        player.moveSpeed += .32f;
    }
}
public sealed class Lamplight : HarbourBoon { protected override string Icon => nameof(LanternDraught); }
public sealed class TuningFork : HarbourBoon { protected override string Icon => nameof(TuningFork); }
public sealed class ClearSong : HarbourBoon { protected override string Icon => nameof(ClearSong); }

public sealed partial class HarbourPlayer
{
    internal bool Tackle, Diver, Pack;
    public override void ResetEffects() => HasJelly = Tackle = Diver = Pack = false;

    internal static float Reach(Player player) => 64f * (1f + (player.HasBuff<WiderTide>() ? .25f : 0f) +
        (player.HasBuff<TuningFork>() ? .20f : 0f));

    public override void OnHurt(Player.HurtInfo info)
    {
        if (info.Damage > 0 && Player.HasBuff<TowerShelter>() && Player.whoAmI == Main.myPlayer)
            Player.AddBuff(BuffType<ShelterBurst>(), 4 * 60);
    }

    // Once per listener and NPC, not once per projectile in a volley. An
    // uninterrupted combo doesn't turn a fast minion into a permanent +15%.
    public override void ModifyHitNPC(NPC target, ref NPC.HitModifiers modifiers)
    {
        if (!Player.HasBuff<FirstRefrain>() || target.friendly || target.dontTakeDamage) return;
        NPC owner = target.realLife >= 0 && target.realLife < Main.maxNPCs ? Main.npc[target.realLife] : target;
        if (owner.GetGlobalNPC<RefrainHistory>().Opening(Player.whoAmI, Main.GameUpdateCount))
            modifiers.FinalDamage *= 1.15f;
    }

    public override void PostUpdateEquips()
    {
        Buoyancy();
        if (Diver) {
            Player.nightVision = true;
            Player.accFlipper = true;
            Player.ignoreWater = true;
        }
        if (Player.HasBuff<FollowingWind>()) Player.wingTimeMax = (int)MathF.Round(Player.wingTimeMax * 1.2f);
        if (Pack) {
            Player.findTreasure = true;
            Player.pickSpeed -= .08f;
        }
    }

    public override void PostUpdateRunSpeeds()
    {
        if (Player.mount.Active) return;
        float k = Diver && Player.wet && !Player.lavaWet && !Player.honeyWet ? 1.40f :
            Player.velocity.Y != 0 && !Player.wet && Player.HasBuff<FollowingWind>() ? 1.20f : 1;
        Player.maxRunSpeed *= k;
        Player.accRunSpeed *= k;
        Player.runAcceleration *= k;
    }
}

public sealed class RefrainHistory : GlobalNPC
{
    public override bool InstancePerEntity => true;
    System.Collections.Generic.Dictionary<int, ulong> times;
    public override void SetDefaults(NPC npc) => times = null;
    internal bool Opening(int index, ulong time)
    {
        times ??= new();
        bool opening = !times.TryGetValue(index, out ulong last) || time - last >= 150;
        times[index] = time;
        return opening;
    }
}

// This pass never changes the actual selected side or tile drops. Distinct
// warm and mint insets stay legible even if both veins occupy the same cell.
public sealed partial class HarbourWorld : ModSystem
{
    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu || Main.mapFullscreen || Main.myPlayer >= Main.maxPlayers) return;
        var p = Main.LocalPlayer;
        if (!p.active || p.dead) return;
        bool vision = Othersea.Active && p.HasBuff<Lamplight>();
        if (!vision && !DrawLocalWeather(p)) return;
        var b = Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, Main.Transform);
        if (vision) TreasureSight(b, p);
        else Weather(b, p);
        b.End();
    }

    static void TreasureSight(SpriteBatch b, Player player)
    {
        int x = (int)player.Center.X / 16, y = (int)player.Center.Y / 16;
        float pulse = .8f + .2f * MathF.Sin((float)Main.GlobalTimeWrappedHourly * 4);
        Vector2 cam = Main.screenPosition;
        var pixel = Terraria.GameContent.TextureAssets.MagicPixel.Value;
        Color gold = new(255, 216, 96);
        void Mark(Vector2 at, Color colour, int radius)
        {
            if (Vector2.DistanceSquared(at, player.Center) > 880 * 880) return;
            int i = (int)(at.X - cam.X), j = (int)(at.Y - cam.Y);
            b.Draw(pixel, new Rectangle(i - radius, j - 1, 2 * radius, 2), colour * pulse);
            b.Draw(pixel, new Rectangle(i - 1, j - radius, 2, 2 * radius), colour * pulse);
            b.Draw(pixel, new Rectangle(i - 2, j - 2, 4, 4), Color.White);
        }

        if (Reflection.Here) {
            int stone = TileType<MirrorStone>();
            for (int i = Math.Max(10, x - 48); i <= Math.Min(Main.maxTilesX - 11, x + 48); ++i)
            for (int j = Math.Max(10, y - 32); j <= Math.Min(Main.maxTilesY - 11, y + 32); ++j) {
                var t = Main.tile[i,j];
                if (!t.HasUnactuatedTile || t.TileType != stone) continue;
                int left = (int)(16 * i - cam.X), top = (int)(16 * j - cam.Y);
                if (Strata.IsOre(t, false))
                    b.Draw(pixel, new Rectangle(left + 2, top + 9, 10, 4), new Color(255, 142, 64) * pulse);
                if (Strata.IsOre(t, true))
                    b.Draw(pixel, new Rectangle(left + 4, top + 3, 10, 4), new Color(92, 255, 201) * pulse);
            }
            for (int k = 1; k <= Reflection.Bands; k++)
                if (!Reflection.Lit(k) && Reflection.Sites[k] != default) Mark(Reflection.Centre(k), gold, 8);
        } else {
            for (int i = 0; i < Othersea.Ports.Length; ++i)
                if (!Othersea.Claimed(i)) Mark(Othersea.Vault(i), gold, 9);
        }
        foreach (var npc in Main.ActiveNPCs)
            if (npc.ModNPC is Forager or DuskRay) Mark(npc.Top - new Vector2(0, 10), new Color(255, 169, 233), 5);
        MarkCoffers(Mark, gold);
    }
}
