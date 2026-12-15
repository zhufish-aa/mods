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

internal enum SyzygyState : byte
{
    Intro = 0,
    PhaseTransition = 1,
    Recovery = 2,
    // Act I: Syzygy Divergence (100% -> 65%)
    TwinCurrent = 3,
    SolarSundial = 4,
    LunarTide = 5,
    TaijiLeap = 6,
    // Act II: Eclipse Harmony (65% -> 25%)
    EclipseChords = 7,
    DualAstrolabe = 8,
    SpringTide = 9,
    MeridianKoi = 10,
    // Act III: Totality Corona (25% -> 0%)
    TotalityCorona = 11,
    EclipseRest = 12
}

/// <summary>
/// Full-scale, composed, architectural 3-Act Solar-Lunar AI for Boss 19 (Syzygy, the Twin Current / 日月洄游).
/// High endgame impact, massive 72px-112px cathedral beams, 340px twin spirit koi, and crystal-clear
/// geometric/boomerang rhythms — ZERO chaotic spam soup and ZERO tiny/weak visuals.
/// </summary>
public abstract partial class TideLord
{
    SyzygyState syzygyState;
    SyzygyState syzygyLastAttack = SyzygyState.TaijiLeap;
    int syzygyTick;
    int syzygySub;
    int syzygySide = 1;
    int syzygyCombo;
    int syzygyDeath = -1;
    bool syzygyLoot;
    bool syzygyRested;
    bool syzygyTwinLive;
    Vector2 syzygySolPos, syzygyLunaPos;
    float syzygySolRot, syzygyLunaRot;
    Vector2 syzygyAnchorA, syzygyAnchorB;

    internal bool SyzygyGone => escaping != 0;
    internal bool SyzygyDying => syzygyDeath >= 0;
    internal bool SyzygyDeathFreeze => syzygyDeath >= 28;
    internal bool SyzygyVulnerable => syzygyRested;

    void WriteSyzygy(BinaryWriter w)
    {
        w.Write((byte)syzygyState);
        w.Write((short)Math.Clamp(syzygyTick, -100, 30000));
        w.Write((byte)Math.Clamp(syzygySub, 0, 255));
        w.Write((short)Math.Clamp(syzygyDeath, -1, 300));
        w.Write((sbyte)syzygySide);
        w.Write(syzygyTwinLive);
        w.Write(syzygyRested);
        w.WriteVector2(syzygySolPos);
        w.WriteVector2(syzygyLunaPos);
        w.Write(syzygySolRot);
        w.Write(syzygyLunaRot);
        w.WriteVector2(syzygyAnchorA);
        w.WriteVector2(syzygyAnchorB);
    }

    void ReadSyzygy(BinaryReader r)
    {
        byte st = r.ReadByte();
        int tk = r.ReadInt16();
        int sub = r.ReadByte();
        int dth = r.ReadInt16();
        int side = r.ReadSByte();
        bool twin = r.ReadBoolean(), rest = r.ReadBoolean();
        Vector2 sp = r.ReadVector2(), lp = r.ReadVector2();
        float sr = r.ReadSingle(), lr = r.ReadSingle();
        Vector2 aa = r.ReadVector2(), ab = r.ReadVector2();
        if (Authority || st > (byte)SyzygyState.EclipseRest || !float.IsFinite(sp.X + sp.Y + lp.X + lp.Y + sr + lr + aa.X + aa.Y + ab.X + ab.Y))
            return;
        syzygyState = (SyzygyState)st;
        syzygyTick = tk;
        syzygySub = sub;
        syzygyDeath = dth;
        syzygySide = side >= 0 ? 1 : -1;
        syzygyTwinLive = twin;
        syzygyRested = rest;
        syzygySolPos = sp;
        syzygyLunaPos = lp;
        syzygySolRot = sr;
        syzygyLunaRot = lr;
        syzygyAnchorA = aa;
        syzygyAnchorB = ab;
    }

    bool HandleSyzygyCheckDead()
    {
        if (syzygyLoot) return true;
        if (syzygyDeath < 0)
        {
            syzygyDeath = 0;
            syzygyTwinLive = true;
            syzygySolPos = C;
            syzygyLunaPos = C;
            NPC.life = 1;
            NPC.dontTakeDamage = true;
            NPC.velocity *= 0.2f;
            ClearSyzygyProjectiles(true);
            if (SurgeFragments.Observe)
            {
                Aria("Union", C, 0.78f);
                AbyssalCinema.TriggerFlash(0.55f, new Color(255, 232, 168));
                AbyssalCinema.SpawnShockwave(C, 28f, 780f, 38, AbyssalCinema.SolarGold);
                AbyssalCinema.SpawnShockwave(C, 22f, 640f, 32, AbyssalCinema.AbyssalAzure, false);
            }
            if (Authority) NPC.netUpdate = true;
        }
        return false;
    }

