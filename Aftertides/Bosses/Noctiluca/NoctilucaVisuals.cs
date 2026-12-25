using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

/// <summary>
/// 100% bespoke bioluminescent abyssal-lotus visuals for Boss 16 (Noctiluca / 夜光莲),
/// built EXCLUSIVELY from Boss 16's native grayscale masks (WaterOpal, ChoirLotus, Stamen,
/// Sepal, Calyx, Moonbud, Petal) + user's new CausticLotus & LotusTendril masks via TideFX!
/// </summary>
public abstract partial class TideLord
{
    internal void NoctilucaBackdrop(Vector2 camera)
    {
        Vector2 p = C - camera;
        float t = Main.GlobalTimeWrappedHourly;
        float op = NPC.Opacity;
        if (op <= 0.01f) return;

        Spectrum primary = Phase switch
        {
            0 => NoctilucaPal.Jade,
            1 => NoctilucaPal.Sakura,
            _ => NoctilucaPal.Opal
        };
        Spectrum secondary = Phase switch
        {
            0 => NoctilucaPal.Sakura,
            1 => NoctilucaPal.Jade,
            _ => NoctilucaPal.Sakura
        };

        // 1. Living Underwater Caustic Lotus Halo & Guarding Sepals behind Noctiluca
        if (noctilucaDeath < 0 && op > 0.12f)
        {
            float baseR = Phase switch { 0 => 226f, 1 => 256f, _ => 296f };
            float breath = 1f + 0.04f * Sin(t * 2.8f);

            // Soft deep-sea ink backing so glowing pearl-jade petals stay razor-sharp
            TideFX.Stamp(Sigil.SmokePuff, p, new(baseR * 1.15f, baseR * 1.05f), t * 0.14f, NoctilucaPal.AbyssInk, 0.56f * op, t * 0.35f);

            // User's brand-new CausticLotus underwater water-ripple ring!
            TideFX.Stamp(Sigil.CausticLotus, p, new(baseR * breath), t * (Phase >= 2 ? 0.34f : 0.18f),
                primary, (Phase >= 2 ? 0.78f : 0.56f) * op, t * 0.55f);
            if (Phase >= 1)
                TideFX.Stamp(Sigil.CausticLotus, p, new(baseR * 0.74f * breath), -t * 0.26f,
                    secondary, 0.54f * op, -t * 0.65f);

            // Flanking gently swaying cupped Sepal leaves framing Noctiluca's silhouette
            for (int side = -1; side <= 1; side += 2)
            {
                float sway = 0.14f * Sin(t * 2.3f + side * 1.1f);
                Vector2 leafPos = p + new Vector2(side * baseR * 0.38f, 18f + 10f * Cos(t * 2.1f + side));
                TideFX.Stamp(Sigil.Sepal, leafPos, new(baseR * 0.56f, baseR * 0.64f),
                    side * (0.42f + sway), NoctilucaPal.Jade, 0.68f * op, t * 0.5f * side, 0f, false, side < 0);
            }

            // Flowing LotusTendril living halo ribbon trailing behind Noctiluca's lower tendrils
            const int tendPts = 11;
            Span<Vector2> haloArc = stackalloc Vector2[tendPts];
            for (int i = 0; i < tendPts; i++)
            {
                float u = i / (float)(tendPts - 1);
                float a = MathHelper.Lerp(0.35f, PI - 0.35f, u) + 0.12f * Sin(t * 2.2f);
                float r = baseR * 0.52f + 12f * Sin(u * PI * 3f + t * 3.5f);
                haloArc[i] = p + new Vector2(Cos(a) * r, Sin(a) * r * 0.85f);
            }
            TideFX.Ribbon(haloArc, 24f, secondary, 0.64f * op, t * 1.8f, 0f, Sigil.LotusTendril, false);
        }

        // 2. State-Specific Botanical Staging
        if (noctilucaState == NoctilucaState.PetalVortex)
        {
            float env = Sin(PI * Unit(noctilucaTick / 118f));
            float pop = EaseOutExpo(noctilucaTick / 18f);
            TideFX.Stamp(Sigil.ChoirLotus, p + new Vector2(0, -18f), new(360f * pop, 340f * pop),
                Sin(t * 1.8f) * 0.14f, NoctilucaPal.Sakura, 0.72f * env * op, t * 0.6f);
            TideFX.Stamp(Sigil.Stamen, p, new(290f * pop), t * 0.55f * noctilucaSide,
                NoctilucaPal.Jade, 0.60f * env * op, -t * 0.7f);
        }
        else if (noctilucaState == NoctilucaState.OpalPrism)
        {
            float env = EaseOutExpo(noctilucaTick / 20f) * (1f - Unit((noctilucaTick - 122f) / 20f));
            float pulse = 1f + 0.04f * Sin(t * 4.2f);
            TideFX.Stamp(Sigil.WaterOpal, p, new(360f * pulse), Sin(t * 1.4f) * 0.08f, NoctilucaPal.Opal, 0.84f * env * op, t * 0.65f);
            TideFX.Stamp(Sigil.CausticLotus, p, new(420f * pulse), t * 0.42f * noctilucaSide, NoctilucaPal.Sakura, 0.76f * env * op, t * 0.9f);
        }
        else if (noctilucaState == NoctilucaState.GrandBloom)
        {
            // Act III Centerpiece: Millennial Abyssal Full Bloom (WaterOpal + 5 orbiting ChoirLotus + dual CausticLotus!)
            float env = EaseOutExpo(noctilucaTick / 22f) * (1f - Unit((noctilucaTick - 170f) / 22f));
            float pulse = 1f + 0.045f * Sin(t * 4.5f);
            TideFX.Stamp(Sigil.SmokePuff, p, new(520f * pulse), t * 0.2f, NoctilucaPal.AbyssInk, 0.58f * env, t);
            TideFX.Stamp(Sigil.CausticLotus, p, new(490f * pulse), t * 0.36f * noctilucaSide, NoctilucaPal.Jade, 0.82f * env, t * 0.9f);
            TideFX.Stamp(Sigil.CausticLotus, p, new(345f * pulse), -t * 0.52f * noctilucaSide, NoctilucaPal.Sakura, 0.76f * env, -t);
            TideFX.Stamp(Sigil.WaterOpal, p, new(330f * pulse), Sin(t * 1.6f) * 0.10f, NoctilucaPal.Opal, 0.88f * env, t * 0.7f);
            for (int k = 0; k < 5; k++)
            {
                float a = k * Tau / 5f + t * 0.48f * noctilucaSide;
                Vector2 bp = p + U(a) * (205f * pulse);
                TideFX.Stamp(Sigil.ChoirLotus, bp, new(118f * pulse), a + PI * 0.5f,
                    (k & 1) == 0 ? NoctilucaPal.Sakura : NoctilucaPal.Jade, 0.74f * env, t + k * 0.4f);
            }
        }
        else if (noctilucaState == NoctilucaState.PhaseShift)
        {
            float env = Sin(PI * Unit(noctilucaTick / 42f));
            float pop = EaseOutExpo(noctilucaTick / 14f);
            TideFX.Stamp(Sigil.WaterOpal, p, new(430f * pop), 0f, NoctilucaPal.Opal, 0.84f * env, t);
            TideFX.Stamp(Sigil.CausticLotus, p, new(490f * pop), t * 0.85f, primary, 0.86f * env, t);
        }

        // 3. Death Finale: Petals Ascending to the Ocean Surface
        if (noctilucaDeath >= 0)
        {
            float u = Unit(noctilucaDeath / 84f);
            float expand = 210f + 370f * EaseOutExpo(u);
            float fade = 1f - EaseInOutQuint((noctilucaDeath - 58) / 30f);
            float burn = EaseInCubic((noctilucaDeath - 42) / 48f);
            TideFX.Stamp(Sigil.SmokePuff, p, new(expand * 1.05f), t * 0.3f, NoctilucaPal.AbyssInk, 0.56f * fade, t, burn);
            TideFX.Stamp(Sigil.CausticLotus, p, new(expand), t * (1.2f + 2.4f * u), NoctilucaPal.Sakura, 0.88f * fade, t * 1.6f, burn);
            TideFX.Stamp(Sigil.WaterOpal, p - new Vector2(0, 60f * u), new(expand * 0.78f), 0f, NoctilucaPal.Opal, 0.86f * fade, -t, burn);
        }
    }

