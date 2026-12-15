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

internal enum OssuaryBeamKind : byte
{
    TurretMain = 0,     // Bone-shuttered 96px main Fresnel lighthouse cannon anchored to BeaconPin()
    HangingLantern = 1  // Ornate floating baroque bronze lantern firing an 84px Fresnel beam
}

/// <summary>
/// 4-Layer UE5 Fresnel Beam & Hanging Bronze Lantern for Boss 18 (Ossuary Beacon).
/// Layer 1: Opaque baroque hardware (ShutterJaw / LanternCage, AlphaBlend) + solid white-gold spine
/// Layer 2: 5-Pass Dual-Panner GPU UV-scrolling flowing plasma beam (AbyssalCinema.DrawHDRBeam)
/// Layer 3: Continuous high-density peeling incandescent spark needles (BurstNeedles)
/// Layer 4: Willow-leaf bowed silk telegraph + spinning Maritime Astrolabe seal + Fresnel ignition burst
/// </summary>
public sealed class OssuaryBeam : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    OssuaryBeamKind Kind => (OssuaryBeamKind)(int)Projectile.ai[1];
    int PaletteId => (int)Projectile.ai[2];

    Vector2 anchor;
    float baseAngle, sweepArc, length, beamWidth;
    int telegraph, activeDuration, dissolveDuration;
    bool followTurret;
    int age;
    bool primed, firedFx;
    float currentAngle;

    public override string Voice => Kind == OssuaryBeamKind.TurretMain ? "Watch" : "Lantern";
    public override bool Clearable => false;
    public override bool Live => primed && age >= telegraph && age < telegraph + activeDuration;
    public override bool Warning => primed && age < telegraph;
    public override bool? CanDamage() => Live ? null : false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 2800;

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

    internal void Prime(Vector2 origin, float angle, float sweep, float len, float width, int warn, int active, int fade, bool attachTurret)
    {
        anchor = origin;
        baseAngle = currentAngle = angle;
        sweepArc = sweep;
        length = len;
        beamWidth = width;
        telegraph = Math.Max(18, warn);
        activeDuration = Math.Max(14, active);
        dissolveDuration = Math.Max(12, fade);
        followTurret = attachTurret;
        age = 0;
        primed = true;
        Projectile.Center = origin;
        Projectile.timeLeft = telegraph + activeDuration + dissolveDuration + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(anchor);
        w.Write(baseAngle);
        w.Write(sweepArc);
        w.Write(length);
        w.Write(beamWidth);
        w.Write((short)telegraph);
        w.Write((short)activeDuration);
        w.Write((short)dissolveDuration);
        w.Write(followTurret);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        anchor = r.ReadVector2();
        baseAngle = r.ReadSingle();
        sweepArc = r.ReadSingle();
        length = r.ReadSingle();
        beamWidth = r.ReadSingle();
        telegraph = r.ReadInt16();
        activeDuration = r.ReadInt16();
        dissolveDuration = r.ReadInt16();
        followTurret = r.ReadBoolean();
        age = r.ReadInt16();
        primed = true;
    }

    Spectrum Palette => PaletteId == 1 ? AbyssalCinema.AbyssalAzure : AbyssalCinema.SolarGold;

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        if ((uint)Host >= Main.maxNPCs || !Main.npc[Host].active || Main.npc[Host].ModNPC is not TideLord lord || lord.Index != 17)
        {
            Projectile.Kill();
            return;
        }
        if (followTurret && age < telegraph + activeDuration) anchor = lord.BeaconPin();

        if (age < telegraph)
        {
            currentAngle = baseAngle;
            // Gathering optical spark needles pulling into the lens during charge!
            if (age % 4 == 0)
            {
                Vector2 dir = currentAngle.ToRotationVector2();
                AbyssalCinema.BurstNeedles(Projectile.identity + age * 17, anchor + dir * 24f, dir * 4.5f, Palette, 2, 3.2f, 16, 10f, 0.02f);
            }
        }
        else if (age < telegraph + activeDuration)
        {
            float p = (age - telegraph) / (float)Math.Max(1, activeDuration);
            currentAngle = baseAngle + sweepArc * (0.5f - 0.5f * Cos(PI * p));
            if (!firedFx)
            {
                firedFx = true;
                AbyssalCinema.SpawnShockwave(anchor, 22f, 220f, 20, Palette, true);
                AbyssalCinema.SpawnFlare(anchor, beamWidth * 2.8f, currentAngle, 18, Palette);
                AbyssalCinema.BurstNeedles(Projectile.identity * 31, anchor, currentAngle.ToRotationVector2() * 10f, Palette, 28, 12.5f, 28, 18f, 0.14f);
                AbyssalCinema.Punch(anchor, currentAngle.ToRotationVector2(), Kind == OssuaryBeamKind.TurretMain ? 8f : 4.5f, 10);
                if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item122 with { Volume = 0.65f, Pitch = -0.18f }, anchor);
            }
            // High-density leeward peeling spark needles flying off the sweeping Fresnel beam!
            if (age % 2 == 0)
            {
                Vector2 dir = currentAngle.ToRotationVector2();
                Vector2 perp = new Vector2(-dir.Y, dir.X) * (sweepArc >= 0 ? -1f : 1f);
                for (int k = 0; k < 4; k++)
                {
                    float dist = 95f + ((age * 197 + k * 367 + Projectile.identity * 73) % 1380);
                    Vector2 sp = anchor + dir * dist + perp * (beamWidth * 0.32f);
                    AbyssalCinema.BurstNeedles(age * 97 + k * 31 + Projectile.identity, sp, dir * 5.8f + perp * 5.2f, Palette, 2, 5.4f, 24, 16f, 0.12f);
                }
            }
            if (!Main.dedServ)
            {
                Vector2 dir = currentAngle.ToRotationVector2();
                for (float d = 0; d < length; d += 120f)
                    Lighting.AddLight(anchor + dir * d, Palette.Body.ToVector3() * 0.9f);
            }
        }
        else
        {
            currentAngle = baseAngle + sweepArc;
        }

        Projectile.Center = anchor + currentAngle.ToRotationVector2() * (length * 0.42f);
        age++;
        if (age >= telegraph + activeDuration + dissolveDuration) Projectile.Kill();
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        int simAge = age + leadTicks;
        if (simAge < 0 || simAge >= telegraph + activeDuration) return false;
        float ang = simAge < telegraph
            ? baseAngle
            : baseAngle + sweepArc * (0.5f - 0.5f * Cos(PI * Unit((simAge - telegraph) / (float)Math.Max(1, activeDuration))));
        float z = 0f;
        return Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), anchor, anchor + ang.ToRotationVector2() * length, beamWidth * 0.72f, ref z);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        float z = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), anchor, anchor + currentAngle.ToRotationVector2() * length, beamWidth * 0.68f, ref z);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 start = anchor - cam;
        Vector2 dir = currentAngle.ToRotationVector2();
        Vector2 end = start + dir * length;
        float t = Main.GlobalTimeWrappedHourly;

        float appear = Unit(age / 12f) * (1f - Unit((age - telegraph - activeDuration) / (float)Math.Max(1, dissolveDuration)));
        // Layer 1 & 4: Spinning Maritime Astrolabe magic seal + Opaque Baroque Hardware (Bronze Cage OR Hinged Bone Shutters)!
        AbyssalCinema.QueueCard("Ossuary/Astrolabe", start, new Vector2(beamWidth * 2.15f * appear), t * (sweepArc >= 0 ? 1.1f : -1.1f), Palette.Body, 0.76f * appear, false);

        if (Kind == OssuaryBeamKind.HangingLantern)
        {
            // Ornate Baroque Bronze Hanging Lantern (AlphaBlend opaque silhouette + glowing inner Fresnel core!)
            AbyssalCinema.QueueAlphaCard("Ossuary/LanternCage", start, new Vector2(96f, 162f) * appear, 0f, Color.White, appear, false);
            AbyssalCinema.QueueCard("Ossuary/Flare", start, new Vector2(118f + 22f * Sin(t * 9f)) * appear, t * 0.6f, Palette.Core, 0.92f * appear, true);
        }
        else
        {
            // Hinged Baroque Bone Shutters opening wide around the blazing Fresnel lens with firing recoil!
            float openProg = age < telegraph ? 0.35f + 0.55f * EaseInOutQuint(age / (float)telegraph) : 1.0f;
            float recoil = age >= telegraph ? Exp(-(age - telegraph) * 0.22f) * 14f : 0f;
            float spread = 0.28f + 0.38f * openProg;
            Vector2 jawOrigin = start - dir * (16f + recoil);
            Vector2 perp = new(-dir.Y, dir.X);
            AbyssalCinema.QueueAlphaCard("Ossuary/ShutterJaw", jawOrigin + perp * (26f * openProg) + dir * 28f, new Vector2(138f, 48f) * appear, currentAngle + spread, Color.White, appear, true);
            AbyssalCinema.QueueAlphaCard("Ossuary/ShutterJaw", jawOrigin - perp * (26f * openProg) + dir * 28f, new Vector2(138f, 48f) * appear, currentAngle - spread, Color.White, appear, true, SpriteEffects.FlipVertically);
            AbyssalCinema.QueueCard("Ossuary/Flare", start, new Vector2((140f + 95f * Exp(-Abs(age - telegraph) * 0.25f)) * appear), t * 0.5f, Palette.Core, 0.95f * appear, true);
        }

        if (age < telegraph)
        {
            float p = age / (float)telegraph;
            AbyssalCinema.DrawTelegraphLine(start, end, p, beamWidth * 0.92f, Palette);
        }
        else if (age < telegraph + activeDuration)
        {
            int liveAge = age - telegraph;
            float punch = liveAge < 6 ? 1.24f - 0.04f * liveAge : 1.0f;
            float w = beamWidth * punch * (1f + 0.05f * Sin(t * 32f));
            AbyssalCinema.DrawHDRBeam(start, end, w, Palette, 1.0f, t * 2.8f, 0f, true);
        }
        else
        {
            float d = Unit((age - telegraph - activeDuration) / (float)Math.Max(1, dissolveDuration));
            AbyssalCinema.DrawHDRBeam(start, end, beamWidth * (1f - 0.65f * d), Palette, 1f - d, t * 2.0f, d, false);
        }
        return false;
    }
}

