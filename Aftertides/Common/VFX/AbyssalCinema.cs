using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics;
using Terraria.Graphics.CameraModifiers;
using Terraria.ModLoader;
using Terraria.UI;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

/// <summary>
/// Silky, ultra-clean Additive HDR VFX Engine & Cinematic Director.
/// Draws crisp unshredded textures with smooth soft radial blooms, flowing golden/azure silk energy wisps,
/// twinkling 4-point star glints, and zero muddy dark-noise clutter.
/// </summary>
internal static class AbyssalCinema
{
    // Refined luminous palettes (Edge = rich ambient bloom, Body = primary radiant hue, Core = soft warm incandescent highlight).
    internal static readonly Spectrum AbyssalAzure = new(new Color(28, 128, 255), new Color(84, 212, 255), new Color(235, 252, 255));
    internal static readonly Spectrum SolarGold = new(new Color(224, 132, 32), new Color(255, 204, 92), new Color(255, 252, 232));
    internal static readonly Spectrum CelestialPearl = new(new Color(74, 148, 255), new Color(160, 224, 255), new Color(255, 255, 255));
    internal static readonly Spectrum CrimsonToll = new(new Color(210, 56, 108), new Color(255, 118, 152), new Color(255, 240, 234));
    internal static readonly Spectrum VoidRift = new(new Color(108, 72, 240), new Color(168, 142, 255), new Color(245, 248, 255));
    internal static readonly Spectrum DawnGold = new(new Color(235, 152, 54), new Color(255, 218, 128), new Color(255, 254, 242));
    internal static readonly Spectrum BurningAmber = new(new Color(216, 68, 22), new Color(255, 138, 48), new Color(255, 248, 212));

    // Dedicated clean Additive sprite draw queue (flushed smoothly in TidalRenderer, zero black-mud shader corruption!).
    struct GlowCard
    {
        public string Tex;
        public Vector2 Pos, Scale;
        public float Rot;
        public Color Tint;
        public SpriteEffects Fx;
        public bool Front;
    }

    struct FlowingBeam
    {
        public Vector2 Start, End;
        public float Width, Alpha, Scroll;
        public Spectrum Palette;
    }

    struct DynamicCrescent
    {
        public Vector2 Center;
        public float Radius, Angle, ArcSpan, Alpha, Seed, Pulse;
    }

    struct DynamicSpear
    {
        public Vector2 Center;
        public float Length, Width, Angle, Alpha, Seed;
    }

    struct LightningArc
    {
        public Vector2 Start, End;
        public float Width, Jaggedness, Alpha;
        public int Seed;
        public Color Tint;
    }

    struct CurvedBeamEntry
    {
        public int Offset, Count;
        public float Width, Alpha, ScrollSpeed;
        public Spectrum Palette;
        public bool TaperEnds;
    }

    struct DiamondNeedleEntry
    {
        public Vector2 Center;
        public float Length, Width, Angle, Alpha, LockFlash, Seed;
        public Spectrum Palette;
    }

    struct HookFeatherEntry
    {
        public Vector2 Center;
        public float Length, Width, Angle, CurlSign, Alpha, Seed;
        public Spectrum Palette;
    }

    struct ShockPulse { public Vector2 Pos; public float StartR, EndR; public int Age, Life; public Spectrum Palette; public bool DoubleRing; }
    struct SlashBurst { public Vector2 Pos; public float Radius, Angle; public int Age, Life; public Spectrum Palette; public bool Flip; }
    struct FlareBurst { public Vector2 Pos; public float Size, Angle; public int Age, Life; public Spectrum Palette; }
    struct MoteParticle { public Vector2 Pos, Vel; public float Size, Rot, Gravity; public int Age, Life; public Color Tint; public byte Kind; }

    static readonly GlowCard[] cards = new GlowCard[4096];
    static int cardCount;
    static readonly GlowCard[] alphaCards = new GlowCard[512];
    static int alphaCardCount;
    static readonly FlowingBeam[] beams = new FlowingBeam[128];
    static int beamCount;
    static readonly DynamicCrescent[] crescents = new DynamicCrescent[64];
    static int crescentCount;
    static readonly DynamicSpear[] spears = new DynamicSpear[192];
    static int spearCount;
    static readonly LightningArc[] lightningArcs = new LightningArc[256];
    static int lightningCount;
    static readonly CurvedBeamEntry[] curvedBeams = new CurvedBeamEntry[128];
    static int curvedBeamCount;
    static readonly Vector2[] curvedBeamPts = new Vector2[4096];
    static int curvedBeamPtCount;
    static readonly DiamondNeedleEntry[] diamondNeedles = new DiamondNeedleEntry[256];
    static int diamondNeedleCount;
    static readonly HookFeatherEntry[] hookFeathers = new HookFeatherEntry[256];
    static int hookFeatherCount;
    static readonly VertexPositionColorTexture[] beamVerts = new VertexPositionColorTexture[128];
    static BasicEffect beamEffect;

    static readonly ShockPulse[] shocks = new ShockPulse[40];
    static readonly SlashBurst[] slashes = new SlashBurst[40];
    static readonly FlareBurst[] flares = new FlareBurst[64];
    static readonly MoteParticle[] motes = new MoteParticle[1024];
    static int moteCursor;

    internal static float DimTarget, DimCurrent;
    internal static float FlashAlpha;
    internal static Color FlashColor;
    internal static int ImpactFrames;
    internal static bool ImpactGoldMode;
    internal static float ZoomKick, ZoomVel;

    internal static void Reset()
    {
        cardCount = 0;
        alphaCardCount = 0;
        beamCount = 0;
        crescentCount = 0;
        spearCount = 0;
        lightningCount = 0;
        curvedBeamCount = 0;
        curvedBeamPtCount = 0;
        diamondNeedleCount = 0;
        hookFeatherCount = 0;
        Array.Clear(shocks);
        Array.Clear(slashes);
        Array.Clear(flares);
        Array.Clear(motes);
        DimTarget = DimCurrent = FlashAlpha = ZoomKick = ZoomVel = 0f;
        ImpactFrames = 0;
    }

    internal static void Dispose()
    {
        beamEffect?.Dispose();
        beamEffect = null;
    }

    internal static void RequestDim(float strength) => DimTarget = Max(DimTarget, Math.Clamp(strength, 0f, 0.45f));

    internal static void TriggerFlash(float alpha, Color tint)
    {
        if (!SurgeFragments.Observe || Glass.Quiet) return;
        if (alpha > FlashAlpha) { FlashAlpha = Math.Clamp(alpha, 0f, 0.55f); FlashColor = tint; }
    }

    internal static void TriggerImpactFrame(int ticks = 2, bool goldContrast = true)
    {
        if (!SurgeFragments.Observe || Glass.Quiet || Glass.Flash < 0.5f) return;
        ImpactFrames = Math.Max(ImpactFrames, Math.Clamp(ticks, 1, 2));
        ImpactGoldMode = goldContrast;
    }

    internal static void TriggerZoomPulse(float amount)
    {
        if (!SurgeFragments.Observe || Glass.Quiet) return;
        ZoomKick = Math.Clamp(ZoomKick + amount, -0.03f, 0.055f);
    }

    internal static void Punch(Vector2 worldPos, Vector2 dir, float strength, int frames = 10, float distance = 1800f)
    {
        if (Main.dedServ || Main.gameMenu || Glass.Quiet) return;
        Vector2 unit = dir.LengthSquared() > 0.001f ? Vector2.Normalize(dir) : -Vector2.UnitY;
        Main.instance?.CameraModifiers?.Add(new PunchCameraModifier(worldPos, unit, strength, 6.2f, frames, distance, "Aftertides.AbyssalCinema"));
    }

    static Color AddColor(Color c, float alpha)
    {
        float a = Math.Clamp(alpha, 0f, 1f);
        return new Color(c.R, c.G, c.B, (byte)(a * 255f));
    }

    internal static void QueueCard(string tex, Vector2 screenPos, Vector2 pixelSize, float rot, Color tint, float alpha, bool front = true, SpriteEffects fx = SpriteEffects.None)
    {
        if (cardCount >= cards.Length || alpha <= 0.004f || pixelSize.X <= 0.5f || pixelSize.Y <= 0.5f) return;
        if (!TideFX.InRange(screenPos, Max(pixelSize.X, pixelSize.Y) * 0.7f)) return;
        var map = Ink.Art(tex);
        if (map == null || map.Width <= 0 || map.Height <= 0) return;
        cards[cardCount++] = new GlowCard
        {
            Tex = tex,
            Pos = screenPos,
            Scale = new Vector2(pixelSize.X / map.Width, pixelSize.Y / map.Height),
            Rot = rot,
            Tint = AddColor(tint, alpha),
            Fx = fx,
            Front = front
        };
    }

