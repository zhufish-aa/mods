using System;
using Microsoft.Xna.Framework;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

internal static class Filigree
{
    internal static readonly Spectrum Aureate = new(new Color(44, 21, 37), new Color(255, 196, 86), new Color(255, 253, 224));
    internal static readonly Spectrum Frosted = new(new Color(14, 29, 68), new Color(89, 215, 255), new Color(242, 255, 255));
    internal static readonly Spectrum Brass = new(new Color(50, 22, 42), new Color(255, 180, 64), new Color(255, 251, 218));
    internal static readonly Spectrum Soot = new(new Color(6, 9, 20), new Color(11, 15, 31), new Color(20, 26, 48));

    internal static void Pen(Vector2 a, Vector2 b, float width, Spectrum tone, float alpha, float scroll, float dissolve = 0f, float bow = 0f)
    {
        if (alpha <= 0.005f || width <= 0.4f || dissolve >= 1f) return;
        Vector2 delta = b - a;
        float len = delta.Length();
        if (len < 1f) return;
        Vector2 perp = new(-delta.Y / len, delta.X / len);
        const int n = 10;
        Span<Vector2> path = stackalloc Vector2[n];
        for (int i = 0; i < n; i++)
        {
            float u = i / (n - 1f);
            path[i] = Vector2.Lerp(a, b, u) + perp * (bow * Sin(PI * u));
        }
        TideFX.Trail(path, width, tone, alpha, scroll, dissolve);
    }

    internal static void Flare(Vector2 at, float size, Spectrum tone, int dt, int key, float alpha = 0.85f, float angle = 0f)
    {
        if (dt is < 0 or >= 16 || alpha <= 0.005f) return;
        float u = dt / 16f;
        float s = size * (0.45f + 0.65f * EaseOutExpo(u * 2f));
        float a = alpha * (1f - EaseInCubic(u));
        TideFX.Stamp(Sigil.ImpactStar, at, new Vector2(s * 0.72f, s * 0.56f), angle + u * 0.25f, tone, a, u, u * 0.55f);
        TideFX.Stamp(Sigil.SharpSpark, at, new Vector2(s * 1.15f, s * 0.14f), angle, tone, a * 0.9f, u, u * 0.5f);
    }
}
