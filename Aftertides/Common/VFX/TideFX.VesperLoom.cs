using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;

namespace Aftertides;

// VesperLoom (晚祷织机 / Weapon #45 / Slot 44) — Translucent Magical Silk Cross-Slash & Reverse Garrote VFX.
// Palette: Rose-Magenta, Pale Lilac, sparing Champagne Gold, deep plum-velvet shadow folds (zero whiteout).
// Beat 1 (Frames 1..13): Two sheer tapered silk ribbons whip & slice forward with strong inertia (no rubber-band retraction!).
// Beat 2 (Frames 14..27 + 15t aftermath): Ribbons reverse-weave inward into a deadly garrote, erupt in a razor-sharp
//   cross-cutting flash at convergence, then tear into drifting glowing silk filaments along cutting momentum.
internal static partial class TideFX
{
    static readonly Vector3 VlVelvetInk   = new( 44f,  10f,  38f); // deep plum-velvet shadow & daytime edge contrast
    static readonly Vector3 VlDuskViolet  = new( 98f,  36f, 122f); // translucent twilight violet underside
    static readonly Vector3 VlDeepRose    = new(178f,  24f,  96f); // saturated dark rose-crimson silk body
    static readonly Vector3 VlRoseMagenta = new(238f,  66f, 148f); // signature vivid rose-magenta silk
    static readonly Vector3 VlLilacSilk   = new(192f, 132f, 248f); // luminous pale lavender-lilac silk
    static readonly Vector3 VlOrchidGlow  = new(242f, 174f, 255f); // translucent orchid-pink highlight edge
    static readonly Vector3 VlChampagne   = new(248f, 214f, 152f); // sparing champagne-gold selvedge & glints
    static readonly Vector3 VlIvoryEdge   = new(255f, 242f, 232f); // razor blade crest & cross-flash core only

    // VesperLoomAtlas 4x4 cell indices
    const int VlCellSilk = 0, VlCellBlade = 1, VlCellTorn = 2, VlCellGoldHem = 3,
              VlCellCrossStar = 4, VlCellWisp = 5, VlCellArc = 6, VlCellFiligree = 7,
              VlCellFilament = 8, VlCellGoldSpark = 9, VlCellCaustic = 10, VlCellVelvet = 11,
              VlCellMist = 12, VlCellSlashBeam = 13, VlCellNeedle = 15;

    static readonly Vector2[] vlSpine = new Vector2[32];
    static readonly Vector2[] vlHemPts = new Vector2[32];
    static readonly float[] vlW = new float[32];
    static readonly float[] vlW2 = new float[32];
    static readonly float[] vlA = new float[32];

    static void VlStrip(int cell, ReadOnlySpan<Vector2> pts, ReadOnlySpan<float> widths, Vector3 col,
        ReadOnlySpan<float> alphas, float depth, float travel = 0f, bool flipV = false)
    {
        int n = pts.Length;
        if (n < 2) return;
        int needV = n * 2, needI = (n - 1) * 6;
        if (cvVCount + needV > CvMaxVerts || cvICount + needI > CvMaxIndices || cvPCount >= CvMaxPatches) return;
        CvCellUv(cell, out float u0, out float v0, out float rw, out float rh);
        float vA = flipV ? v0 + rh : v0;
        float vB = flipV ? v0 : v0 + rh;
        float totalLen = 0f;
        for (int i = 1; i < n; i++) totalLen += Max(1e-3f, Vector2.Distance(pts[i - 1], pts[i]));
        if (totalLen < 1e-3f) return;

        int vs = cvVCount, ix = cvICount;
        float arc = 0f;
        for (int i = 0; i < n; i++)
        {
            if (i > 0) arc += Max(1e-3f, Vector2.Distance(pts[i - 1], pts[i]));
            Vector2 t;
            if (i == 0) t = pts[1] - pts[0];
            else if (i == n - 1) t = pts[n - 1] - pts[n - 2];
            else
            {
                Vector2 t0 = (pts[i] - pts[i - 1]).SafeNormalize(Vector2.UnitX);
                Vector2 t1 = (pts[i + 1] - pts[i]).SafeNormalize(t0);
                t = t0 + t1;
                if (t.LengthSquared() < 1e-4f) t = t1;
            }
            t = t.SafeNormalize(Vector2.UnitX);
            Vector2 nrm = new(-t.Y, t.X);
            float hw = widths[i] * 0.5f;
            float s = arc / totalLen;
            if (travel != 0f) s = ((s * 0.90f + travel) % 0.90f + 0.90f) % 0.90f + 0.05f;
            float u = u0 + rw * s;
            Color c = CvPackColor(col, alphas[i]);
            int k = vs + i * 2;
            cvVerts[k]     = new(new Vector3(pts[i] - nrm * hw, 0), c, new Vector2(u, vA));
            cvVerts[k + 1] = new(new Vector3(pts[i] + nrm * hw, 0), c, new Vector2(u, vB));
        }
        for (int i = 0; i < n - 1; i++)
        {
            short b = (short)(i * 2);
            int o = ix + i * 6;
            cvRawIdx[o]     = b;
            cvRawIdx[o + 1] = (short)(b + 2);
            cvRawIdx[o + 2] = (short)(b + 3);
            cvRawIdx[o + 3] = b;
            cvRawIdx[o + 4] = (short)(b + 3);
            cvRawIdx[o + 5] = (short)(b + 1);
        }
        cvPatches[cvPCount++] = new CvPatch { Depth = depth, VertStart = vs, VertCount = needV, IdxStart = ix, IdxCount = needI };
        cvVCount += needV; cvICount += needI;
    }