    internal static void QueueAlphaCard(string tex, Vector2 screenPos, Vector2 pixelSize, float rot, Color tint, float alpha, bool front = false, SpriteEffects fx = SpriteEffects.None)
    {
        if (alphaCardCount >= alphaCards.Length || alpha <= 0.004f || pixelSize.X <= 0.5f || pixelSize.Y <= 0.5f) return;
        if (!TideFX.InRange(screenPos, Max(pixelSize.X, pixelSize.Y) * 0.7f)) return;
        var map = Ink.Art(tex);
        if (map == null || map.Width <= 0 || map.Height <= 0) return;
        alphaCards[alphaCardCount++] = new GlowCard
        {
            Tex = tex,
            Pos = screenPos,
            Scale = new Vector2(pixelSize.X / map.Width, pixelSize.Y / map.Height),
            Rot = rot,
            Tint = AddColor(tint, alpha),
            Fx = fx,
            Front = front
        };
    }

    internal static void SpawnShockwave(Vector2 worldPos, float startR, float endR, int life, Spectrum palette, bool doubleRing = false)
    {
        if (!SurgeFragments.Observe) return;
        for (int i = 0; i < shocks.Length; i++)
        {
            if (shocks[i].Life <= 0)
            {
                shocks[i] = new ShockPulse { Pos = worldPos, StartR = startR, EndR = endR, Age = 0, Life = Math.Max(8, life), Palette = palette, DoubleRing = doubleRing };
                return;
            }
        }
    }

    internal static void SpawnSlash(Vector2 worldPos, float radius, float angle, int life, Spectrum palette, bool flip = false)
    {
        if (!SurgeFragments.Observe) return;
        for (int i = 0; i < slashes.Length; i++)
        {
            if (slashes[i].Life <= 0)
            {
                slashes[i] = new SlashBurst { Pos = worldPos, Radius = radius, Angle = angle, Age = 0, Life = Math.Max(10, life), Palette = palette, Flip = flip };
                return;
            }
        }
    }

    internal static void SpawnFlare(Vector2 worldPos, float size, float angle, int life, Spectrum palette)
    {
        if (!SurgeFragments.Observe) return;
        for (int i = 0; i < flares.Length; i++)
        {
            if (flares[i].Life <= 0)
            {
                flares[i] = new FlareBurst { Pos = worldPos, Size = size, Angle = angle, Age = 0, Life = Math.Max(8, life), Palette = palette };
                return;
            }
        }
    }

