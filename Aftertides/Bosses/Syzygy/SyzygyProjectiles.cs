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

internal enum SyzygyBeamKind : byte
{
    SolarSundial = 0,   // Act I: 6 thick 72px blazing golden sundial mega-rays
    EclipseChord = 1,   // Act II: 8 thick 66px gold & sapphire cathedral diamond beams
    MeridianCut = 2,    // Act II: Thick 62px piercing solar/lunar dimensional slashes
    CoronaCross = 3     // Act III: 4 massive 112px platinum-gold Total Eclipse Corona cannons
}

internal enum SyzygyKoiKind : byte
{
    WaveKoi = 0,        // Large radiant swimming Solar/Lunar spirit koi with silky luminous wake
    LunarBoomerang = 1, // Signature "寒月洄游": expands across 650px -> pauses with star rings -> swirls back inward!
    ChordGlider = 2,    // Large curving spirit koi gliding through cathedral beam lanes
    CoronaReturn = 3    // Act III converging lunar tide koi swirling into the Eclipse core
}

internal enum SyzygyStarKind : byte
{
    SolarComet = 0,     // Blazing 64px warm-gold 4-point star comet
    LunarComet = 1,     // Blazing 64px cool-azure 4-point star comet
    FireworkRise = 2    // Spring Tide collision star fountain: launches skyward then drifts down
}

