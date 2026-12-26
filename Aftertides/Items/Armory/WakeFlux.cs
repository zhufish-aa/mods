using System;
using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.Effects.EffectRenderLayer;

namespace Aftertides;

// Complete unified combat mechanics, collision geometry, and native Effekseer 1.80.8 (Flux.efkpack)
// choreography for 9 reworked early-game weapons, matching Flux.html (Extra.js / Arsenal.js):
//   Slot  5 (06) 青芽弓 Briar Bow           -> shallow-arc single-target arrow + Thickets hit burst
//   Slot  8 (09) 赤铜短刃 Copper Dirks      -> 146° alternating melee crescent slash + 3rd-beat twin flourish
//   Slot 12 (13) 碎岩锤 Shale Mallet        -> delayed heavy shockwave slam (Alt: focused straight cleave)
//   Slot 14 (15) 潮泡杖 Tidepearl Staff     -> curved tidal orb + splash + single bounce to nearby foe
//   Slot 18 (19) 绯棘书 Bramble Grimoire    -> straight piercing crimson lance + tip Rosette (Alt: twin converging lances)
//   Slot 20 (21) 霜旋刃 Rime Glaive         -> out-and-back revolving frost boomerang (2-pass hit)
//   Slot 21 (22) 蛛丝弩 Silkthread Crossbow -> fast silk bolt + live NPC-attached Lace snare AoE (Alt: vertical weave)
//   Slot 30 (31) 萤石杖 Fluorite Staff      -> alternating high/low arcing wisp + Geode AoE shatter (Alt: twin wisps)
//   Slot 33 (34) 燧火铳 Flint Blunderbuss   -> 5-way independently swept flintlock pellet spread + Cinder on hit
public sealed partial class WakeTrace
{
    static readonly float[] copperTips = { 0.38f, 0.075f, -0.23f, -0.58f, -0.93f, -1.125f, -1.32f };
    static readonly float[] blunderSpread = { 0f, -0.116f, 0.116f, -0.218f, 0.218f };
    static readonly int[] blunderEndTicks = { 5, 6, 6, 7, 7 };

    EffectInstance fluxMain, fluxAux;
    Vector2 fluxPrev, fluxPrev2;
    Vector2 fluxBurstPos, fluxBounceFrom, fluxBounceTo;
    int fluxSteps, fluxBurstFrame, fluxSnareNpc, fluxSnareStart;
    int fluxBouncePhase, fluxBounceStart, fluxBounceSteps, fluxBounceTargetNpc, fluxBounceHitNpc;
    bool fluxReady, fluxStopped, fluxBurstDone, fluxSnared;

    internal static bool IsFluxSlot(int slot)
        => slot is 5 or 8 or 12 or 14 or 18 or 20 or 21 or 30 or 33;

    int FluxSeed(int salt = 0) => (13217 + Projectile.identity * 997 + Slot * 37 + salt) & 0x7FFFFFFF;

    EffectInstance FluxPlay(string name, Vector2 pos, EffectRenderLayer layer, int priority = 10, int salt = 0)
    {
        if (!EffectManager.CanRun) return null;
        var inst = EffectManager.Play("Flux/" + name, pos, layer, priority, FluxSeed(salt));
        if (inst.IsAlive()) fluxReady = true;
        return inst;
    }

    public override bool? CanHitNPC(NPC target)
    {
        // Briar Bow is strictly single-target; stop hitting extra stacked NPCs on the same tick once struck.
        if (Slot == 5 && fluxStopped) return false;
        // Silkthread Crossbow primary: once bolt hits and attaches Lace, only the snare AoE phase hits nearby foes.
        if (Slot == 21 && !reprise && fluxSnared && Frame == fluxSnareStart) return false;
        return null;
    }

    Vector2 fluxRelease;
    // Shift the visual launch from the player's centre to the emitter. Blend
    // into the existing swept path by tick seven, including both split wisps.
    // Thread, Pin, the hit callback and every subsequent bounce use world space.
    Vector2 Flight(Vector2 point, float bend = 0)
    {
        int end = Math.Min(7, fluxSteps);
        if (Frame >= end) return point;
        Vector2 first = At(reach / fluxSteps, bend * Sin(PI / fluxSteps));
        float blend = Ease((Frame - 1f) / (end - 1));
        return point + (fluxRelease - first) * (1 - blend);
    }