    internal static void BurstSparks(int seed, Vector2 worldPos, Vector2 biasDir, Spectrum palette, int count, float speed, int life = 26, float size = 14f)
    {
        if (!SurgeFragments.Observe) return;
        uint s = unchecked((uint)seed * 0x9e3779b9u + 1u);
        for (int i = 0; i < count; i++)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            float a = (s & 0xFFFF) / 65536f * Tau;
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            float spd = speed * (0.35f + 0.65f * ((s & 0xFFFF) / 65536f));
            bool star = (i % 3) == 0;
            motes[moteCursor] = new MoteParticle
            {
                Pos = worldPos,
                Vel = biasDir + new Vector2(Cos(a), Sin(a)) * spd,
                Size = star ? size * 2.4f : size * 1.1f,
                Rot = a,
                Gravity = -0.035f,
                Age = 0,
                Life = Math.Max(10, life + (i % 7) - 3),
                Tint = star ? palette.Core : palette.Body,
                Kind = star ? (byte)1 : (byte)0
            };
            moteCursor = (moteCursor + 1) % motes.Length;
        }
    }

    /// <summary>Emits crisp, high-density UE5 Niagara-style speed-stretched spark needles & twinkling starlight motes.</summary>
    internal static void BurstNeedles(int seed, Vector2 worldPos, Vector2 biasDir, Spectrum palette, int count, float speed, int life = 24, float size = 14f, float gravity = 0.14f)
    {
        if (!SurgeFragments.Observe) return;
        uint s = unchecked((uint)seed * 0x9e3779b9u + 7u);
        for (int i = 0; i < count; i++)
        {
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            float a = (s & 0xFFFF) / 65536f * Tau;
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            float spd = speed * (0.35f + 0.85f * ((s & 0xFFFF) / 65536f));
            byte kind = (i % 4 == 0) ? (byte)1 : (byte)2; // 75% razor-sharp speed-stretched needles, 25% crisp 4-point star sparkles
            motes[moteCursor] = new MoteParticle
            {
                Pos = worldPos,
                Vel = biasDir + new Vector2(Cos(a), Sin(a)) * spd,
                Size = kind == 1 ? size * 1.55f : size * (0.75f + 0.55f * ((i * 37) % 10 / 10f)),
                Rot = a,
                Gravity = gravity,
                Age = 0,
                Life = Math.Max(10, life + (i % 9) - 4),
                Tint = (i % 3 == 0) ? palette.Core : palette.Body,
                Kind = kind
            };
            moteCursor = (moteCursor + 1) % motes.Length;
        }
    }

    internal static void TickDirector()
    {
        if (!SurgeFragments.Observe) return;
        DimCurrent = MathHelper.Lerp(DimCurrent, DimTarget, DimTarget > DimCurrent ? 0.12f : 0.06f);
        DimTarget = 0f;
        if (FlashAlpha > 0f) FlashAlpha = Max(0f, FlashAlpha - 0.055f);
        if (ImpactFrames > 0) ImpactFrames--;

        float accel = -ZoomKick * 0.24f - ZoomVel * 0.52f;
        ZoomVel += accel;
        ZoomKick += ZoomVel;
        if (Abs(ZoomKick) < 0.0004f && Abs(ZoomVel) < 0.0004f) { ZoomKick = ZoomVel = 0f; }

        for (int i = 0; i < shocks.Length; i++)
            if (shocks[i].Life > 0 && ++shocks[i].Age >= shocks[i].Life) shocks[i].Life = 0;
        for (int i = 0; i < slashes.Length; i++)
            if (slashes[i].Life > 0 && ++slashes[i].Age >= slashes[i].Life) slashes[i].Life = 0;
        for (int i = 0; i < flares.Length; i++)
            if (flares[i].Life > 0 && ++flares[i].Age >= flares[i].Life) flares[i].Life = 0;
        for (int i = 0; i < motes.Length; i++)
        {
            if (motes[i].Life <= 0) continue;
            motes[i].Pos += motes[i].Vel;
            motes[i].Vel *= motes[i].Kind == 2 ? 0.955f : 0.94f;
            motes[i].Vel.Y += motes[i].Gravity;
            if (++motes[i].Age >= motes[i].Life) motes[i].Life = 0;
        }
    }

    // ==================== SILKY CLEAN UE5 COMPOSITE PRIMITIVES ====================

    /// <summary>Queues a true UE5 Dual-Panner GPU UV-scrolling flowing plasma laser beam
    /// (3 parallax scrolling plasma layers + travelling shock-pulse ripples + rushing energy rings + muzzle flare!).</summary>
    internal static void DrawHDRBeam(Vector2 startScreen, Vector2 endScreen, float width, Spectrum palette, float alpha, float scroll, float dissolve = 0f, bool muzzleFlare = true)
    {
        if (alpha <= 0.008f || width <= 0.5f) return;
        Vector2 delta = endScreen - startScreen;
        float len = delta.Length();
        if (len < 4f) return;
        float angle = delta.ToRotation();
        float a = alpha * (1f - dissolve);
        Vector2 dir = delta / len;
        Vector2 mid = (startScreen + endScreen) * 0.5f;

        // 1. Wide soft radial outer atmospheric sheath
        QueueCard("VFX/SoftGlow", mid, new Vector2(len * 1.02f, width * 2.45f), angle, palette.Edge, a * 0.36f, false);

        // 2. Queue the 3-layer Dual-Panner GPU UV-scrolling plasma beam mesh!
        if (beamCount < beams.Length)
        {
            beams[beamCount++] = new FlowingBeam
            {
                Start = startScreen,
                End = endScreen,
                Width = width,
                Alpha = a,
                Scroll = scroll,
                Palette = palette
            };
        }

        // 3. High-speed travelling plasma shock-rings & energy surge glints rocketing down the beam!
        if (a > 0.08f && width >= 24f)
        {
            float t = Main.GlobalTimeWrappedHourly;
            int rings = Math.Clamp((int)(len / 340f), 2, 5);
            for (int i = 0; i < rings; i++)
            {
                float u = (i / (float)rings + t * 1.65f) % 1f;
                float env = Sin(PI * u);
                Vector2 rp = startScreen + dir * (len * u);
                // Foreshortened elliptical shockwave collar riding around the plasma shaft!
                QueueCard("VFX/UE5_ShockwaveRing", rp, new Vector2(width * 0.65f, width * (1.75f + 0.35f * env)), angle, palette.Body, a * env * 0.58f, true);
                QueueCard("VFX/UE5_AnamorphicFlare", rp, new Vector2(width * 2.2f, width * 0.85f), angle, palette.Core, a * env * 0.72f, true);
            }
        }

        // 4. Clean cinematic anamorphic lens flare at emitter origin
        if (muzzleFlare && a > 0.05f)
        {
            QueueCard("VFX/SoftGlow", startScreen, new Vector2(width * 2.8f), 0f, palette.Edge, a * 0.44f, true);
            QueueCard("VFX/UE5_AnamorphicFlare", startScreen, new Vector2(width * 4.2f, width * 2.5f), angle, palette.Core, a * 0.94f, true);
        }
    }

    /// <summary>Draws a 100% seamless, painterly curved energy silk ribbon via continuous GPU triangle strips (ZERO jagged polygon kinks!).</summary>
    internal static void DrawSilkStrand(ReadOnlySpan<Vector2> pts, float width, Spectrum palette, float alpha, bool front = true)
    {
        if (pts.Length < 2 || alpha <= 0.008f || width <= 0.4f) return;
        float scroll = Main.GlobalTimeWrappedHourly * 2.8f;
        // Continuous GPU ribbon using smooth SeamlessNoise — subtle edge definition (ink: 0.08f, ZERO black mud!) + lush luminous glow!
        TideFX.Ribbon(pts, width * 1.15f, palette, alpha * 0.92f, scroll, 0f, Sigil.NoiseRibbon, false, 0.08f, 1.30f);
        TideFX.Ribbon(pts, width * 0.45f, new Spectrum(palette.Body, palette.Core, Color.White), alpha * 0.85f, -scroll * 1.3f, 0f, Sigil.NoiseRibbon, false, 0.0f, 1.45f);
    }

    /// <summary>Draws a painterly, calligraphic Solar-Lunar danger telegraph:
    /// flowing NoiseRibbon core + dual willow-leaf bowed outer silk arcs converging cleanly inward
    /// + ornate CompassVane crest spearhead + emitter Astrolabe seal + pre-fire snap glint!</summary>
    internal static void DrawTelegraphLine(Vector2 startScreen, Vector2 endScreen, float progress, float baseWidth, Spectrum palette, bool drawOriginSeal = true)
    {
        float t = Unit(progress);
        float focus = EaseInCubic(t);
        float enter = EaseOutExpo(t * 2.8f);
        float snap = t > 0.84f ? Unit((t - 0.84f) / 0.16f) : 0f;
        float scroll = Main.GlobalTimeWrappedHourly * 3.6f;

        Vector2 delta = endScreen - startScreen;
        float len = delta.Length();
        if (len < 4f) return;
        float angle = delta.ToRotation();
        Vector2 dir = delta / len;
        Vector2 perp = new(-dir.Y, dir.X);
        Vector2 mid = (startScreen + endScreen) * 0.5f;

        // 1. Soft atmospheric danger wash along the lethal lane
        float zoneW = MathHelper.Lerp(baseWidth * 1.85f, baseWidth * 0.95f, focus);
        QueueCard("VFX/SoftGlow", mid, new Vector2(len * 1.02f, zoneW * 1.65f), angle, palette.Edge, enter * (0.16f + 0.18f * focus), false);

        // 2. Calligraphic flowing center silk ribbon (painterly tapered flame/tide stroke, NOT a flat CAD line!)
        const int segs = 12;
        Span<Vector2> centerPath = stackalloc Vector2[segs];
        Span<Vector2> railA = stackalloc Vector2[segs];
        Span<Vector2> railB = stackalloc Vector2[segs];
        float maxBow = MathHelper.Lerp(Math.Max(22f, baseWidth * 1.35f), Math.Max(3f, baseWidth * 0.06f), focus);
        float subtleSway = Sin(scroll * 2.2f) * (1f - focus) * 7f;
        for (int i = 0; i < segs; i++)
        {
            float u = i / (float)(segs - 1);
            Vector2 spine = Vector2.Lerp(startScreen, endScreen, u);
            float arch = Sin(PI * u); // Graceful willow-leaf / spindle taper converging smoothly at both ends!
            centerPath[i] = spine + perp * (subtleSway * Sin(Tau * u));
            railA[i] = spine + perp * (maxBow * arch);
            railB[i] = spine - perp * (maxBow * arch);
        }

        // Flowing dual bowed convergence arcs closing like an eye/spindle as fire approaches!
        float railW = MathHelper.Lerp(14f, 6f, focus);
        TideFX.Ribbon(railA, railW, palette, enter * (0.58f + 0.36f * focus), scroll, 0f, Sigil.NoiseRibbon, false, 0.08f, 1.30f);
        TideFX.Ribbon(railB, railW, palette, enter * (0.58f + 0.36f * focus), -scroll * 1.15f, 0f, Sigil.NoiseRibbon, false, 0.08f, 1.30f);

        // Blazing flowing centerline tightening & igniting right before launch
        float coreW = MathHelper.Lerp(Math.Max(10f, baseWidth * 0.28f), Math.Max(18f, baseWidth * 0.54f), snap);
        TideFX.Ribbon(centerPath, coreW, new Spectrum(palette.Edge, palette.Body, palette.Core), enter * (0.52f + 0.46f * focus), scroll * 1.4f, 0f, Sigil.NoiseRibbon, false, 0.06f, 1.40f);

        // 3. Ornate CompassVane floating crest spearhead gliding forward along the sightline (high-craft visual motif!)
        Vector2 tipPos = startScreen + dir * MathHelper.Lerp(78f, Math.Min(230f, len * 0.35f), focus);
        float crestScale = Math.Clamp(baseWidth * 3.4f, 96f, 195f) * (0.75f + 0.30f * enter);
        QueueCard("VFX/CompassVane", tipPos, new Vector2(crestScale * 1.25f, crestScale * 0.85f), angle, palette.Body, enter * (0.58f + 0.36f * focus), true);
        QueueCard("VFX/CompassVane", tipPos, new Vector2(crestScale * 1.15f, crestScale * 0.78f), angle, palette.Core, enter * (0.35f + 0.45f * snap), true);

        // 4. Origin Astrolabe seal + imploding shockwave ring + pre-fire 4-point snap star!
        if (drawOriginSeal)
        {
            float sealR = MathHelper.Lerp(Math.Clamp(baseWidth * 2.8f, 64f, 145f), Math.Clamp(baseWidth * 0.85f, 24f, 54f), focus);
            QueueCard("VFX/UE5_AstrolabeCircle", startScreen, new Vector2(sealR * 2f), t * 2.4f, palette.Body, enter * (0.42f + 0.48f * focus), false);
            QueueCard("VFX/UE5_ShockwaveRing", startScreen, new Vector2(sealR * 2.4f), -t * 1.8f, palette.Core, enter * (1f - 0.30f * t) * 0.65f, false);
        }

        float glint = Math.Clamp(baseWidth * 1.8f, 36f, 92f) * (0.9f + 1.55f * snap + 0.5f * Sin(PI * t));
        QueueCard("VFX/UE5_AnamorphicFlare", startScreen, new Vector2(glint * 2.4f, glint * 0.90f), angle, palette.Core, enter * (0.72f + 0.28f * snap), true);
        QueueCard("VFX/UE5_AnamorphicFlare", startScreen, new Vector2(glint * 1.25f, glint * 0.90f), angle + PI * 0.5f, palette.Body, enter * (0.50f + 0.45f * snap), true);
    }

    /// <summary>Draws a RAZOR-SHARP spun-gold/azure celestial astrolabe magic circle (ZERO noise distortion!).</summary>
    internal static void DrawAstrolabe(Vector2 centerScreen, float radius, float rotation, Spectrum palette, float alpha, float scroll, float dissolve = 0f, bool dualRing = true)
    {
        if (alpha <= 0.008f || radius <= 2f) return;
        float a = alpha * (1f - dissolve);
        Vector2 sz = new(radius * 2f);
        // Soft radial glow behind the fine filigree
        QueueCard("VFX/SoftGlow", centerScreen, sz * 0.92f, 0f, palette.Edge, a * 0.24f, false);
        // Razor-crisp unshredded 1024x1024 Astrolabe engraving!
        QueueCard("VFX/UE5_AstrolabeCircle", centerScreen, sz, rotation, palette.Body, a * 0.78f, false);
        QueueCard("VFX/UE5_AstrolabeCircle", centerScreen, sz * 0.995f, rotation, palette.Core, a * 0.34f, false);
        if (dualRing)
            QueueCard("VFX/UE5_AstrolabeCircle", centerScreen, sz * 0.58f, -rotation * 1.45f + 0.52f, palette.Core, a * 0.52f, false);
    }

    /// <summary>Draws a razor-sharp anime/UE5 Dimensional Light-Cut (long tapered blade tear + 4-point celestial star flash — ZERO awkward curved blob rings!).</summary>
    internal static void DrawSlashArc(Vector2 centerScreen, float radius, float dirAngle, Spectrum palette, float alpha, float progress, bool flip = false)
    {
        if (alpha <= 0.008f || radius <= 2f) return;
        float t = Unit(progress);
        float stretch = EaseOutExpo(t * 2.8f);
        float fade = 1f - EaseInCubic(Max(0f, (t - 0.25f) / 0.75f));
        float a = alpha * fade;
        float cutLen = radius * (4.4f + 2.2f * stretch);
        float cutW = Math.Max(4f, radius * 0.24f * (1f - 0.72f * t));

        // 1. Wide atmospheric glow streak along the dimensional cut axis
        QueueCard("VFX/SoftGlow", centerScreen, new Vector2(cutLen * 0.82f, cutW * 4.2f), dirAngle, palette.Edge, a * 0.42f, true);
        // 2. Razor-clean saturated plasma blade ribbon
        QueueCard("VFX/UE5_BeamRibbon", centerScreen, new Vector2(cutLen, cutW * 1.9f), dirAngle, palette.Body, a * 0.92f, true);
        // 3. Pure white-hot incandescent needle core
        QueueCard("VFX/UE5_BeamRibbon", centerScreen, new Vector2(cutLen * 1.06f, cutW * 0.62f), dirAngle, palette.Core, a * 0.98f, true);
        // 4. Dazzling 4-point celestial star glint right at the focal point (crosses cleanly into a god-tier X-cut!)
        float starSz = radius * (1.35f + 0.55f * Sin(PI * t));
        QueueCard("VFX/UE5_AnamorphicFlare", centerScreen, new Vector2(starSz * 2.4f, starSz * 0.72f), dirAngle, palette.Core, a * 0.95f, true);
        QueueCard("VFX/UE5_AnamorphicFlare", centerScreen, new Vector2(starSz * 0.95f, starSz * 0.95f), dirAngle + PI * 0.5f, palette.Body, a * 0.78f, true);
    }

    /// <summary>Draws a blazing Fuxi-grade Celestial Sun Orb with radiant bloom, corona ring, and 4-point flare.</summary>
    internal static void DrawCelestialSun(Vector2 centerScreen, float radius, float rotation, Spectrum palette, float alpha)
    {
        if (alpha <= 0.008f || radius <= 2f) return;
        Vector2 sz = new(radius * 2f);
        QueueCard("VFX/SoftGlow", centerScreen, sz * 2.65f, 0f, palette.Edge, alpha * 0.55f, false);
        QueueCard("VFX/UE5_AstrolabeCircle", centerScreen, sz * 2.05f, rotation * 0.35f, palette.Body, alpha * 0.52f, false);
        QueueCard("VFX/UE5_ShockwaveRing", centerScreen + new Vector2(Cos(rotation) * radius * 0.22f, Sin(rotation) * radius * 0.12f), sz * 1.38f, rotation * 0.7f, palette.Body, alpha * 0.72f, true);
        QueueCard("VFX/SoftGlow", centerScreen, sz * 1.48f, 0f, palette.Body, alpha * 0.92f, true);
        QueueCard("VFX/SoftGlow", centerScreen, sz * 1.02f, 0f, palette.Core, alpha * 0.98f, true);
        QueueCard("VFX/SoftGlow", centerScreen, sz * 0.64f, 0f, Color.White, alpha * 0.98f, true);
        QueueCard("VFX/UE5_AnamorphicFlare", centerScreen, new Vector2(radius * 4.4f, radius * 2.2f), rotation * 0.1f, palette.Core, alpha * 0.82f, true);
    }

    /// <summary>Draws a silky smooth swirling energy aura vortex (ZERO jagged black noise!).</summary>
    internal static void DrawVortex(Vector2 centerScreen, float radius, float rotation, Spectrum palette, float alpha, float scroll, float dissolve = 0f)
    {
        if (alpha <= 0.008f || radius <= 2f) return;
        float a = alpha * (1f - dissolve);
        Vector2 sz = new(radius * 2f);
        QueueCard("VFX/UE5_VolumetricSmoke", centerScreen, sz * 1.05f, rotation * 0.35f, palette.Edge, a * 0.26f, false);
        QueueCard("VFX/UE5_VortexSwirl", centerScreen, sz, rotation, palette.Body, a * 0.64f, false);
        QueueCard("VFX/UE5_VortexSwirl", centerScreen, sz * 0.68f, rotation * 1.55f + 1.0f, palette.Core, a * 0.45f, false);
    }

    /// <summary>Draws a clean, sharp jagged spatial rift crack with violet/gold luminous core.</summary>
    internal static void DrawSpatialRift(Vector2 centerScreen, float length, float width, float angle, Spectrum palette, float alpha, float charge, float dissolve = 0f)
    {
        if (alpha <= 0.008f) return;
        float a = alpha * (1f - dissolve);
        float rot = angle - PI * 0.5f;
        Vector2 sz = new(width * (0.85f + 0.45f * charge), length);
        QueueCard("VFX/SoftGlow", centerScreen, new Vector2(width * 2.1f, length * 0.95f), rot, palette.Edge, a * 0.35f, true);
        QueueCard("VFX/UE5_SpatialRift", centerScreen, sz * 1.12f, rot, palette.Body, a * 0.88f, true);
        QueueCard("VFX/UE5_SpatialRift", centerScreen, sz * 0.92f, rot, palette.Core, a * (0.70f + 0.30f * charge), true);
        if (charge > 0.35f)
            QueueCard("VFX/UE5_AnamorphicFlare", centerScreen, new Vector2(length * 0.9f * charge, width * 1.5f * charge), angle, palette.Core, a * charge * 0.9f, true);
    }

    /// <summary>Draws a crisp, clean, translucent expanding shockwave ring (NEVER muddy black-stained walls!).</summary>
    internal static void DrawShockwaveRing(Vector2 centerScreen, float radius, Spectrum palette, float alpha, float progress)
    {
        if (alpha <= 0.008f || radius <= 2f) return;
        float t = Unit(progress);
        float a = alpha * (1f - EaseInCubic(t)) * 0.72f;
        Vector2 sz = new(radius * 2f);
        QueueCard("VFX/UE5_ShockwaveRing", centerScreen, sz * 1.04f, t * 0.3f, palette.Edge, a * 0.55f, false);
        QueueCard("VFX/UE5_ShockwaveRing", centerScreen, sz, t * 0.5f, palette.Body, a * 0.85f, false);
        QueueCard("VFX/UE5_ShockwaveRing", centerScreen, sz * 0.97f, t * 0.5f, palette.Core, a * 0.45f, false);
    }

    // ==================== RENDER PASS FLUSHES ====================

    static void FlushAlphaCards(bool front)
    {
        if (alphaCardCount == 0) return;
        SpriteBatch batch = Main.spriteBatch;
        if (batch == null) return;
        Matrix xform = Main.dedServ ? Matrix.Identity : (Main.GameViewMatrix?.TransformationMatrix ?? Matrix.Identity);
        batch.Begin(SpriteSortMode.Deferred, BlendState.NonPremultiplied, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, xform);
        for (int i = 0; i < alphaCardCount; i++)
        {
            ref readonly var c = ref alphaCards[i];
            if (c.Front != front) continue;
            Texture2D map = Ink.Art(c.Tex);
            batch.Draw(map, c.Pos, null, c.Tint, c.Rot, map.Size() * 0.5f, c.Scale, c.Fx, 0f);
        }
        batch.End();
    }

    static void FlushCards(bool front, bool flushAll = false)
    {
        if (cardCount == 0) return;
        SpriteBatch batch = Main.spriteBatch;
        if (batch == null) return;
        Matrix xform = Main.dedServ ? Matrix.Identity : (Main.GameViewMatrix?.TransformationMatrix ?? Matrix.Identity);
        batch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone, null, xform);
        for (int i = 0; i < cardCount; i++)
        {
            ref readonly var c = ref cards[i];
            if (!flushAll && c.Front != front) continue;
            Texture2D map = Ink.Art(c.Tex);
            batch.Draw(map, c.Pos, null, c.Tint, c.Rot, map.Size() * 0.5f, c.Scale, c.Fx, 0f);
        }
        batch.End();
    }

    internal static void SubmitBackdrop(Vector2 camera)
    {
        for (int i = 0; i < shocks.Length; i++)
        {
            ref readonly var s = ref shocks[i];
            if (s.Life <= 0) continue;
            float t = s.Age / (float)s.Life;
            float r = MathHelper.Lerp(s.StartR, s.EndR, EaseOutExpo(t));
            DrawShockwaveRing(s.Pos - camera, r, s.Palette, 0.78f, t);
            if (s.DoubleRing && t > 0.10f)
            {
                float t2 = Unit((t - 0.10f) / 0.90f);
                float r2 = MathHelper.Lerp(s.StartR * 0.65f, s.EndR * 0.72f, EaseOutExpo(t2));
                DrawShockwaveRing(s.Pos - camera, r2, new Spectrum(s.Palette.Body, s.Palette.Core, Color.White), 0.48f, t2);
            }
        }
        FlushCards(false);
        // Remove flushed backdrop cards while keeping any queued front cards intact
        int kept = 0;
        for (int i = 0; i < cardCount; i++)
            if (cards[i].Front) cards[kept++] = cards[i];
        cardCount = kept;
    }

    static void DrawFlowingStrip(GraphicsDevice g, Texture2D tex, Vector2 start, Vector2 end, float baseHalfW, float tileLen, float scrollPhase, float rippleFreq, float rippleAmp, float rippleSpeed, Color tint, float alpha, bool flipV)
    {
        Vector2 delta = end - start;
        float len = delta.Length();
        if (len < 4f) return;
        Vector2 dir = delta / len;
        Vector2 perp = new(-dir.Y, dir.X);
        const int segs = 32;
        float t = Main.GlobalTimeWrappedHourly;

        for (int i = 0; i <= segs; i++)
        {
            float f = i / (float)segs;
            float dist = len * f;
            // Soft taper right at emitter root and laser tip so edges never clip harshly
            float endFade = Min(Unit(dist / 28f), Unit((len - dist) / 72f));
            // Travelling surge wave rippling physically down the plasma shaft!
            float wave = 1f + rippleAmp * Sin(dist * rippleFreq - t * rippleSpeed);
            float hw = baseHalfW * wave * (0.85f + 0.15f * endFade);
            Vector2 c = start + dir * dist;
            float u = dist / tileLen - scrollPhase;
            float va = flipV ? 1f : 0f;
            float vb = flipV ? 0f : 1f;
            Color vc = AddColor(tint, alpha * endFade);
            beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(c - perp * hw, 0f), vc, new Vector2(u, va));
            beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(c + perp * hw, 0f), vc, new Vector2(u, vb));
        }

        beamEffect.Texture = tex;
        foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes)
        {
            pass.Apply();
            g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2);
        }
    }

    /// <summary>Queues a 100% dynamic multi-layer GPU curved crescent blade mesh (NO static PNG translation!).
    /// Combines dynamic curved molten-gold blade mesh + directional UV-scrolling cyan energy flow field + turbulent peeling wake.</summary>
    internal static void QueueCrescentMesh(Vector2 centerScreen, float radius, float angle, float alpha, float seed, float pulse = 0f, float arcSpan = 2.42f)
    {
        if (crescentCount >= crescents.Length || alpha <= 0.008f || radius <= 8f) return;
        if (!TideFX.InRange(centerScreen, radius * 1.6f)) return;
        crescents[crescentCount++] = new DynamicCrescent
        {
            Center = centerScreen,
            Radius = radius,
            Angle = angle,
            ArcSpan = arcSpan,
            Alpha = alpha,
            Seed = seed,
            Pulse = pulse
        };
    }

    /// <summary>Queues a 100% dynamic GPU conical lance mesh with dual-panner flowing plasma + twin 3D helical ribbons (NO static PNG translation!).</summary>
    internal static void QueueSpearMesh(Vector2 centerScreen, float length, float width, float angle, float alpha, float seed)
    {
        if (spearCount >= spears.Length || alpha <= 0.008f || length <= 12f) return;
        if (!TideFX.InRange(centerScreen, length * 1.2f)) return;
        spears[spearCount++] = new DynamicSpear
        {
            Center = centerScreen,
            Length = length,
            Width = width,
            Angle = angle,
            Alpha = alpha,
            Seed = seed
        };
    }

    /// <summary>Queues an independent dynamic jagged micro-lightning arc with branching energy core.</summary>
    internal static void QueueLightningArc(Vector2 startScreen, Vector2 endScreen, float width, float jaggedness, Color tint, float alpha, int seed)
    {
        if (lightningCount >= lightningArcs.Length || alpha <= 0.008f) return;
        if (!TideFX.InRange((startScreen + endScreen) * 0.5f, Vector2.Distance(startScreen, endScreen) + 80f)) return;
        lightningArcs[lightningCount++] = new LightningArc
        {
            Start = startScreen,
            End = endScreen,
            Width = width,
            Jaggedness = jaggedness,
            Tint = tint,
            Alpha = alpha,
            Seed = seed
        };
    }

    static void DrawCrescentGPU(GraphicsDevice g, ref readonly DynamicCrescent c, Texture2D plasmaTex, Texture2D flowTex, Texture2D noise2DTex, float time)
    {
        const int segs = 36;
        Vector2 dir = c.Angle.ToRotationVector2();
        float r = c.Radius;
        Vector2 pivot = c.Center - dir * (r * 0.44f);
        float halfSpan = c.ArcSpan * 0.5f;
        float a = c.Alpha;
        float ph = c.Seed * 0.73f;

        // 1. Wide soft optical atmospheric scattering halo curving around the blade
        for (int i = 0; i <= segs; i++)
        {
            float u = i / (float)segs;
            float env = Sin(PI * u);
            float theta = (u - 0.5f) * c.ArcSpan;
            Vector2 rad = (c.Angle + theta).ToRotationVector2();
            float band = r * 0.56f * Pow(env, 0.75f);
            Vector2 pOut = pivot + rad * (r + band * 0.32f);
            Vector2 pIn = pivot + rad * (r - band * 0.85f) - dir * (r * 0.22f * env);
            Color col = AddColor(SolarGold.Edge, a * 0.34f * Pow(env, 0.65f));
            beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(pOut, 0f), col, new Vector2(u * 2.0f - time * 2.4f + ph, 0f));
            beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(pIn, 0f), AddColor(AbyssalAzure.Edge, a * 0.22f * env), new Vector2(u * 2.0f - time * 2.4f + ph, 1f));
        }
        beamEffect.Texture = plasmaTex;
        foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }

        // 2. Directional Cyan Energy Flow Field (Deep Abyssal Teal turbulent wake peeling backward off the blade!)
        for (int i = 0; i <= segs; i++)
        {
            float u = i / (float)segs;
            float env = Sin(PI * u);
            float theta = (u - 0.5f) * c.ArcSpan;
            Vector2 rad = (c.Angle + theta).ToRotationVector2();
            float turb = 1f + 0.22f * Sin(u * 21f - time * 20f + ph) + 0.14f * Cos(u * 35f + time * 15f - ph);
            float bellyDepth = r * 0.68f * Pow(env, 1.15f) * turb;
            float dragBack = r * 0.36f * env * (0.85f + 0.25f * Sin(u * 17f - time * 24f + ph));
            Vector2 pFront = pivot + rad * (r - r * 0.04f * env);
            Vector2 pBack = pivot + rad * (r - bellyDepth) - dir * dragBack;
            float flowU = u * 2.6f + 0.18f * Sin(u * 11f - time * 9f + ph);
            float flowV = time * 3.4f + ph;
            beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(pFront, 0f), AddColor(new Color(22, 168, 224), a * 0.82f * Pow(env, 0.55f)), new Vector2(flowU, 0.12f - flowV));
            beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(pBack, 0f), AddColor(new Color(8, 72, 148), 0f), new Vector2(flowU + 0.25f, 1.18f - flowV));
        }
        beamEffect.Texture = noise2DTex;
        foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }

        // 3. Counter-flowing Luminous Cyan Plasma Filaments (Fast UV-distorted inner energy tendrils!)
        for (int i = 0; i <= segs; i++)
        {
            float u = i / (float)segs;
            float env = Sin(PI * u);
            float theta = (u - 0.5f) * c.ArcSpan;
            Vector2 rad = (c.Angle + theta).ToRotationVector2();
            float ripple = 1f + 0.26f * Sin(u * 27f + time * 26f + ph * 1.3f);
            float bellyDepth = r * 0.48f * Pow(env, 1.05f) * ripple;
            float dragBack = r * 0.24f * env;
            Vector2 pFront = pivot + rad * (r - r * 0.03f * env);
            Vector2 pBack = pivot + rad * (r - bellyDepth) - dir * dragBack;
            float scrollU = u * 3.4f - time * 5.2f + ph;
            beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(pFront, 0f), AddColor(new Color(108, 244, 255), a * 0.94f * Pow(env, 0.50f)), new Vector2(scrollU, 0.18f));
            beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(pBack, 0f), AddColor(new Color(32, 195, 255), 0f), new Vector2(scrollU - 0.55f, 0.98f));
        }
        beamEffect.Texture = flowTex;
        foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }

        // 4. Dynamic Curved Molten Gold Main Blade Mesh (High-contrast razor outer edge with scrolling plasma sheen!)
        float bladePulse = 1f + 0.14f * c.Pulse + 0.08f * Sin(time * 24f + ph);
        for (int i = 0; i <= segs; i++)
        {
            float u = i / (float)segs;
            float env = Sin(PI * u);
            float theta = (u - 0.5f) * c.ArcSpan;
            Vector2 rad = (c.Angle + theta).ToRotationVector2();
            float w = r * 0.20f * Pow(env, 0.72f) * bladePulse * (1f + 0.10f * Sin(u * 19f - time * 28f));
            Vector2 pOut = pivot + rad * (r + w * 0.42f);
            Vector2 pIn = pivot + rad * (r - w * 0.92f);
            float su = u * 2.8f - time * 6.4f + ph;
            Color gc = AddColor(SolarGold.Body, a * 0.96f * Pow(env, 0.35f));
            beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(pOut, 0f), gc, new Vector2(su, 0f));
            beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(pIn, 0f), gc, new Vector2(su, 1f));
        }
        beamEffect.Texture = plasmaTex;
        foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }

        // 5. Incandescent Razor-Sharp White-Hot Leading Cutting Rim (Peak specular brilliance!)
        for (int i = 0; i <= segs; i++)
        {
            float u = i / (float)segs;
            float env = Sin(PI * u);
            float theta = (u - 0.5f) * c.ArcSpan;
            Vector2 rad = (c.Angle + theta).ToRotationVector2();
            float w = r * 0.075f * Pow(env, 0.85f) * bladePulse;
            Vector2 pOut = pivot + rad * (r + w * 0.65f);
            Vector2 pIn = pivot + rad * (r - w * 0.65f);
            float su = u * 3.5f - time * 10.5f + ph;
            Color wc = AddColor(SolarGold.Core, a * 0.99f * Pow(env, 0.40f));
            beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(pOut, 0f), wc, new Vector2(su, 0.15f));
            beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(pIn, 0f), wc, new Vector2(su, 0.85f));
        }
        beamEffect.Texture = plasmaTex;
        foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }
    }

    static float SpearProfile(float u)
    {
        // Aerodynamic barbed gothic-abyssal lance profile: needle tip -> flared diamond spearhead -> pinched collar -> long tapered shaft
        if (u < 0.23f) return Pow(u / 0.23f, 0.72f);
        if (u < 0.34f) return MathHelper.Lerp(1.0f, 0.38f, (u - 0.23f) / 0.11f);
        float t = (u - 0.34f) / 0.66f;
        return 0.38f * Pow(1f - t, 0.85f);
    }

    static void DrawSpearGPU(GraphicsDevice g, ref readonly DynamicSpear s, Texture2D plasmaTex, Texture2D flowTex, float time)
    {
        const int segs = 24;
        Vector2 dir = s.Angle.ToRotationVector2();
        Vector2 perp = new(-dir.Y, dir.X);
        Vector2 tip = s.Center + dir * (s.Length * 0.28f);
        float len = s.Length;
        float maxHW = s.Width * 0.5f;
        float a = s.Alpha;
        float ph = s.Seed * 0.61f;

        // Layer 1: Outer Abyssal Cyan Atmospheric Sheath (flowing backward from spear tip!)
        for (int i = 0; i <= segs; i++)
        {
            float u = i / (float)segs;
            float prof = SpearProfile(u);
            float hw = maxHW * 1.45f * prof * (1f + 0.12f * Sin(u * 18f - time * 22f + ph));
            Vector2 c = tip - dir * (len * u);
            float fade = (1f - Pow(u, 2.2f));
            Color col = AddColor(AbyssalAzure.Edge, a * 0.62f * fade);
            float su = u * 2.2f - time * 5.8f + ph;
            beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(c - perp * hw, 0f), col, new Vector2(su, 0f));
            beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(c + perp * hw, 0f), col, new Vector2(su, 1f));
        }
        beamEffect.Texture = plasmaTex;
        foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }

        // Layer 2: Dual-Panner Turbulent Cyan Plasma Spearhead Body (living flowing internal energy!)
        for (int i = 0; i <= segs; i++)
        {
            float u = i / (float)segs;
            float prof = SpearProfile(u);
            float hw = maxHW * 0.96f * prof * (1f + 0.16f * Sin(u * 25f - time * 30f + ph));
            Vector2 c = tip - dir * (len * u);
            float fade = 1f - Pow(u, 2.6f);
            Color col = AddColor(AbyssalAzure.Body, a * 0.94f * fade);
            float su = u * 3.1f - time * 8.4f + ph;
            beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(c - perp * hw, 0f), col, new Vector2(su, 1f));
            beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(c + perp * hw, 0f), col, new Vector2(su, 0f));
        }
        beamEffect.Texture = flowTex;
        foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }

        // Layer 3: Blazing White-Hot Incandescent Needle Spine (crisp solid readability!)
        for (int i = 0; i <= segs; i++)
        {
            float u = i / (float)segs;
            float prof = SpearProfile(u);
            float hw = maxHW * 0.34f * (0.25f + 0.75f * prof);
            Vector2 c = tip - dir * (len * u);
            float fade = 1f - Pow(u, 1.8f);
            Color col = AddColor(AbyssalAzure.Core, a * 0.98f * fade);
            float su = u * 3.8f - time * 11.2f + ph;
            beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(c - perp * hw, 0f), col, new Vector2(su, 0.15f));
            beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(c + perp * hw, 0f), col, new Vector2(su, 0.85f));
        }
        beamEffect.Texture = plasmaTex;
        foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }

        // Layer 4: Twin Counter-Rotating 3D Helical Plasma Strands (1 Gold + 1 Bright Cyan wrapping down the shaft!)
        for (int h = 0; h < 2; h++)
        {
            float side = h == 0 ? 1f : -1f;
            Color hCol = h == 0 ? SolarGold.Core : new Color(115, 248, 255);
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float env = Sin(PI * u) * (1f - 0.35f * u);
                float angleH = u * 13.5f - time * 20f * side + ph + h * PI;
                float lat = Sin(angleH) * maxHW * (0.95f * SpearProfile(u) + 0.35f * env);
                float depthBright = 0.55f + 0.45f * Cos(angleH);
                float ribW = 2.8f * env;
                Vector2 c = tip - dir * (len * u) + perp * lat;
                Color vc = AddColor(hCol, a * 0.88f * env * depthBright);
                beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(c - perp * ribW, 0f), vc, new Vector2(u * 2f - time * 6f, 0.2f));
                beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(c + perp * ribW, 0f), vc, new Vector2(u * 2f - time * 6f, 0.8f));
            }
            beamEffect.Texture = plasmaTex;
            foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }
        }
    }

    static void DrawLightningGPU(GraphicsDevice g, ref readonly LightningArc arc, Texture2D plasmaTex)
    {
        const int segs = 10;
        Vector2 delta = arc.End - arc.Start;
        float len = delta.Length();
        if (len < 6f) return;
        Vector2 dir = delta / len;
        Vector2 perp = new(-dir.Y, dir.X);
        uint s = unchecked((uint)arc.Seed * 0x9e3779b9u + 13u);

        Span<Vector2> pts = stackalloc Vector2[segs + 1];
        pts[0] = arc.Start;
        pts[segs] = arc.End;
        for (int i = 1; i < segs; i++)
        {
            float u = i / (float)segs;
            s ^= s << 13; s ^= s >> 17; s ^= s << 5;
            float r1 = ((s & 0xFFFF) / 32768f) - 1f;
            float env = Sin(PI * u);
            pts[i] = Vector2.Lerp(arc.Start, arc.End, u) + perp * (r1 * arc.Jaggedness * env);
        }

        // Colored outer electric glow + razor white hot core
        for (int passIdx = 0; passIdx < 2; passIdx++)
        {
            float hw = passIdx == 0 ? arc.Width * 1.15f : arc.Width * 0.42f;
            Color col = passIdx == 0 ? arc.Tint : Color.White;
            float alpha = passIdx == 0 ? arc.Alpha * 0.88f : arc.Alpha * 0.98f;
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                Vector2 tang = i < segs ? (pts[i + 1] - pts[i]) : (pts[i] - pts[i - 1]);
                if (tang.LengthSquared() < 0.001f) tang = dir;
                else tang.Normalize();
                Vector2 n = new(-tang.Y, tang.X);
                float taper = 0.35f + 0.65f * Sin(PI * u);
                Color vc = AddColor(col, alpha * taper);
                beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(pts[i] - n * (hw * taper), 0f), vc, new Vector2(u, 0.1f));
                beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(pts[i] + n * (hw * taper), 0f), vc, new Vector2(u, 0.9f));
            }
            beamEffect.Texture = plasmaTex;
            foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }
        }
    }

    /// <summary>Queues a 3-pass Dual-Panner flowing plasma GPU beam along ANY curved path (Logarithmic Rhumb-Lines, Mercator Arcs, Sextant Arms!).</summary>
    internal static void QueueCurvedBeam(ReadOnlySpan<Vector2> pts, float width, Spectrum palette, float alpha, float scrollSpeed = 4.2f, bool taperEnds = true)
    {
        int n = pts.Length;
        if (n < 2 || n > 60 || alpha <= 0.008f || width <= 0.5f) return;
        if (curvedBeamCount >= curvedBeams.Length || curvedBeamPtCount + n > curvedBeamPts.Length) return;
        int off = curvedBeamPtCount;
        for (int i = 0; i < n; i++) curvedBeamPts[off + i] = pts[i];
        curvedBeamPtCount += n;
        curvedBeams[curvedBeamCount++] = new CurvedBeamEntry
        {
            Offset = off,
            Count = n,
            Width = width,
            Alpha = alpha,
            ScrollSpeed = scrollSpeed,
            Palette = palette,
            TaperEnds = taperEnds
        };
    }

    /// <summary>Queues an asymmetric winged Diamond Compass Needle GPU Mesh (sharp North spike + beveled collar + trailing South feather).</summary>
    internal static void QueueDiamondNeedle(Vector2 centerScreen, float length, float width, float angle, Spectrum palette, float alpha, float lockFlash = 0f, float seed = 0f)
    {
        if (diamondNeedleCount >= diamondNeedles.Length || alpha <= 0.008f) return;
        if (!TideFX.InRange(centerScreen, length * 1.3f)) return;
        diamondNeedles[diamondNeedleCount++] = new DiamondNeedleEntry
        {
            Center = centerScreen,
            Length = length,
            Width = width,
            Angle = angle,
            Alpha = alpha,
            LockFlash = lockFlash,
            Seed = seed,
            Palette = palette
        };
    }

    /// <summary>Queues an aerodynamic curved Hook-Feather / Coriolis Wind-Vane GPU Mesh curving asymmetrically in curlSign (±1).</summary>
    internal static void QueueHookFeather(Vector2 centerScreen, float length, float width, float angle, float curlSign, Spectrum palette, float alpha, float seed = 0f)
    {
        if (hookFeatherCount >= hookFeathers.Length || alpha <= 0.008f) return;
        if (!TideFX.InRange(centerScreen, length * 1.4f)) return;
        hookFeathers[hookFeatherCount++] = new HookFeatherEntry
        {
            Center = centerScreen,
            Length = length,
            Width = width,
            Angle = angle,
            CurlSign = curlSign >= 0 ? 1f : -1f,
            Alpha = alpha,
            Seed = seed,
            Palette = palette
        };
    }

    static void DrawCurvedBeamGPU(GraphicsDevice g, ref readonly CurvedBeamEntry cb, Texture2D plasmaTex, Texture2D flowTex, float time, int idx)
    {
        int n = cb.Count;
        int off = cb.Offset;
        float totalLen = 0f;
        Span<float> cum = stackalloc float[n];
        cum[0] = 0f;
        for (int i = 1; i < n; i++)
        {
            totalLen += Vector2.Distance(curvedBeamPts[off + i - 1], curvedBeamPts[off + i]);
            cum[i] = totalLen;
        }
        if (totalLen < 4f) return;

        for (int passIdx = 0; passIdx < 3; passIdx++)
        {
            float baseHW = passIdx == 0 ? cb.Width * 1.05f : passIdx == 1 ? cb.Width * 0.62f : cb.Width * 0.25f;
            float tile = passIdx == 0 ? 340f : passIdx == 1 ? 260f : 220f;
            float sp = cb.ScrollSpeed * (passIdx == 0 ? 0.85f : passIdx == 1 ? 1.45f : 2.15f);
            Color tint = passIdx == 0 ? cb.Palette.Edge : passIdx == 1 ? cb.Palette.Body : cb.Palette.Core;
            float al = cb.Alpha * (passIdx == 0 ? 0.56f : passIdx == 1 ? 0.90f : 0.98f);
            bool flipV = passIdx == 1;

            for (int i = 0; i < n; i++)
            {
                Vector2 p = curvedBeamPts[off + i];
                Vector2 tang = i == 0 ? (curvedBeamPts[off + 1] - p)
                    : i == n - 1 ? (p - curvedBeamPts[off + i - 1])
                    : (curvedBeamPts[off + i + 1] - curvedBeamPts[off + i - 1]);
                if (tang.LengthSquared() < 0.0001f) tang = Vector2.UnitX;
                else tang.Normalize();
                Vector2 perp = new(-tang.Y, tang.X);

                float dist = cum[i];
                float f = dist / totalLen;
                float endFade = cb.TaperEnds ? Min(Unit(f / 0.06f), Unit((1f - f) / 0.12f)) : 1f;
                float wave = 1f + 0.14f * Sin(dist * 0.022f - time * (16f + passIdx * 5f));
                float hw = baseHW * wave * (0.25f + 0.75f * endFade);
                float u = dist / tile - time * sp + idx * 0.31f;
                Color vc = AddColor(tint, al * endFade);
                beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(p - perp * hw, 0f), vc, new Vector2(u, flipV ? 1f : 0f));
                beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(p + perp * hw, 0f), vc, new Vector2(u, flipV ? 0f : 1f));
            }
            beamEffect.Texture = passIdx == 1 ? flowTex : plasmaTex;
            foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, (n - 1) * 2); }
        }
    }

    static void DrawDiamondNeedleGPU(GraphicsDevice g, ref readonly DiamondNeedleEntry dn, Texture2D plasmaTex, Texture2D flowTex, float time)
    {
        const int segs = 12;
        Vector2 dir = dn.Angle.ToRotationVector2();
        Vector2 perp = new(-dir.Y, dir.X);
        float len = dn.Length;
        float maxHW = dn.Width * 0.5f * (1f + 0.25f * dn.LockFlash);
        Vector2 tip = dn.Center + dir * (len * 0.54f);
        float a = dn.Alpha;
        float ph = dn.Seed * 0.53f;

        // Asymmetric compass-needle diamond silhouette: sharp North point (u=0..0.34), wide winged collar (u=0.34), long slender South feather (u=0.34..1.0)
        for (int passIdx = 0; passIdx < 2; passIdx++)
        {
            float wMul = passIdx == 0 ? 1.18f : 0.42f;
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float prof = u < 0.34f
                    ? Pow(u / 0.34f, 0.78f)
                    : Pow(1f - (u - 0.34f) / 0.66f, 1.15f);
                float hw = maxHW * wMul * prof;
                Vector2 c = tip - dir * (len * u);
                // Distinct North/South polarity coloring: bright blazing North point -> deep indigo/amber South feather!
                Color tint = passIdx == 1
                    ? Color.Lerp(dn.Palette.Core, Color.White, 0.45f + 0.50f * dn.LockFlash)
                    : (u < 0.38f ? dn.Palette.Body : Color.Lerp(dn.Palette.Body, dn.Palette.Edge, (u - 0.38f) / 0.62f));
                float fade = 1f - 0.35f * Pow(u, 2f);
                Color vc = AddColor(tint, a * (passIdx == 0 ? 0.90f : 0.98f) * fade);
                float su = u * 2.0f - time * (passIdx == 0 ? 5.5f : 9.0f) + ph;
                beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(c - perp * hw, 0f), vc, new Vector2(su, 0.05f));
                beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(c + perp * hw, 0f), vc, new Vector2(su, 0.95f));
            }
            beamEffect.Texture = passIdx == 0 ? flowTex : plasmaTex;
            foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }
        }
    }

    static void DrawHookFeatherGPU(GraphicsDevice g, ref readonly HookFeatherEntry hf, Texture2D plasmaTex, Texture2D flowTex, float time)
    {
        const int segs = 14;
        Vector2 dir = hf.Angle.ToRotationVector2();
        Vector2 perp = new Vector2(-dir.Y, dir.X) * hf.CurlSign;
        float len = hf.Length;
        float maxHW = hf.Width * 0.5f;
        float a = hf.Alpha;
        float ph = hf.Seed * 0.67f;

        // Curved wind-vane sickle feather: bows gracefully toward curlSign, razor leading tip, feathery curved tail!
        for (int passIdx = 0; passIdx < 2; passIdx++)
        {
            float wMul = passIdx == 0 ? 1.12f : 0.38f;
            for (int i = 0; i <= segs; i++)
            {
                float u = i / (float)segs;
                float arch = Sin(PI * u);
                float bow = len * 0.28f * Pow(u, 1.45f) * (1f + 0.14f * Sin(u * 12f - time * 18f + ph));
                Vector2 c = hf.Center + dir * (len * (0.45f - u)) + perp * bow;
                float prof = Pow(arch, 0.72f) * (1f - 0.30f * u);
                float hw = maxHW * wMul * prof;
                // Offset inner edge slightly more than outer edge for asymmetric sickle-blade bevel
                Vector2 n = perp;
                Color tint = passIdx == 0 ? Color.Lerp(hf.Palette.Body, hf.Palette.Edge, u) : hf.Palette.Core;
                Color vc = AddColor(tint, a * (passIdx == 0 ? 0.88f : 0.98f) * (1f - 0.35f * u));
                float su = u * 2.4f - time * (passIdx == 0 ? 6.2f : 9.6f) + ph;
                beamVerts[i * 2] = new VertexPositionColorTexture(new Vector3(c - n * (hw * 0.65f), 0f), vc, new Vector2(su, 0.05f));
                beamVerts[i * 2 + 1] = new VertexPositionColorTexture(new Vector3(c + n * (hw * 1.35f), 0f), vc, new Vector2(su, 0.95f));
            }
            beamEffect.Texture = passIdx == 0 ? flowTex : plasmaTex;
            foreach (EffectPass pass in beamEffect.CurrentTechnique.Passes) { pass.Apply(); g.DrawUserPrimitives(PrimitiveType.TriangleStrip, beamVerts, 0, segs * 2); }
        }
    }

    static void FlushBeams()
    {
        if (beamCount == 0 && crescentCount == 0 && spearCount == 0 && lightningCount == 0 &&
            curvedBeamCount == 0 && diamondNeedleCount == 0 && hookFeatherCount == 0) return;
        SpriteBatch batch = Main.spriteBatch;
        if (batch == null) { beamCount = crescentCount = spearCount = lightningCount = curvedBeamCount = curvedBeamPtCount = diamondNeedleCount = hookFeatherCount = 0; return; }
        GraphicsDevice g = batch.GraphicsDevice;
        if (g == null || g.IsDisposed) { beamCount = crescentCount = spearCount = lightningCount = curvedBeamCount = curvedBeamPtCount = diamondNeedleCount = hookFeatherCount = 0; return; }

        if (beamEffect == null || beamEffect.IsDisposed || beamEffect.GraphicsDevice != g)
        {
            beamEffect?.Dispose();
            beamEffect = new BasicEffect(g)
            {
                TextureEnabled = true,
                VertexColorEnabled = true,
                LightingEnabled = false,
                World = Matrix.Identity,
                View = Matrix.Identity
            };
        }

        var oldBlend = g.BlendState;
        var oldDepth = g.DepthStencilState;
        var oldRaster = g.RasterizerState;
        var oldSampler = g.SamplerStates[0];
        var oldTex = g.Textures[0];

        try
        {
            Viewport vp = g.Viewport;
            Matrix xform = Main.dedServ ? Matrix.Identity : (Main.GameViewMatrix?.TransformationMatrix ?? Matrix.Identity);
            beamEffect.Projection = xform * Matrix.CreateOrthographicOffCenter(0f, vp.Width, vp.Height, 0f, 0f, 1f);

            g.BlendState = BlendState.Additive;
            g.DepthStencilState = DepthStencilState.None;
            g.RasterizerState = RasterizerState.CullNone;
            g.SamplerStates[0] = SamplerState.LinearWrap;

            Texture2D plasmaTex = Ink.Art("VFX/UE5_BeamRibbon");
            Texture2D flowTex = Ink.Art("VFX/NoiseRibbon");
            Texture2D noise2DTex = Ink.Art("VFX/UE5_FlowNoise");
            float time = Main.GlobalTimeWrappedHourly;

            for (int i = 0; i < beamCount; i++)
            {
                ref readonly var b = ref beams[i];
                // Layer 1: Wide outer plasma torrent rushing outward along the beam!
                DrawFlowingStrip(g, plasmaTex, b.Start, b.End, b.Width * 1.15f, 440f, time * 3.8f + i * 0.37f, 0.015f, 0.15f, 17f, b.Palette.Edge, b.Alpha * 0.58f, false);
                // Layer 2: Counter-speed flipped churning plasma stream (UE5 Dual-Panner turbulence!)
                DrawFlowingStrip(g, flowTex, b.Start, b.End, b.Width * 0.72f, 320f, time * 6.5f + i * 0.61f, 0.022f, 0.14f, 22f, b.Palette.Body, b.Alpha * 0.90f, true);
                // Layer 3: Blazing high-speed pulsing white-hot incandescent core!
                DrawFlowingStrip(g, plasmaTex, b.Start, b.End, b.Width * 0.30f, 260f, time * 9.8f + i * 0.19f, 0.028f, 0.16f, 28f, b.Palette.Core, b.Alpha * 0.98f, false);
            }

            for (int i = 0; i < curvedBeamCount; i++)
                DrawCurvedBeamGPU(g, ref curvedBeams[i], plasmaTex, flowTex, time, i);

            for (int i = 0; i < crescentCount; i++)
                DrawCrescentGPU(g, ref crescents[i], plasmaTex, flowTex, noise2DTex, time);

            for (int i = 0; i < spearCount; i++)
                DrawSpearGPU(g, ref spears[i], plasmaTex, flowTex, time);

            for (int i = 0; i < diamondNeedleCount; i++)
                DrawDiamondNeedleGPU(g, ref diamondNeedles[i], plasmaTex, flowTex, time);

            for (int i = 0; i < hookFeatherCount; i++)
                DrawHookFeatherGPU(g, ref hookFeathers[i], plasmaTex, flowTex, time);

            for (int i = 0; i < lightningCount; i++)
                DrawLightningGPU(g, ref lightningArcs[i], plasmaTex);
        }
        finally
        {
            g.Textures[0] = oldTex;
            g.SamplerStates[0] = oldSampler;
            g.RasterizerState = oldRaster;
            g.DepthStencilState = oldDepth;
            g.BlendState = oldBlend;
            beamCount = 0;
            crescentCount = 0;
            spearCount = 0;
            lightningCount = 0;
            curvedBeamCount = 0;
            curvedBeamPtCount = 0;
            diamondNeedleCount = 0;
            hookFeatherCount = 0;
        }
    }

    internal static void SubmitFront(Vector2 camera)
    {
        for (int i = 0; i < slashes.Length; i++)
        {
            ref readonly var s = ref slashes[i];
            if (s.Life <= 0) continue;
            float t = s.Age / (float)s.Life;
            DrawSlashArc(s.Pos - camera, s.Radius, s.Angle, s.Palette, 0.94f, t, s.Flip);
        }
        for (int i = 0; i < flares.Length; i++)
        {
            ref readonly var f = ref flares[i];
            if (f.Life <= 0) continue;
            float t = f.Age / (float)f.Life;
            float a = Sin(PI * Unit(t)) * (1f - 0.35f * t);
            float sz = f.Size * (0.55f + 0.65f * EaseOutExpo(t));
            QueueCard("VFX/UE5_AnamorphicFlare", f.Pos - camera, new Vector2(sz * 1.45f, sz), f.Angle, f.Palette.Core, a * 0.92f, true);
        }
        // Crisp twinkling 4-point star sparkles, razor-sharp speed-stretched spark needles & drifting motes!
        for (int i = 0; i < motes.Length; i++)
        {
            ref readonly var m = ref motes[i];
            if (m.Life <= 0) continue;
            float t = m.Age / (float)m.Life;
            float a = Sin(PI * Unit(t)) * (1f - 0.30f * t);
            Vector2 p = m.Pos - camera;
            if (m.Kind == 2)
            {
                float spd = m.Vel.Length();
                float ang = spd > 0.1f ? m.Vel.ToRotation() : m.Rot;
                float len = m.Size * (2.35f + spd * 0.30f) * (1f - 0.35f * t);
                float wid = m.Size * 0.42f * (1f - 0.40f * t);
                QueueCard("VFX/SharpSpark", p, new Vector2(len, Max(3.6f, wid)), ang, m.Tint, a * 0.98f, true);
                QueueCard("VFX/SharpSpark", p, new Vector2(len * 0.68f, Max(2.2f, wid * 0.52f)), ang, Color.White, a * 0.96f, true);
            }
            else if (m.Kind == 1)
                QueueCard("VFX/UE5_AnamorphicFlare", p, new Vector2(m.Size * 1.45f, m.Size), m.Rot * 0.1f, m.Tint, a * 0.94f, true);
            else
                QueueCard("VFX/SoftGlow", p, new Vector2(m.Size), 0f, m.Tint, a * 0.72f, true);
        }
        // Flush opaque hardware cards, then back additive cards, then UV-scrolling GPU Beams, then front hardware & flares!
        FlushAlphaCards(false);
        FlushCards(false);
        FlushBeams();
        FlushAlphaCards(true);
        FlushCards(true);
        cardCount = 0;
        alphaCardCount = 0;
    }
}

