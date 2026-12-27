using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public sealed partial class WakeTrace
{
    // Tip radii sampled at the leading edge of Flux/Model/CopperPlane.
    // Leave the combat sweep and its timing in WakeFlux unchanged.
    static readonly float[] copperRadii = { 337, 337, 328, 314, 303, 301, 302 };

    // Publish a pose from the attack that actually ran this tick. No cursor
    // reads, no hitbox changes and no second animation clock in the renderer.
    void PoseWeapon(Player owner)
    {
        if (owner.HeldItem.ModItem is not WakeArt item || item.Slot != Slot ||
            owner.itemAnimation <= 0 || !Projectile.active) return;

        Vector2 axis = D;
        float length = 0;
        // Apply recoil only after each shot leaves the muzzle. The second
        // shot resets the pose before its release, even while auto-firing.
        if (IsRush(Slot)) {
            RushPose(Frame - 1, out axis, out float radius);
            length = radius - 14;
        } else if (IsImpact(Slot)) {
            ImpactPose(Frame - 1, out axis, out float radius);
            length = radius - 14;
        } else if (IsJet(Slot)) {
            JetPose(Frame - 1, out axis, out float tip);
            length = tip - 14;
        } else if (IsSurge(Slot)) {
            SurgePose(Frame - 1, out axis, out float radius);
            length = radius - 14;
        } else if (Recast(Slot)) {
            int tick = Frame - 1;
            if (Slot is 49 or 74 && tick >= Spec.Repeat) tick -= Spec.Repeat;
            float kick = Slot == 49 ? .19f : Slot == 34 && reprise ? 0 : .093f;
            float recoil = Sin(PI * Sat(tick / 8f)) * kick;
            axis = Ray(angle - (D.X < 0 ? -1 : 1) * recoil);
            length = Muzzle(Slot) - 14;
        }
        switch (Slot) {
            case 8: {
                bool reverse = beat == 2 && Frame >= 5;
                int index = Math.Min(copperTips.Length - 1, Frame - (reverse ? 5 : 1));
                float settle = Ease((Frame - (reverse ? 11 : 7)) / 7f);
                float innerEdge = .967f * copperTips[index] + .042f;
                axis = Ray(angle + (innerEdge + .71f * settle) * (reverse ? -turn : turn));
                float scale = reverse ? .47f : beat == 2 ? .52f : .45f;
                length = copperRadii[index] * scale - 37 * settle;
                break;
            }
            case 12: {
                float side = D.X < 0 ? -1 : 1;
                axis = Ray(angle - side * (1.54f * (1 - Ease((Frame - 1) / 4.2f)) +
                    .46f * Ease((Frame - 8) / 10f)));
                float hit = reprise ? Math.Clamp(reach + 64, 176, 265) : Math.Clamp(reach + 36, 136, 205);
                length = Math.Min(143, hit - 16);
                break;
            }
            case 14: case 30: {
                // Aim into the first bend, easing back once the orb is clear.
                float bend = Slot == 14 ? 50 : reprise ? 0 : Min(76, reach * .21f);
                float rise = Atan2(PI * bend, reach) * turn;
                axis = Ray(angle + rise * (1 - Ease((Frame - 4) / 10f)));
                break;
            }
            case 20:
                axis = Ray(angle - turn * .47f * Cos(U * PI));
                break;
            case 36:
                Vector2 edge = PorticoBlade[Math.Min(Frame - 1, PorticoBlade.Length - 1)];
                axis = edge.SafeNormalize(Vector2.UnitX).RotatedBy(angle);
                length = Math.Min(99, edge.Length() - 13);
                break;
            case 52:
                axis = Ray(angle + turn * (-1.25f + 2.5f * Ease(U) + (beat == 2 ? .94f : 0)));
                length = 83;
                break;
            case 72:
                if (reprise) axis = (FirstTip - Origin).SafeNormalize(D);
                break;
        }
        owner.GetModPlayer<WakeGrip>().Sample(Slot, Frame, axis, length, Slot == 40 ? CutBody(Frame - 1) : default);
    }
}

// The projectile can outlive a cast and overlap a new one (e.g. the map).
// Always use the youngest active attack, even if the engine recycles a lower ID.
public sealed partial class WakeGrip : ModPlayer
{
    int slot = -1, age, animation;
    ulong sampled;
    Vector2 direction;
    Vector3 cut;
    float length;
    const Player.CompositeArmStretchAmount Full = Player.CompositeArmStretchAmount.Full;

