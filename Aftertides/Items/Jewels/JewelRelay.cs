using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public sealed class JewelRelay : ModPlayer
{
    // No saved charges, NPC debuffs, projectiles, live scene searches or second
    // damage pass. Contact and projectile attacks use the same personal clock.
    int offered = -1, boss = -1;
    int last, turn, spent, bell;
    bool waiting, harmed, ready, replied, guarded;
    internal bool Hidden { get; private set; }
    internal JewelNote First, Finish;
    internal ref readonly JewelPlan Plan => ref JewelBook.Scores[Slot];
    internal int Age { get; private set; }
    public int Slot { get; private set; } = -1;
    public int Stage { get; private set; }
    public int Window { get; private set; }
    public int Cooldown { get; private set; }

    public override void ResetEffects()
    {
        offered = -1;
        Hidden = true;
    }

    internal void Offer(int slot, bool hidden)
    {
        if ((uint)slot >= JewelBook.Scores.Length || offered >= 0 && offered <= slot) return;
        offered = slot;
        Hidden = hidden;
    }

    void ClearPhrase()
    {
        First = default;
        Stage = Age = last = turn = spent = 0;
        boss = -1;
        ready = replied = harmed = false;
    }

    void Retire(int next = -1)
    {
        ClearPhrase();
        Slot = next;
        Finish = default;
        Window = bell = 0;
        waiting = guarded = false;
    }

    public override void OnEnterWorld()
    {
        offered = -1;
        Cooldown = 0;
        Retire();
    }

    public override void UpdateDead()
    {
        if (Cooldown > 0) --Cooldown;
        offered = -1;
        if (Slot >= 0) Retire();
    }

    public override void PostUpdateEquips()
    {
        if (Cooldown > 0) --Cooldown;
        int next = Player.active && !Player.dead && !Player.ghost ? offered : -1;
        if (Slot != next) Retire(next); // leave the shared cooldown intact
        if (Slot < 0) return;

        if (waiting) {
            // Open on the next equip pass, never halfway through a shotgun,
            // a multi-segment swing or a summoner's simultaneous volley.
            waiting = false;
            Window = Plan.Span;
            BeginGift();
            ClearPhrase();
        }
        else if (Window > 0 && --Window == 0) Finish = default;
        if (Window > 0) {
            if (bell > 0) --bell;
            if (Plan.Gift == JewelGift.Wind) Player.moveSpeed += .18f;
        }

        if (Stage == 0) return;
        if (++Age > Plan.Grace || First.Gravity != Player.gravDir) {
            ClearPhrase();
            return;
        }
        if (Slot >= 76) HearReply();
    }

    // Only the zero-to-recovery edge of the wearer's confirmed Countertide
    // counts. It is a shortcut, not a requirement outside a tide battle.
    void HearReply()
    {
        var n = Player.GetModPlayer<Navigator>();
        if (boss != n.Solo) {
            boss = n.Solo;
            ready = replied = false;
        }
        if (boss < 0) return;
        if (n.Rest == 0) ready = true;
        else if (ready) {
            replied |= n.Charge == 0;
            ready = false;
        }
    }

    void BeginGift()
    {
        bell = 0;
        guarded = false;
        var p = Player;
        if (Plan.Gift == JewelGift.Rill) {
            // No free mana for existing clouds. Even repeated hits can refund
            // only a fraction of magic mana paid during THIS phrase.
            int n = Math.Clamp(p.statManaMax2 - p.statMana, 0, Math.Min(spent / 3, 16));
            if (n > 0) {
                p.statMana += n;
                if (!Main.dedServ && p.whoAmI == Main.myPlayer) p.ManaEffect(n);
            }
        }
        if (Plan.Gift == JewelGift.Flight && !p.mount.Active && p.wingTimeMax > 0)
            p.wingTime += Math.Clamp(p.wingTimeMax - p.wingTime, 0f, 18f);
    }

    bool Functional => Slot >= 0 && offered == Slot && Player.active && !Player.dead && !Player.ghost;
    bool Accept(DamageClass school, NPC n)
        => Functional && !n.friendly && !n.immortal && !n.dontTakeDamage && n.lifeMax > 5 &&
           n.type != NPCID.TargetDummy && !n.SpawnedFromStatue &&
           school.CountsAsClass(WakeBook.Class(Slot % 4));

    public override void OnConsumeMana(Item item, int manaConsumed)
    {
        if (Stage > 0 && !waiting && Functional && Slot % 4 == 2 && manaConsumed > 0 &&
            item.DamageType.CountsAsClass(DamageClass.Magic))
            spent = Math.Min(1024, spent + Math.Min(manaConsumed, 1024));
    }

    public override void ModifyHurt(ref Player.HurtModifiers modifiers)
    {
        if (Window > 0 && !guarded && Functional && Plan.Gift == JewelGift.Guard && !modifiers.PvP)
            modifiers.FinalDamage *= .82f;
    }

    public override void OnHurt(Player.HurtInfo info)
    {
        if (!Functional || info.Damage <= 0 || info.PvP) return;
        if (Stage > 0) harmed = true;
        if (Window <= 0) return;
        if (Plan.Gift == JewelGift.Guard) guarded = true;
        if (Plan.Gift == JewelGift.Glass) {
            Window = 0;
            Finish = default;
        }
    }

    void Record(DamageClass school, NPC n, int dealt)
    {
        if (dealt <= 0 || !Accept(school, n)) return;
        if (Window > 0) {
            if (Plan.Gift == JewelGift.Bell && bell == 0) bell = 18;
            return;
        }
        if (Cooldown > 0 || waiting) return;

        JewelNote hit = new(Player, n);
        if (Stage == 0) {
            if (!JewelBook.Opener(Slot, hit)) return;
            First = hit;
            Stage = 1;
            if (Slot >= 76) HearReply();
            return;
        }

        int gap = Age - last;
        last = Age; // every real contact breaks a requested rest, even inside a volley
        if (Age - turn < 8) return;
        if (Slot >= 76) HearReply();
        JewelStep note = JewelBook.Answer(Slot, First, hit, Age, gap, spent,
            First.Same(n), harmed, replied, Stage == 2);
        if (note == JewelStep.Turn) {
            turn = Age;
            Stage = 2;
        }
        else if (note == JewelStep.Open) {
            Finish = hit;
            waiting = true;
            Cooldown = Plan.Cycle + 1;
        }
    }

    // A read-only cue for this wearer's opening subject. No mouse target,
    // global NPC scan, hit simulation or movement prediction is involved.
    internal JewelStep Forecast()
    {
        if (waiting) return JewelStep.Open;
        if (Stage == 0 || Age - turn < 8 || First.LiveTarget is not NPC foe) return JewelStep.Wait;
        JewelNote current = new(Player, foe);
        return JewelBook.Answer(Slot, First, current, Age, Age - last,
            spent, true, harmed, replied, Stage == 2);
    }

    internal bool Sounding => Plan.Gift switch {
        JewelGift.Beat => (Plan.Span - Window) % 60 < 30,
        JewelGift.Bell => bell == 0,
        JewelGift.Thread => Finish.LiveTarget != null,
        JewelGift.Post => Vector2.DistanceSquared(Player.Center, Finish.Origin) <= 112f * 112f,
        _ => true
    };

    // Evaluate the shape at this hit, not at summon creation. A modifier
    // preview never advances a combo, spends an accent or creates mana.
    internal float Strength(NPC n)
    {
        int elapsed = Plan.Span - Window;
        switch (Plan.Gift) {
            case JewelGift.Wane: return (Window - 1f) / (Plan.Span - 1f);
            case JewelGift.Rise: return elapsed / (Plan.Span - 1f);
            case JewelGift.Thread: return Finish.Same(n) ? 1f : 0f;
            case JewelGift.Spill: return Finish.Same(n) ? .5f : 1f;
            case JewelGift.Bond:
                return Player.HasMinionAttackTargetNPC && Player.MinionAttackTargetNPC == n.whoAmI ? 1f : .5f;
            case JewelGift.Post:
                return Vector2.DistanceSquared(Player.Center, Finish.Origin) <= 112f * 112f ? 1f : 0f;
            case JewelGift.Trail:
                return Math.Min(1f, Vector2.Distance(Player.Center, Finish.Origin) / 160f);
            case JewelGift.Pool:
                return Vector2.DistanceSquared(n.Center, Finish.Spot) <= 144f * 144f ? 1f : 0f;
            case JewelGift.Bell: return bell == 0 ? 1f : 0f;
            case JewelGift.Beat: return elapsed % 60 < 30 ? 1f : 0f;
            case JewelGift.Pier:
                var delta = n.Center - Player.Center;
                return Math.Min(Math.Abs(delta.X), Math.Abs(delta.Y)) <= 80f ? 1f : 0f;
            default: return 1f;
        }
    }

    void Accent(DamageClass kind, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Window <= 0 || !Accept(kind, target)) return;
        if (Plan.Gift == JewelGift.Breach) modifiers.ScalingArmorPenetration += .20f;
        modifiers.FinalDamage *= 1f + .01f * Plan.Power * Strength(target);
    }

    bool Owned(Projectile shot) => shot.owner == Player.whoAmI && !shot.hostile && !shot.npcProj && !shot.trap;

    public override void OnHitNPCWithProj(Projectile proj, NPC target, NPC.HitInfo hit, int damageDone)
    {
        if (Owned(proj)) Record(proj.DamageType, target, damageDone);
    }

    public override void OnHitNPCWithItem(Item item, NPC target, NPC.HitInfo hit, int damageDone)
        => Record(item.DamageType, target, damageDone);

    public override void ModifyHitNPCWithProj(Projectile proj, NPC target, ref NPC.HitModifiers modifiers)
    {
        if (Owned(proj)) Accent(proj.DamageType, target, ref modifiers);
    }

    public override void ModifyHitNPCWithItem(Item item, NPC target, ref NPC.HitModifiers modifiers)
        => Accent(item.DamageType, target, ref modifiers);
}
