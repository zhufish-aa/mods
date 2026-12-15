using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Graphics.Effects;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

/// <summary>
/// Divine atmospheric twilight sky with volumetric God Rays, radiant celestial tide-sun orb,
/// orbiting clean golden halo rings, and crisp distant silhouettes (inspired by Fuxi / Nameless Deity).
/// </summary>
public sealed class ReturningSeaSky : CustomSky
{
    public const string Key = "Aftertides:ReturningSeaSky";
    bool active;
    float intensity;
    float time;
    int stage;
    float dawnBlend;

    struct SkyStar { public float X, Y, Scale, Phase; public bool Gold; }
    static readonly SkyStar[] stars = new SkyStar[72];
    static bool seeded;

    static void EnsureStars()
    {
        if (seeded) return;
        seeded = true;
        var rng = new Random(19042026);
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i] = new SkyStar
            {
                X = (float)rng.NextDouble(),
                Y = (float)rng.NextDouble() * 0.72f,
                Scale = 0.35f + (float)rng.NextDouble() * 0.65f,
                Phase = (float)rng.NextDouble() * Tau,
                Gold = (i % 2) == 0
            };
        }
    }

    public override void Activate(Vector2 position, params object[] args)
    {
        active = true;
        EnsureStars();
    }

    public override void Deactivate(params object[] args) => active = false;
    public override void Reset() { active = false; intensity = 0f; dawnBlend = 0f; stage = 0; }
    public override bool IsActive() => active || intensity > 0.005f;

    public override void Update(GameTime gameTime)
    {
        float dt = (float)gameTime.ElapsedGameTime.TotalSeconds;
        time += dt;
        if (active) intensity = Math.Min(1f, intensity + dt * 1.15f);
        else intensity = Math.Max(0f, intensity - dt * 0.75f);

        int foundStage = stage;
        bool dying = false;
        foreach (var n in Main.ActiveNPCs)
        {
            if (n.ModNPC is TideLord { Index: 19 } mirane)
            {
                foundStage = mirane.MiranePhase;
                dying = mirane.MiraneDying;
                break;
            }
        }
        stage = foundStage;
        dawnBlend = MathHelper.Lerp(dawnBlend, dying ? 1f : 0f, dying ? 0.04f : 0.08f);
        EnsureStars();
    }

    public override Color OnTileColor(Color inColor)
    {
        if (intensity <= 0.01f) return inColor;
        Color mood = stage switch
        {
            0 => new Color(172, 192, 226),
            1 => new Color(216, 188, 166),
            _ => new Color(248, 206, 154)
        };
        if (dawnBlend > 0.01f) mood = Color.Lerp(mood, new Color(255, 236, 196), dawnBlend);
        return Color.Lerp(inColor, inColor.MultiplyRGB(mood), intensity * 0.55f);
    }

    public override void Draw(SpriteBatch spriteBatch, float minDepth, float maxDepth)
    {
        if (intensity <= 0.005f || maxDepth < 0f || minDepth >= 0f) return;

        int w = Main.screenWidth, h = Main.screenHeight;
        var glow = Ink.Art("VFX/SoftGlow");
        var flare = Ink.Art("VFX/UE5_AnamorphicFlare");
        var ring = Ink.Art("VFX/UE5_ShockwaveRing");
        var astrolabe = Ink.Art("VFX/UE5_AstrolabeCircle");

        // Pure Additive Divine Light Overlay — preserves Aftertides' original hand-painted TideWindow parallax battle background underneath!
        static Color Add(Color c, float a) => new(c.R, c.G, c.B, (byte)(Math.Clamp(a, 0f, 1f) * 255f));
        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp, DepthStencilState.None, RasterizerState.CullNone);

        Vector2 sunPos = new(w * 0.54f, h * (stage >= 2 ? 0.14f : 0.12f));
        Color sunTint = stage == 0 ? new Color(195, 228, 255) : stage == 1 ? new Color(255, 218, 138) : new Color(255, 192, 128);
        Color rayTint = stage == 0 ? new Color(138, 196, 255) : stage == 1 ? new Color(255, 188, 108) : new Color(255, 152, 112);
        if (dawnBlend > 0.01f)
        {
            sunTint = Color.Lerp(sunTint, new Color(255, 236, 178), dawnBlend);
            rayTint = Color.Lerp(rayTint, new Color(255, 212, 136), dawnBlend);
        }
        float sunPower = stage >= 2 ? 1.15f : stage == 1 ? 0.96f : 0.78f;

        // Subtle warm twilight horizon bloom in Phase 1/2/Dawn without obscuring the painted cathedral & sea background.
        if (stage >= 1 || dawnBlend > 0.02f)
        {
            float horizonAmt = Math.Max(stage == 1 ? 0.24f : stage >= 2 ? 0.30f : 0f, dawnBlend * 0.42f);
            spriteBatch.Draw(glow, new Vector2(w * 0.5f, h * 0.92f), null, Add(rayTint, intensity * horizonAmt), 0f, glow.Size() * 0.5f, new Vector2((w * 1.45f) / glow.Width, (h * 0.75f) / glow.Height), SpriteEffects.None, 0f);
        }

        // Soft ambient celestial bloom around upper sun.
        spriteBatch.Draw(glow, sunPos, null, Add(rayTint, intensity * 0.20f * sunPower), 0f, glow.Size() * 0.5f, (w * 0.80f) / glow.Width, SpriteEffects.None, 0f);

        // Volumetric diagonal God Rays pouring down from the celestial sun (buttery smooth SoftGlow shafts!).
        for (int i = 0; i < 7; i++)
        {
            float fan = (i - 3) * 0.21f + 0.03f * Sin(time * 0.35f + i * 1.3f);
            float rayAngle = PI * 0.5f + fan;
            float rayLen = h * 1.35f;
            float rayW = (i == 3 ? 230f : 140f) * (0.88f + 0.12f * Sin(time * 0.7f + i));
            Vector2 dir = new(Cos(rayAngle), Sin(rayAngle));
            Vector2 mid = sunPos + dir * (rayLen * 0.44f);
            float ra = intensity * (i == 3 ? 0.15f : 0.085f) * sunPower;
            spriteBatch.Draw(glow, mid, null, Add(rayTint, ra), rayAngle, glow.Size() * 0.5f, new Vector2(rayLen / glow.Width, rayW / glow.Height), SpriteEffects.None, 0f);
        }

        // Crisp subtle celestial Astrolabe behind the sun.
        float dialSize = Math.Min(w, h) * (stage >= 2 ? 0.70f : 0.54f);
        spriteBatch.Draw(astrolabe, sunPos, null, Add(sunTint, intensity * (stage >= 2 ? 0.18f : 0.10f)), time * 0.04f, astrolabe.Size() * 0.5f, dialSize / astrolabe.Width, SpriteEffects.None, 0f);

        // Radiant Celestial Tide-Sun Orb + clean orbiting golden ring.
        float orbScale = (stage >= 2 ? 290f : stage == 1 ? 205f : 160f) * (1f + 0.03f * Sin(time * 2.2f));
        spriteBatch.Draw(glow, sunPos, null, Add(sunTint, intensity * 0.68f), 0f, glow.Size() * 0.5f, orbScale / glow.Width, SpriteEffects.None, 0f);
        spriteBatch.Draw(glow, sunPos, null, Add(Color.White, intensity * 0.86f), 0f, glow.Size() * 0.5f, (orbScale * 0.52f) / glow.Width, SpriteEffects.None, 0f);
        spriteBatch.Draw(flare, sunPos, null, Add(Color.White, intensity * 0.54f * sunPower), 0f, flare.Size() * 0.5f, (orbScale * 1.45f) / flare.Width, SpriteEffects.None, 0f);
        if (stage >= 1)
        {
            Vector2 ringPos = sunPos + new Vector2(Cos(time * 0.35f) * 32f, Sin(time * 0.35f) * 14f);
            spriteBatch.Draw(ring, ringPos, null, Add(sunTint, intensity * (stage >= 2 ? 0.42f : 0.24f)), time * 0.2f, ring.Size() * 0.5f, (orbScale * 0.95f) / ring.Width, SpriteEffects.None, 0f);
        }

        // Delicate twinkling upper-sky stars.
        if (!Glass.Quiet)
        {
            for (int i = 0; i < stars.Length; i++)
            {
                ref readonly var s = ref stars[i];
                float tw = 0.35f + 0.65f * Sin(time * 2.4f + s.Phase);
                Color sc = s.Gold ? new Color(255, 240, 192) : new Color(210, 236, 255);
                spriteBatch.Draw(flare, new Vector2(s.X * w, s.Y * h), null, Add(sc, intensity * tw * 0.40f), 0f, flare.Size() * 0.5f, 0.035f * s.Scale, SpriteEffects.None, 0f);
            }
        }

        spriteBatch.End();
        spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, RasterizerState.CullNone);
    }

    public override float GetCloudAlpha() => MathHelper.Lerp(1f, 0.28f, intensity);
}

public sealed class ReturningSeaScene : ModSceneEffect
{
    public override void Load()
    {
        if (!Main.dedServ)
            SkyManager.Instance[ReturningSeaSky.Key] = new ReturningSeaSky();
    }

    public override SceneEffectPriority Priority => SceneEffectPriority.BossHigh;

    public override bool IsSceneEffectActive(Player player)
    {
        foreach (var n in Main.ActiveNPCs)
            if (n.ModNPC is TideLord { Index: 19 } mirane && !mirane.MiraneGone) return true;
        return false;
    }

    public override void SpecialVisuals(Player player, bool isActive)
    {
        if (Main.dedServ) return;
        if (isActive)
        {
            if (!SkyManager.Instance[ReturningSeaSky.Key].IsActive())
                SkyManager.Instance.Activate(ReturningSeaSky.Key, player.Center);
        }
        else if (SkyManager.Instance[ReturningSeaSky.Key].IsActive())
        {
            SkyManager.Instance.Deactivate(ReturningSeaSky.Key);
        }
    }
}
