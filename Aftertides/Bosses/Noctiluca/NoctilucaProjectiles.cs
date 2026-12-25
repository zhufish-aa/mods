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
/// Exclusive bioluminescent abyssal-lotus color palettes for Boss 16 (Noctiluca / 夜光莲).
/// Distinct Jade + Sakura-Nacre + Moonlight-Opal aesthetic — zero reuse of Boss 17/18/19/20 palettes!
/// </summary>
internal static class NoctilucaPal
{
    internal static readonly Spectrum Jade = new(new Color(14, 52, 62), new Color(46, 224, 200), new Color(218, 255, 249));
    internal static readonly Spectrum Sakura = new(new Color(78, 22, 58), new Color(255, 140, 202), new Color(255, 242, 249));
    internal static readonly Spectrum Opal = new(new Color(28, 44, 88), new Color(168, 232, 255), new Color(255, 255, 255));
    internal static readonly Spectrum AbyssInk = new(new Color(6, 16, 26), new Color(12, 32, 46), new Color(22, 52, 68));
}

/// <summary>
/// Shape 1: Millennial Upward Rain Dewdrop Comet (Sigil.Updrop + CausticLotus bubble-burst -> drifting Sakura Petals!).
/// Rises UPWARD from the abyssal floor with subtle underwater current sway; Mother-drops (Kind == 1) burst at peak altitude into drifting downward petals!
/// </summary>
public sealed class NoctilucaUpdrop : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    int Kind => (int)Projectile.ai[1];      // 0 = pure rising dewdrop, 1 = Mother dewdrop that blooms at peak!
    int PaletteId => (int)Projectile.ai[2]; // 0 = Jade, 1 = Sakura, 2 = Opal

    Vector2 baseVel;
    float swayAmp, swayFreq, swayPhase;
    int burstTicks, age;
    bool primed, burstDone;
    readonly Vector2[] trail = new Vector2[9];
    int trailLen;

    public override string Voice => "Updrop";
    public override bool Clearable => true;
    public override bool Live => primed && age >= 6;
    public override bool Warning => primed && age < 6;
    public override bool? CanDamage() => Live ? null : false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 360;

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
        Projectile.timeLeft = 175;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 start, Vector2 vel, float amp = 2.4f, float freq = 0.11f, float phase = 0f, int burstAt = 0)
    {
        Projectile.Center = start;
        baseVel = vel;
        Projectile.velocity = vel;
        Projectile.rotation = vel.ToRotation();
        swayAmp = amp;
        swayFreq = freq;
        swayPhase = phase;
        burstTicks = burstAt;
        age = 0;
        burstDone = false;
        primed = true;
        Projectile.timeLeft = burstAt > 0 ? burstAt + 16 : 165;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(baseVel);
        w.Write(swayAmp);
        w.Write(swayFreq);
        w.Write(swayPhase);
        w.Write((short)burstTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        baseVel = r.ReadVector2();
        swayAmp = r.ReadSingle();
        swayFreq = r.ReadSingle();
        swayPhase = r.ReadSingle();
        burstTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    Spectrum Tone => PaletteId switch
    {
        1 => NoctilucaPal.Sakura,
        2 => NoctilucaPal.Opal,
        _ => NoctilucaPal.Jade
    };

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        age++;

        // Smooth buoyant underwater upward acceleration with gentle lateral current sway
        float boost = Min(1.35f, 0.85f + age * 0.009f);
        Vector2 forward = baseVel * boost;
        Vector2 perp = new(-baseVel.Y, baseVel.X);
        perp = perp.SafeNormalize(Vector2.UnitX);
        Projectile.velocity = forward + perp * (Cos(age * swayFreq + swayPhase) * swayAmp);
        Projectile.rotation = Projectile.velocity.ToRotation();

        // Mother dewdrop blooms at peak altitude into 3 slow-drifting downward Sakura Petals!
        if (Kind == 1 && burstTicks > 0 && age >= burstTicks && !burstDone)
        {
            burstDone = true;
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item85 with { Volume = 0.36f, Pitch = 0.45f }, Projectile.Center);
                if (!Glass.Quiet)
                    TideFX.Spray(Projectile.identity * 29, Projectile.Center - Main.screenPosition,
                        new Vector2(0f, -1.5f), Sigil.Petal, NoctilucaPal.Sakura, 7, 4.2f, 26, 12f, 0.04f);
            }
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                for (int i = -1; i <= 1; i++)
                {
                    Vector2 pVel = new(i * 4.2f, 3.6f + (i == 0 ? 1.4f : 0f));
                    int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), Projectile.Center, pVel,
                        ModContent.ProjectileType<NoctilucaPetalBlade>(), Projectile.damage, 0f, -1, Host, 1, 1);
                    if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is NoctilucaPetalBlade pb)
                        pb.PrimeDriftingPetal(Projectile.Center, pVel, i * 0.9f);
                }
            }
            Projectile.Kill();
            return;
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
        if (!TideFX.InRange(p, 220f)) return false;

        float flow = age * 0.14f + Projectile.identity * 0.17f;
        float vanish = 1f - Unit(Projectile.timeLeft / 16f);
        float gain = Unit(age / 6f) * (1f - EaseInCubic(vanish));
        Vector2 dir = Projectile.rotation.ToRotationVector2();
        float sc = Kind == 1 ? 1.28f : 1.0f;

        TideFX.Stamp(Sigil.SmokePuff, p, new(52f * sc, 42f * sc), Projectile.rotation, NoctilucaPal.AbyssInk, 0.68f * gain, -flow, vanish);
        if (trailLen >= 3)
        {
            Span<Vector2> pts = stackalloc Vector2[trailLen];
            for (int i = 0; i < trailLen; i++) pts[i] = trail[i] - cam;
            TideFX.Trail(pts, 18f * sc, Tone, 0.72f * gain, flow, vanish);
        }

        // Boss 16's rising luminous dewdrop comet (Updrop.png leads with pearl head on +X!)
        TideFX.Stamp(Sigil.Updrop, p - dir * 8f, new(72f * sc, 56f * sc), Projectile.rotation, Tone, gain, flow, vanish);
        TideFX.Stamp(Sigil.SharpSpark, p + dir * 8f, new(28f * sc, 14f * sc), Projectile.rotation, NoctilucaPal.Opal, 0.88f * gain, -flow, vanish);

        // Mother dewdrop carries a delicate glowing CausticLotus ring signaling imminent petal bloom!
        if (Kind == 1)
        {
            float bloomPulse = 0.75f + 0.25f * Sin(age * 0.22f);
            TideFX.Stamp(Sigil.CausticLotus, p, new(74f * bloomPulse), age * 0.08f, NoctilucaPal.Sakura, 0.62f * gain, flow, vanish);
        }
        return false;
    }
}