    internal static bool Reforged(int slot) => Crest.Has(slot) || SwellSlots.Has(slot) || ShoalSlots.Has(slot) || BreakwaterSlots.Has(slot) || FlareSlots.Has(slot) || TempestSlots.Has(slot) || slot == 67 || WakeTrace.IsBreaker(slot) || WakeTrace.IsRush(slot) || WakeTrace.IsImpact(slot) || WakeTrace.IsJet(slot) || WakeTrace.IsSurge(slot) || WakeTrace.Recast(slot) || slot is 5 or 8 or 12 or 14 or 21 or 30 or 33 or 36 or 52;
    internal static string Art(int slot) => "Armory/" + (Reforged(slot) ? "Weapons/" : "") + (slot==81?"WhalebinderBow":slot==83?"WhalebinderHarp":slot==80?BreakwaterSlots.Blade.Key:slot==82?BreakwaterSlots.Staff.Key:SwellSlots.Gift(slot) || ShoalSlots.Has(slot) || BreakwaterSlots.Gift(slot) || FlareSlots.Gift(slot) || TempestSlots.Has(slot) ? Atlas.Rewards[slot/4].Key : slot == 54 ? "Organ" : slot == 64 ? "NorthStar" : WakeBook.Arts[slot].Key);
    internal static bool Matches(Item item, int key) => item.ModItem switch {
        WakeArt a => a.Slot == key, WhalebinderBlade => key==80, WhalebinderBook => key==82,
        WhalebinderBow => key==81, WhalebinderHarp => key==83,
        Gift g when SwellSlots.Gift(key) || ShoalSlots.Has(key) || BreakwaterSlots.Gift(key) || FlareSlots.Gift(key) || TempestSlots.Has(key) => g.Index == key/4, Organ => key == 54, NorthStar => key == 64, _ => false
    };
    bool thrown;
    bool Performing => Crest.Has(slot) || SwellSlots.Has(slot) || ShoalSlots.Has(slot) || BreakwaterSlots.Has(slot) || FlareSlots.Has(slot) || TempestSlots.Has(slot) || slot is 40 or 67 || WakeTrace.IsBreaker(slot);

    internal void Sample(int key, int frame, Vector2 axis, float size, Vector3 posture, bool airborne = false)
    {
        if (sampled == Main.GameUpdateCount && slot == key && frame > age) return;
        sampled = Main.GameUpdateCount;
        slot = key;
        age = frame;
        direction = axis;
        cut = posture;
        thrown = airborne;
        length = size;
        animation = Player.itemAnimation;
        if (!Main.dedServ && Active()) SetArm();
    }

    bool Active() => Matches(Player.HeldItem,slot) &&
        !Player.HeldItem.noUseGraphic && !Player.dead && !Player.ghost && !Player.frozen &&
        !Player.stoned && !Player.noItems && Player.itemAnimation > 0 && Player.itemAnimation <= animation &&
        unchecked(Main.GameUpdateCount - sampled) <= (ulong)(animation - Player.itemAnimation + 1);

    // Grounded feet, moving torso. The blade direction and wrist travel
    // separately. The support hand follows the butt of the hilt.
    bool Leaning => Performing && !Player.mount.Active && Player.fullRotation == 0;
    internal Vector3 Stance => Leaning && Active()
        ? new Vector3(cut.Y * 10, cut.Z * Player.gravDir, cut.Y * .71f * Player.gravDir)
        : Vector3.Zero;
    float Elbow => (Performing ? cut.X * Player.gravDir : Atan2(direction.Y * Player.gravDir, direction.X))
                    - MathHelper.PiOver2;
    void SetArm()
    {
        Player.SetCompositeArmFront(true, Full, Elbow);
        if (slot is 17 or 81 or 83 or 48 or 73 or 9 or 57 or 29 or 41 or 80 or 25 or 32 or 40 or 56 or 64 or 72)
            Player.SetCompositeArmBack(true, Player.CompositeArmStretchAmount.ThreeQuarters,
                Elbow + .24f * Player.direction * Player.gravDir);
    }

    Vector2 savedHead, savedBody, wrist;
    float savedPitch, savedTilt;
    bool bent;
    public override void ModifyDrawInfo(ref PlayerDrawSet drawInfo)
    {
        if (drawInfo.headOnlyRender || !Leaning || !Active()) return;
        // Keep this adjustment local to one rendering pass. The renderer can
        // draw the same character again for shadows or afterimages.
        var p = Player;
        wrist = Hand(drawInfo.usesCompositeTorso);
        savedBody = p.bodyPosition;
        savedHead = p.headPosition;
        savedPitch = p.bodyRotation;
        savedTilt = p.headRotation;
        bent = true;
        Vector3 s = Stance;
        var shift = new Vector2(s.X,s.Y);
        p.bodyPosition += shift;
        p.headPosition += shift + new Vector2(s.Z * 6 * p.gravDir, 0);
        p.bodyRotation += s.Z;
        p.headRotation += s.Z * .38f;
    }

