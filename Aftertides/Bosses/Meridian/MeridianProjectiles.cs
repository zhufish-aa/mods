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

internal enum MeridianNeedleMode : byte
{
    CompassRose = 0,   // Expands in rotating Wind Rose -> Magnetic Lock -> snaps toward False North!
    GoldenAngle = 1    // Act 3 Phyllotaxis (137.5 deg) accelerating clockwork/vane starlight arrows!
}

/// <summary>
/// Shape 1: Compass Rose Wind-Vane Arrow (rendered with Boss 17's exclusive CompassVane + Vane + Firmament!).
/// Expands in nested rotating petals, manifests a Firmament star-lock crest, then snaps toward False North!
/// </summary>
public sealed class MeridianNeedle : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    MeridianNeedleMode Mode => (MeridianNeedleMode)(int)Projectile.ai[1];
    int PaletteId => (int)Projectile.ai[2];

    Vector2 roseCenter;
    float orbitAngle, orbitRadius, targetRadius, spinRate;
    float snapAngle, launchSpeed;
    int expandTicks, lockTicks, age;
    bool primed, snapped;
    readonly Vector2[] trail = new Vector2[9];
    int trailLen;

    public override string Voice => "Bearing";
    public override bool Clearable => true;
    public override bool Live => primed && (Mode == MeridianNeedleMode.GoldenAngle ? age >= 6 : age >= 12);
    public override bool Warning => primed && !Live;
    public override bool? CanDamage() => Live ? null : false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 380;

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
        Projectile.timeLeft = 220;
        Projectile.netImportant = true;
    }

    internal void PrimeRose(Vector2 center, float startAngle, float maxRadius, float spin, int expand, int holdLock, float falseNorthAngle, float speed)
    {
        roseCenter = center;
        orbitAngle = startAngle;
        orbitRadius = 24f;
        targetRadius = maxRadius;
        spinRate = spin;
        expandTicks = Math.Max(14, expand);
        lockTicks = Math.Max(14, holdLock);
        snapAngle = falseNorthAngle;
        launchSpeed = speed;
        age = 0;
        snapped = false;
        primed = true;
        Projectile.Center = center + startAngle.ToRotationVector2() * orbitRadius;
        Projectile.velocity = Vector2.Zero;
        Projectile.rotation = startAngle;
        Projectile.timeLeft = expandTicks + lockTicks + 125;
        Projectile.netUpdate = true;
    }

    internal void PrimeGolden(Vector2 start, Vector2 vel)
    {
        Projectile.Center = start;
        Projectile.velocity = vel;
        Projectile.rotation = vel.ToRotation();
        launchSpeed = vel.Length();
        age = 0;
        snapped = true;
        primed = true;
        Projectile.timeLeft = 145;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.Write(snapped);
        w.WriteVector2(roseCenter);
        w.Write(orbitAngle);
        w.Write(orbitRadius);
        w.Write(targetRadius);
        w.Write(spinRate);
        w.Write(snapAngle);
        w.Write(launchSpeed);
        w.Write((short)expandTicks);
        w.Write((short)lockTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        snapped = r.ReadBoolean();
        roseCenter = r.ReadVector2();
        orbitAngle = r.ReadSingle();
        orbitRadius = r.ReadSingle();
        targetRadius = r.ReadSingle();
        spinRate = r.ReadSingle();
        snapAngle = r.ReadSingle();
        launchSpeed = r.ReadSingle();
        expandTicks = r.ReadInt16();
        lockTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    Spectrum Tone => PaletteId switch
    {
        1 => Aureate,
        2 => Aureole.Summer,
        _ => Aureole.Winter
    };

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        age++;

        if (Mode == MeridianNeedleMode.CompassRose)
        {
            if (age <= expandTicks)
            {
                float p = EaseOutExpo(age / (float)expandTicks);
                orbitRadius = MathHelper.Lerp(26f, targetRadius, p);
                orbitAngle += spinRate * (1f - 0.55f * p);
                Projectile.Center = roseCenter + orbitAngle.ToRotationVector2() * orbitRadius;
                Projectile.velocity = Vector2.Zero;
                Projectile.rotation = orbitAngle;
            }
            else if (age <= expandTicks + lockTicks)
            {
                float lp = EaseInOutQuint((age - expandTicks) / (float)lockTicks);
                Projectile.velocity = Vector2.Zero;
                Projectile.rotation = MathHelper.WrapAngle(orbitAngle + MathHelper.WrapAngle(snapAngle - orbitAngle) * lp);
            }
            else
            {
                if (!snapped)
                {
                    snapped = true;
                    Vector2 dir = snapAngle.ToRotationVector2();
                    Projectile.velocity = dir * launchSpeed;
                    Projectile.rotation = snapAngle;
                    if (!Main.dedServ && !Glass.Quiet)
                        TideFX.Spray(Projectile.identity * 31, Projectile.Center - Main.screenPosition, -dir * 3.5f, Sigil.SharpSpark, Tone, 4, 4.2f, 15, 10f);
                }
                else
                {
                    float spd = Projectile.velocity.Length();
                    if (spd < 22f) Projectile.velocity *= 1.016f;
                    Projectile.rotation = Projectile.velocity.ToRotation();
                }
            }
        }
        else
        {
            float spd = Projectile.velocity.Length();
            if (spd < 21f) Projectile.velocity *= 1.014f;
            Projectile.rotation = Projectile.velocity.ToRotation();
        }

        if (trailLen < trail.Length) trailLen++;
        for (int i = trailLen - 1; i > 0; i--) trail[i] = trail[i - 1];
        trail[0] = Projectile.Center;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 p = Projectile.Center - cam;
        if (!TideFX.InRange(p, 260f)) return false;

        float t = Main.GlobalTimeWrappedHourly * 2.2f + Projectile.identity * 0.17f;
        float vanish = 1f - Unit(Projectile.timeLeft / 16f);
        float gain = Unit(age / 5f) * (1f - EaseInCubic(vanish));
        Vector2 dir = Projectile.rotation.ToRotationVector2();
        float lockFlash = (Mode == MeridianNeedleMode.CompassRose && age > expandTicks && age <= expandTicks + lockTicks)
            ? Sin(PI * ((age - expandTicks) / (float)lockTicks))
            : 0f;

        // 1. Soot ink halo + native TideFX wake ribbon (gives Boss 17's crisp contrast over starry sky!)
        TideFX.Stamp(Sigil.SmokePuff, p, new(46f, 34f), Projectile.rotation, Soot, 0.72f * gain, -t, vanish);
        if (trailLen >= 3 && snapped)
        {
            Span<Vector2> pts = stackalloc Vector2[trailLen];
            for (int i = 0; i < trailLen; i++) pts[i] = trail[i] - cam;
            TideFX.Trail(pts, 17f, Tone, 0.72f * gain, t, vanish);
        }

        // 2. Boss 17's iconic blazing feathered spirit arrow (CompassVane) — or clockwork brass Vane for GoldenAngle!
        Sigil bodySigil = Mode == MeridianNeedleMode.GoldenAngle && (Projectile.identity & 1) == 0 ? Sigil.Vane : Sigil.CompassVane;
        Vector2 sz = bodySigil == Sigil.Vane ? new(48f, 40f) : new(82f, 64f);
        TideFX.Stamp(bodySigil, p - dir * 10f, sz, Projectile.rotation, Tone, gain, t, vanish);
        TideFX.Stamp(Sigil.SharpSpark, p + dir * 6f, new(34f, 16f), Projectile.rotation, Aureole.Pearl, 0.90f * gain, -t, vanish);

        // 3. Magnetic Lock baroque Firmament crest right before snapping toward False North!
        if (lockFlash > 0.12f)
        {
            TideFX.Stamp(Sigil.Firmament, p, new(54f * lockFlash), Projectile.rotation + PI * 0.5f,
                Aureole.Pearl, 0.88f * lockFlash * gain, t);
        }

        if (!Glass.Quiet && snapped && age % 11 == 0)
            TideFX.Spray(Projectile.identity + age * 13, p, -dir * 2.2f, Sigil.SharpSpark, Tone, 2, 2.2f, 11, 8f);
        return false;
    }
}

