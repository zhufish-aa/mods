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

/// <summary>
/// Exclusive sunken-Gothic crimson ballroom opera color palettes for Volume 3 Final Boss (RubyCourt / 绯潮女爵).
/// </summary>
internal static class RubyPal
{
    internal static readonly Spectrum Vermilion = new(new Color(74, 12, 34), new Color(236, 46, 94), new Color(255, 224, 232));
    internal static readonly Spectrum Champagne = new(new Color(82, 38, 22), new Color(255, 206, 134), new Color(255, 250, 234));
    internal static readonly Spectrum Twilight = new(new Color(42, 16, 58), new Color(202, 86, 170), new Color(255, 234, 248));
    internal static readonly Spectrum VelvetInk = new(new Color(18, 6, 16), new Color(36, 12, 28), new Color(58, 18, 42));
}

/// <summary>
/// Mechanic 1: 120° Grand Gothic Lace Folding Fan (Sigil.GrandFanArc -> sweeps arc -> shatters into FanShard + undertow roses!).
/// </summary>
public sealed class RubyGrandFan : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    int FollowMode => (int)Projectile.ai[1]; // 0 = follow Boss, 1 = stationary (Coral Partner hand)
    int PaletteId => (int)Projectile.ai[2];

    Vector2 pivot;
    float baseAngle, sweepAngle, radius;
    int warnTicks, sweepTicks, fadeTicks, age;
    bool primed, shattered;

    public override string Voice => "GrandFan";
    public override bool Clearable => false;
    public override bool Live => primed && age >= warnTicks && age < warnTicks + sweepTicks;
    public override bool Warning => primed && age < warnTicks;
    public override bool? CanDamage() => Live ? null : false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1200;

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
        Projectile.timeLeft = 110;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 at, float aimAngle, float sweep = 0.85f, float rad = 325f, int warn = 24, int sweepDur = 18, int fade = 16)
    {
        pivot = at;
        baseAngle = aimAngle - sweep * 0.45f;
        sweepAngle = sweep;
        radius = rad;
        warnTicks = Math.Max(16, warn);
        sweepTicks = Math.Max(12, sweepDur);
        fadeTicks = Math.Max(10, fade);
        age = 0;
        shattered = false;
        primed = true;
        Projectile.Center = at;
        Projectile.timeLeft = warnTicks + sweepTicks + fadeTicks + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(pivot);
        w.Write(baseAngle);
        w.Write(sweepAngle);
        w.Write(radius);
        w.Write((short)warnTicks);
        w.Write((short)sweepTicks);
        w.Write((short)fadeTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        pivot = r.ReadVector2();
        baseAngle = r.ReadSingle();
        sweepAngle = r.ReadSingle();
        radius = r.ReadSingle();
        warnTicks = r.ReadInt16();
        sweepTicks = r.ReadInt16();
        fadeTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    float CurrentAngle(int atAge)
    {
        if (atAge < warnTicks) return baseAngle;
        float p = EaseInOutQuint(Unit((atAge - warnTicks) / (float)Math.Max(1, sweepTicks)));
        return baseAngle + sweepAngle * p;
    }

    bool HitsFan(Rectangle box, int atAge)
    {
        Vector2 rel = box.Center.ToVector2() - pivot;
        float dist = rel.Length();
        if (dist < 28f || dist > radius * 0.88f) return false;
        float diff = Abs(MathHelper.WrapAngle(rel.ToRotation() - CurrentAngle(atAge)));
        return diff <= 0.82f; // Matches the actual visual GrandFanArc lace sector 1:1!
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        int simAge = age + leadTicks;
        if (simAge < 0 || simAge >= warnTicks + sweepTicks) return false;
        return HitsFan(box, simAge);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        return HitsFan(targetHitbox, age);
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        if (FollowMode == 0 && (uint)Host < Main.maxNPCs && Main.npc[Host].active && age < warnTicks + sweepTicks)
            pivot = Main.npc[Host].Center;

        if (age == warnTicks && !Main.dedServ)
            SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.68f, Pitch = 0.16f }, pivot);

        // Soft rose petals and gold sparks shedding off the sweeping lace rim during the active swing!
        if (Live && !Main.dedServ && !Glass.Quiet && age % 3 == 0)
        {
            float aNow = CurrentAngle(age);
            Vector2 rimPt = pivot + aNow.ToRotationVector2() * (radius * 0.82f) - Main.screenPosition;
            TideFX.Spray(Projectile.identity * 23 + age * 7, rimPt, aNow.ToRotationVector2() * 3.5f,
                Sigil.Petal, PaletteId == 1 ? RubyPal.Champagne : RubyPal.Vermilion, 2, 4.2f, 18, 10f, 0.02f);
        }

        // At sweep climax: snap fan shut, shatter into FanShard & fling 5 boomerang Undertow Roses!
        if (age == warnTicks + sweepTicks - 2 && !shattered)
        {
            shattered = true;
            float endAng = CurrentAngle(age);
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item27 with { Volume = 0.54f, Pitch = 0.22f }, pivot);
                if (!Glass.Quiet)
                    TideFX.Spray(Projectile.identity * 41, pivot + endAng.ToRotationVector2() * (radius * 0.65f) - Main.screenPosition,
                        endAng.ToRotationVector2() * 6f, Sigil.Petal, RubyPal.Vermilion, 16, 7.2f, 24, 13f, 0.03f);
            }
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                const int count = 5;
                for (int i = 0; i < count; i++)
                {
                    float u = (i / (float)(count - 1)) - 0.5f;
                    float a = endAng + u * 1.45f;
                    Vector2 spawn = pivot + a.ToRotationVector2() * (radius * 0.78f);
                    Vector2 vel = a.ToRotationVector2() * (11.5f + Abs(u) * 2.2f);
                    int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), spawn, vel,
                        ModContent.ProjectileType<RubyUndertowRose>(), Projectile.damage, 0f, -1, Host, 0, i & 1);
                    if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyUndertowRose r)
                        r.PrimeBoomerang(spawn, vel, pivot, returnAt: 34, spinDir: u >= 0 ? 1f : -1f);
                }
            }
        }
        age++;
        if (age >= warnTicks + sweepTicks + fadeTicks) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 o = pivot - cam;
        float ang = CurrentAngle(age);
        float flow = age * 0.16f;
        bool live = age >= warnTicks;
        float vanish = age >= warnTicks + sweepTicks ? Unit((age - warnTicks - sweepTicks) / (float)fadeTicks) : 0f;
        float gain = Unit(age / 7f) * (1f - EaseInCubic(vanish));
        float warnP = Unit(age / (float)warnTicks);
        float unfurl = live ? 1f : (0.20f + 0.80f * EaseOutBack(warnP));
        float al = live ? 0.96f * gain : (0.36f + 0.48f * warnP);
        Spectrum mainTone = PaletteId == 1 ? RubyPal.Champagne : RubyPal.Vermilion;

        // 1. Giant Gothic 120° Open Folding Fan (GrandFanArc.png points UP -Y from bottom pivot -> rot = ang + PI/2!)
        // Clean silhouette with ZERO detached outer wire rim!
        Vector2 fanCenter = o + ang.ToRotationVector2() * (radius * 0.48f);
        TideFX.Stamp(Sigil.SmokePuff, fanCenter, new(radius * 0.94f * unfurl, radius * 0.70f), ang + PI * 0.5f, RubyPal.VelvetInk, 0.58f * al, flow, vanish);

        // During active sweep: add silky layered motion-trail afterimages behind the swinging fan!
        if (live)
        {
            float dir = sweepAngle >= 0f ? 1f : -1f;
            for (int g = 2; g >= 1; g--)
            {
                float gAng = ang - dir * g * 0.14f;
                Vector2 gCenter = o + gAng.ToRotationVector2() * (radius * 0.48f);
                TideFX.Stamp(Sigil.GrandFanArc, gCenter, new(radius * 1.16f, radius * 0.94f), gAng + PI * 0.5f,
                    mainTone, al * (0.34f / g), flow * 0.9f, vanish + 0.18f * g);
            }
        }

        TideFX.Stamp(Sigil.GrandFanArc, fanCenter, new(radius * 1.18f * unfurl, radius * 0.96f), ang + PI * 0.5f, mainTone, al, flow * 0.7f, vanish);
        if (live)
            TideFX.Stamp(Sigil.GrandFanArc, fanCenter, new(radius * 1.14f * unfurl, radius * 0.93f), ang + PI * 0.5f, RubyPal.Champagne, al * 0.48f, -flow * 0.9f, vanish);

        // 3. Shatter burst on fan closure!
        if (shattered && age < warnTicks + sweepTicks + 14)
        {
            float sp = Unit((age - (warnTicks + sweepTicks - 2)) / 14f);
            TideFX.Stamp(Sigil.FanShard, fanCenter, new(radius * (0.85f + 0.35f * sp)), ang + PI * 0.5f,
                RubyPal.Champagne, (1f - sp) * 0.92f, flow, sp * 0.6f);
        }
        return false;
    }
}