    // Unified score: authors BOTH the exact Terraria collision geometry (Thread / Arc / Ring / Pin)
    // AND the pixel-aligned native Effekseer 1.80.8 visuals from the same state & trajectories.
    void FluxScore(Player owner)
    {
        PoseWeapon(owner);
        if (Frame == 1 && Slot is 5 or 14 or 21 or 30 or 33)
        {
            fluxRelease = owner.GetModPlayer<WakeGrip>().Release(Slot, Origin);
            // Do not launch beyond a point-blank target.
            if (Slot != 33 && Vector2.Distance(Origin, fluxRelease) > reach)
                fluxRelease = At(reach * .6f);
        }
        switch (Slot)
        {
            case 5:  FluxBriarBow(); break;
            case 8:  FluxCopperDirks(); break;
            case 12: FluxShaleMallet(); break;
            case 14: FluxTidepearlStaff(); break;
            case 18: FluxBrambleGrimoire(); break;
            case 20: FluxRimeGlaive(); break;
            case 21: FluxSilkthreadCrossbow(); break;
            case 30: FluxFluoriteStaff(); break;
            case 33: FluxFlintBlunderbuss(); break;
        }
    }

    // -------------------------------------------------------------------------
    // 06 青芽弓 Briar Bow (Slot 5, Ranged) — Arsenal.js type 1
    // Shallow-arc single-target arrow; stops immediately on first hit and bursts Thickets.
    // -------------------------------------------------------------------------
    void FluxBriarBow()
    {
        if (Frame == 1)
        {
            fluxStopped = false;
            fluxSteps = Math.Clamp((int)Round(reach / 24f), 5, 16);
            fluxPrev = Origin;
            FluxPlay("Quill", fluxRelease, FrontPlayers, 6, 1)?.SetRotation(angle).SetScale(0.46f);
            fluxMain = FluxPlay("Briar", Origin, FrontProjectiles, 10, 2)?.SetRotation(angle).SetScale(0.50f);
        }

        if (!fluxStopped && Frame <= fluxSteps)
        {
            float u = Sat(Frame / (float)fluxSteps);
            Vector2 pos = L(Origin, Focus, u) - Vector2.UnitY * (Sin(u * PI) * 0.042f * reach);
            float dir = (pos - fluxPrev).LengthSquared() > 0.25f ? (pos - fluxPrev).ToRotation() : angle;
            fluxMain?.SetPosition(pos).SetRotation(dir);

            Thread(fluxPrev, pos, 24f, 1);
            Pin(pos, 0.72f, dir);
            fluxPrev = pos;

            if (Frame == fluxSteps)
            {
                fluxMain?.StopRoot();
                fluxStopped = true;
            }
        }
    }

    // -------------------------------------------------------------------------
    // 09 赤铜短刃 Copper Dirks (Slot 8, Melee) — Arsenal.js type 0
    // Fast 146° alternating forehand/backhand sector slash; 3rd beat adds a counter-flourish.
    // -------------------------------------------------------------------------
    void FluxCopperDirks()
    {
        float sc1 = beat == 2 ? 0.52f : 0.45f;
        if (Frame == 1)
        {
            // Copper was authored with the opposite Y winding to the collision sweep.
            fluxMain = FluxPlay("Copper", Origin, FrontPlayers, 10, 1)
                ?.SetRotation(angle).SetScale(new Vector3(sc1, -sc1 * turn, 1f));
        }
        fluxMain?.SetPosition(Origin);

        if (Frame <= 7)
            EmitCopperArc(Frame - 1, sc1, turn, 0);

        if (beat == 2)
        {
            if (Frame == 5)
            {
                Array.Clear(Projectile.localNPCImmunity);
                fluxAux = FluxPlay("Copper", Origin, FrontPlayers, 11, 2)
                    ?.SetRotation(angle).SetScale(new Vector3(0.47f, 0.47f * turn, 1f));
            }
            fluxAux?.SetPosition(Origin);
            if (Frame is >= 5 and <= 11)
                EmitCopperArc(Frame - 5, 0.47f, -turn, 1);
        }
    }

    void EmitCopperArc(int k, float sc, float sideTurn, int dye)
    {
        float tip = copperTips[k];
        float aLo = tip - 0.19f;
        float aHi = k == 0 ? 1.32f : Min(1.32f, tip + 0.62f);
        float rOuter = sc * (304f + 22f * Sin(tip * 2f + 0.81f) + 2.6f * k);
        float startA = aLo * sideTurn;
        float spanA = (aHi - aLo) * sideTurn;

        Arc(Origin, rOuter, rOuter, angle, startA, spanA, 32f, dye, 8);
        Arc(Origin, rOuter * 0.62f, rOuter * 0.62f, angle, startA, spanA, 26f, dye, 6);
        Vector2 bladeTip = Origin + Ray(angle + tip * sideTurn) * rOuter;
        Thread(Origin + Ray(angle + tip * sideTurn) * 24f, bladeTip, 22f, dye);
        Pin(bladeTip, 0.78f, angle + tip * sideTurn, dye);
    }