    // ── Beat 1 (Frames 1..13): Forward Cross-Slashing Translucent Silk Ribbons (NO rubber-band retraction!) ──
    static void VlDrawBeat1(float f, Vector2 origin, Vector2 d, Vector2 nrm, int seed, bool additive, bool quiet)
    {
        float u = CvUnit((f - 1f) / 12f);
        float aimAng = d.ToRotation();

        // Two staggered ribbons slicing cleanly FORWARD through the cut space
        for (int ri = 0; ri < 2; ri++)
        {
            float s = ri == 0 ? -1f : 1f;
            float uR = CvUnit((u - (ri == 1 ? 0.06f : 0f)) / 0.94f);
            if (uR <= 0.005f) continue;

            // Head whips violently forward with inertia; tail follows FORWARD behind it (never pulls back!)
            float headP = CvEaseOutExpo(Min(1f, uR / 0.56f)) + 0.11f * CvEase((uR - 0.48f) / 0.52f);
            float tailP = CvEaseInCubic(CvPhase(uR, 0.22f, 1.0f)) * 0.88f;
            float span = headP - tailP;
            if (span <= 0.03f) continue;

            float envFade = CvEaseOutCubic(uR / 0.12f) * (1f - CvPhase(uR, 0.72f, 1.0f));
            if (envFade <= 0.01f) continue;

            const int samples = 24;
            bool rosePrimary = ri == 0;
            float depthBase = rosePrimary ? -1.5f : 1.5f;

            for (int i = 0; i < samples; i++)
            {
                float lu = i / (float)(samples - 1);
                float t = tailP + span * lu;
                // Forward slicing reach (~302..335px matching Beat 1 hitbox!)
                float along = 12f + 298f * t;
                // Dramatic sweeping S-cut curve: launches wide on flank, shears across center, whips out past tip
                float sweep = s * (58f * Cos(t * MathF.PI * 1.12f)
                    + 26f * Sin(t * MathHelper.TwoPi) * (1f - 0.35f * t)
                    - 16f * uR * Sin(t * MathF.PI));
                vlSpine[i] = origin + d * along + nrm * sweep;

                // 3D ribbon twist + strong thick-to-razor taper (bellies to ~46px silk, pinches to razor edge!)
                float twist = Sin(t * MathF.PI * 1.55f - uR * 2.6f + (rosePrimary ? 0.25f : 1.65f));
                float tipTaper = Pow(Sin(lu * MathF.PI), 0.52f) * (0.45f + 0.55f * lu);
                // Lead tip stays razor-sleek and sharp
                float leadSharpen = lu > 0.78f ? 1f - 0.55f * ((lu - 0.78f) / 0.22f) : 1f;
                vlW[i] = (9f + 40f * (0.24f + 0.76f * Abs(twist))) * tipTaper * leadSharpen;
                vlA[i] = envFade * Pow(Sin(lu * MathF.PI), 0.38f);
            }

            // Compute outer cutting-edge offset polyline for champagne-gold selvedge thread
            for (int i = 0; i < samples; i++)
            {
                Vector2 tang = i == 0 ? vlSpine[1] - vlSpine[0]
                    : i == samples - 1 ? vlSpine[samples - 1] - vlSpine[samples - 2]
                    : vlSpine[i + 1] - vlSpine[i - 1];
                tang = tang.SafeNormalize(d);
                Vector2 perp = new(-tang.Y, tang.X);
                vlHemPts[i] = vlSpine[i] - perp * (s * vlW[i] * 0.30f);
                vlW2[i] = Math.Clamp(vlW[i] * 0.16f, 2.2f, 6.4f);
            }

            bool flipBlade = s > 0f;
            float flow = -uR * 0.65f;
            if (!additive)
            {
                // Deep plum-velvet shadow backing (gives translucent fold depth & sharp daylight legibility!)
                Span<float> aInk = stackalloc float[samples];
                for (int i = 0; i < samples; i++) aInk[i] = vlA[i] * 0.62f;
                VlStrip(VlCellSilk, vlSpine.AsSpan(0, samples), vlW.AsSpan(0, samples), VlVelvetInk, aInk, depthBase + 4.0f, flow);

                // Semi-transparent rich silk body (rose-crimson / dusk-violet)
                Span<float> wBody = stackalloc float[samples];
                for (int i = 0; i < samples; i++) { wBody[i] = vlW[i] * 0.90f; aInk[i] = vlA[i] * 0.66f; }
                VlStrip(VlCellSilk, vlSpine.AsSpan(0, samples), wBody, rosePrimary ? VlDeepRose : VlDuskViolet, aInk, depthBase + 3.0f, flow * 1.15f);

                // Dark razor edge line along cutting side for crisp contrast against bright sky
                for (int i = 0; i < samples; i++) { wBody[i] = vlW[i] * 0.60f; aInk[i] = vlA[i] * 0.56f; }
                VlStrip(VlCellBlade, vlSpine.AsSpan(0, samples), wBody, VlVelvetInk, aInk, depthBase + 2.4f, 0f, flipBlade);
            }
            else
            {
                // Translucent glowing chiffon sheen
                Span<float> wSheen = stackalloc float[samples];
                Span<float> aSheen = stackalloc float[samples];
                for (int i = 0; i < samples; i++) { wSheen[i] = vlW[i] * 0.94f; aSheen[i] = vlA[i] * 0.58f; }
                VlStrip(VlCellSilk, vlSpine.AsSpan(0, samples), wSheen, rosePrimary ? VlRoseMagenta : VlLilacSilk, aSheen, depthBase, flow);

                if (!quiet)
                {
                    for (int i = 0; i < samples; i++) { wSheen[i] = vlW[i] * 0.72f; aSheen[i] = vlA[i] * 0.36f; }
                    VlStrip(VlCellCaustic, vlSpine.AsSpan(0, samples), wSheen, rosePrimary ? VlOrchidGlow : VlRoseMagenta, aSheen, depthBase - 0.3f, flow * 1.6f);
                }

                // Razor-sharp luminous cutting edge along the slicing crest!
                for (int i = 0; i < samples; i++)
                {
                    float lu = i / (float)(samples - 1);
                    wSheen[i] = vlW[i] * 0.74f;
                    aSheen[i] = vlA[i] * (0.68f + 0.30f * lu);
                }
                VlStrip(VlCellBlade, vlSpine.AsSpan(0, samples), wSheen, rosePrimary ? VlOrchidGlow : VlIvoryEdge, aSheen, depthBase - 0.8f, 0f, flipBlade);

                // Sparing Champagne-Gold metallic embroidery selvedge hem
                for (int i = 0; i < samples; i++) { vlW2[i] = Math.Clamp(vlW[i] * 0.21f, 2.8f, 7.6f); aSheen[i] = vlA[i] * 0.90f; }
                VlStrip(VlCellGoldHem, vlHemPts.AsSpan(0, samples), vlW2.AsSpan(0, samples), VlChampagne, aSheen, depthBase - 1.1f, flow * 0.9f);

                // Needle-sharp leading blade glint right at the whip tip
                Vector2 tipPos = vlSpine[samples - 1];
                float tipAng = (vlSpine[samples - 1] - vlSpine[samples - 2]).ToRotation();
                float tipGlow = envFade * (1f - CvPhase(uR, 0.62f, 0.95f));
                if (tipGlow > 0.04f)
                {
                    CvCard(VlCellNeedle, tipPos, 46f * tipGlow, 11f * tipGlow, tipAng, VlIvoryEdge, 0.90f * tipGlow, -3.5f);
                    CvCard(VlCellGoldSpark, tipPos, 28f * tipGlow, 10f * tipGlow, tipAng, VlChampagne, 0.80f * tipGlow, -3.6f);
                }
            }
        }

        // Beat 1 Scissor-Cross Shear Glint + Forward Silk Shreds (Frames 4.5..10.5)
        if (f >= 4.2f && f <= 11.5f)
        {
            float age = f - 4.2f;
            float pop = CvEaseOutExpo(age / 1.4f) * Exp(-Max(0f, age - 1.0f) / 2.2f);
            Vector2 crossPt = origin + d * 156f;
            if (!additive)
            {
                if (pop > 0.04f)
                {
                    CvCard(VlCellSlashBeam, crossPt, 96f * pop, 12f * pop, aimAng + 0.62f, VlVelvetInk, 0.62f * pop, 1.8f);
                    CvCard(VlCellSlashBeam, crossPt, 96f * pop, 12f * pop, aimAng - 0.62f, VlVelvetInk, 0.62f * pop, 1.8f);
                }
            }
            else
            {
                if (pop > 0.04f)
                {
                    CvCard(VlCellSlashBeam, crossPt, 108f * pop, 14f * pop, aimAng + 0.62f, VlRoseMagenta, 0.80f * pop, -4.0f);
                    CvCard(VlCellSlashBeam, crossPt, 108f * pop, 14f * pop, aimAng - 0.62f, VlLilacSilk, 0.80f * pop, -4.0f);
                    CvCard(VlCellSlashBeam, crossPt, 92f * pop, 4.8f * pop, aimAng + 0.62f, VlIvoryEdge, 0.94f * pop, -4.4f);
                    CvCard(VlCellSlashBeam, crossPt, 92f * pop, 4.8f * pop, aimAng - 0.62f, VlChampagne, 0.90f * pop, -4.4f);
                    CvCard(VlCellCrossStar, crossPt, 48f * pop, 48f * pop, aimAng + 0.62f, VlIvoryEdge, 0.88f * pop, -4.6f);
                }
                if (!quiet)
                {
                    var rng = new CvRng(seed * 73 + 19);
                    for (int k = 0; k < 10; k++)
                    {
                        float life = rng.Range(4.5f, 8.5f);
                        float ang = aimAng + rng.Range(-0.75f, 0.75f);
                        float spd = rng.Range(10f, 22f);
                        float len = rng.Range(22f, 44f);
                        if (age > life) continue;
                        float uu = age / life;
                        float drag = (1f - Exp(-age * 0.24f)) / 0.24f;
                        Vector2 p = crossPt + CvRot(ang) * (spd * drag) + nrm * (4f * Sin(age * 0.8f + k));
                        Vector3 col = k % 3 == 0 ? VlChampagne : ((k & 1) == 0 ? VlRoseMagenta : VlLilacSilk);
                        CvCard(k % 3 == 0 ? VlCellGoldSpark : VlCellFilament, p, len * (1f - 0.35f * uu), 7.5f * (1f - 0.3f * uu),
                            ang, col, (1f - uu) * 0.88f, -4.2f);
                    }
                }
            }
        }

        // Subtle Loom Anchor Guide-Threads (Frames 9..13) telegraphing Beat 2's reverse garrote!
        if (additive && !quiet && f >= 9f)
        {
            float tel = CvPhase(f, 9f, 13f);
            for (int s = -1; s <= 1; s += 2)
            {
                Vector2 p0 = origin + d * 24f + nrm * (s * 88f);
                Vector2 p1 = origin + d * 290f + nrm * (s * 42f);
                vlSpine[0] = p0; vlSpine[1] = (p0 + p1) * 0.5f + nrm * (s * 18f); vlSpine[2] = p1;
                vlW[0] = 1.6f; vlW[1] = 3.2f; vlW[2] = 1.6f;
                vlA[0] = 0.08f * tel; vlA[1] = 0.48f * tel; vlA[2] = 0.08f * tel;
                VlStrip(VlCellGoldHem, vlSpine.AsSpan(0, 3), vlW.AsSpan(0, 3), s < 0 ? VlChampagne : VlLilacSilk, vlA.AsSpan(0, 3), -2.5f);
            }
        }
    }

