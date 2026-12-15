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

internal enum OssuaryState : byte
{
    Intro = 0,
    FresnelSweep = 1,       // Act I: 96px Bone-Shuttered Fresnel Cannon + Fuxi Star-Comet skyfall
    ReefPillars = 2,        // Act I: Predatory leap slam -> 12 cascading 72px sky-piercing molten pillars + spear fan
    SpearBarrage = 3,       // Act I/II: 3 rapid counter-rotating helical Spectral Bone-Lance volleys + flanking bronze lantern
    CardinalLanterns = 4,   // Act II: 4 Hanging Bronze Lanterns X-scissor & diamond laser prison + ground spear assault
    CrescentBlitz = 5,      // Act II: High leap + 3 huge 250px Abyssal Tide-Cleaver crescent slashes + cascading reef pillars
    StarfallCorona = 6,     // Act II/III: Twin opposing 22-comet golden starfalls + twin counter-rotating Fresnel cannons
    GrandApocalypse = 7,    // Act III Ultimate: 6-Lantern Hexagonal Fresnel Laser Prison + main turret sweep + radial spears
    CataclysmPillars = 8    // Act III: Dual alternating waves of 14 sky-piercing molten reef pillars + 3 crescent slashes!
}

/// <summary>
/// 100% Clean-Slate Tier-18 Endgame Calamity-Grade State Machine for Boss 18 (Ossuary Beacon / 白骨灯塔).
/// ZERO GPT legacy GreatCircle/Prism/Refuge/Wake/Leap clutter!
/// All projectiles use 4-layer UE5 + particle-rich AbyssalCinema rendering backed by Effekseer 1.80.8 projects.
/// </summary>
public abstract partial class TideLord
{
    OssuaryState ossuaryState = OssuaryState.Intro;
    int ossuaryTick, ossuaryCycle, ossuarySide = 1;
    int ossuaryDeath = -1;
    bool ossuaryAirborne;

    internal bool OssuaryDeathFreeze => ossuaryDeath >= 0;

    internal void WriteOssuary(BinaryWriter w)
    {
        w.Write((byte)ossuaryState);
        w.Write(ossuaryTick);
        w.Write(ossuaryCycle);
        w.Write((sbyte)ossuarySide);
        w.Write(ossuaryDeath);
        w.Write(ossuaryAirborne);
    }

    internal void ReadOssuary(BinaryReader r)
    {
        ossuaryState = (OssuaryState)r.ReadByte();
        ossuaryTick = r.ReadInt32();
        ossuaryCycle = r.ReadInt32();
        ossuarySide = r.ReadSByte();
        ossuaryDeath = r.ReadInt32();
        ossuaryAirborne = r.ReadBoolean();
    }

    // Pose bridge for OssuaryBody.cs 2-bone IK skeleton (keeps the gorgeous articulated beast 100% alive!)
    internal (float fold, float spread, float slam, float reach) OssuaryIKWeights()
    {
        if (ossuaryDeath >= 0) return (EaseInOutQuint(Unit(ossuaryDeath / 48f)), Sin(PI * Unit(ossuaryDeath / 90f)), 0f, 0f);
        float fold = ossuaryState switch
        {
            OssuaryState.Intro => 1f - EaseInOutQuint(Unit((ossuaryTick - 6) / 48f)),
            OssuaryState.ReefPillars or OssuaryState.CataclysmPillars or OssuaryState.CrescentBlitz
                => EaseInCubic(Unit(ossuaryTick / 26f)) * (1f - EaseOutExpo(Unit((ossuaryTick - 28) / 12f))),
            _ => 0f
        };
        float spread = ossuaryState switch
        {
            OssuaryState.SpearBarrage or OssuaryState.GrandApocalypse or OssuaryState.StarfallCorona
                => EaseInOutQuint(Unit(ossuaryTick / 22f)) * (1f - EaseInOutQuint(Unit((ossuaryTick - 120) / 30f))),
            _ => 0f
        };
        float slam = ossuaryState is OssuaryState.ReefPillars or OssuaryState.CataclysmPillars && ossuaryTick is >= 14 and < 36
            ? Sin(PI * Unit((ossuaryTick - 14) / 22f)) : 0f;
        return (fold, spread, slam, slam);
    }

    // ==================== SPAWN HELPERS ====================

