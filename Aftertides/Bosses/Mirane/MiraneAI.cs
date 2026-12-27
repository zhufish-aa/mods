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

internal enum MiraneState : byte
{
    Intro = 0,
    Recovery = 1,
    PhaseTransition = 2,
    // Phase 0: 潮汐司钟 (100% -> 60%)
    MeridianFlash = 3,
    UndertowSurge = 4,
    AstrolabeRay = 5,
    AbyssalJavelins = 6,
    // Phase 1: 裂海女皇 (60% -> 20%)
    MirrorDuet = 7,
    PendulumCataclysm = 8,
    AbyssalLaserSweep = 9,
    ShatteredFirmament = 10,
    // Phase 2: 终焉十二响 (20% -> 0%)
    TwelveTolls = 11,
    Exhausted = 12
}

/// <summary>
/// Calamity Infernum / Wrath of the Gods caliber reactive Boss AI for Mirane, the Returning Sea (LastTide, Index 19).
/// Features 4 dramatic acts, crisp telegraph -> execution -> recovery pacing, zero obscure micro-puzzles,
/// full server-authoritative multiplayer sync, and UE5 cinematic spectacle via AbyssalCinema.
/// </summary>
public abstract partial class TideLord
{
    MiraneState miraneState = MiraneState.Intro;
    MiraneState miraneLastAttack = MiraneState.Intro;
    int miraneTick;
    int miraneSub;
    int miraneDeath = -1;
    bool miraneLoot;
    int miraneHudStage = -1;
    int miraneComboIndex;

    // Synchronized world anchors for telegraphs, dashes, phantom duet, and Phase 2 arena ring.
    Vector2 miraneDashFrom, miraneDashTo, miraneArena, miranePhantom;
    bool miranePhantomLive;
    bool miraneArenaLive;
    bool miraneExhausted;
    int miraneSide = 1;

    internal int MiranePhase => Phase;
    internal bool MiraneDying => miraneDeath >= 0;
    internal int MiraneDeathAge => miraneDeath;
    internal bool MiraneDeathFreeze => miraneDeath is >= 0 and < 36;
    internal bool MiraneGone => escaping != 0;
    internal static bool MiraneAccent(int tick, int phase) => false;

    void WriteMirane(BinaryWriter w)
    {
        w.Write((byte)miraneState);
        w.Write((short)Math.Clamp(miraneTick, -100, 30000));
        w.Write((byte)Math.Clamp(miraneSub, 0, 255));
        w.Write((short)Math.Clamp(miraneDeath, -1, 300));
        w.Write((sbyte)miraneSide);
        w.Write(miranePhantomLive);
        w.Write(miraneArenaLive);
        w.Write(miraneExhausted);
        w.WriteVector2(miraneDashFrom);
        w.WriteVector2(miraneDashTo);
        w.WriteVector2(miraneArena);
        w.WriteVector2(miranePhantom);
    }

    void ReadMirane(BinaryReader r)
    {
        byte st = r.ReadByte();
        int mt = r.ReadInt16();
        int sub = r.ReadByte();
        int dth = r.ReadInt16();
        int side = r.ReadSByte();
        bool ph = r.ReadBoolean(), ar = r.ReadBoolean(), ex = r.ReadBoolean();
        Vector2 df = r.ReadVector2(), dt = r.ReadVector2(), ac = r.ReadVector2(), pp = r.ReadVector2();
        if (Authority || st > (byte)MiraneState.Exhausted || !float.IsFinite(df.X + df.Y + dt.X + dt.Y + ac.X + ac.Y + pp.X + pp.Y))
            return;
        miraneState = (MiraneState)st;
        miraneTick = mt;
        miraneSub = sub;
        miraneDeath = dth;
        miraneSide = side >= 0 ? 1 : -1;
        miranePhantomLive = ph;
        miraneArenaLive = ar;
        miraneExhausted = ex;
        miraneDashFrom = df;
        miraneDashTo = dt;
        miraneArena = ac;
        miranePhantom = pp;
    }

    public override void ModifyIncomingHit(ref NPC.HitModifiers modifiers)
    {
        if (HasStorm) modifiers.FinalDamage *= Storm.Exposure;
        else if (Index == 19 && miraneExhausted)
            modifiers.FinalDamage *= 1.35f;
        else if (Index == 18 && syzygyRested)
            modifiers.FinalDamage *= 1.25f;
    }

    public override bool CheckDead()
    {
        if (HasStorm) { Storm.Cancel(); return true; }
        if (Index == 14) return RubyCourtCheckDead();
        if (Index == 15) return NoctilucaCheckDead();
        if (Index == 16) return MeridianCheckDead();
        if (Index == 17) return OssuaryCheckDead();
        if (Index == 18) return HandleSyzygyCheckDead();
        if (Index != 19 || miraneLoot) return true;
        if (miraneDeath < 0)
        {
            miraneDeath = 0;
            miraneExhausted = false;
            miranePhantomLive = false;
            miraneArenaLive = false;
            miraneDashFrom = C;
            Mark = C;
            NPC.velocity = Vector2.Zero;
            contact = dash = false;
            NPC.dontTakeDamage = true;
            ClearMiraneProjectiles(true);
            if (Authority) NPC.netUpdate = true;
            if (SurgeFragments.Observe)
            {
                MiraneSfx("Cathedral", C, 0.78f, -0.05f);
                AbyssalCinema.TriggerImpactFrame(3, true);
                AbyssalCinema.TriggerFlash(0.65f, new Color(255, 236, 175));
                AbyssalCinema.TriggerZoomPulse(0.055f);
                AbyssalCinema.Punch(C, -Vector2.UnitY, 14f, 24);
                AbyssalCinema.SpawnShockwave(C, 30f, 1100f, 44, AbyssalCinema.DawnGold);
            }
        }
        NPC.life = 1;
        return false;
    }