    // -------------------------------------------------------------------------
    // 13 碎岩锤 Shale Mallet (Slot 12, Melee, has Alt) — Extra.js type 3
    // Heavy windup (1..3) -> impact shockwave (4..7) at exact hammer head Origin + D * rSmash.
    // Alt (破岩): narrower, longer straight ground-cleave smash.
    // -------------------------------------------------------------------------
    void FluxShaleMallet()
    {
        float side = Cos(angle) >= 0f ? 1f : -1f;
        float rSmash = reprise
            ? Math.Clamp(reach + 64f, 176f, 265f)
            : Math.Clamp(reach + 36f, 136f, 205f);
        float sx = rSmash / 320f;
        float sy = reprise
            ? side * 0.40f
            : side * Math.Clamp(rSmash / 230f, 0.44f, 0.64f);

        if (Frame == 1)
        {
            fluxBurstDone = false;
            fluxMain = FluxPlay("Mallet", Origin, FrontPlayers, 10, 1)
                ?.SetRotation(angle).SetScale(new Vector3(sx, sy, 1f));
        }
        fluxMain?.SetPosition(Origin).SetRotation(angle).SetScale(new Vector3(sx, sy, 1f));

        Vector2 smashPt = Origin + D * rSmash;
        if (!reprise)
        {
            // Impact shockwave window matching Mallet strike frame (k = 4 in Extra.js -> Frames 4..7)
            if (Frame is >= 4 and <= 7)
            {
                float rHit = Math.Clamp(rSmash * 0.44f, 56f, 82f);
                Ring(smashPt, rHit * 0.56f, rHit * 0.88f, 0, 10);
                Thread(Origin + D * (rSmash * 0.28f), smashPt + D * (rHit * 0.40f), 34f, 1);
                Thread(smashPt - N * (rHit * 1.12f), smashPt + N * (rHit * 1.12f), 26f, 4);
                Pin(smashPt, 0.95f, angle);
            }
        }
        else
        {
            // Alt: focused straight rock-cleave line + tight terminal burst
            if (Frame is >= 4 and <= 8)
            {
                Thread(Origin + D * 22f, smashPt + D * 28f, 34f, 1);
                Ring(smashPt, 34f, 32f, 4, 8);
                Pin(smashPt, 0.90f, angle, 4);
            }
        }
    }

    // -------------------------------------------------------------------------
    // 15 潮泡杖 Tidepearl Staff (Slot 14, Magic) — Extra.js type 5
    // Curved tidal orb + Wake trail -> bursts Spray AoE and bounces ONCE to nearest other foe (<300px).
    // -------------------------------------------------------------------------
    void FluxTidepearlStaff()
    {
        if (Frame == 1)
        {
            fluxStopped = false;
            fluxBouncePhase = 0;
            fluxBounceHitNpc = -1;
            fluxBounceTargetNpc = -1;
            fluxBurstFrame = 0;
            fluxSteps = Math.Clamp((int)Round(reach / 20f), 7, 16);
            fluxPrev = Origin;
            fluxMain = FluxPlay("Pearl", fluxRelease, FrontProjectiles, 10, 1)?.SetRotation(angle).SetScale(0.46f);
        }

        if (fluxBouncePhase == 0 && !fluxStopped)
        {
            if (Frame <= fluxSteps)
            {
                float u = Sat(Frame / (float)fluxSteps);
                Vector2 pos = L(Origin, Focus, u) + N * (50f * turn * Sin(u * PI));
                float flow = (pos - fluxPrev).LengthSquared() > 0.25f ? (pos - fluxPrev).ToRotation() : angle;
                Vector2 visible = Flight(pos, 50f * turn);
                fluxMain?.SetPosition(visible).SetRotation(flow);
                FluxPlay("Wake", visible, BehindProjectiles, 4, 100 + Frame)
                    ?.SetRotation(flow).SetScale(0.42f);

                Thread(fluxPrev, pos, 28f, 0);
                Pin(pos, 0.85f, flow);
                fluxPrev = pos;

                if (Frame == fluxSteps)
                    TriggerPearlSplashAndBounce(pos, null);
            }
        }
        else if (fluxBouncePhase == 1)
        {
            if ((uint)fluxBounceTargetNpc < Main.maxNPCs && Main.npc[fluxBounceTargetNpc].active)
                fluxBounceTo = Main.npc[fluxBounceTargetNpc].Center;

            int local = Frame - fluxBounceStart;
            if (local >= 1 && local <= fluxBounceSteps)
            {
                float u2 = Sat(local / (float)fluxBounceSteps);
                Vector2 dir2 = (fluxBounceTo - fluxBounceFrom).SafeNormalize(D);
                Vector2 n2 = Side(dir2);
                Vector2 pos = L(fluxBounceFrom, fluxBounceTo, u2) - n2 * (38f * turn * Sin(u2 * PI));
                float flow = (pos - fluxPrev).LengthSquared() > 0.25f ? (pos - fluxPrev).ToRotation() : dir2.ToRotation();
                fluxMain?.SetPosition(pos).SetRotation(flow);
                FluxPlay("Wake", Vector2.Lerp(fluxPrev, pos, 0.58f), BehindProjectiles, 4, 200 + local)
                    ?.SetRotation(flow).SetScale(0.35f);

                Thread(fluxPrev, pos, 26f, 1);
                Pin(pos, 0.72f, flow, 1);
                fluxPrev = pos;

                if (local == fluxBounceSteps)
                {
                    fluxMain?.StopRoot();
                    fluxBouncePhase = 2;
                    fluxBurstPos = pos;
                    fluxBurstFrame = Frame;
                    FluxPlay("Spray", pos, FrontPlayers, 12, 4)?.SetRotation(flow).SetScale(0.38f);
                }
            }
        }

        // Brief 2-frame Spray splash AoE around impact point (struck NPC already immune via localNPCImmunity).
        if (fluxBurstFrame > 0 && Frame - fluxBurstFrame is >= 1 and <= 2)
            Ring(fluxBurstPos, 28f, 34f, 1, 8);
    }

