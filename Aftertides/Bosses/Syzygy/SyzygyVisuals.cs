using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

/// <summary>
/// Full-scale, composed, endgame Solar-Lunar Taiji visuals for Boss 19 (Syzygy).
/// Massive luminous Aphelion/Noctant celestial wheels, 340px separated Solar/Lunar Spirit Koi,
/// 5-layer converging rail telegraphs (ZERO jagged polylines, ZERO dark square artifacts, ZERO black soot mud!).
/// </summary>
public abstract partial class TideLord
{
    internal void SyzygyBackdrop(Vector2 camera)
    {
        Vector2 p = C - camera;
        float t = Main.GlobalTimeWrappedHourly;
        float op = NPC.Opacity;
        if (op <= 0.01f) return;

        // 1. Rich glowing Solar-Gold & Lunar-Azure Taiji aura framing Syzygy's twin koi body!
        if (syzygyDeath < 0 && op > 0.2f)
        {
            float baseR = Phase >= 2 ? 156f : 128f;
            AbyssalCinema.QueueCard("VFX/SoftGlow", p, new Vector2(baseR * 2.5f), 0f, Phase >= 1 ? AbyssalCinema.SolarGold.Edge : AbyssalCinema.AbyssalAzure.Edge, 0.28f * op, false);
            AbyssalCinema.DrawAstrolabe(p, baseR * 1.15f, t * 0.24f, Phase >= 2 ? AbyssalCinema.DawnGold : AbyssalCinema.SolarGold, 0.42f * op, t, 0f, false);

            Span<Vector2> solArc = stackalloc Vector2[12];
            Span<Vector2> lunArc = stackalloc Vector2[12];
            float spin = t * 1.65f;
            for (int i = 0; i < 12; i++)
            {
                float u = i / 11f;
                float a = spin + u * 2.25f;
                float r = baseR + 14f * Sin(u * PI * 2f + t * 2.2f);
                solArc[i] = p + new Vector2(Cos(a) * r, Sin(a) * r);
                lunArc[i] = p + new Vector2(Cos(a + PI) * r, Sin(a + PI) * r);
            }
            AbyssalCinema.DrawSilkStrand(solArc, 16f, AbyssalCinema.SolarGold, 0.72f * op, false);
            AbyssalCinema.DrawSilkStrand(lunArc, 16f, AbyssalCinema.AbyssalAzure, 0.72f * op, false);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", solArc[11], new Vector2(54f, 32f), spin * 0.2f, AbyssalCinema.SolarGold.Core, 0.88f * op, true);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", lunArc[11], new Vector2(54f, 32f), spin * 0.2f, AbyssalCinema.AbyssalAzure.Core, 0.88f * op, true);
        }