/// <summary>
/// Shape 2: Curved Mercator Globe-Projection Lattice (Meridian Arcs + Parallel Rings + Firmament Star Nodes + Noctant Doldrums Safe Eye!).
/// Rendered 100% with Boss 17's exclusive TideFX trails, Firmament stars, and Noctant safe dial.
/// </summary>
public sealed class MeridianLattice : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    Vector2 gridCenter;
    float gridSpanX, gridSpanY;
    float shearDir;
    int safeCol, safeRow;
    int warnTicks, liveTicks, fadeTicks, age;
    bool primed, foldedFx;

    public override string Voice => "Lattice";
    public override bool Clearable => false;
    public override bool Live => primed && age >= warnTicks && age < warnTicks + liveTicks;
    public override bool Warning => primed && age < warnTicks;
    public override bool? CanDamage() => Live ? null : false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2400;

    public override void SetDefaults()
    {
        Projectile.width = 48;
        Projectile.height = 48;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 180;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 center, float spanX, float spanY, float shear, int safeC, int safeR, int warn = 36, int live = 54, int fade = 18)
    {
        gridCenter = center;
        gridSpanX = spanX;
        gridSpanY = spanY;
        shearDir = shear >= 0 ? 1f : -1f;
        safeCol = Math.Clamp(safeC, -1, 1);
        safeRow = Math.Clamp(safeR, -1, 1);
        warnTicks = Math.Max(22, warn);
        liveTicks = Math.Max(26, live);
        fadeTicks = Math.Max(12, fade);
        age = 0;
        foldedFx = false;
        primed = true;
        Projectile.Center = center;
        Projectile.timeLeft = warnTicks + liveTicks + fadeTicks + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(gridCenter);
        w.Write(gridSpanX);
        w.Write(gridSpanY);
        w.Write(shearDir);
        w.Write((sbyte)safeCol);
        w.Write((sbyte)safeRow);
        w.Write((short)warnTicks);
        w.Write((short)liveTicks);
        w.Write((short)fadeTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        gridCenter = r.ReadVector2();
        gridSpanX = r.ReadSingle();
        gridSpanY = r.ReadSingle();
        shearDir = r.ReadSingle();
        safeCol = r.ReadSByte();
        safeRow = r.ReadSByte();
        warnTicks = r.ReadInt16();
        liveTicks = r.ReadInt16();
        fadeTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    Vector2 ChartPoint(float u, float v, float fold)
    {
        float lonBow = u * (1f + 0.14f * (1f - v * v * 0.35f));
        float latBow = v * (1f + 0.08f * (1f - u * u * 0.15f));
        float sx = lonBow * (gridSpanX * 0.25f) + latBow * (gridSpanY * 0.16f) * fold * shearDir;
        float sy = latBow * (gridSpanY * 0.33f) - lonBow * (gridSpanX * 0.07f) * fold * shearDir;
        float squeeze = 1f - 0.12f * fold;
        return gridCenter + new Vector2(sx * squeeze, sy * squeeze);
    }

    float FoldAmount(int atAge)
    {
        if (atAge < warnTicks) return 0f;
        float p = Unit((atAge - warnTicks) / (float)Math.Max(1, liveTicks));
        return EaseInOutQuint(p) * 1.15f;
    }

    bool HitsChart(Rectangle box, int atAge)
    {
        float fold = FoldAmount(atAge);
        Vector2 safeCenter = ChartPoint(safeCol * 0.5f, safeRow * 0.5f, fold);
        if (Vector2.DistanceSquared(box.Center.ToVector2(), safeCenter) < 66f * 66f) return false;

        for (int m = -2; m <= 2; m++)
        {
            Vector2 prev = ChartPoint(m, -1.6f, fold);
            for (int s = 1; s <= 6; s++)
            {
                float v = MathHelper.Lerp(-1.6f, 1.6f, s / 6f);
                Vector2 cur = ChartPoint(m, v, fold);
                float z = 0f;
                if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), prev, cur, 14f, ref z)) return true;
                prev = cur;
            }
        }
        for (int pIdx = 0; pIdx < 4; pIdx++)
        {
            float v = -1.5f + pIdx;
            Vector2 prev = ChartPoint(-2.1f, v, fold);
            for (int s = 1; s <= 6; s++)
            {
                float u = MathHelper.Lerp(-2.1f, 2.1f, s / 6f);
                Vector2 cur = ChartPoint(u, v, fold);
                float z = 0f;
                if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), prev, cur, 13f, ref z)) return true;
                prev = cur;
            }
        }
        return false;
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        int simAge = age + leadTicks;
        if (simAge < 0 || simAge >= warnTicks + liveTicks) return false;
        return HitsChart(box, simAge);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        return HitsChart(targetHitbox, age);
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        if (age == warnTicks && !foldedFx)
        {
            foldedFx = true;
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.52f, Pitch = 0.28f }, gridCenter);
                if (!Glass.Quiet)
                {
                    Vector2 cam = Main.screenPosition;
                    for (int m = -1; m <= 1; m++)
                        for (int r = -1; r <= 1; r++)
                            TideFX.Spray(Projectile.identity + m * 31 + r * 17, ChartPoint(m, r * 0.5f, 0f) - cam,
                                Vector2.Zero, Sigil.Shard, Aureate, 3, 4.6f, 18, 10f, 0.05f);
                }
            }
        }
        age++;
        if (age >= warnTicks + liveTicks + fadeTicks) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        float flow = age * 0.14f;
        float fold = FoldAmount(age);
        bool live = age >= warnTicks;
        float vanish = age >= warnTicks + liveTicks ? Unit((age - warnTicks - liveTicks) / (float)fadeTicks) : 0f;
        float gain = Unit(age / 10f) * (1f - EaseInCubic(vanish));
        float warnP = Unit(age / (float)warnTicks);

        float wMer = live ? 20f * gain : MathHelper.Lerp(4.5f, 9.5f, warnP);
        float wPar = live ? 18f * gain : MathHelper.Lerp(4.0f, 8.5f, warnP);
        float al = live ? 0.92f * gain : (0.30f + 0.45f * warnP);

        // 1. Five curved Golden Meridian Longitude Arcs (fast downward-flowing energy + travelling starlight pulse!)
        Span<Vector2> pts = stackalloc Vector2[13];
        for (int m = -2; m <= 2; m++)
        {
            for (int i = 0; i < 13; i++)
                pts[i] = ChartPoint(m, MathHelper.Lerp(-1.65f, 1.65f, i / 12f), fold) - cam;
            TideFX.Trail(pts, wMer, live ? Aureate : Brass, al, flow * 0.95f + m * 0.25f, vanish, live);
            if (live)
            {
                TideFX.Trail(pts, wMer * 0.36f, Aureole.Pearl, al * 0.92f, flow * 1.65f + m * 0.25f, vanish, true);
                float pr = flow * 0.28f + (m + 2) * 0.19f;
                float pu = pr - Floor(pr);
                Vector2 pp = ChartPoint(m, MathHelper.Lerp(-1.55f, 1.55f, pu), fold) - cam;
                Vector2 pt2 = ChartPoint(m, MathHelper.Lerp(-1.55f, 1.55f, Min(1f, pu + 0.04f)), fold) - cam;
                TideFX.Stamp(Sigil.SharpSpark, pp, new(56f * gain, 16f * gain), (pt2 - pp).ToRotation(), Aureole.Pearl, al, flow);
            }
        }

        // 2. Four curved Cyan Parallel Latitude Rings (fast rightward-flowing energy + travelling glint!)
        for (int pIdx = 0; pIdx < 4; pIdx++)
        {
            float v = -1.5f + pIdx;
            for (int i = 0; i < 13; i++)
                pts[i] = ChartPoint(MathHelper.Lerp(-2.15f, 2.15f, i / 12f), v, fold) - cam;
            TideFX.Trail(pts, wPar, live ? Aureole.Winter : Frosted, al * 0.92f, flow * 1.05f + pIdx * 0.3f, vanish, live);
            if (live)
            {
                TideFX.Trail(pts, wPar * 0.34f, Aureole.Pearl, al * 0.85f, flow * 1.75f + pIdx * 0.3f, vanish, true);
                float pr = flow * 0.26f + pIdx * 0.27f;
                float pu = pr - Floor(pr);
                Vector2 pp = ChartPoint(MathHelper.Lerp(-2.0f, 2.0f, pu), v, fold) - cam;
                Vector2 pt2 = ChartPoint(MathHelper.Lerp(-2.0f, 2.0f, Min(1f, pu + 0.04f)), v, fold) - cam;
                TideFX.Stamp(Sigil.SharpSpark, pp, new(54f * gain, 15f * gain), (pt2 - pp).ToRotation(), Aureole.Pearl, al, flow);
            }
        }

        // 3. Boss 17's own ornate Firmament star-crests at lattice intersections!
        float t = age * 0.055f;
        for (int m = -2; m <= 2; m++)
        {
            for (int pIdx = 0; pIdx < 4; pIdx++)
            {
                Vector2 pt = ChartPoint(m, -1.5f + pIdx, fold) - cam;
                if (!TideFX.InRange(pt, 90f)) continue;
                float sz = live ? 40f * gain : 26f * warnP;
                TideFX.Stamp(Sigil.Firmament, pt, new(sz), t * 0.3f, live ? Aureate : Frosted, al * 0.88f, t, vanish);
                if (live && age < warnTicks + 5) TideFX.Flash(pt, 56f, Aureate, age - warnTicks, 0.72f);
            }
        }

        // 4. Doldrums Safe Eye: Boss 17's own calm translucent Noctant dial marking the safe pocket!
        Vector2 eyePos = ChartPoint(safeCol * 0.5f, safeRow * 0.5f, fold) - cam;
        TideFX.Stamp(Sigil.Noctant, eyePos, new(126f * gain), t * 0.45f, Frosted, 0.52f * gain, t, vanish);
        TideFX.Stamp(Sigil.Firmament, eyePos, new(54f * gain), -t * 0.6f, Aureole.Pearl, 0.58f * gain, -t, vanish);
        return false;
    }
}