/// <summary>
/// Mechanic 2: Ballroom Checkered Spotlight & Erupting Crimson Coral Spire (Sigil.CoralSpire!).
/// Golden chandelier spotlight illuminates a floor tile -> razor-sharp branching red coral erupts upward -> shatters into petals!
/// </summary>
public sealed class RubyCoralSpire : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    Vector2 floorPos;
    float spireHeight, spireWidth;
    int warnTicks, liveTicks, fadeTicks, age;
    bool primed, eruptedFx, shatteredFx;

    public override string Voice => "CoralSpire";
    public override bool Clearable => false;
    public override bool Live => primed && age >= warnTicks && age < warnTicks + liveTicks;
    public override bool Warning => primed && age < warnTicks;
    public override bool? CanDamage() => Live ? null : false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1000;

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
        Projectile.timeLeft = 110;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 floor, float height = 275f, float width = 126f, int warn = 30, int live = 26, int fade = 14)
    {
        floorPos = floor;
        spireHeight = height;
        spireWidth = width;
        warnTicks = Math.Max(18, warn);
        liveTicks = Math.Max(16, live);
        fadeTicks = Math.Max(10, fade);
        age = 0;
        eruptedFx = shatteredFx = false;
        primed = true;
        Projectile.Center = floor;
        Projectile.timeLeft = warnTicks + liveTicks + fadeTicks + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(floorPos);
        w.Write(spireHeight);
        w.Write(spireWidth);
        w.Write((short)warnTicks);
        w.Write((short)liveTicks);
        w.Write((short)fadeTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        floorPos = r.ReadVector2();
        spireHeight = r.ReadSingle();
        spireWidth = r.ReadSingle();
        warnTicks = r.ReadInt16();
        liveTicks = r.ReadInt16();
        fadeTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    Rectangle SpireBox(int atAge)
    {
        float grow = atAge < warnTicks ? 0f : EaseOutBack(Unit((atAge - warnTicks) / 9f));
        float h = spireHeight * 0.84f * grow;
        float w = spireWidth * 0.56f;
        return new Rectangle((int)(floorPos.X - w * 0.5f), (int)(floorPos.Y - h), (int)w, (int)Max(1f, h));
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        int simAge = age + leadTicks;
        if (simAge < warnTicks - 14 || simAge >= warnTicks + liveTicks) return false;
        float w = spireWidth * 0.62f;
        Rectangle warnBox = new((int)(floorPos.X - w * 0.5f), (int)(floorPos.Y - spireHeight * 0.88f), (int)w, (int)(spireHeight * 0.88f));
        return warnBox.Intersects(box);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        return SpireBox(age).Intersects(targetHitbox);
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        if (age == warnTicks && !eruptedFx)
        {
            eruptedFx = true;
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item70 with { Volume = 0.52f, Pitch = 0.18f }, floorPos);
                if (!Glass.Quiet)
                {
                    TideFX.Spray(Projectile.identity * 29, floorPos - new Vector2(0f, 12f) - Main.screenPosition,
                        new Vector2(0f, -8.5f), Sigil.Shard, RubyPal.Champagne, 10, 6.8f, 20, 11f, 0.10f);
                    TideFX.Spray(Projectile.identity * 31, floorPos - new Vector2(0f, 16f) - Main.screenPosition,
                        new Vector2(0f, -7.2f), Sigil.Petal, RubyPal.Vermilion, 12, 6.4f, 24, 12f, -0.04f);
                }
            }
        }
        else if (Live && !Main.dedServ && !Glass.Quiet && age % 3 == 0)
        {
            TideFX.Spray(Projectile.identity * 37 + age * 11, floorPos - new Vector2(0f, 18f) - Main.screenPosition,
                new Vector2(0f, -10.5f), Sigil.SharpSpark, RubyPal.Champagne, 2, 4.2f, 16, 10f, -0.05f);
            TideFX.Spray(Projectile.identity * 41 + age * 7, floorPos - new Vector2(0f, 26f) - Main.screenPosition,
                new Vector2(0f, -8.0f), Sigil.Petal, RubyPal.Vermilion, 2, 4.5f, 20, 11f, -0.04f);
        }
        else if (age == warnTicks + liveTicks && !shatteredFx)
        {
            shatteredFx = true;
            if (!Main.dedServ && !Glass.Quiet)
                TideFX.Spray(Projectile.identity * 43, floorPos - new Vector2(0f, spireHeight * 0.45f) - Main.screenPosition,
                    new Vector2(0f, -4.5f), Sigil.Petal, RubyPal.Vermilion, 12, 5.2f, 26, 12f, -0.02f);
        }
        age++;
        if (age >= warnTicks + liveTicks + fadeTicks) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 fp = floorPos - cam;
        if (!TideFX.InRange(fp, 420f)) return false;

        float flow = age * 0.22f + Projectile.identity * 0.11f;
        bool live = age >= warnTicks;
        float vanish = age >= warnTicks + liveTicks ? Unit((age - warnTicks - liveTicks) / (float)fadeTicks) : 0f;
        float gain = Unit(age / 8f) * (1f - EaseInCubic(vanish));
        float warnP = Unit(age / (float)warnTicks);

        // 1. Clean Golden Cathedral Spotlight Shaft descending from vaulted ceiling onto floor seal
        float spotAlpha = live ? 0.24f * (1f - vanish) : (0.20f + 0.42f * warnP);
        Span<Vector2> cone = stackalloc Vector2[8];
        for (int i = 0; i < 8; i++) cone[i] = Vector2.Lerp(fp + new Vector2(0f, -680f), fp + new Vector2(0f, -2f), i / 7f);
        TideFX.Trail(cone, spireWidth * (0.20f + 0.08f * warnP), RubyPal.Champagne, spotAlpha * 0.52f, flow * 0.45f, vanish);

        // Flat perspective Rose-Window ballroom floor tile seal sitting flush on top of the pier
        float sealScale = live ? 1.18f : (0.78f + 0.40f * warnP);
        TideFX.Stamp(Sigil.RoseWindowHalo, fp + new Vector2(0f, -2f), new(spireWidth * sealScale, spireWidth * 0.30f * sealScale), 0f,
            live ? RubyPal.Vermilion : RubyPal.Champagne, (live ? 0.88f : 0.48f + 0.44f * warnP) * gain, flow * 0.55f);

        // 2. Dynamic Upward-Surging Gothic Coral-Lace Geyser (ZERO stretched static bush, ZERO hanging under bridge!)
        if (live || age >= warnTicks - 3)
        {
            float grow = age < warnTicks ? 0.14f : EaseOutExpo(Unit((age - warnTicks) / 7f));
            float h = spireHeight * grow;
            float w = spireWidth * (0.88f + 0.12f * grow);

            // Soft crimson shadow column strictly above the pier planks
            TideFX.Stamp(Sigil.SmokePuff, fp + new Vector2(0f, -h * 0.48f), new(w * 0.92f, h * 0.96f), 0f, RubyPal.VelvetInk, 0.54f * gain, flow, vanish);

            // Fast upward-scrolling Crimson CoralLaceRibbon spire + bright inner Champagne core + spiraling twin lace helices!
            const int segs = 12;
            Span<Vector2> spine = stackalloc Vector2[segs];
            Span<Vector2> helixA = stackalloc Vector2[segs];
            Span<Vector2> helixB = stackalloc Vector2[segs];
            for (int i = 0; i < segs; i++)
            {
                float u = i / (float)(segs - 1); // 0 = pier base, 1 = razor apex
                float y = -2f - h * u;
                float sway = Sin(u * 6.5f - flow * 2.4f) * (5f * Sin(u * PI));
                spine[i] = fp + new Vector2(sway, y);
                float hRad = w * 0.34f * (1f - u) * (0.65f + 0.35f * Sin(u * PI));
                float ang = u * 7.5f - flow * 2.6f;
                helixA[i] = fp + new Vector2(sway + Cos(ang) * hRad, y);
                helixB[i] = fp + new Vector2(sway - Cos(ang) * hRad, y);
            }
            // Note: negative/positive scroll drives UV straight UPWARD from pier to apex!
            TideFX.Ribbon(spine, w * 0.72f * gain, RubyPal.Vermilion, 0.94f * gain, -flow * 1.45f, vanish, Sigil.CoralLaceRibbon, true);
            TideFX.Trail(spine, w * 0.24f * gain, RubyPal.Champagne, 0.96f * gain, -flow * 2.15f, vanish, true);
            TideFX.Trail(helixA, 11f * gain, RubyPal.Vermilion, 0.88f * gain, -flow * 1.95f, vanish, true);
            TideFX.Trail(helixB, 9f * gain, RubyPal.Champagne, 0.84f * gain, -flow * 1.95f, vanish, true);

            // Compact, unstretched 1:1 coral-thorn crown sitting strictly ABOVE the pier base (never poking underneath!)
            float crownSize = w * 0.92f * Min(1f, grow * 1.25f);
            TideFX.Stamp(Sigil.CoralSpire, fp + new Vector2(0f, -crownSize * 0.50f), new(crownSize, crownSize * 0.92f),
                0f, RubyPal.Vermilion, 0.86f * gain, flow * 0.9f, vanish);

            // Razor champagne-gold spearhead spark riding the apex of the geyser!
            TideFX.Stamp(Sigil.SharpSpark, fp + new Vector2(0f, -h), new(84f * gain, 20f * gain), -PI * 0.5f,
                RubyPal.Champagne, 0.92f * gain, flow * 1.8f, vanish);

            if (live && age - warnTicks < 10)
                Flare(fp + new Vector2(0f, -14f), 145f, RubyPal.Champagne, age - warnTicks, Projectile.identity, 0.84f);
        }
        return false;
    }
}

