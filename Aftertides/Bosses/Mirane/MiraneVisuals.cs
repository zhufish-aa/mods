using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

/// <summary>
/// Clean, silky, luminous UE5 visual presentation for Mirane, the Returning Sea (LastTide, Index 19).
/// Inspired by high-clarity luxury anime/Brotato/WotG VFX: razor-sharp astrolabes, flowing silk energy strands,
/// twinkling 4-point star sparkles, restrained negative space, and zero muddy black-noise clutter.
/// </summary>
public abstract partial class TideLord
{
    internal void MiraneBackdrop(Vector2 camera)
    {
        Vector2 p = C - camera;
        float t = Main.GlobalTimeWrappedHourly;
        float op = NPC.Opacity;
        if (op <= 0.01f) return;

        Spectrum primary = Phase switch
        {
            0 => AbyssalCinema.AbyssalAzure,
            1 => AbyssalCinema.SolarGold,
            _ => AbyssalCinema.CrimsonToll
        };
        if (miraneDeath >= 0) primary = AbyssalCinema.DawnGold;

        // 1. Delicate, razor-sharp celestial astrolabe halo framing Mirane (tight, crisp, never cluttered!).
        float haloRadius = Phase switch { 0 => 132f, 1 => 152f, _ => 170f };
        if (miraneState == MiraneState.Intro) haloRadius *= EaseOutExpo(miraneTick / 90f);
        else if (miraneState == MiraneState.PhaseTransition) haloRadius *= 1f + 0.35f * Sin(PI * Unit(miraneTick / 130f));
        else if (miraneDeath >= 0) haloRadius *= 1f + 0.45f * EaseOutExpo(miraneDeath / 140f);

        float haloAlpha = (miraneExhausted ? 0.25f : 0.48f) * op;
        AbyssalCinema.DrawAstrolabe(p, haloRadius, t * (Phase >= 1 ? -0.32f : 0.20f), primary, haloAlpha, t * 0.4f, miraneDeath >= 0 ? Unit((miraneDeath - 80) / 85f) * 0.9f : 0f, true);

        // 2. Silky flowing orbiting energy ribbons + tiny 4-point twinkling stars around Mirane (clean luxury aura!).
        if (miraneDeath < 0 && op > 0.25f)
        {
            int strands = Phase >= 1 ? 3 : 2;
            Span<Vector2> curve = stackalloc Vector2[10];
            for (int s = 0; s < strands; s++)
            {
                float baseA = t * (1.25f + s * 0.25f) + s * (Tau / strands);
                for (int i = 0; i < 10; i++)
                {
                    float u = i / 9f;
                    float a = baseA + u * 1.45f;
                    float r = (86f + Phase * 14f) + 22f * Sin(u * PI * 2f + t * 2f + s);
                    curve[i] = p + new Vector2(Cos(a) * r, Sin(a) * r * 0.68f);
                }
                AbyssalCinema.DrawSilkStrand(curve, 11f, s == 0 ? AbyssalCinema.SolarGold : primary, 0.56f * op, false);
                // Twinkling star at strand tip
                AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", curve[9], new Vector2(36f, 24f), baseA * 0.2f, AbyssalCinema.SolarGold.Core, 0.72f * op, true);
            }
        }

        // 3. Soft translucent swirling aura in Phase 1/2 (kept gentle so Mirane's wings stay crisp!).
        if (Phase >= 1 && miraneDeath < 0)
            AbyssalCinema.DrawVortex(p, 112f + 10f * Sin(t * 2.8f), t * 1.4f, primary, 0.34f * op, t);

        // 4. State-specific clean staging VFX.
        if (miraneState == MiraneState.Intro && miraneTick < 96)
        {
            float u = miraneTick / 96f;
            AbyssalCinema.DrawVortex(p, MathHelper.Lerp(260f, 68f, EaseInCubic(u)), -u * 5f, AbyssalCinema.AbyssalAzure, 0.55f * u, t);
        }
        else if (miraneState == MiraneState.PhaseTransition && miraneTick < 92)
        {
            float u = miraneTick / 92f;
            AbyssalCinema.DrawVortex(p, MathHelper.Lerp(320f, 64f, EaseInCubic(u)), -u * 7f, Phase >= 2 ? AbyssalCinema.CrimsonToll : AbyssalCinema.SolarGold, 0.65f * u, t);
        }
        else if (miraneState == MiraneState.UndertowSurge)
        {
            float surgeAlpha = Sin(PI * Unit(miraneTick / 158f));
            AbyssalCinema.DrawVortex(p + new Vector2(-miraneSide * 68f, 0), 124f, t * 3.4f * -miraneSide, AbyssalCinema.AbyssalAzure, 0.58f * surgeAlpha, t);
        }
        else if (miraneState == MiraneState.AstrolabeRay)
        {
            float u = Unit(miraneTick / 134f);
            float fade = u > 0.78f ? (u - 0.78f) / 0.22f : 0f;
            AbyssalCinema.DrawAstrolabe(Mark - camera, 440f * EaseOutExpo(u * 4f), t * 0.16f * miraneSide, AbyssalCinema.SolarGold, 0.52f * (1f - fade), t, fade, true);
        }
        else if (miraneState == MiraneState.MeridianFlash)
        {
            int seg = 28 + 18 + 12;
            int local = miraneTick % seg;
            if (local < 28)
                AbyssalCinema.DrawTelegraphLine(miraneDashFrom - camera, miraneDashTo - camera, local / 28f, 34f, AbyssalCinema.SolarGold);
        }
        else if (miraneState == MiraneState.MirrorDuet && miranePhantomLive)
        {
            int seg = 26 + 17 + 11;
            int local = miraneTick % seg;
            if (local < 26)
            {
                float u = local / 26f;
                AbyssalCinema.DrawTelegraphLine(miraneDashFrom - camera, miraneDashTo - camera, u, 32f, AbyssalCinema.AbyssalAzure);
                Vector2 phEnd = miranePhantom + To(Mark - miranePhantom) * 1050f;
                AbyssalCinema.DrawTelegraphLine(miranePhantom - camera, phEnd - camera, u, 32f, AbyssalCinema.SolarGold);
            }
            AbyssalCinema.DrawAstrolabe(miranePhantom - camera, 96f, -t * 1.2f, AbyssalCinema.SolarGold, 0.45f, t, 0f, false);
        }
        else if (miraneState == MiraneState.PendulumCataclysm)
        {
            // Blazing Fuxi-grade Celestial Sun Orb hovering above the arena radiating the Solar Judgment Fan!
            float env = Sin(PI * Unit(miraneTick / 225f));
            float sunR = (130f + 16f * Sin(t * 4.5f)) * EaseOutExpo(miraneTick / 28f);
            AbyssalCinema.DrawCelestialSun(Mark - camera, sunR, t * 0.9f, AbyssalCinema.SolarGold, 0.94f * env);
        }

        // 5. Phase 2 Celestial Arena Perimeter: CLEAN delicate golden star-ring markers (NEVER a giant muddy blob!).
        if (miraneArenaLive && miraneDeath < 0)
        {
            Vector2 ac = miraneArena - camera;
            const int pillars = 24;
            const float ringR = 950f;
            for (int i = 0; i < pillars; i++)
            {
                float a0 = t * 0.08f + i * (Tau / pillars);
                float a1 = a0 + (Tau / pillars) * 0.72f;
                Vector2 p0 = ac + new Vector2(Cos(a0), Sin(a0)) * ringR;
                Vector2 p1 = ac + new Vector2(Cos(a1), Sin(a1)) * ringR;
                if (!TideFX.InRange(p0, 260f) && !TideFX.InRange(p1, 260f)) continue;
                Vector2 mid = (p0 + p1) * 0.5f;
                float segLen = Vector2.Distance(p0, p1);
                float rot = (p1 - p0).ToRotation();
                AbyssalCinema.QueueCard("VFX/UE5_BeamRibbon", mid, new Vector2(segLen, 18f), rot, AbyssalCinema.SolarGold.Body, 0.36f, false);
                AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", p0, new Vector2(46f, 34f), a0, AbyssalCinema.SolarGold.Core, 0.55f + 0.25f * Sin(t * 4f + i), false);
            }
        }
    }