    internal void NoctilucaFigure(SpriteBatch batch, Texture2D tex, Rectangle src, SpriteEffects fx, Vector2 camera, Color drawColor)
    {
        float t = Main.GlobalTimeWrappedHourly;
        float op = NPC.Opacity;
        if (op <= 0.01f) return;

        float pulse = 1f + 0.028f * Sin(t * 3.1f);
        Vector2 scale = new Vector2(pulse, 2f - pulse) * (NPC.scale * 1.50f);
        Vector2 origin = src.Size() * 0.5f;
        float rot = NPC.rotation;
        Vector2 screenPos = C - camera;

        if (dash || NPC.velocity.LengthSquared() > 130f)
        {
            for (int i = 5; i >= 1; i--)
            {
                Vector2 ghostPos = C - NPC.velocity * (i * 0.52f) - camera;
                Color tint = (i & 1) == 0 ? new Color(255, 148, 206, 0) : new Color(64, 232, 210, 0);
                batch.Draw(tex, ghostPos, src, tint * (0.40f * (1f - i / 6f) * op), rot, origin, scale * (1f + i * 0.02f), fx, 0f);
            }
        }

        if (noctilucaDeath >= 0 && noctilucaDeath < 68)
        {
            float shake = 2.6f + noctilucaDeath * 0.11f;
            screenPos += new Vector2(Sin(noctilucaDeath * 1.8f) * shake, Cos(noctilucaDeath * 2.1f) * shake);
        }

        batch.Draw(tex, screenPos, src, Color.White * op, rot, origin, scale, fx, 0f);

        // Luminous nacre pearl core gleam nestled right inside Noctiluca's open petals
        if (noctilucaDeath < 68 && op > 0.25f)
        {
            Spectrum coreTone = Phase >= 2 ? NoctilucaPal.Opal : (Phase == 1 ? NoctilucaPal.Sakura : NoctilucaPal.Jade);
            float gleam = 0.76f + 0.24f * Sin(t * 4.8f);
            Vector2 pearlPos = screenPos + new Vector2(0f, -24f);
            TideFX.Stamp(Sigil.SharpSpark, pearlPos, new(62f * gleam, 16f * gleam), rot, coreTone, 0.74f * op, t);
        }
    }
}
