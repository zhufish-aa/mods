using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal enum NoctilucaState : byte
{
    Intro = 0,
    PhaseShift = 1,
    UpwardRain = 2,       // Shape 1: Millennial Upward Rain (Updrop rising from deep sea -> burst into drifting Sakura Petals!)
    MoonbudChain = 3,     // Shape 2: Moonbud -> living LotusTendril pollination vine -> blooming Stamen + 5 StarSepal darts!
    CalyxSnap = 4,        // Shape 3: Twin giant cupped Sepals linked by LotusTendril snapping shut + Calyx burst!
    PetalVortex = 5,      // Shape 5: ChoirLotus twin counter-rotating phyllotaxis StarSepal vortices!
    OpalPrism = 6,        // Shape 4: WaterOpal caustic prism refracting 4 vivid flowing LotusTendril water-beams + upward rain!
    GrandBloom = 7        // Shape 6: Act III Finale — 5 rotating Opal prism beams + rhythmic Upward Rain + sector Moonbud blooms!
}

/// <summary>
/// Tier-16 Deep-Sea Bioluminescent Botanical AI for Boss 16 (Noctiluca / 夜光莲).
/// Built around Inverted Upward Rain + Living Bud Pollination Lifecycle using exclusively Boss 16's
/// native botanical grayscale masks + LotusTendril & CausticLotus via TideFX shaders.
/// </summary>
public abstract partial class TideLord
{
    NoctilucaState noctilucaState = NoctilucaState.Intro;
    int noctilucaTick;
    int noctilucaCycle;
    int noctilucaSide = 1;
    int noctilucaDeath = -1;
    bool noctilucaLoot;

    internal bool NoctilucaGone => escaping != 0;
    internal bool NoctilucaDeathFreeze => noctilucaDeath >= 24;

    void WriteNoctiluca(BinaryWriter w)
    {
        w.Write((byte)noctilucaState);
        w.Write((short)Math.Clamp(noctilucaTick, -100, 30000));
        w.Write((byte)Math.Clamp(noctilucaCycle, 0, 255));
        w.Write((sbyte)noctilucaSide);
        w.Write((short)Math.Clamp(noctilucaDeath, -1, 300));
    }

    void ReadNoctiluca(BinaryReader r)
    {
        byte st = r.ReadByte();
        int tk = r.ReadInt16();
        int cy = r.ReadByte();
        int sd = r.ReadSByte();
        int dt = r.ReadInt16();
        if (Authority || st > (byte)NoctilucaState.GrandBloom) return;
        noctilucaState = (NoctilucaState)st;
        noctilucaTick = tk;
        noctilucaCycle = cy;
        noctilucaSide = sd >= 0 ? 1 : -1;
        noctilucaDeath = dt;
    }

    // ==================== LIFECYCLE & CLEANUP ====================

    bool NoctilucaCheckDead()
    {
        if (noctilucaLoot) return true;
        if (noctilucaDeath < 0)
        {
            noctilucaDeath = 0;
            NPC.life = 1;
            NPC.dontTakeDamage = true;
            NPC.velocity *= 0.2f;
            ClearNoctilucaProjectiles(true);
            if (SurgeFragments.Observe)
            {
                if (!Main.dedServ) SoundEngine.PlaySound(Soundboard.SeaGlass, C);
                if (!Glass.Quiet)
                    TideFX.Spray(91601, C - Main.screenPosition, new Vector2(0f, -3.5f), Sigil.Petal, NoctilucaPal.Sakura, 30, 7.6f, 36, 15f, -0.05f);
            }
            if (Authority) NPC.netUpdate = true;
        }
        return false;
    }