    void TriggerPearlSplashAndBounce(Vector2 impactPos, NPC struck)
    {
        fluxMain?.StopRoot();
        fluxStopped = true;
        fluxBurstPos = impactPos;
        fluxBurstFrame = Frame;
        if (struck != null) fluxBounceHitNpc = struck.whoAmI;
        FluxPlay("Spray", impactPos, FrontPlayers, 14, 500 + Frame)?.SetRotation(angle).SetScale(0.44f);

        // Search for nearest other active hostile NPC within 300 px (matches Extra.js L59 distance < 5.4u).
        int bestIdx = -1;
        float bestDistSq = 300f * 300f;
        if (struck != null)
        {
            for (int i = 0; i < Main.maxNPCs; i++)
            {
                var n = Main.npc[i];
                if (!n.active || !n.CanBeChasedBy(Projectile) || i == fluxBounceHitNpc) continue;
                float d2 = Vector2.DistanceSquared(impactPos, n.Center);
                if (d2 < bestDistSq)
                {
                    bestDistSq = d2;
                    bestIdx = i;
                }
            }
        }

        if (bestIdx >= 0)
        {
            fluxBouncePhase = 1;
            fluxBounceStart = Frame;
            fluxBounceFrom = impactPos;
            fluxBounceTargetNpc = bestIdx;
            fluxBounceTo = Main.npc[bestIdx].Center;
            float dist = Sqrt(bestDistSq);
            fluxBounceSteps = Math.Clamp((int)Round(dist / 22f), 6, 13);
            fluxPrev = impactPos;
            float bDir = (fluxBounceTo - impactPos).ToRotation();
            fluxMain = FluxPlay("Pearl", impactPos, FrontProjectiles, 10, 3)?.SetRotation(bDir).SetScale(0.38f);
        }
        else
        {
            fluxBouncePhase = 2;
        }
    }