    // ── Beat 2 (Frames 14..27 + Aftermath 28..42): Reverse Interwoven Garrote -> Razor Cross-Cut Flash -> Silk Shredding ──
    static void VlDrawBeat2(float f, Vector2 anchor, Vector2 d, Vector2 nrm, int seed, bool additive, bool quiet)
    {
        float f2 = f - 14f; // 0..13 active Beat 2, 14..28 lingering silk-shred aftermath!
        if (f2 < 0f || f2 > 28f) return;
        float aimAng = d.ToRotation();
        // Primary convergence sits squarely in the melee cutting sweet-spot (~148px forward)
        Vector2 crossPt = anchor + d * 148f;

        // Phase A: Reverse Interwoven Garrote sweeping inward (f2 = 0..6.2) ->
        // Phase B: Razor Cross-Cut Flash at convergence (f2 = 5.0..11.5) ->
        // Phase C: Ribbons whip past open & fray into streaming glowing silk filaments (f2 = 6.2..28.0)
        float converge = CvEase(f2 / 6.0f);
        float tearU = CvUnit((f2 - 6.0f) / 9.5f);
        float ribbonFade = CvEaseOutCubic(f2 / 1.6f) * (1f - CvPhase(f2, 6.8f, 12.6f));

        if (ribbonFade > 0.01f)
        {
            // Head whips forward swiftly to 348px and glides forward with inertia; tail advances cleanly forward (NO retraction!)
            float headP = CvEaseOutExpo(Min(1f, (f2 + 1.0f) / 4.2f)) + 0.14f * CvEaseOutCubic(tearU);
            float tailP = 0.02f + 0.56f * CvEaseInCubic(tearU);
            float span = headP - tailP;

            if (span > 0.04f)
            {
                // Reverse scissor sweep: starts wide on opposite flanks, cinches sharply through crossPt (t ≈ 0.41),
                // then flares OPEN outward away from each other (graceful open X-slash, never curling back inward!)
                float sweepAngle = -1.0f + 2.15f * CvEase(f2 / 9.0f);
                bool tearing = f2 > 6.0f;

                for (int ri = 0; ri < 2; ri++)
                {
                    float s = ri == 0 ? -1f : 1f;
                    bool rosePrimary = ri == 0;
                    float depthBase = rosePrimary ? -1.4f : 1.4f;

                    const int samples = 24;
                    for (int i = 0; i < samples; i++)
                    {
                        float lu = i / (float)(samples - 1);
                        float t = tailP + span * lu;
                        float along = 10f + 338f * t;

                        float dt = t - 0.41f;
                        // Open scissor-blade flourish: sweeps cleanly across t=0.41 and flares gracefully outward at tips!
                        float openArc = Sin(dt * MathF.PI * 0.92f) + 0.34f * dt * Abs(dt);
                        float reverseBow = s * (
                            -92f * sweepAngle * openArc * (0.48f + 0.52f * Sin(CvUnit(t) * MathF.PI * 0.92f))
                            + 48f * (1f - Abs(sweepAngle)) * Sin(t * MathHelper.TwoPi) * (1f - 0.35f * t)
                        );
                        if (tearing)
                            reverseBow += 9.5f * Sin(t * 15f - f2 * 0.72f + ri * 2.2f) * tearU;

                        vlSpine[i] = anchor + d * along + nrm * reverseBow;

                        float twist = Cos(t * MathF.PI * 1.65f + f2 * 0.34f + (rosePrimary ? 0.35f : 1.95f));
                        float taper = Pow(Sin(lu * MathF.PI), 0.52f) * (0.42f + 0.58f * lu);
                        float tearThin = 1f - 0.52f * tearU;
                        vlW[i] = (9f + 42f * (0.24f + 0.76f * Abs(twist))) * taper * tearThin;
                        vlA[i] = ribbonFade * Pow(Sin(lu * MathF.PI), 0.38f);
                    }

                    for (int i = 0; i < samples; i++)
                    {
                        Vector2 tang = i == 0 ? vlSpine[1] - vlSpine[0]
                            : i == samples - 1 ? vlSpine[samples - 1] - vlSpine[samples - 2]
                            : vlSpine[i + 1] - vlSpine[i - 1];
                        tang = tang.SafeNormalize(d);
                        Vector2 perp = new(-tang.Y, tang.X);
                        vlHemPts[i] = vlSpine[i] + perp * (s * vlW[i] * 0.28f);
                        vlW2[i] = Math.Clamp(vlW[i] * 0.20f, 2.4f, 7.2f);
                    }

                    int bodyCell = tearing ? VlCellTorn : VlCellSilk;
                    bool flipBlade = s < 0f;
                    float flow = f2 * 0.085f;

                    if (!additive)
                    {
                        Span<float> aInk = stackalloc float[samples];
                        for (int i = 0; i < samples; i++) aInk[i] = vlA[i] * (tearing ? 0.56f : 0.68f);
                        VlStrip(bodyCell, vlSpine.AsSpan(0, samples), vlW.AsSpan(0, samples), VlVelvetInk, aInk, depthBase + 4.0f, flow);

                        Span<float> wBody = stackalloc float[samples];
                        for (int i = 0; i < samples; i++) { wBody[i] = vlW[i] * 0.90f; aInk[i] = vlA[i] * 0.68f; }
                        VlStrip(bodyCell, vlSpine.AsSpan(0, samples), wBody, rosePrimary ? VlDeepRose : VlDuskViolet, aInk, depthBase + 3.0f, flow * 1.18f);
                    }
                    else
                    {
                        Span<float> wSheen = stackalloc float[samples];
                        Span<float> aSheen = stackalloc float[samples];
                        for (int i = 0; i < samples; i++) { wSheen[i] = vlW[i] * 0.95f; aSheen[i] = vlA[i] * (tearing ? 0.78f : 0.64f); }
                        VlStrip(bodyCell, vlSpine.AsSpan(0, samples), wSheen, rosePrimary ? VlRoseMagenta : VlLilacSilk, aSheen, depthBase, flow);

                        if (!tearing)
                        {
                            float tensionHot = 0.76f + 0.28f * converge;
                            for (int i = 0; i < samples; i++) { wSheen[i] = vlW[i] * 0.76f; aSheen[i] = vlA[i] * tensionHot; }
                            VlStrip(VlCellBlade, vlSpine.AsSpan(0, samples), wSheen, rosePrimary ? VlOrchidGlow : VlIvoryEdge, aSheen, depthBase - 0.8f, 0f, flipBlade);
                        }
                        for (int i = 0; i < samples; i++) aSheen[i] = vlA[i] * (tearing ? 0.68f : 0.92f);
                        VlStrip(VlCellGoldHem, vlHemPts.AsSpan(0, samples), vlW2.AsSpan(0, samples), VlChampagne, aSheen, depthBase - 1.1f, flow);
                    }
                }
            }
        }

        // Phase B: Punchy Razor-Sharp Cross-Cutting Convergence Flash (十字切割闪光, f2 = 4.8..12.8, razor peak at f2 = 6.0..6.8!)
        if (f2 >= 4.6f && f2 <= 13.0f)
        {
            float fa = f2 - 4.6f;
            float flash = CvEaseOutExpo(fa / 1.15f) * Exp(-Max(0f, fa - 1.4f) / 2.3f);
            if (flash > 0.02f)
            {
                float stretch = 0.72f + 0.56f * CvEaseOutCubic(Min(1f, fa / 3.0f));
                float a1 = aimAng + 0.64f;
                float a2 = aimAng - 0.64f;
                float lenMain = 268f * stretch;
                float lenEcho = 165f * stretch;
                Vector2 tipCross = anchor + d * 265f;

                if (!additive)
                {
                    // Bold deep plum-velvet silhouette behind X-cut blades so they slice crisply across bright sky!
                    CvCard(VlCellSlashBeam, crossPt, lenMain, 34f * flash, a1, VlVelvetInk, 0.84f * flash, 2.0f);
                    CvCard(VlCellSlashBeam, crossPt, lenMain, 34f * flash, a2, VlVelvetInk, 0.84f * flash, 2.0f);
                    CvCard(VlCellCrossStar, crossPt, 96f * flash, 96f * flash, a1, VlVelvetInk, 0.74f * flash, 1.9f);
                }
                else
                {
                    // Saturated Rose-Magenta & Pale-Lilac razor diagonal blades
                    CvCard(VlCellSlashBeam, crossPt, lenMain * 1.08f, 40f * flash, a1, VlRoseMagenta, 0.94f * flash, -4.0f);
                    CvCard(VlCellSlashBeam, crossPt, lenMain * 1.08f, 40f * flash, a2, VlLilacSilk, 0.94f * flash, -4.0f);
                    // Inner Champagne-Gold & razor Ivory-White cutting core (sharp blades, ZERO bloated white fog!)
                    CvCard(VlCellSlashBeam, crossPt, lenMain * 0.98f, 11.5f * flash, a1, VlIvoryEdge, 0.98f * flash, -4.5f);
                    CvCard(VlCellSlashBeam, crossPt, lenMain * 0.98f, 11.5f * flash, a2, VlChampagne, 0.98f * flash, -4.5f);
                    // Crisp focal 4-point cross-cutting star glint
                    CvCard(VlCellCrossStar, crossPt, 122f * flash, 122f * flash, a1, VlIvoryEdge, 0.98f * flash, -4.8f);
                    CvCard(VlCellCrossStar, crossPt, 84f * flash, 84f * flash, aimAng, VlChampagne, 0.88f * flash, -4.9f);

                    // Secondary petite cross glint along outer cutting axis
                    CvCard(VlCellSlashBeam, tipCross, lenEcho * 0.78f, 16f * flash, a1, VlLilacSilk, 0.72f * flash, -3.8f);
                    CvCard(VlCellSlashBeam, tipCross, lenEcho * 0.78f, 16f * flash, a2, VlRoseMagenta, 0.72f * flash, -3.8f);
                    CvCard(VlCellSlashBeam, tipCross, lenEcho * 0.68f, 5.2f * flash, a1, VlIvoryEdge, 0.90f * flash, -4.1f);
                    CvCard(VlCellSlashBeam, tipCross, lenEcho * 0.68f, 5.2f * flash, a2, VlChampagne, 0.88f * flash, -4.1f);

                    // Razor sweeping shear crescents + gilded filigree snapping outward along cut flanks
                    if (!quiet)
                    {
                        float uArc = CvUnit(fa / 5.5f);
                        float aArc = (1f - uArc) * 0.92f;
                        for (int s = -1; s <= 1; s += 2)
                        {
                            Vector2 cp = crossPt + nrm * (s * (22f + 64f * CvEaseOutCubic(uArc))) + d * (24f * uArc);
                            CvCard(VlCellArc, cp, 82f * (0.72f + 0.55f * uArc), 26f, aimAng + (s < 0 ? 0.38f : MathF.PI - 0.38f),
                                s < 0 ? VlRoseMagenta : VlLilacSilk, aArc, -4.2f);
                            CvCard(VlCellFiligree, cp, 68f * (0.68f + 0.50f * uArc), 20f, aimAng + (s < 0 ? 0.38f : MathF.PI - 0.38f),
                                VlChampagne, aArc * 0.82f, -4.3f);
                        }
                    }
                }
            }
        }

        // Phase C: Lush Torn Glowing Silk Filaments & Gossamer Wisps streaming along cutting momentum (f2 = 5.6..28.0!)
        if (f2 >= 5.6f)
        {
            float age = f2 - 5.6f;
            var rng = new CvRng(seed * 197 + 41);
            int totalShreds = quiet ? 16 : 44;
            for (int k = 0; k < totalShreds; k++)
            {
                // Concentrate rich silk shreds right along the crossing zone & forward cutting sweep (40..325px)
                float along0 = k < 18 ? rng.Range(86f, 224f) : rng.Range(42f, 325f);
                float lat0 = k < 18 ? rng.Range(-36f, 36f) : rng.Range(-64f, 64f);
                float birth = rng.Range(0f, 2.8f);
                float life = rng.Range(12.5f, 22.0f);
                // Stream naturally along the diagonal X-cut vectors & forward momentum!
                float cutBranch = (k % 3 == 0 ? 0f : (k % 2 == 0 ? 0.60f : -0.60f)) + rng.Range(-0.28f, 0.28f);
                float vAng = aimAng + cutBranch;
                float spd = rng.Range(6.5f, 17.5f);
                float flutterAmp = rng.Range(4.0f, 11.5f);
                float flutterFreq = rng.Range(0.30f, 0.62f);
                float len0 = rng.Range(32f, 70f);
                float wd0 = rng.Range(9.5f, 21.0f);
                float spinRate = rng.Range(-0.07f, 0.07f);

                float pAge = age - birth;
                if (pAge < 0f || pAge > life) continue;
                float uu = pAge / life;
                float drag = (1f - Exp(-pAge * 0.15f)) / 0.15f;
                Vector2 dirV = CvRot(vAng);
                Vector2 perpV = new(-dirV.Y, dirV.X);
                Vector2 pos = anchor + d * along0 + nrm * lat0
                    + dirV * (spd * drag)
                    + perpV * (flutterAmp * Sin(pAge * flutterFreq + k * 1.3f) * uu)
                    + new Vector2(0f, -8f * uu);

                float al = CvEaseOutCubic(pAge / 1.5f) * Pow(1f - uu, 1.15f);
                float rot = vAng + spinRate * pAge + 0.18f * Cos(pAge * flutterFreq + k);

                if (!additive)
                {
                    if (k % 2 == 0)
                        CvCard(k % 4 == 0 ? VlCellWisp : VlCellFilament, pos, len0 * (0.90f + 0.35f * uu), wd0 * (1f - 0.22f * uu),
                            rot, VlVelvetInk, al * 0.62f, 3.5f);
                }
                else
                {
                    if (k % 5 == 0)
                    {
                        CvCard(VlCellGoldSpark, pos, len0 * 0.56f * (1f - 0.32f * uu), wd0 * 0.58f, rot, VlChampagne, al * 0.96f, -4.6f);
                    }
                    else if (k % 3 == 0)
                    {
                        Vector3 col = (k & 1) == 0 ? Vector3.Lerp(VlRoseMagenta, VlLilacSilk, uu * 0.55f) : Vector3.Lerp(VlLilacSilk, VlOrchidGlow, 0.45f);
                        CvCard(VlCellWisp, pos, len0 * (0.90f + 0.45f * uu), wd0 * 1.25f * (1f - 0.22f * uu), rot, col, al * 0.88f, -3.4f);
                    }
                    else
                    {
                        Vector3 col = (k & 1) == 0 ? VlRoseMagenta : VlLilacSilk;
                        CvCard(VlCellFilament, pos, len0 * (1.0f + 0.32f * uu), wd0 * 0.86f * (1f - 0.28f * uu), rot, col, al * 0.95f, -4.1f);
                        if (uu < 0.55f)
                            CvCard(VlCellNeedle, pos, len0 * 0.72f, 4.0f, rot, VlIvoryEdge, al * 0.74f * (1f - uu * 1.6f), -4.3f);
                    }
                }
            }
        }
    }