    int OssuaryDamage(float mult) => Math.Max(34, (int)(D.Contact * 0.56f * mult * (Main.masterMode ? 0.57f : Expert ? 0.69f : 1f)));

    void SpawnOssuaryBeam(Vector2 origin, float angle, float sweep, float len, float width, int warn, int active, int fade, OssuaryBeamKind kind, int paletteId = 0, bool attachTurret = false)
    {
        if (!Authority) return;
        int dmg = OssuaryDamage(kind == OssuaryBeamKind.TurretMain ? 1.18f : 1.04f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, Vector2.Zero, ModContent.ProjectileType<OssuaryBeam>(), dmg, 0f, -1, NPC.whoAmI, (int)kind, paletteId);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is OssuaryBeam b)
            b.Prime(origin, angle, sweep, len, width, warn, active, fade, attachTurret);
    }

    void SpawnOssuaryPillar(Vector2 floorPos, float width, float height, int warn, int active, int fade)
    {
        if (!Authority) return;
        int dmg = OssuaryDamage(1.12f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), floorPos, Vector2.Zero, ModContent.ProjectileType<OssuaryPillar>(), dmg, 0f, -1, NPC.whoAmI);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is OssuaryPillar p)
            p.Prime(floorPos, width, height, warn, active, fade);
    }

    void SpawnOssuaryCrescent(Vector2 origin, Vector2 vel, float size = 245f)
    {
        if (!Authority) return;
        int dmg = OssuaryDamage(1.08f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, vel, ModContent.ProjectileType<OssuaryCrescent>(), dmg, 0f, -1, size);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is OssuaryCrescent c)
            c.Prime(origin, vel, size);
    }

    void SpawnOssuarySpear(Vector2 origin, Vector2 vel, float curve = 0f)
    {
        if (!Authority) return;
        int dmg = OssuaryDamage(0.94f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, vel, ModContent.ProjectileType<OssuarySpear>(), dmg, 0f, -1, curve);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is OssuarySpear s)
            s.Prime(origin, vel, curve);
    }

    void SpawnOssuaryComet(Vector2 origin, Vector2 vel)
    {
        if (!Authority) return;
        int dmg = OssuaryDamage(0.92f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, vel, ModContent.ProjectileType<OssuaryComet>(), dmg, 0f, -1);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is OssuaryComet m)
            m.Prime(origin, vel);
    }

    void LaunchStarfallWave(int slant, int halfCount, float spacing, float speed)
    {
        float topY = Min(P.Y - 460f, NPC.Bottom.Y - 520f);
        Vector2 dir = Vector2.Normalize(new Vector2(0.32f * slant, 1f));
        float centerX = P.X + Math.Clamp(V.X * 18f, -220f, 220f) - (P.Y - topY) * (dir.X / dir.Y);
        for (int j = -halfCount; j <= halfCount; j++)
        {
            if (Math.Abs(j) == 2) continue; // Guaranteed weave lanes
            Vector2 pos = new(centerX + j * spacing, topY - 40f * Sin(j * 0.85f + slant));
            SpawnOssuaryComet(pos, dir * (speed + (Math.Abs(j) % 3) * 1.4f));
        }
    }

    void LaunchSpearSpiral(Vector2 origin, Vector2 aim, int halfCount, float stepAngle, float speed, float curve, int gapSlot = 0)
    {
        for (int j = -halfCount; j <= halfCount; j++)
        {
            if (j == gapSlot) continue;
            Vector2 d = aim.RotatedBy(j * stepAngle);
            SpawnOssuarySpear(origin, d * speed, curve * (j >= 0 ? 1f : -1f));
        }
    }

    void LaunchPillarCascade(Vector2 centerFloor, int countPerSide, float spacing, int baseWarn, int staggerTicks)
    {
        for (int i = 1; i <= countPerSide; i++)
        {
            for (int dir = -1; dir <= 1; dir += 2)
            {
                Vector2 probe = ShoreFloor(centerFloor + new Vector2(dir * (88f + (i - 1) * spacing), 0f));
                SpawnOssuaryPillar(probe, 72f, 940f, baseWarn + (i - 1) * staggerTicks, 34, 14);
            }
        }
    }

    // ==================== STATE TRANSITIONS ====================

    void NextOssuaryMove()
    {
        ossuaryTick = 0;
        ossuaryAirborne = false;
        ossuarySide = (Delta.X >= 0f) ? 1 : -1;
        Trace(P);

        if (Phase == 0)
        {
            ossuaryState = (ossuaryCycle % 3) switch
            {
                0 => OssuaryState.FresnelSweep,
                1 => OssuaryState.ReefPillars,
                _ => OssuaryState.SpearBarrage
            };
        }
        else if (Phase == 1)
        {
            ossuaryState = (ossuaryCycle % 4) switch
            {
                0 => OssuaryState.CardinalLanterns,
                1 => OssuaryState.CrescentBlitz,
                2 => OssuaryState.StarfallCorona,
                _ => OssuaryState.SpearBarrage
            };
        }
        else
        {
            ossuaryState = (ossuaryCycle % 3) switch
            {
                0 => OssuaryState.GrandApocalypse,
                1 => OssuaryState.CataclysmPillars,
                _ => OssuaryState.StarfallCorona
            };
        }
        ossuaryCycle++;
        NPC.netUpdate = Authority;
    }

    // ==================== MAIN AI LOOP ====================

    void OssuaryAI()
    {
        if (ossuaryDeath >= 0) { OssuaryDeathTick(); return; }

        if (Tick == 0 && Phase == 0 && ossuaryState == OssuaryState.Intro && ossuaryTick == 0)
        {
            zAxis = X(Direction, 0);
            Mark = P;
            NPC.Opacity = 0.05f;
            if (!Main.dedServ)
            {
                TideHud.Announce(Index);
                SoundEngine.PlaySound(Soundboard.Overture, C);
            }
        }
        if (!Main.dedServ && lastMusicStage != Phase)
        {
            int next = MusicLoader.GetMusicSlot(Mod, Songbook.Key(Index, Phase));
            if (next > 0) Music = next;
            lastMusicStage = Phase;
        }

        NPC.dontTakeDamage = ossuaryState == OssuaryState.Intro && ossuaryTick < 28;
        NPC.Opacity = ossuaryState == OssuaryState.Intro ? MathHelper.Clamp(ossuaryTick / 32f, 0.05f, 1f) : 1f;
        NPC.ai[0]++;

        // Phase transition check (Act I -> Act II at 66%, Act II -> Act III at 33%)
        int targetPhase = NPC.life <= NPC.lifeMax * 0.33f ? 2 : NPC.life <= NPC.lifeMax * 0.66f ? 1 : 0;
        if (targetPhase > Phase)
        {
            NPC.ai[1] = targetPhase;
            ossuaryCycle = 0;
            ossuaryTick = 0;
            ossuaryAirborne = false;
            if (!Main.dedServ) TideHud.Shift(Index, targetPhase);
            AbyssalCinema.SpawnShockwave(BeaconPin(), 30f, 520f, 28, targetPhase == 2 ? AbyssalCinema.SolarGold : AbyssalCinema.AbyssalAzure, true);
            AbyssalCinema.BurstNeedles(Tick * 37, BeaconPin(), Vector2.Zero, AbyssalCinema.SolarGold, 44, 14f, 34, 16f, 0.08f);
            AbyssalCinema.TriggerFlash(0.24f, AbyssalCinema.SolarGold.Core);
            Aria(targetPhase == 2 ? "Union" : "Swell", C, 0.80f);
            NextOssuaryMove();
        }

        // Smooth facing toward player (commits cleanly during beam sweeps)
        bool lockedFacing = ossuaryState is OssuaryState.FresnelSweep or OssuaryState.GrandApocalypse && ossuaryTick > 16 && ossuaryTick < 120;
        if (!lockedFacing && Abs(Delta.X) > 48f)
            zAxis.X += Math.Clamp(Direction - zAxis.X, -0.14f, 0.14f);
        int side = zAxis.X < 0 ? -1 : 1;
        NPC.spriteDirection = side;

        float goal = P.X - 315f * side;
        float pace = Phase == 0 ? 6.4f : Phase == 1 ? 7.4f : 8.2f;
        float grip = 0.56f;
        Vector2 lamp = BeaconPin();

        switch (ossuaryState)
        {
            case OssuaryState.Intro:
                goal = P.X - Direction * 320f;
                pace = 5.4f;
                if (ossuaryTick == 12)
                {
                    AbyssalCinema.SpawnShockwave(lamp, 24f, 340f, 24, AbyssalCinema.SolarGold, true);
                    AbyssalCinema.BurstNeedles(911, lamp, Vector2.Zero, AbyssalCinema.SolarGold, 28, 10f, 28, 14f, 0.05f);
                    Aria("Wick", lamp, 0.65f);
                }
                if (ossuaryTick >= 54) { NextOssuaryMove(); return; }
                break;

            case OssuaryState.FresnelSweep:
                // Act I Opener: 96px Bone-Shuttered Fresnel Main Laser + Fuxi Star-Comets + Spectral Spear follow-up!
                goal = P.X - 325f * side;
                pace = 3.2f;
                if (ossuaryTick == 10)
                {
                    float aim = To(P + V * 10f - lamp).ToRotation() - 0.62f * side;
                    SpawnOssuaryBeam(lamp, aim, 1.28f * side, 2150f, 96f, 38, 66, 16, OssuaryBeamKind.TurretMain, 0, true);
                    Aria("Wick", lamp, 0.62f);
                }
                if (ossuaryTick == 48) LaunchStarfallWave(side, 7, 118f, 11.5f);
                if (ossuaryTick == 88) LaunchSpearSpiral(lamp, To(P + V * 8f - lamp), 5, 0.19f, 13.5f, 0.012f * side, 0);
                if (ossuaryTick >= 134) { NextOssuaryMove(); return; }
                break;

            case OssuaryState.ReefPillars:
                // Act I Slam: Leap onto flank -> slam bridge -> 12 cascading 72px sky-piercing molten pillars + spear fan!
                if (ossuaryTick < 26) { goal = C.X; grip = 0.85f; }
                if (ossuaryTick == 26 && Grounded)
                {
                    Trace(P + new Vector2(side * 120f, 0f));
                    GroundLeap(15.6f);
                    ossuaryAirborne = true;
                    Aria("Swell", C, 0.62f);
                }
                if (ossuaryAirborne) { goal = Mark.X; pace = 14.2f; grip = 1.25f; }
                if (ossuaryAirborne && Grounded && ossuaryTick > 36)
                {
                    ossuaryAirborne = false;
                    lastLanding = Tick - 1;
                    zTarget = NPC.Bottom;
                    AbyssalCinema.SpawnShockwave(zTarget, 24f, 320f, 22, AbyssalCinema.SolarGold, true);
                    AbyssalCinema.BurstNeedles(Tick * 19, zTarget, new Vector2(0f, -10f), AbyssalCinema.SolarGold, 36, 12f, 28, 15f, 0.24f);
                    AbyssalCinema.Punch(zTarget, Vector2.UnitY, 9f, 10);
                    LaunchPillarCascade(zTarget, 6, 148f, 28, 6);
                    LaunchSpearSpiral(lamp, -Vector2.UnitY, 5, 0.24f, 13.0f, 0.014f, 0);
                    Aria("Keep", zTarget, 0.78f);
                }
                if (ossuaryTick == 96) LaunchSpearSpiral(lamp, To(P - lamp), 6, 0.18f, 14.2f, -0.012f * side, side);
                if (ossuaryTick >= 138) { NextOssuaryMove(); return; }
                break;

            case OssuaryState.SpearBarrage:
                // Act I & II: 3 rapid helical Spectral Bone-Lance volleys + flanking Bronze Lantern 84px beam!
                goal = P.X - 335f * side;
                pace = 4.6f;
                if (ossuaryTick is 16 or 46 or 76)
                {
                    int waveIdx = (ossuaryTick - 16) / 30;
                    int half = Phase == 0 ? 6 : 7;
                    float dir = (waveIdx & 1) == 0 ? side : -side;
                    LaunchSpearSpiral(lamp, To(P + V * 10f - lamp), half, 0.165f, 13.8f + Phase * 1.1f, 0.015f * dir, waveIdx == 1 ? side : 0);
                    AbyssalCinema.BurstNeedles(Tick * 23, lamp, To(P - lamp) * 8f, AbyssalCinema.AbyssalAzure, 14, 7.5f, 18, 12f, 0.02f);
                    Aria("Keep", lamp, 0.56f);
                }
                if (ossuaryTick == 24 || (Phase >= 1 && ossuaryTick == 62))
                {
                    int dir = ossuaryTick == 24 ? -side : side;
                    Vector2 lpos = P + new Vector2(dir * 420f, -310f);
                    float ang = To(P + V * 6f - lpos).ToRotation() - 0.34f * dir;
                    SpawnOssuaryBeam(lpos, ang, 0.72f * dir, 1950f, 84f, 40, 48, 14, OssuaryBeamKind.HangingLantern, 0, false);
                }
                if (ossuaryTick >= 122) { NextOssuaryMove(); return; }
                break;

            case OssuaryState.CardinalLanterns:
                // Act II Signature: 4 Hanging Bronze Lanterns X-scissor & diamond 84px laser prison + charging spears!
                goal = P.X - 340f * side;
                pace = 6.2f;
                if (ossuaryTick == 6)
                {
                    Vector2 l = P + new Vector2(-460f, -310f);
                    Vector2 r = P + new Vector2(460f, -310f);
                    SpawnOssuaryBeam(l, To(P - l).ToRotation() - 0.38f, 0.80f, 2050f, 84f, 40, 52, 14, OssuaryBeamKind.HangingLantern, 0);
                    SpawnOssuaryBeam(r, To(P - r).ToRotation() + 0.38f, -0.80f, 2050f, 84f, 40, 52, 14, OssuaryBeamKind.HangingLantern, 0);
                    Aria("Union", C, 0.68f);
                }
                if (ossuaryTick == 44)
                {
                    Vector2 ul = P + new Vector2(-190f, -365f);
                    Vector2 ur = P + new Vector2(190f, -365f);
                    SpawnOssuaryBeam(ul, To(P - ul).ToRotation() + 0.28f, -0.66f, 2050f, 84f, 40, 50, 14, OssuaryBeamKind.HangingLantern, 0);
                    SpawnOssuaryBeam(ur, To(P - ur).ToRotation() - 0.28f, 0.66f, 2050f, 84f, 40, 50, 14, OssuaryBeamKind.HangingLantern, 0);
                    Aria("Wick", C, 0.62f);
                }
                if (ossuaryTick is 66 or 100)
                    LaunchSpearSpiral(lamp, To(P + V * 8f - lamp), 6, 0.18f, 14.5f, 0.013f * (ossuaryTick == 66 ? 1 : -1), 0);
                if (ossuaryTick == 84)
                {
                    float aim = To(P - lamp).ToRotation() - 0.52f * side;
                    SpawnOssuaryBeam(lamp, aim, 1.08f * side, 2150f, 94f, 38, 56, 14, OssuaryBeamKind.TurretMain, 0, true);
                }
                if (ossuaryTick >= 164) { NextOssuaryMove(); return; }
                break;

            case OssuaryState.CrescentBlitz:
                // Act II Signature: High leap + 3 HUGE 255px Abyssal Tide-Cleaver crescent slashes + cascading reef pillars!
                if (ossuaryTick == 14 && Grounded)
                {
                    GroundLeap(16.2f);
                    ossuaryAirborne = true;
                    Aria("Swell", C, 0.64f);
                }
                if (ossuaryTick is 28 or 50 or 72)
                {
                    Vector2 aim = To(P + V * 12f - C);
                    SpawnOssuaryCrescent(C + aim * 45f, aim * 16.5f, 255f);
                    AbyssalCinema.BurstNeedles(Tick * 31, C + aim * 45f, aim * 10f, AbyssalCinema.SolarGold, 18, 9f, 22, 14f, 0.06f);
                    AbyssalCinema.BurstNeedles(Tick * 47, C + aim * 45f, aim * 8f, AbyssalCinema.AbyssalAzure, 12, 7f, 20, 12f, 0.04f);
                    if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.72f, Pitch = -0.15f }, C);
                }
                if (ossuaryAirborne && Grounded && ossuaryTick > 42)
                {
                    ossuaryAirborne = false;
                    lastLanding = Tick - 1;
                    zTarget = NPC.Bottom;
                    LaunchPillarCascade(zTarget, 5, 165f, 26, 6);
                    AbyssalCinema.SpawnShockwave(zTarget, 24f, 300f, 20, AbyssalCinema.SolarGold, true);
                    Aria("Keep", zTarget, 0.72f);
                }
                if (ossuaryTick >= 134) { NextOssuaryMove(); return; }
                break;

            case OssuaryState.StarfallCorona:
                // Act II & III: Twin opposing 22-comet golden starfalls + twin counter-rotating Fresnel main cannons!
                goal = P.X - 310f * side;
                pace = 4.2f;
                if (ossuaryTick == 12) LaunchStarfallWave(1, 8, 108f, 12.2f);
                if (ossuaryTick == 56) LaunchStarfallWave(-1, 8, 108f, 12.8f);
                if (ossuaryTick == 20)
                {
                    float baseA = To(P - lamp).ToRotation();
                    SpawnOssuaryBeam(lamp, baseA - 0.65f, 1.30f, 2150f, 92f, 38, 66, 14, OssuaryBeamKind.TurretMain, 0, true);
                    SpawnOssuaryBeam(lamp, baseA + 0.65f, -1.30f, 2150f, 84f, 38, 66, 14, OssuaryBeamKind.TurretMain, 1, true);
                    Aria("Union", lamp, 0.72f);
                }
                if (ossuaryTick == 96)
                {
                    Vector2 aim = To(P + V * 10f - C);
                    SpawnOssuaryCrescent(C, aim * 17.5f, 265f);
                }
                if (ossuaryTick >= 140) { NextOssuaryMove(); return; }
                break;

            case OssuaryState.GrandApocalypse:
                // Act III Ultimate: 6-LANTERN HEXAGONAL FRESNEL LASER PRISON + 104px MAIN TURRET SWEEP + RADIAL SPEARS!
                goal = P.X - 320f * side;
                pace = 3.8f;
                if (ossuaryTick == 8)
                {
                    // Outer 4 lanterns forming a monumental cathedral frame across the sky!
                    for (int i = 0; i < 4; i++)
                    {
                        float ox = (i - 1.5f) * 320f;
                        float oy = (i == 0 || i == 3) ? -320f : -385f;
                        Vector2 lpos = P + new Vector2(ox, oy);
                        int sweepDir = (i < 2) ? 1 : -1;
                        float ang = To(P - lpos).ToRotation() - 0.36f * sweepDir;
                        SpawnOssuaryBeam(lpos, ang, 0.78f * sweepDir, 2200f, 90f, 44, 58, 16, OssuaryBeamKind.HangingLantern, 0);
                    }
                    Aria("Union", C, 0.85f);
                }
                if (ossuaryTick == 56)
                {
                    // Inner 2 flanking cyan-gold lanterns + massive 104px main turret sweep!
                    for (int s = -1; s <= 1; s += 2)
                    {
                        Vector2 lpos = P + new Vector2(s * 540f, -155f);
                        SpawnOssuaryBeam(lpos, To(P - lpos).ToRotation() + 0.28f * s, -0.62f * s, 2200f, 86f, 40, 56, 16, OssuaryBeamKind.HangingLantern, 1);
                    }
                    SpawnOssuaryBeam(lamp, To(P - lamp).ToRotation() - 0.62f * side, 1.24f * side, 2250f, 104f, 40, 64, 16, OssuaryBeamKind.TurretMain, 0, true);
                    Aria("Keep", lamp, 0.78f);
                }
                if (ossuaryTick is 96 or 132)
                {
                    int n = 14;
                    float off = ossuaryTick * 0.04f;
                    for (int i = 0; i < n; i++)
                    {
                        float a = off + i * Tau / n;
                        SpawnOssuarySpear(lamp, a.ToRotationVector2() * 14.5f, 0.012f * (ossuaryTick == 96 ? 1 : -1));
                    }
                }
                if (ossuaryTick == 156) LaunchStarfallWave(side, 9, 102f, 13.5f);
                if (ossuaryTick >= 198) { NextOssuaryMove(); return; }
                break;

            case OssuaryState.CataclysmPillars:
                // Act III: Dual alternating waves of 14 sky-piercing molten reef pillars + 3 huge crescent slashes!
                if (ossuaryTick == 10 && Grounded)
                {
                    GroundLeap(16.4f);
                    ossuaryAirborne = true;
                    Aria("Swell", C, 0.68f);
                }
                if (ossuaryAirborne && Grounded && ossuaryTick > 28)
                {
                    ossuaryAirborne = false;
                    lastLanding = Tick - 1;
                    zTarget = NPC.Bottom;
                    AbyssalCinema.SpawnShockwave(zTarget, 28f, 380f, 24, AbyssalCinema.SolarGold, true);
                    AbyssalCinema.BurstNeedles(Tick * 29, zTarget, new Vector2(0f, -13f), AbyssalCinema.SolarGold, 44, 13.5f, 30, 16f, 0.26f);
                    AbyssalCinema.Punch(zTarget, Vector2.UnitY, 10f, 12);
                    LaunchPillarCascade(zTarget, 7, 136f, 26, 5);
                    Aria("Keep", zTarget, 0.80f);
                }
                if (ossuaryTick is 64 or 86 or 108)
                {
                    Vector2 aim = To(P + V * 10f - C);
                    SpawnOssuaryCrescent(C + aim * 40f, aim * 18.0f, 265f);
                    AbyssalCinema.BurstNeedles(Tick * 37, C, aim * 10f, AbyssalCinema.SolarGold, 16, 9f, 20, 14f, 0.05f);
                }
                if (ossuaryTick == 92) LaunchPillarCascade(new Vector2(P.X + 70f, NPC.Bottom.Y), 6, 152f, 28, 5);
                if (ossuaryTick >= 152) { NextOssuaryMove(); return; }
                break;
        }

        GroundWalk(goal, pace, grip);
        // Never stay stranded below the bridge deck: bound right back up onto the player's platform!
        if (Grounded && !ossuaryAirborne && NPC.Bottom.Y > P.Y + 120f)
        {
            GroundLeap(Math.Clamp(Sqrt(1.05f * (NPC.Bottom.Y - P.Y) + 44f), 14.5f, 24f));
            ossuaryAirborne = true;
            NPC.netUpdate = Authority;
        }
        if (Grounded) odometer += NPC.velocity.X;
        if (!Main.dedServ) Lighting.AddLight(lamp, D.Pearl.ToVector3() * 0.85f);
        ossuaryTick++;
    }

    internal static Vector2 ShoreFloor(Vector2 foot)
    {
        Vector2 start = foot - X(2, 34);
        var d = Collision.TileCollision(start, X(0, 65), 4, 2);
        if (d.Y >= 65) return foot;
        var slope = Collision.SlopeCollision(start + X(0, d.Y), X(0, 0.1f), 4, 2, 0.1f);
        return X(foot.X, slope.Y + 2);
    }

    void ClearOssuaryProjectiles()
    {
        foreach (var shot in Main.ActiveProjectiles)
        {
            if (shot.ModProjectile is OssuaryBeam or OssuaryPillar or OssuaryCrescent or OssuarySpear or OssuaryComet or GreatCircle
                && (int)shot.ai[0] == NPC.whoAmI)
                shot.Kill();
        }
    }

    bool OssuaryCheckDead()
    {
        if (ossuaryDeath >= 90) return true;
        if (ossuaryDeath < 0)
        {
            ossuaryDeath = 0;
            contact = dash = ossuaryAirborne = false;
            NPC.dontTakeDamage = true;
            ClearOssuaryProjectiles();
            AbyssalCinema.SpawnShockwave(BeaconPin(), 30f, 560f, 34, AbyssalCinema.SolarGold, true);
            AbyssalCinema.BurstNeedles(9999, BeaconPin(), new Vector2(0f, -6f), AbyssalCinema.AbyssalAzure, 60, 14f, 44, 16f, -0.08f);
            AbyssalCinema.TriggerFlash(0.32f, AbyssalCinema.SolarGold.Core);
            Aria("Union", C, 0.85f);
            NPC.netUpdate = Authority;
        }
        NPC.life = 1;
        return false;
    }

    void OssuaryDeathTick()
    {
        NPC.timeLeft = 750;
        GroundWalk(C.X, 0f, 0.85f);
        if (ossuaryDeath % 4 == 0 && ossuaryDeath < 76)
            AbyssalCinema.BurstNeedles(ossuaryDeath * 43, BeaconPin(), new Vector2(0f, -8f), ossuaryDeath % 8 == 0 ? AbyssalCinema.SolarGold : AbyssalCinema.AbyssalAzure, 8, 9f, 30, 14f, -0.10f);
        NPC.Opacity = 1f - EaseInCubic(Unit((ossuaryDeath - 54) / 36f));
        ossuaryDeath++;
        if (ossuaryDeath >= 90 && Authority)
        {
            NPC.life = 0;
            NPC.checkDead();
            NPC.netUpdate = true;
        }
    }
}