    // -------------------------------------------------------------------------
    // 19 绯棘书 Bramble Grimoire (Slot 18, Magic, has Alt) — Extra.js type 8
    // True straight piercing crimson briar lance (Origin -> end) over 6 ticks + Rosette bloom at tip.
    // Alt (双棘贯刺): two flanking piercing briar lances converging cleanly through Focus.
    // -------------------------------------------------------------------------
    void FluxBrambleGrimoire()
    {
        if (!reprise)
        {
            float range = Math.Clamp(reach, 208f, 440f);
            Vector2 end = Origin + D * range;
            float sx = range / 800f;
            float sy = turn * Math.Clamp(0.28f + 0.055f * (range / 100f), 0.34f, 0.54f);

            if (Frame == 1)
            {
                fluxPrev = Origin;
                fluxMain = FluxPlay("Bramble", Origin, FrontProjectiles, 10, 1)
                    ?.SetRotation(angle).SetScale(new Vector3(sx, sy, 1f));
            }
            if (Frame <= 6)
            {
                Vector2 head = L(Origin, end, Frame / 6f);
                Thread(fluxPrev, head, 30f, 0);
                Pin(head, 0.85f, angle);
                fluxPrev = head;
            }
            if (Frame == 6)
            {
                FluxPlay("Rosette", end, FrontPlayers, 12, 2)?.SetRotation(angle).SetScale(0.46f);
                Ring(end, 26f, 26f, 1, 8);
            }
        }
        else
        {
            // Alt: Twin flanking crimson lances converging through Focus
            Vector2 o1 = Origin + N * 44f;
            Vector2 o2 = Origin - N * 44f;
            Vector2 focusPt = Origin + D * Math.Clamp(reach, 110f, 380f);
            Vector2 d1 = (focusPt - o1).SafeNormalize(D);
            Vector2 d2 = (focusPt - o2).SafeNormalize(D);
            float len = Math.Clamp(Vector2.Distance(o1, focusPt) + 56f, 208f, 460f);
            Vector2 end1 = o1 + d1 * len;
            Vector2 end2 = o2 + d2 * len;
            float sx = len / 800f;
            float sy = Math.Clamp(0.26f + 0.045f * (len / 100f), 0.32f, 0.46f);

            if (Frame == 1)
            {
                fluxPrev = o1;
                fluxPrev2 = o2;
                fluxMain = FluxPlay("Bramble", o1, FrontProjectiles, 10, 11)
                    ?.SetRotation(d1.ToRotation()).SetScale(new Vector3(sx, sy, 1f));
                fluxAux = FluxPlay("Bramble", o2, FrontProjectiles, 10, 12)
                    ?.SetRotation(d2.ToRotation()).SetScale(new Vector3(sx, -sy, 1f));
            }
            if (Frame <= 6)
            {
                float u = Frame / 6f;
                Vector2 h1 = L(o1, end1, u);
                Vector2 h2 = L(o2, end2, u);
                Thread(fluxPrev, h1, 26f, 0);
                Thread(fluxPrev2, h2, 26f, 1);
                Pin(h1, 0.75f, d1.ToRotation());
                Pin(h2, 0.75f, d2.ToRotation(), 1);
                fluxPrev = h1;
                fluxPrev2 = h2;
            }
            if (Frame == 6)
            {
                FluxPlay("Rosette", focusPt, FrontPlayers, 12, 13)?.SetRotation(angle).SetScale(0.52f);
                Ring(focusPt, 34f, 30f, 1, 8);
            }
        }
    }

    // -------------------------------------------------------------------------
    // 21 霜旋刃 Rime Glaive (Slot 20, Melee) — Extra.js type 6
    // Revolving frost boomerang: sweeps out (1..12), clears immunity at 13 via Repeat=12, returns (13..24).
    // -------------------------------------------------------------------------
    void FluxRimeGlaive()
    {
        if (Frame == 1)
        {
            fluxPrev = Origin;
            fluxMain = FluxPlay("Rime", Origin, FrontProjectiles, 10, 1)
                ?.SetRotation(angle).SetScale(new Vector3(0.50f, 0.50f * turn, 1f));
        }

        float u = Sat(Frame / (float)Spec.Duration);
        float rMax = Math.Clamp(reach, 150f, 1000f);
        // sin(float.Pi) is just below zero on the catch frame. Keep the
        // returning blade and the last gust at the hand, with a finite radius.
        float r = 14f + rMax * Pow(Max(0f, Sin(PI * u)), 0.91f);
        float lat = Math.Clamp(36f + rMax * 0.08f, 42f, 96f);
        Vector2 pos = Origin + D * r + N * (lat * turn * Sin(Tau * u));
        float gust = (pos - fluxPrev).LengthSquared() > 0.25f ? (pos - fluxPrev).ToRotation() : angle;

        fluxMain?.SetPosition(pos).SetRotation(gust);
        if (Vector2.DistanceSquared(fluxPrev, pos) > 36f * 36f)
            FluxPlay("Flurry", Vector2.Lerp(fluxPrev, pos, 0.5f), BehindProjectiles, 4, 200 + Frame)?.SetRotation(gust).SetScale(0.44f);
        FluxPlay("Flurry", pos, BehindProjectiles, 4, 100 + Frame)?.SetRotation(gust).SetScale(0.46f);

        Thread(fluxPrev, pos, 44f, 0);
        Pin(pos, 0.92f, gust, 0, 32f);
        fluxPrev = pos;

        if (Frame >= Spec.Duration)
            fluxMain?.StopRoot();
    }

