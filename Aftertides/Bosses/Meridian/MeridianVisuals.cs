using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.Filigree;
using static Aftertides.VFXEasing;

namespace Aftertides;

/// <summary>
/// 100% bespoke baroque celestial-cartography visuals for Boss 17 (Meridian / 无北之仪),
/// built EXCLUSIVELY from Boss 17's own hand-crafted shader masks (SextantSail, Noctant,
/// CompassVane, Meridian, Vane, Firmament) via TideFX — ZERO shared UE5_Astrolabe/Shockwave reuse!
/// </summary>
public abstract partial class TideLord
{
    internal void MeridianBackdrop(Vector2 camera)
    {
        Vector2 p = C - camera;
        float t = Main.GlobalTimeWrappedHourly;
        float op = NPC.Opacity;
        if (op <= 0.01f) return;

        Spectrum primary = Phase switch
        {
            0 => Aureole.Winter,
            1 => Aureate,
            _ => Aureole.Summer
        };
        Spectrum secondary = Phase switch
        {
            0 => Frosted,
            1 => Aureole.Winter,
            _ => Aureole.Sulfur
        };

        // 1. Exclusive Baroque Nautical-Astronomy Backdrop behind Meridian's Armillary Sphere
        if (meridianDeath < 0 && op > 0.12f)
        {
            float baseR = Phase switch { 0 => 228f, 1 => 256f, _ => 292f };
            float breath = 1f + 0.035f * Sin(t * 3.1f);

            // Subtle dark indigo-soot backing so bright celestial instruments pop crisply off the starry sky
            TideFX.Stamp(Sigil.SmokePuff, p, new(baseR * 1.15f, baseR * 1.08f), t * 0.18f, Soot, 0.56f * op, t * 0.4f);

            // Boss 17's own gothic 4-pointed Noctant star-compass dial (NOT generic UE5_Astrolabe!)
            TideFX.Stamp(Sigil.Noctant, p, new(baseR * breath), t * (Phase >= 2 ? 0.42f : 0.22f),
                Phase >= 2 ? Aureole.Summer : Aureole.Midnight, (Phase >= 2 ? 0.72f : 0.58f) * op, t * 0.5f);
            TideFX.Stamp(Sigil.Noctant, p, new(baseR * 0.78f * breath), -t * 0.34f,
                primary, (Phase >= 2 ? 0.62f : 0.44f) * op, -t * 0.6f);

            // Twin flanking baroque winged brass SextantSails (the signature Boss 17 silhouette!)
            for (int side = -1; side <= 1; side += 2)
            {
                float orbitAng = t * 0.28f * side + (side < 0 ? -2.25f : 0.88f);
                float sway = 0.09f * Sin(t * 2.4f + side);
                Vector2 sextPos = p + U(orbitAng) * (baseR * 0.44f);
                float sextRot = orbitAng + sway + (side < 0 ? PI * 0.85f : -PI * 0.15f);
                Spectrum sextTone = side < 0 ? secondary : (Phase >= 1 ? Brass : Frosted);
                TideFX.Stamp(Sigil.SextantSail, sextPos, new(baseR * 0.76f, baseR * 0.66f),
                    sextRot, sextTone, 0.74f * op, t * 0.65f * side, 0f, false, side < 0);
            }

            // Counter-swinging crescent Meridian arcs hugging the outer rim
            for (int h = -1; h <= 1; h += 2)
            {
                float arcRot = t * 0.52f * h + (h > 0 ? 0f : PI);
                TideFX.Stamp(Sigil.Meridian, p, new(baseR * 0.96f, baseR * 0.92f),
                    arcRot, h > 0 ? primary : Brass, 0.54f * op, t * 0.8f * h);
            }

            // 2. Diegetic False North Pointer — Boss 17's own clockwork brass Vane pointing to active False North!
            float ptrR = baseR * 0.62f + 18f * meridianNorthFlash;
            Vector2 northDir = U(meridianFalseNorth);
            Vector2 ptrPos = p + northDir * ptrR;
            Spectrum ptrTone = meridianNorthFlash > 0.15f ? Aureole.Summer : Aureate;

            // Curved inked brass bearing arc framing the clockwork pointer
            const int arcPts = 11;
            Span<Vector2> bearingArc = stackalloc Vector2[arcPts];
            for (int i = 0; i < arcPts; i++)
            {
                float a = meridianFalseNorth + MathHelper.Lerp(-0.52f, 0.52f, i / (float)(arcPts - 1));
                bearingArc[i] = p + U(a) * (ptrR - 14f);
            }
            TideFX.Trail(bearingArc, 7f + 6f * meridianNorthFlash, ptrTone, (0.52f + 0.42f * meridianNorthFlash) * op, t * 1.4f);

            // Clockwork mechanical brass Vane arrowhead
            TideFX.Stamp(Sigil.Vane, ptrPos, new(62f + 22f * meridianNorthFlash, 54f + 18f * meridianNorthFlash),
                meridianFalseNorth, ptrTone, (0.86f + 0.14f * meridianNorthFlash) * op, t);

            // Brief fading bearing ink-line when False North snaps!
            if (meridianNorthFlash > 0.05f)
            {
                Vector2 rayEnd = ptrPos + northDir * (290f + 160f * (1f - meridianNorthFlash));
                Pen(ptrPos, rayEnd, 9f * meridianNorthFlash, ptrTone, 0.72f * meridianNorthFlash * op, t * 2f);
                TideFX.Stamp(Sigil.Firmament, ptrPos, new(76f * meridianNorthFlash), meridianFalseNorth,
                    Aureole.Pearl, 0.85f * meridianNorthFlash * op, t);
            }
        }

        // 3. State-Specific Bespoke Baroque Staging (100% Boss 17 native Sigils!)
        if (meridianState == MeridianState.CompassRose)
        {
            float env = Sin(PI * Unit(meridianTick / 115f));
            float pop = EaseOutExpo(meridianTick / 18f);
            TideFX.Stamp(Sigil.Noctant, p, new(370f * pop), t * 0.48f * meridianSide,
                Phase >= 2 ? Aureole.Summer : Frosted, 0.42f * env * op, t * 0.7f);
        }
        else if (meridianState == MeridianState.CoriolisWinds && meridianDeath < 0)
        {
            // Twin floating Celestial Wind-Poles (Noctant dials left & right — ZERO weird horizontal blue line!)
            float env = Sin(PI * Unit(meridianTick / 118f));
            float pop = EaseOutExpo(meridianTick / 16f);
            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 poleWorld = meridianWindAnchor + X(440f * side, 110f * Sin(meridianTick * 0.055f + side));
                Vector2 pole = poleWorld - camera;
                Spectrum poleTone = side < 0 ? Aureole.Winter : Aureate;
                TideFX.Stamp(Sigil.SmokePuff, pole, new(156f * pop), t * 0.4f * side, Soot, 0.55f * env, t);
                TideFX.Stamp(Sigil.Noctant, pole, new(168f * pop, 168f * pop), t * 0.85f * side, poleTone, 0.86f * env, t * side);
                TideFX.Stamp(Sigil.Firmament, pole, new(96f * pop), -t * 0.5f * side, Aureole.Pearl, 0.76f * env, -t);
                Pen(p, pole, 10f * env, poleTone, 0.48f * env, t * 1.5f, 0f, -52f * side);
            }
        }
        else if (meridianState == MeridianState.BurningRhumbLines)
        {
            // Act III Burning Sea Chart: Giant molten Noctant + twin golden SextantSails behind Meridian!
            float env = EaseOutExpo(meridianTick / 22f) * (1f - Unit((meridianTick - 168f) / 22f));
            float pulse = 1f + 0.04f * Sin(t * 4.8f);
            TideFX.Stamp(Sigil.SmokePuff, p, new(490f * pulse), t * 0.25f, Soot, 0.58f * env, t);
            TideFX.Stamp(Sigil.Noctant, p, new(460f * pulse), t * 0.36f * meridianSide, Aureole.Summer, 0.78f * env, t * 0.9f);
            TideFX.Stamp(Sigil.SextantSail, p, new(520f * pulse, 440f * pulse), -t * 0.22f * meridianSide, Aureole.Sulfur, 0.58f * env, -t * 0.7f);
            TideFX.Stamp(Sigil.Noctant, p, new(310f * pulse), -t * 0.58f * meridianSide, Aureate, 0.64f * env, -t);
        }
        else if (meridianState == MeridianState.PhaseShift)
        {
            float env = Sin(PI * Unit(meridianTick / 42f));
            float pop = EaseOutExpo(meridianTick / 14f);
            TideFX.Stamp(Sigil.SextantSail, p, new(520f * pop, 440f * pop), t * 0.65f, primary, 0.74f * env, t);
            TideFX.Stamp(Sigil.Noctant, p, new(410f * pop), -t * 0.9f, Brass, 0.82f * env, -t);
        }

