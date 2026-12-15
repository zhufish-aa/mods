using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace Aftertides;

// Four personal skills. No additional packets, tile changes, borrowed cooldowns,
// extra invincibility frames, damage projectiles or permanent character data.
public sealed class PassageTailor : ModPlayer
{
    internal Needlework Worn { get; set; }
    Needlework last;
    int dip, still, previousLeader = -1;
    bool signed, readied;
    float run;
    int direction;
    internal int Pearl { get; private set; }
    internal int Wind { get; private set; }
    internal int Lift { get; private set; }
    internal int Deadline { get; private set; }
    internal int Stitched { get; private set; }
    internal int Postage { get; private set; }
    internal int Fold { get; private set; }
    internal bool Away { get; private set; }
    internal Vector2 Mark { get; private set; }
    internal bool Pinned { get; private set; }

    public override void ResetEffects() => Worn = Needlework.None;
    public override void UpdateDead() => Clear();
    public override void OnEnterWorld() => Clear();

    void Clear()
    {
        last = Needlework.None;
        dip = still = direction = 0;
        Pearl = Wind = Lift = Deadline = Stitched = Postage = Fold = 0;
        signed = readied = Away = Pinned = false;
        previousLeader = -1;
        Mark = Vector2.Zero;
        run = 0;
    }

    public override void PostUpdateEquips()
    {
        if (last != Worn) {
            Clear();
            last = Worn;
        }
        if (Player.dead || Player.ghost || !Player.active) {
            Clear();
            return;
        }
        switch (Worn) {
            case Needlework.Shorebell: Beachcomb(); break;
            case Needlework.Rimepost: WindSpool(); break;
            case Needlework.Glasshour: Backstitch(); break;
            case Needlework.LastLetter: Bearing(); break;
        }
    }

    // Water alone charges the shell. Short splashes don't repeatedly trigger its
    // animation; once full it keeps the view for twelve seconds beyond the shore.
    void Beachcomb()
    {
        Player.accFlipper = true;
        if (Pearl > 0) --Pearl;
        if (Player.wet && !Player.lavaWet && !Player.honeyWet && !Player.shimmerWet) {
            if (dip < 30) ++dip;
            if (dip >= 30) Pearl = 720;
        }
        else dip = 0;
        if (Pearl == 0) return;
        Player.findTreasure = true;
        if (!Main.dedServ && Player.whoAmI == Main.myPlayer)
            Lighting.AddLight(Player.Center, .11f, .33f, .28f);
    }

    // Travel a continuous stretch of dry land. Stored energy survives takeoff
    // but doesn't top up in midair, even if wings or a mount are available.
    void WindSpool()
    {
        if (Wind > 0) --Wind;
        if (Lift > 0) --Lift;
        float speed = Player.velocity.X;
        if (Player.mount.Active || Player.pulley || Player.wet || Player.grapCount != 0 ||
            Math.Abs(Player.velocity.Y) > .01f || Math.Abs(speed) < .5f ||
            !(speed < 0 ? Player.controlLeft : Player.controlRight)) {
            run = 0;
            return;
        }
        if (direction != Math.Sign(speed)) {
            direction = Math.Sign(speed);
            run = 0;
        }
        run = Math.Min(128f, run + Math.Min(Math.Abs(speed), 16f));
        if (run >= 128f) Wind = 120;
    }

    internal bool HasWind => Wind > 0;
    internal bool SpendWind()
    {
        if (Wind <= 0) { Lift = 0; return false; }
        Wind = 0;
        run = 0;
        Lift = 24;
        return true;
    }

    // Anchor at rest, cross the outer ring, then physically revisit the needle.
    // No teleport, bypassing a wall, or free re-trigger while standing on it.
    void Backstitch()
    {
        if (Stitched > 0) --Stitched;
        if (Deadline > 0) {
            --Deadline;
            float d = Vector2.DistanceSquared(Player.Center, Mark);
            if (d >= 144 * 144) Away = true;
            if (Away && d <= 40 * 40) {
                Stitched = 360;
                Deadline = 0;
                Away = false;
            }
        }
        else if (Stitched == 0 && Player.velocity.LengthSquared() < .015f && !Player.mount.Active) {
            if (++still >= 30) {
                still = 0;
                Away = false;
                Mark = Player.Center;
                Deadline = 480;
            }
        }
        else still = 0;
        if (Stitched <= 0) return;
        Player.GetArmorPenetration(DamageClass.Generic) += 18f;
        Player.dangerSense = true;
        Player.detectCreature = true;
    }

    // The atlas is a physical pen. Holding it in the inventory is not enough.
    // A sustained press sets one new mark, never a trail of accidental ones.
    void Bearing()
    {
        if (Main.dedServ || Player.whoAmI != Main.myPlayer) return;
        if (Fold > 0) --Fold;
        if (Player.controlDown && Player.HeldItem.ModItem is TideAtlas &&
            Player.velocity.LengthSquared() < .015f && !Player.mount.Active) {
            if (!signed && ++Postage >= 45) {
                signed = true;
                Mark = Player.Center;
                Pinned = true;
                Fold = 36;
            }
        }
        else {
            signed = false;
            Postage = 0;
        }

        // Only observe the existing, authoritative reply. A lost fight or meter
        // reset never gives flight, and equipping during the cooldown doesn't pay.
        var meter = Player.GetModPlayer<Navigator>();
        if (meter.Solo != previousLeader) {
            previousLeader = meter.Solo;
            readied = false;
        }
        if (meter.Solo < 0) return;
        // Rest only rises from zero when the reply is accepted. Observing
        // this edge also handles a V press on the very first possible frame:
        // ProcessTriggers can consume the fifth note before the equipment pass.
        if (meter.Rest == 0) {
            readied = true;
            return;
        }
        if (!readied || meter.Charge != 0) return;
        readied = false;
        if (Player.mount.Active || Player.wingTimeMax <= 0) return;
        float room = Math.Max(0f, Player.wingTimeMax - Player.wingTime);
        if (room <= 0f) return;
        Player.wingTime += Math.Min(60f, room);
        Fold = 30;
    }
}

// This is a real bottle-class extra jump. tML owns release, refresh, gravity,
// disabling on mounts and the interaction order with jumps from other mods.
public sealed class PostwindJump : ExtraJump
{
    public override Position GetDefaultPosition() => new After(CloudInABottle);
    public override float GetDurationMultiplier(Player player) =>
        player.GetModPlayer<PassageTailor>().HasWind ? 1.25f : .6f;
    public override bool CanStart(Player player) => !player.mount.Active;
    public override void OnStarted(Player player, ref bool playSound)
    {
        if (!player.GetModPlayer<PassageTailor>().SpendWind()) return;
        if (!Main.dedServ && player.whoAmI == Main.myPlayer)
            Ink.Burst(player.Center + new Vector2(0, 17 * player.gravDir), new Color(141, 234, 255), 6, 1.6f);
    }
    public override void UpdateHorizontalSpeeds(Player player)
    {
        if (player.GetModPlayer<PassageTailor>().Lift <= 0) return;
        player.runAcceleration *= 1.65f;
        player.maxRunSpeed *= 1.25f;
    }
}