    // -------------------------------------------------------------------------
    // 22 蛛丝弩 Silkthread Crossbow (Slot 21, Ranged, has Alt) — Extra.js type 7
    // Fast violet silk bolt + SilkWake -> stops on first hit, attaches Lace to struck NPC,
    // and emits a live web-cinch AoE around that NPC to damage nearby enemies.
    // Alt (竖织): vertical two-pass silk weave straight down & back up through Focus.
    // -------------------------------------------------------------------------
    void FluxSilkthreadCrossbow()
    {
        if (!reprise)
        {
            if (Frame == 1)
            {
                fluxStopped = false;
                fluxSnared = false;
                fluxSnareNpc = -1;
                fluxSteps = Math.Clamp((int)Round(reach / 24f), 5, 14);
                fluxPrev = Origin;
                fluxMain = FluxPlay("Thread", fluxRelease, FrontProjectiles, 10, 1)?.SetRotation(angle).SetScale(0.48f);
            }

            if (fluxSnared)
            {
                Vector2 c = (uint)fluxSnareNpc < Main.maxNPCs && Main.npc[fluxSnareNpc].active
                    ? Main.npc[fluxSnareNpc].Center
                    : fluxBurstPos;
                fluxBurstPos = c;
                int age = Frame - fluxSnareStart;
                // Brief 3-frame web-cinch AoE around snared NPC (snared NPC itself already has localNPCImmunity)
                if (age is >= 1 and <= 3)
                    Ring(c, 36f, 52f, 1, 8);
                if (age >= 15)
                    fluxAux?.StopRoot();
                return;
            }

            if (!fluxStopped && Frame <= fluxSteps)
            {
                Vector2 pos = L(Origin, Focus, Sat(Frame / (float)fluxSteps));
                Vector2 visible = Flight(pos);
                fluxMain?.SetPosition(visible).SetRotation(angle);
                if ((Frame & 1) == 1)
                    FluxPlay("SilkWake", visible, BehindProjectiles, 4, 100 + Frame)?.SetRotation(angle).SetScale(0.46f);

                Thread(fluxPrev, pos, 22f, 0);
                Pin(pos, 0.72f, angle);
                fluxPrev = pos;

                if (Frame == fluxSteps)
                {
                    fluxMain?.StopRoot();
                    fluxStopped = true;
                }
            }
        }
        else
        {
            // Alt (竖织): two-pass vertical silk stitch down (1..10) then up (11..20) across Focus
            if (Frame <= 10)
            {
                Vector2 top = Focus - new Vector2(0f, 148f);
                Vector2 bot = Focus + new Vector2(0f, 148f);
                float vRot = PI * 0.5f;
                if (Frame == 1)
                {
                    fluxPrev = top;
                    fluxMain = FluxPlay("Thread", top, FrontProjectiles, 10, 10)?.SetRotation(vRot).SetScale(0.48f);
                }
                Vector2 pos = L(top, bot, Frame / 10f);
                fluxMain?.SetPosition(pos).SetRotation(vRot);
                if ((Frame & 1) == 1)
                    FluxPlay("SilkWake", pos, BehindProjectiles, 4, 200 + Frame)?.SetRotation(vRot).SetScale(0.46f);
                Thread(fluxPrev, pos, 26f, 0);
                Pin(pos, 0.74f, vRot);
                fluxPrev = pos;
                if (Frame == 10) fluxMain?.StopRoot();
            }
            else if (Frame <= 20)
            {
                int local = Frame - 10;
                Vector2 bot = Focus + new Vector2(0f, 148f);
                Vector2 top = Focus - new Vector2(0f, 148f);
                float vRot = -PI * 0.5f;
                if (local == 1)
                {
                    Array.Clear(Projectile.localNPCImmunity);
                    fluxPrev = bot;
                    fluxAux = FluxPlay("Thread", bot, FrontProjectiles, 10, 11)?.SetRotation(vRot).SetScale(0.48f);
                }
                Vector2 pos = L(bot, top, local / 10f);
                fluxAux?.SetPosition(pos).SetRotation(vRot);
                if ((local & 1) == 1)
                    FluxPlay("SilkWake", pos, BehindProjectiles, 4, 300 + local)?.SetRotation(vRot).SetScale(0.46f);
                Thread(fluxPrev, pos, 26f, 1);
                Pin(pos, 0.74f, vRot, 1);
                fluxPrev = pos;
                if (local == 10) fluxAux?.StopRoot();
            }
        }
    }