/// <summary>
/// 4-Layer Sky-Piercing Molten Reef Pillar for Boss 18 (COMPLETELY replaces the old blurry fog Wake!).
/// Layer 1: Solid incandescent 72px vertical plasma column + bright ground impact core
/// Layer 2: Dual-panner upward rushing molten plasma (DrawHDRBeam vertical)
/// Layer 3: 36+ erupting speed-stretched incandescent spark needles shooting skyward with gravity
/// Layer 4: Foreshortened spinning Maritime Astrolabe lock-on seal + expanding shockwave ring + Flare blast
/// </summary>
public sealed class OssuaryPillar : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int Host => (int)Projectile.ai[0];
    Vector2 groundPos;
    float pillarWidth, pillarHeight;
    int telegraph, activeDuration, fadeDuration, age;
    bool primed, erupted;

    public override string Voice => "Groundburst";
    public override bool Clearable => false;
    public override bool Live => primed && age >= telegraph && age < telegraph + activeDuration;
    public override bool Warning => primed && age < telegraph;
    public override bool? CanDamage() => Live ? null : false;
    public override bool ShouldUpdatePosition() => false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 1600;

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
        Projectile.timeLeft = 240;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 floor, float width, float height, int warn, int active, int fade)
    {
        groundPos = floor;
        pillarWidth = width;
        pillarHeight = height;
        telegraph = Math.Max(18, warn);
        activeDuration = Math.Max(14, active);
        fadeDuration = Math.Max(10, fade);
        age = 0;
        primed = true;
        Projectile.Center = floor - new Vector2(0f, height * 0.45f);
        Projectile.timeLeft = telegraph + activeDuration + fadeDuration + 4;
        Projectile.netUpdate = true;
    }

    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(primed);
        if (!primed) return;
        w.WriteVector2(groundPos);
        w.Write(pillarWidth);
        w.Write(pillarHeight);
        w.Write((short)telegraph);
        w.Write((short)activeDuration);
        w.Write((short)fadeDuration);
        w.Write((short)age);
    }

    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (!r.ReadBoolean()) return;
        groundPos = r.ReadVector2();
        pillarWidth = r.ReadSingle();
        pillarHeight = r.ReadSingle();
        telegraph = r.ReadInt16();
        activeDuration = r.ReadInt16();
        fadeDuration = r.ReadInt16();
        age = r.ReadInt16();
        primed = true;
    }

    public override void AI()
    {
        if (!primed) { Projectile.Kill(); return; }
        if (age < telegraph && age % 4 == 0)
        {
            AbyssalCinema.BurstNeedles(Projectile.identity + age * 13, groundPos + new Vector2(((age * 37) % 60) - 30, 0f), new Vector2(0f, -6.5f), AbyssalCinema.SolarGold, 2, 2.6f, 16, 11f, -0.04f);
        }
        else if (age >= telegraph && age < telegraph + activeDuration)
        {
            if (!erupted)
            {
                erupted = true;
                AbyssalCinema.SpawnShockwave(groundPos, 18f, 210f, 22, AbyssalCinema.SolarGold, true);
                AbyssalCinema.SpawnFlare(groundPos, 240f, 0f, 18, AbyssalCinema.SolarGold);
                // MASSIVE crisp particle eruption shooting skyward and arcing out with gravity!
                AbyssalCinema.BurstNeedles(Projectile.identity * 43, groundPos - new Vector2(0f, 12f), new Vector2(0f, -16.5f), AbyssalCinema.SolarGold, 30, 11.5f, 34, 19f, 0.28f);
                AbyssalCinema.BurstNeedles(Projectile.identity * 71, groundPos - new Vector2(0f, 18f), new Vector2(0f, -11.0f), AbyssalCinema.AbyssalAzure, 14, 9.5f, 28, 16f, 0.22f);
                if (!Main.dedServ) SoundEngine.PlaySound(SoundID.Item74 with { Volume = 0.55f, Pitch = -0.1f }, groundPos);
            }
            else if (age % 2 == 0)
            {
                float h = ((age * 173 + Projectile.identity * 59) % (int)pillarHeight);
                AbyssalCinema.BurstNeedles(age * 41 + Projectile.identity, groundPos - new Vector2(0f, h), new Vector2(0f, -12f), AbyssalCinema.SolarGold, 3, 6.2f, 24, 15f, 0.14f);
            }
            if (!Main.dedServ) Lighting.AddLight(groundPos - new Vector2(0f, 140f), AbyssalCinema.SolarGold.Body.ToVector3() * 1.1f);
        }
        age++;
        if (age >= telegraph + activeDuration + fadeDuration) Projectile.Kill();
    }

    public bool Threatens(Rectangle box, int leadTicks = 0)
    {
        if (!primed) return false;
        int simAge = age + leadTicks;
        if (simAge < 0 || simAge >= telegraph + activeDuration) return false;
        float z = 0f;
        return Collision.CheckAABBvLineCollision(box.TopLeft(), box.Size(), groundPos, groundPos - new Vector2(0f, pillarHeight), pillarWidth * 0.78f, ref z);
    }

    public override bool? Colliding(Rectangle projHitbox, Rectangle targetHitbox)
    {
        if (!Live) return false;
        float z = 0f;
        return Collision.CheckAABBvLineCollision(targetHitbox.TopLeft(), targetHitbox.Size(), groundPos, groundPos - new Vector2(0f, pillarHeight), pillarWidth * 0.72f, ref z);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        if (!primed) return false;
        Vector2 cam = Main.screenPosition;
        Vector2 basePt = groundPos - cam;
        Vector2 topPt = basePt - new Vector2(0f, pillarHeight);
        float t = Main.GlobalTimeWrappedHourly;

        if (age < telegraph)
        {
            float p = age / (float)telegraph;
            // Clean non-overlapping flat foreshortened Maritime Astrolabe seal on the bridge floor!
            float r = pillarWidth * (1.85f - 0.35f * EaseOutExpo(p));
            AbyssalCinema.QueueCard("Ossuary/Astrolabe", basePt, new Vector2(r, r * 0.34f), 0f, AbyssalCinema.SolarGold.Body, (0.48f + 0.45f * p), true);
            AbyssalCinema.QueueCard("Ossuary/Flare", basePt, new Vector2(88f + 56f * p, 36f + 18f * p), 0f, AbyssalCinema.SolarGold.Core, 0.48f + 0.48f * p, true);
            // Crisp vertical converging silk lane (drawOriginSeal: false so adjacent pillars never form overlapping giant white wheels!)
            AbyssalCinema.DrawTelegraphLine(basePt, topPt, p, pillarWidth * 0.78f, AbyssalCinema.SolarGold, false);
        }
        else
        {
            bool fading = age >= telegraph + activeDuration;
            float fade = fading ? 1f - Unit((age - telegraph - activeDuration) / (float)Math.Max(1, fadeDuration)) : 1f;
            int liveAge = age - telegraph;
            float grow = EaseOutExpo(Unit((liveAge + 1) / 5f));
            float w = pillarWidth * (liveAge < 5 ? 1.28f - 0.05f * liveAge : 1.0f) * (0.35f + 0.65f * fade);
            Vector2 curTop = basePt - new Vector2(0f, pillarHeight * grow);
            AbyssalCinema.DrawHDRBeam(basePt, curTop, w, AbyssalCinema.SolarGold, fade, t * 3.6f, 1f - fade, false);
            AbyssalCinema.QueueCard("Ossuary/Astrolabe", basePt, new Vector2(pillarWidth * 2.0f, pillarWidth * 0.56f), 0f, AbyssalCinema.AbyssalAzure.Body, 0.82f * fade, true);
            AbyssalCinema.QueueCard("Ossuary/Flare", basePt, new Vector2(210f * fade, 118f * fade), 0f, AbyssalCinema.SolarGold.Core, 0.96f * fade, true);
        }
        return false;
    }
}