    public override void TransformDrawData(ref PlayerDrawSet drawInfo)
    {
        if (!bent) return;
        Player.bodyPosition = savedBody;
        Player.headPosition = savedHead;
        Player.bodyRotation = savedPitch;
        Player.headRotation = savedTilt;
        bent = false;
    }

    internal static DrawData? HeldPose(Player p, bool composite)
    {
        var pose = p.GetModPlayer<WakeGrip>();
        if (!pose.Active()) return null;
        return pose.DrawWeapon(composite);
    }

    Vector2 Hand(bool composite)
    {
        var p = Player;
        Vector2 hand = composite ? p.GetFrontHandPosition(Full, Elbow) : p.itemLocation;
        if (composite && p.gravDir < 0) hand.Y = 2 * p.MountedCenter.Y - hand.Y;
        return hand;
    }

    float ToolScale => slot switch { 5 => .77f, 21 or 33 => .86f, _ => .82f };
    Vector2 AimPoint => Player.MountedCenter + direction * (slot == 8 ? length : length > 0 ? length + 14 : 64);

    // Offsets in Weapons.svg, measured from its common grip. Read the hand
    // once on release, so a new cast never drags an older projectile.
    internal Vector2 Release(int key, Vector2 fallback)
    {
        if (slot != key || !Active()) return fallback;
        float tip = key switch { 5 => 6, 14 or 30 => 50, 21 => 38, 33 => 46, _ => 0 };
        Vector2 hand = Hand(true);
        return hand + (AimPoint - hand).SafeNormalize(direction) *
            (tip * ToolScale * Player.GetAdjustedItemScale(Player.HeldItem));
    }

    internal Vector2 CrestHand()
    {
        var s = Stance;
        Vector2 centre = Player.MountedCenter;
        return centre + (Hand(true) - centre).RotatedBy(s.Z) + new Vector2(s.X,s.Y);
    }