/// <summary>
/// Shape 2: Moonbud Chain Pollination (Moonbud -> living flowing LotusTendril vine -> blooming Stamen + 5 StarSepal blades!).
/// </summary>
public sealed class NoctilucaMoonbud : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    int BudCount;
    readonly Vector2[] buds = new Vector2[7];
    int warnTicks, segTicks, age;
    int lastBloomed = -1;
    bool primed;

    public override string Voice => "Moonbud";
    public override bool Clearable => false;
    public override bool Live => primed && age >= warnTicks && age < warnTicks + Math.Max(1, BudCount - 1) * segTicks + 14;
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

    internal void PrimeArch(Vector2 center, float spanX, float archY, int count, int side, int warn = 24, int ticksPerSeg = 10)
    {
        BudCount = Math.Clamp(count, 4, 7);
        for (int i = 0; i < BudCount; i++)
        {
            float u = (i / (float)(BudCount - 1)) - 0.5f;
            float x = u * spanX * side;
            float y = -archY * Cos(u * PI * 1.15f) + 34f * Sin(u * PI * 3f);
            buds[i] = center + new Vector2(x, y);
        }
        warnTicks = Math.Max(16, warn);
        segTicks = Math.Max(8, ticksPerSeg);
        age = 0;
        lastBloomed = -1;
        primed = true;
        Projectile.Center = center;
        Projectile.timeLeft = warnTicks + (BudCount - 1) * segTicks + 34;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.Write((byte)BudCount);
        for (int i = 0; i < BudCount; i++) w.WriteVector2(buds[i]);
        w.Write((short)warnTicks);
        w.Write((short)segTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        BudCount = Math.Clamp((int)r.ReadByte(), 2, 7);
        for (int i = 0; i < BudCount; i++) buds[i] = r.ReadVector2();
        warnTicks = r.ReadInt16();
        segTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    float VineProgress(int atAge) => (atAge - warnTicks) / (float)Math.Max(1, segTicks);

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed || BudCount < 2) return false;
        int simAge = age + leadTicks;
        if (simAge < warnTicks - 12 || simAge >= warnTicks + (BudCount - 1) * segTicks + 14) return false;
        float vp = VineProgress(simAge);
        for (int i = 0; i < BudCount - 1; i++)
        {
            if (vp < i - 0.8f || vp > i + 2.2f) continue;
            float z = 0f;
            if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), buds[i], buds[i + 1], 24f, ref z)) return true;
        }
        return false;
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live || BudCount < 2) return false;
        float vp = VineProgress(age);
        for (int i = 0; i < BudCount - 1; i++)
        {
            if (vp < i || vp > i + 1.55f) continue;
            Vector2 end = vp < i + 1f ? Vector2.Lerp(buds[i], buds[i + 1], vp - i) : buds[i + 1];
            float z = 0f;
            if (Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), buds[i], end, 22f, ref z)) return true;
        }
        return false;
    }

    public override void AI()
    {
        if (!primed || BudCount < 2) { Projectile.Kill(); return; }
        if (age >= warnTicks)
        {
            float vp = VineProgress(age);
            int reached = Math.Min(BudCount - 1, (int)Floor(vp));
            if (reached > lastBloomed && reached >= 0 && reached < BudCount)
            {
                lastBloomed = reached;
                Vector2 node = buds[reached];
                if (!Main.dedServ)
                {
                    SoundEngine.PlaySound(SoundID.Item29 with { Volume = 0.42f, Pitch = 0.05f + reached * 0.10f }, node);
                    if (!Glass.Quiet)
                        TideFX.Spray(Projectile.identity * 37 + reached * 17, node - Main.screenPosition,
                            Vector2.Zero, Sigil.Petal, NoctilucaPal.Sakura, 8, 5.2f, 22, 12f, 0.03f);
                }

                // Bud blooms from Moonbud -> 5-petaled Stamen, launching 5 StarSepal crystal petal darts!
                if (Main.netMode != NetmodeID.MultiplayerClient)
                {
                    float baseAng = -PI * 0.5f + reached * 0.28f;
                    int petals = 5;
                    for (int k = 0; k < petals; k++)
                    {
                        float a = baseAng + k * Tau / petals;
                        Vector2 vel = a.ToRotationVector2() * 9.8f;
                        int pal = ((k + reached) & 1) == 0 ? 0 : 1;
                        int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), node, vel,
                            ModContent.ProjectileType<NoctilucaPetalBlade>(), Projectile.damage, 0f, -1, Host, 0, pal);
                        if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is NoctilucaPetalBlade pb)
                            pb.PrimeStarSepal(node, vel, curl: (reached & 1) == 0 ? 0.008f : -0.008f, bloomDelay: 12);
                    }
                }
            }
        }
        age++;
        if (age >= warnTicks + (BudCount - 1) * segTicks + 30) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed || BudCount < 2) return false;
        Vector2 cam = Main.screenPosition;
        int totalLive = (BudCount - 1) * segTicks;
        float vanish = age >= warnTicks + totalLive + 10 ? Unit((age - warnTicks - totalLive - 10) / 20f) : 0f;
        float globalGain = 1f - EaseInCubic(vanish);
        float vp = VineProgress(age);
        float flow = age * 0.16f;

        // 1. Living glowing thorny lotus vines (Sigil.LotusTendril!) racing bud-to-bud!
        for (int i = 0; i < BudCount - 1; i++)
        {
            Vector2 a = buds[i] - cam;
            Vector2 b = buds[i + 1] - cam;
            float appear = Unit((age - i * 3f) / 10f) * globalGain;
            if (appear <= 0.01f) continue;

            // Delicate translucent vine blueprint before pollination arrives
            Span<Vector2> guide = stackalloc Vector2[8];
            for (int k = 0; k < 8; k++) guide[k] = Vector2.Lerp(a, b, k / 7f);
            TideFX.Ribbon(guide, 14f, NoctilucaPal.Jade, appear * 0.42f, flow * 0.65f, vanish, Sigil.LotusTendril, false);

            if (vp >= i)
            {
                float segP = Unit(vp - i);
                float segFade = vp > i + 1.15f ? 1f - Unit((vp - i - 1.15f) / 1.1f) : 1f;
                if (segFade > 0.02f)
                {
                    Vector2 head = Vector2.Lerp(a, b, segP);
                    Vector2 segDir = (b - a).SafeNormalize(Vector2.UnitX);
                    Vector2 segPerp = new(-segDir.Y, segDir.X);
                    Span<Vector2> vinePts = stackalloc Vector2[14];
                    Span<Vector2> helixPts = stackalloc Vector2[14];
                    for (int k = 0; k < 14; k++)
                    {
                        float u = k / 13f;
                        vinePts[k] = Vector2.Lerp(a, head, u);
                        helixPts[k] = vinePts[k] + segPerp * (12f * segFade * Sin(u * 14f - flow * 6.5f) * Sin(PI * u));
                    }
                    // Living thorny lotus tendril core + sakura plasma helix!
                    TideFX.Ribbon(vinePts, 38f * segFade, NoctilucaPal.Jade, 0.90f * segFade * globalGain, flow * 1.15f, vanish, Sigil.LotusTendril, true);
                    TideFX.Trail(vinePts, 14f * segFade, NoctilucaPal.Opal, 0.92f * segFade * globalGain, flow * 1.85f, vanish, true);
                    TideFX.Trail(helixPts, 10f * segFade, NoctilucaPal.Sakura, 0.88f * segFade * globalGain, flow * 1.55f, vanish, true);

                    if (segP < 0.99f)
                        TideFX.Stamp(Sigil.Updrop, head, new(88f, 66f), segDir.ToRotation(), NoctilucaPal.Sakura, globalGain, flow, vanish);
                }
            }
        }

        // 2. Living Bud Lifecycle: closed Moonbud -> CausticLotus ripple + open 5-petaled Stamen!
        for (int i = 0; i < BudCount; i++)
        {
            float appear = Unit((age - i * 3f) / 8f) * globalGain;
            if (appear <= 0.01f) continue;
            Vector2 sp = buds[i] - cam;
            bool bloomed = vp >= i;
            float sinceBloom = bloomed ? (vp - i) * segTicks : -1f;

            TideFX.Stamp(Sigil.SmokePuff, sp, new(bloomed ? 112f : 72f), flow * 0.25f + i, NoctilucaPal.AbyssInk, 0.62f * appear, flow, vanish);
            if (bloomed)
            {
                float pop = EaseOutBack(Unit(sinceBloom / 10f));
                float ringExpand = 94f + 54f * EaseOutExpo(Unit(sinceBloom / 18f));
                TideFX.Stamp(Sigil.CausticLotus, sp, new(ringExpand), flow * 0.35f + i, NoctilucaPal.Jade, 0.82f * appear * (1f - 0.35f * Unit(sinceBloom / 26f)), flow, vanish);
                TideFX.Stamp(Sigil.Stamen, sp, new(88f * pop), -flow * 0.18f + i * 0.5f, NoctilucaPal.Sakura, 0.96f * appear, -flow * 0.5f, vanish);
                if (sinceBloom < 15f) Flare(sp, 145f, NoctilucaPal.Opal, (int)sinceBloom, Projectile.identity + i * 17, 0.88f);
            }
            else
            {
                float bob = Sin(age * 0.12f + i) * 4f;
                TideFX.Stamp(Sigil.CausticLotus, sp + new Vector2(0, bob), new(68f), flow * 0.22f + i, NoctilucaPal.Jade, 0.42f * appear, flow, vanish);
                TideFX.Stamp(Sigil.Moonbud, sp + new Vector2(0, bob), new(66f), Sin(age * 0.09f + i) * 0.10f, NoctilucaPal.Opal, 0.90f * appear, flow * 0.4f, vanish);
            }
        }
        return false;
    }
}

