using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.Filigree;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal enum MeridianState : byte
{
    Intro = 0,
    PhaseShift = 1,
    CompassRose = 2,        // Shape 1: Nested rotating CompassVane Wind Rose + False North Snap!
    ConstellationChain = 3, // Shape 3: Real star-chart Firmament polylines + CompassVane Fuse + Vanefire blades!
    SextantCaliper = 4,     // Shape 4: Winged SextantSail + graduated Vane arc snapping shut!
    CoriolisWinds = 5,      // Shape 5: Twin Noctant Wind-Poles launching S-curve Coriolis Vanefire plumes!
    MercatorLattice = 6,    // Shape 2: Curved Mercator globe grid + Firmament nodes + Noctant Doldrums safe eye!
    BurningRhumbLines = 7   // Shape 6: Act III Finale — 6 logarithmic spiral beams + 137.5° Golden-Angle Vanes!
}

/// <summary>
/// Tier-17 Endgame Celestial Cartography AI for Boss 17 (Meridian / 无北之仪).
/// Built EXCLUSIVELY with Boss 17's own bespoke baroque nautical-astronomy assets & TideFX shaders.
/// </summary>
public abstract partial class TideLord
{
    MeridianState meridianState = MeridianState.Intro;
    int meridianTick;
    int meridianCycle;
    int meridianSide = 1;
    int meridianDeath = -1;
    bool meridianLoot;

    float meridianFalseNorth = -PI * 0.5f;
    float meridianNorthFlash;
    Vector2 meridianWindAnchor;
    float meridianGoldenAngle;

    internal bool MeridianGone => escaping != 0;
    internal bool MeridianDeathFreeze => meridianDeath >= 24;

    void WriteMeridian(BinaryWriter w)
    {
        w.Write((byte)meridianState);
        w.Write((short)Math.Clamp(meridianTick, -100, 30000));
        w.Write((byte)Math.Clamp(meridianCycle, 0, 255));
        w.Write((sbyte)meridianSide);
        w.Write((short)Math.Clamp(meridianDeath, -1, 300));
        w.Write(meridianFalseNorth);
        w.Write(meridianNorthFlash);
        w.WriteVector2(meridianWindAnchor);
    }

    void ReadMeridian(BinaryReader r)
    {
        byte st = r.ReadByte();
        int tk = r.ReadInt16();
        int cy = r.ReadByte();
        int sd = r.ReadSByte();
        int dt = r.ReadInt16();
        float fn = r.ReadSingle();
        float nf = r.ReadSingle();
        Vector2 wa = r.ReadVector2();
        if (Authority || st > (byte)MeridianState.BurningRhumbLines || !float.IsFinite(fn + nf + wa.X + wa.Y))
            return;
        meridianState = (MeridianState)st;
        meridianTick = tk;
        meridianCycle = cy;
        meridianSide = sd >= 0 ? 1 : -1;
        meridianDeath = dt;
        meridianFalseNorth = fn;
        meridianNorthFlash = nf;
        meridianWindAnchor = wa;
    }

    // ==================== LIFECYCLE & CLEANUP ====================

    bool MeridianCheckDead()
    {
        if (meridianLoot) return true;
        if (meridianDeath < 0)
        {
            meridianDeath = 0;
            NPC.life = 1;
            NPC.dontTakeDamage = true;
            NPC.velocity *= 0.2f;
            ClearMeridianProjectiles(true);
            if (SurgeFragments.Observe)
            {
                Aria("Union", C, 0.80f);
                if (!Glass.Quiet)
                    TideFX.Spray(91701, C - Main.screenPosition, Vector2.Zero, Sigil.Shard, Aureole.Summer, 28, 8.8f, 30, 15f, 0.08f);
            }
            if (Authority) NPC.netUpdate = true;
        }
        return false;
    }

