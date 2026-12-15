using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal enum MiraneBeamKind : byte
{
    AstrolabeRay = 0,
    MegaSweep = 1,
    PendulumArm = 2,
    ClockHand = 3,
    NovaRing = 4
}

internal enum MiraneOrbKind : byte
{
    WaveCrest = 0,
    JellyMote = 1,
    FrostSpike = 2,
    CrescentBlade = 3,
    InversePetal = 4,
    StarShard = 5
}

/// <summary>
/// UE5-grade multi-layer HDR beam / sweeping pendulum / clock-hand / supernova ring projectile for Mirane.
/// Handles crisp telegraphing -> active high-contrast HDR execution -> smooth dissolve.
/// </summary>
public sealed class MiraneBeam : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    MiraneBeamKind Kind => (MiraneBeamKind)(int)Projectile.ai[1];
    int PaletteId => (int)Projectile.ai[2];

    int age, telegraph, activeDuration, dissolveDuration;
    float baseAngle, sweepAngle, length, beamWidth, currentAngle;
    Vector2 anchor;
    bool primed, followBoss, firedSound;

    public override bool Clearable => false;
    public override bool Live => primed && age >= telegraph && age < telegraph + activeDuration;
    public override bool Warning => primed && age >= 0 && age < telegraph;
    public override bool? CanDamage() => Live ? null : false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2800;
    }

    public override void SetDefaults()
    {
        Projectile.width = 24;
        Projectile.height = 24;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 600;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 origin, float angle, float sweep, float len, float width, int warn, int active, int fade, bool attachBoss)
    {
        anchor = origin;
        baseAngle = currentAngle = angle;
        sweepAngle = sweep;
        length = len;
        beamWidth = width;
        telegraph = Math.Max(1, warn);
        activeDuration = Math.Max(1, active);
        dissolveDuration = Math.Max(1, fade);
        followBoss = attachBoss;
        age = 0;
        primed = true;
        Projectile.Center = origin;
        Projectile.timeLeft = telegraph + activeDuration + dissolveDuration + 10;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(anchor);
        w.Write(baseAngle); w.Write(sweepAngle); w.Write(length); w.Write(beamWidth);
        w.Write((short)age); w.Write((short)telegraph); w.Write((short)activeDuration); w.Write((short)dissolveDuration);
        w.Write(followBoss);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        Vector2 a = r.ReadVector2();
        float ba = r.ReadSingle(), sa = r.ReadSingle(), ln = r.ReadSingle(), bw = r.ReadSingle();
        int ag = r.ReadInt16(), tel = r.ReadInt16(), act = r.ReadInt16(), fad = r.ReadInt16();
        bool fb = r.ReadBoolean();
        if (!float.IsFinite(a.X + a.Y + ba + sa + ln + bw) || tel < 1 || act < 1 || fad < 1) return;
        anchor = a; baseAngle = ba; sweepAngle = sa; length = Math.Clamp(ln, 32f, 2600f); beamWidth = Math.Clamp(bw, 8f, 180f);
        age = ag; telegraph = tel; activeDuration = act; dissolveDuration = fad; followBoss = fb;
        primed = true;
    }

    Spectrum GetPalette() => PaletteId switch
    {
        1 => AbyssalCinema.SolarGold,
        2 => AbyssalCinema.CrimsonToll,
        3 => AbyssalCinema.VoidRift,
        4 => AbyssalCinema.CelestialPearl,
        _ => AbyssalCinema.AbyssalAzure
    };

    float ComputeAngle()
    {
        if (Kind == MiraneBeamKind.PendulumArm)
        {
            // Pendulum swings smoothly with cosine physics across 3 heavy beats!
            if (age < telegraph) return baseAngle + sweepAngle;
            float u = Unit((age - telegraph) / (float)activeDuration);
            // 3 full half-swings: +sweep -> -sweep -> +sweep -> -sweep
            return baseAngle + sweepAngle * Cos(u * PI * 3f);
        }
        if (age < telegraph) return baseAngle;
        float t = Unit((age - telegraph) / (float)activeDuration);
        float ease = Kind == MiraneBeamKind.MegaSweep ? EaseInOutQuint(t) : EaseOutExpo(t * 1.15f);
        return baseAngle + sweepAngle * ease;
    }

    public override void AI()
    {
        if (!primed)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient || Projectile.timeLeft < 580) Projectile.Kill();
            return;
        }
        if ((uint)Host >= Main.maxNPCs || !Main.npc[Host].active || Main.npc[Host].ModNPC is not TideLord { Index: 19 } mirane || mirane.MiraneGone)
        {
            Projectile.Kill();
            return;
        }

        if (followBoss) anchor = Main.npc[Host].Center;
        Projectile.Center = anchor;
        currentAngle = ComputeAngle();

        int total = telegraph + activeDuration + dissolveDuration;
        if (age >= total) { Projectile.Kill(); return; }

        if (age == telegraph && !firedSound && SurgeFragments.Observe)
        {
            firedSound = true;
            if (Kind == MiraneBeamKind.MegaSweep)
            {
                if (!Main.dedServ) SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Horology/Cathedral") { Volume = 0.72f, Pitch = 0.08f, MaxInstances = 2 }, anchor);
                AbyssalCinema.Punch(anchor, currentAngle.ToRotationVector2(), 11f, 22);
                AbyssalCinema.TriggerZoomPulse(0.032f);
                AbyssalCinema.SpawnShockwave(anchor, 24f, 440f, 26, GetPalette());
            }
            else if (Kind == MiraneBeamKind.ClockHand)
            {
                if (!Main.dedServ) SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Horology/Midnight") { Volume = 0.62f, MaxInstances = 2 }, anchor);
                AbyssalCinema.Punch(anchor, currentAngle.ToRotationVector2(), 6.5f, 12);
                AbyssalCinema.SpawnShockwave(anchor, 30f, 520f, 24, GetPalette());
            }
            else if (Kind == MiraneBeamKind.NovaRing)
            {
                if (!Main.dedServ) SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Horology/Cathedral") { Volume = 0.80f, Pitch = -0.06f, MaxInstances = 2 }, anchor);
                AbyssalCinema.TriggerImpactFrame(3, true);
                AbyssalCinema.TriggerFlash(0.68f, new Color(255, 232, 165));
                AbyssalCinema.TriggerZoomPulse(0.055f);
                AbyssalCinema.Punch(anchor, -Vector2.UnitY, 15f, 26);
                AbyssalCinema.SpawnShockwave(anchor, 40f, 1150f, 42, AbyssalCinema.SolarGold);
            }
            else if (Kind == MiraneBeamKind.AstrolabeRay)
            {
                AbyssalCinema.SpawnFlare(anchor, beamWidth * 4.5f, currentAngle, 14, GetPalette());
            }
        }

        // Continuous cinematic rumble & sparks during MegaSweep & Pendulum.
        if (Live && SurgeFragments.Observe)
        {
            Vector2 dir = currentAngle.ToRotationVector2();
            if (Kind == MiraneBeamKind.MegaSweep)
            {
                AbyssalCinema.RequestDim(0.42f);
                if (age % 5 == 0) AbyssalCinema.Punch(anchor, dir.RotatedBy(PI * 0.5f), 2.4f, 6);
                if (age % 2 == 0)
                {
                    Vector2 sample = anchor + dir * Main.rand.NextFloat(80f, length * 0.85f);
                    AbyssalCinema.BurstSparks(Projectile.identity + age * 13, sample, dir * 4f, GetPalette(), 2, 7.5f, 20, 12f);
                }
            }
            else if (Kind == MiraneBeamKind.PendulumArm)
            {
                Vector2 bob = anchor + dir * length;
                if (age % 2 == 0)
                    AbyssalCinema.BurstSparks(Projectile.identity + age * 17, bob, dir.RotatedBy(PI * 0.5f) * 3f, GetPalette(), 2, 6f, 22, 13f);
                // Apex ring SFX & shockwave at each swing reversal (u = 1/3, 2/3, 1).
                int dt = age - telegraph;
                int swingPeriod = Math.Max(1, activeDuration / 3);
                if (dt > 0 && dt % swingPeriod == 0)
                {
                    if (!Main.dedServ) SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Horology/Pendulum") { Volume = 0.65f, MaxInstances = 2 }, bob);
                    AbyssalCinema.SpawnShockwave(bob, 20f, 220f, 18, AbyssalCinema.SolarGold, false);
                    AbyssalCinema.Punch(bob, dir, 5f, 10);
                }
            }
        }

        // Dynamic light along beam.
        if (!Main.dedServ && (age & 1) == 0)
        {
            Vector3 rgb = GetPalette().Body.ToVector3() * (Live ? 0.65f : 0.25f);
            Vector2 dir = currentAngle.ToRotationVector2();
            Lighting.AddLight(anchor + dir * (length * 0.35f), rgb);
            Lighting.AddLight(anchor + dir * (length * 0.72f), rgb);
        }

        age++;
    }

    public bool Threatens(Rectangle targetHitbox, int lookahead = 0)
    {
        if (!primed) return false;
        int simAge = age + lookahead;
        if (simAge >= telegraph + activeDuration) return false;
        if (Kind == MiraneBeamKind.NovaRing)
        {
            float dist = Vector2.Distance(targetHitbox.Center.ToVector2(), anchor);
            return dist < 255f || (dist > 465f && dist < 1020f);
        }
        float ang = simAge < telegraph ? baseAngle : baseAngle + sweepAngle * EaseInOutQuint(Unit((simAge - telegraph) / (float)Math.Max(1, activeDuration)));
        Vector2 dir = ang.ToRotationVector2();
        Vector2 end = anchor + dir * length;
        float col = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), anchor, end, beamWidth * 0.70f, ref col);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        if (Kind == MiraneBeamKind.NovaRing)
        {
            // Safe luminous golden ring band at radius [260 .. 460]; everywhere ELSE inside arena hurts!
            Vector2 center = targetHitbox.Center.ToVector2();
            float dist = Vector2.Distance(center, anchor);
            return dist < 245f || (dist > 475f && dist < 1020f);
        }

        Vector2 dir = currentAngle.ToRotationVector2();
        Vector2 end = anchor + dir * length;
        float colPoint = 0f;
        float hitWidth = beamWidth * 0.62f; // Fair, slightly forgiving core hitbox (never cheap outer-glow hits!)

        if (Kind == MiraneBeamKind.PendulumArm)
        {
            // Both the shaft AND the glowing celestial pendulum bob deal contact damage.
            bool hitShaft = Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), anchor + dir * 40f, end, hitWidth * 0.72f, ref colPoint);
            bool hitBob = Vector2.Distance(targetHitbox.Center.ToVector2(), end) <= 44f + Math.Min(targetHitbox.Width, targetHitbox.Height) * 0.35f;
            return hitShaft || hitBob;
        }
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), anchor, end, hitWidth, ref colPoint);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 start = anchor - cam;
        Vector2 dir = currentAngle.ToRotationVector2();
        Vector2 end = start + dir * length;
        Spectrum pal = GetPalette();
        float scroll = Main.GlobalTimeWrappedHourly * (Kind == MiraneBeamKind.MegaSweep ? 3.8f : 2.6f);

        if (Kind == MiraneBeamKind.NovaRing)
        {
            // Returning Sea Supernova: Fuxi-grade blazing Celestial Sun + crisp glowing safe ring [260..460]!
            if (Warning)
            {
                float u = age / (float)telegraph;
                AbyssalCinema.RequestDim(0.46f * EaseInCubic(u));
                AbyssalCinema.DrawCelestialSun(start, MathHelper.Lerp(65f, 165f, EaseOutExpo(u)), scroll * 0.8f, AbyssalCinema.SolarGold, 0.35f + 0.60f * u);
                AbyssalCinema.DrawAstrolabe(start, 360f, u * 1.4f, AbyssalCinema.SolarGold, 0.45f + 0.45f * u, scroll * 0.4f);
                AbyssalCinema.DrawShockwaveRing(start, 260f, AbyssalCinema.AbyssalAzure, 0.78f * u, 0.12f);
                AbyssalCinema.DrawShockwaveRing(start, 460f, AbyssalCinema.AbyssalAzure, 0.78f * u, 0.12f);
            }
            else
            {
                float fade = age < telegraph + activeDuration ? 0f : Unit((age - telegraph - activeDuration) / (float)dissolveDuration);
                float a = 1f - EaseInCubic(fade);
                AbyssalCinema.DrawCelestialSun(start, 225f * (1f - 0.35f * fade), scroll * 1.1f, AbyssalCinema.SolarGold, a);
                AbyssalCinema.DrawAstrolabe(start, 720f, -scroll * 0.35f, AbyssalCinema.SolarGold, a * 0.88f, scroll * 0.5f, fade * 0.85f);
                AbyssalCinema.DrawShockwaveRing(start, 255f, AbyssalCinema.AbyssalAzure, a * 0.95f, fade * 0.5f);
                AbyssalCinema.DrawShockwaveRing(start, 465f, AbyssalCinema.AbyssalAzure, a * 0.95f, fade * 0.5f);
            }
            return false;
        }

        if (Warning)
        {
            float u = age / (float)telegraph;
            AbyssalCinema.DrawTelegraphLine(start, end, u, Math.Min(36f, beamWidth * 0.7f), pal);
            if (Kind is MiraneBeamKind.MegaSweep or MiraneBeamKind.ClockHand)
            {
                float r = MathHelper.Lerp(210f, 75f, EaseInCubic(u));
                AbyssalCinema.DrawAstrolabe(start, r, u * 2.2f, pal, 0.85f * EaseOutExpo(u * 2f), scroll * 0.5f);
                AbyssalCinema.DrawVortex(start, r * 0.8f, -u * 6f, AbyssalCinema.SolarGold, 0.65f * u, scroll);
            }
            else if (Kind == MiraneBeamKind.PendulumArm)
            {
                AbyssalCinema.DrawAstrolabe(end, 68f * EaseOutExpo(u * 2f), u * 3f, AbyssalCinema.SolarGold, 0.85f, scroll * 0.4f, 0f, false);
            }
            return false;
        }

        float dissolve = age < telegraph + activeDuration ? 0f : Unit((age - telegraph - activeDuration) / (float)dissolveDuration);
        float spawnPop = EaseOutExpo((age - telegraph + 1) / 7f);
        float curWidth = beamWidth * (0.45f + 0.55f * spawnPop) * (1f - 0.55f * dissolve);
        float alpha = 1f - EaseInCubic(dissolve);

        AbyssalCinema.DrawHDRBeam(start, end, curWidth, pal, alpha, scroll, dissolve * 0.88f, true);

        if (Kind == MiraneBeamKind.MegaSweep)
        {
            // Silky double-helix golden ribbons spiraling cleanly down the main cannon!
            Span<Vector2> helixA = stackalloc Vector2[22];
            Span<Vector2> helixB = stackalloc Vector2[22];
            Vector2 perp = new(-dir.Y, dir.X);
            for (int i = 0; i < 22; i++)
            {
                float f = i / 21f;
                float amp = curWidth * 0.58f * Sin(PI * Min(1f, f * 5f));
                float wave = Sin(f * 15f - scroll * 5.2f) * amp;
                Vector2 spine = Vector2.Lerp(start, end, f);
                helixA[i] = spine + perp * wave;
                helixB[i] = spine - perp * wave;
            }
            AbyssalCinema.DrawSilkStrand(helixA, curWidth * 0.24f, AbyssalCinema.SolarGold, alpha * 0.88f, true);
            AbyssalCinema.DrawSilkStrand(helixB, curWidth * 0.24f, AbyssalCinema.CelestialPearl, alpha * 0.82f, true);
            AbyssalCinema.DrawAstrolabe(start, 108f * spawnPop, scroll * 0.65f, AbyssalCinema.SolarGold, alpha * 0.78f, scroll * 0.4f, dissolve * 0.85f);
        }
        else if (Kind == MiraneBeamKind.PendulumArm)
        {
            AbyssalCinema.DrawAstrolabe(end, 72f * spawnPop, -currentAngle * 2f + scroll, AbyssalCinema.SolarGold, alpha * 0.85f, scroll * 0.4f, dissolve * 0.85f);
            AbyssalCinema.DrawVortex(end, 44f * spawnPop, scroll * 3.0f, pal, alpha * 0.55f, scroll, dissolve * 0.85f);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", end, new Vector2(150f, 92f) * spawnPop, currentAngle + PI * 0.5f, AbyssalCinema.SolarGold.Core, alpha * 0.88f, true);
        }
        else if (Kind == MiraneBeamKind.ClockHand)
        {
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", start, new Vector2(180f, 110f), currentAngle, AbyssalCinema.SolarGold.Core, alpha * 0.88f, true);
        }
        return false;
    }
}