/// <summary>
/// 100% Dynamic Multi-Layer GPU Crescent Slash for Boss 18 (ZERO static finished-PNG translation!):
/// - Dynamic curved molten-gold blade GPU Mesh + white-hot specular cutting rim
/// - Directional UV-scrolling & distorted cyan energy flow field + aerodynamic peeling wake
/// - Independent short-lifecycle branching golden & cyan micro-lightning arcs
/// - Directional golden rim sparks + cyan belly peeling embers + non-linear apex optical glint
/// </summary>
public sealed class OssuaryCrescent : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int age;
    float scaleSize;
    readonly Vector2[] trail = new Vector2[10];
    int trailLen;

    public override string Voice => "Crescent";
    public override bool Clearable => false;
    public override bool Live => true;
    public override bool Warning => false;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 520;

    public override void SetDefaults()
    {
        Projectile.width = 64;
        Projectile.height = 64;
        Projectile.hostile = true;
        Projectile.friendly = false;
        Projectile.tileCollide = false;
        Projectile.ignoreWater = true;
        Projectile.penetrate = -1;
        Projectile.aiStyle = -1;
        Projectile.timeLeft = 135;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 start, Vector2 vel, float size = 245f)
    {
        Projectile.Center = start;
        Projectile.velocity = vel;
        Projectile.ai[0] = size;
        scaleSize = size;
        Projectile.netUpdate = true;
    }

    public override void AI()
    {
        scaleSize = Projectile.ai[0] > 40f ? Projectile.ai[0] : 240f;
        age++;
        float spd = Projectile.velocity.Length();
        if (spd > 0.1f && spd < 25f) Projectile.velocity *= 1.022f;
        Projectile.rotation = Projectile.velocity.ToRotation();

        if (trailLen < trail.Length) trailLen++;
        for (int i = trailLen - 1; i > 0; i--) trail[i] = trail[i - 1];
        trail[0] = Projectile.Center;

        Vector2 dir = Projectile.velocity.SafeNormalize(Vector2.UnitX);
        Vector2 perp = new(-dir.Y, dir.X);
        float r = scaleSize * 0.56f;
        Vector2 pivot = Projectile.Center - dir * (r * 0.44f);

        // Layer 5A: Directional Golden Spark Emitters tearing off the curved blade rim & both razor horn tips!
        if (age % 2 == 0)
        {
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 horn = pivot + (Projectile.rotation + s * 1.15f).ToRotationVector2() * r;
                AbyssalCinema.BurstNeedles(Projectile.identity + age * 29 + s * 13, horn, -dir * 5.8f + perp * (s * 3.2f),
                    AbyssalCinema.SolarGold, 3, 5.4f, 22, 16f, 0.05f);
            }
            // Layer 5B: Outer Cyan Energy Peeling / Fracturing Embers shedding backward off the turbulent belly!
            float uRand = (((age * 73 + Projectile.identity * 41) % 100) / 100f - 0.5f) * 1.85f;
            Vector2 bellyPt = pivot + (Projectile.rotation + uRand).ToRotationVector2() * (r * 0.72f) - dir * (r * 0.15f);
            AbyssalCinema.BurstNeedles(Projectile.identity * 19 + age * 37, bellyPt, -dir * 6.8f,
                AbyssalCinema.AbyssalAzure, 4, 4.6f, 20, 14f, 0.04f);
        }
        if (!Main.dedServ) Lighting.AddLight(Projectile.Center, AbyssalCinema.SolarGold.Body.ToVector3() * 0.90f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 cam = Main.screenPosition;
        Vector2 p = Projectile.Center - cam;
        float alpha = Unit(age / 5f) * Unit(Projectile.timeLeft / 18f);
        float rot = Projectile.rotation;
        Vector2 dir = rot.ToRotationVector2();
        Vector2 perp = new(-dir.Y, dir.X);
        float r = scaleSize * 0.56f;
        float pulse = Exp(-age * 0.18f);
        Vector2 pivot = p - dir * (r * 0.44f);

        // Layer 1 + 2 + 3: True 5-pass dynamic GPU curved Crescent Blade + UV-scrolling cyan flow field + peeling turbulent wake!
        AbyssalCinema.QueueCrescentMesh(p, r, rot, alpha, Projectile.identity + age * 0.01f, pulse, 2.46f);

        // Layer 4: Independent short-lifecycle branching Golden & Cyan Micro-Lightning Arcs crackling along the blade & belly!
        int arcStep = age / 3;
        for (int k = 0; k < 4; k++)
        {
            int seed = Projectile.identity * 131 + arcStep * 53 + k * 97;
            // Staggered independent flicker curve so each bolt snaps in and dies independently
            float lifeU = ((age + k * 2) % 6) / 6f;
            float arcAlpha = alpha * Sin(PI * lifeU);
            if (arcAlpha < 0.08f) continue;

            if (k < 2)
            {
                // Fine golden micro-lightning racing along the upper/lower curved blade edge
                float side = k == 0 ? 1f : -1f;
                float a0 = rot + side * (0.12f + ((seed * 17) & 31) / 31f * 0.35f);
                float a1 = rot + side * (0.72f + ((seed * 29) & 31) / 31f * 0.42f);
                Vector2 s0 = pivot + a0.ToRotationVector2() * (r * 0.98f);
                Vector2 s1 = pivot + a1.ToRotationVector2() * (r * 0.94f);
                AbyssalCinema.QueueLightningArc(s0, s1, 3.2f, 11f, AbyssalCinema.SolarGold.Body, arcAlpha * 0.92f, seed);
                // Secondary branch forking backward into the cyan energy wake!
                Vector2 mid = (s0 + s1) * 0.5f;
                Vector2 forkEnd = mid - dir * (r * 0.32f) + perp * (side * r * 0.14f);
                AbyssalCinema.QueueLightningArc(mid, forkEnd, 2.0f, 8f, AbyssalCinema.SolarGold.Core, arcAlpha * 0.72f, seed + 7);
            }
            else
            {
                // Electric cyan plasma lightning snapping across the inner turbulent flow field!
                float a0 = rot + ((k == 2 ? -0.45f : 0.15f) + ((seed * 23) & 31) / 31f * 0.30f);
                float a1 = rot + ((k == 2 ? 0.25f : 0.85f) + ((seed * 37) & 31) / 31f * 0.25f);
                Vector2 s0 = pivot + a0.ToRotationVector2() * (r * 0.86f);
                Vector2 s1 = pivot + a1.ToRotationVector2() * (r * 0.52f) - dir * (r * 0.20f);
                AbyssalCinema.QueueLightningArc(s0, s1, 2.8f, 14f, new Color(96, 245, 255), arcAlpha * 0.86f, seed);
            }
        }

        // Layer 5: Twin razor-thin delicate silk horn-tip trails (ONLY from the two needle tips — ZERO flat center butt!)
        if (trailLen >= 3)
        {
            Span<Vector2> topTip = stackalloc Vector2[trailLen];
            Span<Vector2> botTip = stackalloc Vector2[trailLen];
            Vector2 topOff = (rot + 1.21f).ToRotationVector2() * r - dir * (r * 0.44f);
            Vector2 botOff = (rot - 1.21f).ToRotationVector2() * r - dir * (r * 0.44f);
            for (int i = 0; i < trailLen; i++)
            {
                float u = i / (float)(trailLen - 1);
                Vector2 tp = trail[i] - cam;
                topTip[i] = tp + topOff * (1f - 0.18f * u);
                botTip[i] = tp + botOff * (1f - 0.18f * u);
            }
            AbyssalCinema.DrawSilkStrand(topTip, 5.5f, AbyssalCinema.SolarGold, alpha * 0.68f, false);
            AbyssalCinema.DrawSilkStrand(botTip, 5.5f, AbyssalCinema.AbyssalAzure, alpha * 0.68f, false);
        }

        // Layer 6: Non-linear transient sharp specular apex glint + local soft optical glow!
        Vector2 apex = pivot + dir * r;
        float glintCurve = 0.72f + 0.58f * pulse + 0.24f * Pow(Abs(Sin(Main.GlobalTimeWrappedHourly * 14f + Projectile.identity)), 3f);
        AbyssalCinema.QueueCard("VFX/SoftGlow", apex, new Vector2(r * 0.95f * glintCurve), 0f, AbyssalCinema.SolarGold.Edge, alpha * 0.42f, true);
        AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", apex, new Vector2(r * 1.45f * glintCurve, r * 0.48f * glintCurve), rot + PI * 0.5f, AbyssalCinema.SolarGold.Core, alpha * 0.94f, true);
        AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", apex, new Vector2(r * 0.92f * glintCurve, r * 0.34f * glintCurve), rot, Color.White, alpha * 0.92f, true);
        return false;
    }
}