/// <summary>
/// Mechanic 3: Rolling Opera Velvet Skirt-Wave (Velvet Undertow Wave!)
/// Rolls across the ballroom floor like a living crimson ballgown tsunami — sheds boomerang Undertow Roses in its wake!
/// </summary>
public sealed class RubyVelvetWave : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    int MoveDir => (int)Projectile.ai[1] >= 0 ? 1 : -1;

    float waveHeight, waveWidth;
    Vector2 bossHome;
    int age;
    bool primed;

    public override string Voice => "VelvetWave";
    public override bool Clearable => false;
    public override bool Live => primed && age >= 8;
    public override bool Warning => primed && age < 8;
    public override bool? CanDamage() => Live ? null : false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 600;

    public override void SetDefaults()
    {
        Projectile.width = 96;
        Projectile.height = 128;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 105;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 floorStart, float speedX, Vector2 returnAnchor, float height = 162f, float width = 185f)
    {
        Projectile.Center = floorStart;
        Projectile.velocity = new Vector2(speedX, 0f);
        bossHome = returnAnchor;
        waveHeight = height;
        waveWidth = width;
        age = 0;
        primed = true;
        Projectile.timeLeft = 98;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.Write(waveHeight);
        w.Write(waveWidth);
        w.WriteVector2(bossHome);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        waveHeight = r.ReadSingle();
        waveWidth = r.ReadSingle();
        bossHome = r.ReadVector2();
        age = r.ReadInt16();
        primed = true;
    }

    Rectangle WaveBox(int leadTicks = 0)
    {
        Vector2 c = Projectile.Center + Projectile.velocity * leadTicks;
        float h = waveHeight * 0.78f;
        float w = waveWidth * 0.68f;
        return new Rectangle((int)(c.X - w * 0.5f), (int)(c.Y - h), (int)w, (int)h);
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        return WaveBox(leadTicks).Intersects(box);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        return WaveBox(0).Intersects(targetHitbox);
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        age++;
        if (Abs(Projectile.velocity.X) < 17f) Projectile.velocity.X *= 1.008f;

        if (!Main.dedServ && !Glass.Quiet && age % 2 == 0)
        {
            Vector2 lip = Projectile.Center + new Vector2(MoveDir * waveWidth * 0.34f, -waveHeight * 0.72f) - Main.screenPosition;
            TideFX.Spray(Projectile.identity + age * 13, lip, new Vector2(-MoveDir * 4.2f, -3.2f), Sigil.Petal, RubyPal.Vermilion, 2, 4.6f, 22, 11f, 0.08f);
            TideFX.Spray(Projectile.identity + age * 17, lip + new Vector2(0f, 18f), new Vector2(MoveDir * 2.2f, -2.0f), Sigil.SharpSpark, RubyPal.Champagne, 2, 3.8f, 14, 9f, 0.06f);
        }

        // Undertow Signature: sheds rising Undertow Roses from the trailing wave crest that curve BACK toward RubyCourt!
        if (Main.netMode != NetmodeID.MultiplayerClient && age is 24 or 52 or 78)
        {
            Vector2 crest = Projectile.Center + new Vector2(-MoveDir * 36f, -waveHeight * 0.76f);
            Vector2 outVel = new(-MoveDir * 3.5f, -7.8f);
            int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), crest, outVel,
                ModContent.ProjectileType<RubyUndertowRose>(), Projectile.damage, 0f, -1, Host, 0, (age / 24) & 1);
            if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyUndertowRose ur)
                ur.PrimeBoomerang(crest, outVel, bossHome, returnAt: 28, spinDir: MoveDir);
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 fp = Projectile.Center - cam;
        if (!TideFX.InRange(fp, 420f)) return false;

        float flow = age * 0.18f + Projectile.identity * 0.13f;
        float vanish = 1f - Unit(Projectile.timeLeft / 16f);
        float gain = Unit(age / 8f) * (1f - EaseInCubic(vanish));
        bool flipX = MoveDir < 0;
        float surge = Sin(flow * 2.1f);

        // 1. Deep velvet undertow shadow hugging the wooden pier
        TideFX.Stamp(Sigil.SmokePuff, fp + new Vector2(-MoveDir * 42f, -waveHeight * 0.34f),
            new(waveWidth * 1.65f, waveHeight * 0.82f), 0f, RubyPal.VelvetInk, 0.68f * gain, flow, vanish);

        // 2. Three phase-shifted surging CoralLaceRibbon ocean streams rising cleanly from the pier tail into the breaking crest!
        const int segs = 14;
        Span<Vector2> stream = stackalloc Vector2[segs];
        for (int layer = 0; layer < 3; layer++)
        {
            float ly = layer * 24f;
            float tailLen = waveWidth * (1.55f - layer * 0.18f);
            float headX = waveWidth * (0.42f - layer * 0.08f);
            float peakH = waveHeight * (0.84f - layer * 0.18f);
            for (int i = 0; i < segs; i++)
            {
                float u = i / (float)(segs - 1); // 0 = trailing pier wake, 1 = curling breaking lip
                float x = MathHelper.Lerp(-tailLen, headX, u) * MoveDir;
                // True ocean breaker profile: low surging wake -> steep rising swell -> curling forward lip!
                float swell = Pow(u, 1.55f) * peakH;
                float curlDown = u > 0.80f ? Pow((u - 0.80f) / 0.20f, 1.6f) * (peakH * 0.22f) : 0f;
                float ripple = Sin(u * 9.5f - flow * 3.4f + layer * 1.4f) * (6f + 6f * u);
                stream[i] = fp + new Vector2(x, -(swell - curlDown + 8f + ly * (1f - u * 0.5f) + ripple));
            }
            Spectrum tone = layer == 0 ? RubyPal.Vermilion : layer == 1 ? RubyPal.Champagne : RubyPal.Twilight;
            float width = (layer == 0 ? 54f : layer == 1 ? 34f : 42f) * gain;
            float alpha = (layer == 0 ? 0.90f : layer == 1 ? 0.72f : 0.62f) * gain;
            TideFX.Ribbon(stream, width, tone, alpha, flow * (1.35f + layer * 0.25f), vanish, Sigil.CoralLaceRibbon, true);
        }

        // 3. Animated curling Ruffle coral-lace wave breaker (Ruffle.png naturally curls UP & RIGHT when flipX=false!)
        Vector2 mainCrest = fp + new Vector2(MoveDir * 8f, -waveHeight * (0.50f + 0.03f * surge));
        TideFX.Stamp(Sigil.Ruffle, mainCrest + new Vector2(-MoveDir * 58f, 16f),
            new(waveWidth * 1.05f, waveHeight * 0.82f), (-0.12f + 0.05f * surge) * MoveDir,
            RubyPal.Twilight, 0.72f * gain, flow * 0.9f, vanish, false, flipX);
        TideFX.Stamp(Sigil.Ruffle, mainCrest,
            new(waveWidth * 1.32f, waveHeight * 1.12f), (-0.06f + 0.06f * surge) * MoveDir,
            RubyPal.Vermilion, 0.98f * gain, flow * 1.25f, vanish, false, flipX);
        TideFX.Stamp(Sigil.Ruffle, mainCrest + new Vector2(MoveDir * 14f, -12f),
            new(waveWidth * 1.02f, waveHeight * 0.88f), (0.04f + 0.08f * surge) * MoveDir,
            RubyPal.Champagne, 0.78f * gain, flow * 1.65f, vanish, false, flipX);

        // 4. Pier-skimming crimson froth glints along the base of the crashing wave
        TideFX.Stamp(Sigil.SharpSpark, fp + new Vector2(MoveDir * waveWidth * 0.22f, -10f),
            new(waveWidth * 0.78f * gain, 16f * gain), 0f, RubyPal.Champagne, 0.78f * gain, flow * 1.8f, vanish);
        return false;
    }
}

