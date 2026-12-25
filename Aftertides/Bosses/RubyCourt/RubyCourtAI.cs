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

internal enum RubyCourtState : byte
{
    Intro = 0,
    PhaseShift = 1,
    GrandFanDance = 2,      // Act I/III: 120° GrandFanArc sweeping flourishes + boomerang Undertow Roses!
    SpotlightCoral = 3,     // Act I/II: Ballroom spotlights -> erupting CoralSpire checkered tiles!
    VelvetUndertow = 4,     // Act I/II: Rolling crimson velvet skirt-wave across the pier + reversed Undertow Roses!
    PasDeDeuxRope = 5,      // Act II/III Signature: RubyCourt + Coral Partner swing 3/4 Waltz Velvet Jump-Rope Ribbon!
    MarionetteThreads = 6,  // Act II/III: 5 Slack Velvet Strings [SAFE] -> Snap Taut Violin Strings -> Fan-Snipped!
    ChandelierBallroom = 7, // Act II/III: 3 Gothic Coral Chandeliers plummet & shatter into flanking CoralSpires!
    GrandOperaFinale = 8    // Act III Climax: 3-Movement Opera (Velvet Wave + Chandeliers -> Twin Phantoms + Fans -> Inward Rose Vortex!)
}

/// <summary>
/// Volume 3 Final Boss AI for Boss 15 (RubyCourt / 绯潮女爵 — The Vermilion Court).
/// ZERO turret lasers, ZERO copy-paste circle pinwheels!
/// Three-Act Sunken Ballroom Opera featuring an autonomous Coral Dance Partner (Pas de Deux),
/// 3/4 Waltz Jump-Rope Ribbons, Slack-to-Taut Marionette Strings, 120° Grand Fans,
/// Checkered Spotlight Coral Spires, Rolling Velvet Skirt-Waves, and Plummeting Gothic Chandeliers!
/// </summary>
public abstract partial class TideLord
{
    RubyCourtState rubyState = RubyCourtState.Intro;
    int rubyTick;
    int rubyCycle;
    int rubySide = 1;
    int rubyDeath = -1;
    bool rubyLoot;

    Vector2 rubyDashFrom, rubyDashTo, rubyArenaAnchor;
    float rubyDashWarn;
    float rubyFloorY;

    // Autonomous Coral Dance Partner state (awakens in Act II!)
    bool rubyPartnerActive, rubySecondPartnerActive;
    Vector2 rubyPartnerPos, rubySecondPartnerPos;
    int rubyPartnerFacing = -1;
    float rubyPartnerAlpha;

    internal bool RubyCourtGone => escaping != 0;
    internal bool RubyCourtDeathFreeze => rubyDeath >= 24;
    internal bool RubyPartnerActive => rubyPartnerActive;
    internal Vector2 RubyPartnerPos => rubyPartnerPos;

    void WriteRubyCourt(BinaryWriter w)
    {
        w.Write((byte)rubyState);
        w.Write((short)Math.Clamp(rubyTick, -100, 30000));
        w.Write((byte)Math.Clamp(rubyCycle, 0, 255));
        w.Write((sbyte)rubySide);
        w.Write((short)Math.Clamp(rubyDeath, -1, 300));
        w.WriteVector2(rubyDashFrom);
        w.WriteVector2(rubyDashTo);
        w.WriteVector2(rubyArenaAnchor);
        w.Write(rubyDashWarn);
        w.Write(rubyPartnerActive);
        w.Write(rubySecondPartnerActive);
        w.WriteVector2(rubyPartnerPos);
        w.WriteVector2(rubySecondPartnerPos);
        w.Write((sbyte)rubyPartnerFacing);
        w.Write(rubyPartnerAlpha);
    }

    void ReadRubyCourt(BinaryReader r)
    {
        byte st = r.ReadByte();
        int tk = r.ReadInt16();
        int cy = r.ReadByte();
        int sd = r.ReadSByte();
        int dt = r.ReadInt16();
        Vector2 df = r.ReadVector2(), dTo = r.ReadVector2(), aa = r.ReadVector2();
        float dw = r.ReadSingle();
        bool pa = r.ReadBoolean(), spa = r.ReadBoolean();
        Vector2 pp = r.ReadVector2(), spp = r.ReadVector2();
        int pf = r.ReadSByte();
        float pal = r.ReadSingle();
        if (Authority || st > (byte)RubyCourtState.GrandOperaFinale || !float.IsFinite(df.X + df.Y + dTo.X + dTo.Y + aa.X + aa.Y + dw + pp.X + pp.Y + spp.X + spp.Y + pal))
            return;
        rubyState = (RubyCourtState)st;
        rubyTick = tk;
        rubyCycle = cy;
        rubySide = sd >= 0 ? 1 : -1;
        rubyDeath = dt;
        rubyDashFrom = df;
        rubyDashTo = dTo;
        rubyArenaAnchor = aa;
        rubyDashWarn = dw;
        rubyPartnerActive = pa;
        rubySecondPartnerActive = spa;
        rubyPartnerPos = pp;
        rubySecondPartnerPos = spp;
        rubyPartnerFacing = pf >= 0 ? 1 : -1;
        rubyPartnerAlpha = pal;
    }

