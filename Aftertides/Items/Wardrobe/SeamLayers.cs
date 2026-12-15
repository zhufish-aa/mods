using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;

namespace Aftertides;

// Each coat owns a rear accessory: armor plates, a signal pennon, a floating
// orbit, or a sling for a young guardian. This is vanity art, not a granted buff.
// Follow the displayed body (including a vanity replacement) and its dye.
public sealed class AtelierBack : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.BackAcc);
    public override bool GetDefaultVisibility(PlayerDrawSet d) =>
        !d.headOnlyRender && !d.drawPlayer.dead && !d.drawPlayer.invis &&
        Wardrobe.CoatSlots.ContainsKey(d.drawPlayer.body);

    protected override void Draw(ref PlayerDrawSet d)
    {
        var p = d.drawPlayer;
        if (!Wardrobe.CoatSlots.TryGetValue(p.body, out int set)) return;
        int pose = Math.Abs(p.velocity.Y) > .35f ? 2 : Math.Abs(p.velocity.X) > 1f ? 1 : 0;
        int f = (int)((Main.GameUpdateCount / (pose == 0 ? 9u : 5u) + (uint)p.whoAmI) % 8u);
        int k = p.bodyFrame.Y / 56;
        float bob = k is 7 or 8 or 9 or 14 or 15 or 16 ? -2f * p.gravDir : 0;
        var pos = d.Position - Main.screenPosition + p.bodyPosition +
            new Vector2(p.width * .5f - 14 * p.direction, p.height - 20 + bob + 2 * p.gravDir);
        // Pivot is centered in this 40x36 cell, including a left-facing player.
        var dd = new DrawData(Ink.Art((set / 20) switch {
                0 => "Wardrobe/Linings0", 1 => "Wardrobe/Linings1",
                2 => "Wardrobe/Linings2", _ => "Wardrobe/Linings3" }),
            new Vector2(MathF.Floor(pos.X), MathF.Floor(pos.Y)),
            new Rectangle((f + ((set % 20) / 10) * 8) * 40, ((set % 10) * 3 + pose) * 36, 40, 36),
            d.colorArmorBody, p.bodyRotation, new Vector2(20, 18), 1f, d.playerEffect, 0);
        dd.shader = d.cBody;
        d.DrawDataCache.Add(dd);
    }
}

// Small local feedback only. Never identifies another player, paints over a
// minimap portrait, leaves a marker on the terrain, or requests a server texture.
public sealed class AtelierSign : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.Head);
    public override bool GetDefaultVisibility(PlayerDrawSet d)
    {
        var p = d.drawPlayer;
        return !d.headOnlyRender && !Main.gameMenu && !Main.dedServ && d.shadow == 0 &&
            p.active && p.whoAmI == Main.myPlayer && !p.dead && !p.ghost && !p.invis &&
            Math.Abs(p.fullRotation) < .01f && p.GetModPlayer<UndertideStitch>().Worn >= 0;
    }

    static void Stamp(ref PlayerDrawSet d, int row, int frame, Vector2 pos, float alpha, float scale, SpriteEffects flip = SpriteEffects.None)
    {
        if (pos.X < -24 || pos.Y < -24 || pos.X > Main.screenWidth + 24 || pos.Y > Main.screenHeight + 24) return;
        d.DrawDataCache.Add(new DrawData(Ink.Art("Wardrobe/Signals"),
            new Vector2(MathF.Round(pos.X), MathF.Round(pos.Y)),
            new Rectangle(frame * 24, row * 24, 24, 24),
            Color.White * alpha, 0f, new Vector2(12), scale, flip, 0));
    }

    protected override void Draw(ref PlayerDrawSet d)
    {
        var p = d.drawPlayer;
        var wearer = p.GetModPlayer<UndertideStitch>();
        var m = wearer.Motion;
        if (m == null || m.Set < 0 || m.Rest > 0 || (m.Pips == 0 && m.Active == 0)) return;
        var centre = d.Position + p.Size * .5f - Main.screenPosition;
        int b = m.Set / 4;
        int f = (int)(Main.GameUpdateCount / 6u % 8u);
        bool courier = p.ownedProjectileCounts[ModContent.ProjectileType<CourierSwallow>()] > 0;
        var badge = centre + new Vector2((courier ? 28f : -29f) * p.direction, -19 * p.gravDir);
        if (m.Active > 0) {
            Stamp(ref d, b, f, badge, Math.Min(1f, m.Active / 24f), 1f);
            int ticks = Wardrobe.Timing[b].span;
            int lit = (m.Active * 3 + ticks - 1) / ticks;
            for (int j = 0; j < lit; j++)
                Stamp(ref d, 20, wearer.Glint > 0 ? 0 : 2, badge + new Vector2(6*j - 6, 14*p.gravDir), .95f, 1f);
            return;
        }
        // A quarter-note appears before the beat, then goes gold in the
        // acceptance window. Other incomplete gestures use the same notation.
        int tone = b == 13 && m.Age >= 45 || b == 8 && m.Pips == 2 ? 2 : 1;
        // Show the missing action, not the one the player has already done.
        int instruction = b switch {
            7 => 3,                    // clear the root to either side
            9 when m.Pips == 2 => 5,   // ascend after the dive
            11 => m.SideMask == 1 ? 7 : -7,
            15 => 5,
            16 when m.Pips == 2 => m.Bearing == 1 ? 4 : 3,
            18 => m.SideMask == 1 ? 6 : 5,
            _ => 0
        };
        if (instruction != 0) {
            var flip = instruction < 0 ? SpriteEffects.FlipHorizontally :
                (b == 9 || b == 15) && p.gravDir < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None;
            Stamp(ref d, 20, Math.Abs(instruction), badge + new Vector2(0, 4*p.gravDir), .93f, 1f, flip);
        }
        else if (b != 9 && b != 16 || m.Pips > 1)
            for (int j = 0; j < Math.Min(3, m.Pips); j++)
                Stamp(ref d, 20, tone, badge + new Vector2(6*j - 3, 7*p.gravDir), .88f, 1f);
        if (!m.HavePin || ((b == 9 || b == 16) && m.Pips < 2)) return;
        var first = centre + (m.Pin - p.Center);
        if (Vector2.DistanceSquared(first, centre) > 32*32) Stamp(ref d, b, f, first, .63f, .75f);
        if (b == 19 && m.Pips > 1) {
            var fork = centre + (m.Fork - p.Center);
            if (Vector2.DistanceSquared(fork, centre) > 32*32) Stamp(ref d, b, f, fork, .63f, .75f);
        }
    }
}