/// <summary>
/// Shape 3: Venus Calyx Snap (Twin giant cupped Sepal leaves linked by flowing LotusTendril cup,
/// snapping shut to erupt with triple-pronged Calyx burst + StarSepal blades!).
/// </summary>
public sealed class NoctilucaCalyxJaw : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    Vector2 cupCenter;
    float openDist, invertDir; // +1 = cup opens UPWARD (escape UP), -1 = inverted (escape DOWN)
    int warnTicks, snapTicks, fadeTicks, age;
    bool primed, snappedBurst;

    public override string Voice => "CalyxJaw";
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

    internal void Prime(Vector2 center, float span = 355f, float invert = 1f, int warn = 30, int snap = 20, int fade = 16)
    {
        cupCenter = center;
        openDist = span;
        invertDir = invert >= 0 ? 1f : -1f;
        warnTicks = Math.Max(18, warn);
        snapTicks = Math.Max(14, snap);
        fadeTicks = Math.Max(10, fade);
        age = 0;
        snappedBurst = false;
        primed = true;
        Projectile.Center = center;
        Projectile.timeLeft = warnTicks + snapTicks + fadeTicks + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(cupCenter);
        w.Write(openDist);
        w.Write(invertDir);
        w.Write((short)warnTicks);
        w.Write((short)snapTicks);
        w.Write((short)fadeTicks);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        cupCenter = r.ReadVector2();
        openDist = r.ReadSingle();
        invertDir = r.ReadSingle();
        warnTicks = r.ReadInt16();
        snapTicks = r.ReadInt16();
        fadeTicks = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    Vector2 JawPos(int side, int atAge)
    {
        float p = atAge < warnTicks
            ? -0.06f * Sin(PI * Unit(atAge / (float)warnTicks))
            : EaseInOutQuint(Unit((atAge - warnTicks) / (float)Math.Max(1, snapTicks)));
        float x = MathHelper.Lerp(openDist, 42f, p) * side;
        float y = invertDir * (64f * (1f - p) - 44f * Sin(PI * Unit(p)));
        return cupCenter + new Vector2(x, y);
    }

    bool HitsJaw(Rectangle box, int atAge)
    {
        Vector2 c = box.Center.ToVector2();
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 jp = JawPos(side, atAge);
            if (Vector2.DistanceSquared(c, jp) < 76f * 76f) return true;
        }
        // Living curved vine base connecting the two jaws!
        Vector2 left = JawPos(-1, atAge);
        Vector2 right = JawPos(1, atAge);
        Vector2 baseMid = cupCenter + new Vector2(0f, invertDir * 142f);
        float z = 0f;
        if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), left, baseMid, 20f, ref z)) return true;
        if (Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), baseMid, right, 20f, ref z)) return true;
        return false;
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        int simAge = age + leadTicks;
        if (simAge < 0 || simAge >= warnTicks + snapTicks) return false;
        return HitsJaw(box, simAge);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        return HitsJaw(targetHitbox, age);
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }

        if (age == warnTicks + snapTicks - 4 && !snappedBurst)
        {
            snappedBurst = true;
            if (!Main.dedServ)
            {
                SoundEngine.PlaySound(SoundID.Item71 with { Volume = 0.65f, Pitch = -0.05f }, cupCenter);
                if (!Glass.Quiet)
                    TideFX.Spray(Projectile.identity * 47, cupCenter - Main.screenPosition,
                        new Vector2(0f, -invertDir * 4f), Sigil.Petal, NoctilucaPal.Sakura, 16, 6.8f, 26, 13f, 0.04f);
            }
            if (Main.netMode != NetmodeID.MultiplayerClient)
            {
                // Erupts 6 diverging StarSepal crystal blades from the snapped calyx rim!
                const int blades = 6;
                for (int i = 0; i < blades; i++)
                {
                    float u = (i / (float)(blades - 1)) - 0.5f;
                    float a = (-PI * 0.5f * invertDir) + u * 1.95f;
                    Vector2 vel = a.ToRotationVector2() * (11.8f + Abs(u) * 2.2f);
                    int idx = Projectile.NewProjectile(Projectile.GetSource_FromAI(), cupCenter, vel,
                        ModContent.ProjectileType<NoctilucaPetalBlade>(), Projectile.damage, 0f, -1, Host, 0, i & 1);
                    if ((uint)idx < Main.maxProjectiles && Main.projectile[idx].ModProjectile is NoctilucaPetalBlade pb)
                        pb.PrimeStarSepal(cupCenter, vel, curl: 0.008f * Math.Sign(u), bloomDelay: 10);
                }
            }
        }
        age++;
        if (age >= warnTicks + snapTicks + fadeTicks) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 center = cupCenter - cam;
        float flow = age * 0.16f;
        bool live = age >= warnTicks;
        float vanish = age >= warnTicks + snapTicks ? Unit((age - warnTicks - snapTicks) / (float)fadeTicks) : 0f;
        float gain = Unit(age / 8f) * (1f - EaseInCubic(vanish));
        float warnP = Unit(age / (float)warnTicks);
        float al = live ? 0.96f * gain : (0.38f + 0.52f * warnP);

        Vector2 left = JawPos(-1, age) - cam;
        Vector2 right = JawPos(1, age) - cam;
        Vector2 baseMid = center + new Vector2(0f, invertDir * 142f);

        // 1. Living curved LotusTendril calyx cup linking the twin giant Sepals (leaves top/bottom mouth clearly open!)
        const int cupPts = 17;
        Span<Vector2> arc = stackalloc Vector2[cupPts];
        for (int i = 0; i < cupPts; i++)
        {
            float u = i / (float)(cupPts - 1);
            float inv = 1f - u;
            arc[i] = inv * inv * left + 2f * inv * u * baseMid + u * u * right;
        }
        TideFX.Ribbon(arc, live ? 42f * gain : 20f, NoctilucaPal.Jade, al * 0.88f, flow * 1.15f, vanish, Sigil.LotusTendril, live);
        TideFX.Trail(arc, live ? 14f * gain : 6f, NoctilucaPal.Sakura, al * 0.85f, flow * 1.65f, vanish, live);

        // 2. Twin Giant Cupped Sea-Leaves (Sigil.Sepal!) snapping shut!
        float pClose = live ? EaseInOutQuint(Unit((age - warnTicks) / (float)Math.Max(1, snapTicks))) : 0f;
        for (int side = -1; side <= 1; side += 2)
        {
            Vector2 jp = side < 0 ? left : right;
            float tilt = side * (0.48f - 0.62f * pClose) * invertDir;
            TideFX.Stamp(Sigil.SmokePuff, jp, new(168f * gain), tilt, NoctilucaPal.AbyssInk, 0.65f * al, flow, vanish);
            TideFX.Stamp(Sigil.Sepal, jp, new(164f * gain, 178f * gain), tilt, live ? NoctilucaPal.Jade : NoctilucaPal.Opal, al, flow * 0.6f, vanish, false, side < 0);
            TideFX.Stamp(Sigil.Calyx, jp, new(118f * gain), tilt + side * 0.25f, NoctilucaPal.Sakura, al * (0.45f + 0.50f * pClose), -flow * 0.8f, vanish, false, side < 0);
        }

        // 3. Snap Climax: CausticLotus water-bloom + triple-pronged Calyx shock burst!
        if (snappedBurst && age < warnTicks + snapTicks + 14)
        {
            float clP = Unit((age - (warnTicks + snapTicks - 4)) / 14f);
            float sz = 140f + 190f * EaseOutExpo(clP);
            TideFX.Stamp(Sigil.CausticLotus, center, new(sz), flow * 0.5f, NoctilucaPal.Sakura, (1f - clP) * 0.92f, flow);
            TideFX.Stamp(Sigil.Calyx, center, new(sz * 0.82f), invertDir > 0 ? 0f : PI, NoctilucaPal.Jade, (1f - clP) * 0.90f, -flow);
        }
        return false;
    }
}