    // ── Public Entry Point for WakeTrace (Slot 44) ──
    internal static void DrawVesperLoomSlash(Vector2 camera, int frame, int verse, Vector2 originWorld, Vector2 anchorWorld,
        Vector2 dir, int seed, float opacity, bool quiet)
    {
        Vector2 originScr = (verse == 0 ? originWorld : anchorWorld) - camera;
        if (!InRange(originScr, 440f)) return;
        Vector2 d = dir.SafeNormalize(Vector2.UnitX);
        Vector2 nrm = new(-d.Y, d.X);
        float timeSec = frame / 60f;

        for (int pass = 0; pass < 2; pass++)
        {
            bool add = pass == 1;
            CvBeginPass(add, opacity);
            if (verse == 0)
                VlDrawBeat1(frame, originScr, d, nrm, seed, add, quiet);
            else
                VlDrawBeat2(frame, originScr, d, nrm, seed, add, quiet);
            CvFlushPass(timeSec, 4f);
        }

        if (!Main.dedServ && !quiet)
        {
            Vector2 lightPos = (verse == 0 ? originWorld : anchorWorld) + d * (verse == 0 ? 156f : 202f);
            float pulse = verse == 1 && frame is >= 19 and <= 23 ? 0.95f : 0.55f;
            Lighting.AddLight(lightPos, new Vector3(0.92f, 0.34f, 0.68f) * (pulse * opacity * Glass.Flash));
        }
    }