/// <summary>
/// Massive, blazing endgame Solar-Lunar plasma beam for Boss 19 (Syzygy).
/// Features 5-layer converging rail telegraphs, wide volumetric bloom, incandescent white-gold/cyan core,
/// and spiraling helical silk energy ribbons along every major beam.
/// </summary>
public sealed class SyzygyBeam : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    SyzygyBeamKind Kind => (SyzygyBeamKind)(int)Projectile.ai[1];
    int PaletteId => (int)Projectile.ai[2]; // 0 = SolarGold, 1 = LunarAzure, 2 = PlatinumDawn

    Vector2 anchor;
    float baseAngle, sweepArc, length, beamWidth;
    int telegraph, activeDuration, dissolveDuration;
    bool followBoss;
    int age;
    bool primed;
    bool firedFx;
    float currentAngle;

    public override bool Clearable => false;
    public override bool Live => primed && age >= telegraph && age < telegraph + activeDuration;
    public override bool Warning => primed && age < telegraph;
    public override bool? CanDamage() => Live ? null : false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2600;
    }

    public override void SetDefaults()
    {
        Projectile.width = 28;
        Projectile.height = 28;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 640;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 origin, float angle, float sweep, float len, float width, int warn, int active, int fade, bool attachBoss = false)
    {
        anchor = origin;
        baseAngle = angle;
        currentAngle = angle;
        sweepArc = sweep;
        length = len;
        beamWidth = width;
        telegraph = Math.Max(16, warn);
        activeDuration = Math.Max(12, active);
        dissolveDuration = Math.Max(12, fade);
        followBoss = attachBoss;
        age = 0;
        primed = true;
        Projectile.Center = origin;
        Projectile.timeLeft = telegraph + activeDuration + dissolveDuration + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        w.WriteVector2(anchor);
        w.Write(baseAngle);
        w.Write(sweepArc);
        w.Write(length);
        w.Write(beamWidth);
        w.Write((short)telegraph);
        w.Write((short)activeDuration);
        w.Write((short)dissolveDuration);
        w.Write(followBoss);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        bool p = r.ReadBoolean();
        Vector2 anc = r.ReadVector2();
        float ba = r.ReadSingle(), sw = r.ReadSingle(), ln = r.ReadSingle(), bw = r.ReadSingle();
        int tg = r.ReadInt16(), ac = r.ReadInt16(), fd = r.ReadInt16();
        bool fb = r.ReadBoolean();
        int ag = r.ReadInt16();
        if (!p || !float.IsFinite(anc.X + anc.Y + ba + sw + ln + bw)) return;
        primed = true;
        anchor = anc; baseAngle = ba; sweepArc = sw; length = ln; beamWidth = bw;
        telegraph = Math.Max(16, tg); activeDuration = Math.Max(12, ac); dissolveDuration = Math.Max(12, fd);
        followBoss = fb; age = Math.Max(0, ag);
        currentAngle = ComputeAngle();
    }

    Spectrum GetPalette() => PaletteId switch
    {
        1 => AbyssalCinema.AbyssalAzure,
        2 => AbyssalCinema.DawnGold,
        _ => AbyssalCinema.SolarGold
    };

    float ComputeAngle()
    {
        if (age < telegraph) return baseAngle;
        float u = Unit((age - telegraph) / (float)Math.Max(1, activeDuration));
        if (Kind == SyzygyBeamKind.CoronaCross) return baseAngle + sweepArc * u;
        return baseAngle + sweepArc * EaseInOutQuint(u);
    }

    public override void AI()
    {
        if (!primed)
        {
            if (Main.netMode != NetmodeID.MultiplayerClient || Projectile.timeLeft < 600) Projectile.Kill();
            return;
        }
        if ((uint)Host >= Main.maxNPCs || !Main.npc[Host].active || Main.npc[Host].ModNPC is not TideLord { Index: 18 } syzygy || syzygy.SyzygyGone)
        {
            Projectile.Kill();
            return;
        }

        if (followBoss) anchor = Main.npc[Host].Center;
        Projectile.Center = anchor;
        currentAngle = ComputeAngle();

        int total = telegraph + activeDuration + dissolveDuration;
        if (age >= total) { Projectile.Kill(); return; }

        if (age == telegraph && !firedFx && SurgeFragments.Observe)
        {
            firedFx = true;
            Vector2 dir = currentAngle.ToRotationVector2();
            if (Kind == SyzygyBeamKind.CoronaCross)
            {
                AbyssalCinema.Punch(anchor, dir, 10f, 18);
                AbyssalCinema.SpawnFlare(anchor, 280f, currentAngle, 20, AbyssalCinema.DawnGold);
            }
            else if (Kind == SyzygyBeamKind.MeridianCut)
            {
                Vector2 mid = anchor + dir * (length * 0.5f);
                AbyssalCinema.SpawnFlare(mid, 210f, currentAngle, 16, GetPalette());
            }
            else
            {
                AbyssalCinema.SpawnFlare(anchor, beamWidth * 4.2f, currentAngle, 18, GetPalette());
            }
        }

        if (Live && SurgeFragments.Observe && age % 3 == 0)
        {
            Vector2 dir = currentAngle.ToRotationVector2();
            int sparks = Kind == SyzygyBeamKind.CoronaCross ? 2 : 1;
            Vector2 pt = anchor + dir * Main.rand.NextFloat(110f, Math.Min(1100f, length));
            AbyssalCinema.BurstSparks(Projectile.identity + age * 13, pt, dir * 3.5f, GetPalette(), sparks, 5.5f, 20, 14f);
        }

        if (!Main.dedServ && (age & 1) == 0)
        {
            Vector3 rgb = GetPalette().Body.ToVector3() * (Live ? 0.72f : 0.25f);
            Vector2 dir = currentAngle.ToRotationVector2();
            Lighting.AddLight(anchor + dir * (length * 0.35f), rgb);
            Lighting.AddLight(anchor + dir * (length * 0.70f), rgb);
        }

        age++;
    }

    public bool Threatens(Rectangle targetHitbox, int lookahead = 0)
    {
        if (!primed) return false;
        int simAge = age + lookahead;
        if (simAge >= telegraph + activeDuration) return false;
        float ang = simAge < telegraph
            ? baseAngle
            : Kind == SyzygyBeamKind.CoronaCross
                ? baseAngle + sweepArc * Unit((simAge - telegraph) / (float)Math.Max(1, activeDuration))
                : baseAngle + sweepArc * EaseInOutQuint(Unit((simAge - telegraph) / (float)Math.Max(1, activeDuration)));
        Vector2 dir = ang.ToRotationVector2();
        Vector2 end = anchor + dir * length;
        float col = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), anchor, end, beamWidth * 0.65f, ref col);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        Vector2 dir = currentAngle.ToRotationVector2();
        Vector2 end = anchor + dir * length;
        float col = 0f;
        // Fair core hitbox (0.52 of visual width so huge majestic outer bloom never causes cheap hits!)
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), anchor, end, beamWidth * 0.52f, ref col);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 start = anchor - cam;
        Vector2 dir = currentAngle.ToRotationVector2();
        Vector2 end = start + dir * length;
        Spectrum pal = GetPalette();
        float scroll = Main.GlobalTimeWrappedHourly * 3.2f;

        if (Warning)
        {
            float u = age / (float)telegraph;
            AbyssalCinema.DrawTelegraphLine(start, end, u, Math.Clamp(beamWidth * 0.65f, 28f, 64f), pal);
            return false;
        }

        float dissolve = age < telegraph + activeDuration ? 0f : Unit((age - telegraph - activeDuration) / (float)dissolveDuration);
        float pop = EaseOutExpo((age - telegraph + 1) / 6f);
        float pulse = 1f + 0.08f * Sin(scroll * 6f + Projectile.identity);
        float w = beamWidth * (0.55f + 0.45f * pop) * (1f - 0.50f * dissolve) * pulse;
        float a = 1f - EaseInCubic(dissolve);

        // Wide volumetric outer glow + thick saturated plasma body + blazing incandescent core!
        Vector2 mid = (start + end) * 0.5f;
        AbyssalCinema.QueueCard("VFX/SoftGlow", mid, new Vector2(length * 1.04f, w * 3.1f), currentAngle, pal.Edge, a * 0.48f, false);
        AbyssalCinema.DrawHDRBeam(start, end, w * 1.18f, pal, a, scroll, dissolve * 0.85f, true);

        // Helical twin plasma silk ribbons spiraling smoothly down every major beam!
        if (w >= 48f && a > 0.08f)
        {
            Span<Vector2> helixA = stackalloc Vector2[20];
            Span<Vector2> helixB = stackalloc Vector2[20];
            Vector2 perp = new(-dir.Y, dir.X);
            float drawLen = Math.Min(length, 1450f);
            Spectrum accent = PaletteId == 1 ? AbyssalCinema.CelestialPearl : AbyssalCinema.SolarGold;
            for (int i = 0; i < 20; i++)
            {
                float f = i / 19f;
                float amp = w * 0.54f * Sin(PI * Min(1f, f * 5f));
                float wave = Sin(f * 14f - scroll * 5.0f) * amp;
                Vector2 spine = start + dir * (drawLen * f);
                helixA[i] = spine + perp * wave;
                helixB[i] = spine - perp * wave;
            }
            AbyssalCinema.DrawSilkStrand(helixA, w * 0.24f, accent, a * 0.82f, true);
            if (Kind == SyzygyBeamKind.CoronaCross)
                AbyssalCinema.DrawSilkStrand(helixB, w * 0.22f, AbyssalCinema.AbyssalAzure, a * 0.78f, true);
        }

        // Radiant emitter flare & Astrolabe muzzle ring at origin
        if (Kind != SyzygyBeamKind.MeridianCut && a > 0.1f)
        {
            AbyssalCinema.QueueCard("VFX/SoftGlow", start, new Vector2(w * 3.4f), 0f, pal.Body, a * 0.55f, true);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", start, new Vector2(w * 4.8f, w * 2.4f), currentAngle, pal.Core, a * 0.94f, true);
        }
        return false;
    }
}

