using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;

namespace Aftertides;

// Cold Votive (AT-047 / Slot 46) — Real-time GPU emerald-thunder & high-density ball-lightning VFX.
// Directly mirrors the Effekseer V3 design (VotiveMotion.py) using the dual-half ColdVotiveAtlas.png
// through TideFX's existing EngravedGlass pass (flow.Y = 3): zero extra shaders, zero per-frame GC.
internal static partial class TideFX
{
    // ── Palette (exact V3 Emerald Thunder + Spectral Cold Flame + Cyan-White Core) ──
    static readonly Vector3 CvInkAbyss     = new(  5f,  22f,  38f);
    static readonly Vector3 CvDeepCyanInk  = new(  4f,  46f,  64f);
    static readonly Vector3 CvTealContrast = new(  8f, 102f, 112f);
    static readonly Vector3 CvSpectralBlue = new( 26f, 126f, 232f);
    static readonly Vector3 CvColdAzure    = new( 72f, 204f, 255f);
    static readonly Vector3 CvDeepEmerald  = new(  8f, 168f, 108f);
    static readonly Vector3 CvEmerald      = new( 24f, 238f, 150f);
    static readonly Vector3 CvJadeMint     = new(124f, 255f, 206f);
    static readonly Vector3 CvCyanWhite    = new(228f, 255f, 252f);
    static readonly Vector3 CvPureSpark    = new(252f, 255f, 255f);

    // 4x4 ColdVotiveAtlas cells
    const int CellCore = 0, CellStar = 1, CellVortex = 2, CellFlame = 3,
              CellMist = 4, CellCrescent = 6, CellFiligree = 7, CellTrunk = 8,
              CellFilament = 9, CellPlasma = 10, CellShard = 11, CellWisp = 12,
              CellHalo = 13, CellImpact = 14, CellNeedle = 15;

    // ── Deterministic Value-Type PRNG (aligns AlphaBlend backing & Additive lightning pixel-for-pixel) ──
    struct CvRng
    {
        uint s;
        public CvRng(int seed)
        {
            uint x = (uint)seed + 0x9E3779B9u;
            x = (x ^ (x >> 16)) * 0x85EBCA6Bu;
            x = (x ^ (x >> 13)) * 0xC2B2AE35u;
            s = x ^ (x >> 16);
            if (s == 0) s = 0x6D2B79F5u;
        }
        uint NextU()
        {
            uint x = s;
            x ^= x << 13;
            x ^= x >> 17;
            x ^= x << 5;
            s = x;
            return x;
        }
        public float Next01() => (NextU() & 0x00FFFFFFu) * (1f / 16777216f);
        public float Range(float lo, float hi) => lo + (hi - lo) * Next01();
        public int RangeInt(int lo, int hiExcl) => lo + (int)(NextU() % (uint)Math.Max(1, hiExcl - lo));
    }

    // ── Zero-GC Painter-Sorted Batch Builder (2 GPU draw calls per cast: AlphaBlend + Additive) ──
    struct CvPatch
    {
        public float Depth;
        public int VertStart;
        public int VertCount;
        public int IdxStart;
        public int IdxCount;
    }

    const int CvMaxVerts = 6144;
    const int CvMaxIndices = 12288;
    const int CvMaxPatches = 512;
    const int CvPoolSlots = 32;

    static readonly VertexPositionColorTexture[] cvVerts = new VertexPositionColorTexture[CvMaxVerts];
    static readonly short[] cvRawIdx = new short[CvMaxIndices];
    static readonly CvPatch[] cvPatches = new CvPatch[CvMaxPatches];
    static readonly int[] cvOrder = new int[CvMaxPatches];
    static readonly short[][] cvIndexPool = InitCvPool();
    static int cvPoolCursor;
    static uint cvPoolTick;

    static int cvVCount, cvICount, cvPCount;
    static bool cvAdditive;
    static float cvPassScale;

    // Reusable polyline buffers (no per-frame allocations)
    static readonly Vector2[] boltBufA = new Vector2[48];
    static readonly Vector2[] boltBufB = new Vector2[48];
    static readonly Vector2[] boltMain = new Vector2[48];
    static readonly Vector2[] boltBraid = new Vector2[48];
    static readonly Vector2[] boltFork = new Vector2[32];
    static readonly Vector2[] boltSub = new Vector2[16];
    static readonly Vector2[] ringPts = new Vector2[40];
    static readonly float[] ringZ = new float[40];
    static readonly float[] widthBuf = new float[48];
    static readonly float[] alphaBuf = new float[48];

    static short[][] InitCvPool()
    {
        var arr = new short[CvPoolSlots][];
        for (int i = 0; i < CvPoolSlots; i++) arr[i] = new short[CvMaxIndices];
        return arr;
    }

    static float CvUnit(float x) => Math.Clamp(x, 0f, 1f);
    static float CvEase(float x) { x = CvUnit(x); return x * x * (3f - 2f * x); }
    static float CvEaseOutCubic(float x) { x = 1f - CvUnit(x); return 1f - x * x * x; }
    static float CvEaseInCubic(float x) { x = CvUnit(x); return x * x * x; }
    static float CvEaseOutExpo(float x) { x = CvUnit(x); return x >= 1f ? 1f : 1f - Pow(2f, -10f * x); }
    static float CvPhase(float t, float a, float b) => CvEase((t - a) / Max(1e-5f, b - a));
    static Vector2 CvRot(float a) => new(Cos(a), Sin(a));

    static Color CvPackColor(Vector3 rgb, float alpha)
    {
        float a = CvUnit(alpha * cvPassScale);
        if (cvAdditive) a = Sqrt(a);
        return new Color(
            (byte)Math.Clamp((int)MathF.Round(rgb.X), 0, 255),
            (byte)Math.Clamp((int)MathF.Round(rgb.Y), 0, 255),
            (byte)Math.Clamp((int)MathF.Round(rgb.Z), 0, 255),
            (byte)Math.Clamp((int)MathF.Round(a * 255f), 0, 255));
    }

    static void CvCellUv(int cell, out float u0, out float v0, out float rw, out float rh)
    {
        int col = cell & 3, row = cell >> 2;
        const float pad = 0.003f;
        const float span = 0.25f - 2f * pad;
        float baseU = col * 0.25f + pad;
        v0 = row * 0.25f + pad;
        rh = span;
        // Left half [0..0.5] = AlphaBlend, Right half [0.5..1.0] = Additive; +4.0 selects Bone atlas in Engraving shader
        u0 = 4f + (cvAdditive ? 0.5f : 0f) + 0.5f * baseU;
        rw = 0.5f * span;
    }

    static void CvBeginPass(bool additive, float opacity)
    {
        cvVCount = cvICount = cvPCount = 0;
        cvAdditive = additive;
        cvPassScale = CvUnit(opacity) * (additive ? Glass.Flash : 1f);
    }

    static void CvCard(int cell, Vector2 p, float w, float h, float theta, Vector3 col, float alpha,
        float depth, Vector2 pivot, bool flipU = false, bool flipV = false)
    {
        if (alpha <= 0.004f || w <= 0.2f || h <= 0.2f) return;
        if (cvVCount + 4 > CvMaxVerts || cvICount + 6 > CvMaxIndices || cvPCount >= CvMaxPatches) return;
        CvCellUv(cell, out float u0, out float v0, out float rw, out float rh);
        float uL = flipU ? u0 + rw : u0, uR = flipU ? u0 : u0 + rw;
        float vT = flipV ? v0 + rh : v0, vB = flipV ? v0 : v0 + rh;
        float ct = Cos(theta), st = Sin(theta);
        float x0 = -pivot.X * w, x1 = (1f - pivot.X) * w;
        float y0 = -pivot.Y * h, y1 = (1f - pivot.Y) * h;
        Color c = CvPackColor(col, alpha);
        int vs = cvVCount, ix = cvICount;
        cvVerts[vs]     = new(new Vector3(p.X + ct * x0 - st * y0, p.Y + st * x0 + ct * y0, 0), c, new Vector2(uL, vT));
        cvVerts[vs + 1] = new(new Vector3(p.X + ct * x1 - st * y0, p.Y + st * x1 + ct * y0, 0), c, new Vector2(uR, vT));
        cvVerts[vs + 2] = new(new Vector3(p.X + ct * x0 - st * y1, p.Y + st * x0 + ct * y1, 0), c, new Vector2(uL, vB));
        cvVerts[vs + 3] = new(new Vector3(p.X + ct * x1 - st * y1, p.Y + st * x1 + ct * y1, 0), c, new Vector2(uR, vB));
        cvRawIdx[ix] = 0; cvRawIdx[ix + 1] = 2; cvRawIdx[ix + 2] = 3;
        cvRawIdx[ix + 3] = 0; cvRawIdx[ix + 4] = 3; cvRawIdx[ix + 5] = 1;
        cvPatches[cvPCount++] = new CvPatch { Depth = depth, VertStart = vs, VertCount = 4, IdxStart = ix, IdxCount = 6 };
        cvVCount += 4; cvICount += 6;
    }