/// <summary>
/// Shape 3: Astronomical Constellation Fuse Chain (Big Dipper / Orion / Southern Cross / Cassiopeia!).
/// Star nodes are Boss 17's Firmament emblems; a blazing CompassVane fuse bolt races star-to-star,
/// igniting Noctant bursts and launching perpendicular curved Vanefire plumes!
/// </summary>
public sealed class MeridianConstellation : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    int StarCount;
    readonly Vector2[] stars = new Vector2[7];
    int warnTicks, segTicks, age;
    int lastTriggeredNode = -1;
    bool primed;

    public override string Voice => "Constellation";
    public override bool Clearable => false;
    public override bool Live => primed && age >= warnTicks && age < warnTicks + Math.Max(1, StarCount - 1) * segTicks + 14;
    public override bool Warning => primed && age < warnTicks;
    public override bool? CanDamage() => Live ? null : false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2200;

    public override void SetDefaults()
    {
        Projectile.width = 40;
        Projectile.height = 40;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 180;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 center, float scale, float rot, int pattern, int warn = 24, int ticksPerSeg = 10)
    {
        Vector2[] shape = (pattern & 3) switch
        {
            0 => new Vector2[] { new(-1.15f, -0.35f), new(-0.68f, -0.45f), new(-0.22f, -0.25f), new(0.18f, -0.05f), new(0.26f, 0.42f), new(0.82f, 0.40f), new(0.88f, -0.10f) },
            1 => new Vector2[] { new(-0.85f, -0.75f), new(-0.18f, -0.05f), new(0.05f, 0.02f), new(0.28f, 0.10f), new(0.86f, -0.68f), new(0.75f, 0.72f), new(-0.72f, 0.68f) },
            2 => new Vector2[] { new(0f, -0.95f), new(0f, 0.05f), new(0f, 0.92f), new(-0.72f, -0.10f), new(0.76f, 0.02f) },
            _ => new Vector2[] { new(-1.10f, 0.35f), new(-0.55f, -0.45f), new(0.0f, 0.25f), new(0.55f, -0.50f), new(1.10f, 0.32f) }
        };
        StarCount = shape.Length;
        for (int i = 0; i < StarCount; i++)
            stars[i] = center + shape[i].RotatedBy(rot) * scale;
        warnTicks = Math.Max(16, warn);
        segTicks = Math.Max(8, ticksPerSeg);
        age = 0;
        lastTriggeredNode = -1;
        primed = true;
        Projectile.Center = center;
        Projectile.timeLeft = warnTicks + (StarCount - 1) * segTicks + 34;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.Write((byte)StarCount);
        for (int i = 0; i < StarCount; i++) w.WriteVector2(stars[i]);
        w.Write((short)warnTicks);
        w.Write((short)segTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        StarCount = Math.Clamp((int)r.ReadByte(), 2, 7);
        for (int i = 0; i < StarCount; i++) stars[i] = r.ReadVector2();
        warnTicks = r.ReadInt16();
        segTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    float FuseProgress(int atAge) => (atAge - warnTicks) / (float)Math.Max(1, segTicks);

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed || StarCount < 2) return false;
        int simAge = age + leadTicks;
        if (simAge < warnTicks - 12 || simAge >= warnTicks + (StarCount - 1) * segTicks + 14) return false;
        float fp = FuseProgress(simAge);
        for (int i = 0; i < StarCount - 1; i++)
        {
            if (fp < i - 0.8f || fp > i + 2.2f) continue;
            float z = 0f;
            if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), stars[i], stars[i + 1], 24f, ref z)) return true;
        }
        return false;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live || StarCount < 2) return false;
        float fp = FuseProgress(age);
        for (int i = 0; i < StarCount - 1; i++)
        {
            if (fp < i || fp > i + 1.55f) continue;
            Vector2 end = fp < i + 1f ? Vector2.Lerp(stars[i], stars[i + 1], fp - i) : stars[i + 1];
            float z = 0f;
            if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), stars[i], end, 22f, ref z)) return true;
        }
        return false;
    }

    public override void AI()
    {
        if (!primed || StarCount < 2) { Projectile.Kill(); return; }
        if (age >= warnTicks)
        {
            float fp = FuseProgress(age);
            int reached = Math.Min(StarCount - 1, (int)Floor(fp));
            if (reached > lastTriggeredNode && reached >= 0 && reached < StarCount)
            {
                lastTriggeredNode = reached;
                Vector2 node = stars[reached];
                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.44f, Pitch = -0.12f + reached * 0.11f }, node);
                    if (!Glass.Quiet)
                        TideFX.Spray(Projectile.identity * 41 + reached * 19, node - Main.screenPosition,
                            Vector2.Zero, Sigil.SharpSpark, Aureate, 8, 6.2f, 18, 12f);
                }

                // Spawn twin curved Vanefire plumes perpendicular to the constellation line!
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    Vector2 tang = reached < StarCount - 1 ? (stars[reached + 1] - node) : (node - stars[reached - 1]);
                    tang = tang.SafeNormalize(Vector2.UnitX);
                    Vector2 norm = new(-tang.Y, tang.X);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), node, norm * (side * 10.2f),
                            ModContent.ProjectileType<MeridianFeather>(), Projectile.damage, 1f, Main.myPlayer, Host, 0, side > 0 ? 0 : 1);
                        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is MeridianFeather mf)
                            mf.Prime(node, norm * (side * 10.2f), 0.014f * side, flipTick: 0);
                    }
                }
            }
        }
        age++;
        if (age >= warnTicks + (StarCount - 1) * segTicks + 30) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed || StarCount < 2) return false;
        Vector2 cam = Main.screenPosition;
        int totalLive = (StarCount - 1) * segTicks;
        float vanish = age >= warnTicks + totalLive + 10 ? Unit((age - warnTicks - totalLive - 10) / 20f) : 0f;
        float globalGain = 1f - EaseInCubic(vanish);
        float fp = FuseProgress(age);
        float t = Main.GlobalTimeWrappedHourly * 2.2f;

        // 1. Blueprint chart wires + blazing triple-layered StainedBeam fuse segments!
        for (int i = 0; i < StarCount - 1; i++)
        {
            Vector2 a = stars[i] - cam;
            Vector2 b = stars[i + 1] - cam;
            float appear = Unit((age - i * 3f) / 10f) * globalGain;
            if (appear <= 0.01f) continue;

            Pen(a, b, 6.5f, Frosted, appear * 0.50f, t + i * 0.2f, vanish);

            if (fp >= i)
            {
                float segP = Unit(fp - i);
                float segFade = fp > i + 1.15f ? 1f - Unit((fp - i - 1.15f) / 1.1f) : 1f;
                if (segFade > 0.02f)
                {
                    Vector2 head = Vector2.Lerp(a, b, segP);
                    float cFlow = age * 0.16f + i * 0.4f;
                    Vector2 segDir = (b - a).SafeNormalize(Vector2.UnitX);
                    Vector2 segPerp = new(-segDir.Y, segDir.X);
                    Span<Vector2> beamPts = stackalloc Vector2[14];
                    Span<Vector2> helixPts = stackalloc Vector2[14];
                    for (int k = 0; k < 14; k++)
                    {
                        float u = k / 13f;
                        beamPts[k] = Vector2.Lerp(a, head, u);
                        helixPts[k] = beamPts[k] + segPerp * (11f * segFade * Sin(u * 14f - cFlow * 6.5f) * Sin(PI * u));
                    }
                    TideFX.Trail(beamPts, 34f * segFade, Brass, 0.80f * segFade * globalGain, cFlow * 0.85f, vanish, true);
                    TideFX.Trail(beamPts, 22f * segFade, Aureole.Winter, 0.94f * segFade * globalGain, cFlow * 1.35f, vanish, true);
                    TideFX.Trail(beamPts, 8f * segFade, Aureole.Pearl, 0.92f * segFade * globalGain, cFlow * 1.95f, vanish, true);
                    TideFX.Trail(helixPts, 9f * segFade, Aureate, 0.84f * segFade * globalGain, cFlow * 1.6f, vanish, true);

                    // Blazing CompassVane spirit arrow racing along the star polyline!
                    if (segP < 0.99f)
                    {
                        float dirAng = (b - a).ToRotation();
                        TideFX.Stamp(Sigil.CompassVane, head, new(112f, 84f), dirAng, Aureate, globalGain, t, vanish);
                    }
                }
            }
        }

        // 2. Boss 17's own baroque Firmament star-nodes + Noctant halo when ignited!
        for (int i = 0; i < StarCount; i++)
        {
            float appear = Unit((age - i * 3f) / 8f) * globalGain;
            if (appear <= 0.01f) continue;
            Vector2 sp = stars[i] - cam;
            bool lit = fp >= i;
            float sinceLit = lit ? (fp - i) * segTicks : -1f;

            TideFX.Stamp(Sigil.SmokePuff, sp, new(lit ? 96f : 56f), t * 0.5f + i, Soot, 0.62f * appear, t, vanish);
            if (lit)
            {
                float pop = EaseOutBack(Unit(sinceLit / 10f));
                TideFX.Stamp(Sigil.Noctant, sp, new(98f * pop), t * 0.9f + i, Aureole.Winter, 0.84f * appear, t, vanish);
                TideFX.Stamp(Sigil.Firmament, sp, new(76f * pop), -t * 0.4f, Aureate, 0.95f * appear, -t, vanish);
                if (sinceLit < 15f) Flare(sp, 148f, Aureate, (int)sinceLit, Projectile.identity + i * 17, 0.88f);
            }
            else
            {
                TideFX.Stamp(Sigil.Firmament, sp, new(48f), t * 0.35f + i, Frosted, 0.72f * appear, t, vanish);
            }
        }
        return false;
    }
}

