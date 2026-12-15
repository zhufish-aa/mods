using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;

namespace Aftertides;

internal enum Arc {
    Near, Far, Ring, Low, High, Line, Cross, Front, Back, Moving, Still, Air,
    Rise, Fall, Weak, Prime, Hurt, Lean, Marked
}
internal enum Boon {
    Armor, Cut, Quick, Critical, Mana, Cost, Run, Sense, Sight, Anchor, Soft, Regen, Sail
}

// Accent is applied once to the actual resolved attack. This includes an already
// deployed minion and avoids modifying projectiles or multiplying by pellet count.
internal readonly record struct Accent(Arc ArcType, int Power, Boon Benefit, int Amount)
{
    internal bool Fits(Player p, NPC n)
    {
        var d = n.Center - p.Center;
        float dy = d.Y * p.gravDir, vy = p.velocity.Y * p.gravDir;
        return ArcType switch {
            Arc.Near => d.LengthSquared() <= 160*160,
            Arc.Far => d.LengthSquared() >= 256*256,
            Arc.Ring => d.LengthSquared() is >= 16384f and <= 82944f,
            Arc.Low => dy > 0, Arc.High => dy < 0,
            Arc.Line => Math.Abs(dy) <= 64, Arc.Cross => Math.Abs(d.X) <= 80,
            Arc.Front => d.X * p.direction > 0, Arc.Back => d.X * p.direction < 0,
            Arc.Moving => Math.Abs(p.velocity.X) >= 3f,
            Arc.Still => Math.Abs(p.velocity.X) < .5f,
            Arc.Air => Math.Abs(vy) > .01f, Arc.Rise => vy < -.01f, Arc.Fall => vy > .01f,
            Arc.Weak => n.life * 2L <= n.lifeMax, Arc.Prime => n.life * 2L > n.lifeMax,
            Arc.Hurt => 5L * p.statLife <= 3L * p.statLifeMax2,
            Arc.Lean => 2L * p.statMana <= p.statManaMax2,
            Arc.Marked => p.HasMinionAttackTargetNPC && p.MinionAttackTargetNPC == n.whoAmI,
            _ => false
        };
    }

    internal void Wear(Player p, DamageClass kind, bool start)
    {
        int n = Amount;
        switch (Benefit) {
            case Boon.Armor: p.statDefense += n; break;
            case Boon.Cut: p.GetArmorPenetration(kind) += n; break;
            case Boon.Quick: p.GetAttackSpeed(kind) += n * .01f; break;
            case Boon.Critical: p.GetCritChance(kind) += n; break;
            case Boon.Cost:
                // Don't push a build below 20% cost or undo someone else's
                // deeper discount. This changes the equipment pass, not mana paid.
                p.manaCost -= Math.Clamp(p.manaCost - .2f, 0, n * .01f);
                break;
            case Boon.Run: p.moveSpeed += n * .01f; break;
            case Boon.Sense: p.detectCreature = p.dangerSense = true; break;
            case Boon.Sight: p.nightVision = p.detectCreature = true; break;
            case Boon.Anchor: p.noKnockback = true; break;
            case Boon.Soft: p.noFallDmg = true; break;
            case Boon.Regen: p.lifeRegen += n; break;
            case Boon.Mana:
                if (!start || Main.dedServ || p.whoAmI != Main.myPlayer) break;
                int returned = Math.Clamp(p.statManaMax2 - p.statMana, 0, n);
                if (returned > 0) { p.statMana += returned; p.ManaEffect(returned); }
                break;
            case Boon.Sail:
                if (!start || Main.dedServ || p.whoAmI != Main.myPlayer ||
                    p.mount.Active || p.wingTimeMax <= 0) break;
                p.wingTime += Math.Clamp(p.wingTimeMax - p.wingTime, 0f, n);
                break;
        }
    }
}

// No saved charges, extra NPCs, keys, dice rolls, changes to the global clock,
// or free refresh on world entry. Everything belongs to this wearer's current
// functional suit. A hit may flag a proc; the next equip pass actually opens it.
public sealed class UndertideStitch : ModPlayer
{
    internal int Worn { get; set; } = -1;
    internal StitchMotion Motion { get; private set; }
    public override void Initialize() => Motion = new StitchMotion();
    int carry;
    internal int Glint { get; private set; }
    int leader = -1;
    bool ready;
    public int Window => Motion.Active;
    public int Rest => Motion.Rest;
    public int Stage => Motion.Pips;

    public override void ResetEffects() => Worn = -1;
    public override void OnEnterWorld() => Clear(true);
    public override void UpdateDead() => Clear(true);

    void Clear(bool reset = false)
    {
        if (reset) carry = 0;
        Glint = 0;
        Worn = leader = -1;
        ready = false;
        Motion.Begin(-1);
    }

    public override void PostUpdateEquips()
    {
        var p = Player;
        if (carry > 0) --carry;
        if (Glint > 0) --Glint;
        if (Worn < 0 || !p.active || p.ghost || p.dead) {
            if (Motion.Set >= 0) Clear();
            return;
        }
        if (Motion.Set != Worn) {
            leader = -1;
            Glint = 0;
            ready = false;
            Motion.Begin(Worn, carry == 0 ? 0 : carry + 1);
        }

        // Mirane can also use the server-confirmed Countertide. Seeing the
        // zero -> recovery edge rules out equipping during an older reply.
        bool answer = false;
        if (Worn >= 76) {
            var m = p.GetModPlayer<Navigator>();
            if (m.Solo != leader) { ready = false; leader = m.Solo; }
            if (leader >= 0) {
                if (m.Rest == 0) ready = true;
                else { answer = ready && m.Charge == 0; ready = false; }
            }
        }

        Motion.Tick(p.Center, p.velocity, p.gravDir,
            !p.mount.Active && p.grapCount == 0 && !p.pulley, answer);
        if (Motion.Opened) carry = Motion.Active + Wardrobe.Timing[Worn / 4].rest;
        if (Motion.Active > 0)
            Wardrobe.Colors[Worn].Wear(p, Wardrobe.Kind(Worn % 4), Motion.Opened);
    }

    void Record(DamageClass kind, NPC target, int damageDone)
    {
        if (Worn < 0 || Motion.Set != Worn || damageDone <= 0 || target.friendly ||
            target.lifeMax <= 5 || !kind.CountsAsClass(Wardrobe.Kind(Worn % 4))) return;
        Motion.Strike(Player.Center, target.Center, Player.gravDir, target.life <= 0);
    }

    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (proj.owner == Player.whoAmI)
            Record(proj.DamageType, target, damageDone);
    }
    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        => Record(item.DamageType, target, damageDone);
    public override void OnHurt(Player.HurtInfo info)
    {
        if (Worn >= 0 && Motion.Set == Worn) Motion.Hurt();
    }

    void StrikeBonus(DamageClass kind, NPC target, ref NPC.HitModifiers mod)
    {
        if (Worn < 0 || Motion.Set != Worn || Motion.Active == 0 ||
            !kind.CountsAsClass(Wardrobe.Kind(Worn % 4))) return;
        var accent = Wardrobe.Colors[Worn];
        if (accent.Fits(Player, target)) {
            mod.FinalDamage *= 1f + accent.Power * .01f;
            if (!Main.dedServ && Player.whoAmI == Main.myPlayer) Glint = 9;
        }
    }

    public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (proj.owner == Player.whoAmI)
            StrikeBonus(proj.DamageType, target, ref modifiers);
    }
    public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        => StrikeBonus(item.DamageType, target, ref modifiers);
}