/// <summary>
/// Mechanic 4: Mirror Waltz Cross-Slash Ribbon Wake!
/// Drawn along the crisscrossing diagonal dash trails of RubyCourt and her Spectral Mirror-Phantom.
/// Telegraphs with a sleek silk-lace preview ribbon -> erupts into a sweeping crimson & champagne velvet slash scar
/// that blossoms into perpendicular boomerang Undertow Roses!
/// </summary>
public sealed class RubyRibbonRope : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    Vector2 anchorA, anchorB;
    float curveAmp;
    int warnTicks, liveTicks, fadeTicks, age;
    bool primed, burstFx;

    public override string Voice => "MirrorSlash";
    public override bool Clearable => false;
    public override bool Live => primed && age >= warnTicks && age < warnTicks + liveTicks;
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
        Projectile.timeLeft = 120;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 start, Vector2 end, float bow = 72f, int warn = 24, int live = 28, int fade = 16)
    {
        anchorA = start;
        anchorB = end;
        curveAmp = bow;
        warnTicks = Math.Max(14, warn);
        liveTicks = Math.Max(16, live);
        fadeTicks = Math.Max(10, fade);
        age = 0;
        burstFx = false;
        primed = true;
        Projectile.Center = (start + end) * 0.5f;
        Projectile.timeLeft = warnTicks + liveTicks + fadeTicks + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(anchorA);
        w.WriteVector2(anchorB);
        w.Write(curveAmp);
        w.Write((short)warnTicks);
        w.Write((short)liveTicks);
        w.Write((short)fadeTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        anchorA = r.ReadVector2();
        anchorB = r.ReadVector2();
        curveAmp = r.ReadSingle();
        warnTicks = r.ReadInt16();
        liveTicks = r.ReadInt16();
        fadeTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    Vector2 SlashPoint(float u)
    {
        Vector2 diff = anchorB - anchorA;
        Vector2 dir = diff.SafeNormalize(Vector2.UnitX);
        Vector2 perp = new(-dir.Y, dir.X);
        // Graceful waltz S-curve arc along the diagonal cross-dash!
        float bow = Sin(PI * u) * curveAmp;
        return Vector2.Lerp(anchorA, anchorB, u) + perp * bow;
    }

    bool HitsSlash(Rectangle box)
    {
        const int segs = 10;
        Vector2 prev = SlashPoint(0.02f);
        for (int i = 1; i <= segs; i++)
        {
            Vector2 cur = SlashPoint(MathHelper.Lerp(0.02f, 0.98f, i / (float)segs));
            float z = 0f;
            if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), prev, cur, 26f, ref z)) return true;
            prev = cur;
        }
        return false;
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        int simAge = age + leadTicks;
        if (simAge < warnTicks - 10 || simAge >= warnTicks + liveTicks) return false;
        return HitsSlash(box);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        return HitsSlash(targetHitbox);
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }

        if (age == warnTicks && !burstFx)
        {
            burstFx = true;
            Vector2 mid = SlashPoint(0.5f);
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.62f, Pitch = 0.22f }, mid);
                if (!Glass.Quiet)
                {
                    for (int k = 1; k <= 4; k++)
                        TideFX.Spray(Projectile.identity * 19 + k, SlashPoint(k * 0.20f) - Main.screenPosition,
                            Vector2.Zero, Sigil.Petal, (k & 1) == 0 ? RubyPal.Champagne : RubyPal.Vermilion, 6, 5.4f, 22, 11f, -0.02f);
                }
            }
            // Bloom 4 alternating boomerang Undertow Roses perpendicular out of the velvet slash scar!
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2 dir = (anchorB - anchorA).SafeNormalize(Vector2.UnitX);
                Vector2 perp = new(-dir.Y, dir.X);
                for (int k = 1; k <= 4; k++)
                {
                    float u = k * 0.20f;
                    Vector2 rp = SlashPoint(u);
                    float side = (k & 1) == 0 ? 1f : -1f;
                    Vector2 vel = perp * (side * 8.2f) + dir * 2.0f;
                    int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), rp, vel,
                        ModContent.ProjectileType<RubyUndertowRose>(), Projectile.damage, 0f, -1, Host, 0, k & 1);
                    if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyUndertowRose ur)
                        ur.PrimeBoomerang(rp, vel, mid, returnAt: 28, spinDir: side);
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
        float flow = age * 0.22f + Projectile.identity * 0.13f;
        bool live = age >= warnTicks;
        float vanish = age >= warnTicks + liveTicks ? Unit((age - warnTicks - liveTicks) / (float)fadeTicks) : 0f;
        float gain = Unit(age / 7f) * (1f - EaseInCubic(vanish));
        float warnP = Unit(age / (float)warnTicks);

        // Sweeping symmetric double-tapered calligraphic velvet sword-blade cutting from anchorA -> anchorB!
        // sharpEnds: true tapers BOTH ends smoothly to needle-sharp 0px points (ZERO blunt caps!) with a lush silk center belly!
        float sweepReach = live ? EaseOutExpo(Unit((age - warnTicks) / 8f)) : 1f;
        const int ptsCount = 24;
        Span<Vector2> pts = stackalloc Vector2[ptsCount];
        Span<Vector2> glintPts = stackalloc Vector2[ptsCount];
        Vector2 diff = anchorB - anchorA;
        Vector2 perp = new(-diff.SafeNormalize(Vector2.UnitX).Y, diff.SafeNormalize(Vector2.UnitX).X);

        for (int i = 0; i < ptsCount; i++)
        {
            float u = (i / (float)(ptsCount - 1)) * sweepReach;
            Vector2 p = SlashPoint(u) - cam;
            pts[i] = p;
            // Tight inner specular ridge hugging the sweeping blade curve cleanly
            glintPts[i] = p + perp * (5f * Sin(PI * u) * (curveAmp >= 0f ? 1f : -1f));
        }

        if (!live)
        {
            // Sleek double-tapered champagne silk preview thread before the strike
            TideFX.Ribbon(pts, MathHelper.Lerp(22f, 38f, warnP), RubyPal.Champagne, (0.26f + 0.44f * warnP) * gain,
                flow * 1.05f, 0f, Sigil.VelvetSlashBlade, false, 0.65f, 0.90f, null, 0f, sharpEnds: true);
        }
        else
        {
            int liveAge = age - warnTicks;
            float ageP = Unit(liveAge / (float)liveTicks);
            // Dynamic sword-slash silhouette: bursts wide on impact, then gracefully slims & dissolves from edges!
            float slashWidth = 1.06f - 0.34f * EaseInCubic(ageP);
            float softDissolve = Max(vanish, ageP * 0.24f);

            // 1. Subtle deep-burgundy velvet shadow (clean depth, NOT chunky black blotches)
            TideFX.Ribbon(pts, 146f * gain * slashWidth, RubyPal.VelvetInk, 0.56f * gain,
                flow * 1.10f, softDissolve, Sigil.VelvetSlashBlade, false, 0.92f, 0.0f, null, 0f, sharpEnds: true);
            // 2. Primary sweeping crimson-ruby silk blade with needle-sharp dual tips!
            TideFX.Ribbon(pts, 132f * gain * slashWidth, RubyPal.Vermilion, 0.96f * gain,
                flow * 1.60f, softDissolve, Sigil.VelvetSlashBlade, false, 0.84f, 1.15f, null, 0f, sharpEnds: true);
            // 3. Tight liquid champagne-gold specular core sliding rapidly inside the crimson silk folds!
            TideFX.Ribbon(glintPts, 54f * gain * slashWidth, RubyPal.Champagne, 0.86f * gain,
                flow * 2.35f, softDissolve * 1.15f, Sigil.VelvetSlashBlade, false, 0.62f, 1.28f, null, 0f, sharpEnds: true);

            // 4. Crisp rose-gold cross-impact glint at the X intersection + sweeping blade tip
            if (liveAge < 12)
            {
                float ang = diff.ToRotation();
                Vector2 mid = SlashPoint(0.5f) - cam;
                float sparkFade = 1f - Unit(liveAge / 12f);
                Flare(mid, 145f, RubyPal.Champagne, liveAge, Projectile.identity, 0.72f);
                TideFX.Stamp(Sigil.SharpSpark, mid, new(150f * sparkFade, 16f * sparkFade), ang, RubyPal.Champagne, 0.88f * sparkFade, flow * 1.9f, vanish);
                TideFX.Stamp(Sigil.SharpSpark, pts[ptsCount - 1], new(110f * sparkFade, 18f * sparkFade), ang, RubyPal.Champagne, 0.86f * sparkFade, flow * 1.8f, vanish);
            }
        }
        return false;
    }
}