    void NoctilucaDeathTick()
    {
        noctilucaDeath++;
        NPC.dontTakeDamage = true;
        NPC.velocity *= 0.90f;
        contact = dash = false;

        if (SurgeFragments.Observe && !Glass.Quiet)
        {
            Vector2 sc = C - Main.screenPosition;
            if (noctilucaDeath % 6 == 0 && noctilucaDeath < 68)
            {
                float a = noctilucaDeath * 1.13f;
                TideFX.Spray(91610 + noctilucaDeath, sc + U(a) * 42f, new Vector2(Cos(a) * 2.5f, -4.5f),
                    Sigil.Petal, (noctilucaDeath & 1) == 0 ? NoctilucaPal.Sakura : NoctilucaPal.Jade, 7, 5.4f, 32, 13f, -0.06f);
            }
            if (noctilucaDeath == 68)
            {
                if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.72f, Pitch = 0.15f }, C);
                TideFX.Spray(91690, sc, new Vector2(0f, -5f), Sigil.Petal, NoctilucaPal.Sakura, 40, 8.8f, 44, 16f, -0.07f);
                TideFX.Spray(91691, sc, new Vector2(0f, -4f), Sigil.Petal, NoctilucaPal.Jade, 30, 7.4f, 40, 14f, -0.06f);
            }
        }

        NPC.Opacity = 1f - EaseInOutQuint((noctilucaDeath - 60) / 30f);
        if (noctilucaDeath >= 92 && Authority)
        {
            noctilucaLoot = true;
            NPC.life = 0;
            NPC.checkDead();
            NPC.netUpdate = true;
        }
    }

    void ClearNoctilucaProjectiles(bool petals = false)
    {
        foreach (var p in Main.ActiveProjectiles)
        {
            if (p.ModProjectile is (NoctilucaUpdrop or NoctilucaMoonbud or NoctilucaCalyxJaw or NoctilucaOpalBeam or NoctilucaPetalBlade or Echo)
                && (int)p.ai[0] == NPC.whoAmI)
            {
                if (petals && SurgeFragments.Observe && !Glass.Quiet && p.ModProjectile is (NoctilucaUpdrop or NoctilucaPetalBlade))
                    TideFX.Spray(p.identity, p.Center - Main.screenPosition, new Vector2(0f, -2.5f), Sigil.Petal, NoctilucaPal.Sakura, 3, 3.8f, 20, 10f, -0.04f);
                if (Authority) p.Kill();
            }
        }
    }

    int NoctilucaDamage(float mult = 1f)
        => Math.Max(26, (int)(D.Contact * 0.48f * mult * (Main.masterMode ? 0.57f : Expert ? 0.69f : 1f)));

    void EnterNoctilucaState(NoctilucaState next)
    {
        noctilucaState = next;
        noctilucaTick = 0;
        if (Authority) NPC.netUpdate = true;
    }

    // ==================== SPAWN HELPERS ====================

    void SpawnUpdrop(Vector2 start, Vector2 vel, int kind = 0, int paletteId = 0, float amp = 2.4f, float freq = 0.10f, float phase = 0f, int burstAt = 0)
    {
        if (!Authority) return;
        int dmg = NoctilucaDamage(0.90f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), start, vel,
            ModContent.ProjectileType<NoctilucaUpdrop>(), dmg, 0f, -1, NPC.whoAmI, kind, paletteId);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is NoctilucaUpdrop u)
            u.Prime(start, vel, amp, freq, phase, burstAt);
    }

    void SpawnMoonbudArch(Vector2 center, float spanX, float archY, int count, int side, int warn = 24, int ticksPerSeg = 10)
    {
        if (!Authority) return;
        int dmg = NoctilucaDamage(1.00f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), center, Vector2.Zero,
            ModContent.ProjectileType<NoctilucaMoonbud>(), dmg, 0f, -1, NPC.whoAmI);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is NoctilucaMoonbud mb)
            mb.PrimeArch(center, spanX, archY, count, side, warn, ticksPerSeg);
    }

    void SpawnCalyxJaw(Vector2 center, float span = 355f, float invert = 1f, int warn = 28, int snap = 20, int fade = 16)
    {
        if (!Authority) return;
        int dmg = NoctilucaDamage(1.04f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), center, Vector2.Zero,
            ModContent.ProjectileType<NoctilucaCalyxJaw>(), dmg, 0f, -1, NPC.whoAmI);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is NoctilucaCalyxJaw cj)
            cj.Prime(center, span, invert, warn, snap, fade);
    }

    void SpawnOpalBeam(Vector2 origin, float angle, float sweep, float len = 1280f, float wid = 44f, int warn = 32, int active = 96, int fade = 20, bool followBoss = true)
    {
        if (!Authority) return;
        int dmg = NoctilucaDamage(1.10f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, Vector2.Zero,
            ModContent.ProjectileType<NoctilucaOpalBeam>(), dmg, 0f, -1, NPC.whoAmI);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is NoctilucaOpalBeam ob)
            ob.Prime(origin, angle, sweep, len, wid, warn, active, fade, followBoss);
    }

    void SpawnStarSepal(Vector2 start, Vector2 vel, float curl, int paletteId, int bloomDelay = 14)
    {
        if (!Authority) return;
        int dmg = NoctilucaDamage(0.90f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), start, vel,
            ModContent.ProjectileType<NoctilucaPetalBlade>(), dmg, 0f, -1, NPC.whoAmI, 0, paletteId);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is NoctilucaPetalBlade pb)
            pb.PrimeStarSepal(start, vel, curl, bloomDelay);
    }

    // ==================== MAIN ENTRY ====================

    void NoctilucaAI()
    {
        if (Tick == 0 && Phase == 0 && noctilucaState == NoctilucaState.Intro && noctilucaTick == 0)
        {
            Mark = P + X(0, -220f);
            NPC.Opacity = 0.04f;
            if (!Main.dedServ)
            {
                TideHud.Announce(Index);
                SoundEngine.PlaySound(Soundboard.Overture, C);
            }
            if (Authority) NPC.netUpdate = true;
        }

        // Phase transitions at 65% (Act II) and 30% (Act III)
        if (Authority && noctilucaState != NoctilucaState.Intro && noctilucaState != NoctilucaState.PhaseShift)
        {
            float hp = NPC.life / (float)Math.Max(1, NPC.lifeMax);
            if (Phase == 0 && hp <= Threshold(15, 0))
            {
                NPC.ai[1] = 1f;
                noctilucaCycle = 0;
                ClearNoctilucaProjectiles(true);
                EnterNoctilucaState(NoctilucaState.PhaseShift);
            }
            else if (Phase == 1 && hp <= Threshold(15, 1))
            {
                NPC.ai[1] = 2f;
                noctilucaCycle = 0;
                ClearNoctilucaProjectiles(true);
                EnterNoctilucaState(NoctilucaState.PhaseShift);
            }
        }

        if (!Main.dedServ && lastMusicStage != Phase)
        {
            int next = MusicLoader.GetMusicSlot(Mod, Songbook.Key(Index, Phase));
            if (next > 0) Music = next;
            lastMusicStage = Phase;
        }

        NPC.defense = D.Armor;
        NPC.dontTakeDamage = noctilucaState == NoctilucaState.Intro || noctilucaState == NoctilucaState.PhaseShift;
        NPC.spriteDirection = C.X < P.X ? 1 : -1;

        NoctilucaState prev = noctilucaState;
        switch (noctilucaState)
        {
            case NoctilucaState.Intro: RunNoctilucaIntro(); break;
            case NoctilucaState.PhaseShift: RunNoctilucaPhaseShift(); break;
            case NoctilucaState.UpwardRain: RunUpwardRain(); break;
            case NoctilucaState.MoonbudChain: RunMoonbudChain(); break;
            case NoctilucaState.CalyxSnap: RunCalyxSnap(); break;
            case NoctilucaState.PetalVortex: RunPetalVortex(); break;
            case NoctilucaState.OpalPrism: RunOpalPrism(); break;
            case NoctilucaState.GrandBloom: RunGrandBloom(); break;
        }

        if (noctilucaState == prev) noctilucaTick++;
        NPC.ai[0]++;
        NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.005f, -0.15f, 0.15f), 0.12f);

        if (Authority && noctilucaTick % 45 == 0) NPC.netUpdate = true;

        if (!Main.dedServ)
        {
            Vector3 light = Phase switch
            {
                0 => new Vector3(0.45f, 0.96f, 0.88f),
                1 => new Vector3(1.05f, 0.62f, 0.86f),
                _ => new Vector3(0.86f, 0.96f, 1.15f)
            };
            Lighting.AddLight(C, light);
        }
    }

    void PickNextNoctilucaAttack()
    {
        noctilucaSide = -noctilucaSide;
        NoctilucaState next;
        if (Phase == 0)
        {
            next = (noctilucaCycle % 4) switch
            {
                0 => NoctilucaState.UpwardRain,
                1 => NoctilucaState.MoonbudChain,
                2 => NoctilucaState.CalyxSnap,
                _ => NoctilucaState.PetalVortex
            };
        }
        else if (Phase == 1)
        {
            next = (noctilucaCycle % 4) switch
            {
                0 => NoctilucaState.OpalPrism,
                1 => NoctilucaState.MoonbudChain,
                2 => NoctilucaState.CalyxSnap,
                _ => NoctilucaState.UpwardRain
            };
        }
        else
        {
            next = (noctilucaCycle % 4) switch
            {
                0 => NoctilucaState.GrandBloom,
                1 => NoctilucaState.CalyxSnap,
                2 => NoctilucaState.PetalVortex,
                _ => NoctilucaState.OpalPrism
            };
        }
        noctilucaCycle++;
        EnterNoctilucaState(next);
    }

    // ==================== INTRO & PHASE SHIFT ====================

    void RunNoctilucaIntro()
    {
        NPC.Opacity = EaseOutExpo(noctilucaTick / 32f);
        Move(P + X(0, -220f), 17f, 0.14f);

        if (noctilucaTick == 18 && SurgeFragments.Observe && !Glass.Quiet)
            TideFX.Spray(16001, C - Main.screenPosition, new Vector2(0f, -3f), Sigil.Petal, NoctilucaPal.Sakura, 18, 6.2f, 26, 13f, -0.04f);

        if (noctilucaTick >= 36)
        {
            NPC.Opacity = 1f;
            PickNextNoctilucaAttack();
        }
    }

    void RunNoctilucaPhaseShift()
    {
        Move(P + X(0, -210f), 18f, 0.14f);
        NPC.Opacity = 1f;

        if (noctilucaTick == 1)
        {
            if (SurgeFragments.Observe)
            {
                if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.65f, Pitch = Phase >= 2 ? 0.25f : 0.05f }, C);
                if (!Glass.Quiet)
                {
                    TideFX.Spray(16100 + Phase, C - Main.screenPosition, new Vector2(0f, -3f), Sigil.Petal, NoctilucaPal.Sakura, 28, 8.2f, 30, 14f, -0.04f);
                    TideFX.Spray(16110 + Phase, C - Main.screenPosition, new Vector2(0f, -2f), Sigil.Petal, NoctilucaPal.Jade, 20, 6.8f, 28, 12f, -0.03f);
                }
            }
        }

        if (noctilucaTick >= 40)
            PickNextNoctilucaAttack();
    }

    // ==================== ATTACK 1: MILLENNIAL UPWARD RAIN ====================

    void RunUpwardRain()
    {
        float sway = Sin(noctilucaTick * 0.05f) * 180f * noctilucaSide;
        Move(P + X(sway, -225f), 15f, 0.10f);

        // Three rhythmic waves of glowing Updrop comets rising UPWARD from beneath the abyssal pier!
        if (noctilucaTick is 12 or 44 or 76)
        {
            int wave = noctilucaTick / 30;
            int halfCols = Phase >= 1 ? 5 : 4;
            float spacing = Phase >= 1 ? 112f : 128f;
            int safeLane = (wave % 2 == 0 ? 1 : -1) * noctilucaSide;
            float baseY = P.Y + 340f;

            for (int k = -halfCols; k <= halfCols; k++)
            {
                if (k == safeLane) continue; // Crisp readable rising channel!
                float x = P.X + k * spacing + Sin(wave * 1.4f + k) * 26f;
                float y = baseY + Abs(k) * 22f;
                bool mother = ((Math.Abs(k) + wave) % 3 == 0);
                float vy = -(9.4f + (Math.Abs(k) % 3) * 1.15f + Phase * 0.8f);
                float vx = -k * 0.35f + noctilucaSide * 0.85f;
                SpawnUpdrop(new Vector2(x, y), new Vector2(vx, vy),
                    kind: mother ? 1 : 0,
                    paletteId: mother ? 1 : ((k & 1) == 0 ? 0 : 2),
                    amp: 2.2f, freq: 0.10f, phase: k * 0.7f,
                    burstAt: mother ? 52 : 0);
            }
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item85 with { Volume = 0.45f, Pitch = 0.12f }, P + X(0, 180f));
        }

        if (noctilucaTick >= 114) PickNextNoctilucaAttack();
    }

    // ==================== ATTACK 2: MOONBUD CHAIN POLLINATION ====================

    void RunMoonbudChain()
    {
        float sweepX = MathHelper.Lerp(-280f * noctilucaSide, 280f * noctilucaSide, EaseInOutQuint(Unit(noctilucaTick / 100f)));
        Move(P + X(sweepX, -225f), 16.5f, 0.11f);

        if (noctilucaTick == 10)
        {
            int buds = Phase >= 1 ? 7 : 5;
            SpawnMoonbudArch(P + X(0, -85f), 640f, 155f, buds, noctilucaSide, warn: 22, ticksPerSeg: Phase >= 1 ? 9 : 10);
        }

        if (noctilucaTick == 58)
        {
            int buds2 = Phase >= 1 ? 6 : 5;
            SpawnMoonbudArch(P + X(noctilucaSide * 40f, -40f), 580f, -125f, buds2, -noctilucaSide, warn: 20, ticksPerSeg: 9);
        }

        int dur = Phase >= 1 ? 124 : 112;
        if (noctilucaTick >= dur) PickNextNoctilucaAttack();
    }

    // ==================== ATTACK 3: VENUS CALYX SNAP ====================

    void RunCalyxSnap()
    {
        bool second = noctilucaTick >= 54;
        Move(P + X((second ? -noctilucaSide : noctilucaSide) * 290f, -185f), 17f, 0.12f);

        if (noctilucaTick == 10)
            SpawnCalyxJaw(P + X(Math.Clamp(V.X * 14f, -120f, 120f), -20f), span: 355f, invert: 1f, warn: 28, snap: 20, fade: 15);

        if (noctilucaTick == 56)
            SpawnCalyxJaw(P + X(Math.Clamp(V.X * 14f, -120f, 120f), -25f), span: 345f, invert: Phase >= 1 ? -1f : 1f, warn: 26, snap: 18, fade: 15);

        // Act 2+: weave a small rising Updrop fan right between the two calyx snaps!
        if (Phase >= 1 && noctilucaTick == 36)
        {
            for (int k = -2; k <= 2; k++)
            {
                if (k == 0) continue;
                SpawnUpdrop(P + X(k * 135f, 320f), new Vector2(-k * 0.6f, -10.8f), kind: 0, paletteId: 0, amp: 2.0f, freq: 0.11f, phase: k);
            }
        }

        if (noctilucaTick >= 108) PickNextNoctilucaAttack();
    }

    // ==================== ATTACK 4: PHYLLOTAXIS PETAL VORTEX ====================

    void RunPetalVortex()
    {
        Move(P + X(noctilucaSide * 190f, -205f), 15.5f, 0.11f);

        // Twin counter-rotating spirals of veined StarSepal crystal petal blades (Jade CW + Sakura CCW)!
        if (noctilucaTick >= 14 && noctilucaTick <= 94 && (noctilucaTick - 14) % 16 == 0)
        {
            int wave = (noctilucaTick - 14) / 16;
            int count = Phase >= 2 ? 10 : 8;
            float baseAng = wave * 0.42f * noctilucaSide;
            bool sakura = (wave & 1) == 1;
            float curl = (sakura ? -0.015f : 0.015f) * noctilucaSide;

            for (int i = 0; i < count; i++)
            {
                float a = baseAng + i * Tau / count;
                Vector2 dir = U(a);
                SpawnStarSepal(C + dir * 36f, dir * (10.5f + Phase * 0.9f), curl, sakura ? 1 : 0, bloomDelay: 14);
            }
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.46f, Pitch = sakura ? 0.28f : 0.08f }, C);
        }

        if (noctilucaTick >= 116) PickNextNoctilucaAttack();
    }

    // ==================== ATTACK 5: WATER-OPAL CAUSTIC PRISM ====================

    void RunOpalPrism()
    {
        Move(P + X(0, -210f), 14f, 0.10f);

        if (noctilucaTick == 10)
        {
            const int rays = 4;
            float baseAng = (P - C).ToRotation() + PI / rays;
            float sweep = 1.18f * noctilucaSide;
            for (int i = 0; i < rays; i++)
                SpawnOpalBeam(C, baseAng + i * Tau / rays, sweep, len: 1280f, wid: 44f, warn: 32, active: 96, fade: 20, followBoss: true);
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.56f, Pitch = 0.22f }, C);
        }

        // Gentle upward glowing rain rising through the rotating prism quadrants!
        if (noctilucaTick is 52 or 88)
        {
            int w = noctilucaTick / 40;
            for (int k = -3; k <= 3; k++)
            {
                if (k == 0) continue;
                SpawnUpdrop(P + X(k * 155f, 340f), new Vector2(0f, -9.8f), kind: (Math.Abs(k) == 2 ? 1 : 0),
                    paletteId: (k & 1) == 0 ? 0 : 1, amp: 2.0f, freq: 0.10f, phase: k + w, burstAt: Math.Abs(k) == 2 ? 50 : 0);
            }
        }

        if (noctilucaTick >= 148) PickNextNoctilucaAttack();
    }

    // ==================== ATTACK 6 (ACT III FINALE): MILLENNIAL ABYSSAL FULL BLOOM ====================

    void RunGrandBloom()
    {
        Move(P + X(0, -205f), 13.5f, 0.10f);

        if (noctilucaTick == 10)
        {
            // 5 rotating five-fold lotus symmetry Water-Opal caustic prism beams!
            const int rays = 5;
            float baseAng = -PI * 0.5f + 0.31f;
            float sweep = 1.65f * noctilucaSide;
            for (int i = 0; i < rays; i++)
                SpawnOpalBeam(C, baseAng + i * Tau / rays, sweep, len: 1320f, wid: 46f, warn: 34, active: 132, fade: 22, followBoss: true);
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.62f, Pitch = 0.15f }, C);
        }

        // Rhythmic Millennial Upward Rain waves surging from the abyssal trench during the Full Bloom!
        if (noctilucaTick is 50 or 92 or 134)
        {
            int w = noctilucaTick / 40;
            for (int k = -4; k <= 4; k++)
            {
                if (k == 0 || k == noctilucaSide) continue;
                bool mother = (Math.Abs(k) == 3);
                SpawnUpdrop(P + X(k * 136f, 345f), new Vector2(-k * 0.25f, -10.2f),
                    kind: mother ? 1 : 0, paletteId: mother ? 1 : ((k & 1) == 0 ? 0 : 2),
                    amp: 2.3f, freq: 0.11f, phase: k + w, burstAt: mother ? 50 : 0);
            }
        }

        // Mid-finale lotus petal burst from the radiant Water-Opal heart!
        if (noctilucaTick is 72 or 118)
        {
            bool sak = noctilucaTick == 118;
            for (int i = 0; i < 10; i++)
            {
                float a = i * Tau / 10f + (sak ? 0.31f : 0f);
                SpawnStarSepal(C + U(a) * 40f, U(a) * 11.4f, sak ? -0.012f : 0.012f, sak ? 1 : 0, bloomDelay: 12);
            }
        }

        if (noctilucaTick >= 194) PickNextNoctilucaAttack();
    }
}