    void MiraneDeathTick()
    {
        MiraneMusic(-1);
        contact = dash = false;
        Bill = default;
        NPC.timeLeft = 720;
        NPC.dontTakeDamage = true;
        NPC.velocity *= 0.88f;
        NPC.rotation *= 0.90f;
        miraneDeath++;

        if (SurgeFragments.Observe)
        {
            AbyssalCinema.RequestDim(0.28f * (1f - Unit(miraneDeath / 150f)));
            if (miraneDeath == 36)
            {
                MiraneSfx("Dawn", C, 0.74f);
                AbyssalCinema.TriggerFlash(0.42f, new Color(255, 224, 152));
                AbyssalCinema.SpawnShockwave(C, 20f, 920f, 52, AbyssalCinema.DawnGold);
            }
            if (miraneDeath is >= 36 and <= 155 && (miraneDeath % 3) == 0)
            {
                Vector2 offset = new(Main.rand.NextFloat(-140f, 140f), Main.rand.NextFloat(-110f, 110f));
                AbyssalCinema.BurstSparks(NPC.whoAmI * 997 + miraneDeath, C + offset, new Vector2(0, -3.5f), AbyssalCinema.DawnGold, 4, 5.2f, 44, 14f);
            }
            if (!Main.dedServ) Lighting.AddLight(C, new Vector3(1.1f, 0.92f, 0.58f) * (1f - Unit((miraneDeath - 110) / 60f)));
        }

        NPC.Opacity = 1f - EaseInOutQuint((miraneDeath - 108) / 58f);
        if (miraneDeath >= 172 && Authority)
        {
            miraneLoot = true;
            NPC.life = 0;
            NPC.checkDead();
            NPC.netUpdate = true;
        }
    }

    int MiraneDamage(float mult = 1f)
        => Math.Max(12, (int)(D.Contact * 0.45f * mult * (Main.masterMode ? 0.57f : Expert ? 0.69f : 1f)));