/// <summary>
/// Shape 4 & Act III Finale Core: Water-Opal Caustic Prism Beam!
/// Uses Boss 16's brand-new LotusTendril + CausticLotus + Updrop + double-helix filaments —
/// 100% rapid outward flow (ZERO static beams!).
/// </summary>
public sealed class NoctilucaOpalBeam : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    Vector2 origin;
    float startAngle, sweepAngle, length, maxWidth;
    int warnTicks, activeTicks, fadeTicks, age;
    bool attachBoss, primed, ignitedFx;

    public override string Voice => "OpalBeam";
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
        Projectile.timeLeft = 240;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 at, float ang, float sweep, float len = 1280f, float wid = 46f, int warn = 34, int active = 96, int fade = 20, bool followBoss = true)
    {
        origin = at;
        startAngle = ang;
        sweepAngle = sweep;
        length = len;
        maxWidth = wid;
        warnTicks = Math.Max(20, warn);
        activeTicks = Math.Max(30, active);
        fadeTicks = Math.Max(12, fade);
        attachBoss = followBoss;
        age = 0;
        ignitedFx = false;
        primed = true;
        Projectile.Center = at;
        Projectile.timeLeft = warnTicks + activeTicks + fadeTicks + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(origin);
        w.Write(startAngle);
        w.Write(sweepAngle);
        w.Write(length);
        w.Write(maxWidth);
        w.Write((short)warnTicks);
        w.Write((short)activeTicks);
        w.Write((short)fadeTicks);
        w.Write((short)age);
        w.Write(attachBoss);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        origin = r.ReadVector2();
        startAngle = r.ReadSingle();
        sweepAngle = r.ReadSingle();
        length = r.ReadSingle();
        maxWidth = r.ReadSingle();
        warnTicks = r.ReadInt16();
        activeTicks = r.ReadInt16();
        fadeTicks = r.ReadInt16();
        age = r.ReadInt16();
        attachBoss = r.ReadBoolean();
        primed = true;
    }

    float CurrentAngle(int atAge)
    {
        if (atAge < warnTicks) return startAngle;
        float p = Unit((atAge - warnTicks) / (float)Math.Max(1, activeTicks));
        return startAngle + sweepAngle * (0.25f * p + 0.75f * EaseInOutQuint(p));
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        int simAge = age + leadTicks;
        if (simAge < 0 || simAge >= warnTicks + activeTicks) return false;
        float ang = CurrentAngle(simAge);
        Vector2 end = origin + ang.ToRotationVector2() * length;
        float z = 0f;
        return Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), origin, end, maxWidth * 0.72f, ref z);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        float ang = CurrentAngle(age);
        Vector2 end = origin + ang.ToRotationVector2() * length;
        float z = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), origin, end, maxWidth * 0.68f, ref z);
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        if (attachBoss && (uint)Host < Main.maxNPCs && Main.npc[Host].active && age < warnTicks + activeTicks)
            origin = Main.npc[Host].Center;

        if (age == warnTicks && !ignitedFx)
        {
            ignitedFx = true;
            if (!Main.dedServ && !Glass.Quiet)
                TideFX.Spray(Projectile.identity * 31, origin - Main.screenPosition,
                    startAngle.ToRotationVector2() * 6f, Sigil.Petal, NoctilucaPal.Sakura, 8, 6.2f, 22, 12f, 0.03f);
        }
        else if (Live && age % 3 == 0 && !Main.dedServ && !Glass.Quiet)
        {
            float ang = CurrentAngle(age);
            Vector2 dir = ang.ToRotationVector2();
            float dist = 90f + ((age * 53 + Projectile.identity * 29) % (int)Max(200f, length - 140f));
            TideFX.Spray(Projectile.identity + age * 19, origin + dir * dist - Main.screenPosition,
                dir * 4.6f, (age & 1) == 0 ? Sigil.Petal : Sigil.SharpSpark,
                (age & 1) == 0 ? NoctilucaPal.Sakura : NoctilucaPal.Jade, 2, 3.8f, 16, 11f, 0.02f);
        }

        age++;
        if (age >= warnTicks + activeTicks + fadeTicks) Projectile.Kill();
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 o = origin - cam;
        float ang = CurrentAngle(age);
        Vector2 dir = ang.ToRotationVector2();
        Vector2 perp = new(-dir.Y, dir.X);
        Vector2 rayStart = o + dir * (attachBoss ? 68f : 12f);
        Vector2 end = o + dir * length;

        float flow = age * 0.17f + Projectile.identity * 0.19f;
        bool live = age >= warnTicks;
        float vanish = age >= warnTicks + activeTicks ? Unit((age - warnTicks - activeTicks) / (float)fadeTicks) : 0f;
        float gain = Unit(age / 10f) * (1f - EaseInCubic(vanish));

        const int segs = 28;
        Span<Vector2> pts = stackalloc Vector2[segs];
        for (int i = 0; i < segs; i++) pts[i] = Vector2.Lerp(rayStart, end, i / (float)(segs - 1));

        if (!live)
        {
            float wp = Unit(age / (float)warnTicks);
            // Flowing thorny LotusTendril telegraph vine + travelling Updrop preview!
            TideFX.Ribbon(pts, MathHelper.Lerp(12f, 22f, wp), NoctilucaPal.Jade, 0.34f + 0.50f * wp, flow * 1.15f, 0f, Sigil.LotusTendril, false);
            Vector2 lead = Vector2.Lerp(rayStart, end, 0.12f + 0.48f * wp);
            TideFX.Stamp(Sigil.Updrop, lead, new(84f, 60f), ang, NoctilucaPal.Opal, 0.78f * wp, flow);
        }
        else
        {
            int liveAge = age - warnTicks;
            float punch = liveAge < 8 ? 1.24f - 0.03f * liveAge : 1.0f;
            float w = maxWidth * punch * gain;

            // 1. Living glowing thorny LotusTendril outer sheath + Sakura plasma + Opal pearl core (ALL flowing rapidly OUTWARD!)
            TideFX.Ribbon(pts, w * 1.62f, NoctilucaPal.Jade, 0.88f * gain, flow * 0.92f, vanish, Sigil.LotusTendril, true);
            TideFX.Trail(pts, w * 0.94f, NoctilucaPal.Sakura, 0.94f * gain, flow * 1.48f, vanish, true);
            TideFX.Trail(pts, w * 0.34f, NoctilucaPal.Opal, 0.96f * gain, flow * 2.15f, vanish, true);

            // 2. Twin opposing whipping helical water-vine filaments coiling rapidly outward!
            Span<Vector2> helix = stackalloc Vector2[segs];
            for (int h = -1; h <= 1; h += 2)
            {
                for (int i = 0; i < segs; i++)
                {
                    float u = i / (float)(segs - 1);
                    float env = Sin(PI * Min(1f, u * 1.05f));
                    float wave = (w * 0.44f + 7f * Sin(u * 12f - flow * 8.5f)) * h * env * Sin(u * 18f - flow * 7.6f + h * 1.2f);
                    helix[i] = pts[i] + perp * wave;
                }
                TideFX.Trail(helix, 11f * gain, h > 0 ? NoctilucaPal.Jade : NoctilucaPal.Sakura, 0.86f * gain, flow * 1.65f, vanish, true);
            }

            // 3. Three high-speed racing Updrop caustic dew pulses gliding from origin -> tip!
            for (int j = 0; j < 3; j++)
            {
                float raw = j / 3f + flow * 0.24f;
                float pu = raw - Floor(raw);
                Vector2 vp = Vector2.Lerp(rayStart, end, 0.06f + 0.90f * pu);
                TideFX.Stamp(Sigil.Updrop, vp, new(118f * gain, 84f * gain), ang,
                    (j & 1) == 0 ? NoctilucaPal.Opal : NoctilucaPal.Sakura, 0.88f * gain, flow + j * 0.3f, vanish);
            }

            // 4. Crisp miniature caustic emitter petal right at the outer rim (keeps Noctiluca's pearl body 100% sharp!)
            TideFX.Stamp(Sigil.CausticLotus, rayStart, new(62f * gain), flow * 0.45f, NoctilucaPal.Opal, 0.68f * gain, flow, vanish);
        }
        return false;
    }
}