/// <summary>
/// Ornate physical divine sea javelin using the generated UE5_TidalSpear.png sprite,
/// complete with aiming glint, high-velocity caustic ribbon trail, and impact shockwave!
/// </summary>
public sealed class MiraneSpear : CantataNote
{
    public override string Texture => "Aftertides/Assets/VFX/UE5_TidalSpear";

    int Host => (int)Projectile.ai[0];
    int LockTicks => Math.Max(14, (int)Projectile.ai[1]);
    float LaunchSpeed => Projectile.ai[2] > 1f ? Projectile.ai[2] : 27f;

    int age;
    bool launched;
    Vector2 hoverOffset;

    public override bool Clearable => Live;
    public override bool Live => launched && age >= LockTicks;
    public override bool Warning => !launched;
    public override bool? CanDamage() => Live ? null : false;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 14;
        ProjectileID.Sets.TrailingMode[Type] = 2;
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;
    }

    public override void SetDefaults()
    {
        Projectile.width = 24;
        Projectile.height = 24;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 180;
        Projectile.netImportant = true;
    }

    internal void SetHover(Vector2 offset)
    {
        hoverOffset = offset;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write((short)age);
        w.Write(launched);
        w.WriteVector2(hoverOffset);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        age = r.ReadInt16();
        launched = r.ReadBoolean();
        Vector2 h = r.ReadVector2();
        if (float.IsFinite(h.X + h.Y)) hoverOffset = h;
    }

    public override void AI()
    {
        bool validBoss = (uint)Host < Main.maxNPCs && Main.npc[Host].active && Main.npc[Host].ModNPC is TideLord { Index: 19 };
        if (!launched)
        {
            if (!validBoss) { Projectile.Kill(); return; }
            NPC boss = Main.npc[Host];
            Player target = boss.HasValidTarget ? Main.player[boss.target] : null;

            // Hover behind Mirane's wings while smoothly aiming at the target (locks aim 10 ticks before firing so player can dodge cleanly!).
            Vector2 goalPos = boss.Center + hoverOffset;
            Projectile.Center = Vector2.Lerp(Projectile.Center, goalPos, 0.24f);
            Projectile.velocity = Vector2.Zero;

            if (target != null && age < LockTicks - 10)
            {
                Vector2 aim = (target.Center + target.velocity * 6f - Projectile.Center).SafeNormalize(Vector2.UnitX);
                Projectile.rotation = Projectile.rotation.AngleLerp(aim.ToRotation(), 0.28f);
            }

            if (age == LockTicks - 10 && SurgeFragments.Observe)
            {
                if (!Main.dedServ) SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Horology/Star") { Volume = 0.42f, Pitch = 0.25f, MaxInstances = 4 }, Projectile.Center);
                AbyssalCinema.SpawnFlare(Projectile.Center, 120f, Projectile.rotation, 12, AbyssalCinema.SolarGold);
            }

            if (age >= LockTicks)
            {
                launched = true;
                Vector2 dir = Projectile.rotation.ToRotationVector2();
                Projectile.velocity = dir * LaunchSpeed;
                Projectile.timeLeft = 95;
                if (SurgeFragments.Observe)
                {
                    if (!Main.dedServ) SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Horology/Wind") { Volume = 0.48f, Pitch = 0.18f, MaxInstances = 4 }, Projectile.Center);
                    AbyssalCinema.SpawnShockwave(Projectile.Center, 10f, 92f, 14, AbyssalCinema.AbyssalAzure, false);
                    AbyssalCinema.BurstSparks(Projectile.identity, Projectile.Center, dir * 4f, AbyssalCinema.SolarGold, 6, 7f, 18, 11f);
                }
                if (Main.netMode != NetmodeID.MultiplayerClient) Projectile.netUpdate = true;
            }
        }
        else
        {
            Projectile.velocity *= 1.012f;
            if (Projectile.velocity.LengthSquared() > 38f * 38f) Projectile.velocity = Vector2.Normalize(Projectile.velocity) * 38f;
            Projectile.rotation = Projectile.velocity.ToRotation();
            if (!Main.dedServ && (age & 1) == 0)
                Lighting.AddLight(Projectile.Center, new Vector3(0.28f, 0.72f, 0.92f));
        }
        age++;
    }

    public override void OnKill(int timeLeft)
    {
        if (SurgeFragments.Observe && launched)
        {
            AbyssalCinema.SpawnShockwave(Projectile.Center, 12f, 110f, 16, AbyssalCinema.AbyssalAzure, false);
            AbyssalCinema.BurstSparks(Projectile.identity + 99, Projectile.Center, Vector2.Zero, AbyssalCinema.SolarGold, 8, 6f, 22, 11f);
        }
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        Vector2 dir = Projectile.rotation.ToRotationVector2();
        float p = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - dir * 56f, Projectile.Center + dir * 64f, 16f, ref p);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 cam = Main.screenPosition;
        Vector2 pos = Projectile.Center - cam;
        Vector2 dir = Projectile.rotation.ToRotationVector2();
        float scroll = Main.GlobalTimeWrappedHourly * 3.2f;

        if (!launched)
        {
            float u = Unit(age / (float)LockTicks);
            AbyssalCinema.DrawTelegraphLine(pos + dir * 48f, pos + dir * 1350f, u, 12f, AbyssalCinema.SolarGold);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", pos, new Vector2(110f, 56f) * EaseOutExpo(u * 2f), Projectile.rotation, AbyssalCinema.AbyssalAzure.Core, 0.72f, true);
        }
        else
        {
            // Silky luminous fluid ribbon wake behind the spear (no black mud)!
            Span<Vector2> trail = stackalloc Vector2[12];
            int count = 0;
            trail[count++] = pos + dir * 16f;
            for (int i = 0; i < Projectile.oldPos.Length && count < trail.Length; i++)
            {
                if (Projectile.oldPos[i] == Vector2.Zero) break;
                Vector2 pt = Projectile.oldPos[i] + Projectile.Size * 0.5f - cam;
                if (Vector2.DistanceSquared(pt, trail[count - 1]) > 140f * 140f) break;
                trail[count++] = pt;
            }
            if (count >= 2)
                AbyssalCinema.DrawSilkStrand(trail[..count], 28f, AbyssalCinema.AbyssalAzure, 0.90f, true);
        }

        // Physical UE5_TidalSpear sprite drawn crisp on top!
        Texture2D tex = Ink.Art("VFX/UE5_TidalSpear");
        float scale = 0.66f * EaseOutExpo((age + 1) / 8f);
        Main.EntitySpriteDraw(tex, pos, null, Color.White, Projectile.rotation, tex.Size() * 0.5f, scale, SpriteEffects.None, 0);
        return false;
    }
}