        // 2. Full-scale state-specific architectural staging visuals!
        if (syzygyState == SyzygyState.SolarSundial)
        {
            float env = Sin(PI * Unit(syzygyTick / 154f));
            float pop = EaseOutExpo(syzygyTick / 16f);
            Vector2 mc = Mark - camera;
            AbyssalCinema.QueueCard("VFX/SoftGlow", mc, new Vector2(720f * pop), 0f, AbyssalCinema.SolarGold.Edge, 0.36f * env, false);
            AbyssalCinema.DrawAstrolabe(mc, 460f * pop, t * 0.26f * syzygySide, AbyssalCinema.SolarGold, 0.74f * env, t, 0f, true);
            AbyssalCinema.QueueCard("VFX/Aphelion", mc, new Vector2(440f * pop), -t * 0.48f, AbyssalCinema.SolarGold.Body, 0.78f * env, false);
            AbyssalCinema.QueueCard("VFX/Aphelion", mc, new Vector2(390f * pop), t * 0.35f, AbyssalCinema.SolarGold.Core, 0.52f * env, false);
        }
        else if (syzygyState == SyzygyState.LunarTide)
        {
            float env = Sin(PI * Unit(syzygyTick / 184f));
            float pop = EaseOutExpo(syzygyTick / 18f);
            Vector2 mc = Mark - camera;
            AbyssalCinema.QueueCard("VFX/SoftGlow", mc, new Vector2(680f * pop), 0f, AbyssalCinema.AbyssalAzure.Edge, 0.40f * env, false);
            AbyssalCinema.DrawAstrolabe(mc, 420f * pop, -t * 0.22f * syzygySide, AbyssalCinema.AbyssalAzure, 0.62f * env, t, 0f, true);
            AbyssalCinema.QueueCard("VFX/Noctant", mc, new Vector2(390f * pop), t * 0.38f * syzygySide, AbyssalCinema.AbyssalAzure.Body, 0.88f * env, false);
            AbyssalCinema.QueueCard("VFX/Noctant", mc, new Vector2(330f * pop), -t * 0.54f * syzygySide, AbyssalCinema.AbyssalAzure.Core, 0.65f * env, false);
        }
        else if (syzygyState == SyzygyState.TaijiLeap)
        {
            // Clean 5-layer converging rail telegraphs for the two cross-arena Eclipse Twin Dives (ZERO broken white polylines!)
            const int seg = 32 + 22 + 12;
            int local = syzygyTick % seg;
            if (local < 32)
            {
                float u = local / 32f;
                Vector2 solEnd = syzygyAnchorA + To(Mark - syzygyAnchorA) * 1250f;
                Vector2 lunEnd = syzygyAnchorB + To(Mark - syzygyAnchorB) * 1250f;
                AbyssalCinema.DrawTelegraphLine(syzygyAnchorA - camera, solEnd - camera, u, 48f, AbyssalCinema.SolarGold);
                AbyssalCinema.DrawTelegraphLine(syzygyAnchorB - camera, lunEnd - camera, u, 48f, AbyssalCinema.AbyssalAzure);
            }
        }
        else if (syzygyState == SyzygyState.DualAstrolabe)
        {
            float env = Sin(PI * Unit(syzygyTick / 160f));
            float pop = EaseOutExpo(syzygyTick / 18f);
            Vector2 a = syzygyAnchorA - camera;
            Vector2 b = syzygyAnchorB - camera;
            // Left blazing Solar Wheel + Right blazing Lunar Wheel spanning the entire viewport!
            AbyssalCinema.QueueCard("VFX/SoftGlow", a, new Vector2(560f * pop), 0f, AbyssalCinema.SolarGold.Edge, 0.38f * env, false);
            AbyssalCinema.DrawAstrolabe(a, 340f * pop, t * 0.68f, AbyssalCinema.SolarGold, 0.82f * env, t, 0f, true);
            AbyssalCinema.QueueCard("VFX/Aphelion", a, new Vector2(310f * pop), -t * 0.85f, AbyssalCinema.SolarGold.Body, 0.82f * env, false);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", a, new Vector2(220f, 120f) * pop, t * 0.2f, AbyssalCinema.SolarGold.Core, 0.86f * env, true);

            AbyssalCinema.QueueCard("VFX/SoftGlow", b, new Vector2(560f * pop), 0f, AbyssalCinema.AbyssalAzure.Edge, 0.38f * env, false);
            AbyssalCinema.DrawAstrolabe(b, 340f * pop, -t * 0.68f, AbyssalCinema.AbyssalAzure, 0.82f * env, t, 0f, true);
            AbyssalCinema.QueueCard("VFX/Noctant", b, new Vector2(310f * pop), t * 0.85f, AbyssalCinema.AbyssalAzure.Body, 0.86f * env, false);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", b, new Vector2(220f, 120f) * pop, -t * 0.2f, AbyssalCinema.AbyssalAzure.Core, 0.86f * env, true);
        }
        else if (syzygyState is SyzygyState.TotalityCorona or SyzygyState.EclipseRest)
        {
            // Act III centerpiece: Massive 520px blazing Total Eclipse Astrolabe + 480px Aphelion Platinum-Gold Corona!
            float env = syzygyState == SyzygyState.EclipseRest ? 0.58f : EaseOutExpo(syzygyTick / 22f);
            float pulse = 1f + 0.045f * Sin(t * 4.5f);
            AbyssalCinema.QueueCard("VFX/SoftGlow", p, new Vector2(780f * pulse), 0f, AbyssalCinema.SolarGold.Edge, 0.45f * env, false);
            AbyssalCinema.DrawAstrolabe(p, 520f * pulse, t * 0.18f * syzygySide, AbyssalCinema.DawnGold, 0.72f * env, t, 0f, true);
            AbyssalCinema.QueueCard("VFX/Aphelion", p, new Vector2(480f * pulse), t * 0.58f, AbyssalCinema.DawnGold.Body, 0.94f * env, false);
            AbyssalCinema.QueueCard("VFX/Aphelion", p, new Vector2(430f * pulse), -t * 0.44f, AbyssalCinema.DawnGold.Core, 0.76f * env, false);
            AbyssalCinema.QueueCard("VFX/Noctant", p, new Vector2(340f * pulse), -t * 0.34f, AbyssalCinema.AbyssalAzure.Body, 0.62f * env, false);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", p, new Vector2(460f, 220f) * pulse, t * 0.15f, AbyssalCinema.DawnGold.Core, 0.88f * env, true);
        }