/// <summary>
/// Bold, radiant Solar-Gold (Solfish) & Lunar-Azure (Lunafish) Spirit Koi projectile.
/// Full-size 96px additive filigree with wide silky wakes and bright star-crest glints.
/// </summary>
public sealed class SyzygyKoi : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    SyzygyKoiKind Kind => (SyzygyKoiKind)(int)Projectile.ai[1];
    float Param => Projectile.ai[2]; // > 0 => Solar (Solfish Gold), <= 0 => Lunar (Lunafish Azure)

    bool IsSolar => Param > 0f;
    Vector2 anchor;
    Vector2 initVel;
    float curveRate;
    int age;
    bool initialized;

    public override bool Clearable => Live;
    public override bool Live => age >= 8;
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
        Projectile.width = 28;
        Projectile.height = 28;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 220;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 moonCenter, float curve)
    {
        anchor = moonCenter;
        curveRate = curve;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.WriteVector2(anchor);
        w.WriteVector2(initVel);
        w.Write(curveRate);
        w.Write((short)age);
        w.Write(initialized);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        Vector2 anc = r.ReadVector2();
        Vector2 iv = r.ReadVector2();
        float cr = r.ReadSingle();
        int ag = r.ReadInt16();
        bool ini = r.ReadBoolean();
        if (float.IsFinite(anc.X + anc.Y + iv.X + iv.Y + cr))
        {
            anchor = anc; initVel = iv; curveRate = cr; age = ag; initialized = ini;
        }
    }

    public override void AI()
    {
        if (!initialized)
        {
            initialized = true;
            initVel = Projectile.velocity;
            Projectile.timeLeft = Kind switch
            {
                SyzygyKoiKind.LunarBoomerang => 185,
                SyzygyKoiKind.CoronaReturn => 142,
                SyzygyKoiKind.ChordGlider => 165,
                _ => 185
            };
        }

        switch (Kind)
        {
            case SyzygyKoiKind.WaveKoi:
            {
                Vector2 dir = initVel.SafeNormalize(Vector2.UnitX);
                Vector2 perp = new(-dir.Y, dir.X);
                float swim = Cos(age * 0.13f + curveRate) * 3.2f;
                Projectile.velocity = initVel + perp * swim;
                break;
            }

            case SyzygyKoiKind.LunarBoomerang:
            {
                if (age < 44)
                {
                    Projectile.velocity *= 0.955f;
                }
                else if (age < 74)
                {
                    Projectile.velocity *= 0.86f;
                    Vector2 toMoon = (anchor - Projectile.Center).SafeNormalize(Vector2.UnitY);
                    float targetRot = toMoon.ToRotation() + curveRate * 0.42f;
                    Projectile.rotation = Projectile.rotation.AngleLerp(targetRot, 0.14f);
                    if (age == 58 && SurgeFragments.Observe)
                        AbyssalCinema.SpawnFlare(Projectile.Center, 96f, targetRot, 14, AbyssalCinema.AbyssalAzure);
                }
                else
                {
                    Vector2 toMoon = anchor - Projectile.Center;
                    float dist = toMoon.Length();
                    if (dist < 32f && age > 98) { Projectile.Kill(); return; }
                    Vector2 dir = toMoon / Math.Max(1f, dist);
                    float swirl = curveRate * MathHelper.Clamp(dist / 420f, 0.08f, 0.52f);
                    float spd = MathHelper.Lerp(4.2f, 15.8f, EaseInCubic(Unit((age - 74) / 34f)));
                    Projectile.velocity = dir.RotatedBy(swirl) * spd;
                }
                break;
            }

            case SyzygyKoiKind.ChordGlider:
            {
                Projectile.velocity = Projectile.velocity.RotatedBy(curveRate);
                break;
            }

            case SyzygyKoiKind.CoronaReturn:
            {
                Vector2 toCenter = anchor - Projectile.Center;
                float dist = toCenter.Length();
                if (dist < 42f && age > 35) { Projectile.Kill(); return; }
                Vector2 dir = toCenter / Math.Max(1f, dist);
                float swirl = curveRate * MathHelper.Clamp(dist / 580f, 0.10f, 0.46f);
                float spd = MathHelper.Lerp(7.2f, 14.2f, EaseOutExpo(age / 28f));
                Projectile.velocity = dir.RotatedBy(swirl) * spd;
                break;
            }
        }

        if (Projectile.velocity.LengthSquared() > 0.25f)
            Projectile.rotation = Projectile.velocity.ToRotation();

        if (!Main.dedServ && (age % 3) == 0)
            Lighting.AddLight(Projectile.Center, (IsSolar ? AbyssalCinema.SolarGold.Body : AbyssalCinema.AbyssalAzure.Body).ToVector3() * 0.42f);

        age++;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        Vector2 c = Projectile.Center;
        Vector2 nearest = Vector2.Clamp(c, targetHitbox.TopLeft(), targetHitbox.BottomRight());
        return Vector2.DistanceSquared(c, nearest) <= 16f * 16f;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 cam = Main.screenPosition;
        Vector2 pos = Projectile.Center - cam;
        Spectrum pal = IsSolar ? AbyssalCinema.SolarGold : AbyssalCinema.AbyssalAzure;
        float enter = EaseOutExpo((age + 1) / 9f);
        float fade = MathHelper.Clamp(Projectile.timeLeft / 14f, 0f, 1f) * enter;
        if (fade <= 0.01f) return false;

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
            AbyssalCinema.DrawSilkStrand(tail[..n], 26f, pal, 0.88f * fade, true);

        if (Kind == SyzygyKoiKind.LunarBoomerang && age is >= 44 and < 76)
        {
            float pulse = Sin(PI * Unit((age - 44) / 32f));
            AbyssalCinema.QueueCard("VFX/UE5_ShockwaveRing", pos, new Vector2(105f * (1.25f - 0.5f * pulse)), age * 0.08f, pal.Core, 0.78f * pulse, true);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", pos, new Vector2(128f, 48f) * pulse, Projectile.rotation, pal.Core, 0.96f * pulse, true);
        }

        string tex = IsSolar ? "VFX/Solfish" : "VFX/Lunafish";
        float swimWobble = 1f + 0.08f * Sin(age * 0.28f);
        Vector2 sz = new(96f, 96f * swimWobble);
        AbyssalCinema.QueueCard("VFX/SoftGlow", pos, new Vector2(96f), 0f, pal.Edge, 0.48f * fade, true);
        AbyssalCinema.QueueCard(tex, pos, sz * 1.06f, Projectile.rotation, pal.Edge, 0.55f * fade, true);
        AbyssalCinema.QueueCard(tex, pos, sz, Projectile.rotation, pal.Body, 0.96f * fade, true);
        AbyssalCinema.QueueCard(tex, pos, sz * 0.94f, Projectile.rotation, pal.Core, 0.72f * fade, true);
        AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", pos + Projectile.rotation.ToRotationVector2() * 14f, new Vector2(54f, 24f), Projectile.rotation, pal.Core, 0.84f * fade, true);
        return false;
    }
}