    void MeridianDeathTick()
    {
        meridianDeath++;
        NPC.dontTakeDamage = true;
        NPC.velocity *= 0.90f;
        contact = dash = false;

        if (SurgeFragments.Observe && !Glass.Quiet)
        {
            Vector2 sc = C - Main.screenPosition;
            if (meridianDeath % 7 == 0 && meridianDeath < 68)
            {
                float a = meridianDeath * 1.17f;
                TideFX.Spray(91800 + meridianDeath, sc + U(a) * 44f, U(a) * 4.5f,
                    (meridianDeath & 1) == 0 ? Sigil.Shard : Sigil.SharpSpark,
                    (meridianDeath & 1) == 0 ? Aureole.Summer : Aureate, 8, 7.6f, 24, 13f, 0.05f);
            }
            if (meridianDeath == 68)
            {
                Aria("Swell", C, 0.85f);
                TideFX.Spray(91900, sc, Vector2.Zero, Sigil.Shard, Aureole.Summer, 36, 10.5f, 34, 16f, 0.08f);
                TideFX.Spray(91901, sc, Vector2.Zero, Sigil.SharpSpark, Aureole.Winter, 28, 9.2f, 30, 14f, 0.04f);
            }
        }

        NPC.Opacity = 1f - EaseInOutQuint((meridianDeath - 60) / 30f);
        if (meridianDeath >= 92 && Authority)
        {
            meridianLoot = true;
            NPC.life = 0;
            NPC.checkDead();
            NPC.netUpdate = true;
        }
    }

    void ClearMeridianProjectiles(bool sparks = false)
    {
        foreach (var p in Main.ActiveProjectiles)
        {
            if (p.ModProjectile is (MeridianNeedle or MeridianLattice or MeridianConstellation or MeridianSextant or MeridianFeather or MeridianRhumbSpiral or Echo)
                && (int)p.ai[0] == NPC.whoAmI)
            {
                if (sparks && SurgeFragments.Observe && !Glass.Quiet && p.ModProjectile is (MeridianNeedle or MeridianFeather))
                    TideFX.Spray(p.identity, p.Center - Main.screenPosition, Vector2.Zero, Sigil.SharpSpark, Aureate, 3, 4.2f, 14, 9f);
                if (Authority) p.Kill();
            }
        }
    }

    int MeridianDamage(float mult = 1f)
        => Math.Max(28, (int)(D.Contact * 0.50f * mult * (Main.masterMode ? 0.57f : Expert ? 0.69f : 1f)));

    void EnterMeridianState(MeridianState next)
    {
        meridianState = next;
        meridianTick = 0;
        if (Authority) NPC.netUpdate = true;
    }