    internal void MiraneFigure(SpriteBatch batch, Texture2D tex, Rectangle src, SpriteEffects fx, Vector2 camera, Color drawColor)
    {
        float t = Main.GlobalTimeWrappedHourly;
        float op = NPC.Opacity;
        if (op <= 0.01f) return;

        float breathe = Sin(t * 3.2f);
        float stretchX = 1f + 0.022f * breathe;
        float stretchY = 1f - 0.018f * breathe;
        if (dash) { stretchX *= 1.12f; stretchY *= 0.90f; }
        else if (miraneExhausted) { stretchX *= 0.96f; stretchY *= 0.94f + 0.03f * Sin(t * 7f); }

        Vector2 scale = new Vector2(stretchX, stretchY) * (NPC.scale * 1.56f);
        Vector2 origin = src.Size() * 0.5f;
        float tilt = NPC.rotation + 0.028f * Sin(t * 2.3f);

        // Clean translucent afterimages during dashes.
        if (dash)
        {
            for (int i = 5; i >= 1; i--)
            {
                Vector2 ghostPos = C - NPC.velocity * (i * 0.45f) - camera;
                Color ghostTint = (Phase >= 1 ? new Color(255, 214, 130, 0) : new Color(110, 218, 255, 0)) * (0.36f * (1f - i / 6f) * op);
                batch.Draw(tex, ghostPos, src, ghostTint, tilt, origin, scale * (1f + i * 0.02f), fx, 0f);
            }
        }

        // Luminous Golden Phantom during MirrorDuet.
        if (miranePhantomLive && miraneDeath < 0)
        {
            Color phTint = new Color(255, 224, 148, 175) * (0.80f * op);
            batch.Draw(tex, miranePhantom - camera, src, phTint, -tilt, origin, scale * 0.96f, SpriteEffects.FlipHorizontally, 0f);
        }

        // Main Mirane body.
        Color bodyTint = miraneExhausted
            ? Color.Lerp(drawColor, new Color(255, 214, 178), 0.72f)
            : Color.Lerp(drawColor, new Color(242, 246, 255), 0.82f);
        batch.Draw(tex, C - camera, src, bodyTint * op, tilt, origin, scale, fx, 0f);

        // Delicate chest starlight accent during climax casts.
        if (miraneDeath < 0 && (miraneState is MiraneState.PhaseTransition or MiraneState.AbyssalLaserSweep or MiraneState.TwelveTolls))
        {
            float pulse = 0.65f + 0.35f * Sin(t * 7f);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", C - camera, new Vector2(128f, 64f) * pulse, tilt, Phase >= 2 ? AbyssalCinema.CrimsonToll.Core : AbyssalCinema.SolarGold.Core, 0.72f * op, true);
        }
    }

    internal static void DawnBag(Vector2 p, int age, int id)
    {
        float u = Unit(age / 90f);
        float a = Sin(PI * u);
        if (a <= 0.01f) return;
        float t = Main.GlobalTimeWrappedHourly;
        AbyssalCinema.DrawAstrolabe(p, 74f * EaseOutExpo(u * 2f), t * 0.8f, AbyssalCinema.DawnGold, 0.72f * a, t * 0.5f, u * 0.5f, false);
        AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", p, new Vector2(160f, 64f) * a, 0f, AbyssalCinema.DawnGold.Core, 0.85f * a, true);
    }
}