    // ==================== LIFECYCLE & CLEANUP ====================

    bool RubyCourtCheckDead()
    {
        if (rubyLoot) return true;
        if (rubyDeath < 0)
        {
            rubyDeath = 0;
            rubyDashWarn = 0f;
            rubyPartnerActive = false;
            rubySecondPartnerActive = false;
            NPC.life = 1;
            NPC.dontTakeDamage = true;
            NPC.velocity *= 0.2f;
            ClearRubyCourtProjectiles(true);
            if (SurgeFragments.Observe)
            {
                if (!Main.dedServ) SoundEngine.PlaySound(Soundboard.SeaGlass, C);
                if (!Glass.Quiet)
                    TideFX.Spray(91501, C - Main.screenPosition, new Vector2(0f, -2.5f), Sigil.Petal, RubyPal.Vermilion, 32, 7.8f, 36, 14f, -0.03f);
            }
            if (Authority) NPC.netUpdate = true;
        }
        return false;
    }

    void RubyCourtDeathTick()
    {
        rubyDeath++;
        NPC.dontTakeDamage = true;
        if (rubyDeath < 58)
            Move(P + X(0f, -125f), 7.5f, 0.085f);
        else
            NPC.velocity *= 0.88f;
        contact = dash = false;

        if (SurgeFragments.Observe && !Glass.Quiet)
        {
            Vector2 sc = C - Main.screenPosition;
            if (rubyDeath % 6 == 0 && rubyDeath < 68)
            {
                float a = rubyDeath * 1.19f;
                TideFX.Spray(91510 + rubyDeath, sc + U(a) * 48f, new Vector2(Cos(a) * 2.4f, -3.6f),
                    Sigil.Petal, (rubyDeath & 1) == 0 ? RubyPal.Vermilion : RubyPal.Champagne, 7, 5.2f, 32, 13f, -0.04f);
            }
            if (rubyDeath == 68)
            {
                if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.72f, Pitch = 0.08f }, C);
                TideFX.Spray(91590, sc, new Vector2(0f, -4f), Sigil.Petal, RubyPal.Vermilion, 42, 8.6f, 40, 15f, -0.05f);
                TideFX.Spray(91591, sc, new Vector2(0f, -3f), Sigil.Shard, RubyPal.Champagne, 26, 7.6f, 32, 13f, -0.02f);
            }
        }

        NPC.Opacity = 1f - EaseInOutQuint((rubyDeath - 62) / 30f);
        if (rubyDeath >= 94 && Authority)
        {
            rubyLoot = true;
            NPC.life = 0;
            NPC.checkDead();
            NPC.netUpdate = true;
        }
    }

    void ClearRubyCourtProjectiles(bool petals = false)
    {
        foreach (var p in Main.ActiveProjectiles)
        {
            if (p.ModProjectile is (RubyGrandFan or RubyCoralSpire or RubyVelvetWave or RubyRibbonRope or RubyMarionetteThread or RubyChandelier or RubyUndertowRose or RubyClaspNeedle or Echo)
                && (int)p.ai[0] == NPC.whoAmI)
            {
                if (petals && SurgeFragments.Observe && !Glass.Quiet && p.ModProjectile is (RubyUndertowRose or RubyClaspNeedle))
                    TideFX.Spray(p.identity, p.Center - Main.screenPosition, Vector2.Zero, Sigil.Petal, RubyPal.Vermilion, 3, 4.0f, 18, 10f, -0.02f);
                if (Authority) p.Kill();
            }
        }
    }

    int RubyDamage(float mult = 1f)
        => Math.Max(25, (int)(D.Contact * 0.49f * mult * (Main.masterMode ? 0.57f : Expert ? 0.69f : 1f)));

    void EnterRubyState(RubyCourtState next)
    {
        rubyState = next;
        rubyTick = 0;
        rubyDashWarn = 0f;
        rubySecondPartnerActive = false;
        if (Authority) NPC.netUpdate = true;
    }

    float BallroomFloorY(float worldX = float.NaN)
    {
        float x = float.IsNaN(worldX) ? P.X : worldX;
        int tx = Math.Clamp((int)(x / 16f), 4, Main.maxTilesX - 5);
        int startTy = Math.Clamp((int)((P.Y - 32f) / 16f), 4, Main.maxTilesY - 5);
        int endTy = Math.Min(Main.maxTilesY - 5, startTy + 44);
        for (int ty = startTy; ty <= endTy; ty++)
        {
            Tile t = Main.tile[tx, ty];
            if (t != null && t.HasUnactuatedTile && (Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType]))
            {
                float y = ty * 16f;
                rubyFloorY = y;
                return y;
            }
        }
        if (rubyFloorY > 64f) return rubyFloorY;
        return Target.Bottom.Y + 4f;
    }

    // ==================== SPAWN HELPERS ====================

    void SpawnGrandFan(Vector2 at, float aimAngle, float sweep = 0.88f, float rad = 325f, int warn = 24, int sweepDur = 18, int followMode = 0, int paletteId = 0)
    {
        if (!Authority) return;
        int dmg = RubyDamage(1.04f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), at, Vector2.Zero,
            ModContent.ProjectileType<RubyGrandFan>(), dmg, 0f, -1, NPC.whoAmI, followMode, paletteId);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyGrandFan f)
            f.Prime(at, aimAngle, sweep, rad, warn, sweepDur, 16);
    }

    void SpawnCoralSpire(Vector2 floor, float height = 275f, float width = 124f, int warn = 30, int live = 26, int fade = 14)
    {
        if (!Authority) return;
        int dmg = RubyDamage(1.02f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), floor, Vector2.Zero,
            ModContent.ProjectileType<RubyCoralSpire>(), dmg, 0f, -1, NPC.whoAmI);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyCoralSpire cs)
            cs.Prime(floor, height, width, warn, live, fade);
    }

    void SpawnVelvetWave(Vector2 floorStart, int dir, float speed = 13.8f, float height = 162f, float width = 185f)
    {
        if (!Authority) return;
        int dmg = RubyDamage(1.04f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), floorStart, new Vector2(dir * speed, 0f),
            ModContent.ProjectileType<RubyVelvetWave>(), dmg, 0f, -1, NPC.whoAmI, dir);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyVelvetWave vw)
            vw.Prime(floorStart, dir * speed, C, height, width);
    }

    void SpawnRibbonRope(Vector2 start, Vector2 end, float bow = 64f, int warn = 20, int live = 28, int fade = 16)
    {
        if (!Authority) return;
        int dmg = RubyDamage(1.06f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), (start + end) * 0.5f, Vector2.Zero,
            ModContent.ProjectileType<RubyRibbonRope>(), dmg, 0f, -1, NPC.whoAmI);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyRibbonRope rr)
            rr.Prime(start, end, bow, warn, live, fade);
    }

    void SpawnMarionetteThread(Vector2 a, Vector2 b, float sag = 135f, int slack = 30, int taut = 22, int cut = 16)
    {
        if (!Authority) return;
        int dmg = RubyDamage(1.02f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), (a + b) * 0.5f, Vector2.Zero,
            ModContent.ProjectileType<RubyMarionetteThread>(), dmg, 0f, -1, NPC.whoAmI);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyMarionetteThread mt)
            mt.Prime(a, b, sag, slack, taut, cut);
    }

    void SpawnChandelier(Vector2 hangAt, float pierY, int warn = 28)
    {
        if (!Authority) return;
        int dmg = RubyDamage(1.08f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), hangAt, Vector2.Zero,
            ModContent.ProjectileType<RubyChandelier>(), dmg, 0f, -1, NPC.whoAmI);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyChandelier ch)
            ch.Prime(hangAt, pierY, warn);
    }

    void SpawnInwardRose(Vector2 center, float ang, float rad, float spin, int paletteId)
    {
        if (!Authority) return;
        int dmg = RubyDamage(0.92f);
        int idx = Projectile.NewProjectile(NPC.GetSource_FromAI(), center + U(ang) * rad, Vector2.Zero,
            ModContent.ProjectileType<RubyUndertowRose>(), dmg, 0f, -1, NPC.whoAmI, 1, paletteId);
        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyUndertowRose ur)
            ur.PrimeInwardSpiral(center, ang, rad, spin);
    }

    // ==================== MAIN ENTRY ====================

    void RubyCourtAI()
    {
        if (Tick == 0 && Phase == 0 && rubyState == RubyCourtState.Intro && rubyTick == 0)
        {
            Mark = P + X(0, -195f);
            rubyArenaAnchor = P + X(0, -165f);
            rubyFloorY = Target.Bottom.Y;
            rubyFloorY = BallroomFloorY(P.X);
            rubyPartnerActive = false;
            rubySecondPartnerActive = false;
            rubyPartnerPos = P + X(380f, -135f);
            rubyPartnerAlpha = 0f;
            NPC.Opacity = 0.04f;
            if (!Main.dedServ)
            {
                TideHud.Announce(Index);
                SoundEngine.PlaySound(Soundboard.Overture, C);
            }
            if (Authority) NPC.netUpdate = true;
        }

        // Phase transitions at 65% (Act II: Coral Partner Awakens!) and 30% (Act III: Endless Court Finale!)
        if (Authority && rubyState != RubyCourtState.Intro && rubyState != RubyCourtState.PhaseShift)
        {
            float hp = NPC.life / (float)Math.Max(1, NPC.lifeMax);
            if (Phase == 0 && hp <= Threshold(14, 0))
            {
                NPC.ai[1] = 1f;
                rubyCycle = 0;
                rubyArenaAnchor = P + X(0, -165f);
                ClearRubyCourtProjectiles(true);
                EnterRubyState(RubyCourtState.PhaseShift);
            }
            else if (Phase == 1 && hp <= Threshold(14, 1))
            {
                NPC.ai[1] = 2f;
                rubyCycle = 0;
                rubyArenaAnchor = P + X(0, -165f);
                ClearRubyCourtProjectiles(true);
                EnterRubyState(RubyCourtState.PhaseShift);
            }
        }

        if (!Main.dedServ && lastMusicStage != Phase)
        {
            int next = MusicLoader.GetMusicSlot(Mod, Songbook.Key(Index, Phase));
            if (next > 0) Music = next;
            lastMusicStage = Phase;
        }

        rubyDashWarn = Max(0f, rubyDashWarn - 0.06f);
        if (rubyPartnerActive)
            rubyPartnerAlpha = Min(1f, rubyPartnerAlpha + 0.055f);
        else
            rubyPartnerAlpha = Max(0f, rubyPartnerAlpha - 0.06f);

        NPC.defense = D.Armor;
        NPC.dontTakeDamage = rubyState == RubyCourtState.Intro || rubyState == RubyCourtState.PhaseShift;
        NPC.spriteDirection = C.X < P.X ? 1 : -1;

        RubyCourtState prev = rubyState;
        switch (rubyState)
        {
            case RubyCourtState.Intro: RunRubyIntro(); break;
            case RubyCourtState.PhaseShift: RunRubyPhaseShift(); break;
            case RubyCourtState.GrandFanDance: RunGrandFanDance(); break;
            case RubyCourtState.SpotlightCoral: RunSpotlightCoral(); break;
            case RubyCourtState.VelvetUndertow: RunVelvetUndertow(); break;
            case RubyCourtState.PasDeDeuxRope: RunPasDeDeuxRope(); break;
            case RubyCourtState.MarionetteThreads: RunMarionetteThreads(); break;
            case RubyCourtState.ChandelierBallroom: RunChandelierBallroom(); break;
            case RubyCourtState.GrandOperaFinale: RunGrandOperaFinale(); break;
        }

        if (rubyState == prev) rubyTick++;
        NPC.ai[0]++;
        NPC.rotation = MathHelper.Lerp(NPC.rotation, MathHelper.Clamp(NPC.velocity.X * 0.008f, -0.22f, 0.22f), 0.14f);

        if (Authority && rubyTick % 40 == 0) NPC.netUpdate = true;

        if (!Main.dedServ)
        {
            Vector3 light = Phase switch
            {
                0 => new Vector3(1.02f, 0.36f, 0.56f),
                1 => new Vector3(1.12f, 0.72f, 0.52f),
                _ => new Vector3(1.18f, 0.38f, 0.62f)
            };
            Lighting.AddLight(C, light);
            if (rubyPartnerActive) Lighting.AddLight(rubyPartnerPos, new Vector3(0.86f, 0.44f, 0.88f));
        }
    }

    void PickNextRubyAttack()
    {
        rubySide = -rubySide;
        RubyCourtState next;
        if (Phase == 0)
        {
            next = (rubyCycle % 3) switch
            {
                0 => RubyCourtState.GrandFanDance,
                1 => RubyCourtState.SpotlightCoral,
                _ => RubyCourtState.VelvetUndertow
            };
        }
        else if (Phase == 1)
        {
            next = (rubyCycle % 4) switch
            {
                0 => RubyCourtState.PasDeDeuxRope,
                1 => RubyCourtState.MarionetteThreads,
                2 => RubyCourtState.ChandelierBallroom,
                _ => RubyCourtState.VelvetUndertow
            };
        }
        else
        {
            next = (rubyCycle % 4) switch
            {
                0 => RubyCourtState.GrandOperaFinale,
                1 => RubyCourtState.PasDeDeuxRope,
                2 => RubyCourtState.MarionetteThreads,
                _ => RubyCourtState.ChandelierBallroom
            };
        }
        rubyCycle++;
        EnterRubyState(next);
    }

    // ==================== INTRO & OPERATIC PHASE SHIFTS ====================

    void RunRubyIntro()
    {
        NPC.Opacity = EaseOutExpo(rubyTick / 32f);
        Move(P + X(0, -195f), 17f, 0.14f);

        if (rubyTick == 18 && SurgeFragments.Observe && !Glass.Quiet)
            TideFX.Spray(15001, C - Main.screenPosition, Vector2.Zero, Sigil.Petal, RubyPal.Vermilion, 18, 6.4f, 24, 12f, 0.03f);

        if (rubyTick >= 36)
        {
            NPC.Opacity = 1f;
            PickNextRubyAttack();
        }
    }

    void RunRubyPhaseShift()
    {
        NPC.Opacity = 1f;
        if (Phase == 1)
        {
            // Act I -> Act II: RubyCourt glides left & extends her hand as the CORAL DANCE PARTNER rises on the right!
            Move(rubyArenaAnchor + X(-240f, 10f), 17f, 0.13f);
            if (rubyTick == 1)
            {
                rubyPartnerActive = true;
                rubyPartnerAlpha = 0.05f;
                rubyPartnerPos = rubyArenaAnchor + X(250f, 95f);
                rubyPartnerFacing = -1;
                if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.65f, Pitch = 0.06f }, C);
            }
            rubyPartnerPos = Vector2.Lerp(rubyPartnerPos, rubyArenaAnchor + X(250f, 10f), 0.09f);
            if (rubyTick == 18 && SurgeFragments.Observe && !Glass.Quiet)
                TideFX.Spray(15105, rubyPartnerPos - Main.screenPosition, new Vector2(0f, -3f), Sigil.Petal, RubyPal.Twilight, 26, 7.2f, 28, 13f, -0.03f);
        }
        else
        {
            // Act II -> Act III: Partner shatters in her embrace into a crimson storm -> Grand Cathedral Rose Window opens!
            Move(rubyArenaAnchor, 17f, 0.13f);
            if (rubyTick == 1)
            {
                if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.72f, Pitch = 0.22f }, C);
                if (SurgeFragments.Observe && !Glass.Quiet)
                {
                    TideFX.Spray(15120, rubyPartnerPos - Main.screenPosition, Vector2.Zero, Sigil.Petal, RubyPal.Vermilion, 36, 9.2f, 34, 14f, 0.02f);
                    TideFX.Spray(15121, rubyPartnerPos - Main.screenPosition, Vector2.Zero, Sigil.Shard, RubyPal.Champagne, 24, 8.0f, 28, 12f, 0.05f);
                }
                rubyPartnerActive = false;
            }
        }

        if (rubyTick >= 44) PickNextRubyAttack();
    }

    // ==================== ATTACK 1: 120° GRAND FOLDING-FAN WALTZ ====================

    void RunGrandFanDance()
    {
        bool second = rubyTick >= 54;
        int flank = second ? -rubySide : rubySide;
        Vector2 vantage = P + X(flank * 255f, second ? -115f : -75f);
        Move(vantage, 20f, 0.15f);
        if (rubyTick is >= 46 and <= 60) dash = true;

        if (rubyTick == 10)
            SpawnGrandFan(C, (P - C).ToRotation(), sweep: 0.92f * flank, rad: 335f, warn: 24, sweepDur: 18, followMode: 0, paletteId: 0);

        if (rubyTick == 56)
            SpawnGrandFan(C, (P - C).ToRotation(), sweep: -0.92f * flank, rad: 345f, warn: 22, sweepDur: 18, followMode: 0, paletteId: 1);

        if (rubyTick >= 106) PickNextRubyAttack();
    }

    // ==================== ATTACK 2: CHECKERED SPOTLIGHT CORAL BALLROOM ====================

    void RunSpotlightCoral()
    {
        float sway = Sin(rubyTick * 0.055f) * 210f * rubySide;
        Move(P + X(sway, -225f), 16f, 0.11f);

        // Two staggered checkered beats of golden Ballroom Spotlights -> erupting crimson CoralSpires!
        if (rubyTick is 10 or 54)
        {
            bool second = rubyTick == 54;
            float pierY = BallroomFloorY();
            float spacing = 195f;
            float shift = second ? spacing * 0.5f : 0f;
            for (int i = -2; i <= 2; i++)
            {
                Vector2 fp = new(P.X + i * spacing + shift, pierY);
                SpawnCoralSpire(fp, height: 265f + (Abs(i) % 2) * 35f, width: 120f, warn: 28, live: 24, fade: 14);
            }
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.48f, Pitch = second ? 0.24f : 0.08f }, P);
        }

        // Between the two checkered coral beats, RubyCourt flourishes a quick 120° Grand Fan overhead!
        if (rubyTick == 40)
            SpawnGrandFan(C, (P - C).ToRotation(), sweep: 0.85f * rubySide, rad: 300f, warn: 22, sweepDur: 16, followMode: 0, paletteId: 1);

        if (rubyTick >= 112) PickNextRubyAttack();
    }

    // ==================== ATTACK 3: OPERA VELVET SKIRT-WAVE + UNDERTOW ROSES ====================

    void RunVelvetUndertow()
    {
        // RubyCourt glides to one flank and sweeps a rolling crimson velvet tsunami across the ballroom floor!
        bool secondWave = rubyTick >= 56;
        int launchSide = secondWave ? -rubySide : rubySide;
        Move(P + X(launchSide * 380f, -95f), 19f, 0.14f);

        if (rubyPartnerActive)
        {
            // In Act II+, the Coral Partner mirrors RubyCourt on the opposite high flank!
            Vector2 partnerAim = P + X(-launchSide * 340f, -210f);
            rubyPartnerPos = Vector2.Lerp(rubyPartnerPos, partnerAim, 0.11f);
            rubyPartnerFacing = rubyPartnerPos.X < P.X ? 1 : -1;
        }

        if (rubyTick is 16 or 64)
        {
            float pierY = BallroomFloorY();
            Vector2 waveStart = new(P.X + launchSide * 490f, pierY);
            SpawnVelvetWave(waveStart, -launchSide, speed: 13.8f + Phase * 0.8f, height: 164f, width: 192f);
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.66f, Pitch = -0.10f }, waveStart);

            // In Act II+, her Coral Partner simultaneously unfurls a mirrored Grand Fan from the opposite balcony!
            if (rubyPartnerActive)
                SpawnGrandFan(rubyPartnerPos, (P - rubyPartnerPos).ToRotation(), sweep: 0.85f * launchSide, rad: 310f, warn: 24, sweepDur: 18, followMode: 1, paletteId: 1);
        }

        if (rubyTick >= 116) PickNextRubyAttack();
    }

    // ==================== ATTACK 4 (ACT II SIGNATURE): MIRROR WALTZ CROSS-SLASH & TWIN FAN PINCER ====================

    void RunPasDeDeuxRope()
    {
        rubyPartnerActive = true;

        // Beat 1 (0..52): RubyCourt & Spectral Mirror-Phantom take opposing diagonal corners,
        // telegraph a blazing crimson X-cross ribbon slash, then simultaneously dash across each other!
        if (rubyTick < 30)
        {
            Vector2 bossCorner = P + X(-rubySide * 380f, -245f);
            Vector2 partnerCorner = P + X(rubySide * 380f, -245f);
            Move(bossCorner, 18f, 0.14f);
            rubyPartnerPos = Vector2.Lerp(rubyPartnerPos, partnerCorner, 0.14f);
            rubyPartnerFacing = rubyPartnerPos.X < P.X ? 1 : -1;

            if (rubyTick == 12)
            {
                Vector2 bossTarget = P + X(rubySide * 390f, 35f);
                Vector2 partnerTarget = P + X(-rubySide * 390f, 35f);
                rubyDashFrom = bossCorner;
                rubyDashTo = bossTarget;
                SpawnRibbonRope(bossCorner, bossTarget, bow: 58f * rubySide, warn: 18, live: 28, fade: 16);
                SpawnRibbonRope(partnerCorner, partnerTarget, bow: -58f * rubySide, warn: 18, live: 28, fade: 16);
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.56f, Pitch = 0.22f }, P);
            }
        }
        else if (rubyTick < 54)
        {
            // Synchronized diagonal X-cross dash past the player!
            if (rubyTick == 30)
            {
                Rush(rubyDashTo, 25f);
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.68f, Pitch = 0.14f }, C);
            }
            else if (rubyTick > 44) Coast(0.86f);
            Vector2 partnerGoal = P + X(-rubySide * 370f, -85f);
            rubyPartnerPos = Vector2.Lerp(rubyPartnerPos, partnerGoal, 0.18f);
            rubyPartnerFacing = rubyPartnerPos.X < P.X ? 1 : -1;
        }
        else
        {
            // Beat 2 (54..118): Both glide into symmetrical ballroom flanks & unfurl opposing 120° Grand Fans!
            Vector2 bossFlank = P + X(rubySide * 340f, -120f);
            Vector2 partnerFlank = P + X(-rubySide * 340f, -120f);
            Move(bossFlank, 17f, 0.13f);
            rubyPartnerPos = Vector2.Lerp(rubyPartnerPos, partnerFlank, 0.13f);
            rubyPartnerFacing = rubyPartnerPos.X < P.X ? 1 : -1;

            if (rubyTick == 62)
            {
                SpawnGrandFan(C, (P - C).ToRotation(), sweep: 0.92f * rubySide, rad: 315f, warn: 24, sweepDur: 18, followMode: 0, paletteId: 0);
                SpawnGrandFan(rubyPartnerPos, (P - rubyPartnerPos).ToRotation(), sweep: -0.92f * rubySide, rad: 315f, warn: 24, sweepDur: 18, followMode: 1, paletteId: 1);
            }

            // Act III Upgrade: Add a third horizontal velvet cross-slash + twin flanking Coral Spires!
            if (Phase >= 2 && rubyTick == 86)
            {
                float pierY = BallroomFloorY();
                SpawnRibbonRope(P + X(-520f, -110f), P + X(520f, -110f), bow: -48f, warn: 20, live: 26, fade: 14);
                SpawnCoralSpire(new Vector2(P.X - 200f, pierY), height: 225f, width: 108f, warn: 26, live: 22, fade: 12);
                SpawnCoralSpire(new Vector2(P.X + 200f, pierY), height: 225f, width: 108f, warn: 26, live: 22, fade: 12);
            }
        }

        if (rubyTick >= 122) PickNextRubyAttack();
    }

    // ==================== ATTACK 5: CRIMSON MARIONETTE THREADS (SLACK -> TAUT -> SNIP!) ====================

    void RunMarionetteThreads()
    {
        rubyPartnerActive = true;
        Move(P + X(-rubySide * 320f, -210f), 16f, 0.11f);
        rubyPartnerPos = Vector2.Lerp(rubyPartnerPos, P + X(rubySide * 320f, -210f), 0.11f);
        rubyPartnerFacing = rubyPartnerPos.X < P.X ? 1 : -1;

        // Wave 1: 5 draped slack crimson threads fanning across the ballroom (SAFE while sagging -> snap taut!)
        if (rubyTick == 10)
        {
            for (int i = 0; i < 5; i++)
            {
                float u = (i / 4f) - 0.5f;
                Vector2 a = P + new Vector2(-560f, -230f + u * 260f);
                Vector2 b = P + new Vector2(560f, -150f - u * 260f);
                SpawnMarionetteThread(a, b, sag: 130f, slack: 30 + i * 3, taut: 22, cut: 16);
            }
        }

        // Wave 2: Opposing diagonal loom threads + a sweeping Coral Partner Grand Fan!
        if (rubyTick == 56)
        {
            for (int i = 0; i < 4; i++)
            {
                float u = (i / 3f) - 0.5f;
                Vector2 a = P + new Vector2(-460f + u * 340f, -390f);
                Vector2 b = P + new Vector2(460f + u * 280f, 110f);
                SpawnMarionetteThread(a, b, sag: 95f, slack: 28 + i * 3, taut: 20, cut: 14);
            }
            SpawnGrandFan(rubyPartnerPos, (P - rubyPartnerPos).ToRotation(), sweep: -0.85f * rubySide, rad: 310f, warn: 24, sweepDur: 16, followMode: 1, paletteId: 1);
        }

        if (rubyTick >= 122) PickNextRubyAttack();
    }

    // ==================== ATTACK 6: PLUMMETING GOTHIC CORAL CHANDELIERS ====================

    void RunChandelierBallroom()
    {
        float sway = Sin(rubyTick * 0.055f) * 220f * rubySide;
        Move(P + X(sway, -225f), 16f, 0.11f);
        if (rubyPartnerActive)
        {
            rubyPartnerPos = Vector2.Lerp(rubyPartnerPos, P + X(-sway, -200f), 0.10f);
            rubyPartnerFacing = rubyPartnerPos.X < P.X ? 1 : -1;
        }

        // Three ornate Gothic Coral Chandeliers drop sequentially onto the pier, shattering into flanking Coral Spires!
        if (rubyTick is 12 or 36 or 60)
        {
            int idx = (rubyTick - 12) / 24;
            float pierY = BallroomFloorY();
            float offsetX = (idx - 1) * 290f * rubySide + Math.Clamp(V.X * 10f, -90f, 90f);
            SpawnChandelier(new Vector2(P.X + offsetX, pierY - 380f), pierY, warn: 26);
        }

        // Sweep a single Velvet Skirt-Wave right after the chandeliers shatter!
        if (rubyTick == 72)
            SpawnVelvetWave(new Vector2(P.X + rubySide * 500f, BallroomFloorY()), -rubySide, speed: 14.5f, height: 155f, width: 180f);

        if (rubyTick >= 122) PickNextRubyAttack();
    }

    // ==================== ATTACK 7 (ACT III CLIMAX): GRAND OPERA FINALE (3 MOVEMENTS!) ====================

    void RunGrandOperaFinale()
    {
        if (rubyTick == 0)
            rubyArenaAnchor = P + X(0, -175f);

        float pierY = BallroomFloorY();

        // MOVEMENT 1 (0..64): Rolling Velvet Tsunami + 3 Plummeting Coral Chandeliers!
        if (rubyTick < 66)
        {
            Move(rubyArenaAnchor + X(rubySide * 290f, -35f), 16f, 0.11f);
            if (rubyTick == 10)
            {
                SpawnVelvetWave(new Vector2(P.X + rubySide * 510f, pierY), -rubySide, speed: 14.2f, height: 168f, width: 195f);
                SpawnChandelier(new Vector2(P.X - 240f, pierY - 390f), pierY, warn: 26);
                SpawnChandelier(new Vector2(P.X + 240f, pierY - 390f), pierY, warn: 36);
            }
            if (rubyTick == 38)
                SpawnChandelier(new Vector2(P.X, pierY - 390f), pierY, warn: 24);
        }
        // MOVEMENT 2 (66..132): Twin Coral Phantoms flank RubyCourt + 120° Grand Fans + Snapping Marionette Strings!
        else if (rubyTick < 132)
        {
            rubyPartnerActive = true;
            rubySecondPartnerActive = true;
            Move(rubyArenaAnchor + X(0, -45f), 17f, 0.13f);
            rubyPartnerPos = Vector2.Lerp(rubyPartnerPos, P + X(-330f, -110f), 0.14f);
            rubySecondPartnerPos = Vector2.Lerp(rubySecondPartnerPos, P + X(330f, -110f), 0.14f);
            rubyPartnerFacing = 1;

            if (rubyTick == 74)
            {
                SpawnGrandFan(rubyPartnerPos, (P - rubyPartnerPos).ToRotation(), sweep: 0.90f, rad: 315f, warn: 24, sweepDur: 18, followMode: 1, paletteId: 0);
                SpawnGrandFan(rubySecondPartnerPos, (P - rubySecondPartnerPos).ToRotation(), sweep: -0.90f, rad: 315f, warn: 24, sweepDur: 18, followMode: 1, paletteId: 1);
            }
            if (rubyTick == 96)
            {
                for (int i = 0; i < 4; i++)
                {
                    float u = (i / 3f) - 0.5f;
                    SpawnMarionetteThread(P + X(-540f, -210f + u * 230f), P + X(540f, -150f - u * 230f), sag: 120f, slack: 26 + i * 3, taut: 20, cut: 14);
                }
            }
        }
        // MOVEMENT 3 (132..196): THE CRIMSON UNDERTOW VORTEX — 16 Glowing Roses Spiral INWARD toward RubyCourt!
        else
        {
            rubySecondPartnerActive = false;
            Move(rubyArenaAnchor, 14f, 0.11f);
            rubyPartnerPos = Vector2.Lerp(rubyPartnerPos, rubyArenaAnchor + X(rubySide * 260f, 15f), 0.10f);

            if (rubyTick is 138 or 162)
            {
                bool wave2 = rubyTick == 162;
                const int roses = 10;
                for (int i = 0; i < roses; i++)
                {
                    float a = i * Tau / roses + (wave2 ? 0.31f : 0f);
                    SpawnInwardRose(C, a, 580f, wave2 ? -1f : 1f, i & 1);
                }
                if (!Main.dedServ)
                    SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.62f, Pitch = wave2 ? 0.30f : 0.14f }, C);
            }
        }

        if (rubyTick >= 198) PickNextRubyAttack();
    }
}