    void SyzygyDeathTick()
    {
        syzygyDeath++;
        NPC.dontTakeDamage = true;
        NPC.velocity *= 0.90f;
        contact = dash = false;

        float u = Unit(syzygyDeath / 110f);
        float radius = 84f + 320f * EaseOutExpo(u);
        float theta = syzygyDeath * 0.068f;
        syzygyTwinLive = true;
        syzygySolPos = C + U(theta) * radius;
        syzygyLunaPos = C + U(theta + PI) * radius;
        syzygySolRot = theta + PI * 0.5f;
        syzygyLunaRot = theta + PI * 1.5f;

        if (SurgeFragments.Observe)
        {
            if (syzygyDeath % 4 == 0)
            {
                AbyssalCinema.BurstSparks(syzygyDeath * 19, syzygySolPos, new Vector2(0, -2.0f), AbyssalCinema.SolarGold, 3, 4.8f, 28, 15f);
                AbyssalCinema.BurstSparks(syzygyDeath * 23, syzygyLunaPos, new Vector2(0, -2.0f), AbyssalCinema.AbyssalAzure, 3, 4.8f, 28, 15f);
            }
            if (syzygyDeath == 78)
            {
                Aria("Swell", C, 0.75f);
                AbyssalCinema.TriggerFlash(0.60f, new Color(255, 242, 196));
                AbyssalCinema.SpawnShockwave(C, 36f, 1080f, 42, AbyssalCinema.DawnGold);
                AbyssalCinema.BurstSparks(7711, C, new Vector2(0, -2.5f), AbyssalCinema.SolarGold, 24, 11f, 38, 18f);
                AbyssalCinema.BurstSparks(7722, C, new Vector2(0, -2.5f), AbyssalCinema.AbyssalAzure, 24, 11f, 38, 18f);
            }
        }

        NPC.Opacity = 1f - EaseInOutQuint((syzygyDeath - 68) / 48f);
        if (syzygyDeath >= 120 && Authority)
        {
            syzygyLoot = true;
            NPC.life = 0;
            NPC.checkDead();
            NPC.netUpdate = true;
        }
    }

    int SyzygyDamage(float mult = 1f)
        => Math.Max(10, (int)(D.Contact * 0.44f * mult * (Main.masterMode ? 0.57f : Expert ? 0.69f : 1f)));

    void ClearSyzygyProjectiles(bool sparks)
    {
        foreach (var p in Main.ActiveProjectiles)
        {
            if (p.ModProjectile is (SyzygyBeam or SyzygyKoi or SyzygyStar or GreatCircle or Echo) && (int)p.ai[0] == NPC.whoAmI)
            {
                if (sparks && SurgeFragments.Observe && p.ModProjectile is not SyzygyBeam)
                    AbyssalCinema.BurstSparks(p.identity, p.Center, Vector2.Zero, AbyssalCinema.SolarGold, 2, 4.5f, 18, 12f);
                if (Authority) p.Kill();
            }
        }
    }

    void EnterSyzygyState(SyzygyState next, int sub = 0)
    {
        syzygyState = next;
        syzygyTick = 0;
        syzygySub = sub;
        syzygyTwinLive = false;
        syzygyRested = next == SyzygyState.EclipseRest;
        if (next is not (SyzygyState.Intro or SyzygyState.PhaseTransition or SyzygyState.Recovery or SyzygyState.EclipseRest))
            syzygyLastAttack = next;
        if (Authority) NPC.netUpdate = true;
    }