    DrawData DrawWeapon(bool composite)
    {
        var p = Player;
        Vector2 hand = bent ? wrist : Hand(composite);
        if (Performing) {
            var s = Stance;
            hand = p.MountedCenter + (hand - p.MountedCenter).RotatedBy(s.Z) + new Vector2(s.X,s.Y);
        }
        bool reverse = p.direction * p.gravDir < 0;
        var flip = reverse ? SpriteEffects.FlipVertically : SpriteEffects.None;
        var texture = Ink.Art(Art(slot) + (Reforged(slot) ? "Held" : ""));
        Vector2 socket;
        float rotation, size;
        var itemScale = p.GetAdjustedItemScale(p.HeldItem);
        if (slot == 54) {
            socket = new Vector2(48,28);
            hand = AimPoint;
            rotation = .10f * p.direction * Sin(age*.36f);
            size = .44f;
            flip = p.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
            itemScale = 1;
        } else if (Crest.Has(slot)) {
            socket = new Vector2(128,128);
            Vector2 aim = AimPoint - hand;
            rotation = aim.ToRotation();
            size = thrown ? 0 : slot switch {
                1 => .35f, 11 => .39f, 51 => .42f, 59 => .47f, 71 => .409f,
                3 or 19 or 23 or 35 or 43 or 75 => .47f,
                81 => .83f, 83 => .47f, _ => aim.Length() / 94
            };
            itemScale = 1;
        } else if (SwellSlots.Has(slot) || ShoalSlots.Has(slot) || BreakwaterSlots.Has(slot)) {
            socket = new Vector2(128,128);
            Vector2 aim = AimPoint - hand;
            rotation = aim.ToRotation();
            size = thrown ? 0 : aim.Length() / 94;
            itemScale = 1;
        } else if (FlareSlots.Has(slot) || TempestSlots.Has(slot) || slot is 44 or 56 or 64 or 67) {
            // import.cjs pins grip and working point 94 pixels apart.
            socket = new Vector2(64, reverse ? texture.Height - 30 : 30);
            Vector2 aim = AimPoint - hand;
            rotation = aim.ToRotation();
            size = thrown ? 0 : aim.Length() / 94;
            itemScale = 1;
        } else if (slot == 13) {
            socket = new Vector2(30, 56);
            hand = p.MountedCenter + direction * 17;
            rotation = direction.ToRotation();
            size = itemScale = 1;
        } else if (WakeTrace.Recast(slot) || WakeTrace.IsSurge(slot) || WakeTrace.IsJet(slot) || WakeTrace.IsImpact(slot) || WakeTrace.IsRush(slot)) {
            // pack.cjs centres the grip at (30,36). Aim the active barrel
            // directly at the launch point, interpolating during recovery.
            socket = new Vector2(30, 36);
            float change = MathHelper.SmoothStep(0, 1, MathHelper.Clamp(
                (age - 1f) / Math.Max(1, WakeBook.Arts[slot].Repeat), 0, 1));
            float offset = slot switch {
                4 => -4.7f, 50 => -.5f, 53 => -2.4f, 58 => -1.1f,
                40 => -3.35f, 46 => -.7f, 77 => -7.9f,
                37 => -3.8f, 2 => -.75f,
                24 => -.08f, 45 => .1f, 61 => -5.7f, 69 => -5.5f,
                49 => MathHelper.Lerp(-5.4f, -1.1f, change),
                74 => MathHelper.Lerp(-3.84f, 3.84f, change),
                _ => 0
            };
            Vector2 port = new Vector2(63, reverse ? -offset : offset);
            Vector2 aim = AimPoint - hand;
            rotation = aim.ToRotation() - port.ToRotation();
            size = aim.Length() / port.Length();
            // The airborne model takes over the held sprite until the catch.
            if (slot == 45 && age > 4 || slot == 28 && age is >= 5 and <= 24) size = 0;
            itemScale = 1f;
        } else if (Reforged(slot)) {
            // Local +X is the blade or muzzle. All nine drawings share a socket.
            socket = new Vector2(24, 36);
            size = slot switch {
                8 => Vector2.Distance(AimPoint, hand) / 78, 12 => length / 67, 36 => length / 98, 52 => length / 95,
                _ => ToolScale
            };
            // Correct for the shoulder offset. Preserve the steel's length.
            rotation = (AimPoint - hand).SafeNormalize(direction).ToRotation();
        } else {
            // Books and the map open above the palm. Tools with a handle pivot
            // at its base. The remaining small foci face the cast direction.
            bool open = slot is 18 or 26 or 66;
            socket = texture.Size() * (open ? new Vector2(.5f,.72f) :
                new Vector2(.48f,.55f));
            rotation = direction.ToRotation();
            if (open) {
                flip = p.direction < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
                if (p.gravDir < 0) flip |= SpriteEffects.FlipVertically;
                rotation = Atan2(direction.Y * p.direction, Abs(direction.X)) * .26f;
                hand += direction * 4;
            }
            if ((flip & SpriteEffects.FlipVertically) != 0) socket.Y = texture.Height - socket.Y;
            size = (open ? 31f : 34f) / Max(texture.Width, texture.Height);
            // Rime is in flight, so the returning weapon must not have a second copy in hand.
            if (slot == 20 && age is > 2 and < 22) size = 0;
        }
        return new DrawData(texture, hand - Main.screenPosition, null, Color.White, rotation,
                            socket, itemScale * size, flip, 0);
    }

    public override void PostUpdate()
    {
        if (!Main.dedServ && Active()) SetArm();
    }
}

public sealed class WakeHeldItem : GlobalItem
{
    public override bool AppliesToEntity(Item entity, bool lateInstantiation) =>
        entity.ModItem is WhalebinderBow or WhalebinderHarp or LampBook or KiteFan or Rose or SeedStar or TidalSoul or BellHorn or WellBow or WhalebinderBlade or WhalebinderBook or Organ or NorthStar or FrostLyre or Orchid or SunArc or SkyHorn or SaintBell or CogRail or Ceramic or Beacon || entity.ModItem is WakeArt art && (art.Slot % 4 != 3 || Crest.Pet(art.Slot) || art.Slot is 55 or 67);

    public override void PreModifyItemDraw(Item item, ref PlayerDrawSet drawInfo, ref DrawData drawData,
        ref DrawData? coloredDrawData, ref DrawData? glowMaskDrawData)
    {
        Player p = drawInfo.drawPlayer;
        if (WakeGrip.HeldPose(p, drawInfo.usesCompositeTorso) is not DrawData pose) return;
        pose.position += drawInfo.Position - p.position;
        void Place(ref DrawData part) {
            var color = part.color;
            part = pose;
            part.color = color;
        }
        Place(ref drawData);
        if (coloredDrawData is DrawData tint) { Place(ref tint); coloredDrawData = tint; }
        if (glowMaskDrawData is DrawData glow) { Place(ref glow); glowMaskDrawData = glow; }
    }
}