    // ── Lingering Silk-Shred Aftermath & Diagonal Silk-Cut Hit Sparks Pool ──
    struct VlEcho
    {
        public Vector2 AnchorWorld, Dir;
        public int Seed;
        public float Frame, Opacity;
        public bool IsHit, Active;
        public uint LastTick;
    }

    static readonly VlEcho[] vlEchoes = new VlEcho[24];
    static int vlEchoCursor;

    internal static void SpawnVesperLoomAftermath(Vector2 anchorWorld, Vector2 dir, int seed, float startFrame, float opacity)
    {
        if (Main.dedServ) return;
        ref var e = ref vlEchoes[vlEchoCursor++ % vlEchoes.Length];
        e = new VlEcho
        {
            AnchorWorld = anchorWorld,
            Dir = dir.SafeNormalize(Vector2.UnitX),
            Seed = seed,
            Frame = startFrame,
            Opacity = opacity,
            IsHit = false,
            Active = true,
            LastTick = Main.GameUpdateCount,
        };
    }

    internal static void SpawnVesperLoomHit(Vector2 hitWorld, Vector2 dir, int seed)
    {
        if (Main.dedServ) return;
        ref var e = ref vlEchoes[vlEchoCursor++ % vlEchoes.Length];
        e = new VlEcho
        {
            AnchorWorld = hitWorld,
            Dir = dir.SafeNormalize(Vector2.UnitX),
            Seed = seed,
            Frame = 0f,
            Opacity = 1f,
            IsHit = true,
            Active = true,
            LastTick = Main.GameUpdateCount,
        };
    }

