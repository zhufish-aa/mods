using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Aftertides;

// The chart is an ordered stack of painted cutouts. One sheet per shore, no render targets,
// no extra SpriteBatch state and no particles in the gameplay plane.
internal static partial class WeatherWindows
{
    // Flat = distant plate, Strip = periodic water/clouds. West/East use a common
    // shoreline scale: the bell keeps hanging inside its belfry on 4:3 and 21:9.
    enum Map : byte { Flat, Strip, West, East, Free, Veil }

    readonly struct Pose
    {
        public readonly float X, Y, Opacity, Angle, Scale;
        public Pose(float x, float y, float opacity, float angle, float scale)
            => (X, Y, Opacity, Angle, Scale) = (x, y, opacity, angle, scale);

        public Pose Plus(in Pose delta, float weight) => new(
            X + delta.X * weight, Y + delta.Y * weight, Opacity + delta.Opacity * weight,
            Angle + delta.Angle * weight, Scale + delta.Scale * weight);
    }

    readonly struct Cue
    {
        public readonly Rectangle Source;
        public readonly Map Plane;
        public readonly float Depth, Start, Finish, Spin, Scroll, Release;
        public readonly Vector2 Origin, Beat, Flow;
        public readonly Pose Key, Wave, Step, Drift;
        public readonly bool Lite, Lamp, Battle;
        public Cue(Rectangle source, Map plane, float depth, Vector2 origin, Pose key,
            Vector2 beat = default, Pose wave = default, Pose step = default,
            float start = 0, float finish = 1, float spin = 0, Vector2 flow = default,
            Pose drift = default, float scroll = 0, bool lite = false, bool lamp = false, float release = 0,
            bool battle = false)
        {
            Source = source; Plane = plane; Depth = depth; Origin = origin; Key = key;
            Beat = beat; Wave = wave; Step = step; Start = start; Finish = finish;
            Spin = spin; Flow = flow; Drift = drift; Scroll = scroll; Lite = lite; Lamp = lamp;
            Release = release; Battle = battle;
        }
    }

    sealed class Score
    {
        public readonly string Name;
        public readonly float Water;
        public readonly Cue[] Layers;
        public Score(string name, float water, Cue[] layers) => (Name, Water, Layers) = (name, water, layers);
    }

    static float Ease(float x)
    {
        x = Math.Clamp(x, 0f, 1f);
        return x * x * (3f - 2f * x);
    }

    // Bounded camera lag, not a change to Main.screenPosition. Large teleports,
    // a world/encounter change or a backwards preview seek start with a clean plate.
    static Vector2 previous, lag;
    static float previousTime;
    static int previousId = -1;
    static Vector2 Parallax(Vector2 camera, int id, float t)
    {
        float dt = t - previousTime;
        Vector2 delta = camera - previous;
        if (id != previousId || dt < 0 || dt > .5f || delta.LengthSquared() > 640f * 640f)
            lag = Vector2.Zero;
        else if (dt > 0)
        {
            lag = lag * MathF.Exp(-1.45f * dt) - delta * .035f;
            lag = Vector2.Clamp(lag, new Vector2(-14, -8), new Vector2(14, 8));
        }
        previous = camera; previousTime = t; previousId = id;
        return lag;
    }