    // -------------------------------------------------------------------------
    // 31 萤石杖 Fluorite Staff (Slot 30, Magic, has Alt) — Arsenal.js type 2
    // Alternating high/low arcing fluorite wisp + Stardust trail -> stops on hit/arrival & shatters into Geode AoE.
    // Alt (双星晶爆): twin counter-curving wisps converging & shattering into a larger Geode at Focus.
    // -------------------------------------------------------------------------
    void FluxFluoriteStaff()
    {
        if (!reprise)
        {
            if (Frame == 1)
            {
                fluxStopped = false;
                fluxBurstFrame = 0;
                fluxSteps = Math.Clamp((int)Round(reach / 19f), 7, 20);
                fluxPrev = Origin;
                fluxMain = FluxPlay("Wisp", fluxRelease, FrontProjectiles, 10, 1)?.SetRotation(angle).SetScale(0.46f);
            }

            if (!fluxStopped && Frame <= fluxSteps)
            {
                float u = Sat(Frame / (float)fluxSteps);
                float arcH = Min(76f, reach * 0.21f) * turn;
                Vector2 pos = L(Origin, Focus, u) + N * (arcH * Sin(u * PI));
                float flow = (pos - fluxPrev).LengthSquared() > 0.25f ? (pos - fluxPrev).ToRotation() : angle;
                Vector2 visible = Flight(pos, arcH);
                fluxMain?.SetPosition(visible).SetRotation(flow);
                FluxPlay("Stardust", visible, BehindProjectiles, 4, 100 + Frame)?.SetRotation(flow).SetScale(0.44f);

                Thread(fluxPrev, pos, 26f, 0);
                Pin(pos, 0.80f, flow);
                fluxPrev = pos;

                if (Frame == fluxSteps)
                    TriggerWispGeode(pos, flow, 0.46f);
            }

            if (fluxBurstFrame > 0 && Frame - fluxBurstFrame is >= 1 and <= 2)
                Ring(fluxBurstPos, 36f, 48f, 1, 8);
        }
        else
        {
            // Alt (双星晶爆): two counter-curving wisps converging at Focus
            if (Frame == 1)
            {
                fluxStopped = false;
                fluxBurstFrame = 0;
                fluxSteps = Math.Clamp((int)Round(reach / 19f), 7, 18);
                fluxPrev = Origin;
                fluxPrev2 = Origin;
                fluxMain = FluxPlay("Wisp", fluxRelease, FrontProjectiles, 10, 11)?.SetRotation(angle).SetScale(0.42f);
                fluxAux = FluxPlay("Wisp", fluxRelease, FrontProjectiles, 10, 12)?.SetRotation(angle).SetScale(0.42f);
            }

            if (!fluxStopped && Frame <= fluxSteps)
            {
                float u = Sat(Frame / (float)fluxSteps);
                float arcH = Min(84f, reach * 0.24f);
                Vector2 p1 = L(Origin, Focus, u) + N * (arcH * Sin(u * PI));
                Vector2 p2 = L(Origin, Focus, u) - N * (arcH * Sin(u * PI));
                float f1 = (p1 - fluxPrev).LengthSquared() > 0.25f ? (p1 - fluxPrev).ToRotation() : angle;
                float f2 = (p2 - fluxPrev2).LengthSquared() > 0.25f ? (p2 - fluxPrev2).ToRotation() : angle;

                Vector2 upper = Flight(p1, arcH), lower = Flight(p2, -arcH);
                fluxMain?.SetPosition(upper).SetRotation(f1);
                fluxAux?.SetPosition(lower).SetRotation(f2);
                FluxPlay("Stardust", upper, BehindProjectiles, 4, 200 + Frame)?.SetRotation(f1).SetScale(0.38f);
                FluxPlay("Stardust", lower, BehindProjectiles, 4, 300 + Frame)?.SetRotation(f2).SetScale(0.38f);

                Thread(fluxPrev, p1, 24f, 0);
                Thread(fluxPrev2, p2, 24f, 1);
                Pin(p1, 0.72f, f1);
                Pin(p2, 0.72f, f2, 1);
                fluxPrev = p1;
                fluxPrev2 = p2;

                if (Frame == fluxSteps)
                {
                    fluxAux?.StopRoot();
                    TriggerWispGeode(Focus, angle, 0.54f);
                }
            }

            if (fluxBurstFrame > 0 && Frame - fluxBurstFrame is >= 1 and <= 3)
                Ring(fluxBurstPos, 46f, 56f, 1, 10);
        }
    }

    void TriggerWispGeode(Vector2 point, float rot, float scale)
    {
        fluxMain?.StopRoot();
        fluxAux?.StopRoot();
        fluxStopped = true;
        fluxBurstPos = point;
        fluxBurstFrame = Frame;
        FluxPlay("Geode", point, FrontPlayers, 14, 520 + Frame)
            ?.SetRotation(rot).SetScale(new Vector3(scale, scale * turn, 1f));
    }