    void MiraneSfx(string name, Vector2 at, float vol = 0.52f, float pitch = 0f)
    {
        if (Main.dedServ || Main.gameMenu) return;
        SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Horology/" + name)
        {
            Volume = vol,
            Pitch = pitch,
            MaxInstances = 3,
            SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest
        }, at);
    }

    void MiraneMusic(int stage)
    {
        if (Main.dedServ || lastMusicStage == stage) return;
        string track = stage switch
        {
            < 0 => "Music/ZeroHush",
            0 => Expert ? "Music/LastTide_Ice" : "Music/LastTide",
            1 => "Music/LastTide_2",
            _ => "Music/LastTide_4"
        };
        int slot = MusicLoader.GetMusicSlot(Mod, track);
        if (slot > 0) Music = slot;
        lastMusicStage = stage;
    }

    void ClearMiraneProjectiles(bool shatterFx)
    {
        foreach (var p in Main.ActiveProjectiles)
        {
            if (p.ModProjectile is (MiraneBeam or MiraneSpear or MiraneOrb or MiraneRift or Echo) && (int)p.ai[0] == NPC.whoAmI)
            {
                if (shatterFx && SurgeFragments.Observe && p.ModProjectile is not MiraneBeam)
                    AbyssalCinema.BurstSparks(p.identity, p.Center, Vector2.Zero, AbyssalCinema.SolarGold, 3, 5f, 18, 10f);
                if (Authority) p.Kill();
            }
        }
    }

    void EnterMiraneState(MiraneState next, int sub = 0)
    {
        miraneState = next;
        miraneTick = 0;
        miraneSub = sub;
        miranePhantomLive = false;
        miraneExhausted = next == MiraneState.Exhausted;
        if (next is not (MiraneState.Recovery or MiraneState.PhaseTransition or MiraneState.Intro or MiraneState.Exhausted))
            miraneLastAttack = next;
        if (Authority) NPC.netUpdate = true;
    }

    MiraneBeam SpawnBeam(Vector2 origin, float angle, float sweep, float len, float width, int warn, int active, int fade, MiraneBeamKind kind, int paletteId, bool attachBoss = false, float dmgMult = 1.08f)
    {
        if (!Authority) return null;
        int id = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, Vector2.Zero, ModContent.ProjectileType<MiraneBeam>(),
            MiraneDamage(dmgMult), 0f, -1, NPC.whoAmI, (int)kind, paletteId);
        if ((uint)id < Main.maxProjectiles && Main.projectile[id].ModProjectile is MiraneBeam b)
        {
            b.Prime(origin, angle, sweep, len, width, warn, active, fade, attachBoss);
            return b;
        }
        return null;
    }

    void SpawnOrb(Vector2 pos, Vector2 vel, MiraneOrbKind kind, float param = 0f, float dmgMult = 0.88f)
    {
        if (!Authority) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<MiraneOrb>(),
            MiraneDamage(dmgMult), 0f, -1, NPC.whoAmI, (int)kind, param);
    }

    void SpawnSpear(Vector2 origin, Vector2 hoverOffset, int lockTicks, float speed, float dmgMult = 1.0f)
    {
        if (!Authority) return;
        int id = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, Vector2.Zero, ModContent.ProjectileType<MiraneSpear>(),
            MiraneDamage(dmgMult), 0f, -1, NPC.whoAmI, lockTicks, speed);
        if ((uint)id < Main.maxProjectiles && Main.projectile[id].ModProjectile is MiraneSpear s)
            s.SetHover(hoverOffset);
    }

    void SpawnRift(Vector2 pos, float angle, int chargeTicks, float dmgMult = 0.96f)
    {
        if (!Authority) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, Vector2.Zero, ModContent.ProjectileType<MiraneRift>(),
            MiraneDamage(dmgMult), 0f, -1, NPC.whoAmI, angle, chargeTicks);
    }

    // ==================== MAIN REACTIVE TICK ====================

    void MiraneAI()
    {
        // Client-safe HUD phase banner (never misses on packet jitter!).
        if (!Main.dedServ && miraneHudStage != Phase)
        {
            if (miraneHudStage < 0 && Phase == 0)
            {
                TideHud.Announce(Index);
                SoundEngine.PlaySound(Soundboard.Overture, C);
            }
            else if (Phase > 0)
            {
                TideHud.Shift(Index, Phase);
            }
            miraneHudStage = Phase;
        }

        // Check Phase Transitions (60% HP -> Phase 1; 20% HP -> Phase 2) on Authority.
        if (Authority && miraneState != MiraneState.Intro && miraneState != MiraneState.PhaseTransition)
        {
            float hp = NPC.life / (float)Math.Max(1, NPC.lifeMax);
            if (Phase == 0 && hp <= Threshold(19, 0))
            {
                NPC.ai[1] = 1f;
                ClearMiraneProjectiles(true);
                EnterMiraneState(MiraneState.PhaseTransition, 1);
            }
            else if (Phase == 1 && hp <= Threshold(19, 1))
            {
                NPC.ai[1] = 2f;
                ClearMiraneProjectiles(true);
                EnterMiraneState(MiraneState.PhaseTransition, 2);
            }
        }

        // Music handoff synchronized cleanly with dramatic moments.
        if (miraneState == MiraneState.Intro && miraneTick < 90) MiraneMusic(-1);
        else if (miraneState == MiraneState.PhaseTransition && miraneTick < 92) MiraneMusic(-1);
        else MiraneMusic(Phase);

        NPC.defense = miraneExhausted ? 30 : Phase == 2 ? 62 : 80;
        NPC.dontTakeDamage = miraneState == MiraneState.Intro || miraneState == MiraneState.PhaseTransition;
        NPC.spriteDirection = -1;

        // Soft Phase 2 Celestial Arena Boundary (gives dramatic Calamity arena pressure without cheap insta-kill).
        if (miraneArenaLive)
        {
            const float arenaR = 950f;
            foreach (var pl in Main.ActivePlayers)
            {
                if (pl.dead || pl.ghost) continue;
                Vector2 diff = pl.Center - miraneArena;
                float dist = diff.Length();
                if (dist > arenaR && dist < 2400f)
                {
                    Vector2 pull = -diff / dist;
                    float pullPower = MathHelper.Clamp((dist - arenaR) * 0.045f, 0.6f, 6.5f);
                    pl.velocity += pull * pullPower;
                }
            }
        }

        MiraneState prevState = miraneState;
        switch (miraneState)
        {
            case MiraneState.Intro: RunIntro(); break;
            case MiraneState.PhaseTransition: RunPhaseTransition(); break;
            case MiraneState.Recovery: RunRecovery(); break;
            case MiraneState.MeridianFlash: RunMeridianFlash(); break;
            case MiraneState.UndertowSurge: RunUndertowSurge(); break;
            case MiraneState.AstrolabeRay: RunAstrolabeRay(); break;
            case MiraneState.AbyssalJavelins: RunAbyssalJavelins(); break;
            case MiraneState.MirrorDuet: RunMirrorDuet(); break;
            case MiraneState.PendulumCataclysm: RunPendulumCataclysm(); break;
            case MiraneState.AbyssalLaserSweep: RunAbyssalLaserSweep(); break;
            case MiraneState.ShatteredFirmament: RunShatteredFirmament(); break;
            case MiraneState.TwelveTolls: RunTwelveTolls(); break;
            case MiraneState.Exhausted: RunExhausted(); break;
        }

        if (miraneState == prevState) miraneTick++;
        NPC.ai[0]++;
        NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.008f, -0.22f, 0.22f), 0.14f);

        if (Authority && (miraneTick % 45 == 0)) NPC.netUpdate = true;

        if (!Main.dedServ)
        {
            Vector3 glow = Phase switch
            {
                0 => new Vector3(0.45f, 0.78f, 1.05f),
                1 => new Vector3(0.68f, 0.66f, 1.12f),
                _ => new Vector3(1.12f, 0.76f, 0.44f)
            };
            Lighting.AddLight(C, glow * (0.65f + 0.35f * Glass.Flash));
        }
    }

    // ==================== ACT 0: INTRO (150 ticks / 2.5s) ====================

    void RunIntro()
    {
        if (miraneTick == 0)
        {
            NPC.Opacity = 0.01f;
            Mark = P + X(0, -240f);
            NPC.Center = Mark;
            NPC.velocity = Vector2.Zero;
            if (SurgeFragments.Observe)
            {
                MiraneSfx("Star", C, 0.55f, -0.18f);
                AbyssalCinema.SpawnFlare(C, 220f, 0f, 24, AbyssalCinema.SolarGold);
            }
        }

        AbyssalCinema.RequestDim(0.44f * Sin(PI * Unit(miraneTick / 135f)));
        Move(P + X(0, -240f + 16f * Sin(miraneTick * 0.05f)), 10f, 0.08f);
        NPC.Opacity = EaseOutExpo(miraneTick / 90f);

        if (SurgeFragments.Observe && miraneTick < 90 && (miraneTick % 3) == 0)
        {
            Vector2 from = C + U(Main.rand.NextFloat(Tau)) * Main.rand.NextFloat(160f, 340f);
            AbyssalCinema.BurstSparks(miraneTick * 37, from, (C - from).SafeNormalize(Vector2.Zero) * 7f, AbyssalCinema.AbyssalAzure, 2, 3f, 22, 11f);
        }

        if (miraneTick == 90 && SurgeFragments.Observe)
        {
            MiraneSfx("Cathedral", C, 0.74f, 0.05f);
            AbyssalCinema.TriggerFlash(0.48f, new Color(180, 232, 255));
            AbyssalCinema.TriggerZoomPulse(0.036f);
            AbyssalCinema.Punch(C, -Vector2.UnitY, 10f, 18);
            AbyssalCinema.SpawnShockwave(C, 28f, 680f, 36, AbyssalCinema.AbyssalAzure);
            AbyssalCinema.BurstSparks(19001, C, Vector2.Zero, AbyssalCinema.SolarGold, 22, 11f, 34, 15f);
        }

        if (miraneTick >= 135 && Authority)
        {
            NPC.Opacity = 1f;
            EnterMiraneState(MiraneState.MeridianFlash, 0);
        }
    }

    // ==================== PHASE TRANSITION (130 ticks / 2.15s) ====================

    void RunPhaseTransition()
    {
        bool toFinal = Phase >= 2;
        NPC.Opacity = 1f;
        Move(P + X(0, -210f), 16f, 0.12f);

        if (miraneTick == 0 && SurgeFragments.Observe)
        {
            MiraneSfx("Harp", C, 0.62f, -0.22f);
            AbyssalCinema.SpawnShockwave(C, 260f, 24f, 40, AbyssalCinema.SolarGold, false);
        }

        if (miraneTick < 92)
        {
            float u = miraneTick / 92f;
            AbyssalCinema.RequestDim(0.58f * EaseInCubic(u));
            if (SurgeFragments.Observe && (miraneTick % 2) == 0)
            {
                Vector2 rim = C + U(Main.rand.NextFloat(Tau)) * MathHelper.Lerp(420f, 90f, u);
                AbyssalCinema.BurstSparks(miraneTick * 71, rim, (C - rim).SafeNormalize(Vector2.Zero) * 11f, toFinal ? AbyssalCinema.CrimsonToll : AbyssalCinema.SolarGold, 3, 4f, 18, 12f);
            }
            if (miraneTick == 70 && !Main.dedServ)
                MiraneSfx("Latch", C, 0.60f, -0.15f);
        }
        else if (miraneTick == 92)
        {
            if (toFinal)
            {
                miraneArena = P;
                miraneArenaLive = true;
                if (Authority) NPC.netUpdate = true;
            }
            if (SurgeFragments.Observe)
            {
                MiraneSfx("Cathedral", C, 0.85f, toFinal ? -0.12f : 0f);
                AbyssalCinema.TriggerImpactFrame(3, true);
                AbyssalCinema.TriggerFlash(0.72f, toFinal ? new Color(255, 196, 154) : new Color(186, 224, 255));
                AbyssalCinema.TriggerZoomPulse(0.055f);
                AbyssalCinema.Punch(C, -Vector2.UnitY, 15f, 24);
                AbyssalCinema.SpawnShockwave(C, 32f, 1080f, 44, toFinal ? AbyssalCinema.CrimsonToll : AbyssalCinema.SolarGold);
                AbyssalCinema.BurstSparks(19002 + Phase, C, Vector2.Zero, toFinal ? AbyssalCinema.CrimsonToll : AbyssalCinema.SolarGold, 32, 14f, 38, 16f);
            }
        }

        if (miraneTick >= 130 && Authority)
        {
            if (toFinal) EnterMiraneState(MiraneState.TwelveTolls, 0);
            else EnterMiraneState(MiraneState.MirrorDuet, 0);
        }
    }

    // ==================== RECOVERY & REACTIVE NEXT-ATTACK PICKER ====================

    void RunRecovery()
    {
        // Crisp endgame tempo: short breathers, zero sluggish dead air!
        int restTime = Phase == 0 ? (Expert ? 22 : 28) : (Expert ? 16 : 22);
        // Anti-kite Mirror Blink if player fled far away during recovery!
        if (miraneTick == 8 && Delta.LengthSquared() > 1350f * 1350f)
        {
            Vector2 dest = P + X((V.X >= 0 ? 1 : -1) * 340f, -190f);
            if (!Main.dedServ)
            {
                AbyssalCinema.SpawnFlare(C, 150f, 0f, 12, AbyssalCinema.SolarGold);
                AbyssalCinema.SpawnFlare(dest, 180f, 0f, 14, AbyssalCinema.AbyssalAzure);
                MiraneSfx("Glass", dest, 0.45f, 0.25f);
            }
            NPC.Center = dest;
            NPC.velocity = Vector2.Zero;
            if (Authority) NPC.netUpdate = true;
        }

        // Hover gently within practical melee & ranged reach.
        Vector2 hover = P + X(miraneSide * 220f, -175f + 22f * Sin(miraneTick * 0.08f));
        Move(hover, 14f, 0.10f);

        if (miraneTick >= restTime && Authority)
        {
            miraneSide = -miraneSide;
            EnterMiraneState(PickNextAttack(), 0);
        }
    }

    MiraneState PickNextAttack()
    {
        if (Phase >= 2) return MiraneState.TwelveTolls;

        float dist = Delta.Length();
        miraneComboIndex++;

        if (Phase == 0)
        {
            // Reactive pool: far -> Flash/Javelins; close -> Astrolabe/Undertow; never repeat back-to-back!
            MiraneState preferred = dist > 620f
                ? ((miraneComboIndex & 1) == 0 ? MiraneState.MeridianFlash : MiraneState.AbyssalJavelins)
                : (miraneComboIndex % 4) switch
                {
                    0 => MiraneState.MeridianFlash,
                    1 => MiraneState.UndertowSurge,
                    2 => MiraneState.AstrolabeRay,
                    _ => MiraneState.AbyssalJavelins
                };
            if (preferred == miraneLastAttack)
                preferred = preferred == MiraneState.MeridianFlash ? MiraneState.AstrolabeRay : MiraneState.MeridianFlash;
            return preferred;
        }
        else
        {
            // Phase 1 high-intensity reactive rotation.
            MiraneState preferred = dist > 680f
                ? ((miraneComboIndex & 1) == 0 ? MiraneState.ShatteredFirmament : MiraneState.MirrorDuet)
                : (miraneComboIndex % 4) switch
                {
                    0 => MiraneState.MirrorDuet,
                    1 => MiraneState.PendulumCataclysm,
                    2 => MiraneState.AbyssalLaserSweep,
                    _ => MiraneState.ShatteredFirmament
                };
            if (preferred == miraneLastAttack)
                preferred = preferred == MiraneState.AbyssalLaserSweep ? MiraneState.ShatteredFirmament : MiraneState.AbyssalLaserSweep;
            return preferred;
        }
    }

    // ==================== PHASE 0 ATTACK 1: MERIDIAN FLASH (3-Chain Mirror Dash) ====================

    void RunMeridianFlash()
    {
        const int warn = 28;
        const int dashLen = 18;
        const int cool = 12;
        const int seg = warn + dashLen + cool;
        int totalDashes = 3;

        int idx = miraneTick / seg;
        int local = miraneTick % seg;

        if (idx >= totalDashes)
        {
            if (Authority) EnterMiraneState(MiraneState.Recovery);
            return;
        }

        if (local == 0)
        {
            // Mirror-blink to flanking side; 3rd dash flips direction to read player momentum!
            int s = ((idx + (miraneSide > 0 ? 0 : 1)) & 1) == 0 ? 1 : -1;
            Vector2 flank = idx == 2
                ? P + X(-s * 440f, -220f)
                : P + X(s * 460f, idx == 0 ? -120f : 115f);
            Vector2 aimTarget = P + Vector2.Clamp(V * (idx == 2 ? 13f : 9f), X(-180f, -120f), X(180f, 120f));
            Vector2 dir = To(aimTarget - flank);

            if (SurgeFragments.Observe)
            {
                AbyssalCinema.SpawnFlare(C, 150f, 0f, 12, AbyssalCinema.AbyssalAzure);
                AbyssalCinema.SpawnFlare(flank, 200f, dir.ToRotation(), 16, AbyssalCinema.SolarGold);
                MiraneSfx("Star", flank, 0.52f, -0.1f + 0.14f * idx);
            }
            NPC.Center = flank;
            NPC.velocity = Vector2.Zero;
            miraneDashFrom = flank;
            miraneDashTo = flank + dir * 1020f;
            Mark = miraneDashTo;
            if (Authority) NPC.netUpdate = true;
        }
        else if (local < warn)
        {
            NPC.velocity = Vector2.Zero;
            if (local == warn - 8 && !Main.dedServ)
                MiraneSfx("Latch", C, 0.45f, 0.1f * idx);
        }
        else if (local < warn + dashLen)
        {
            float u = (local - warn + 1) / (float)dashLen;
            Vector2 next = Vector2.Lerp(miraneDashFrom, miraneDashTo, EaseOutExpo(u * 1.05f));
            NPC.velocity = next - C;
            Run();

            Vector2 dir = To(miraneDashTo - miraneDashFrom);
            if (local == warn && SurgeFragments.Observe)
            {
                MiraneSfx("Wind", C, 0.65f, 0.08f * idx);
                AbyssalCinema.Punch(C, dir, 8.5f, 12);
                AbyssalCinema.SpawnSlash((miraneDashFrom + miraneDashTo) * 0.5f, 185f, dir.ToRotation(), 22, idx == 2 ? AbyssalCinema.SolarGold : AbyssalCinema.AbyssalAzure, false);
                AbyssalCinema.SpawnShockwave(miraneDashFrom, 18f, 220f, 18, AbyssalCinema.AbyssalAzure, false);
            }

            // Dense cascading perpendicular star-comet scars along the entire dash path (12 comets per dash)!
            if (Authority && (local - warn) % 3 == 1)
            {
                Vector2 perp = new(-dir.Y, dir.X);
                for (int k = -1; k <= 1; k += 2)
                    SpawnOrb(C, perp * (k * 14.5f), MiraneOrbKind.FrostSpike, idx, 0.86f);
            }
            // Final dash erupts with a 12-star celestial ring at dash finish!
            if (Authority && idx == 2 && local == warn + dashLen - 1)
            {
                for (int j = 0; j < 12; j++)
                {
                    float a = dir.ToRotation() + j * (Tau / 12f);
                    SpawnOrb(C, U(a) * 12.5f, MiraneOrbKind.StarShard, (j & 1) == 0 ? 1f : -1f, 0.86f);
                }
            }
        }
        else
        {
            Coast(0.76f);
        }
    }

    // ==================== PHASE 0 ATTACK 2: UNDERTOW SURGE (3 Interlocking Star-Comet Curtains + Cross Volleys) ====================

    void RunUndertowSurge()
    {
        if (miraneTick == 0)
        {
            Mark = P;
            if (!Main.dedServ) MiraneSfx("Sand", C, 0.55f);
        }

        Vector2 perch = P + X(miraneSide * 500f, -45f + 50f * Sin(miraneTick * 0.06f));
        Move(perch, 20f, 0.16f);

        // 3 rapid staggered star-comet curtains (42+ blazing comets) + diagonal golden sky comets!
        if (miraneTick is 24 or 66 or 108)
        {
            int waveIdx = (miraneTick - 24) / 42;
            int gapSlot = waveIdx switch { 0 => -2, 1 => 2, _ => 0 };
            Vector2 wallOrigin = C;
            float dirX = -miraneSide;

            if (SurgeFragments.Observe)
            {
                MiraneSfx("Pendulum", C, 0.60f, waveIdx * 0.12f);
                AbyssalCinema.SpawnShockwave(C, 22f, 320f, 22, AbyssalCinema.AbyssalAzure);
                AbyssalCinema.Punch(C, X(dirX, 0), 6.5f, 10);
            }

            if (Authority)
            {
                for (int k = -7; k <= 7; k++)
                {
                    // Clean weaving corridor while filling the sky with crisp glowing star-comets!
                    if (k == gapSlot || k == gapSlot + 1) continue;
                    Vector2 pos = new(wallOrigin.X, P.Y + k * 62f);
                    float spd = (Expert ? 13.8f : 12.2f) + 1.4f * Cos(k * 0.55f + waveIdx);
                    SpawnOrb(pos, X(dirX * spd, Sin(k * 0.35f) * 1.4f), MiraneOrbKind.WaveCrest, k, 0.90f);
                }
                // Diagonal golden star-comets streaking down from the upper sky (Fuxi-style cross weave!)
                for (int m = -3; m <= 3; m++)
                {
                    Vector2 skyOrigin = P + X(m * 165f + dirX * -240f, -440f);
                    Vector2 vel = To(X(dirX * 0.55f, 1f)) * (Expert ? 15.5f : 13.5f);
                    SpawnOrb(skyOrigin, vel, MiraneOrbKind.StarShard, 1f, 0.85f);
                }
            }
        }

        if (miraneTick >= 148 && Authority)
            EnterMiraneState(MiraneState.Recovery);
    }

    // ==================== PHASE 0 ATTACK 3: ASTROLABE RAY (6-Prism Star Cage + Counter-Rotating Star Rings) ====================

    void RunAstrolabeRay()
    {
        if (miraneTick == 0)
        {
            Mark = P;
            if (Authority) NPC.netUpdate = true;
            if (SurgeFragments.Observe)
            {
                MiraneSfx("Harp", Mark, 0.58f);
                AbyssalCinema.SpawnShockwave(Mark, 24f, 460f, 26, AbyssalCinema.SolarGold);
            }
        }

        Move(Mark + X(280f * Cos(miraneTick * 0.035f), -260f), 18f, 0.14f);
        AbyssalCinema.RequestDim(0.32f * Sin(PI * Unit(miraneTick / 138f)));

        if (miraneTick == 10)
        {
            const float ringR = 450f;
            float baseRot = miraneSide > 0 ? 0f : PI / 6f;
            for (int i = 0; i < 6; i++)
            {
                float a = baseRot + i * Tau / 6f;
                Vector2 prism = Mark + U(a) * ringR;
                Vector2 next = Mark + U(baseRot + ((i + 2) % 6) * Tau / 6f) * ringR;
                float rayAngle = (next - prism).ToRotation();
                SpawnBeam(prism, rayAngle, miraneSide * 0.28f, 1140f, 38f, 40, 58, 18, MiraneBeamKind.AstrolabeRay, (i & 1) == 0 ? 0 : 1, false, 1.08f);
            }
        }

        // Fire 2 dense counter-rotating star-comet bursts from the 6 Astrolabe prism vertices while beams sweep!
        if (Authority && miraneTick is 52 or 84)
        {
            int wave = miraneTick == 52 ? 0 : 1;
            const float ringR = 450f;
            float baseRot = (miraneSide > 0 ? 0f : PI / 6f) + wave * 0.25f;
            for (int i = 0; i < 6; i++)
            {
                float a = baseRot + i * Tau / 6f;
                Vector2 prism = Mark + U(a) * ringR;
                Vector2 inward = To(Mark - prism);
                for (int s = -1; s <= 1; s++)
                    SpawnOrb(prism, inward.RotatedBy(s * 0.34f) * (Expert ? 12.2f : 10.6f), MiraneOrbKind.StarShard, wave == 0 ? 1f : -1f, 0.86f);
            }
        }

        if (miraneTick == 50 && !Main.dedServ)
        {
            MiraneSfx("Midnight", Mark, 0.58f, 0.1f);
            AbyssalCinema.Punch(Mark, -Vector2.UnitY, 7f, 12);
        }

        if (miraneTick >= 132 && Authority)
            EnterMiraneState(MiraneState.Recovery);
    }

    // ==================== PHASE 0 ATTACK 4: ABYSSAL JAVELINS (Dual 7-Spear Salvos + 16-Star Nova) ====================

    void RunAbyssalJavelins()
    {
        Move(P + X(-miraneSide * 300f, -215f + 28f * Sin(miraneTick * 0.06f)), 18f, 0.14f);

        // Two rapid 7-javelin fan salvos (14 ornate UE5_TidalSpears!) framing the arena!
        if (miraneTick is 6 or 13 or 20 or 27 or 34 or 41 or 48)
        {
            int idx = (miraneTick - 6) / 7;
            float fanAngle = -PI * 0.5f + (idx - 3) * 0.34f;
            Vector2 offset = U(fanAngle) * 165f;
            SpawnSpear(C + offset, offset, Expert ? 24 : 28, Expert ? 34f : 30f, 1.02f);
            if (!Main.dedServ) MiraneSfx("Tick", C + offset, 0.44f, -0.25f + idx * 0.09f);
        }
        // Mid-salvo 16-star celestial ring burst!
        if (Authority && miraneTick == 56)
        {
            for (int j = 0; j < 16; j++)
            {
                float a = j * (Tau / 16f) + 0.12f;
                SpawnOrb(C, U(a) * (Expert ? 13.5f : 11.8f), MiraneOrbKind.StarShard, (j & 1) == 0 ? 1f : -1f, 0.86f);
            }
        }
        if (miraneTick is 64 or 71 or 78 or 85 or 92)
        {
            int idx = (miraneTick - 64) / 7;
            float fanAngle = -PI * 0.5f + (2 - idx) * 0.40f;
            Vector2 offset = U(fanAngle) * 185f;
            SpawnSpear(C + offset, offset, Expert ? 22 : 26, Expert ? 35f : 31f, 1.02f);
            if (!Main.dedServ) MiraneSfx("Tick", C + offset, 0.44f, 0.05f + idx * 0.08f);
        }

        if (miraneTick >= 122 && Authority)
            EnterMiraneState(MiraneState.Recovery);
    }

    // ==================== PHASE 1 ATTACK 1: MIRROR DUET (Dimensional X-Cuts + 24-Star Cross Spirals) ====================

    void RunMirrorDuet()
    {
        const int warn = 26;
        const int dashLen = 17;
        const int seg = warn + dashLen + 11;
        int totalPairs = 3;

        int idx = miraneTick / seg;
        int local = miraneTick % seg;

        if (idx >= totalPairs)
        {
            miranePhantomLive = false;
            if (Authority) EnterMiraneState(MiraneState.Recovery);
            return;
        }

        miranePhantomLive = true;

        if (local == 0)
        {
            int s = ((idx + (miraneSide > 0 ? 0 : 1)) & 1) == 0 ? 1 : -1;
            Vector2 realStart = P + X(s * 480f, -185f + 90f * (idx % 2));
            Vector2 phantomStart = P + X(-s * 480f, 185f - 90f * (idx % 2));
            Vector2 aim = P + Vector2.Clamp(V * 10f, X(-150f, -100f), X(150f, 100f));

            NPC.Center = realStart;
            NPC.velocity = Vector2.Zero;
            miraneDashFrom = realStart;
            miraneDashTo = realStart + To(aim - realStart) * 1050f;
            miranePhantom = phantomStart;
            Mark = aim;

            if (SurgeFragments.Observe)
            {
                MiraneSfx("Star", realStart, 0.52f, 0.05f * idx);
                AbyssalCinema.SpawnFlare(realStart, 180f, (aim - realStart).ToRotation(), 14, AbyssalCinema.AbyssalAzure);
                AbyssalCinema.SpawnFlare(phantomStart, 180f, (aim - phantomStart).ToRotation(), 14, AbyssalCinema.SolarGold);
            }
            if (Authority) NPC.netUpdate = true;
        }
        else if (local < warn)
        {
            NPC.velocity = Vector2.Zero;
        }
        else if (local < warn + dashLen)
        {
            float u = (local - warn + 1) / (float)dashLen;
            Vector2 next = Vector2.Lerp(miraneDashFrom, miraneDashTo, EaseOutExpo(u * 1.05f));
            NPC.velocity = next - C;
            Run();

            Vector2 phDir = To(Mark - miranePhantom);
            miranePhantom += phDir * 32f;

            if (local == warn)
            {
                Vector2 dir = To(miraneDashTo - miraneDashFrom);
                if (SurgeFragments.Observe)
                {
                    MiraneSfx("Wind", C, 0.66f, 0.12f);
                    AbyssalCinema.Punch(C, dir, 8.5f, 12);
                    // Clean razor-sharp intersecting Dimensional X-Cuts (azure + gold light slashes, ZERO awkward oval blobs!)
                    AbyssalCinema.SpawnSlash(Mark, 220f, dir.ToRotation(), 22, AbyssalCinema.AbyssalAzure, false);
                    AbyssalCinema.SpawnSlash(Mark, 220f, phDir.ToRotation(), 22, AbyssalCinema.SolarGold, true);
                }
                if (Authority)
                {
                    // Dense double 10-star counter-spiral burst at every cross intersection + 5-lance golden fan!
                    for (int j = 0; j < 10; j++)
                    {
                        float a = dir.ToRotation() + j * (Tau / 10f);
                        SpawnOrb(Mark, U(a) * (Expert ? 14.5f : 12.6f), MiraneOrbKind.StarShard, 1f, 0.88f);
                        SpawnOrb(Mark, U(a + Tau / 20f) * (Expert ? 10.5f : 9.2f), MiraneOrbKind.WaveCrest, -1f, 0.86f);
                    }
                    for (int k = -2; k <= 2; k++)
                        SpawnOrb(miranePhantom, phDir.RotatedBy(k * 0.24f) * 16.5f, MiraneOrbKind.CrescentBlade, 1f, 0.90f);
                }
            }
        }
        else
        {
            Coast(0.75f);
        }
    }

    // ==================== PHASE 1 ATTACK 2: SOLAR JUDGMENT FAN (Fuxi-Grade Blazing Sun + 5 God-Beams + Star Rain!) ====================

    void RunPendulumCataclysm()
    {
        if (miraneTick == 0)
        {
            Mark = P + X(0, -350f); // High celestial sun position at top of screen!
            if (Authority) NPC.netUpdate = true;
            if (!Main.dedServ) MiraneSfx("Harp", Mark, 0.62f, -0.15f);
        }

        Move(Mark + X(miraneSide * 380f, 110f + 35f * Sin(miraneTick * 0.06f)), 22f, 0.16f);
        AbyssalCinema.RequestDim(0.34f * Sin(PI * Unit(miraneTick / 225f)));

        // WAVE 1 (tick 10): 5 simultaneous blazing golden God-Beams fanning downward from the Celestial Sun!
        if (miraneTick == 10)
        {
            const int rays = 5;
            for (int i = 0; i < rays; i++)
            {
                float fan = (i - 2) * 0.44f;
                SpawnBeam(Mark, PI * 0.5f + fan, miraneSide * 0.36f, 1550f, 44f, 38, 66, 20, MiraneBeamKind.AstrolabeRay, 1, false, 1.12f);
            }
        }

        // WAVE 2 (tick 94): Counter-sweeping 5 golden God-Beams with overlapping razor-thin warning threads while Wave 1 fades!
        if (miraneTick == 94)
        {
            const int rays = 5;
            for (int i = 0; i < rays; i++)
            {
                float fan = (i - 2) * 0.44f + 0.22f;
                SpawnBeam(Mark, PI * 0.5f + fan, -miraneSide * 0.38f, 1550f, 46f, 36, 70, 20, MiraneBeamKind.AstrolabeRay, 1, false, 1.14f);
            }
        }

        // Continuous Fuxi-grade cascading 4-point golden star-comet showers radiating from the Celestial Sun!
        if (Authority && miraneTick is >= 28 and <= 198 && (miraneTick % 16) == 12)
        {
            int wave = (miraneTick - 28) / 16;
            int stars = Expert ? 11 : 9;
            float offset = (wave & 1) == 0 ? 0f : 0.13f;
            for (int i = 0; i < stars; i++)
            {
                float a = PI * 0.12f + offset + i * (PI * 0.76f / (stars - 1));
                float spd = (Expert ? 14.5f : 12.6f) + (i % 2) * 2.2f;
                SpawnOrb(Mark + U(a) * 85f, U(a) * spd, MiraneOrbKind.StarShard, 1f, 0.88f);
            }
        }

        if (miraneTick >= 224 && Authority)
            EnterMiraneState(MiraneState.Recovery);
    }

    // ==================== PHASE 1 ATTACK 3: TWIN ABYSSAL LASER SWEEP (Opposing Dual Mega-Cannons + Star Rings!) ====================

    void RunAbyssalLaserSweep()
    {
        if (miraneTick == 0)
        {
            Mark = P + X(0, -250f);
            if (Authority) NPC.netUpdate = true;
            if (!Main.dedServ) MiraneSfx("Star", Mark, 0.62f, -0.2f);
        }

        Move(Mark + X(0, 14f * Sin(miraneTick * 0.05f)), 24f, 0.20f);
        AbyssalCinema.RequestDim(0.42f * Sin(PI * Unit(miraneTick / 215f)));

        if (miraneTick == 14)
        {
            float aim = (P - C).ToRotation();
            float startAngle = aim - miraneSide * 1.15f;
            float sweep = miraneSide * 3.25f; // Majestic ~186 degree twin opposing orbital sweep!
            SpawnBeam(C, startAngle, sweep, 1900f, 92f, 46, 130, 24, MiraneBeamKind.MegaSweep, 0, true, 1.18f);
            SpawnBeam(C, startAngle + PI, sweep, 1900f, 86f, 46, 130, 24, MiraneBeamKind.MegaSweep, 1, true, 1.18f);
        }

        // Dense rhythmic 14-star expanding rings pulsing from Mirane + rising golden embers during the twin sweep!
        if (Authority && miraneTick is >= 58 and <= 186 && (miraneTick % 26) == 6)
        {
            int burst = (miraneTick - 58) / 26;
            int count = Expert ? 16 : 12;
            float rotOff = burst * 0.24f;
            for (int j = 0; j < count; j++)
            {
                float a = rotOff + j * (Tau / count);
                SpawnOrb(C, U(a) * (Expert ? 12.8f : 11.2f), MiraneOrbKind.StarShard, (j & 1) == 0 ? 1f : -1f, 0.86f);
            }
        }
        if (Authority && miraneTick is >= 48 and <= 188 && (miraneTick % 10) == 0)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                float xOff = s * Main.rand.NextFloat(140f, 700f);
                SpawnOrb(new Vector2(P.X + xOff, P.Y + 420f), new Vector2(s * 0.6f, -4.8f), MiraneOrbKind.InversePetal, miraneTick * 0.2f, 0.82f);
            }
        }

        if (miraneTick >= 214 && Authority)
            EnterMiraneState(MiraneState.Recovery);
    }

    // ==================== PHASE 1 ATTACK 4: SHATTERED FIRMAMENT (6 Dimensional Rifts + Star Cross Cage) ====================

    void RunShatteredFirmament()
    {
        Move(P + X(340f * Cos(miraneTick * 0.04f), -220f + 60f * Sin(miraneTick * 0.05f)), 19f, 0.15f);

        if (miraneTick is 8 or 24 or 40 or 56 or 72 or 88)
        {
            int idx = (miraneTick - 8) / 16;
            Vector2 lead = P + Vector2.Clamp(V * 14f, X(-240f, -150f), X(240f, 150f));
            Vector2 offset = U(idx * (Tau / 6f) + 0.35f) * 160f;
            float angle = (idx * 0.62f) + (miraneSide > 0 ? 0.25f : -0.25f);
            SpawnRift(lead + offset, angle, Expert ? 32 : 38, 0.98f);
        }

        // Accompany the rifts with two crisp 12-star bursts from Mirane!
        if (Authority && miraneTick is 32 or 78)
        {
            for (int j = 0; j < 12; j++)
            {
                float a = j * (Tau / 12f) + miraneTick * 0.02f;
                SpawnOrb(C, U(a) * 13.5f, MiraneOrbKind.CrescentBlade, (j & 1) == 0 ? 1f : -1f, 0.88f);
            }
        }

        if (miraneTick >= 136 && Authority)
            EnterMiraneState(MiraneState.Recovery);
    }

    // ==================== PHASE 2 FINALE: TWELVE TOLLS OF THE RETURNING SEA (3-Beam Tri-Clock + Dense Star Curtains!) ====================

    void RunTwelveTolls()
    {
        if (!miraneArenaLive)
        {
            miraneArena = P;
            miraneArenaLive = true;
        }
        Move(miraneArena, 20f, 0.15f);
        AbyssalCinema.RequestDim(0.38f);

        const int tollInterval = 46;
        int toll = miraneTick / tollInterval;
        int local = miraneTick % tollInterval;

        if (toll < 12)
        {
            if (local == 0)
            {
                float handAngle = -PI * 0.5f + toll * (Tau / 12f);
                if (SurgeFragments.Observe)
                {
                    MiraneSfx("Midnight", C, 0.64f, -0.18f + toll * 0.035f);
                    AbyssalCinema.SpawnShockwave(C, 24f, 520f, 22, (toll & 1) == 0 ? AbyssalCinema.SolarGold : AbyssalCinema.CrimsonToll, false);
                }

                // Every odd toll: 3-Way Rotating Tri-Clock Light-Swords (120° apart) + 12 outward star comets!
                if ((toll & 1) == 0)
                {
                    for (int b = 0; b < 3; b++)
                        SpawnBeam(C, handAngle + b * (Tau / 3f), Tau / 9f, 1120f, 48f, 26, 24, 14, MiraneBeamKind.ClockHand, b == 0 ? 1 : 2, true, 1.15f);
                    if (Authority)
                    {
                        for (int j = 0; j < 12; j++)
                        {
                            float a = handAngle + j * (Tau / 12f) + 0.14f;
                            SpawnOrb(C, U(a) * 13.5f, MiraneOrbKind.StarShard, 1f, 0.88f);
                        }
                    }
                }
                else
                {
                    // Every even toll: 18-star converging celestial storm + 4 spears from cardinal quadrants!
                    if (Authority)
                    {
                        int count = Expert ? 20 : 16;
                        for (int j = 0; j < count; j++)
                        {
                            if (j == 0 || j == count / 2) continue;
                            float a = handAngle + j * (Tau / count);
                            Vector2 rim = miraneArena + U(a) * 920f;
                            SpawnOrb(rim, -U(a) * (Expert ? 14.2f : 12.6f), MiraneOrbKind.StarShard, (j & 1) == 0 ? 1f : -1f, 0.90f);
                        }
                        for (int s = 0; s < 4; s++)
                        {
                            Vector2 off = U(handAngle + s * PI * 0.5f) * 210f;
                            SpawnSpear(C + off, off, 24, 33f, 1.0f);
                        }
                    }
                }
            }
        }
        else if (toll == 12 && local == 0)
        {
            // THE 12TH TOLL CLIMAX: Fuxi Blazing Celestial Sun Supernova + 24 outward star-comets!
            SpawnBeam(miraneArena, 0f, 0f, 960f, 64f, 64, 28, 30, MiraneBeamKind.NovaRing, 2, false, 1.25f);
            if (Authority)
            {
                for (int j = 0; j < 24; j++)
                {
                    float a = j * (Tau / 24f);
                    SpawnOrb(miraneArena + U(a) * 120f, U(a) * 15f, MiraneOrbKind.StarShard, 1f, 0.90f);
                }
            }
            if (!Main.dedServ) MiraneSfx("Harp", C, 0.68f, -0.25f);
        }
        else if (miraneTick >= 12 * tollInterval + 126 && Authority)
        {
            EnterMiraneState(MiraneState.Exhausted);
        }
    }

    void RunExhausted()
    {
        miraneExhausted = true;
        // Mirane drifts gently downward, wings trembling, taking 1.35x bonus damage for 4 seconds!
        Move(miraneArena + X(0, 48f * Sin(miraneTick * 0.05f)), 6f, 0.06f);
        if (SurgeFragments.Observe && miraneTick % 12 == 0)
            AbyssalCinema.BurstSparks(miraneTick * 53, C, new Vector2(0, -1.5f), AbyssalCinema.SolarGold, 3, 3.5f, 26, 10f);

        if (miraneTick >= 240 && Authority)
        {
            miraneExhausted = false;
            // Loop back into a shorter intensified Twelve Tolls if somehow still alive!
            EnterMiraneState(MiraneState.TwelveTolls);
        }
    }
}