/// <summary>
/// High-craft UE5 multi-mode combat orb / wave shard / crescent blade / frost spike / star meteor.
/// All variants are readable, richly layered with dark-matter backing + HDR core, and clearable by Countertide (V).
/// </summary>
public sealed class MiraneOrb : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    MiraneOrbKind Kind => (MiraneOrbKind)(int)Projectile.ai[1];
    float Param => Projectile.ai[2];

    int age;
    Vector2 initVel;
    bool initialized;

    public override bool Clearable => Live;
    public override bool Live => Kind == MiraneOrbKind.FrostSpike ? age >= 22 : age >= 5;
    public override bool Warning => !Live;
    public override bool? CanDamage() => Live ? null : false;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type] = 16;
        ProjectileID.Sets.TrailingMode[Type] = 2;
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1000;
    }

    public override void SetDefaults()
    {
        Projectile.width = 18;
        Projectile.height = 18;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 220;
        Projectile.netImportant = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write((short)age);
        w.WriteVector2(initVel);
        w.Write(initialized);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        age = r.ReadInt16();
        Vector2 iv = r.ReadVector2();
        bool ini = r.ReadBoolean();
        if (float.IsFinite(iv.X + iv.Y)) { initVel = iv; initialized = ini; }
    }

    Spectrum Palette() => Kind switch
    {
        MiraneOrbKind.JellyMote => AbyssalCinema.SolarGold,
        MiraneOrbKind.CrescentBlade => Param > 0 ? AbyssalCinema.SolarGold : AbyssalCinema.AbyssalAzure,
        MiraneOrbKind.InversePetal => AbyssalCinema.CrimsonToll,
        MiraneOrbKind.StarShard => Param > 0 ? AbyssalCinema.SolarGold : AbyssalCinema.CelestialPearl,
        MiraneOrbKind.FrostSpike => AbyssalCinema.CelestialPearl,
        _ => AbyssalCinema.AbyssalAzure
    };

    public override void AI()
    {
        if (!initialized)
        {
            initialized = true;
            initVel = Projectile.velocity;
            Projectile.timeLeft = Kind switch
            {
                MiraneOrbKind.WaveCrest => 165,
                MiraneOrbKind.JellyMote => 210,
                MiraneOrbKind.FrostSpike => 115,
                MiraneOrbKind.CrescentBlade => 130,
                MiraneOrbKind.InversePetal => 195,
                _ => 175
            };
        }

        switch (Kind)
        {
            case MiraneOrbKind.WaveCrest:
                // Smooth ocean wave bob perpendicular to travel direction.
                Projectile.velocity *= 1.005f;
                if (Projectile.velocity.LengthSquared() > 16.5f * 16.5f)
                    Projectile.velocity = Vector2.Normalize(Projectile.velocity) * 16.5f;
                break;

            case MiraneOrbKind.JellyMote:
                // Gentle homing golden orb for 95 ticks, then drifts cleanly (prime Countertide graze target!).
                if (age < 95 && (uint)Host < Main.maxNPCs && Main.npc[Host].active && Main.npc[Host].HasValidTarget)
                {
                    Player p = Main.player[Main.npc[Host].target];
                    Vector2 to = (p.Center - Projectile.Center).SafeNormalize(Vector2.UnitY);
                    float spd = Math.Clamp(Projectile.velocity.Length() + 0.05f, 5.5f, 10.5f);
                    Projectile.velocity = Projectile.velocity.ToRotation().AngleTowards(to.ToRotation(), 0.032f).ToRotationVector2() * spd;
                }
                break;

            case MiraneOrbKind.FrostSpike:
                // Hovers as a glistening diamond telegraph for 22 ticks, then accelerates rapidly along initVel!
                if (age < 22)
                {
                    Projectile.velocity = Vector2.Zero;
                    Projectile.rotation = initVel.ToRotation();
                }
                else if (age == 22)
                {
                    Projectile.velocity = initVel;
                    if (SurgeFragments.Observe)
                        AbyssalCinema.SpawnFlare(Projectile.Center, 72f, initVel.ToRotation(), 10, AbyssalCinema.CelestialPearl);
                }
                else
                {
                    Projectile.velocity *= 1.022f;
                    if (Projectile.velocity.LengthSquared() > 24f * 24f)
                        Projectile.velocity = Vector2.Normalize(Projectile.velocity) * 24f;
                }
                break;

            case MiraneOrbKind.CrescentBlade:
                // Sweeping curved crescent wave that accelerates smoothly.
                if (age < 45) Projectile.velocity *= 1.018f;
                if (Projectile.velocity.LengthSquared() > 22f * 22f)
                    Projectile.velocity = Vector2.Normalize(Projectile.velocity) * 22f;
                break;

            case MiraneOrbKind.InversePetal:
                // Romantic upward-drifting glowing petals with gentle sine sway.
                Projectile.velocity.X = initVel.X + Sin(age * 0.075f + Param) * 2.2f;
                Projectile.velocity.Y = MathHelper.Lerp(Projectile.velocity.Y, -6.4f, 0.04f);
                break;

            case MiraneOrbKind.StarShard:
                // Accelerating celestial star meteor for Twelve Tolls.
                if (age < 55) Projectile.velocity *= 1.015f;
                if (Projectile.velocity.LengthSquared() > 18f * 18f)
                    Projectile.velocity = Vector2.Normalize(Projectile.velocity) * 18f;
                break;
        }

        if (Projectile.velocity.LengthSquared() > 0.05f)
            Projectile.rotation = Projectile.velocity.ToRotation();

        if (!Main.dedServ && (age % 3) == 0)
            Lighting.AddLight(Projectile.Center, Palette().Body.ToVector3() * 0.32f);

        age++;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        float radius = Kind switch
        {
            MiraneOrbKind.CrescentBlade => 22f,
            MiraneOrbKind.WaveCrest => 15f,
            MiraneOrbKind.JellyMote => 14f,
            _ => 11f
        };
        Vector2 c = Projectile.Center;
        Vector2 nearest = Vector2.Clamp(c, targetHitbox.TopLeft(), targetHitbox.BottomRight());
        return Vector2.DistanceSquared(c, nearest) <= radius * radius;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 cam = Main.screenPosition;
        Vector2 pos = Projectile.Center - cam;
        Spectrum pal = Palette();
        float fade = MathHelper.Clamp(Projectile.timeLeft / 12f, 0f, 1f);
        float scroll = Main.GlobalTimeWrappedHourly * 3f + Projectile.identity * 0.17f;

        if (Kind == MiraneOrbKind.FrostSpike && age < 22)
        {
            float u = age / 22f;
            Vector2 d = initVel.SafeNormalize(Vector2.UnitY);
            AbyssalCinema.DrawTelegraphLine(pos, pos + d * 260f, u, 8f, AbyssalCinema.CelestialPearl);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", pos, new Vector2(52f, 32f) * EaseOutExpo(u * 2f), d.ToRotation(), pal.Core, 0.82f, true);
            return false;
        }

        // Long, silky Fuxi-grade luminous comet tail!
        Span<Vector2> tail = stackalloc Vector2[16];
        int n = 0;
        tail[n++] = pos;
        for (int i = 0; i < Projectile.oldPos.Length && n < tail.Length; i++)
        {
            if (Projectile.oldPos[i] == Vector2.Zero) break;
            Vector2 pt = Projectile.oldPos[i] + Projectile.Size * 0.5f - cam;
            if (Vector2.DistanceSquared(pt, tail[n - 1]) > 96f * 96f) break;
            tail[n++] = pt;
        }

        if (n >= 2)
        {
            float rw = Kind == MiraneOrbKind.CrescentBlade ? 26f : Kind == MiraneOrbKind.WaveCrest ? 22f : Kind == MiraneOrbKind.JellyMote ? 20f : 18f;
            AbyssalCinema.DrawSilkStrand(tail[..n], rw, pal, 0.92f * fade, true);
        }

        // Blazing 4-point Celestial Star Comet head (Fuxi / Nameless Deity style — crisp cross glint + soft radiant bloom, ZERO awkward blobs!).
        float coreSize = Kind == MiraneOrbKind.CrescentBlade ? 64f : Kind == MiraneOrbKind.WaveCrest ? 54f : Kind == MiraneOrbKind.JellyMote ? 58f : 48f;
        float starRot = Kind == MiraneOrbKind.CrescentBlade ? Projectile.rotation : (scroll * 0.45f + Projectile.identity * 0.4f);

        AbyssalCinema.QueueCard("VFX/SoftGlow", pos, new Vector2(coreSize * 1.45f), 0f, pal.Edge, 0.52f * fade, true);
        AbyssalCinema.QueueCard("VFX/SoftGlow", pos, new Vector2(coreSize * 0.82f), 0f, pal.Body, 0.85f * fade, true);
        AbyssalCinema.QueueCard("VFX/SoftGlow", pos, new Vector2(coreSize * 0.46f), 0f, Color.White, 0.96f * fade, true);
        // True 4-point star cross glint
        if (Kind == MiraneOrbKind.CrescentBlade)
        {
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", pos, new Vector2(coreSize * 2.35f, coreSize * 0.72f), Projectile.rotation, pal.Core, 0.98f * fade, true);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", pos, new Vector2(coreSize * 0.95f, coreSize * 0.65f), Projectile.rotation + PI * 0.5f, pal.Body, 0.85f * fade, true);
        }
        else
        {
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", pos, new Vector2(coreSize * 1.65f, coreSize * 0.75f), starRot, pal.Core, 0.96f * fade, true);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", pos, new Vector2(coreSize * 1.65f, coreSize * 0.75f), starRot + PI * 0.5f, pal.Core, 0.92f * fade, true);
        }
        return false;
    }
}