/// <summary>
/// Shape 4: Baroque Brass Sextant Caliper (anchored by Boss 17's winged SextantSail + Meridian crescent + Vane degree ticks!).
/// Twin graduated brass caliper blades snap shut and shed all Degree-Tick Vanefire plumes in a crescent fan!
/// </summary>
public sealed class MeridianSextant : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    Vector2 pivot;
    float centerAngle, radius, openHalfSpan, closeHalfSpan;
    int warnTicks, snapTicks, fadeTicks, age;
    bool primed, snappedVolley;

    public override string Voice => "Sextant";
    public override bool Clearable => false;
    public override bool Live => primed && age >= warnTicks && age < warnTicks + snapTicks;
    public override bool Warning => primed && age < warnTicks;
    public override bool? CanDamage() => Live ? null : false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;

    public override void SetDefaults()
    {
        Projectile.width = 40;
        Projectile.height = 40;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 140;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 origin, float aimAngle, float rad = 445f, int warn = 28, int snap = 20, int fade = 16)
    {
        pivot = origin;
        centerAngle = aimAngle;
        radius = rad;
        openHalfSpan = 1.28f;
        closeHalfSpan = 0.22f;
        warnTicks = Math.Max(18, warn);
        snapTicks = Math.Max(14, snap);
        fadeTicks = Math.Max(10, fade);
        age = 0;
        snappedVolley = false;
        primed = true;
        Projectile.Center = origin;
        Projectile.timeLeft = warnTicks + snapTicks + fadeTicks + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(pivot);
        w.Write(centerAngle);
        w.Write(radius);
        w.Write((short)warnTicks);
        w.Write((short)snapTicks);
        w.Write((short)fadeTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        pivot = r.ReadVector2();
        centerAngle = r.ReadSingle();
        radius = r.ReadSingle();
        warnTicks = r.ReadInt16();
        snapTicks = r.ReadInt16();
        fadeTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    float CurrentHalfSpan(int atAge)
    {
        if (atAge < warnTicks) return openHalfSpan + 0.07f * Sin(PI * Unit(atAge / (float)warnTicks));
        float p = EaseInOutQuint(Unit((atAge - warnTicks) / (float)Math.Max(1, snapTicks)));
        return MathHelper.Lerp(openHalfSpan, closeHalfSpan, p);
    }

    bool HitsCaliper(Rectangle box, int atAge)
    {
        float hs = CurrentHalfSpan(atAge);
        for (int side = -1; side <= 1; side += 2)
        {
            float armAng = centerAngle + hs * side;
            Vector2 end = pivot + armAng.ToRotationVector2() * radius;
            float z = 0f;
            if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), pivot, end, 22f, ref z)) return true;
        }
        return false;
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        int simAge = age + leadTicks;
        if (simAge < 0 || simAge >= warnTicks + snapTicks) return false;
        return HitsCaliper(box, simAge);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        return HitsCaliper(targetHitbox, age);
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        if ((uint)Host < Main.maxNPCs && Main.npc[Host].active && age < warnTicks)
            pivot = Main.npc[Host].Center;

        if (age == warnTicks + snapTicks - 4 && !snappedVolley)
        {
            snappedVolley = true;
            Vector2 snapPt = pivot + centerAngle.ToRotationVector2() * (radius * 0.72f);
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.68f, Pitch = 0.14f }, snapPt);
                if (!Glass.Quiet)
                    TideFX.Spray(Projectile.identity * 53, snapPt - Main.screenPosition, centerAngle.ToRotationVector2() * 6f, Sigil.Shard, Aureate, 14, 7.2f, 22, 12f, 0.05f);
            }

            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                const int ticks = 9;
                for (int i = 0; i < ticks; i++)
                {
                    float u = (i / (float)(ticks - 1)) - 0.5f;
                    float ang = centerAngle + u * 1.12f;
                    Vector2 spawn = pivot + ang.ToRotationVector2() * (radius * 0.80f);
                    Vector2 vel = ang.ToRotationVector2() * (13.2f - Abs(u) * 3.0f);
                    int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), spawn, vel,
                        ModContent.ProjectileType<MeridianFeather>(), Projectile.damage, 1f, Main.myPlayer, Host, 0, (i & 1));
                    if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is MeridianFeather mf)
                        mf.Prime(spawn, vel, 0.009f * Math.Sign(u), flipTick: 0);
                }
            }
        }
        if (Live && age % 3 == 0 && !Main.dedServ && !Glass.Quiet)
        {
            float hsLive = CurrentHalfSpan(age);
            Vector2 cam = Main.screenPosition;
            for (int side = -1; side <= 1; side += 2)
            {
                float armAng = centerAngle + hsLive * side;
                Vector2 dir = armAng.ToRotationVector2();
                float dist = radius * (0.24f + ((age * 29 + side * 13 + Projectile.identity) & 63) / 88f);
                TideFX.Spray(Projectile.identity * 19 + age * 7 + side, pivot + dir * dist - cam,
                    dir * 5.2f, Sigil.SharpSpark, Aureate, 2, 4.4f, 14, 11f);
            }
        }
        age++;
        if (age >= warnTicks + snapTicks + fadeTicks) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 o = pivot - cam;
        float flow = age * 0.165f;
        float hs = CurrentHalfSpan(age);
        bool live = age >= warnTicks;
        float vanish = age >= warnTicks + snapTicks ? Unit((age - warnTicks - snapTicks) / (float)fadeTicks) : 0f;
        float gain = Unit(age / 8f) * (1f - EaseInCubic(vanish));
        float warnP = Unit(age / (float)warnTicks);
        float al = live ? 0.96f * gain : (0.36f + 0.52f * warnP);

        // 1. Pivot Winged SextantSail instrument!
        TideFX.Stamp(Sigil.SextantSail, o + centerAngle.ToRotationVector2() * 48f, new(245f * gain, 205f * gain),
            centerAngle, live ? Aureate : Frosted, al * 0.86f, flow * 0.45f, vanish);

        // 2. Curved Graduated Brass Sextant Arc via fast-flowing TideFX ribbons + travelling spark glint!
        const int arcSegs = 21;
        Span<Vector2> arcPts = stackalloc Vector2[arcSegs];
        for (int i = 0; i < arcSegs; i++)
        {
            float a = centerAngle + MathHelper.Lerp(-hs, hs, i / (float)(arcSegs - 1));
            arcPts[i] = o + a.ToRotationVector2() * radius;
        }
        TideFX.Trail(arcPts, live ? 26f * gain : 11f, Brass, al * 0.84f, flow * 0.95f, vanish, live);
        TideFX.Trail(arcPts, live ? 10f * gain : 4.5f, Aureole.Pearl, al * 0.92f, flow * 1.55f, vanish, live);

        // 3. Crisp Clockwork Vane Degree-Ticks protruding along the graduated rim!
        const int tickMarks = 11;
        for (int i = 0; i < tickMarks; i++)
        {
            float a = centerAngle + MathHelper.Lerp(-hs, hs, i / (float)(tickMarks - 1));
            Vector2 dir = a.ToRotationVector2();
            bool major = (i % 2) == 0;
            Vector2 tp = o + dir * radius;
            TideFX.Stamp(Sigil.Vane, tp, major ? new(42f * gain, 34f * gain) : new(28f * gain, 22f * gain),
                a, major ? Aureate : Aureole.Winter, al * 0.92f, flow * 0.6f + i * 0.2f, vanish);
        }

        // 4. Twin Caliper Scissor Blades: vivid outward-surging plasma ribbons + twisting helical filaments + racing CompassVane pulses!
        const int bSegs = 24;
        Span<Vector2> blade = stackalloc Vector2[bSegs];
        Span<Vector2> helix = stackalloc Vector2[bSegs];
        for (int side = -1; side <= 1; side += 2)
        {
            float armAng = centerAngle + hs * side;
            Vector2 dir = armAng.ToRotationVector2();
            Vector2 perp = new(-dir.Y, dir.X);
            Vector2 tip = o + dir * (radius * 1.04f);
            for (int k = 0; k < bSegs; k++) blade[k] = Vector2.Lerp(o, tip, k / (float)(bSegs - 1));
            if (live)
            {
                // All 3 core plasma layers flow rapidly OUTWARD (pivot -> tip) at staggered velocities!
                TideFX.Trail(blade, 40f * gain, Brass, al * 0.84f, flow * 0.85f, vanish, true);
                TideFX.Trail(blade, 24f * gain, Aureate, al, flow * 1.35f, vanish, true);
                TideFX.Trail(blade, 9f * gain, Aureole.Pearl, al * 0.95f, flow * 1.95f, vanish, true);

                // Twin opposing helical energy strands whipping rapidly outward along each caliper blade!
                for (int h = -1; h <= 1; h += 2)
                {
                    for (int k = 0; k < bSegs; k++)
                    {
                        float u = k / (float)(bSegs - 1);
                        float env = Sin(PI * u);
                        float wave = (16f + 6f * Sin(u * 10f - flow * 8.5f)) * h * env * Sin(u * 15f - flow * 7.2f + h * 1.1f);
                        helix[k] = blade[k] + perp * wave;
                    }
                    TideFX.Trail(helix, 10f * gain, h > 0 ? Aureole.Summer : Aureole.Winter, al * 0.88f, flow * 1.55f, vanish, true);
                }

                // 3 blazing CompassVane energy pulses streaming continuously from pivot -> tip!
                for (int j = 0; j < 3; j++)
                {
                    float raw = j / 3f + flow * 0.26f;
                    float pu = raw - Floor(raw);
                    Vector2 vp = Vector2.Lerp(o, tip, 0.14f + 0.84f * pu);
                    float pulseSz = (0.78f + 0.22f * Sin(pu * PI)) * gain;
                    TideFX.Stamp(Sigil.CompassVane, vp, new(118f * pulseSz, 86f * pulseSz), armAng,
                        (j & 1) == 0 ? Aureate : Aureole.Summer, al * 0.86f, flow, vanish);
                }

                TideFX.Stamp(Sigil.CompassVane, tip, new(126f * gain, 94f * gain), armAng, Aureate, al, flow, vanish);
            }
            else
            {
                Pen(o, tip, 7f + 7f * warnP, Brass, al * 0.78f, flow * 1.1f, vanish);
                TideFX.Stamp(Sigil.CompassVane, Vector2.Lerp(o, tip, 0.25f + 0.65f * warnP), new(96f, 68f), armAng, Frosted, al * 0.82f, flow);
            }
        }

        if (snappedVolley && age < warnTicks + snapTicks + 8)
            Flare(o + centerAngle.ToRotationVector2() * (radius * 0.72f), 210f, Aureate, age - (warnTicks + snapTicks - 4), Projectile.identity, 0.92f, centerAngle);
        return false;
    }
}