/// <summary>
/// Mechanic 5: Crimson Marionette Thread (Slack Velvet Drape [SAFE] -> Snaps Taut Violin String [LETHAL + Clasp Needles] -> Snipped in Half!).
/// </summary>
public sealed class RubyMarionetteThread : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    Vector2 ptA, ptB;
    float slackSag;
    int slackTicks, tautTicks, cutTicks, age;
    bool primed, snappedFx, cutFx;

    public override string Voice => "CrimsonThread";
    public override bool Clearable => false;
    public override bool Live => primed && age >= slackTicks && age < slackTicks + tautTicks;
    public override bool Warning => primed && age < slackTicks;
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
        Projectile.timeLeft = 120;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 a, Vector2 b, float sag = 135f, int slack = 32, int taut = 22, int cut = 16)
    {
        ptA = a;
        ptB = b;
        slackSag = sag;
        slackTicks = Math.Max(20, slack);
        tautTicks = Math.Max(14, taut);
        cutTicks = Math.Max(10, cut);
        age = 0;
        snappedFx = cutFx = false;
        primed = true;
        Projectile.Center = (a + b) * 0.5f;
        Projectile.timeLeft = slackTicks + tautTicks + cutTicks + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(ptA);
        w.WriteVector2(ptB);
        w.Write(slackSag);
        w.Write((short)slackTicks);
        w.Write((short)tautTicks);
        w.Write((short)cutTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        ptA = r.ReadVector2();
        ptB = r.ReadVector2();
        slackSag = r.ReadSingle();
        slackTicks = r.ReadInt16();
        tautTicks = r.ReadInt16();
        cutTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        int simAge = age + leadTicks;
        if (simAge < slackTicks - 14 || simAge >= slackTicks + tautTicks) return false;
        float z = 0f;
        return Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), ptA, ptB, 20f, ref z);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        float z = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), ptA, ptB, 18f, ref z);
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }

        if (age == slackTicks && !snappedFx)
        {
            snappedFx = true;
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.44f, Pitch = 0.45f }, (ptA + ptB) * 0.5f);
            // Zip a razor CourtClasp needle right along the snapped taut thread!
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                Vector2 dir = (ptB - ptA).SafeNormalize(Vector2.UnitX);
                int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), ptA, dir * 18f,
                    ModContent.ProjectileType<RubyClaspNeedle>(), Projectile.damage, 0f, -1, Host, 0, (Projectile.identity & 1));
                if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyClaspNeedle n)
                    n.Prime(ptA, dir * 18f);
            }
        }
        else if (age == slackTicks + tautTicks && !cutFx)
        {
            cutFx = true;
            if (!Main.dedServ && !Glass.Quiet)
                TideFX.Spray(Projectile.identity * 53, (ptA + ptB) * 0.5f - Main.screenPosition,
                    Vector2.Zero, Sigil.Petal, RubyPal.Champagne, 10, 5.5f, 22, 11f, 0.03f);
        }
        age++;
        if (age >= slackTicks + tautTicks + cutTicks) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 a = ptA - cam;
        Vector2 b = ptB - cam;
        float flow = age * 0.17f + Projectile.identity * 0.13f;

        if (age < slackTicks)
        {
            // Stage 1: Slack draped velvet curtain string (clearly curved & translucent -> SAFE to pass!)
            float wp = Unit(age / (float)slackTicks);
            float sag = slackSag * (1f - EaseInCubic(wp) * 0.82f);
            const int n = 18;
            Span<Vector2> pts = stackalloc Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                pts[i] = Vector2.Lerp(a, b, u) + new Vector2(0f, Sin(PI * u) * sag);
            }
            TideFX.Ribbon(pts, MathHelper.Lerp(14f, 24f, wp), RubyPal.Twilight, 0.34f + 0.44f * wp, flow * 0.85f, 0f, Sigil.CoralLaceRibbon, false);
        }
        else if (age < slackTicks + tautTicks)
        {
            // Stage 2: Snapped TAUT violin string vibrating violently!
            int lt = age - slackTicks;
            Vector2 dir = (b - a).SafeNormalize(Vector2.UnitX);
            Vector2 perp = new(-dir.Y, dir.X);
            float vib = Exp(-lt * 0.16f) * 14f * Sin(lt * 1.9f);
            const int n = 18;
            Span<Vector2> pts = stackalloc Vector2[n];
            for (int i = 0; i < n; i++)
            {
                float u = i / (float)(n - 1);
                pts[i] = Vector2.Lerp(a, b, u) + perp * (Sin(PI * u) * vib);
            }
            TideFX.Ribbon(pts, 36f, RubyPal.Vermilion, 0.95f, flow * 1.45f, 0f, Sigil.CoralLaceRibbon, true);
            TideFX.Trail(pts, 12f, RubyPal.Champagne, 0.96f, flow * 2.1f, 0f, true);
        }
        else
        {
            // Stage 3: Snipped in half by tailor-fan scissors -> two halves recoil outward!
            float cp = Unit((age - slackTicks - tautTicks) / (float)cutTicks);
            float fade = 1f - cp;
            Vector2 mid = (a + b) * 0.5f;
            Span<Vector2> h1 = stackalloc Vector2[6];
            Span<Vector2> h2 = stackalloc Vector2[6];
            Vector2 cutEnd1 = Vector2.Lerp(mid, a, EaseOutExpo(cp) * 0.65f) + new Vector2(0f, cp * 55f);
            Vector2 cutEnd2 = Vector2.Lerp(mid, b, EaseOutExpo(cp) * 0.65f) + new Vector2(0f, cp * 55f);
            for (int i = 0; i < 6; i++)
            {
                float u = i / 5f;
                h1[i] = Vector2.Lerp(a, cutEnd1, u);
                h2[i] = Vector2.Lerp(b, cutEnd2, u);
            }
            TideFX.Ribbon(h1, 22f * fade, RubyPal.Vermilion, 0.82f * fade, flow, cp * 0.7f, Sigil.CoralLaceRibbon, false);
            TideFX.Ribbon(h2, 22f * fade, RubyPal.Vermilion, 0.82f * fade, flow, cp * 0.7f, Sigil.CoralLaceRibbon, false);
            if (cp < 0.65f)
                TideFX.Stamp(Sigil.FanShard, mid, new(92f * (0.7f + 0.5f * cp)), flow * 0.5f, RubyPal.Champagne, (1f - cp / 0.65f) * 0.92f, flow);
        }
        return false;
    }
}