/// <summary>
/// Spatial Rift tear for Phase 1 "Shattered Firmament": rips open a dark dimensional crack,
/// charges with electric sparks, then fires a crisp perpendicular cross-blade pair and shatters.
/// </summary>
public sealed class MiraneRift : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    float RiftAngle => Projectile.ai[1];
    int ChargeTicks => Math.Max(28, (int)Projectile.ai[2]);

    int age;
    bool burst;

    public override bool Clearable => false;
    public override bool Live => age >= ChargeTicks && age < ChargeTicks + 14;
    public override bool Warning => age < ChargeTicks;
    public override bool? CanDamage() => Live ? null : false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1400;
    }

    public override void SetDefaults()
    {
        Projectile.width = 24;
        Projectile.height = 24;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 110;
        Projectile.netImportant = true;
    }

    public override void SendExtraAI(BinaryWriter w) { w.Write((short)age); w.Write(burst); }
    public override void ReceiveExtraAI(BinaryReader r) { age = r.ReadInt16(); burst = r.ReadBoolean(); }

    public override void AI()
    {
        if (age == 0 && SurgeFragments.Observe)
        {
            if (!Main.dedServ) SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Horology/Glass") { Volume = 0.48f, Pitch = 0.14f, MaxInstances = 4 }, Projectile.Center);
            AbyssalCinema.SpawnFlare(Projectile.Center, 130f, RiftAngle, 14, AbyssalCinema.VoidRift);
        }

        if (age == ChargeTicks && !burst)
        {
            burst = true;
            if (SurgeFragments.Observe)
            {
                if (!Main.dedServ) SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Horology/Wind") { Volume = 0.56f, Pitch = -0.10f, MaxInstances = 4 }, Projectile.Center);
                AbyssalCinema.SpawnSlash(Projectile.Center, 128f, RiftAngle, 18, AbyssalCinema.VoidRift, false);
                AbyssalCinema.SpawnSlash(Projectile.Center, 128f, RiftAngle + PI, 18, AbyssalCinema.SolarGold, true);
                AbyssalCinema.SpawnShockwave(Projectile.Center, 18f, 195f, 18, AbyssalCinema.VoidRift, false);
                AbyssalCinema.BurstSparks(Projectile.identity, Projectile.Center, Vector2.Zero, AbyssalCinema.VoidRift, 12, 10f, 24, 13f);
                AbyssalCinema.Punch(Projectile.Center, RiftAngle.ToRotationVector2(), 4.5f, 8);
            }

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                // Shoot 2 crisp cross-blades perpendicular to the crack (leaving the crack's own axis open to read!).
                Vector2 dir = RiftAngle.ToRotationVector2();
                Vector2 perp = new(-dir.Y, dir.X);
                for (int s = -1; s <= 1; s += 2)
                {
                    Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, perp * (s * 14.5f),
                        ModContent.ProjectileType<MiraneOrb>(), Projectile.damage, 0f, -1, Host, (int)MiraneOrbKind.CrescentBlade, s);
                }
            }
        }

        if (age >= ChargeTicks + 24) Projectile.Kill();
        age++;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        Vector2 dir = RiftAngle.ToRotationVector2();
        float p = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), Projectile.Center - dir * 135f, Projectile.Center + dir * 135f, 26f, ref p);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 cam = Main.screenPosition;
        Vector2 pos = Projectile.Center - cam;
        Vector2 dir = RiftAngle.ToRotationVector2();

        if (age < ChargeTicks)
        {
            float u = age / (float)ChargeTicks;
            float open = EaseOutBack(Min(1f, u * 2.2f));
            AbyssalCinema.DrawSpatialRift(pos, 290f * open, 96f, RiftAngle, AbyssalCinema.VoidRift, 0.94f, EaseInCubic(u));
            // Show crisp subtle perpendicular firing line preview during final 45% of charge!
            if (u > 0.55f)
            {
                float lu = (u - 0.55f) / 0.45f;
                Vector2 perp = new(-dir.Y, dir.X);
                AbyssalCinema.DrawTelegraphLine(pos - perp * 260f, pos + perp * 260f, lu, 10f, AbyssalCinema.SolarGold);
            }
        }
        else
        {
            float fade = Unit((age - ChargeTicks) / 24f);
            AbyssalCinema.DrawSpatialRift(pos, 320f * (1f + 0.18f * fade), 130f, RiftAngle, AbyssalCinema.SolarGold, 1f - fade, 1f - fade, fade * 0.92f);
        }
        return false;
    }
}