/// <summary>
/// Shape 5: Phyllotaxis Crystal Petal-Blade (Mode 0 = StarSepal veined petal dart with fluid drag->accelerate;
/// Mode 1 = Drifting glowing Sakura Petal floating gently downward after Updrop bubble burst!).
/// </summary>
public sealed class NoctilucaPetalBlade : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    int Mode => (int)Projectile.ai[1];      // 0 = StarSepal blade, 1 = Drifting Sakura Petal
    int PaletteId => (int)Projectile.ai[2]; // 0 = Jade, 1 = Sakura

    float curlRate, flutterPhase, baseSpeed;
    int bloomDelay, age;
    bool primed;
    readonly Vector2[] trail = new Vector2[9];
    int trailLen;

    public override string Voice => Mode == 1 ? "PetalRain" : "StarSepal";
    public override bool Clearable => true;
    public override bool Live => primed && age >= 5;
    public override bool Warning => primed && age < 5;
    public override bool? CanDamage() => Live ? null : false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 320;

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
        Projectile.timeLeft = 175;
        Projectile.netImportant = true;
    }

    internal void PrimeStarSepal(Vector2 start, Vector2 vel, float curl = 0.012f, int bloomDelay = 16)
    {
        Projectile.Center = start;
        Projectile.velocity = vel;
        Projectile.rotation = vel.ToRotation();
        baseSpeed = Max(6f, vel.Length());
        curlRate = curl;
        this.bloomDelay = bloomDelay;
        age = 0;
        primed = true;
        Projectile.timeLeft = 168;
        Projectile.netUpdate = true;
    }

    internal void PrimeDriftingPetal(Vector2 start, Vector2 vel, float phase = 0f)
    {
        Projectile.Center = start;
        Projectile.velocity = vel;
        Projectile.rotation = vel.ToRotation();
        flutterPhase = phase;
        baseSpeed = vel.Length();
        age = 0;
        primed = true;
        Projectile.timeLeft = 155;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.Write(curlRate);
        w.Write(flutterPhase);
        w.Write(baseSpeed);
        w.Write((short)bloomDelay);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        curlRate = r.ReadSingle();
        flutterPhase = r.ReadSingle();
        baseSpeed = r.ReadSingle();
        bloomDelay = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    Spectrum Tone => PaletteId == 1 ? NoctilucaPal.Sakura : NoctilucaPal.Jade;

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        age++;

        if (Mode == 0)
        {
            // Graceful underwater drift-pause -> smooth surge along lotus spiral curl!
            if (age < bloomDelay)
            {
                Projectile.velocity *= 0.965f;
                if (Abs(curlRate) > 0.0001f)
                    Projectile.velocity = Projectile.velocity.RotatedBy(curlRate * 1.4f);
            }
            else
            {
                if (Abs(curlRate) > 0.0001f)
                    Projectile.velocity = Projectile.velocity.RotatedBy(curlRate * 0.65f);
                float spd = Projectile.velocity.Length();
                if (spd > 0.1f && spd < baseSpeed * 1.55f)
                    Projectile.velocity *= 1.022f;
            }
            Projectile.rotation = Projectile.velocity.ToRotation();
        }
        else
        {
            // Gentle diagonal drifting sakura petal falling softly through abyssal water!
            Projectile.velocity.X += Sin(age * 0.11f + flutterPhase) * 0.14f;
            Projectile.velocity.X = MathHelper.Clamp(Projectile.velocity.X, -6.5f, 6.5f);
            Projectile.velocity.Y = MathHelper.Lerp(Projectile.velocity.Y, 4.8f, 0.04f);
            Projectile.rotation = Sin(age * 0.09f + flutterPhase) * 0.75f;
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

        float flow = age * 0.15f + Projectile.identity * 0.17f;
        float vanish = 1f - Unit(Projectile.timeLeft / 16f);
        float gain = Unit(age / 5f) * (1f - EaseInCubic(vanish));

        if (Mode == 0)
        {
            Vector2 dir = Projectile.rotation.ToRotationVector2();
            TideFX.Stamp(Sigil.SmokePuff, p, new(48f, 36f), Projectile.rotation, NoctilucaPal.AbyssInk, 0.66f * gain, -flow, vanish);
            if (trailLen >= 3)
            {
                Span<Vector2> pts = stackalloc Vector2[trailLen];
                for (int i = 0; i < trailLen; i++) pts[i] = trail[i] - cam;
                TideFX.Trail(pts, 16f, Tone, 0.70f * gain, flow, vanish);
            }
            TideFX.Stamp(Sigil.StarSepal, p - dir * 8f, new(80f, 52f), Projectile.rotation, Tone, gain, flow, vanish);
            TideFX.Stamp(Sigil.SharpSpark, p + dir * 8f, new(32f, 14f), Projectile.rotation, NoctilucaPal.Opal, 0.88f * gain, -flow, vanish);
        }
        else
        {
            TideFX.Stamp(Sigil.SmokePuff, p, new(36f), Projectile.rotation, NoctilucaPal.AbyssInk, 0.55f * gain, -flow, vanish);
            if (trailLen >= 3)
            {
                Span<Vector2> pts = stackalloc Vector2[trailLen];
                for (int i = 0; i < trailLen; i++) pts[i] = trail[i] - cam;
                TideFX.Trail(pts, 10f, NoctilucaPal.Sakura, 0.56f * gain, flow, vanish);
            }
            TideFX.Stamp(Sigil.Petal, p, new(44f, 44f), Projectile.rotation, NoctilucaPal.Sakura, gain, flow * 0.5f, vanish);
            TideFX.Stamp(Sigil.SharpSpark, p, new(18f, 18f), Projectile.rotation, NoctilucaPal.Opal, 0.72f * gain, -flow, vanish);
        }
        return false;
    }
}