    // -------------------------------------------------------------------------
    // 34 燧火铳 Flint Blunderbuss (Slot 33, Ranged) — Extra.js type 4
    // True 5-way independently swept pellet spread matching Blunder's 5 fire lines.
    // 3rd beat boosts reach & damage (+24%). Cinder spawns ONLY on real enemy hit.
    // -------------------------------------------------------------------------
    void FluxFlintBlunderbuss()
    {
        float rBlast = beat == 2
            ? Math.Clamp(reach * 1.24f, 280f, 540f)
            : Math.Clamp(reach * 1.12f, 240f, 480f);
        float sc = rBlast / 800f;

        if (Frame == 1)
        {
            Vector2 travel = At(rBlast) - fluxRelease;
            fluxMain = FluxPlay("Blunder", fluxRelease, FrontPlayers, 10, 1)
                ?.SetRotation(travel.ToRotation()).SetScale(new Vector3(travel.Length() / 800f, sc, 1));
        }

        if (Frame <= 7)
        {
            for (int j = 0; j < 5; j++)
            {
                int endTick = blunderEndTicks[j];
                if (Frame > endTick) continue;
                float a = angle + blunderSpread[j];
                Vector2 dir = Ray(a);
                float u0 = (Frame - 1f) / endTick;
                float u1 = Frame / (float)endTick;
                Vector2 p0 = Origin + dir * (rBlast * u0);
                Vector2 p1 = Origin + dir * (rBlast * u1);
                Thread(p0, p1, j == 0 ? 18f : 14f, j == 0 ? 1 : 0);
                if (j == 0) Pin(p1, 0.72f, a, 1);
            }
        }
    }

    // -------------------------------------------------------------------------
    // Real NPC Contact Callbacks (pixel-exact impact point `at`)
    // -------------------------------------------------------------------------
    void OnFluxHit(NPC target, Vector2 at)
    {
        if (!IsFluxSlot(Slot)) return;
        int salt = 500 + target.whoAmI * 13 + Frame;
        switch (Slot)
        {
            case 5: // Briar Bow: stop arrow immediately and burst Thickets once
                if (!fluxStopped)
                {
                    fluxMain?.StopRoot();
                    fluxStopped = true;
                    FluxPlay("Thickets", at, FrontPlayers, 14, salt)?.SetRotation(angle).SetScale(0.44f);
                }
                break;

            case 8: // Copper Dirks: directional copper clink on every cut target
                FluxPlay("Clink", at, FrontPlayers, 14, salt)
                    ?.SetRotation(angle).SetScale(new Vector3(0.46f, 0.46f * turn, 1f));
                break;

            case 12: // Shale Mallet: single heavy rock-shatter burst per smash
                if (!fluxBurstDone)
                {
                    fluxBurstDone = true;
                    FluxPlay("Shale", at, FrontPlayers, 14, salt)?.SetRotation(angle).SetScale(0.50f);
                }
                break;

            case 14: // Tidepearl Staff: splash & bounce once on first hit; splash on bounced hit
                if (fluxBouncePhase == 0)
                    TriggerPearlSplashAndBounce(at, target);
                else if (fluxBouncePhase == 1 && target.whoAmI != fluxBounceHitNpc)
                {
                    fluxMain?.StopRoot();
                    fluxBouncePhase = 2;
                    fluxBurstPos = at;
                    fluxBurstFrame = Frame;
                    FluxPlay("Spray", at, FrontPlayers, 14, salt)?.SetRotation(angle).SetScale(0.38f);
                }
                break;

            case 18: // Bramble Grimoire: pierces cleanly; tip Rosette blooms at endpoint
                break;

            case 20: // Rime Glaive: directional frost chip (flips on return pass)
                FluxPlay("Frostchip", at, FrontPlayers, 14, salt)
                    ?.SetRotation(angle + (Frame > 12 ? PI : 0f)).SetScale(0.45f);
                break;

            case 21: // Silkthread Crossbow: primary stops & attaches Lace snare to NPC; alt snaps Lace on contact
                if (!reprise)
                {
                    if (!fluxSnared)
                    {
                        fluxMain?.StopRoot();
                        fluxStopped = true;
                        fluxSnared = true;
                        fluxSnareNpc = target.whoAmI;
                        fluxSnareStart = Frame;
                        fluxBurstPos = target.Center;
                        fluxAux = FluxPlay("Lace", target.Center, FrontPlayers, 14, salt)
                            ?.SetRotation(angle).SetScale(0.46f).AttachToNPC(target);
                    }
                }
                else
                {
                    FluxPlay("Lace", target.Center, FrontPlayers, 14, salt)
                        ?.SetRotation(PI * 0.5f).SetScale(0.42f).AttachToNPC(target);
                }
                break;

            case 30: // Fluorite Staff: stop wisp(s) immediately and shatter Geode AoE once
                if (!fluxStopped)
                    TriggerWispGeode(at, angle, reprise ? 0.54f : 0.46f);
                break;

            case 33: // Flint Blunderbuss: ember burst on real hit only
                FluxPlay("Cinder", at, FrontPlayers, 14, salt)
                    ?.SetRotation(angle).SetScale(beat == 2 ? 0.56f : 0.44f);
                break;
        }
    }

    void StopFluxEffects()
    {
        fluxMain?.StopRoot();
        fluxAux?.StopRoot();
        fluxMain = fluxAux = null;
    }
}