/// <summary>
/// Mechanic 6: Falling Gothic Coral Palace Chandelier (Sigil.CourtChandelier!)
/// Sways overhead on a sparkling CoralLaceRibbon chain -> snaps and plummets -> crashes into twin erupting CoralSpires!
/// </summary>
public sealed class RubyChandelier : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    Vector2 startPos;
    float floorY;
    int warnTicks, age;
    bool primed, snapped, crashed;

    public override string Voice => "Chandelier";
    public override bool Clearable => false;
    public override bool Live => primed && snapped && !crashed;
    public override bool Warning => primed && !snapped;
    public override bool? CanDamage() => Live ? null : false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1200;

    public override void SetDefaults()
    {
        Projectile.width = 76;
        Projectile.height = 76;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 130;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 hangAt, float pierY, int warn = 28)
    {
        startPos = hangAt;
        floorY = pierY;
        warnTicks = Math.Max(18, warn);
        age = 0;
        snapped = crashed = false;
        primed = true;
        Projectile.Center = hangAt;
        Projectile.velocity = Vector2.Zero;
        Projectile.timeLeft = warnTicks + 75;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(startPos);
        w.Write(floorY);
        w.Write((short)warnTicks);
        w.Write((short)age);
        w.Write(snapped);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        startPos = r.ReadVector2();
        floorY = r.ReadSingle();
        warnTicks = r.ReadInt16();
        age = r.ReadInt16();
        snapped = r.ReadBoolean();
        primed = true;
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed || crashed) return false;
        Rectangle dropLane = new((int)(Projectile.Center.X - 56f), (int)Projectile.Center.Y - 40, 112, (int)Max(80f, floorY - Projectile.Center.Y + 60f));
        return dropLane.Intersects(box);
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        age++;

        if (age < warnTicks)
        {
            // Ominous swaying on taut chain before snapping!
            float sway = Sin(age * 0.36f) * (5f + age * 0.25f);
            Projectile.Center = startPos + new Vector2(sway, 0f);
            Projectile.rotation = sway * 0.015f;
            Projectile.velocity = Vector2.Zero;
        }
        else if (!snapped)
        {
            snapped = true;
            Projectile.velocity = new Vector2(0f, 5.5f);
            if (!Main.dedServ)
                SoundEngine.PlaySound(SoundID.Item27 with { Volume = 0.50f, Pitch = -0.15f }, Projectile.Center);
        }
        else if (!crashed)
        {
            Projectile.velocity.Y = Min(24f, Projectile.velocity.Y + 1.15f);
            Projectile.rotation *= 0.92f;
            if (!Main.dedServ && !Glass.Quiet && age % 3 == 0)
                TideFX.Spray(Projectile.identity + age * 7, Projectile.Center - Main.screenPosition,
                    new Vector2(0f, -3f), Sigil.SharpSpark, RubyPal.Champagne, 3, 4.5f, 16, 10f);

            if (Projectile.Center.Y >= floorY - 26f)
            {
                crashed = true;
                Vector2 impact = new(Projectile.Center.X, floorY);
                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item14 with { Volume = 0.62f, Pitch = 0.12f }, impact);
                    if (!Glass.Quiet)
                    {
                        TideFX.Spray(Projectile.identity * 61, impact - Main.screenPosition, new Vector2(0f, -6f), Sigil.Shard, RubyPal.Champagne, 18, 8.2f, 24, 13f, 0.16f);
                        TideFX.Spray(Projectile.identity * 62, impact - Main.screenPosition, new Vector2(0f, -4f), Sigil.Petal, RubyPal.Vermilion, 16, 6.8f, 26, 12f, 0.04f);
                    }
                }
                // Crash erupts twin flanking CoralSpires on the ballroom floor!
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        Vector2 spPos = impact + new Vector2(side * 86f, 0f);
                        int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), spPos, Vector2.Zero,
                            ModContent.ProjectileType<RubyCoralSpire>(), Projectile.damage, 0f, -1, Host);
                        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is RubyCoralSpire cs)
                            cs.Prime(spPos, height: 220f, width: 108f, warn: 18, live: 22, fade: 12);
                    }
                }
                Projectile.Kill();
            }
        }
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed || crashed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 p = Projectile.Center - cam;
        float flow = age * 0.16f;
        float gain = Unit(age / 8f);
        float warnP = Unit(age / (float)warnTicks);

        // Hanging chain + faint drop-zone chandelier spotlight!
        if (!snapped)
        {
            Span<Vector2> chain = stackalloc Vector2[6];
            for (int i = 0; i < 6; i++) chain[i] = Vector2.Lerp(p + new Vector2(0f, -240f), p + new Vector2(0f, -72f), i / 5f);
            TideFX.Ribbon(chain, 16f, RubyPal.Champagne, 0.72f * gain, flow, 0f, Sigil.CoralLaceRibbon, false);

            Span<Vector2> spot = stackalloc Vector2[6];
            for (int i = 0; i < 6; i++) spot[i] = Vector2.Lerp(p, new Vector2(p.X, floorY - cam.Y), i / 5f);
            TideFX.Trail(spot, 62f * (0.6f + 0.4f * warnP), RubyPal.Champagne, (0.18f + 0.30f * warnP) * gain, flow * 0.5f);
            if (age >= warnTicks - 5) TideFX.Flash(p + new Vector2(0f, -82f), 86f, RubyPal.Champagne, age - (warnTicks - 5), 0.90f);
        }
        else
        {
            // Blazing plunge wake behind plummeting chandelier!
            Span<Vector2> wake = stackalloc Vector2[6];
            for (int i = 0; i < 6; i++) wake[i] = p + new Vector2(0f, -i * 28f);
            TideFX.Ribbon(wake, 44f, RubyPal.Vermilion, 0.84f, flow * 1.5f, 0f, Sigil.CoralLaceRibbon, true);
        }

        // Giant Ornate Gothic Coral Chandelier (Sigil.CourtChandelier!)
        TideFX.Stamp(Sigil.SmokePuff, p, new(185f, 195f), Projectile.rotation, RubyPal.VelvetInk, 0.68f * gain, flow);
        TideFX.Stamp(Sigil.CourtChandelier, p, new(176f, 188f), Projectile.rotation, snapped ? RubyPal.Vermilion : RubyPal.Champagne, gain, flow * 0.6f);
        TideFX.Stamp(Sigil.CourtChandelier, p, new(170f, 182f), Projectile.rotation, RubyPal.Champagne, 0.64f * gain, -flow * 0.8f);
        return false;
    }
}