/// <summary>
/// Bold 64px Solar-Gold / Lunar-Azure 4-point celestial star comets with wide glowing tails.
/// </summary>
public sealed class SyzygyStar : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    SyzygyStarKind Kind => (SyzygyStarKind)(int)Projectile.ai[1];
    float Param => Projectile.ai[2];

    bool IsSolar => Kind == SyzygyStarKind.SolarComet || (Kind == SyzygyStarKind.FireworkRise && Param > 0f);
    int age;
    bool initialized;

    public override bool Clearable => Live;
    public override bool Live => age >= 6;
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
        Projectile.width = 20;
        Projectile.height = 20;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 195;
        Projectile.netImportant = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write((short)age);
        w.Write(initialized);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        age = r.ReadInt16();
        initialized = r.ReadBoolean();
    }

    public override void AI()
    {
        if (!initialized)
        {
            initialized = true;
            Projectile.timeLeft = Kind == SyzygyStarKind.FireworkRise ? 215 : 185;
        }

        if (Kind == SyzygyStarKind.FireworkRise)
        {
            Projectile.velocity.X *= 0.992f;
            Projectile.velocity.Y = Math.Min(7.2f, Projectile.velocity.Y + 0.145f);
        }
        else
        {
            if (Math.Abs(Param) > 0.0005f && Math.Abs(Param) < 0.08f)
                Projectile.velocity = Projectile.velocity.RotatedBy(Param);
            if (age < 42) Projectile.velocity *= 1.014f;
            if (Projectile.velocity.LengthSquared() > 19f * 19f)
                Projectile.velocity = Vector2.Normalize(Projectile.velocity) * 19f;
        }

        if (Projectile.velocity.LengthSquared() > 0.08f)
            Projectile.rotation = Projectile.velocity.ToRotation();

        if (!Main.dedServ && (age % 4) == 0)
            Lighting.AddLight(Projectile.Center, (IsSolar ? AbyssalCinema.SolarGold.Body : AbyssalCinema.AbyssalAzure.Body).ToVector3() * 0.36f);

        age++;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        Vector2 c = Projectile.Center;
        Vector2 nearest = Vector2.Clamp(c, targetHitbox.TopLeft(), targetHitbox.BottomRight());
        return Vector2.DistanceSquared(c, nearest) <= 13f * 13f;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 cam = Main.screenPosition;
        Vector2 pos = Projectile.Center - cam;
        Spectrum pal = IsSolar ? AbyssalCinema.SolarGold : AbyssalCinema.AbyssalAzure;
        float fade = MathHelper.Clamp(Projectile.timeLeft / 14f, 0f, 1f) * EaseOutExpo((age + 1) / 7f);
        if (fade <= 0.01f) return false;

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
            AbyssalCinema.DrawSilkStrand(tail[..n], 24f, pal, 0.92f * fade, true);

        float sz = 64f;
        float rot = Main.GlobalTimeWrappedHourly * 1.6f + Projectile.identity * 0.35f;
        AbyssalCinema.QueueCard("VFX/SoftGlow", pos, new Vector2(sz * 1.55f), 0f, pal.Edge, 0.54f * fade, true);
        AbyssalCinema.QueueCard("VFX/SoftGlow", pos, new Vector2(sz * 0.90f), 0f, pal.Body, 0.88f * fade, true);
        AbyssalCinema.QueueCard("VFX/SoftGlow", pos, new Vector2(sz * 0.50f), 0f, Color.White, 0.98f * fade, true);
        AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", pos, new Vector2(sz * 1.80f, sz * 0.78f), rot, pal.Core, 0.98f * fade, true);
        AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", pos, new Vector2(sz * 1.80f, sz * 0.78f), rot + PI * 0.5f, pal.Core, 0.92f * fade, true);
        return false;
    }
}