    static void VlDrawHitSpark(float age, Vector2 pos, Vector2 d, int seed, bool additive, bool quiet)
    {
        float pop = CvEaseOutExpo(age / 1.2f) * Exp(-Max(0f, age - 0.8f) / 2.2f);
        float aimAng = d.ToRotation();
        float a1 = aimAng + 0.68f, a2 = aimAng - 0.68f;
        if (!additive)
        {
            if (pop > 0.04f)
            {
                CvCard(VlCellSlashBeam, pos, 78f * pop, 12f * pop, a1, VlVelvetInk, 0.68f * pop, 1.5f);
                CvCard(VlCellSlashBeam, pos, 62f * pop, 10f * pop, a2, VlVelvetInk, 0.58f * pop, 1.5f);
            }
            return;
        }
        if (pop > 0.04f)
        {
            CvCard(VlCellSlashBeam, pos, 86f * pop, 14f * pop, a1, VlRoseMagenta, 0.88f * pop, -4.0f);
            CvCard(VlCellSlashBeam, pos, 68f * pop, 12f * pop, a2, VlLilacSilk, 0.82f * pop, -4.0f);
            CvCard(VlCellSlashBeam, pos, 74f * pop, 4.5f * pop, a1, VlIvoryEdge, 0.96f * pop, -4.4f);
            CvCard(VlCellCrossStar, pos, 44f * pop, 44f * pop, a1, VlChampagne, 0.90f * pop, -4.6f);
        }
        var rng = new CvRng(seed * 313 + 7);
        int count = quiet ? 4 : 9;
        for (int k = 0; k < count; k++)
        {
            float life = rng.Range(5.5f, 10.5f);
            float ang = aimAng + rng.Range(-1.45f, 1.45f);
            float spd = rng.Range(5.5f, 14f);
            float ln = rng.Range(16f, 34f);
            if (age > life) continue;
            float u = age / life;
            float drag = (1f - Exp(-age * 0.22f)) / 0.22f;
            Vector2 p = pos + CvRot(ang) * (spd * drag);
            Vector3 col = k % 3 == 0 ? VlChampagne : ((k & 1) == 0 ? VlRoseMagenta : VlLilacSilk);
            CvCard(k % 3 == 0 ? VlCellGoldSpark : VlCellFilament, p, ln * (1f - 0.38f * u), 6.2f * (1f - 0.3f * u), ang, col, (1f - u) * 0.90f, -4.2f);
        }
    }