/// <summary>
/// Boomerang Undertow Rose (Sigil.Hibiscus): arcs outward then REVERSES under the Crimson Undertow back toward RubyCourt!
/// Also powers Act III Movement 3 inward spiraling rose vortex!
/// </summary>
public sealed class RubyUndertowRose : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    int Mode => (int)Projectile.ai[1];      // 0 = Boomerang Rose, 1 = Act III Inward Undertow Spiral Rose
    int PaletteId => (int)Projectile.ai[2];

    Vector2 launchVel, homeAnchor;
    float spinDir, spiralAng, spiralRadius;
    int returnAt, age;
    bool primed, returning;
    readonly Vector2[] trail = new Vector2[9];
    int trailLen;

    public override string Voice => "UndertowRose";
    public override bool Clearable => true;
    public override bool Live => primed && age >= 6;
    public override bool Warning => primed && age < 6;
    public override bool? CanDamage() => Live ? null : false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 360;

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
        Projectile.timeLeft = 145;
        Projectile.netImportant = true;
    }

    internal void PrimeBoomerang(Vector2 start, Vector2 vel, Vector2 home, int returnAt = 32, float spinDir = 1f)
    {
        Projectile.Center = start;
        launchVel = vel;
        Projectile.velocity = vel;
        homeAnchor = home;
        this.returnAt = Math.Max(18, returnAt);
        this.spinDir = spinDir >= 0 ? 1f : -1f;
        age = 0;
        returning = false;
        primed = true;
        Projectile.timeLeft = this.returnAt + 92;
        Projectile.netUpdate = true;
    }

    internal void PrimeInwardSpiral(Vector2 center, float startAng, float startR, float spin)
    {
        homeAnchor = center;
        spiralAng = startAng;
        spiralRadius = startR;
        spinDir = spin;
        Projectile.Center = center + startAng.ToRotationVector2() * startR;
        Projectile.velocity = Vector2.Zero;
        age = 0;
        returning = true;
        primed = true;
        Projectile.timeLeft = 96;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(launchVel);
        w.WriteVector2(homeAnchor);
        w.Write(spinDir);
        w.Write(spiralAng);
        w.Write(spiralRadius);
        w.Write((short)returnAt);
        w.Write((short)age);
        w.Write(returning);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        launchVel = r.ReadVector2();
        homeAnchor = r.ReadVector2();
        spinDir = r.ReadSingle();
        spiralAng = r.ReadSingle();
        spiralRadius = r.ReadSingle();
        returnAt = r.ReadInt16();
        age = r.ReadInt16();
        returning = r.ReadBoolean();
        primed = true;
    }

    Spectrum Tone => PaletteId == 1 ? RubyPal.Champagne : RubyPal.Vermilion;

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        age++;

        if (Mode == 1)
        {
            // Act III Movement 3: Glowing roses pulled inward toward RubyCourt in a dramatic crimson undertow spiral!
            spiralAng += spinDir * 0.042f;
            spiralRadius = Max(24f, spiralRadius - 7.8f);
            Vector2 next = homeAnchor + spiralAng.ToRotationVector2() * spiralRadius;
            Projectile.velocity = next - Projectile.Center;
            Projectile.rotation += spinDir * 0.16f;
            if (spiralRadius <= 30f) { Projectile.Kill(); return; }
        }
        else
        {
            if (age < returnAt)
            {
                float p = age / (float)returnAt;
                Projectile.velocity = launchVel * (1f - EaseInCubic(p) * 0.90f);
                Projectile.rotation += 0.14f * spinDir;
            }
            else if (!returning)
            {
                returning = true;
                if ((uint)Host < Main.maxNPCs && Main.npc[Host].active) homeAnchor = Main.npc[Host].Center;
                Vector2 toHome = (homeAnchor - Projectile.Center).SafeNormalize(-launchVel.SafeNormalize(Vector2.UnitX));
                Projectile.velocity = toHome.RotatedBy(0.22f * spinDir) * 5.2f;
            }
            else
            {
                Projectile.velocity = Projectile.velocity.RotatedBy(-0.010f * spinDir);
                if (Projectile.velocity.Length() < 15.5f) Projectile.velocity *= 1.030f;
                Projectile.rotation -= 0.18f * spinDir;
            }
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

        float flow = age * 0.16f + Projectile.identity * 0.15f;
        float vanish = 1f - Unit(Projectile.timeLeft / 16f);
        float gain = Unit(age / 5f) * (1f - EaseInCubic(vanish));

        TideFX.Stamp(Sigil.SmokePuff, p, new(68f), Projectile.rotation, RubyPal.VelvetInk, 0.65f * gain, -flow, vanish);
        if (trailLen >= 3)
        {
            Span<Vector2> pts = stackalloc Vector2[trailLen];
            for (int i = 0; i < trailLen; i++) pts[i] = trail[i] - cam;
            TideFX.Trail(pts, 18f, returning ? RubyPal.Champagne : Tone, 0.76f * gain, flow * 1.4f, vanish);
        }
        TideFX.Stamp(Sigil.Hibiscus, p, new(74f), Projectile.rotation, returning ? RubyPal.Vermilion : Tone, gain, flow * 0.6f, vanish);
        TideFX.Stamp(Sigil.SharpSpark, p, new(30f, 16f), Projectile.rotation, RubyPal.Champagne, 0.88f * gain, -flow, vanish);
        return false;
    }
}