    static void CvCard(int cell, Vector2 p, float w, float h, float theta, Vector3 col, float alpha, float depth)
        => CvCard(cell, p, w, h, theta, col, alpha, depth, new Vector2(0.5f, 0.5f));

    static void CvStrip(int cell, ReadOnlySpan<Vector2> pts, ReadOnlySpan<float> widths, Vector3 col,
        ReadOnlySpan<float> alphas, float depth, float travel = 0f)
    {
        int n = pts.Length;
        if (n < 2) return;
        int needV = n * 2, needI = (n - 1) * 6;
        if (cvVCount + needV > CvMaxVerts || cvICount + needI > CvMaxIndices || cvPCount >= CvMaxPatches) return;
        CvCellUv(cell, out float u0, out float v0, out float rw, out float rh);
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
            if (travel != 0f) s = ((s * 0.92f + travel) % 0.92f + 0.92f) % 0.92f + 0.04f;
            float u = u0 + rw * s;
            Color c = CvPackColor(col, alphas[i]);
            int k = vs + i * 2;
            cvVerts[k]     = new(new Vector3(pts[i] - nrm * hw, 0), c, new Vector2(u, v0));
            cvVerts[k + 1] = new(new Vector3(pts[i] + nrm * hw, 0), c, new Vector2(u, v0 + rh));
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

    static void CvFlushPass(float timeSec, float atlasId = 3f)
    {
        if (cvPCount == 0 || cvVCount == 0 || cvICount == 0) return;
        if (cvPoolTick != Main.GameUpdateCount) { cvPoolTick = Main.GameUpdateCount; cvPoolCursor = 0; }
        if (cvPoolCursor >= CvPoolSlots) return;
        if (!Ready(cvVCount, 1f, 0f, 0f)) return;

        // Sort patches back-to-front (larger Depth drawn first) via fast insertion sort
        for (int i = 0; i < cvPCount; i++) cvOrder[i] = i;
        for (int i = 1; i < cvPCount; i++)
        {
            int cur = cvOrder[i];
            float d = cvPatches[cur].Depth;
            int j = i - 1;
            while (j >= 0 && cvPatches[cvOrder[j]].Depth < d)
            {
                cvOrder[j + 1] = cvOrder[j];
                j--;
            }
            cvOrder[j + 1] = cur;
        }

        short[] idxOut = cvIndexPool[cvPoolCursor++];
        int head = cursor;
        int vOff = 0, iOff = 0;
        for (int oi = 0; oi < cvPCount; oi++)
        {
            ref readonly var p = ref cvPatches[cvOrder[oi]];
            Array.Copy(cvVerts, p.VertStart, page, head + vOff, p.VertCount);
            for (int k = 0; k < p.IdxCount; k++)
                idxOut[iOff + k] = (short)(cvRawIdx[p.IdxStart + k] + vOff);
            vOff += p.VertCount;
            iOff += p.IdxCount;
        }
        cursor += vOff;
        // flow.Y selects atlas in VFXShaders.Prism (3 = ColdVotiveAtlas, 4 = VesperLoomAtlas)
        entries[top++] = new(default, head, vOff, default, new Vector4(timeSec, atlasId, 0f, 0f), 0f, cvAdditive ? 1f : 0f, idxOut, iOff);
    }

    // ── Organic Recursive Midpoint-Displacement Fractal Lightning ──
    static int CvFractalBolt(Vector2 p0, Vector2 p1, int seed, float amp, int levels, float bias, Span<Vector2> dst)
    {
        var rng = new CvRng(seed);
        boltBufA[0] = p0; boltBufA[1] = p1;
        int len = 2;
        float curAmp = amp;
        for (int lv = 0; lv < levels; lv++)
        {
            int nxt = 0;
            boltBufB[nxt++] = boltBufA[0];
            for (int i = 0; i < len - 1; i++)
            {
                Vector2 a = boltBufA[i], b = boltBufA[i + 1];
                Vector2 seg = b - a;
                float sl = Max(1e-3f, seg.Length());
                Vector2 u = seg / sl;
                Vector2 n = new(-u.Y, u.X);
                float split = lv >= 1 ? rng.Range(0.38f, 0.62f) : rng.Range(0.42f, 0.58f);
                Vector2 mid = a + seg * split;
                float raw = rng.Range(-1f, 1f);
                float spiky = Math.Sign(raw) * Pow(Abs(raw), 0.72f);
                float perp = curAmp * spiky;
                if (lv == 0) perp += bias;
                else if (lv == 1) perp += bias * 0.35f;
                float along = curAmp * 0.14f * rng.Range(-1f, 1f);
                boltBufB[nxt++] = mid + n * perp + u * along;
                boltBufB[nxt++] = b;
            }
            Array.Copy(boltBufB, boltBufA, nxt);
            len = nxt;
            curAmp *= 0.54f;
        }
        int outN = Math.Min(len, dst.Length);
        for (int i = 0; i < outN; i++) dst[i] = boltBufA[i];
        return outN;
    }

    static float CvProjectRing3D(Vector2 center, float radius, float a0, float span, int count,
        float tiltX, float tiltY, float spin, float ecc, float wobblePhase, float wobbleAmp,
        Span<Vector2> outPts, Span<float> outZ)
    {
        float cx = Cos(tiltX), sx = Sin(tiltX);
        float cy = Cos(tiltY), sy = Sin(tiltY);
        float zSum = 0f;
        for (int i = 0; i < count; i++)
        {
            float a = a0 + span * i / (count - 1);
            float rm = wobbleAmp > 0f ? radius * (1f + wobbleAmp * Sin(a * 5f + wobblePhase)) : radius;
            float ca = Cos(a + spin), sa = Sin(a + spin);
            float x0 = rm * ca;
            float y0 = rm * sa * ecc;
            float y1 = y0 * cx;
            float z1 = y0 * sx;
            float x2 = x0 * cy + z1 * sy;
            float z2 = -x0 * sy + z1 * cy;
            outPts[i] = new Vector2(center.X + x2, center.Y + y1);
            outZ[i] = z2;
            zSum += z2;
        }
        return zSum / count;
    }

    struct CvEnv
    {
        public bool Alive, DischargeOn;
        public float Contract, RecoilKick, Surge, CollapseSnap, CoreAlive, BodyScale, HaloExpand, DischargeStr;
    }

    static CvEnv CvOrbEnvelope(float f)
    {
        if (f < 0f || f > 48f) return default;
        float bloom = f < 7f ? CvEaseOutCubic(f / 6.5f) : 1f;
        float contract = 0f;
        if (f >= 6.5f && f < 11.5f)
            contract = f < 10.2f ? CvEase((f - 6.5f) / 3.7f) : 1f - CvEase((f - 10.2f) / 1.3f);
        float recoil = 0f;
        if (f >= 10.5f && f <= 20f)
            recoil = CvEaseOutExpo((f - 10.5f) / 1.8f) * Exp(-Max(0f, f - 11.8f) / 4.2f);
        float surge = (f >= 12f && f <= 33f)
            ? 0.28f * Exp(-Pow((f - 18f) / 1.8f, 2f)) + 0.24f * Exp(-Pow((f - 25.5f) / 1.9f, 2f))
            : 0f;
        float implode = f >= 31f ? CvPhase(f, 31f, 35.8f) : 0f;
        float snap = (f >= 32.5f && f <= 39.5f) ? Exp(-Pow((f - 35.2f) / 1.35f, 2f)) : 0f;
        float coreAlive = 1f - CvPhase(f, 35f, 36.8f);
        float breath = 1f + 0.045f * Sin(f * 0.62f) + 0.03f * Cos(f * 1.15f);
        float bs = bloom * breath * (1f - 0.30f * contract + 0.24f * recoil + 0.09f * surge) * (1f - 0.86f * CvEaseInCubic(implode));
        float he = bloom * (1f - 0.16f * contract + 0.44f * recoil + 0.14f * surge) * (1f - 0.82f * CvEaseInCubic(implode));
        bool dOn = f >= 10.5f && f <= 34f;
        float dStr = dOn ? CvEaseOutCubic((f - 10.5f) / 2.2f) * (1f - CvPhase(f, 31.2f, 34f)) * (1f + 0.25f * recoil + 0.32f * surge) : 0f;
        return new CvEnv
        {
            Alive = true,
            Contract = contract,
            RecoilKick = recoil,
            Surge = surge,
            CollapseSnap = snap,
            CoreAlive = coreAlive,
            BodyScale = Max(0f, bs),
            HaloExpand = Max(0f, he),
            DischargeOn = dOn,
            DischargeStr = dStr,
        };
    }

    // ── V3 Hovering Ball-Lightning Orb (R = 26.5, high-density cyan-green interior, dynamic ionized corona) ──
    static void CvDrawOrb(float f, Vector2 pos, Vector2 aimTarget, int seed, bool additive, bool quiet)
    {
        var env = CvOrbEnvelope(f);
        if (!env.Alive) return;
        float aimAng = (aimTarget - pos).ToRotation();
        Vector2 hover = new(1.6f * Sin(f * 0.21f + seed * 0.3f), 2.2f * Cos(f * 0.17f + seed * 0.7f));
        Vector2 kickBack = -CvRot(aimAng) * (5.2f * env.RecoilKick + 1.8f * env.Surge);
        Vector2 c = pos + hover + kickBack;
        float bs = env.BodyScale, he = env.HaloExpand, ca = env.CoreAlive;
        const float R = 26.5f;

        if (!additive)
        {
            if (ca > 0.01f)
            {
                CvCard(CellCore, c, R * 2.52f * bs, R * 2.52f * bs, 0f, CvDeepCyanInk, 0.84f * ca, 24f);
                CvCard(CellCore, c, R * 2.02f * bs, R * 2.02f * bs, 0f, CvTealContrast, 0.70f * ca, 22f);
                CvCard(CellVortex, c, R * 1.96f * bs, R * 1.96f * bs, f * 0.16f + seed * 0.4f, CvInkAbyss, 0.64f * ca, 19.5f);

                // Ionized spherical rim ink backing (crisp daytime orb silhouette)
                const int sn = 29;
                for (int i = 0; i < sn; i++)
                {
                    float a = MathHelper.TwoPi * i / (sn - 1);
                    float rs = R * bs * (0.98f + 0.038f * Sin(5f * a + f * 0.42f) + 0.025f * Cos(8f * a - f * 0.58f));
                    ringPts[i] = c + CvRot(a) * rs;
                    widthBuf[i] = 4.4f * Max(0.35f, bs);
                    alphaBuf[i] = 0.58f * ca;
                }
                CvStrip(CellTrunk, ringPts.AsSpan(0, sn), widthBuf.AsSpan(0, sn), CvDeepCyanInk, alphaBuf.AsSpan(0, sn), 18.5f);

                // Fractured 3D halo ring ink backing
                for (int rIdx = 0; rIdx < (quiet ? 1 : 2); rIdx++)
                {
                    float radMul = rIdx == 0 ? 1.22f : 1.48f;
                    float tx = (rIdx == 0 ? 1.04f : 1.18f) + 0.18f * Sin(f * 0.08f + rIdx);
                    float ty = (rIdx == 0 ? 0.44f : -0.56f) + 0.15f * Cos(f * 0.07f + rIdx);
                    float spin = f * (rIdx == 0 ? 0.14f : -0.11f) + seed * 0.7f + rIdx * 1.9f;
                    float bw = (rIdx == 0 ? 7.4f : 5.8f) * Max(0.35f, he);
                    ReadOnlySpan<float> s0 = stackalloc float[] { 0.15f, 2.25f, 4.20f };
                    ReadOnlySpan<float> sp = stackalloc float[] { 1.65f, 1.40f, 1.50f };
                    for (int s = 0; s < 3; s++)
                    {
                        const int rn = 14;
                        float mz = CvProjectRing3D(c, R * radMul * he, s0[s], sp[s], rn, tx, ty, spin, 1f, 0f, 0f, ringPts, ringZ);
                        for (int i = 0; i < rn; i++)
                        {
                            float tp = Pow(Sin(MathF.PI * i / (rn - 1)), 0.65f);
                            widthBuf[i] = bw * tp;
                            alphaBuf[i] = 0.76f * ca * tp;
                        }
                        CvStrip(CellTrunk, ringPts.AsSpan(0, rn), widthBuf.AsSpan(0, rn), CvDeepCyanInk, alphaBuf.AsSpan(0, rn), mz);
                    }
                }
            }
            if (f >= 33.5f && !quiet)
            {
                float age = f - 33.5f;
                var rng = new CvRng(seed + 777);
                for (int k = 0; k < 10; k++)
                {
                    float ang = rng.Range(0f, MathHelper.TwoPi);
                    float spd = rng.Range(2.2f, 4.8f);
                    float life = rng.Range(10.5f, 15f);
                    float up = rng.Range(8f, 18f);
                    float sz0 = rng.Range(18f, 30f);
                    float spinD = rng.Range(-1.4f, 1.4f);
                    if (age > life) continue;
                    float u = age / life;
                    float dist = spd * (1f - Exp(-age * 0.22f)) * 12.5f;
                    Vector2 wp = c + CvRot(ang) * dist + new Vector2(0f, -u * up);
                    float sz = sz0 * (0.75f + 0.65f * u);
                    CvCard((k & 1) == 0 ? CellFlame : CellMist, wp, sz, sz * 0.62f, ang + u * spinD,
                        Vector3.Lerp(CvDeepCyanInk, CvSpectralBlue, 0.45f), Pow(1f - u, 1.15f) * 0.68f, 15f);
                }
            }
            return;
        }

        // ── Additive Ball-Lightning Interior + Ionized Corona + Core ──
        if (ca > 0.01f)
        {
            CvCard(CellCore, c, R * 2.34f * bs, R * 2.34f * bs, 0f, CvSpectralBlue, 0.34f * ca, 8.6f);
            CvCard(CellCore, c, R * 2.12f * bs, R * 2.12f * bs, 0f, CvDeepEmerald, 0.78f * ca, 7.6f);
            if (!quiet)
            {
                for (int k = 0; k < 3; k++)
                {
                    float ao = f * 0.14f + k * (MathHelper.TwoPi / 3f) + seed * 0.5f;
                    Vector2 fp = c + CvRot(ao) * (8.5f * bs);
                    Vector3 col = Vector3.Lerp(CvSpectralBlue, CvColdAzure, 0.35f + 0.30f * Sin(f * 0.35f + k));
                    CvCard(CellFlame, fp, 18f * bs, 10.5f * bs, ao + 1.38f, col, 0.28f * ca, 7f, new Vector2(0.28f, 0.5f), false, (k & 1) == 0);
                }
            }
            // High-density counter-rotating internal cyan-green plasma vortices
            CvCard(CellVortex, c, R * 2.02f * bs, R * 2.02f * bs, f * 0.21f + seed, CvColdAzure, 0.54f * ca, 5.5f);
            CvCard(CellVortex, c, R * 1.82f * bs, R * 1.82f * bs, -f * 0.27f + 2.05f + seed, CvEmerald, 0.88f * ca, 3.2f, new Vector2(0.5f, 0.5f), true, false);
            CvCard(CellVortex, c, R * 1.44f * bs, R * 1.44f * bs, f * 0.36f + 4.10f + seed, CvJadeMint, 0.74f * ca, 1.8f);
            // Internal crackling plasma web inside sphere
            if (!quiet)
            {
                CvCard(CellPlasma, c, R * 1.62f * bs, R * 1.42f * bs, f * 0.28f + seed * 0.4f, CvEmerald, 0.58f * ca, 1.3f);
                CvCard(CellPlasma, c, R * 1.62f * bs, R * 1.42f * bs, -f * 0.24f + 1.57f + seed * 0.4f, CvJadeMint, 0.58f * ca, 1.1f);
            }

            // Dynamic Ionized Surface Corona Halo hugging exact spherical boundary
            const int sn = 29;
            for (int i = 0; i < sn; i++)
            {
                float a = MathHelper.TwoPi * i / (sn - 1);
                float pulse = 0.72f + 0.28f * Sin(a * 6f - f * 0.55f) * Cos(a * 3f + f * 0.38f);
                float rs = R * bs * (0.98f + 0.038f * Sin(5f * a + f * 0.42f) + 0.025f * Cos(8f * a - f * 0.58f));
                ringPts[i] = c + CvRot(a) * rs;
                widthBuf[i] = 5.6f * pulse * Max(0.35f, bs);
                alphaBuf[i] = 0.68f * ca * pulse;
            }
            CvStrip(CellTrunk, ringPts.AsSpan(0, sn), widthBuf.AsSpan(0, sn), CvEmerald, alphaBuf.AsSpan(0, sn), -1.3f);
            for (int i = 0; i < sn; i++)
            {
                float a = MathHelper.TwoPi * i / (sn - 1);
                float pulse = 0.72f + 0.28f * Sin(a * 6f - f * 0.55f) * Cos(a * 3f + f * 0.38f);
                widthBuf[i] = 1.8f * pulse * Max(0.35f, bs);
                alphaBuf[i] = 0.80f * ca * pulse;
            }
            CvStrip(CellFilament, ringPts.AsSpan(0, sn), widthBuf.AsSpan(0, sn), CvJadeMint, alphaBuf.AsSpan(0, sn), -1.6f);

            // Controlled plump cyan-green core (rich mid-tones + compact cyan-white heart, no whiteout!)
            float hot = 1f + 0.36f * env.Contract + 0.42f * env.RecoilKick + 0.20f * env.Surge;
            CvCard(CellCore, c, R * 1.66f * bs, R * 1.66f * bs, 0f, CvEmerald, 0.72f * ca, 0.75f);
            CvCard(CellCore, c, R * 1.24f * bs, R * 1.24f * bs, 0f, CvJadeMint, 0.74f * ca, 0.35f);
            CvCard(CellCore, c, R * 0.66f * bs * (0.96f + 0.12f * hot), R * 0.66f * bs * (0.96f + 0.10f * hot), 0f, CvCyanWhite, Min(0.92f, 0.80f * hot) * ca, 0.10f);
            CvCard(CellCore, c, R * 0.36f * bs, R * 0.36f * bs, 0f, CvPureSpark, Min(0.94f, 0.78f * hot) * ca, 0.0f);
            float starW = (26f + 38f * env.Contract + 50f * env.RecoilKick + 18f * env.Surge) * Max(0.35f, bs);
            CvCard(CellStar, c, starW, starW * 0.86f, aimAng + 0.12f * Sin(f * 0.5f), CvPureSpark, Min(0.96f, (0.50f + 0.44f * env.Contract + 0.46f * env.RecoilKick) * ca), -0.5f);

            if (env.Contract > 0.08f)
                CvCard(CellHalo, c, R * (2.9f - 1.45f * env.Contract), R * (2.9f - 1.45f * env.Contract), f * 0.25f + seed, CvJadeMint, 0.62f * env.Contract * ca, -1.8f);
            if (env.RecoilKick > 0.12f)
            {
                float ex = R * (1.95f + 1.65f * (1f - env.RecoilKick));
                CvCard(CellHalo, c, ex, ex * 0.88f, aimAng + 0.4f, CvEmerald, 0.78f * env.RecoilKick * ca, -2.2f);
            }

            // 3D-tilted fractured orbital halos
            for (int rIdx = 0; rIdx < (quiet ? 1 : 2); rIdx++)
            {
                float radMul = rIdx == 0 ? 1.22f : 1.48f;
                float tx = (rIdx == 0 ? 1.04f : 1.18f) + 0.18f * Sin(f * 0.08f + rIdx);
                float ty = (rIdx == 0 ? 0.44f : -0.56f) + 0.15f * Cos(f * 0.07f + rIdx);
                float spin = f * (rIdx == 0 ? 0.14f : -0.11f) + seed * 0.7f + rIdx * 1.9f;
                float rad = R * radMul * he;
                float baseW = rIdx == 0 ? 5.8f : 4.4f;
                Vector3 cOut = rIdx == 0 ? CvEmerald : CvColdAzure;
                Vector3 cIn = rIdx == 0 ? CvCyanWhite : CvJadeMint;
                ReadOnlySpan<float> s0 = rIdx == 0 ? stackalloc float[] { 0.15f, 2.25f, 4.20f } : stackalloc float[] { 0.55f, 2.55f, 4.65f };
                ReadOnlySpan<float> sp = rIdx == 0 ? stackalloc float[] { 1.65f, 1.40f, 1.50f } : stackalloc float[] { 1.35f, 1.55f, 1.25f };
                for (int s = 0; s < 3; s++)
                {
                    const int rn = 16;
                    float mz = CvProjectRing3D(c, rad, s0[s], sp[s], rn, tx, ty, spin, 1f, s * 2.1f + f * 0.15f, 0.048f, ringPts, ringZ);
                    for (int i = 0; i < rn; i++)
                    {
                        float tp = Pow(Sin(MathF.PI * i / (rn - 1)), 0.65f);
                        float db = Math.Clamp(0.80f - ringZ[i] / Max(10f, rad) * 0.34f, 0.44f, 1.10f);
                        widthBuf[i] = baseW * 1.75f * tp;
                        alphaBuf[i] = 0.72f * ca * tp * db;
                    }
                    CvStrip(CellTrunk, ringPts.AsSpan(0, rn), widthBuf.AsSpan(0, rn), cOut, alphaBuf.AsSpan(0, rn), mz + 0.2f);
                    for (int i = 0; i < rn; i++)
                    {
                        float tp = Pow(Sin(MathF.PI * i / (rn - 1)), 0.65f);
                        float db = Math.Clamp(0.80f - ringZ[i] / Max(10f, rad) * 0.34f, 0.44f, 1.10f);
                        widthBuf[i] = baseW * 0.62f * tp;
                        alphaBuf[i] = 0.90f * ca * tp * db;
                    }
                    CvStrip(CellFilament, ringPts.AsSpan(0, rn), widthBuf.AsSpan(0, rn), cIn, alphaBuf.AsSpan(0, rn), mz);
                }
            }

            // Irregular fine surface micro-arcs crawling around spherical ionized edge + outer shell arcs
            int step = (int)Floor(f * 0.5f);
            int mCount = quiet ? 3 : 6;
            for (int k = 0; k < mCount; k++)
            {
                var rngS = new CvRng(seed * 47 + step * 23 + k * 79);
                float a0 = rngS.Range(0f, MathHelper.TwoPi);
                float span = rngS.Range(0.55f, 1.15f);
                const int mn = 9;
                for (int i = 0; i < mn; i++)
                {
                    float a = a0 + span * i / (mn - 1);
                    float rm = R * bs * (i == 0 || i == mn - 1 ? 0.97f : 0.98f + rngS.Range(-0.04f, 0.11f));
                    ringPts[i] = c + CvRot(a) * rm;
                    float tp = Pow(Sin(MathF.PI * i / (mn - 1)), 0.5f);
                    widthBuf[i] = 3.0f * Max(0.4f, bs) * tp;
                    alphaBuf[i] = 0.68f * ca * tp;
                }
                CvStrip(CellTrunk, ringPts.AsSpan(0, mn), widthBuf.AsSpan(0, mn), k % 3 != 0 ? CvEmerald : CvColdAzure, alphaBuf.AsSpan(0, mn), -2.6f);
                for (int i = 0; i < mn; i++)
                {
                    float tp = Pow(Sin(MathF.PI * i / (mn - 1)), 0.5f);
                    widthBuf[i] = 1.25f * Max(0.4f, bs) * tp;
                    alphaBuf[i] = 0.90f * ca * tp;
                }
                CvStrip(CellFilament, ringPts.AsSpan(0, mn), widthBuf.AsSpan(0, mn), CvCyanWhite, alphaBuf.AsSpan(0, mn), -2.8f);
            }
            if (!quiet)
            {
                for (int k = 0; k < 4; k++)
                {
                    var rng = new CvRng(seed * 31 + step * 17 + k * 101);
                    float a0 = rng.Range(0f, MathHelper.TwoPi);
                    float span = rng.Range(0.85f, 1.75f);
                    Vector2 ps = c + CvRot(a0) * (R * rng.Range(0.76f, 1.24f) * he);
                    Vector2 pe = c + CvRot(a0 + span) * (R * rng.Range(0.82f, 1.34f) * he);
                    int bn = CvFractalBolt(ps, pe, seed * 97 + step * 41 + k * 29, 6.8f * Max(0.5f, he), 3, rng.Range(-4.5f, 4.5f), boltFork);
                    float dp = (k & 1) == 0 ? -8f : 8f;
                    for (int i = 0; i < bn; i++)
                    {
                        float tp = Pow(Sin(MathF.PI * i / (bn - 1)), 0.55f);
                        widthBuf[i] = (3.4f + 2f * env.RecoilKick) * tp;
                        alphaBuf[i] = 0.54f * ca * tp;
                    }
                    CvStrip(CellTrunk, boltFork.AsSpan(0, bn), widthBuf.AsSpan(0, bn), (k & 1) == 0 ? CvEmerald : CvColdAzure, alphaBuf.AsSpan(0, bn), dp + 0.1f);
                    for (int i = 0; i < bn; i++)
                    {
                        float tp = Pow(Sin(MathF.PI * i / (bn - 1)), 0.55f);
                        widthBuf[i] = (1.5f + 0.8f * env.RecoilKick) * tp;
                        alphaBuf[i] = 0.85f * ca * tp;
                    }
                    CvStrip(CellFilament, boltFork.AsSpan(0, bn), widthBuf.AsSpan(0, bn), CvCyanWhite, alphaBuf.AsSpan(0, bn), dp);
                }
            }
        }

        // Recoil peeling arcs (frames 11..23)
        if (!quiet && f >= 11f && f <= 23f)
        {
            float age = f - 11f;
            int stepW = (int)Floor(f * 0.5f);
            for (int k = 0; k < 5; k++)
            {
                var rk = new CvRng(seed * 53 + k * 37);
                float baseA = aimAng + rk.Range(-2.7f, 2.7f);
                float life = rk.Range(6.5f, 11.5f);
                float driftA = rk.Range(-0.4f, 0.4f);
                float fanA = rk.Range(-0.55f, 0.55f);
                if (age > life) continue;
                float u = age / life;
                Vector2 pw0 = c + CvRot(baseA + u * driftA) * (R * (0.95f + 1.35f * CvEaseOutCubic(u)));
                Vector2 pw1 = c + CvRot(baseA + fanA) * (R * (1.35f + 2.45f * CvEaseOutCubic(u)));
                int wn = CvFractalBolt(pw0, pw1, seed * 211 + stepW * 23 + k * 19, 7.5f * (0.6f + 0.7f * u), 3, 0f, boltFork);
                float al = Pow(1f - u, 1.25f);
                for (int i = 0; i < wn; i++)
                {
                    float tp = Pow(Sin(MathF.PI * i / (wn - 1)), 0.6f);
                    widthBuf[i] = 3.8f * (1f - 0.5f * u) * tp;
                    alphaBuf[i] = 0.58f * al * tp;
                }
                CvStrip(CellTrunk, boltFork.AsSpan(0, wn), widthBuf.AsSpan(0, wn), (k & 1) == 0 ? CvEmerald : CvColdAzure, alphaBuf.AsSpan(0, wn), -9f);
                for (int i = 0; i < wn; i++)
                {
                    float tp = Pow(Sin(MathF.PI * i / (wn - 1)), 0.6f);
                    widthBuf[i] = 1.5f * (1f - 0.5f * u) * tp;
                    alphaBuf[i] = 0.82f * al * tp;
                }
                CvStrip(CellFilament, boltFork.AsSpan(0, wn), widthBuf.AsSpan(0, wn), CvCyanWhite, alphaBuf.AsSpan(0, wn), -9.2f);
            }
        }

        // Implosion snap flash (frames 33..39)
        if (env.CollapseSnap > 0.02f)
        {
            float cs = env.CollapseSnap;
            CvCard(CellStar, c, 64f * (0.4f + 0.95f * cs), 64f * (0.4f + 0.95f * cs), 0.4f + f * 0.12f, CvCyanWhite, 0.96f * cs, -2f);
            CvCard(CellImpact, c, 46f * (1.28f - 0.48f * cs), 46f * (1.28f - 0.48f * cs), f * 0.2f, CvEmerald, 0.84f * cs, -1.5f);
        }

        // Collapse shattered residual arc shards + cold-flame scatter (frames 34..48)
        if (f >= 34.5f)
        {
            float age = f - 34.5f;
            int stepC = (int)Floor(f * 0.5f);
            int aCount = quiet ? 4 : 8;
            for (int k = 0; k < aCount; k++)
            {
                var rk = new CvRng(seed * 89 + k * 43);
                float ang = rk.Range(0f, MathHelper.TwoPi);
                float life = rk.Range(7.5f, 13.5f);
                float distMul = rk.Range(0.7f, 1.25f);
                float segL = rk.Range(15f, 28f);
                float bend = rk.Range(-0.85f, 0.85f);
                if (age > life) continue;
                float u = age / life;
                Vector2 pa = c + CvRot(ang) * (6f + 44f * CvEaseOutCubic(u) * distMul);
                Vector2 pb = pa + CvRot(ang + bend) * (segL * (1f - 0.45f * u));
                int cn = CvFractalBolt(pa, pb, seed * 313 + stepC * 19 + k * 31, 5.5f, 2, 0f, boltSub);
                float al = (1f - u) * (0.72f + 0.28f * (((int)f + k) & 1));
                for (int i = 0; i < cn; i++)
                {
                    float tp = Pow(Sin(MathF.PI * i / (cn - 1)), 0.5f);
                    widthBuf[i] = 4.4f * (1f - 0.35f * u) * tp;
                    alphaBuf[i] = 0.72f * al * tp;
                }
                CvStrip(CellTrunk, boltSub.AsSpan(0, cn), widthBuf.AsSpan(0, cn), (k & 1) == 0 ? CvColdAzure : CvEmerald, alphaBuf.AsSpan(0, cn), -7f);
                for (int i = 0; i < cn; i++)
                {
                    float tp = Pow(Sin(MathF.PI * i / (cn - 1)), 0.5f);
                    widthBuf[i] = 1.8f * (1f - 0.35f * u) * tp;
                    alphaBuf[i] = 0.92f * al * tp;
                }
                CvStrip(CellFilament, boltSub.AsSpan(0, cn), widthBuf.AsSpan(0, cn), CvCyanWhite, alphaBuf.AsSpan(0, cn), -7.2f);
            }
        }
        if (f >= 33.8f)
        {
            float age = f - 33.8f;
            var rc = new CvRng(seed + 777);
            int wCount = quiet ? 6 : 13;
            for (int k = 0; k < wCount; k++)
            {
                float ang = rc.Range(0f, MathHelper.TwoPi);
                float spd = rc.Range(2.2f, 5.2f);
                float life = rc.Range(10f, 15f);
                float up = rc.Range(10f, 22f);
                float sz0 = rc.Range(17f, 29f);
                float spinD = rc.Range(-1.5f, 1.5f);
                if (age > life) continue;
                float u = age / life;
                float dist = spd * (1f - Exp(-age * 0.22f)) * 13.5f;
                Vector2 wp = c + CvRot(ang) * dist + new Vector2(2.8f * Sin(u * 4.5f + k), -u * up);
                float sz = sz0 * (0.78f + 0.50f * u);
                Vector3 col = k % 3 == 0 ? Vector3.Lerp(CvCyanWhite, CvColdAzure, CvUnit(u * 1.3f)) : Vector3.Lerp(CvColdAzure, CvSpectralBlue, u * 0.85f);
                CvCard((k & 1) == 0 ? CellFlame : CellWisp, wp, sz, sz * 0.60f, ang + u * spinD, col, Pow(1f - u, 1.05f) * 0.92f, -6f);
            }
        }

        // Outward-drifting energy motes during active orb life
        if (!quiet && f < 36f)
        {
            var rm = new CvRng(seed + 404);
            for (int k = 0; k < 18; k++)
            {
                float birth = rm.Range(0f, 28f);
                float life = rm.Range(11f, 20f);
                float ang = rm.Range(0f, MathHelper.TwoPi);
                float spd = rm.Range(18f, 52f);
                float sz0 = rm.Range(6f, 11.5f);
                float age = f - birth;
                if (age < 0f || age > life) continue;
                float u = age / life;
                Vector2 mp = c + CvRot(ang + 0.35f * u) * (R * 0.75f + spd * CvEaseOutCubic(u)) + new Vector2(3.5f * Sin(u * 5f + k), -13f * u);
                float al = Pow(Sin(u * MathF.PI), 0.72f) * 0.84f;
                if (k % 3 == 0)
                    CvCard(CellWisp, mp, 12.5f * (1f - 0.35f * u), 8.2f * (1f - 0.35f * u), ang - 0.4f, CvColdAzure, al * 0.78f, -5f);
                else
                {
                    float sz = sz0 * (1f - 0.38f * u);
                    CvCard(CellShard, mp, sz * 1.45f, sz * 0.68f, ang + 0.3f * Sin(f * 0.4f + k), (k & 1) == 0 ? CvEmerald : CvCyanWhite, al, -6f);
                }
            }
        }
    }

    // ── V3 Multi-Strand Intertwined Organic Lightning (with explosive 1st surge + deep-cyan daytime contrast) ──
    static void CvDrawLightning(float f, Vector2 orbPos, Vector2 targetPos, int seed, bool additive, bool quiet)
    {
        var env = CvOrbEnvelope(f);
        if (!env.Alive || !env.DischargeOn || env.DischargeStr <= 0.01f) return;
        Vector2 dvec = targetPos - orbPos;
        float dist = Max(20f, dvec.Length());
        Vector2 uDir = dvec / dist;
        Vector2 nDir = new(-uDir.Y, uDir.X);
        float aimAng = dvec.ToRotation();
        Vector2 hover = new(1.6f * Sin(f * 0.21f + seed * 0.3f), 2.2f * Cos(f * 0.17f + seed * 0.7f));
        Vector2 kickBack = -CvRot(aimAng) * (5.2f * env.RecoilKick + 1.8f * env.Surge);
        Vector2 start = orbPos + hover + kickBack + uDir * (14f * env.BodyScale);
        float reach = f < 12.2f ? CvEaseOutCubic((f - 10.5f) / 1.7f) : 1f;
        Vector2 end = start + (targetPos - start) * reach;
        float ds = env.DischargeStr;
        float surgePos = ((f - 11f) * 0.16f) % 1f;
        float firstBurst = CvEaseOutExpo((f - 10.5f) / 1.4f) * Exp(-Max(0f, f - 12.2f) / 2.2f);
        float burstW = 1f + 0.95f * firstBurst;
        float burstCoreW = 1f + 0.88f * firstBurst;

        int stepCur = (int)Floor(f * 0.5f);
        int poseCount = (!quiet && ((int)f & 1) == 1 && f >= 12f) ? 2 : 1;

        for (int pIdx = 0; pIdx < poseCount; pIdx++)
        {
            int stepId = pIdx == 0 ? stepCur : stepCur - 1;
            float ghostW = pIdx == 0 ? 1f : 0.34f;

            // A. Primary Master Trunk
            var rngT = new CvRng(seed * 131 + stepId * 59);
            float bias0 = rngT.Range(-15f, 15f) * (dist / 240f);
            int n = CvFractalBolt(start, end, seed * 131 + stepId * 59 + 3, 21f * (dist / 240f), 4, bias0, boltMain);
            for (int i = 0; i < n; i++)
            {
                float su = i / (float)(n - 1);
                float wave = 1f + 0.58f * Exp(-Pow((su - surgePos) / 0.16f, 2f));
                widthBuf[i] = (0.78f + 0.24f * Sin(su * MathF.PI)) * (0.85f + 0.25f * rngT.Next01()) * wave;
            }
            float dsClamp = Min(1.18f, ds);
            if (!additive)
            {
                for (int i = 0; i < n; i++) { alphaBuf[i] = 0.88f * Min(1f, ds * (1f + 0.35f * firstBurst)) * ghostW; }
                // Deep-cyan silhouette backing
                Span<float> wTmp = stackalloc float[n];
                for (int i = 0; i < n; i++) wTmp[i] = 22.5f * widthBuf[i] * burstW * dsClamp;
                CvStrip(CellTrunk, boltMain.AsSpan(0, n), wTmp, CvDeepCyanInk, alphaBuf.AsSpan(0, n), 5.2f);
                for (int i = 0; i < n; i++)
                {
                    wTmp[i] = 14.5f * widthBuf[i] * burstW * dsClamp;
                    alphaBuf[i] = 0.74f * Min(1f, ds * (1f + 0.25f * firstBurst)) * ghostW;
                }
                CvStrip(CellTrunk, boltMain.AsSpan(0, n), wTmp, CvTealContrast, alphaBuf.AsSpan(0, n), 4.6f);
            }
            else
            {
                Span<float> wTmp = stackalloc float[n];
                for (int i = 0; i < n; i++) { wTmp[i] = 28f * widthBuf[i] * burstW * dsClamp; alphaBuf[i] = (0.56f + 0.34f * firstBurst) * ds * ghostW; }
                CvStrip(CellTrunk, boltMain.AsSpan(0, n), wTmp, CvDeepEmerald, alphaBuf.AsSpan(0, n), -1.6f);
                for (int i = 0; i < n; i++) { wTmp[i] = 17.5f * widthBuf[i] * burstW * dsClamp; alphaBuf[i] = Min(1f, (0.80f + 0.22f * firstBurst) * ds) * ghostW; }
                CvStrip(CellTrunk, boltMain.AsSpan(0, n), wTmp, CvEmerald, alphaBuf.AsSpan(0, n), -2.0f);
                if (pIdx == 0 && !quiet)
                {
                    for (int i = 0; i < n; i++) { wTmp[i] = 28f * widthBuf[i] * (1f + 0.55f * firstBurst) * Min(1.1f, ds); alphaBuf[i] = (0.44f + 0.28f * firstBurst) * ds; }
                    CvStrip(CellPlasma, boltMain.AsSpan(0, n), wTmp, Vector3.Lerp(CvEmerald, CvSpectralBlue, 0.30f), alphaBuf.AsSpan(0, n), -1.5f, (f * 0.12f) % 1f);
                }
                for (int i = 0; i < n; i++) { wTmp[i] = 8.8f * widthBuf[i] * burstCoreW * dsClamp; alphaBuf[i] = Min(1f, (0.76f + 0.24f * firstBurst) * ds) * ghostW; }
                CvStrip(CellTrunk, boltMain.AsSpan(0, n), wTmp, CvJadeMint, alphaBuf.AsSpan(0, n), -3.0f);
                for (int i = 0; i < n; i++) { wTmp[i] = 4.3f * widthBuf[i] * burstCoreW * dsClamp; alphaBuf[i] = Min(1f, (0.98f + 0.15f * firstBurst) * ds) * ghostW; }
                CvStrip(CellFilament, boltMain.AsSpan(0, n), wTmp, CvPureSpark, alphaBuf.AsSpan(0, n), -4.0f);

                if (firstBurst > 0.15f && pIdx == 0)
                {
                    for (int i = 0; i < n; i++) { wTmp[i] = 6.2f * widthBuf[i] * firstBurst; alphaBuf[i] = 0.78f * firstBurst; }
                    CvStrip(CellTrunk, boltMain.AsSpan(0, n), wTmp, CvCyanWhite, alphaBuf.AsSpan(0, n), -3.7f);
                    CvCard(CellImpact, start, 42f * firstBurst, 42f * firstBurst, aimAng + 0.3f * Sin(f), CvEmerald, 0.78f * firstBurst, -4.4f);
                    CvCard(CellStar, start, 56f * firstBurst, 34f * firstBurst, aimAng, CvPureSpark, 0.92f * firstBurst, -4.8f);
                }
                if (pIdx == 0)
                {
                    for (int idx = 2; idx < n - 2; idx += 3)
                    {
                        if (rngT.Next01() < (0.60f + 0.25f * firstBurst))
                        {
                            float kw = rngT.Range(9.5f, 18f) * (1f + 0.45f * firstBurst) * ds;
                            CvCard(CellStar, boltMain[idx], kw, kw, aimAng + rngT.Range(-0.8f, 0.8f), CvCyanWhite, Min(0.95f, (0.68f + 0.26f * firstBurst) * ds), -4.5f);
                        }
                    }
                }
            }

            // B. 2 Intertwined Braided Secondary Strands
            int bCount = quiet ? 1 : 2;
            for (int bIdx = 0; bIdx < bCount; bIdx++)
            {
                int bStep = (int)Floor((f + bIdx) * 0.5f) - pIdx;
                var rngB = new CvRng(seed * 193 + bStep * 71 + bIdx * 41);
                float rimA = aimAng + (bIdx == 0 ? 0.58f : -0.58f) + rngB.Range(-0.20f, 0.20f);
                Vector2 bStart = orbPos + hover + kickBack + CvRot(rimA) * (16.5f * env.BodyScale);
                float sign0 = bIdx == 0 ? 1f : -1f;
                if ((bStep & 1) == 1) sign0 = -sign0;
                float w1 = sign0 * rngB.Range(11f, 21f) * (dist / 240f);
                float w2 = -sign0 * rngB.Range(11f, 20f) * (dist / 240f);
                Vector2 bp1 = bStart + (end - bStart) * rngB.Range(0.28f, 0.40f) + nDir * w1;
                Vector2 bp2 = bStart + (end - bStart) * rngB.Range(0.62f, 0.74f) + nDir * w2;
                int n1 = CvFractalBolt(bStart, bp1, seed * 227 + bStep * 37 + bIdx * 13, 10.5f * (dist / 240f), 3, 0f, boltFork);
                int bn = 0;
                for (int i = 0; i < n1; i++) boltBraid[bn++] = boltFork[i];
                int n2 = CvFractalBolt(bp1, bp2, seed * 241 + bStep * 41 + bIdx * 17, 11.5f * (dist / 240f), 3, 0f, boltFork);
                for (int i = 1; i < n2 && bn < boltBraid.Length; i++) boltBraid[bn++] = boltFork[i];
                int n3 = CvFractalBolt(bp2, end, seed * 251 + bStep * 43 + bIdx * 19, 10f * (dist / 240f), 3, 0f, boltFork);
                for (int i = 1; i < n3 && bn < boltBraid.Length; i++) boltBraid[bn++] = boltFork[i];

                Span<float> eb = stackalloc float[bn];
                Span<float> wTmp = stackalloc float[bn];
                for (int i = 0; i < bn; i++)
                {
                    float su = i / (float)(bn - 1);
                    eb[i] = (0.58f + 0.42f * Sin(su * MathF.PI)) * (0.80f + 0.28f * rngB.Next01()) * (1f + 0.35f * firstBurst);
                }
                Vector3 scol = bIdx == 1 ? CvColdAzure : CvEmerald;
                if (!additive)
                {
                    for (int i = 0; i < bn; i++) { wTmp[i] = 13f * eb[i]; alphaBuf[i] = 0.76f * ds * ghostW; }
                    CvStrip(CellTrunk, boltBraid.AsSpan(0, bn), wTmp, CvDeepCyanInk, alphaBuf.AsSpan(0, bn), 5.6f);
                    for (int i = 0; i < bn; i++) { wTmp[i] = 7.6f * eb[i]; alphaBuf[i] = 0.58f * ds * ghostW; }
                    CvStrip(CellTrunk, boltBraid.AsSpan(0, bn), wTmp, CvTealContrast, alphaBuf.AsSpan(0, bn), 5.3f);
                }
                else
                {
                    for (int i = 0; i < bn; i++) { wTmp[i] = 12.2f * eb[i]; alphaBuf[i] = 0.72f * ds * ghostW; }
                    CvStrip(CellTrunk, boltBraid.AsSpan(0, bn), wTmp, scol, alphaBuf.AsSpan(0, bn), -2.4f);
                    for (int i = 0; i < bn; i++) { wTmp[i] = 3.0f * eb[i]; alphaBuf[i] = 0.94f * ds * ghostW; }
                    CvStrip(CellFilament, boltBraid.AsSpan(0, bn), wTmp, CvCyanWhite, alphaBuf.AsSpan(0, bn), -3.6f);
                }
            }

            // C. Ephemeral Fine Branching Forks (flashing at real sharp bends of the main trunk)
            if (pIdx == 0)
            {
                var rngF = new CvRng(seed * 307 + (int)f * 83);
                int nForks = quiet ? 4 : rngF.RangeInt(8, 13) + (firstBurst > 0.25f ? 3 : 0);
                for (int k = 0; k < nForks; k++)
                {
                    int idx = rngF.RangeInt(2, n - 2);
                    Vector2 fp0 = boltMain[idx];
                    float sideS = (k & 1) == 0 ? 1f : -1f;
                    float fAng = aimAng + sideS * rngF.Range(0.32f, 1.25f);
                    float fLen = rngF.Range(26f, 68f) * Min(1.05f, dist / 200f) * (1f + 0.22f * firstBurst);
                    Vector2 fp1 = fp0 + CvRot(fAng) * fLen;
                    int fn = CvFractalBolt(fp0, fp1, seed * 409 + (int)f * 29 + k * 17, 10.5f, 3, 0f, boltFork);
                    Span<float> wTmp = stackalloc float[fn];
                    if (!additive)
                    {
                        for (int i = 0; i < fn; i++)
                        {
                            float tp = Pow(1f - i / (float)(fn - 1), 0.65f);
                            wTmp[i] = 7.2f * tp; alphaBuf[i] = 0.68f * ds * tp;
                        }
                        CvStrip(CellTrunk, boltFork.AsSpan(0, fn), wTmp, CvDeepCyanInk, alphaBuf.AsSpan(0, fn), 6f);
                    }
                    else
                    {
                        Vector3 cf = k % 3 != 0 ? CvEmerald : CvColdAzure;
                        for (int i = 0; i < fn; i++)
                        {
                            float tp = Pow(1f - i / (float)(fn - 1), 0.65f);
                            wTmp[i] = 7.8f * tp; alphaBuf[i] = 0.74f * ds * tp;
                        }
                        CvStrip(CellTrunk, boltFork.AsSpan(0, fn), wTmp, cf, alphaBuf.AsSpan(0, fn), -2.8f);
                        for (int i = 0; i < fn; i++)
                        {
                            float tp = Pow(1f - i / (float)(fn - 1), 0.65f);
                            wTmp[i] = 2.3f * tp; alphaBuf[i] = 0.94f * ds * tp;
                        }
                        CvStrip(CellFilament, boltFork.AsSpan(0, fn), wTmp, CvCyanWhite, alphaBuf.AsSpan(0, fn), -3.8f);
                        if (!quiet && fLen > 36f && fn >= 5)
                        {
                            Vector2 sub0 = boltFork[fn / 2];
                            Vector2 sub1 = sub0 + CvRot(fAng + sideS * rngF.Range(0.35f, 0.98f)) * rngF.Range(16f, 30f);
                            int sn2 = CvFractalBolt(sub0, sub1, seed * 503 + (int)f * 19 + k * 7, 5f, 2, 0f, boltSub);
                            Span<float> w2 = stackalloc float[sn2];
                            for (int i = 0; i < sn2; i++) { float tp = Pow(1f - i / (float)(sn2 - 1), 0.75f); w2[i] = 4.4f * tp; alphaBuf[i] = 0.62f * ds * tp; }
                            CvStrip(CellTrunk, boltSub.AsSpan(0, sn2), w2, CvEmerald, alphaBuf.AsSpan(0, sn2), -3.2f);
                            for (int i = 0; i < sn2; i++) { float tp = Pow(1f - i / (float)(sn2 - 1), 0.75f); w2[i] = 1.7f * tp; alphaBuf[i] = 0.86f * ds * tp; }
                            CvStrip(CellFilament, boltSub.AsSpan(0, sn2), w2, CvJadeMint, alphaBuf.AsSpan(0, sn2), -3.9f);
                        }
                    }
                }
            }
        }
    }

    // ── V3 Enemy Impact Burst + Fine Sparks + 3D Coiling Residual Current ──
    static void CvDrawImpact(float f, Vector2 orbPos, Vector2 targetPos, int seed, bool additive, bool quiet)
    {
        if (f < 11.8f || f > 44f) return;
        float aimAng = (targetPos - orbPos).ToRotation();
        float hitAge = f - 11.8f;
        float initialPop = CvEaseOutExpo(hitAge / 1.5f) * Exp(-Max(0f, hitAge - 1f) / 4.2f);
        float sustain = f <= 34.5f ? 1f - CvPhase(f, 31.5f, 34.2f) : 0f;
        float crackle = 0.65f + 0.35f * Sin(f * 1.45f + seed)
            + 0.45f * Exp(-Pow((f - 18.2f) / 1.6f, 2f))
            + 0.40f * Exp(-Pow((f - 25.7f) / 1.7f, 2f));
        float burstStr = Math.Clamp(initialPop * 1.15f + sustain * 0.58f * crackle, 0f, 1.25f);

        // 1. Local Thunder Burst
        if (burstStr > 0.02f)
        {
            if (!additive)
            {
                float szB = 54f + 34f * initialPop;
                CvCard(CellImpact, targetPos, szB, szB, f * 0.31f + seed, CvDeepCyanInk, 0.78f * Min(1f, burstStr), 12f);
                CvCard(CellCore, targetPos, 44f * (0.85f + 0.55f * initialPop), 44f * (0.85f + 0.55f * initialPop), 0f, CvTealContrast, 0.58f * Min(1f, burstStr), 14f);
            }
            else
            {
                var rngI = new CvRng(seed * 613 + (int)Floor(f * 0.5f) * 29);
                float szI = (44f + 50f * initialPop) * rngI.Range(0.88f, 1.16f);
                CvCard(CellImpact, targetPos, szI, szI, rngI.Range(0f, MathHelper.TwoPi), CvEmerald, 0.88f * Min(1f, burstStr), -4f);
                CvCard(CellImpact, targetPos, szI * 0.66f, szI * 0.66f, rngI.Range(0f, MathHelper.TwoPi), CvCyanWhite, 0.94f * Min(1f, burstStr), -4.5f);
                if (initialPop > 0.08f || ((int)f % 3 == 0 && sustain > 0.18f))
                {
                    float sw = 48f + 52f * initialPop;
                    CvCard(CellStar, targetPos, sw, sw * 0.86f, aimAng + 0.25f * Sin(f), CvPureSpark, Min(0.98f, 0.96f * initialPop + 0.56f * sustain), -5f);
                }
                if (initialPop > 0.06f && !quiet)
                {
                    float uPop = CvUnit(hitAge / 6.5f);
                    for (int k = 0; k < 4; k++)
                    {
                        float ac = aimAng + (k - 1.5f) * 1.35f + 0.55f * uPop;
                        Vector2 cp = targetPos + CvRot(ac) * (12f + 36f * CvEaseOutCubic(uPop));
                        CvCard(CellCrescent, cp, 34f * (0.75f + 0.58f * uPop), 16f, ac + MathF.PI * 0.5f, (k & 1) == 0 ? CvEmerald : CvColdAzure, 0.88f * (1f - uPop), -4.2f);
                    }
                }
            }
        }

        // 2. Ballistic Electric Sparks
        if (additive)
        {
            var rngS = new CvRng(seed * 709 + 11);
            int spCount = quiet ? 10 : 28;
            for (int k = 0; k < spCount; k++)
            {
                float birth = 11.8f + (k < 12 ? rngS.Range(0f, 2.5f) : rngS.Range(2.5f, 22f));
                float life = rngS.Range(8.5f, 16f);
                float ang = aimAng + rngS.Range(-2.7f, 2.7f);
                float v0 = rngS.Range(5.2f, 11.8f);
                float jx = rngS.Range(-2f, 2f), jy = rngS.Range(-2f, 2f);
                float ln0 = rngS.Range(11f, 22f), wd0 = rngS.Range(2.8f, 5.2f);
                float age = f - birth;
                if (age < 0f || age > life) continue;
                float u = age / life;
                float drag = (1f - Exp(-age * 0.22f)) / 0.22f;
                Vector2 ps = targetPos + CvRot(ang) * (v0 * drag) + new Vector2(jx * Sin(age * 2.5f), 0.14f * age * age + jy * Cos(age * 2.3f));
                float velAng = Atan2(Sin(ang) * v0 * Exp(-age * 0.22f) + 0.28f * age, Cos(ang) * v0 * Exp(-age * 0.22f));
                float al = Pow(1f - u, 1.05f) * (0.76f + 0.24f * (((int)f + k) & 1));
                Vector3 col = u < 0.30f ? CvPureSpark : (k % 3 != 0 ? CvEmerald : CvColdAzure);
                CvCard((k & 1) == 0 ? CellNeedle : CellShard, ps, ln0 * (1f - 0.48f * u), wd0 * (1f - 0.32f * u), velAng, col, al, -6f);
            }
        }

        // 3. 3D Coiling Residual Current wrapping around struck enemy
        if (f >= 12.5f && f <= 43.5f)
        {
            float coilEnv = CvEase((f - 12.5f) / 2f) * (1f - CvPhase(f, 35f, 43.5f));
            if (coilEnv <= 0.02f) return;
            int stepC = (int)Floor(f * 0.5f);
            int cCount = quiet ? 2 : 4;
            for (int k = 0; k < cCount; k++)
            {
                var rngC = new CvRng(seed * 811 + stepC * 31 + k * 53);
                if (f > 35.5f && rngC.Next01() < (f - 35.5f) / 11f) continue;
                float rad = rngC.Range(16f, 26f) * (1f - 0.14f * CvPhase(f, 36f, 43.5f));
                float tx = 0.96f + 0.24f * k;
                float ty = ((k & 1) == 1 ? -0.58f : 0.50f) + 0.20f * Sin(f * 0.14f + k);
                float spin = f * ((k & 1) == 0 ? 0.24f : -0.20f) + k * 1.65f + seed;
                float a0 = rngC.Range(0f, MathHelper.TwoPi);
                float span = rngC.Range(1.6f, 2.9f);
                const int cn = 12;
                float mz = CvProjectRing3D(targetPos, rad, a0, span, cn, tx, ty, spin, 1.24f, 0f, 0f, ringPts, ringZ);
                for (int i = 1; i < cn - 1; i++)
                    ringPts[i] += new Vector2(rngC.Range(-4.4f, 4.4f), rngC.Range(-4.4f, 4.4f));
                float df = Math.Clamp(0.80f - mz / 28f * 0.34f, 0.44f, 1.08f);
                float cool = CvPhase(f, 34f, 42.5f);
                Vector3 cOut = Vector3.Lerp((k & 1) == 0 ? CvEmerald : CvColdAzure, CvSpectralBlue, cool * 0.72f);
                Vector3 cIn = Vector3.Lerp(CvCyanWhite, CvColdAzure, cool * 0.55f);
                if (!additive)
                {
                    for (int i = 0; i < cn; i++) { float tp = Pow(Sin(MathF.PI * i / (cn - 1)), 0.5f); widthBuf[i] = 4.8f * tp; alphaBuf[i] = 0.66f * coilEnv * tp; }
                    CvStrip(CellTrunk, ringPts.AsSpan(0, cn), widthBuf.AsSpan(0, cn), CvDeepCyanInk, alphaBuf.AsSpan(0, cn), mz + 0.3f);
                }
                else
                {
                    for (int i = 0; i < cn; i++) { float tp = Pow(Sin(MathF.PI * i / (cn - 1)), 0.5f); widthBuf[i] = 6.2f * tp; alphaBuf[i] = 0.74f * coilEnv * tp * df; }
                    CvStrip(CellTrunk, ringPts.AsSpan(0, cn), widthBuf.AsSpan(0, cn), cOut, alphaBuf.AsSpan(0, cn), mz + 0.1f);
                    for (int i = 0; i < cn; i++) { float tp = Pow(Sin(MathF.PI * i / (cn - 1)), 0.5f); widthBuf[i] = 2.1f * tp; alphaBuf[i] = 0.94f * coilEnv * tp * df; }
                    CvStrip(CellFilament, ringPts.AsSpan(0, cn), widthBuf.AsSpan(0, cn), cIn, alphaBuf.AsSpan(0, cn), mz);
                }
            }
        }
    }

    // ── Public Entry Points for WakeTrace (Left-Click & Right-Click Keep Watch) ──
    internal static void DrawColdVotiveCast(Vector2 camera, float frame, Vector2 orbWorld, Vector2 targetWorld,
        bool hasEnemy, bool refrain, float refrainHalfHeight, int seed, float opacity, bool quiet)
    {
        Vector2 orbScr = orbWorld - camera;
        if (!InRange(orbScr, 360f)) return;
        float timeSec = frame / 60f;
        Vector2 tgtScr = targetWorld - camera;

        for (int pass = 0; pass < 2; pass++)
        {
            bool add = pass == 1;
            CvBeginPass(add, opacity);
            if (!refrain)
            {
                CvDrawOrb(frame, orbScr, tgtScr, seed, add, quiet);
                CvDrawLightning(frame, orbScr, tgtScr, seed, add, quiet);
                if (hasEnemy) CvDrawImpact(frame, orbScr, tgtScr, seed, add, quiet);
            }
            else
            {
                // Right-click Keep Watch: stationary ball-lightning orb discharging straight up & down
                Vector2 upScr = orbScr - new Vector2(0f, Max(28f, refrainHalfHeight));
                Vector2 dnScr = orbScr + new Vector2(0f, Max(28f, refrainHalfHeight));
                CvDrawOrb(frame, orbScr, upScr, seed, add, quiet);
                if (refrainHalfHeight > 18f)
                {
                    CvDrawLightning(frame, orbScr, upScr, seed + 17, add, quiet);
                    CvDrawLightning(frame, orbScr, dnScr, seed + 53, add, quiet);
                }
                if (hasEnemy) CvDrawImpact(frame, orbScr, tgtScr, seed, add, quiet);
            }
            CvFlushPass(timeSec);
        }

        if (!Main.dedServ && !quiet)
        {
            Lighting.AddLight(orbWorld, new Vector3(0.14f, 0.88f, 0.66f) * (0.65f * opacity * Glass.Flash));
            if (hasEnemy && frame >= 11f && frame <= 34f)
                Lighting.AddLight(targetWorld, new Vector3(0.18f, 0.96f, 0.74f) * (0.55f * opacity * Glass.Flash));
        }
    }

    // ── Lingering Post-Cast Implosion & Coiling Residual Current Pool (frames 35..49) ──
    struct CvAftermath
    {
        public Vector2 OrbWorld, TargetWorld;
        public int NpcIndex, Seed;
        public float Frame, Opacity;
        public bool HasEnemy, Active;
        public uint LastTick;
    }

    static readonly CvAftermath[] cvAftermaths = new CvAftermath[16];
    static int cvAfterCursor;

    internal static void SpawnColdVotiveAftermath(Vector2 orbWorld, Vector2 targetWorld, bool hasEnemy, int npcIndex, int seed, float startFrame, float opacity)
    {
        if (Main.dedServ) return;
        ref var a = ref cvAftermaths[cvAfterCursor++ % cvAftermaths.Length];
        a = new CvAftermath
        {
            OrbWorld = orbWorld,
            TargetWorld = targetWorld,
            HasEnemy = hasEnemy,
            NpcIndex = npcIndex,
            Seed = seed,
            Frame = startFrame,
            Opacity = opacity,
            Active = true,
            LastTick = Main.GameUpdateCount,
        };
    }

    static void SubmitColdVotiveAftermath(Vector2 camera)
    {
        bool quiet = Glass.Quiet;
        uint now = Main.GameUpdateCount;
        for (int i = 0; i < cvAftermaths.Length; i++)
        {
            ref var a = ref cvAftermaths[i];
            if (!a.Active) continue;
            if (a.LastTick != now)
            {
                a.Frame += 1f;
                a.LastTick = now;
                if (a.HasEnemy && (uint)a.NpcIndex < Main.maxNPCs)
                {
                    var npc = Main.npc[a.NpcIndex];
                    if (npc.active) a.TargetWorld = npc.Center;
                }
                if (a.Frame > 48.5f) { a.Active = false; continue; }
            }
            Vector2 orbScr = a.OrbWorld - camera;
            Vector2 tgtScr = a.TargetWorld - camera;
            if (!InRange(orbScr, 260f) && !InRange(tgtScr, 200f)) continue;
            float timeSec = a.Frame / 60f;
            for (int pass = 0; pass < 2; pass++)
            {
                bool add = pass == 1;
                CvBeginPass(add, a.Opacity);
                CvDrawOrb(a.Frame, orbScr, tgtScr, a.Seed, add, quiet);
                if (a.HasEnemy) CvDrawImpact(a.Frame, orbScr, tgtScr, a.Seed, add, quiet);
                CvFlushPass(timeSec);
            }
        }
    }

    static void ResetColdVotiveAftermath() => Array.Clear(cvAftermaths);
}