        // 4. Death Finale: Baroque Sextant & Noctant Shatter (ZERO generic shockwave rings!)
        if (meridianDeath >= 0)
        {
            float u = Unit(meridianDeath / 84f);
            float expand = 220f + 380f * EaseOutExpo(u);
            float fade = 1f - EaseInOutQuint((meridianDeath - 58) / 30f);
            float burn = EaseInCubic((meridianDeath - 42) / 48f);
            TideFX.Stamp(Sigil.SmokePuff, p, new(expand * 1.1f), t * 0.5f, Soot, 0.62f * fade, t, burn);
            TideFX.Stamp(Sigil.Noctant, p, new(expand), t * (1.5f + 3.2f * u), Aureole.Summer, 0.88f * fade, t * 1.8f, burn);
            TideFX.Stamp(Sigil.SextantSail, p, new(expand * 0.92f, expand * 0.78f), -t * (1.2f + 2.4f * u), Aureate, 0.80f * fade, -t * 1.5f, burn);
            TideFX.Stamp(Sigil.Firmament, p, new(expand * 0.55f), t * 2.4f, Aureole.Pearl, 0.90f * fade, t, burn);
        }
    }

    internal void MeridianFigure(SpriteBatch batch, Texture2D tex, Rectangle src, SpriteEffects fx, Vector2 camera, Color drawColor)
    {
        float t = Main.GlobalTimeWrappedHourly;
        float op = NPC.Opacity;
        if (op <= 0.01f) return;

        float pulse = 1f + 0.022f * Sin(t * 3.5f);
        Vector2 scale = new Vector2(pulse, 2f - pulse) * (NPC.scale * 1.52f);
        Vector2 origin = src.Size() * 0.5f;
        float rot = NPC.rotation;
        Vector2 screenPos = C - camera;

        // Clean baroque cyan/brass afterimages during rapid sweeps
        if (dash || NPC.velocity.LengthSquared() > 140f)
        {
            for (int i = 5; i >= 1; i--)
            {
                Vector2 ghostPos = C - NPC.velocity * (i * 0.52f) - camera;
                Color tint = Phase >= 2
                    ? new Color(255, 166, 72, 0)
                    : ((i & 1) == 0 ? new Color(255, 210, 118, 0) : new Color(96, 232, 255, 0));
                batch.Draw(tex, ghostPos, src, tint * (0.42f * (1f - i / 6f) * op), rot, origin, scale * (1f + i * 0.018f), fx, 0f);
            }
        }

        if (meridianDeath >= 0 && meridianDeath < 68)
        {
            float shake = 3.2f + meridianDeath * 0.14f;
            screenPos += new Vector2(Sin(meridianDeath * 1.9f) * shake, Cos(meridianDeath * 2.3f) * shake);
        }

        Color bodyTint = Phase >= 2
            ? Color.Lerp(Color.White, new Color(255, 224, 184), 0.16f)
            : Color.White;
        batch.Draw(tex, screenPos, src, bodyTint * op, rot, origin, scale, fx, 0f);

        // Crisp native TideFX eye gleam (NO generic UE5_AnamorphicFlare!)
        if (meridianDeath < 68 && op > 0.25f)
        {
            Spectrum eyeTone = Phase switch
            {
                0 => Aureole.Winter,
                1 => Aureate,
                _ => Aureole.Summer
            };
            float eyePulse = 0.78f + 0.22f * Sin(t * 5.4f);
            TideFX.Stamp(Sigil.SharpSpark, screenPos, new(58f * eyePulse, 14f * eyePulse), rot, eyeTone, 0.72f * op, t);
        }
    }
}