public sealed class CinematicDirector : ModSystem
{
    public override void PostUpdateEverything()
    {
        if (SurgeFragments.Observe && !Main.gameMenu) AbyssalCinema.TickDirector();
    }

    public override void OnWorldUnload() => AbyssalCinema.Reset();
    public override void ClearWorld() => AbyssalCinema.Reset();
    public override void Unload() => AbyssalCinema.Dispose();

    public override void ModifyTransformMatrix(ref SpriteViewMatrix Transform)
    {
        if (Main.dedServ || Main.gameMenu || Glass.Quiet || Abs(AbyssalCinema.ZoomKick) < 0.0005f) return;
        Transform.Zoom *= 1f + AbyssalCinema.ZoomKick;
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        if (Main.dedServ) return;
        int idx = layers.FindIndex(l => l.Name.Equals("Vanilla: Resource Bars"));
        if (idx < 0) idx = layers.Count;
        layers.Insert(idx, new LegacyGameInterfaceLayer("Aftertides: AbyssalCinema Overlay", () =>
        {
            DrawScreenOverlay(Main.spriteBatch);
            return true;
        }, InterfaceScaleType.None));
    }

    static void DrawScreenOverlay(SpriteBatch batch)
    {
        if (Main.gameMenu) return;
        int w = Main.screenWidth, h = Main.screenHeight;
        Rectangle full = new(0, 0, w, h);

        if (AbyssalCinema.DimCurrent > 0.005f)
        {
            float d = AbyssalCinema.DimCurrent * (Glass.Quiet ? 0.55f : 1f);
            var vig = Ink.Art("FX/Vignette");
            batch.Draw(vig, full, new Color(5, 10, 26) * (d * 0.72f));
        }

        if (AbyssalCinema.FlashAlpha > 0.005f && !Glass.Quiet)
        {
            var pixel = Ink.Art("FX/Pixel");
            batch.End();
            batch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
            batch.Draw(pixel, full, AbyssalCinema.FlashColor * (AbyssalCinema.FlashAlpha * 0.36f));
            batch.End();
            batch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);
        }

        if (AbyssalCinema.ImpactFrames > 0 && !Glass.Quiet)
        {
            var pixel = Ink.Art("FX/Pixel");
            bool odd = (AbyssalCinema.ImpactFrames & 1) == 1;
            Color tint = odd ? new Color(255, 246, 212) * 0.45f : new Color(6, 10, 24) * 0.58f;
            batch.Draw(pixel, full, tint);
        }
    }
}
