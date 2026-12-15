using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

// This is a coat detail, not a wing/back accessory. It follows the *displayed*
// chest slot, including vanity, and uses its dye and world lighting. Each pose
// has eight unique, hand-rigged drawings at the same 2:1 scale as the armor.
public sealed class PennantLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.BackAcc);

    static int Pattern(int slot)
    {
        if (slot < ArmorIDs.Body.Count) return -1;
        if (slot == ModContent.GetInstance<ShorebellCoat>().Item.bodySlot) return 0;
        if (slot == ModContent.GetInstance<RimepostJacket>().Item.bodySlot) return 1;
        if (slot == ModContent.GetInstance<GlasshourHabit>().Item.bodySlot) return 2;
        if (slot == ModContent.GetInstance<LastLetterMantle>().Item.bodySlot) return 3;
        return -1;
    }

    public override bool GetDefaultVisibility(PlayerDrawSet d) =>
        !d.headOnlyRender && !d.drawPlayer.dead && !d.drawPlayer.invis && Pattern(d.drawPlayer.body) >= 0;

    protected override void Draw(ref PlayerDrawSet d)
    {
        var p = d.drawPlayer;
        int pattern = Pattern(p.body);
        if (pattern < 0) return;
        int pose = Math.Abs(p.velocity.Y) > .35f ? 2 : Math.Abs(p.velocity.X) > 1f ? 1 : 0;
        int frame = (int)((Main.GameUpdateCount / (pose == 0 ? 9u : 5u) + (uint)p.whoAmI) % 8u);
        int index = p.bodyFrame.Y / 56;
        float bob = (index is 7 or 8 or 9 or 14 or 15 or 16) ? -2f * p.gravDir : 0f;
        var at = d.Position - Main.screenPosition + p.bodyPosition + new Vector2(p.width * .5f, p.height - 24 + bob);
        var draw = new DrawData(Ink.Art("Outfits/Pennants"),
            new Vector2(MathF.Floor(at.X), MathF.Floor(at.Y)),
            new Rectangle(frame * 64, (pattern * 3 + pose) * 56, 64, 56),
            d.colorArmorBody, p.bodyRotation, new Vector2(32, 28), 1f, d.playerEffect, 0);
        draw.shader = d.cBody;
        d.DrawDataCache.Add(draw);
    }
}

// Functional armor feedback belongs only to the wearer. These are small,
// readable world-space glyphs, not world objects or permanent HUD elements.
public sealed class SeamMarkLayer : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.Head);

    public override bool GetDefaultVisibility(PlayerDrawSet d)
    {
        var p = d.drawPlayer;
        // A head-only map portrait traverses the Head parent as well.
        return !d.headOnlyRender && !Main.gameMenu && !Main.dedServ && d.shadow == 0 && p.whoAmI == Main.myPlayer
            && !p.dead && !p.invis && !p.ghost && p.active && Math.Abs(p.fullRotation) < .01f
            && p.GetModPlayer<PassageTailor>().Worn != Needlework.None;
    }

    static void Stamp(ref PlayerDrawSet d, int row, Vector2 pos, float alpha, float rot = 0,
        SpriteEffects flip = SpriteEffects.None)
    {
        if (pos.X < -24 || pos.Y < -24 || pos.X > Main.screenWidth + 24 || pos.Y > Main.screenHeight + 24) return;
        int frame = (int)(Main.GameUpdateCount / 6u % 8u);
        d.DrawDataCache.Add(new DrawData(Ink.Art("Outfits/Waymarks"),
            new Vector2(MathF.Round(pos.X), MathF.Round(pos.Y)), new Rectangle(frame * 24, row * 24, 24, 24),
            Color.White * MathHelper.Clamp(alpha, 0f, 1f), rot, new Vector2(12), 1f, flip, 0));
    }

    protected override void Draw(ref PlayerDrawSet d)
    {
        var p = d.drawPlayer;
        var seam = p.GetModPlayer<PassageTailor>();
        var center = d.Position + p.Size * .5f - Main.screenPosition;
        float sway = 2f * MathF.Sin(Main.GlobalTimeWrappedHourly * 4f);
        // The postbird occupies the back shoulder. Let it keep its perch:
        // move personal cues forward and arc the paper compass around it.
        bool courier = p.ownedProjectileCounts[ModContent.ProjectileType<CourierSwallow>()] > 0;
        var pin = center + new Vector2((courier ? 28 : -27) * p.direction, (sway - 7f) * p.gravDir);
        var sole = center + new Vector2(-20 * p.direction, (15 + sway) * p.gravDir);
        switch (seam.Worn) {
            case Needlework.Shorebell:
                if (seam.Pearl > 0)
                    Stamp(ref d, 0, pin, .89f * Math.Min(1f, seam.Pearl / 90f));
                break;
            case Needlework.Rimepost:
                if (seam.Wind > 0)
                    Stamp(ref d, 1, sole, Math.Min(1f, seam.Wind / 18f), 0, d.playerEffect);
                else if (seam.Lift > 0)
                    Stamp(ref d, 1, sole + new Vector2(0, (24 - seam.Lift) * p.gravDir), seam.Lift / 24f, 0, d.playerEffect);
                break;
            case Needlework.Glasshour:
                if (seam.Deadline > 0) {
                    float opacity = Math.Min(1f, seam.Deadline / 60f);
                    // Keep the bob off the exact center of a stationary player.
                    var at = center + (seam.Mark - p.Center) + new Vector2(0, (sway + 23f) * p.gravDir);
                    Stamp(ref d, seam.Away ? 3 : 2, at, opacity * (seam.Away ? .98f : .74f));
                }
                else if (seam.Stitched > 0)
                    Stamp(ref d, 4, pin, Math.Min(1f, seam.Stitched / 45f));
                break;
            case Needlework.LastLetter:
                if (seam.Pinned) {
                    Vector2 delta = seam.Mark - p.Center;
                    if (delta.LengthSquared() > 72f * 72f) {
                        // A compass, not a homing projectile. Leftward flight
                        // flips its belly toward the ground, not its head.
                        var axis = delta.SafeNormalize(Vector2.UnitX);
                        float room = courier ? 24f * MathHelper.Clamp(-axis.X * p.direction * 2f, 0f, 1f) : 0f;
                        var at = center + axis * (43 + room + sway);
                        Stamp(ref d, 6, at, .93f, delta.ToRotation(),
                            delta.X < 0 ? SpriteEffects.FlipVertically : SpriteEffects.None);
                    }
                    else Stamp(ref d, 5, center + delta + new Vector2(0, (sway - 39f) * p.gravDir), .88f);
                }
                if (seam.Postage is > 0 and < 45)
                    Stamp(ref d, 5, pin, .25f + seam.Postage / 60f);
                if (seam.Fold > 0)
                    Stamp(ref d, 7, sole, Math.Min(1f, seam.Fold / 20f));
                break;
        }
    }
}