/// <summary>
/// 100% Dynamic Multi-Layer GPU Conical Abyssal Spear for Boss 18 (ZERO static finished-PNG translation!):
/// - Dynamic barbed lance GPU Mesh with dual-panner UV-scrolling plasma core + white-hot needle spine
/// - Twin counter-rotating 3D helical gold & cyan energy ribbons spiralling down the shaft
/// - Independent crackling electric micro-arc + transient tip optical glint + shedding spark needles
/// </summary>
public sealed class OssuarySpear : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int age;
    float curveRate;
    readonly Vector2[] trail = new Vector2[12];
    int trailLen;

    public override string Voice => "Shoal";
    public override bool Clearable => true;
    public override bool Live => age >= 6;
    public override bool Warning => age < 6;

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
        Projectile.timeLeft = 170;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 start, Vector2 vel, float curve = 0f)
    {
        Projectile.Center = start;
        Projectile.velocity = vel;
        Projectile.ai[0] = curve;
        curveRate = curve;
        Projectile.netUpdate = true;
    }

    public override void AI()
    {
        curveRate = Projectile.ai[0];
        age++;
        if (age <= 48 && Abs(curveRate) > 0.0001f)
            Projectile.velocity = Projectile.velocity.RotatedBy(curveRate * (1f - age / 54f));
        float spd = Projectile.velocity.Length();
        if (spd > 0.1f && spd < 21f) Projectile.velocity *= 1.015f;
        Projectile.rotation = Projectile.velocity.ToRotation();

        if (trailLen < trail.Length) trailLen++;
        for (int i = trailLen - 1; i > 0; i--) trail[i] = trail[i - 1];
        trail[0] = Projectile.Center;

        if (age == 1)
            AbyssalCinema.BurstNeedles(Projectile.identity * 17, Projectile.Center, Projectile.velocity * 0.25f, AbyssalCinema.AbyssalAzure, 6, 5.2f, 18, 12f, 0.02f);
        else if (age % 3 == 0)
            AbyssalCinema.BurstNeedles(Projectile.identity + age * 19, Projectile.Center, -Projectile.velocity * 0.22f,
                (age % 6 == 0) ? AbyssalCinema.SolarGold : AbyssalCinema.AbyssalAzure, 2, 3.2f, 16, 11f, 0.02f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 cam = Main.screenPosition;
        Vector2 p = Projectile.Center - cam;
        float alpha = Unit(age / 5f) * Unit(Projectile.timeLeft / 18f);
        float rot = Projectile.rotation;
        Vector2 dir = rot.ToRotationVector2();
        Vector2 perp = new(-dir.Y, dir.X);

        // Layer 1: Sleek flowing spectral-cyan plasma tail
        if (trailLen >= 3)
        {
            Span<Vector2> pts = stackalloc Vector2[trailLen];
            for (int i = 0; i < trailLen; i++) pts[i] = trail[i] - cam;
            AbyssalCinema.DrawSilkStrand(pts, 14f, AbyssalCinema.AbyssalAzure, alpha * 0.62f, false);
        }

        // Layer 2 + 3: True 4-pass dynamic GPU Conical Lance Mesh + Dual-Panner flowing plasma + Twin 3D helical gold/cyan strands!
        AbyssalCinema.QueueSpearMesh(p, 178f, 34f, rot, alpha, Projectile.identity);

        // Layer 4: Independent crackling micro-lightning arc snapping from barbed shoulder to spear tip!
        int arcStep = age / 3;
        float flicker = Sin(PI * ((age % 5) / 5f));
        if (flicker > 0.15f)
        {
            float side = ((arcStep + Projectile.identity) & 1) == 0 ? 1f : -1f;
            Vector2 shoulder = p - dir * 10f + perp * (side * 14f);
            Vector2 tip = p + dir * 48f;
            AbyssalCinema.QueueLightningArc(shoulder, tip, 2.2f, 7.5f, new Color(130, 248, 255), alpha * flicker * 0.88f, Projectile.identity * 47 + arcStep * 19);
        }

        // Layer 5: Sharp non-linear transient spearhead optical glint!
        float tipPulse = 0.80f + 0.45f * Exp(-age * 0.20f) + 0.18f * Sin(Main.GlobalTimeWrappedHourly * 18f + Projectile.identity);
        AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", p + dir * 40f, new Vector2(68f * tipPulse, 22f * tipPulse), rot, AbyssalCinema.AbyssalAzure.Core, alpha * 0.92f, true);
        AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", p + dir * 24f, new Vector2(36f * tipPulse, 14f * tipPulse), rot + PI * 0.5f, AbyssalCinema.SolarGold.Core, alpha * 0.78f, true);
        return false;
    }
}