/// <summary>
/// Shape 5: Curving Coriolis Trade-Wind Plumes (Boss 17's exclusive curled Vanefire + ChoirQuill sprites!).
/// Curves smoothly in an aerodynamic arc; if flipTick > 0, executes a crisp S-curve Coriolis wind-shift
/// flashing Cyan -> Gold with a Firmament gust glint (ZERO weird screen-wide horizontal line!).
/// </summary>
public sealed class MeridianFeather : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    int PaletteId => (int)Projectile.ai[2];

    float curlRate;
    int flipAtTick, age;
    bool primed, flipped;
    readonly Vector2[] trail = new Vector2[9];
    int trailLen;

    public override string Voice => "WindVane";
    public override bool Clearable => true;
    public override bool Live => primed && age >= 5;
    public override bool Warning => primed && age < 5;
    public override bool? CanDamage() => Live ? null : false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 320;

    public override void SetDefaults()
    {
        Projectile.width = 22;
        Projectile.height = 22;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 165;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 start, Vector2 vel, float curl, int flipTick = 0)
    {
        Projectile.Center = start;
        Projectile.velocity = vel;
        Projectile.rotation = vel.ToRotation();
        curlRate = curl;
        flipAtTick = flipTick;
        age = 0;
        flipped = false;
        primed = true;
        Projectile.timeLeft = 165;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.Write(curlRate);
        w.Write((short)flipAtTick);
        w.Write(flipped);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        curlRate = r.ReadSingle();
        flipAtTick = r.ReadInt16();
        flipped = r.ReadBoolean();
        age = r.ReadInt16();
        primed = true;
    }

    Spectrum Tone => flipped
        ? Aureate
        : (PaletteId == 1 ? Aureate : Aureole.Winter);

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        age++;

        if (Abs(curlRate) > 0.0001f)
            Projectile.velocity = Projectile.velocity.RotatedBy(curlRate);
        float spd = Projectile.velocity.Length();
        if (spd > 0.1f && spd < 18.5f) Projectile.velocity *= 1.007f;
        Projectile.rotation = Projectile.velocity.ToRotation();

        // Mid-flight S-curve Coriolis Trade-Wind Flip (Cyan -> Gold with clean spark burst!)
        if (!flipped && flipAtTick > 0 && age == flipAtTick)
        {
            flipped = true;
            curlRate = -curlRate * 1.25f;
            if (!Main.dedServ && !Glass.Quiet)
                TideFX.Spray(Projectile.identity * 29 + age, Projectile.Center - Main.screenPosition,
                    Projectile.velocity * 0.25f, Sigil.SharpSpark, Aureate, 5, 4.6f, 16, 10f);
        }

        if (trailLen < trail.Length) trailLen++;
        for (int i = trailLen - 1; i > 0; i--) trail[i] = trail[i - 1];
        trail[0] = Projectile.Center;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 p = Projectile.Center - cam;
        if (!TideFX.InRange(p, 240f)) return false;

        float t = Main.GlobalTimeWrappedHourly * 2.4f + Projectile.identity * 0.19f;
        float vanish = 1f - Unit(Projectile.timeLeft / 16f);
        float gain = Unit(age / 5f) * (1f - EaseInCubic(vanish));
        Vector2 dir = Projectile.rotation.ToRotationVector2();

        TideFX.Stamp(Sigil.SmokePuff, p, new(54f, 42f), Projectile.rotation, Soot, 0.72f * gain, -t, vanish);
        if (trailLen >= 3)
        {
            Span<Vector2> pts = stackalloc Vector2[trailLen];
            for (int i = 0; i < trailLen; i++) pts[i] = trail[i] - cam;
            TideFX.Trail(pts, 18f, Tone, 0.70f * gain, t, vanish);
        }

        // Boss 17's curled Vanefire flame-plume (flipped vertically with curl direction!)
        bool flipV = curlRate < 0f;
        TideFX.Stamp(Sigil.Vanefire, p - dir * 8f, new(84f, 68f), Projectile.rotation + (flipV ? 0.18f : -0.18f),
            Tone, gain, t, vanish, false, flipV);
        TideFX.Stamp(Sigil.SharpSpark, p + dir * 8f, new(36f, 16f), Projectile.rotation, Aureole.Pearl, 0.88f * gain, -t, vanish);

        if (flipped && age - flipAtTick is >= 0 and < 10)
            TideFX.Flash(p, 58f, Aureate, age - flipAtTick, 0.80f);
        return false;
    }
}

