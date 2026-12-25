using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

/// <summary>
/// Volume 3 Final Boss Opera visuals for Boss 15 (RubyCourt / 绯潮女爵).
/// ZERO copy-paste permanent halo circle behind the boss!
/// Features flowing royal HibiscusTrain skirts, an autonomous Coral Dance Partner phantom (RuchedTrain)
/// dancing in mirrored Pas de Deux symmetry, and grand Cathedral RoseWindowHalo projections ONLY during
/// Phase Shifts, Act III Finale, and the tragic Final Curtsy!
/// </summary>
public abstract partial class TideLord
{
    internal void RubyCourtBackdrop(Vector2 camera)
    {
        Vector2 p = C - camera;
        float t = Main.GlobalTimeWrappedHourly;
        float op = NPC.Opacity;
        if (op <= 0.01f) return;

        // 1. Living Royal Ballgown Train & Flowing Lace Anklets (NO generic permanent circle halo!)
        if (rubyDeath < 0 && op > 0.12f)
        {
            float faceSign = NPC.spriteDirection >= 0 ? -1f : 1f;
            Vector2 trainPos = p + new Vector2(faceSign * 34f, 46f) - NPC.velocity * 1.5f;
            float trainTilt = MathHelper.Clamp(-NPC.velocity.X * 0.028f, -0.52f, 0.52f) + 0.09f * Sin(t * 2.8f);

            TideFX.Stamp(Sigil.SmokePuff, p + new Vector2(0f, 16f), new(185f, 195f), t * 0.14f, RubyPal.VelvetInk, 0.50f * op, t * 0.3f);
            TideFX.Stamp(Sigil.HibiscusTrain, trainPos, new(218f, 174f), trainTilt,
                RubyPal.Vermilion, 0.78f * op, t * 0.72f, 0f, false, NPC.spriteDirection < 0);

            // Delicate floating CoralLaceRibbon sash trailing gracefully behind RubyCourt's waltz motion!
            const int sashPts = 10;
            Span<Vector2> sash = stackalloc Vector2[sashPts];
            Vector2 drift = NPC.velocity.LengthSquared() > 4f ? -NPC.velocity.SafeNormalize(Vector2.UnitX) : new Vector2(faceSign, 0.2f);
            Vector2 perp = new(-drift.Y, drift.X);
            for (int i = 0; i < sashPts; i++)
            {
                float u = i / (float)(sashPts - 1);
                sash[i] = p + new Vector2(0f, 22f) + drift * (u * 135f) + perp * (Sin(u * 6.5f - t * 6.2f) * (16f * u));
            }
            TideFX.Ribbon(sash, 26f * op, Phase >= 1 ? RubyPal.Champagne : RubyPal.Vermilion, 0.70f * op, t * 2.6f, 0f, Sigil.CoralLaceRibbon, false);

            // Curtsy Waltz dash ribbon preview
            if (rubyDashWarn > 0.02f)
            {
                Vector2 from = rubyDashFrom - camera;
                Vector2 to = rubyDashTo - camera;
                Span<Vector2> path = stackalloc Vector2[12];
                for (int i = 0; i < 12; i++) path[i] = Vector2.Lerp(from, to, i / 11f);
                TideFX.Ribbon(path, 28f * rubyDashWarn, RubyPal.Champagne, 0.85f * rubyDashWarn, t * 3.8f, 0f, Sigil.CoralLaceRibbon, false);
            }
        }

        // 2. Monumental Cathedral Rose-Window Projection — RESERVED for Phase Shifts & Act III Grand Opera Finale!
        if (rubyState == RubyCourtState.PhaseShift)
        {
            float env = Sin(PI * Unit(rubyTick / 44f));
            float pop = EaseOutExpo(rubyTick / 15f);
            Vector2 stage = (rubyArenaAnchor - camera);
            TideFX.Stamp(Sigil.RoseWindowHalo, stage, new(520f * pop), t * 0.45f, RubyPal.Champagne, 0.56f * env, t);
            TideFX.Stamp(Sigil.RoseWindowHalo, stage, new(360f * pop), -t * 0.65f, RubyPal.Vermilion, 0.50f * env, -t);
        }
        else if (rubyState == RubyCourtState.GrandOperaFinale)
        {
            float env = EaseOutExpo(rubyTick / 22f) * (1f - Unit((rubyTick - 176f) / 22f));
            float pulse = 1f + 0.035f * Sin(t * 4.2f);
            Vector2 stage = rubyArenaAnchor - camera;
            TideFX.Stamp(Sigil.SmokePuff, stage, new(560f * pulse), t * 0.15f, RubyPal.VelvetInk, 0.52f * env, t);
            TideFX.Stamp(Sigil.RoseWindowHalo, stage, new(540f * pulse), t * 0.24f * rubySide, RubyPal.Vermilion, 0.50f * env, t * 0.7f);
            TideFX.Stamp(Sigil.RoseWindowHalo, stage, new(370f * pulse), -t * 0.38f * rubySide, RubyPal.Champagne, 0.34f * env, -t * 0.9f);
        }

        // 3. Tragic Death Finale: Luminous Cathedral Rose Window behind the Final Curtsy!
        if (rubyDeath >= 0)
        {
            float u = Unit(rubyDeath / 88f);
            float expand = 260f + 360f * EaseOutExpo(u);
            float fade = 1f - EaseInOutQuint((rubyDeath - 62) / 30f);
            float burn = EaseInCubic((rubyDeath - 46) / 48f);

            TideFX.Stamp(Sigil.SmokePuff, p, new(expand * 1.04f), t * 0.2f, RubyPal.VelvetInk, 0.56f * fade, t, burn);
            TideFX.Stamp(Sigil.RoseWindowHalo, p, new(expand), t * 0.65f, RubyPal.Vermilion, 0.56f * fade, t, burn);
            TideFX.Stamp(Sigil.RoseWindowHalo, p, new(expand * 0.72f), -t * 0.95f, RubyPal.Champagne, 0.38f * fade, -t, burn);
        }
    }