/// <summary>
/// 4-Layer Fuxi-Grade Golden Star-Comet for Boss 18 (radiant Ossuary/Flare starburst + silky ribbon + shedding spark needles!).
/// </summary>
public sealed class OssuaryComet : CantataNote
{
    public override string Texture => "Aftertides/Assets/FX/Seed";

    int age;
    readonly Vector2[] trail = new Vector2[14];
    int trailLen;

    public override string Voice => "Coal";
    public override bool Clearable => true;
    public override bool Live => age >= 8;
    public override bool Warning => age < 8;

    public override void SetStaticDefaults() => ProjectileID.Sets.DrawScreenCheckFluff[Type] = 360;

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
        Projectile.timeLeft = 165;
        Projectile.netImportant = true;
    }

    internal void Prime(Vector2 start, Vector2 vel)
    {
        Projectile.Center = start;
        Projectile.velocity = vel;
        Projectile.netUpdate = true;
    }

    public override void AI()
    {
        age++;
        float spd = Projectile.velocity.Length();
        if (spd > 0.1f && spd < 22f) Projectile.velocity *= 1.016f;
        Projectile.rotation = Projectile.velocity.ToRotation();

        if (trailLen < trail.Length) trailLen++;
        for (int i = trailLen - 1; i > 0; i--) trail[i] = trail[i - 1];
        trail[0] = Projectile.Center;

        if (age % 5 == 0)
            AbyssalCinema.BurstNeedles(Projectile.identity + age * 23, Projectile.Center, -Projectile.velocity * 0.18f, AbyssalCinema.SolarGold, 1, 2.8f, 16, 9f, 0.05f);
    }

    public override bool PreDraw(ref Color lightColor)
    {
        Vector2 cam = Main.screenPosition;
        Vector2 p = Projectile.Center - cam;
        float alpha = Unit(age / 6f) * Unit(Projectile.timeLeft / 18f);
        float t = Main.GlobalTimeWrappedHourly;

        // Layer 2: Silky flowing golden comet tail
        if (trailLen >= 3)
        {
            Span<Vector2> pts = stackalloc Vector2[trailLen];
            for (int i = 0; i < trailLen; i++) pts[i] = trail[i] - cam;
            AbyssalCinema.DrawSilkStrand(pts, 20f, AbyssalCinema.SolarGold, alpha * 0.85f, false);
        }
        // Layer 1 & 4: Blazing Fresnel Star-Comet head (user's Flare_Iris.png + hot white star core!)
        AbyssalCinema.QueueCard("Ossuary/Flare", p, new Vector2(82f, 82f), t * 2.4f + Projectile.identity, AbyssalCinema.SolarGold.Core, alpha * 0.96f, true);
        AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", p, new Vector2(54f, 24f), Projectile.rotation, Color.White, alpha * 0.95f, true);
        return false;
    }
}