/// <summary>
/// Shape 6 (Act III Finale): Burning Logarithmic Rhumb-Line Spiral Beam (r(theta) = r0 * e^(b*theta))!
/// Rendered 100% with Boss 17's exclusive multi-layer StainedBeam TideFX ribbons + marching CompassVane spirit arrows
/// riding along 6 curved molten logarithmic spirals!
/// </summary>
public sealed class MeridianRhumbSpiral : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    Vector2 origin;
    float baseAngle, spiralB, maxRadius, spinSpeed;
    int warnTicks, activeTicks, fadeTicks, age;
    bool primed, ignitedFx;

    public override string Voice => "RhumbSpiral";
    public override bool Clearable => false;
    public override bool Live => primed && age >= warnTicks && age < warnTicks + activeTicks;
    public override bool Warning => primed && age < warnTicks;
    public override bool? CanDamage() => Live ? null : false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2400;

    public override void SetDefaults()
    {
        Projectile.width = 40;
        Projectile.height = 40;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 260;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 center, float startAngle, float spin, float bCoeff = 0.25f, float maxR = 960f, int warn = 34, int active = 132, int fade = 22)
    {
        origin = center;
        baseAngle = startAngle;
        spinSpeed = spin;
        spiralB = bCoeff;
        maxRadius = maxR;
        warnTicks = Math.Max(22, warn);
        activeTicks = Math.Max(40, active);
        fadeTicks = Math.Max(14, fade);
        age = 0;
        ignitedFx = false;
        primed = true;
        Projectile.Center = center;
        Projectile.timeLeft = warnTicks + activeTicks + fadeTicks + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(origin);
        w.Write(baseAngle);
        w.Write(spiralB);
        w.Write(maxRadius);
        w.Write(spinSpeed);
        w.Write((short)warnTicks);
        w.Write((short)activeTicks);
        w.Write((short)fadeTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        origin = r.ReadVector2();
        baseAngle = r.ReadSingle();
        spiralB = r.ReadSingle();
        maxRadius = r.ReadSingle();
        spinSpeed = r.ReadSingle();
        warnTicks = r.ReadInt16();
        activeTicks = r.ReadInt16();
        fadeTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    float CurrentAngle(int atAge)
    {
        if (atAge < warnTicks) return baseAngle;
        float t = (atAge - warnTicks) / (float)Math.Max(1, activeTicks);
        float sweep = Sin(PI * t) * 1.15f + 0.35f * t;
        return baseAngle + spinSpeed * sweep * activeTicks * 0.42f;
    }

    Vector2 SpiralPt(float u, float rotAngle)
    {
        float r = 42f * Pow(maxRadius / 42f, u);
        float theta = rotAngle + u * 2.10f * Math.Sign(spiralB);
        return origin + theta.ToRotationVector2() * r;
    }

    bool HitsSpiral(Rectangle box, int atAge)
    {
        float ang = CurrentAngle(atAge);
        Vector2 prev = SpiralPt(0.06f, ang);
        const int segs = 12;
        for (int i = 1; i <= segs; i++)
        {
            Vector2 cur = SpiralPt(MathHelper.Lerp(0.06f, 1f, i / (float)segs), ang);
            float z = 0f;
            if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), prev, cur, 22f, ref z)) return true;
            prev = cur;
        }
        return false;
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        int simAge = age + leadTicks;
        if (simAge < 0 || simAge >= warnTicks + activeTicks) return false;
        return HitsSpiral(box, simAge);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        return HitsSpiral(targetHitbox, age);
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        if ((uint)Host < Main.maxNPCs && Main.npc[Host].active && age < warnTicks + activeTicks)
            origin = Main.npc[Host].Center;

        if (age == warnTicks && !ignitedFx)
        {
            ignitedFx = true;
            if (!Main.dedServ && !Glass.Quiet)
                TideFX.Spray(Projectile.identity * 37, origin - Main.screenPosition, baseAngle.ToRotationVector2() * 6f, Sigil.SharpSpark, Aureole.Summer, 8, 7.5f, 20, 14f);
        }
        else if (Live && age % 6 == 0 && !Main.dedServ && !Glass.Quiet)
        {
            float ang = CurrentAngle(age);
            float u = 0.22f + ((age * 29 + Projectile.identity * 17) % 72) / 100f;
            Vector2 sp = SpiralPt(u, ang);
            Vector2 tang = (SpiralPt(Min(1f, u + 0.05f), ang) - sp).SafeNormalize(Vector2.UnitX);
            TideFX.Spray(Projectile.identity + age * 23, sp - Main.screenPosition, tang * 3.5f, Sigil.SharpSpark, Aureole.Summer, 2, 4.5f, 16, 12f);
        }
        age++;
        if (age >= warnTicks + activeTicks + fadeTicks) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        float flow = age * 0.16f + Projectile.identity * 0.13f;
        float ang = CurrentAngle(age);
        bool live = age >= warnTicks;
        float vanish = age >= warnTicks + activeTicks ? Unit((age - warnTicks - activeTicks) / (float)fadeTicks) : 0f;
        float gain = Unit(age / 10f) * (1f - EaseInCubic(vanish));

        const int ptsCount = 28;
        Span<Vector2> pts = stackalloc Vector2[ptsCount];
        for (int i = 0; i < ptsCount; i++)
            pts[i] = SpiralPt(i / (float)(ptsCount - 1), ang) - cam;

        if (!live)
        {
            float wp = Unit(age / (float)warnTicks);
            TideFX.Trail(pts, MathHelper.Lerp(6f, 14f, wp), Brass, 0.36f + 0.52f * wp, flow, 0f);
            Vector2 leadPos = SpiralPt(0.18f + 0.45f * wp, ang) - cam;
            Vector2 leadTang = (SpiralPt(0.23f + 0.45f * wp, ang) - SpiralPt(0.18f + 0.45f * wp, ang)).SafeNormalize(Vector2.UnitX);
            TideFX.Stamp(Sigil.CompassVane, leadPos, new(115f, 82f), leadTang.ToRotation(), Aureate, 0.72f * wp, flow);
        }
        else
        {
            int liveAge = age - warnTicks;
            float punch = liveAge < 8 ? 1.22f - 0.028f * liveAge : 1.0f;
            float w = 36f * punch * gain;

            // Unified high-speed outward plasma surge along the logarithmic spiral!
            TideFX.Trail(pts, w * 1.55f, Brass, 0.84f * gain, flow * 0.85f, vanish, true);
            TideFX.Trail(pts, w * 0.96f, Aureole.Summer, 0.96f * gain, flow * 1.40f, vanish, true);
            TideFX.Trail(pts, w * 0.34f, Aureole.Pearl, 0.94f * gain, flow * 2.05f, vanish, true);

            // Rapidly whipping golden helical filament coiling outward around each curved spiral arm!
            Span<Vector2> helix = stackalloc Vector2[ptsCount];
            for (int i = 0; i < ptsCount; i++)
            {
                float u = i / (float)(ptsCount - 1);
                Vector2 tang = (i < ptsCount - 1 ? pts[i + 1] - pts[i] : pts[i] - pts[i - 1]).SafeNormalize(Vector2.UnitX);
                Vector2 perp = new(-tang.Y, tang.X);
                helix[i] = pts[i] + perp * (18f * gain * Sin(u * 18f - flow * 7.5f) * Sin(PI * u));
            }
            TideFX.Trail(helix, 11f * gain, Aureate, 0.84f * gain, flow * 1.65f, vanish, true);

            // Marching CompassVane spirit arrows riding briskly outward along each curved spiral arm!
            const int vanes = 4;
            for (int j = 0; j < vanes; j++)
            {
                float raw = j / (float)vanes + flow * 0.20f;
                float u = raw - Floor(raw);
                if (u < 0.10f || u > 0.94f) continue;
                Vector2 vp = SpiralPt(u, ang) - cam;
                Vector2 tang = (SpiralPt(Min(1f, u + 0.04f), ang) - SpiralPt(u, ang)).SafeNormalize(Vector2.UnitX);
                TideFX.Stamp(Sigil.CompassVane, vp, new(132f * gain, 96f * gain), tang.ToRotation(),
                    (j & 1) == 0 ? Aureole.Summer : Aureate, 0.88f * gain, flow + j * 0.3f, vanish);
            }
        }
        return false;
    }
}