    internal static void Draw(SpriteBatch batch, int w, int h, Vector2 camera,
        int id, int stage, float t, float opacity, float swell, bool calm = false)
    {
        if ((uint)id >= (uint)Charts.Length || w <= 0 || h <= 0 || opacity < .001f) return;
        Score score = Charts[id];
        Texture2D sheet = Ink.Art(score.Name);
        bool quiet = Glass.Quiet;
        float flash = Glass.Flash;
        Vector2 motion = Parallax(camera, calm ? id + Charts.Length : id, t) * (quiet ? .4f : 1f);
        // A crossing is a day in this place before its lord wakes. Preserve the geography,
        // downplay signal-like details and leave all gameplay markers to the voyage renderer.
        if (calm) { t *= .48f; motion *= .62f; flash *= .44f; }
        float dark=calm?0:House17.Dim(id);
        Color grade = calm ? new Color(207, 221, 231) :
            // Dim colour only. Reducing opacity instead reveals a bright vanilla daylight layer.
            Color.Lerp(Color.White,new Color(180,188,207),dark*.75f);
        if(!calm&&id==19)grade=TideLord.ClockGrade(grade,stage);
        float sx = w / 640f, sy = h / 360f, unit = MathF.Min(sy, sx * 1.22f);
        Vector2 flatScale = new(sx, sy), objectScale = new(unit), coastScale = new(sy);
        // On 4:3 or narrower displays keep the top of hanging chains offscreen.
        // Crop each shore about its inner 180px instead of shrinking it vertically.
        float trim = (sy - unit) * 180f;
        // The existing phase envelope decays .952 per update. Take a slower root,
        // so the re-lighting or opening unfolds over the change, never as a white flash.
        float act = MathF.Max(0f, stage - MathF.Pow(Math.Clamp(swell, 0f, 1f), .40f));

        foreach (ref readonly Cue c in score.Layers.AsSpan())
        {
            if (quiet && c.Lite) continue;
            if (calm && (c.Battle || c.Flow.X > 0 || c.Plane == Map.Veil)) continue;
            float pulse = c.Beat.X == 0 ? 0 : MathF.Sin(t * c.Beat.X + c.Beat.Y);
            float arrival = Ease((act - c.Start) / (c.Finish - c.Start));
            if (c.Release > 0) arrival *= 1f - Ease((act - c.Finish) / (c.Release - c.Finish));
            Pose p = c.Key.Plus(c.Wave, pulse).Plus(c.Step, arrival);
            float alpha = opacity;
            if (calm && (c.Spin != 0 || c.Lite)) alpha *= .59f;
            if (c.Flow.X > 0)
            {
                float phase = t / c.Flow.X + c.Flow.Y;
                phase -= MathF.Floor(phase);
                p = p.Plus(c.Drift, phase);
                alpha *= Ease(6f * MathF.Min(phase, 1f - phase));
            }
            alpha *= Math.Clamp(p.Opacity, 0f, 1f) * (c.Lamp ? flash : 1f);
            if (alpha < .003f || p.Scale <= .001f) continue;
            float x = p.X + motion.X * c.Depth;
            float y = p.Y + motion.Y * c.Depth;
            Color tint = grade * alpha;
            if (c.Plane == Map.Veil)
            {
                batch.Draw(sheet, new Rectangle(0, 0, w, h), c.Source, tint);
                continue;
            }
            if (c.Plane == Map.Strip)
            {
                // Matching integer edges avoid a translucent seam even at fractional zoom.
                x += t * c.Scroll;
                x -= 640f * MathF.Floor(x / 640f);
                int x0 = (int)MathF.Round(x * sx);
                int y0 = (int)MathF.Round((y - c.Origin.Y) * sy);
                int dh = Math.Max(1, (int)MathF.Round(c.Source.Height * sy));
                batch.Draw(sheet, new Rectangle(x0, y0, w, dh), c.Source, tint);
                if (x0 > 0) batch.Draw(sheet, new Rectangle(x0 - w, y0, w, dh), c.Source, tint);
                continue;
            }
            Vector2 position = new(x * sx, y * sy);
            Vector2 scale = c.Plane == Map.Flat ? flatScale : objectScale;
            if (c.Plane == Map.West || c.Plane == Map.East)
            {
                position.X = c.Plane == Map.West ? x * sy - trim : w - (640f - x) * sy + trim;
                scale = coastScale;
            }
            batch.Draw(sheet, position, c.Source, tint, p.Angle + t * c.Spin, c.Origin, scale * p.Scale, SpriteEffects.None, 0f);
        }
    }
}