    static void DrawMirrorPhantom(SpriteBatch batch, Texture2D tex, Rectangle src, Vector2 origin, Vector2 scale,
        Vector2 screenPos, int facing, float alpha, float t, bool golden, float extraRot = 0f)
    {
        if (alpha <= 0.02f) return;
        float bob = Sin(t * 3.1f + (golden ? 1.4f : 0f)) * 7f;
        Vector2 p = screenPos + new Vector2(0f, bob);
        SpriteEffects pfx = facing < 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
        float rot = Sin(t * 2.2f) * 0.04f + extraRot;

        // Subtle VelvetInk backdrop + delicate waltz echo so the Spectral Mirror-Self pops cleanly!
        TideFX.Stamp(Sigil.SmokePuff, p, new(165f, 185f), t * 0.2f, RubyPal.VelvetInk, 0.44f * alpha, t);
        Color echoTint = golden ? new Color(255, 224, 152, 0) : new Color(218, 108, 255, 0);
        for (int i = 2; i >= 1; i--)
        {
            Vector2 off = new Vector2(-facing * i * 10f, Sin(t * 4f + i) * 4f);
            batch.Draw(tex, p + off, src, echoTint * (0.26f / i * alpha), rot, origin, scale * (1f + i * 0.025f), pfx, 0f);
        }

        // Full animated RubyCourt Mirror-Phantom silhouette (NO headless floating dress!)
        Color bodyTint = golden ? new Color(255, 228, 162, 225) : new Color(214, 138, 250, 215);
        Color rimTint = golden ? new Color(255, 236, 178, 0) : new Color(255, 132, 214, 0);
        batch.Draw(tex, p, src, bodyTint * (0.86f * alpha), rot, origin, scale, pfx, 0f);
        batch.Draw(tex, p, src, rimTint * (0.38f * alpha), rot, origin, scale * 1.02f, pfx, 0f);

        float gleam = 0.72f + 0.28f * Sin(t * 5.0f);
        TideFX.Stamp(Sigil.SharpSpark, p + new Vector2(0f, -52f), new(46f * gleam, 12f * gleam), rot,
            golden ? RubyPal.Champagne : RubyPal.Twilight, 0.68f * alpha, t);
    }

    internal void RubyCourtFigure(SpriteBatch batch, Texture2D tex, Rectangle src, SpriteEffects fx, Vector2 camera, Color drawColor)
    {
        float t = Main.GlobalTimeWrappedHourly;
        float op = NPC.Opacity;
        if (op <= 0.01f) return;

        float pulse = 1f + 0.024f * Sin(t * 3.4f);
        Vector2 scale = new Vector2(pulse, 2f - pulse) * (NPC.scale * 1.54f);
        Vector2 origin = src.Size() * 0.5f;
        float rot = NPC.rotation;
        Vector2 screenPos = C - camera;

        // 1. Render Active Spectral Mirror-Phantoms (Act II Violet Mirror + Act III Golden Twin Mirror!)
        if (rubyPartnerActive && rubyDeath < 0)
        {
            DrawMirrorPhantom(batch, tex, src, origin, scale * 0.96f, rubyPartnerPos - camera, rubyPartnerFacing, rubyPartnerAlpha * op, t, false);
            if (rubySecondPartnerActive)
                DrawMirrorPhantom(batch, tex, src, origin, scale * 0.96f, rubySecondPartnerPos - camera, -rubyPartnerFacing, rubyPartnerAlpha * op, t + 1.1f, true);
        }

        // 2. Main RubyCourt Dash Trails & Dignified Death Curtsy
        if (dash || NPC.velocity.LengthSquared() > 140f)
        {
            for (int i = 5; i >= 1; i--)
            {
                Vector2 ghostPos = C - NPC.velocity * (i * 0.55f) - camera;
                Color tint = (i & 1) == 0 ? new Color(255, 208, 140, 0) : new Color(238, 52, 98, 0);
                batch.Draw(tex, ghostPos, src, tint * (0.45f * (1f - i / 6f) * op), rot, origin, scale * (1f + i * 0.02f), fx, 0f);
            }
        }

        float bowRot = 0f;
        if (rubyDeath >= 0 && rubyDeath < 68)
        {
            // Gentle dignified bow mirrored by her Golden Mirror-Self beside her!
            bowRot = Sin(Unit(rubyDeath / 68f) * PI) * 0.16f * (NPC.spriteDirection >= 0 ? 1f : -1f);
            rot += bowRot;
        }
        if (rubyDeath >= 0)
        {
            float u = Unit(rubyDeath / 88f);
            float fade = 1f - EaseInOutQuint((rubyDeath - 62) / 30f);
            Vector2 farewellPos = screenPos + new Vector2(108f * (1f - 0.18f * u), 8f - 18f * u);
            DrawMirrorPhantom(batch, tex, src, origin, scale * 0.96f, farewellPos, -1, fade * 0.92f, t, true, -bowRot);
        }

        batch.Draw(tex, screenPos, src, Color.White * op, rot, origin, scale, fx, 0f);

        if (rubyDeath < 68 && op > 0.25f)
        {
            float gleam = 0.72f + 0.28f * Sin(t * 5.2f);
            TideFX.Stamp(Sigil.SharpSpark, screenPos + new Vector2(0f, -52f), new(54f * gleam, 14f * gleam), rot, RubyPal.Champagne, 0.72f * op, t);
        }
    }
}