        // 3. MASSIVE 340px Separated Twin Solar & Lunar Spirit Koi Entity Projections (majestic full-screen grandeur!)
        if (syzygyTwinLive)
        {
            Vector2 sp = syzygySolPos - camera;
            Vector2 lp = syzygyLunaPos - camera;
            float finWave = 1f + 0.09f * Sin(t * 9f);
            Vector2 koiSz = new(340f, 340f * finWave);

            Vector2 sd = U(syzygySolRot), spPerp = new(-sd.Y, sd.X);
            Vector2 ld = U(syzygyLunaRot), lpPerp = new(-ld.Y, ld.X);
            Span<Vector2> solTail = stackalloc Vector2[8];
            Span<Vector2> lunTail = stackalloc Vector2[8];
            for (int i = 0; i < 8; i++)
            {
                float d = i * 38f;
                solTail[i] = sp - sd * d + spPerp * (Sin(t * 7.5f - i * 0.8f) * (i * 6.5f));
                lunTail[i] = lp - ld * d + lpPerp * (Sin(t * 7.5f - i * 0.8f) * (i * 6.5f));
            }
            AbyssalCinema.DrawSilkStrand(solTail, 44f, AbyssalCinema.SolarGold, 0.86f, false);
            AbyssalCinema.DrawSilkStrand(lunTail, 44f, AbyssalCinema.AbyssalAzure, 0.86f, false);

            // Giant Blazing Solar Spirit Koi
            AbyssalCinema.QueueCard("VFX/SoftGlow", sp, new Vector2(320f), 0f, AbyssalCinema.SolarGold.Edge, 0.52f, false);
            AbyssalCinema.QueueCard("VFX/Solfish", sp, koiSz * 1.05f, syzygySolRot, AbyssalCinema.SolarGold.Edge, 0.65f, true);
            AbyssalCinema.QueueCard("VFX/Solfish", sp, koiSz, syzygySolRot, AbyssalCinema.SolarGold.Body, 0.96f, true);
            AbyssalCinema.QueueCard("VFX/Solfish", sp, koiSz * 0.94f, syzygySolRot, AbyssalCinema.SolarGold.Core, 0.78f, true);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", sp + sd * 54f, new Vector2(148f, 68f), syzygySolRot, AbyssalCinema.SolarGold.Core, 0.92f, true);

            // Giant Blazing Lunar Spirit Koi
            AbyssalCinema.QueueCard("VFX/SoftGlow", lp, new Vector2(320f), 0f, AbyssalCinema.AbyssalAzure.Edge, 0.52f, false);
            AbyssalCinema.QueueCard("VFX/Lunafish", lp, koiSz * 1.05f, syzygyLunaRot, AbyssalCinema.AbyssalAzure.Edge, 0.65f, true);
            AbyssalCinema.QueueCard("VFX/Lunafish", lp, koiSz, syzygyLunaRot, AbyssalCinema.AbyssalAzure.Body, 0.96f, true);
            AbyssalCinema.QueueCard("VFX/Lunafish", lp, koiSz * 0.94f, syzygyLunaRot, AbyssalCinema.AbyssalAzure.Core, 0.78f, true);
            AbyssalCinema.QueueCard("VFX/UE5_AnamorphicFlare", lp + ld * 54f, new Vector2(148f, 68f), syzygyLunaRot, AbyssalCinema.AbyssalAzure.Core, 0.92f, true);
        }
    }

    internal void SyzygyFigure(SpriteBatch batch, Texture2D tex, Rectangle src, SpriteEffects fx, Vector2 camera, Color drawColor)
    {
        float t = Main.GlobalTimeWrappedHourly;
        float op = NPC.Opacity;
        if (op <= 0.01f) return;

        float bodyAlpha = syzygyTwinLive && syzygyDeath < 0 ? op * 0.72f : op;
        float pulse = 1f + 0.028f * Sin(t * 3.4f);
        Vector2 scale = new Vector2(pulse, 2f - pulse) * (NPC.scale * 1.54f);
        Vector2 origin = src.Size() * 0.5f;
        float rot = NPC.rotation;

        if (dash)
        {
            for (int i = 5; i >= 1; i--)
            {
                Vector2 ghostPos = C - NPC.velocity * (i * 0.55f) - camera;
                Color tint = ((i & 1) == 0 ? new Color(255, 214, 128, 0) : new Color(110, 224, 255, 0)) * (0.44f * (1f - i / 6f) * op);
                batch.Draw(tex, ghostPos, src, tint, rot, origin, scale * (1f + i * 0.02f), fx, 0f);
            }
        }

        Color mainTint = syzygyRested ? Color.Lerp(Color.White, new Color(210, 225, 255), 0.25f) : Color.White;
        batch.Draw(tex, C - camera, src, mainTint * bodyAlpha, rot, origin, scale, fx, 0f);
    }
}