/// <summary>
/// Razor CourtClasp Sewing-Needle zipping swiftly along snapped Marionette Strings!
/// </summary>
public sealed class RubyClaspNeedle : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    int PaletteId => (int)Projectile.ai[2];

    int age;
    bool primed;
    readonly Vector2[] trail = new Vector2[8];
    int trailLen;

    public override string Voice => "ClaspNeedle";
    public override bool Clearable => true;
    public override bool Live => primed && age >= 3;
    public override bool Warning => primed && age < 3;
    public override bool? CanDamage() => Live ? null : false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 280;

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
        Projectile.timeLeft = 110;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 start, Vector2 vel)
    {
        Projectile.Center = start;
        Projectile.velocity = vel;
        Projectile.rotation = vel.ToRotation();
        age = 0;
        primed = true;
        Projectile.timeLeft = 95;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w) { w.Write(primed); w.Write((short)age); }
    public override void ReceiveExtraAI(BinaryReader r) { primed = r.ReadBoolean(); age = r.ReadInt16(); }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        age++;
        Projectile.rotation = Projectile.velocity.ToRotation();
        if (trailLen < trail.Length) trailLen++;
        for (int i = trailLen - 1; i > 0; i--) trail[i] = trail[i - 1];
        trail[0] = Projectile.Center;
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 p = Projectile.Center - cam;
        if (!TideFX.InRange(p, 220f)) return false;

        float flow = age * 0.18f;
        float vanish = 1f - Unit(Projectile.timeLeft / 12f);
        float gain = Unit(age / 4f) * (1f - EaseInCubic(vanish));
        Vector2 dir = Projectile.rotation.ToRotationVector2();
        Spectrum tone = PaletteId == 1 ? RubyPal.Champagne : RubyPal.Vermilion;

        if (trailLen >= 3)
        {
            Span<Vector2> pts = stackalloc Vector2[trailLen];
            for (int i = 0; i < trailLen; i++) pts[i] = trail[i] - cam;
            TideFX.Trail(pts, 14f, tone, 0.78f * gain, flow * 1.5f, vanish);
        }
        TideFX.Stamp(PaletteId == 1 ? Sigil.RoseFinial : Sigil.CourtClasp, p - dir * 8f, new(72f, 52f), Projectile.rotation, tone, gain, flow, vanish);
        TideFX.Stamp(Sigil.SharpSpark, p + dir * 8f, new(28f, 14f), Projectile.rotation, RubyPal.Champagne, 0.90f * gain, -flow, vanish);
        return false;
    }
}