    SyzygyBeam SpawnSyzygyBeam(Vector2 origin, float angle, float sweep, float len, float width, int warn, int active, int fade, SyzygyBeamKind kind, int paletteId, bool attachBoss = false, float dmgMult = 1.06f)
    {
        if (!Authority) return null;
        int id = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, Vector2.Zero, ModContent.ProjectileType<SyzygyBeam>(),
            SyzygyDamage(dmgMult), 0f, -1, NPC.whoAmI, (int)kind, paletteId);
        if ((uint)id < Main.maxProjectiles && Main.projectile[id].ModProjectile is SyzygyBeam b)
        {
            b.Prime(origin, angle, sweep, len, width, warn, active, fade, attachBoss);
            return b;
        }
        return null;
    }

    void SpawnSyzygyKoi(Vector2 pos, Vector2 vel, SyzygyKoiKind kind, bool solar, Vector2 anchor, float curve = 0f, float dmgMult = 0.88f)
    {
        if (!Authority) return;
        int id = Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<SyzygyKoi>(),
            SyzygyDamage(dmgMult), 0f, -1, NPC.whoAmI, (int)kind, solar ? 1f : -1f);
        if ((uint)id < Main.maxProjectiles && Main.projectile[id].ModProjectile is SyzygyKoi k)
            k.Prime(anchor, curve);
    }

    void SpawnSyzygyStar(Vector2 pos, Vector2 vel, SyzygyStarKind kind, float param = 0f, float dmgMult = 0.86f)
    {
        if (!Authority) return;
        Projectile.NewProjectile(NPC.GetSource_FromAI(), pos, vel, ModContent.ProjectileType<SyzygyStar>(),
            SyzygyDamage(dmgMult), 0f, -1, NPC.whoAmI, (int)kind, param);
    }

    // ==================== MAIN ENTRY ====================

    void SyzygyAI()
    {
        if (Tick == 0 && Phase == 0 && syzygyState == SyzygyState.Intro && syzygyTick == 0)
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

        if (Authority && syzygyState != SyzygyState.Intro && syzygyState != SyzygyState.PhaseTransition)
        {
            float hp = NPC.life / (float)Math.Max(1, NPC.lifeMax);
            if (Phase == 0 && hp <= Threshold(18, 0))
            {
                NPC.ai[1] = 1f;
                ClearSyzygyProjectiles(true);
                EnterSyzygyState(SyzygyState.PhaseTransition, 1);
            }
            else if (Phase == 1 && hp <= Threshold(18, 1))
            {
                NPC.ai[1] = 2f;
                ClearSyzygyProjectiles(true);
                EnterSyzygyState(SyzygyState.PhaseTransition, 2);
            }
        }

        if (!Main.dedServ && lastMusicStage != Phase)
        {
            int next = MusicLoader.GetMusicSlot(Mod, Songbook.Key(Index, Phase));
            if (next > 0) Music = next;
            lastMusicStage = Phase;
        }

        NPC.defense = syzygyRested ? 36 : D.Armor;
        NPC.dontTakeDamage = syzygyState == SyzygyState.Intro || syzygyState == SyzygyState.PhaseTransition;
        NPC.spriteDirection = -1;

        SyzygyState prevState = syzygyState;
        switch (syzygyState)
        {
            case SyzygyState.Intro: RunSyzygyIntro(); break;
            case SyzygyState.PhaseTransition: RunSyzygyPhaseTransition(); break;
            case SyzygyState.Recovery: RunSyzygyRecovery(); break;
            case SyzygyState.TwinCurrent: RunTwinCurrent(); break;
            case SyzygyState.SolarSundial: RunSolarSundial(); break;
            case SyzygyState.LunarTide: RunLunarTide(); break;
            case SyzygyState.TaijiLeap: RunTaijiLeap(); break;
            case SyzygyState.EclipseChords: RunEclipseChords(); break;
            case SyzygyState.DualAstrolabe: RunDualAstrolabe(); break;
            case SyzygyState.SpringTide: RunSpringTide(); break;
            case SyzygyState.MeridianKoi: RunMeridianKoi(); break;
            case SyzygyState.TotalityCorona: RunTotalityCorona(); break;
            case SyzygyState.EclipseRest: RunEclipseRest(); break;
        }

        if (syzygyState == prevState) syzygyTick++;
        NPC.ai[0]++;
        NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.006f, -0.18f, 0.18f), 0.12f);

        if (Authority && (syzygyTick % 45 == 0)) NPC.netUpdate = true;

        if (!Main.dedServ)
        {
            Vector3 light = Phase switch
            {
                0 => new Vector3(0.75f, 0.80f, 0.96f),
                1 => new Vector3(1.00f, 0.82f, 0.58f),
                _ => new Vector3(1.00f, 0.92f, 0.68f)
            };
            Lighting.AddLight(C, light);
        }
    }

    // ==================== INTRO & PHASE TRANSITIONS ====================

    void RunSyzygyIntro()
    {
        NPC.Opacity = EaseOutExpo(syzygyTick / 54f);
        Move(P + X(0, -220f), 16f, 0.13f);

        if (syzygyTick == 10 && SurgeFragments.Observe)
            Aria("Swell", C, 0.58f);

        if (syzygyTick == 54 && SurgeFragments.Observe)
        {
            Aria("Union", C, 0.70f);
            AbyssalCinema.SpawnShockwave(C, 28f, 640f, 30, AbyssalCinema.SolarGold);
            AbyssalCinema.SpawnShockwave(C, 22f, 520f, 26, AbyssalCinema.AbyssalAzure, false);
        }

        if (syzygyTick >= 68 && Authority)
        {
            NPC.Opacity = 1f;
            EnterSyzygyState(SyzygyState.SolarSundial); // Open immediately with grand 460px Sundial Mega-Rays!
        }
    }

    void RunSyzygyPhaseTransition()
    {
        int toStage = syzygySub;
        NPC.Opacity = 1f;
        Move(P + X(0, -200f), 18f, 0.14f);

        if (syzygyTick < 60)
        {
            float u = EaseInCubic(syzygyTick / 60f);
            float r = MathHelper.Lerp(400f, 24f, u);
            float ang = syzygyTick * (0.085f + 0.10f * u);
            syzygyTwinLive = true;
            syzygySolPos = C + U(ang) * r;
            syzygyLunaPos = C + U(ang + PI) * r;
            syzygySolRot = ang + PI * 0.5f;
            syzygyLunaRot = ang + PI * 1.5f;
            if (syzygyTick == 4 && SurgeFragments.Observe)
            {
                if (!Main.dedServ) TideHud.Shift(Index, toStage);
                Aria("Swell", C, 0.68f);
            }
        }
        else if (syzygyTick == 60)
        {
            syzygyTwinLive = false;
            if (SurgeFragments.Observe)
            {
                Aria("Union", C, 0.80f);
                AbyssalCinema.TriggerFlash(toStage >= 2 ? 0.55f : 0.40f, toStage >= 2 ? new Color(255, 244, 210) : new Color(255, 218, 148));
                AbyssalCinema.TriggerZoomPulse(0.042f);
                AbyssalCinema.Punch(C, -Vector2.UnitY, 12f, 20);
                AbyssalCinema.SpawnShockwave(C, 32f, 880f, 34, toStage >= 2 ? AbyssalCinema.DawnGold : AbyssalCinema.SolarGold);
                AbyssalCinema.SpawnShockwave(C, 24f, 720f, 30, AbyssalCinema.AbyssalAzure, false);
                AbyssalCinema.BurstSparks(toStage * 911, C, Vector2.Zero, AbyssalCinema.SolarGold, 22, 10f, 34, 16f);
                AbyssalCinema.BurstSparks(toStage * 922, C, Vector2.Zero, AbyssalCinema.AbyssalAzure, 22, 10f, 34, 16f);
            }
        }

        if (syzygyTick >= 90 && Authority)
            EnterSyzygyState(toStage >= 2 ? SyzygyState.TotalityCorona : SyzygyState.EclipseChords);
    }

    // ==================== CRISP ENDGAME RECOVERY & ROTATION ====================

    void RunSyzygyRecovery()
    {
        int rest = Phase == 0 ? (Expert ? 18 : 22) : (Expert ? 14 : 18);
        Vector2 perch = P + X(syzygySide * 240f, -195f + 22f * Sin(syzygyTick * 0.07f));
        Move(perch, 17f, 0.13f);

        if (syzygyTick >= rest && Authority)
        {
            syzygySide = -syzygySide;
            EnterSyzygyState(PickNextSyzygyAttack());
        }
    }

    SyzygyState PickNextSyzygyAttack()
    {
        if (Phase >= 2) return SyzygyState.TotalityCorona;
        syzygyCombo++;

        if (Phase == 0)
        {
            SyzygyState next = (syzygyCombo % 4) switch
            {
                0 => SyzygyState.SolarSundial,
                1 => SyzygyState.LunarTide,
                2 => SyzygyState.TwinCurrent,
                _ => SyzygyState.TaijiLeap
            };
            if (next == syzygyLastAttack) next = SyzygyState.LunarTide;
            return next;
        }
        else
        {
            SyzygyState next = (syzygyCombo % 4) switch
            {
                0 => SyzygyState.EclipseChords,
                1 => SyzygyState.DualAstrolabe,
                2 => SyzygyState.SpringTide,
                _ => SyzygyState.MeridianKoi
            };
            if (next == syzygyLastAttack)
                next = next == SyzygyState.EclipseChords ? SyzygyState.DualAstrolabe : SyzygyState.SpringTide;
            return next;
        }
    }

    // ==================== ACT I · 1: SOLAR SUNDIAL (金乌日晷 — 460px Astrolabe + 6 Massive 74px Golden God-Beams!) ====================

    void RunSolarSundial()
    {
        if (syzygyTick == 0)
        {
            Mark = P + X(0, -170f);
            if (Authority) NPC.netUpdate = true;
            if (SurgeFragments.Observe)
            {
                Aria("Pointer", Mark, 0.60f);
                AbyssalCinema.SpawnShockwave(Mark, 28f, 580f, 26, AbyssalCinema.SolarGold);
            }
        }

        Move(Mark, 20f, 0.16f);
        AbyssalCinema.RequestDim(0.28f * Sin(PI * Unit(syzygyTick / 154f)));

        if (syzygyTick == 8)
        {
            // 6 MASSIVE 74px-wide blazing Golden Sundial Mega-Beams sweeping smoothly 35° across the ENTIRE screen!
            float baseA = -PI * 0.5f + (syzygySide > 0 ? 0f : PI / 12f);
            for (int i = 0; i < 6; i++)
                SpawnSyzygyBeam(Mark, baseA + i * (Tau / 6f), syzygySide * 0.62f, 1650f, 74f, 40, 68, 20, SyzygyBeamKind.SolarSundial, 0, true, 1.08f);
        }

        if (syzygyTick == 48 && SurgeFragments.Observe)
        {
            Aria("Azimuth", Mark, 0.68f);
            AbyssalCinema.Punch(Mark, -Vector2.UnitY, 9f, 14);
        }

        // Accompany the sweeping sundial with a clean 12-star golden bloom mid-sweep (tick 74) + 12 radiant Solar Koi at release (tick 114)!
        if (Authority && syzygyTick == 74)
        {
            for (int i = 0; i < 12; i++)
            {
                float a = i * (Tau / 12f) + 0.15f;
                SpawnSyzygyStar(Mark + U(a) * 110f, U(a) * 11.8f, SyzygyStarKind.SolarComet, syzygySide * 0.005f);
            }
        }
        if (Authority && syzygyTick == 114)
        {
            float endBase = -PI * 0.5f + (syzygySide > 0 ? 0f : PI / 12f) + syzygySide * 0.62f;
            for (int i = 0; i < 6; i++)
            {
                float a = endBase + i * (Tau / 6f);
                SpawnSyzygyKoi(Mark + U(a) * 160f, U(a + 0.18f) * 11.2f, SyzygyKoiKind.ChordGlider, true, Mark, syzygySide * 0.007f);
                SpawnSyzygyKoi(Mark + U(a) * 290f, U(a - 0.18f) * 9.8f, SyzygyKoiKind.ChordGlider, true, Mark, -syzygySide * 0.007f);
            }
        }

        if (syzygyTick >= 152 && Authority)
            EnterSyzygyState(SyzygyState.Recovery);
    }

    // ==================== ACT I · 2: LUNAR TIDE (寒月洄游 — 420px Lunar Compass + 36 Boomerang Spirit Koi + Outer Azure Beams!) ====================

    void RunLunarTide()
    {
        if (syzygyTick == 0)
        {
            Mark = P + X(0, -110f);
            if (Authority) NPC.netUpdate = true;
            if (SurgeFragments.Observe)
            {
                Aria("Swell", Mark, 0.62f);
                AbyssalCinema.SpawnShockwave(Mark, 26f, 640f, 28, AbyssalCinema.AbyssalAzure);
            }
        }

        Move(Mark + X(360f * Cos(syzygyTick * 0.032f) * syzygySide, -180f + 70f * Sin(syzygyTick * 0.032f)), 18f, 0.14f);

        // Two grand concentric boomerang rings (18 large 96px Lunafish per wave = 36 graceful returning spirit koi!)
        if (Authority && syzygyTick is 14 or 64)
        {
            int wave = syzygyTick == 14 ? 0 : 1;
            int count = Expert ? 18 : 16;
            float baseA = wave * (Tau / (count * 2f));
            float swirl = (wave == 0 ? 1f : -1f) * syzygySide * 0.56f;
            for (int i = 0; i < count; i++)
            {
                float a = baseA + i * (Tau / count);
                SpawnSyzygyKoi(Mark + U(a) * 52f, U(a) * 17.5f, SyzygyKoiKind.LunarBoomerang, false, Mark, swirl);
            }
            if (SurgeFragments.Observe)
            {
                AbyssalCinema.SpawnFlare(Mark, 260f, baseA, 18, AbyssalCinema.AbyssalAzure);
                AbyssalCinema.SpawnShockwave(Mark, 24f, 540f, 24, AbyssalCinema.AbyssalAzure, false);
            }
        }

        // Frame the Lunar Tide at tick 88 with 4 thick 58px outer tangent azure beams (forming a grand luminous diamond around the returning koi!)
        if (syzygyTick == 88)
        {
            for (int i = 0; i < 4; i++)
            {
                float a = i * (PI * 0.5f) + PI * 0.25f;
                Vector2 corner = Mark + U(a) * 460f;
                Vector2 next = Mark + U(a + PI * 0.5f) * 460f;
                SpawnSyzygyBeam(corner, (next - corner).ToRotation(), 0f, 960f, 58f, 38, 42, 16, SyzygyBeamKind.EclipseChord, 1, false, 1.05f);
            }
        }

        if (syzygyTick >= 182 && Authority)
            EnterSyzygyState(SyzygyState.Recovery);
    }

    // ==================== ACT I · 3: TWIN CURRENT (双鲤分流 — Giant 340px Solar & Lunar Koi + Full-Screen S-Wave Curtains + X-Cut!) ====================

    void RunTwinCurrent()
    {
        if (syzygyTick == 0)
        {
            Mark = P;
            if (Authority) NPC.netUpdate = true;
            if (SurgeFragments.Observe) Aria("Swell", Mark, 0.62f);
        }

        Move(Mark + X(140f * Sin(syzygyTick * 0.03f), -270f), 16f, 0.12f);

        const int duration = 150;
        float u = Unit(syzygyTick / (float)duration);
        float xSol = MathHelper.Lerp(-600f, 600f, u) * syzygySide;
        float ySol = -150f * Sin(u * Tau);
        float xLun = -xSol;
        float yLun = 150f * Sin(u * Tau);

        Vector2 prevSol = syzygySolPos, prevLun = syzygyLunaPos;
        syzygyTwinLive = true;
        syzygySolPos = Mark + X(xSol, ySol);
        syzygyLunaPos = Mark + X(xLun, yLun);
        if (syzygyTick > 0)
        {
            syzygySolRot = (syzygySolPos - prevSol).ToRotation();
            syzygyLunaRot = (syzygyLunaPos - prevLun).ToRotation();
        }
        else
        {
            syzygySolRot = syzygySide > 0 ? 0f : PI;
            syzygyLunaRot = syzygySide > 0 ? PI : 0f;
        }

        // Every 20 ticks, each giant 340px koi sheds a balanced 4-koi golden/azure wave fan across the full screen!
        if (Authority && syzygyTick is 18 or 38 or 58 or 78 or 98 or 118)
        {
            int beat = (syzygyTick - 18) / 20;
            Vector2 solDir = U(syzygySolRot);
            Vector2 lunDir = U(syzygyLunaRot);
            Vector2 solPerp = new(-solDir.Y, solDir.X);
            Vector2 lunPerp = new(-lunDir.Y, lunDir.X);

            for (int k = -1; k <= 1; k += 2)
            {
                SpawnSyzygyKoi(syzygySolPos, solPerp * (k * 9.6f), SyzygyKoiKind.WaveKoi, true, Mark, beat * 0.7f);
                SpawnSyzygyStar(syzygySolPos, solPerp.RotatedBy(k * 0.38f) * (k * 12.2f), SyzygyStarKind.SolarComet, 0f);
                SpawnSyzygyKoi(syzygyLunaPos, lunPerp * (k * 9.6f), SyzygyKoiKind.WaveKoi, false, Mark, beat * 0.7f);
                SpawnSyzygyStar(syzygyLunaPos, lunPerp.RotatedBy(k * 0.38f) * (k * 12.2f), SyzygyStarKind.LunarComet, 0f);
            }
        }

        // Exact midpoint intersection (tick 75): Massive 1200px Gold × Sapphire Dimensional X-Cut + 16-star diamond burst!
        if (syzygyTick == 75)
        {
            if (SurgeFragments.Observe)
            {
                Aria("Union", Mark, 0.72f);
                AbyssalCinema.Punch(Mark, -Vector2.UnitY, 9.5f, 14);
                AbyssalCinema.SpawnSlash(Mark, 270f, PI * 0.25f, 24, AbyssalCinema.SolarGold, false);
                AbyssalCinema.SpawnSlash(Mark, 270f, -PI * 0.25f, 24, AbyssalCinema.AbyssalAzure, true);
                AbyssalCinema.SpawnShockwave(Mark, 26f, 520f, 26, AbyssalCinema.DawnGold);
            }
            if (Authority)
            {
                for (int i = 0; i < 16; i++)
                {
                    float a = i * (Tau / 16f);
                    SpawnSyzygyStar(Mark, U(a) * 12.2f, (i & 1) == 0 ? SyzygyStarKind.SolarComet : SyzygyStarKind.LunarComet, 0f);
                }
            }
        }

        if (syzygyTick >= duration && Authority)
            EnterSyzygyState(SyzygyState.Recovery);
    }

    // ==================== ACT I · 4: ECLIPSE TWIN DIVE (日食双鲤奔袭 — Clean 5-Layer Rail Telegraphs + Giant Cross-Dives, ZERO Polylines!) ====================

    void RunTaijiLeap()
    {
        const int warn = 32;
        const int dive = 22;
        const int cool = 12;
        const int seg = warn + dive + cool;
        const int pairs = 2;

        int idx = syzygyTick / seg;
        int local = syzygyTick % seg;

        if (idx >= pairs)
        {
            syzygyTwinLive = false;
            if (Authority) EnterSyzygyState(SyzygyState.Recovery);
            return;
        }

        syzygyTwinLive = true;
        if (local == 0)
        {
            int s = ((idx + (syzygySide > 0 ? 0 : 1)) & 1) == 0 ? 1 : -1;
            Mark = P;
            syzygyAnchorA = Mark + X(-s * 540f, -210f);
            syzygyAnchorB = Mark + X(s * 540f, -210f);
            syzygySolPos = syzygyAnchorA;
            syzygyLunaPos = syzygyAnchorB;
            syzygySolRot = (Mark - syzygyAnchorA).ToRotation();
            syzygyLunaRot = (Mark - syzygyAnchorB).ToRotation();
            if (SurgeFragments.Observe)
            {
                Aria("Pointer", Mark, 0.58f);
                AbyssalCinema.SpawnFlare(syzygyAnchorA, 220f, syzygySolRot, 16, AbyssalCinema.SolarGold);
                AbyssalCinema.SpawnFlare(syzygyAnchorB, 220f, syzygyLunaRot, 16, AbyssalCinema.AbyssalAzure);
            }
            if (Authority) NPC.netUpdate = true;
        }

        Move(Mark + X(0, -290f), 18f, 0.14f);

        if (local < warn)
        {
            syzygySolPos = syzygyAnchorA;
            syzygyLunaPos = syzygyAnchorB;
        }
        else if (local < warn + dive)
        {
            float u = EaseOutExpo((local - warn + 1) / (float)dive);
            Vector2 solDir = To(Mark - syzygyAnchorA);
            Vector2 lunDir = To(Mark - syzygyAnchorB);
            syzygySolPos = syzygyAnchorA + solDir * (1250f * u);
            syzygyLunaPos = syzygyAnchorB + lunDir * (1250f * u);

            if (local == warn)
            {
                if (SurgeFragments.Observe)
                {
                    Aria("Union", Mark, 0.68f);
                    AbyssalCinema.Punch(Mark, -Vector2.UnitY, 9f, 12);
                    AbyssalCinema.SpawnSlash(Mark, 260f, solDir.ToRotation(), 22, AbyssalCinema.SolarGold, false);
                    AbyssalCinema.SpawnSlash(Mark, 260f, lunDir.ToRotation(), 22, AbyssalCinema.AbyssalAzure, true);
                    AbyssalCinema.SpawnShockwave(Mark, 24f, 480f, 24, AbyssalCinema.DawnGold);
                }
                if (Authority)
                {
                    // Spawn crisp cross-arena thick beams along the twin dive paths + 14-star diamond burst at Mark!
                    SpawnSyzygyBeam(syzygyAnchorA, solDir.ToRotation(), 0f, 1300f, 64f, 16, 18, 14, SyzygyBeamKind.MeridianCut, 0, false, 1.06f);
                    SpawnSyzygyBeam(syzygyAnchorB, lunDir.ToRotation(), 0f, 1300f, 64f, 16, 18, 14, SyzygyBeamKind.MeridianCut, 1, false, 1.06f);
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i * (Tau / 14f) + idx * 0.2f;
                        SpawnSyzygyStar(Mark, U(a) * 12.8f, (i & 1) == 0 ? SyzygyStarKind.SolarComet : SyzygyStarKind.LunarComet, 0f);
                    }
                }
            }
        }
    }

    // ==================== ACT II · 1: ECLIPSE CHORDS (日月双弦 — 8 Thick 66px Gold/Azure Cathedral Diamond Beams + Gliding Koi!) ====================

    void RunEclipseChords()
    {
        if (syzygyTick == 0)
        {
            Mark = P;
            syzygyAnchorA = Mark + X(-540f, -40f);
            syzygyAnchorB = Mark + X(540f, -40f);
            if (Authority) NPC.netUpdate = true;
            if (SurgeFragments.Observe) Aria("Swell", Mark, 0.64f);
        }

        Move(Mark + X(0, -290f), 17f, 0.13f);
        syzygyTwinLive = true;
        syzygySolPos = Vector2.Lerp(syzygySolPos == Vector2.Zero ? C : syzygySolPos, syzygyAnchorA + X(0, 36f * Sin(syzygyTick * 0.08f)), 0.18f);
        syzygyLunaPos = Vector2.Lerp(syzygyLunaPos == Vector2.Zero ? C : syzygyLunaPos, syzygyAnchorB - X(0, 36f * Sin(syzygyTick * 0.08f)), 0.18f);
        syzygySolRot = (Mark - syzygySolPos).ToRotation();
        syzygyLunaRot = (Mark - syzygyLunaPos).ToRotation();

        if (syzygyTick == 10)
        {
            // 4 thick 66px Golden diagonals from Left Solar Koi + 4 thick 66px Azure diagonals from Right Lunar Koi!
            float[] offsets = { -300f, -100f, 100f, 300f };
            for (int i = 0; i < 4; i++)
            {
                Vector2 solOrigin = syzygyAnchorA + X(-180f, offsets[i] - 200f);
                Vector2 lunOrigin = syzygyAnchorB + X(180f, offsets[i] - 200f);
                SpawnSyzygyBeam(solOrigin, 0.54f, 0f, 1750f, 66f, 42, 58, 18, SyzygyBeamKind.EclipseChord, 0, false, 1.08f);
                SpawnSyzygyBeam(lunOrigin, PI - 0.54f, 0f, 1750f, 66f, 42, 58, 18, SyzygyBeamKind.EclipseChord, 1, false, 1.08f);
            }
        }

        if (Authority && syzygyTick is 58 or 88)
        {
            bool second = syzygyTick == 88;
            for (int k = -2; k <= 2; k++)
            {
                SpawnSyzygyKoi(syzygyAnchorA + X(0, k * 115f), U(k * 0.18f) * 11.8f, SyzygyKoiKind.ChordGlider, true, Mark, second ? -0.006f : 0.006f);
                SpawnSyzygyKoi(syzygyAnchorB + X(0, k * 115f), U(PI - k * 0.18f) * 11.8f, SyzygyKoiKind.ChordGlider, false, Mark, second ? 0.006f : -0.006f);
            }
        }

        if (syzygyTick >= 134 && Authority)
            EnterSyzygyState(SyzygyState.Recovery);
    }

    // ==================== ACT II · 2: DUAL ASTROLABE (太极双仪 — Twin Massive 340px Gold/Azure Celestial Wheels!) ====================

    void RunDualAstrolabe()
    {
        if (syzygyTick == 0)
        {
            Mark = P;
            syzygyAnchorA = Mark + X(-390f, -40f);
            syzygyAnchorB = Mark + X(390f, -40f);
            if (Authority) NPC.netUpdate = true;
            if (SurgeFragments.Observe)
            {
                Aria("Pointer", Mark, 0.62f);
                AbyssalCinema.SpawnShockwave(syzygyAnchorA, 24f, 420f, 26, AbyssalCinema.SolarGold);
                AbyssalCinema.SpawnShockwave(syzygyAnchorB, 24f, 420f, 26, AbyssalCinema.AbyssalAzure);
            }
        }

        Move(Mark + X(0, -270f + 26f * Sin(syzygyTick * 0.06f)), 18f, 0.14f);

        // Rhythmic 6-arm golden & azure comet spirals peeling cleanly off both 340px wheels every 14 ticks!
        if (Authority && syzygyTick is >= 18 and <= 136 && (syzygyTick - 18) % 14 == 0)
        {
            int beat = (syzygyTick - 18) / 14;
            float baseA = beat * 0.36f;
            for (int i = 0; i < 6; i++)
            {
                float aSol = baseA + i * (Tau / 6f);
                float aLun = -baseA + i * (Tau / 6f) + PI / 6f;
                Vector2 pSol = syzygyAnchorA + U(aSol) * 170f;
                Vector2 pLun = syzygyAnchorB + U(aLun) * 170f;
                SpawnSyzygyStar(pSol, U(aSol + 0.52f) * 11.4f, SyzygyStarKind.SolarComet, 0.005f);
                SpawnSyzygyStar(pLun, U(aLun - 0.52f) * 11.4f, SyzygyStarKind.LunarComet, -0.005f);
            }
            if ((beat % 3) == 0 && SurgeFragments.Observe)
            {
                AbyssalCinema.SpawnShockwave(syzygyAnchorA, 24f, 360f, 22, AbyssalCinema.SolarGold, false);
                AbyssalCinema.SpawnShockwave(syzygyAnchorB, 24f, 360f, 22, AbyssalCinema.AbyssalAzure, false);
            }
        }

        if (syzygyTick >= 158 && Authority)
            EnterSyzygyState(SyzygyState.Recovery);
    }

    // ==================== ACT II · 3: SPRING TIDE (望日潮汐 — Full-Height Opposing Koi Waves + Twin 74px Sky Pillars + Star Fountain!) ====================

    void RunSpringTide()
    {
        if (syzygyTick == 0)
        {
            Mark = P;
            if (Authority) NPC.netUpdate = true;
            if (SurgeFragments.Observe) Aria("Swell", Mark, 0.65f);
        }

        Move(Mark + X(0, -260f), 17f, 0.13f);

        if (Authority && syzygyTick is 16 or 78)
        {
            bool second = syzygyTick == 78;
            int solGap = second ? 2 : -2;
            int lunGap = second ? -2 : 2;
            for (int k = -6; k <= 6; k++)
            {
                if (k != solGap && k != solGap + 1)
                    SpawnSyzygyKoi(Mark + X(-620f, k * 60f), X(11.2f, 0f), SyzygyKoiKind.WaveKoi, true, Mark, k * 0.45f);
                if (k != lunGap && k != lunGap + 1)
                    SpawnSyzygyKoi(Mark + X(620f, k * 60f), X(-11.2f, 0f), SyzygyKoiKind.WaveKoi, false, Mark, k * 0.45f);
            }
            if (SurgeFragments.Observe)
            {
                AbyssalCinema.SpawnShockwave(Mark + X(-560f, 0), 24f, 380f, 24, AbyssalCinema.SolarGold);
                AbyssalCinema.SpawnShockwave(Mark + X(560f, 0), 24f, 380f, 24, AbyssalCinema.AbyssalAzure);
            }
        }

        // Collision beats: Massive 74px vertical Sun/Moon sky-pillars flanking Mark + 18-star celestial fountain!
        if (syzygyTick is 70 or 132)
        {
            if (SurgeFragments.Observe)
            {
                Aria("Union", Mark, 0.70f);
                AbyssalCinema.Punch(Mark, -Vector2.UnitY, 9f, 14);
                AbyssalCinema.SpawnShockwave(Mark, 28f, 520f, 26, AbyssalCinema.DawnGold);
            }
            if (Authority)
            {
                float off = syzygyTick == 70 ? 220f : 340f;
                SpawnSyzygyBeam(Mark + X(-off, 480f), -PI * 0.5f, 0f, 1100f, 74f, 30, 34, 16, SyzygyBeamKind.MeridianCut, 0, false, 1.08f);
                SpawnSyzygyBeam(Mark + X(off, 480f), -PI * 0.5f, 0f, 1100f, 74f, 30, 34, 16, SyzygyBeamKind.MeridianCut, 1, false, 1.08f);
                for (int i = -6; i <= 6; i++)
                {
                    Vector2 vel = new(i * 2.1f, -12.2f - (6 - Math.Abs(i)) * 0.55f);
                    SpawnSyzygyStar(Mark + X(i * 18f, 40f), vel, SyzygyStarKind.FireworkRise, (i & 1) == 0 ? 1f : -1f);
                }
            }
        }

        if (syzygyTick >= 164 && Authority)
            EnterSyzygyState(SyzygyState.Recovery);
    }

    // ==================== ACT II · 4: MERIDIAN KOI (子午双鲤 — Giant 340px Diagonal Cleaves + 64px Solar Beams + 14 Returning Lunar Koi!) ====================

    void RunMeridianKoi()
    {
        if (syzygyTick == 0)
        {
            Mark = P;
            syzygyAnchorA = Mark + X(-540f * syzygySide, -240f);
            syzygyAnchorB = Mark + X(540f * syzygySide, -240f);
            if (Authority) NPC.netUpdate = true;
            if (SurgeFragments.Observe) Aria("Pointer", Mark, 0.62f);
        }

        Move(Mark + X(0, -280f), 17f, 0.13f);
        syzygyTwinLive = true;

        if (syzygyTick < 56)
        {
            float u = EaseInOutQuint(syzygyTick / 56f);
            Vector2 endSol = Mark + X(540f * syzygySide, 240f);
            syzygySolRot = (endSol - syzygyAnchorA).ToRotation();
            syzygySolPos = Vector2.Lerp(syzygyAnchorA, endSol, u);
            syzygyLunaPos = syzygyAnchorB + X(0, 22f * Sin(syzygyTick * 0.12f));
            syzygyLunaRot = (Mark - syzygyLunaPos).ToRotation();

            if (Authority && syzygyTick is 12 or 24 or 36 or 48)
            {
                float perpAngle = syzygySolRot + PI * 0.5f;
                Vector2 cutStart = syzygySolPos - U(perpAngle) * 650f;
                SpawnSyzygyBeam(cutStart, perpAngle, 0f, 1300f, 64f, 34, 28, 14, SyzygyBeamKind.MeridianCut, 0, false, 1.08f);
            }
        }
        else if (syzygyTick < 112)
        {
            float u = EaseInOutQuint((syzygyTick - 56) / 56f);
            Vector2 endLun = Mark + X(-540f * syzygySide, 240f);
            syzygyLunaRot = (endLun - syzygyAnchorB).ToRotation();
            syzygyLunaPos = Vector2.Lerp(syzygyAnchorB, endLun, u);
            syzygySolPos = Mark + X(540f * syzygySide, 240f);

            if (syzygyTick == 84)
            {
                if (SurgeFragments.Observe)
                {
                    Aria("Union", Mark, 0.68f);
                    AbyssalCinema.SpawnSlash(Mark, 260f, syzygyLunaRot, 24, AbyssalCinema.AbyssalAzure, false);
                    AbyssalCinema.SpawnShockwave(Mark, 24f, 520f, 26, AbyssalCinema.AbyssalAzure);
                }
                if (Authority)
                {
                    for (int i = 0; i < 14; i++)
                    {
                        float a = i * (Tau / 14f);
                        SpawnSyzygyKoi(Mark + U(a) * 38f, U(a) * 16.5f, SyzygyKoiKind.LunarBoomerang, false, Mark, -syzygySide * 0.52f);
                    }
                }
            }
        }

        if (syzygyTick >= 134 && Authority)
            EnterSyzygyState(SyzygyState.Recovery);
    }

    // ==================== ACT III: TOTALITY CORONA (食既·金环日冕 — 4 MASSIVE 112px Platinum-Gold Corona Cannons + 24-Comet/Koi Tidal Breaths!) ====================

    void RunTotalityCorona()
    {
        if (syzygyTick == 0)
        {
            Mark = P;
            if (Authority) NPC.netUpdate = true;
            if (SurgeFragments.Observe)
            {
                Aria("Union", Mark, 0.76f);
                AbyssalCinema.SpawnShockwave(Mark, 30f, 760f, 34, AbyssalCinema.DawnGold);
            }
        }

        Move(Mark, 20f, 0.16f);
        AbyssalCinema.RequestDim(0.36f);

        // Tick 10: 4 MASSIVE 112px Platinum-Gold Cathedral Corona Cannons rotating 300° with dual helical gold & azure ribbons!
        if (syzygyTick == 10)
        {
            float startA = -PI * 0.5f + PI * 0.25f;
            float sweep = syzygySide * (Tau * 0.85f);
            for (int i = 0; i < 4; i++)
                SpawnSyzygyBeam(Mark, startA + i * (PI * 0.5f), sweep, 1650f, 112f, 46, 260, 26, SyzygyBeamKind.CoronaCross, 2, true, 1.15f);
        }

        // Every 54 ticks (5 grand tidal pulses!): alternate 20 blazing Solar stars outward & 20 sweeping Lunar Koi inward!
        if (Authority && syzygyTick is 64 or 118 or 172 or 226 or 280)
        {
            int beat = (syzygyTick - 64) / 54;
            bool solarOut = (beat & 1) == 0;
            if (SurgeFragments.Observe)
            {
                Aria(solarOut ? "Azimuth" : "Swell", Mark, 0.66f);
                AbyssalCinema.SpawnShockwave(Mark, 28f, 640f, 26, solarOut ? AbyssalCinema.SolarGold : AbyssalCinema.AbyssalAzure);
            }
            if (solarOut)
            {
                int n = Expert ? 22 : 18;
                for (int i = 0; i < n; i++)
                {
                    float a = beat * 0.22f + i * (Tau / n);
                    SpawnSyzygyStar(Mark + U(a) * 80f, U(a) * 11.8f, SyzygyStarKind.SolarComet, 0.005f * syzygySide);
                }
            }
            else
            {
                int n = Expert ? 22 : 18;
                for (int i = 0; i < n; i++)
                {
                    float a = beat * 0.22f + i * (Tau / n);
                    Vector2 rim = Mark + U(a) * 820f;
                    SpawnSyzygyKoi(rim, -U(a) * 9.8f, SyzygyKoiKind.CoronaReturn, false, Mark, -syzygySide * 0.44f);
                }
            }
        }

        if (syzygyTick >= 336 && Authority)
        {
            syzygySide = -syzygySide;
            EnterSyzygyState(SyzygyState.EclipseRest);
        }
    }

    void RunEclipseRest()
    {
        syzygyRested = true;
        Move(Mark + X(0, 32f * Sin(syzygyTick * 0.06f)), 6f, 0.06f);
        if (SurgeFragments.Observe && syzygyTick % 12 == 0)
        {
            AbyssalCinema.BurstSparks(syzygyTick * 31, C, new Vector2(0, -1.8f), AbyssalCinema.SolarGold, 3, 3.8f, 26, 13f);
            AbyssalCinema.BurstSparks(syzygyTick * 37, C, new Vector2(0, -1.8f), AbyssalCinema.AbyssalAzure, 3, 3.8f, 26, 13f);
        }

        if (syzygyTick >= 145 && Authority)
        {
            syzygyRested = false;
            EnterSyzygyState(SyzygyState.TotalityCorona);
        }
    }
}