    static void SubmitVesperLoomAftermath(Vector2 camera)
    {
        bool quiet = Glass.Quiet;
        uint now = Main.GameUpdateCount;
        for (int i = 0; i < vlEchoes.Length; i++)
        {
            ref var e = ref vlEchoes[i];
            if (!e.Active) continue;
            if (e.LastTick != now)
            {
                e.Frame += 1f;
                e.LastTick = now;
                if (e.Frame > (e.IsHit ? 11.5f : 42.5f)) { e.Active = false; continue; }
            }
            Vector2 posScr = e.AnchorWorld - camera;
            if (!InRange(posScr, e.IsHit ? 180f : 440f)) continue;
            Vector2 d = e.Dir;
            Vector2 nrm = new(-d.Y, d.X);
            float timeSec = e.Frame / 60f;
            for (int pass = 0; pass < 2; pass++)
            {
                bool add = pass == 1;
                CvBeginPass(add, e.Opacity);
                if (e.IsHit)
                    VlDrawHitSpark(e.Frame, posScr, d, e.Seed, add, quiet);
                else
                    VlDrawBeat2(e.Frame, posScr, d, nrm, e.Seed, add, quiet);
                CvFlushPass(timeSec, 4f);
            }
        }
    }

    static void ResetVesperLoomAftermath() => Array.Clear(vlEchoes);
}