    void ShiftFalseNorth(float newAngle)
    {
        meridianFalseNorth = MathHelper.WrapAngle(newAngle);
        meridianNorthFlash = 1f;
        if (SurgeFragments.Observe)
        {
            if (!Glass.Quiet)
                TideFX.Spray(Tick * 17 + 7, C + U(meridianFalseNorth) * 140f - Main.screenPosition,
                    U(meridianFalseNorth) * 6f, Sigil.SharpSpark, Aureate, 10, 6.4f, 20, 12f);
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.54f, Pitch = 0.24f }, C);
        }
        if (Authority) NPC.netUpdate = true;
    }

    // ==================== SPAWN HELPERS ====================

    void SpawnMeridianRose(Vector2 center, int petals, float radius, float spin, int expand, int holdLock, float snapBearing, float speed, int paletteId, float phaseOffset = 0f)
    {
        if (!Authority) return;
        int dmg = MeridianDamage(0.92f);
        for (int i = 0; i < petals; i++)
        {
            float startAng = phaseOffset + i * Tau / petals;
            int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), center, Vector2.Zero,
                ModContent.ProjectileType<MeridianNeedle>(), dmg, 0f, -1, NPC.whoAmI, (int)MeridianNeedleMode.CompassRose, paletteId);
            if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is MeridianNeedle n)
                n.PrimeRose(center, startAng, radius, spin, expand, holdLock, snapBearing, speed);
        }
    }

    void SpawnGoldenNeedle(Vector2 start, Vector2 vel, int paletteId)
    {
        if (!Authority) return;
        int dmg = MeridianDamage(0.88f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), start, vel,
            ModContent.ProjectileType<MeridianNeedle>(), dmg, 0f, -1, NPC.whoAmI, (int)MeridianNeedleMode.GoldenAngle, paletteId);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is MeridianNeedle n)
            n.PrimeGolden(start, vel);
    }

    void SpawnMercatorLattice(Vector2 center, float spanX, float spanY, float shear, int safeC, int safeR, int warn = 34, int live = 54, int fade = 18)
    {
        if (!Authority) return;
        int dmg = MeridianDamage(1.06f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), center, Vector2.Zero,
            ModContent.ProjectileType<MeridianLattice>(), dmg, 0f, -1, NPC.whoAmI);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is MeridianLattice lat)
            lat.Prime(center, spanX, spanY, shear, safeC, safeR, warn, live, fade);
    }

    void SpawnConstellation(Vector2 center, float scale, float rot, int pattern, int warn = 22, int ticksPerSeg = 10)
    {
        if (!Authority) return;
        int dmg = MeridianDamage(1.02f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), center, Vector2.Zero,
            ModContent.ProjectileType<MeridianConstellation>(), dmg, 0f, -1, NPC.whoAmI, pattern);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is MeridianConstellation c)
            c.Prime(center, scale, rot, pattern, warn, ticksPerSeg);
    }

    void SpawnSextant(Vector2 origin, float aimAngle, float rad = 450f, int warn = 26, int snap = 20, int fade = 16)
    {
        if (!Authority) return;
        int dmg = MeridianDamage(1.04f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, Vector2.Zero,
            ModContent.ProjectileType<MeridianSextant>(), dmg, 0f, -1, NPC.whoAmI);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is MeridianSextant sx)
            sx.Prime(origin, aimAngle, rad, warn, snap, fade);
    }

    void SpawnCoriolisFeather(Vector2 start, Vector2 vel, float curl, int flipTick, int paletteId = 0)
    {
        if (!Authority) return;
        int dmg = MeridianDamage(0.90f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), start, vel,
            ModContent.ProjectileType<MeridianFeather>(), dmg, 0f, -1, NPC.whoAmI, 0, paletteId);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is MeridianFeather f)
            f.Prime(start, vel, curl, flipTick);
    }

    void SpawnRhumbSpiral(Vector2 origin, float startAngle, float spin, float bCoeff = 0.25f, float maxR = 960f, int warn = 34, int active = 132, int fade = 22)
    {
        if (!Authority) return;
        int dmg = MeridianDamage(1.12f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), origin, Vector2.Zero,
            ModContent.ProjectileType<MeridianRhumbSpiral>(), dmg, 0f, -1, NPC.whoAmI);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is MeridianRhumbSpiral sp)
            sp.Prime(origin, startAngle, spin, bCoeff, maxR, warn, active, fade);
    }

    // ==================== MAIN ENTRY ====================

    void MeridianAI()
    {
        if (Tick == 0 && Phase == 0 && meridianState == MeridianState.Intro && meridianTick == 0)
        {
            Mark = P + X(0, -230f);
            meridianWindAnchor = P + X(0, -80f);
            NPC.Opacity = 0.04f;
            meridianFalseNorth = -PI * 0.5f;
            meridianNorthFlash = 0f;
            if (!Main.dedServ)
            {
                TideHud.Announce(Index);
                SoundEngine.PlaySound(Soundboard.Overture, C);
            }
            if (Authority) NPC.netUpdate = true;
        }

        if (Authority && meridianState != MeridianState.Intro && meridianState != MeridianState.PhaseShift)
        {
            float hp = NPC.life / (float)Math.Max(1, NPC.lifeMax);
            if (Phase == 0 && hp <= Threshold(16, 0))
            {
                NPC.ai[1] = 1f;
                meridianCycle = 0;
                ClearMeridianProjectiles(true);
                EnterMeridianState(MeridianState.PhaseShift);
            }
            else if (Phase == 1 && hp <= Threshold(16, 1))
            {
                NPC.ai[1] = 2f;
                meridianCycle = 0;
                ClearMeridianProjectiles(true);
                EnterMeridianState(MeridianState.PhaseShift);
            }
        }

        if (!Main.dedServ && lastMusicStage != Phase)
        {
            int next = MusicLoader.GetMusicSlot(Mod, Songbook.Key(Index, Phase));
            if (next > 0) Music = next;
            lastMusicStage = Phase;
        }

        meridianNorthFlash = Max(0f, meridianNorthFlash - 0.028f);
        NPC.defense = D.Armor;
        NPC.dontTakeDamage = meridianState == MeridianState.Intro || meridianState == MeridianState.PhaseShift;
        NPC.spriteDirection = C.X < P.X ? 1 : -1;

        MeridianState prev = meridianState;
        switch (meridianState)
        {
            case MeridianState.Intro: RunMeridianIntro(); break;
            case MeridianState.PhaseShift: RunMeridianPhaseShift(); break;
            case MeridianState.CompassRose: RunCompassRose(); break;
            case MeridianState.ConstellationChain: RunConstellationChain(); break;
            case MeridianState.SextantCaliper: RunSextantCaliper(); break;
            case MeridianState.CoriolisWinds: RunCoriolisWinds(); break;
            case MeridianState.MercatorLattice: RunMercatorLattice(); break;
            case MeridianState.BurningRhumbLines: RunBurningRhumbLines(); break;
        }

        if (meridianState == prev) meridianTick++;
        NPC.ai[0]++;
        NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.0055f, -0.16f, 0.16f), 0.12f);

        if (Authority && meridianTick % 45 == 0) NPC.netUpdate = true;

        if (!Main.dedServ)
        {
            Vector3 light = Phase switch
            {
                0 => new Vector3(0.55f, 0.85f, 1.05f),
                1 => new Vector3(1.05f, 0.85f, 0.52f),
                _ => new Vector3(1.16f, 0.60f, 0.32f)
            };
            Lighting.AddLight(C, light);
        }
    }

    void PickNextMeridianAttack()
    {
        meridianSide = -meridianSide;
        MeridianState next;
        if (Phase == 0)
        {
            next = (meridianCycle % 4) switch
            {
                0 => MeridianState.CompassRose,
                1 => MeridianState.ConstellationChain,
                2 => MeridianState.SextantCaliper,
                _ => MeridianState.CoriolisWinds
            };
        }
        else if (Phase == 1)
        {
            next = (meridianCycle % 4) switch
            {
                0 => MeridianState.MercatorLattice,
                1 => MeridianState.CompassRose,
                2 => MeridianState.ConstellationChain,
                _ => MeridianState.CoriolisWinds
            };
        }
        else
        {
            next = (meridianCycle % 4) switch
            {
                0 => MeridianState.BurningRhumbLines,
                1 => MeridianState.MercatorLattice,
                2 => MeridianState.CompassRose,
                _ => MeridianState.SextantCaliper
            };
        }
        meridianCycle++;
        EnterMeridianState(next);
    }

    // ==================== INTRO & PHASE SHIFT ====================

    void RunMeridianIntro()
    {
        NPC.Opacity = EaseOutExpo(meridianTick / 32f);
        Move(P + X(0, -230f), 18f, 0.14f);

        if (meridianTick == 18 && SurgeFragments.Observe && !Glass.Quiet)
            TideFX.Spray(17001, C - Main.screenPosition, Vector2.Zero, Sigil.SharpSpark, Aureole.Winter, 18, 7.2f, 22, 13f);

        if (meridianTick >= 36)
        {
            NPC.Opacity = 1f;
            PickNextMeridianAttack();
        }
    }

    void RunMeridianPhaseShift()
    {
        Move(P + X(0, -215f), 19f, 0.14f);
        NPC.Opacity = 1f;

        if (meridianTick == 1)
        {
            Spectrum pal = Phase >= 2 ? Aureole.Summer : Aureate;
            if (SurgeFragments.Observe)
            {
                Aria(Phase >= 2 ? "Swell" : "Union", C, 0.80f);
                if (!Glass.Quiet)
                    TideFX.Spray(17100 + Phase, C - Main.screenPosition, Vector2.Zero, Sigil.Shard, pal, 24, 9.2f, 26, 14f, 0.06f);
            }
            ShiftFalseNorth(Phase >= 2 ? (P - C).ToRotation() : 0f);
        }

        if (meridianTick >= 42)
            PickNextMeridianAttack();
    }

    // ==================== ATTACK 1: COMPASS ROSE + FALSE NORTH SNAP ====================

    void RunCompassRose()
    {
        float sway = Sin(meridianTick * 0.055f) * 90f;
        Move(P + X(meridianSide * 290f + sway, -195f), 15.5f, 0.10f);

        int rosePetals = Phase switch { 0 => 8, 1 => 12, _ => 14 };
        int palOuter = Phase >= 2 ? 2 : 0;
        int palInner = 1;

        if (meridianTick == 8)
        {
            float bear = (P + V * 14f - C).ToRotation();
            ShiftFalseNorth(bear);
            SpawnMeridianRose(C, rosePetals, 205f, 0.062f * meridianSide, 22, 20, meridianFalseNorth, 15.2f + Phase * 1.4f, palOuter, 0f);
        }

        if (meridianTick == 22)
        {
            float innerSnap = meridianFalseNorth + (Phase >= 1 ? 0.42f * meridianSide : 0.24f * meridianSide);
            SpawnMeridianRose(C, Math.Max(8, rosePetals - 2), 132f, -0.075f * meridianSide, 18, 20, innerSnap, 14.0f + Phase * 1.3f, palInner, PI / rosePetals);
        }

        if (meridianTick == 56)
        {
            Vector2 flankCenter = P + X(-meridianSide * 310f, -155f);
            float jumpBear = (P - flankCenter).ToRotation();
            ShiftFalseNorth(jumpBear);
            SpawnMeridianRose(flankCenter, rosePetals, 185f, -0.068f * meridianSide, 20, 18, jumpBear, 15.8f + Phase * 1.4f, Phase >= 2 ? 2 : 1, 0.2f);
        }

        if (Phase >= 2 && meridianTick == 84)
        {
            float downBear = (P - C).ToRotation();
            ShiftFalseNorth(downBear);
            SpawnMeridianRose(C, 12, 165f, 0.08f * meridianSide, 18, 16, downBear, 17.5f, 2, 0.15f);
        }

        int dur = Phase >= 2 ? 122 : 112;
        if (meridianTick >= dur) PickNextMeridianAttack();
    }

    // ==================== ATTACK 2: MERCATOR GLOBE LATTICE + SHEAR FOLD ====================

    void RunMercatorLattice()
    {
        Move(P + X(meridianSide * 260f, -210f), 15f, 0.10f);

        if (meridianTick == 8)
        {
            Vector2 chartCenter = P + X(Math.Clamp(V.X * 14f, -140f, 140f), -45f);
            int safeC = meridianSide > 0 ? 1 : -1;
            int safeR = (meridianCycle & 1) == 0 ? 0 : -1;
            SpawnMercatorLattice(chartCenter, 920f, 560f, meridianSide, safeC, safeR, warn: 34, live: 54, fade: 18);
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.52f, Pitch = -0.18f }, chartCenter);
        }

        if (meridianTick == 44)
        {
            if (Phase >= 2)
                SpawnSextant(C, (P - C).ToRotation(), 470f, warn: 26, snap: 18, fade: 14);
            else
                SpawnMeridianRose(C, 8, 150f, 0.065f * meridianSide, 18, 18, (P - C).ToRotation(), 14.5f, 1, 0f);
        }

        if (Phase >= 2 && meridianTick == 76)
        {
            Vector2 chartCenter2 = P + X(0, -35f);
            SpawnMercatorLattice(chartCenter2, 960f, 580f, -meridianSide, -meridianSide, 0, warn: 30, live: 48, fade: 16);
        }

        int dur = Phase >= 2 ? 150 : 118;
        if (meridianTick >= dur) PickNextMeridianAttack();
    }

    // ==================== ATTACK 3: CONSTELLATION FUSE CHAIN ====================

    void RunConstellationChain()
    {
        float sweepX = MathHelper.Lerp(-320f * meridianSide, 320f * meridianSide, EaseInOutQuint(Unit(meridianTick / 100f)));
        Move(P + X(sweepX, -225f), 17f, 0.12f);

        if (meridianTick == 10)
        {
            int pat = (meridianCycle + Phase) & 3;
            Vector2 chartCenter = P + X(meridianSide * 40f, -55f);
            SpawnConstellation(chartCenter, 235f, meridianSide * 0.14f, pat, warn: 22, ticksPerSeg: Phase >= 1 ? 9 : 10);
        }

        if (meridianTick == 54)
        {
            int pat2 = (meridianCycle + Phase + 2) & 3;
            Vector2 chartCenter2 = P + X(-meridianSide * 55f, -45f);
            SpawnConstellation(chartCenter2, 245f, -meridianSide * 0.18f, pat2, warn: 20, ticksPerSeg: Phase >= 1 ? 8 : 10);
        }

        if (Phase >= 1 && meridianTick == 72)
            SpawnSextant(C, (P - C).ToRotation(), 440f, warn: 26, snap: 18, fade: 14);

        int dur = Phase >= 1 ? 124 : 110;
        if (meridianTick >= dur) PickNextMeridianAttack();
    }

    // ==================== ATTACK 4: SEXTANT CALIPER SCISSOR ====================

    void RunSextantCaliper()
    {
        bool secondHalf = meridianTick >= 54;
        int flank = secondHalf ? -meridianSide : meridianSide;
        Vector2 vantage = P + X(flank * 335f, secondHalf ? -145f : -95f);
        Move(vantage, 20f, 0.15f);
        if (meridianTick is >= 48 and <= 64) dash = true;

        if (meridianTick == 10)
            SpawnSextant(C, (P - C).ToRotation(), 465f, warn: 26, snap: 20, fade: 15);

        if (meridianTick == 58)
            SpawnSextant(C, (P - C).ToRotation(), 475f, warn: 24, snap: 18, fade: 15);

        if (Phase >= 2 && meridianTick == 40)
        {
            for (int i = 0; i < 8; i++)
            {
                float a = (P - C).ToRotation() + (i - 3.5f) * 0.28f;
                SpawnGoldenNeedle(C, U(a) * 14.5f, 2);
            }
        }

        if (meridianTick >= 106) PickNextMeridianAttack();
    }

    // ==================== ATTACK 5: TWIN NOCTANT POLES & S-CURVE CORIOLIS PLUMES ====================

    void RunCoriolisWinds()
    {
        if (meridianTick == 0)
            meridianWindAnchor = P + X(0, -90f);

        float orbA = meridianTick * 0.042f * meridianSide;
        Move(meridianWindAnchor + X(250f * Cos(orbA), -120f + 85f * Sin(orbA)), 17f, 0.12f);

        // Twin floating Noctant Wind-Poles (left = Cyan, right = Gold) emit opposing S-curve Vanefire plumes!
        if (meridianTick is 16 or 44 or 72)
        {
            int count = Phase >= 1 ? 6 : 5;
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 pole = meridianWindAnchor + X(440f * side, 110f * Sin(meridianTick * 0.055f + side));
                float aim = (P - pole).ToRotation();
                for (int i = 0; i < count; i++)
                {
                    float u = (i / (float)(count - 1)) - 0.5f;
                    float ang = aim + u * 1.45f;
                    float spd = 11.2f + Abs(u) * 1.6f + Phase * 1.0f;
                    // Mid-flight Coriolis S-curve reversal at tick 30 (Cyan -> Gold flash!)
                    SpawnCoriolisFeather(pole, U(ang) * spd, 0.015f * side, flipTick: 30, paletteId: side < 0 ? 0 : 1);
                }
            }
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.52f, Pitch = 0.25f }, C);
        }

        if (meridianTick >= 116) PickNextMeridianAttack();
    }

    // ==================== ATTACK 6 (ACT III FINALE): BURNING RHUMB-LINE LOGARITHMIC SPIRALS ====================

    void RunBurningRhumbLines()
    {
        Move(P + X(0, -195f), 14f, 0.10f);

        if (meridianTick == 8)
        {
            ShiftFalseNorth(-PI * 0.5f);
            const int arms = 6;
            float spin = 0.022f * meridianSide;
            for (int i = 0; i < arms; i++)
            {
                float a = i * Tau / arms + 0.26f;
                SpawnRhumbSpiral(C, a, spin, bCoeff: 0.26f * meridianSide, maxR: 960f, warn: 34, active: 132, fade: 22);
            }
            if (SurgeFragments.Observe)
            {
                Aria("Swell", C, 0.82f);
                if (!Glass.Quiet)
                    TideFX.Spray(17901, C - Main.screenPosition, Vector2.Zero, Sigil.Shard, Aureole.Summer, 22, 8.6f, 26, 14f, 0.06f);
            }
        }

        if (meridianTick >= 46 && meridianTick <= 164 && (meridianTick - 46) % 7 == 0)
        {
            const float goldenRad = 2.39996323f;
            for (int k = 0; k < 2; k++)
            {
                meridianGoldenAngle = MathHelper.WrapAngle(meridianGoldenAngle + goldenRad);
                Vector2 dir = U(meridianGoldenAngle);
                SpawnGoldenNeedle(C + dir * 42f, dir * 11.2f, k == 0 ? 2 : 1);
            }
        }

        if (meridianTick == 108 && SurgeFragments.Observe)
            ShiftFalseNorth(PI * 0.5f);

        if (meridianTick >= 192) PickNextMeridianAttack();
    }
}
