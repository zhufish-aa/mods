using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace Aftertides;

// A single wearable miniature, not a second halo over the armor's cue.
// Hidden accessories and remote players request neither art nor forecasts.
public sealed class JewelStitchlight : PlayerDrawLayer
{
    public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.Head);

    public override bool GetDefaultVisibility(PlayerDrawSet d)
    {
        var owner = d.drawPlayer;
        if (Main.dedServ || Main.gameMenu || d.headOnlyRender || d.shadow != 0 || owner.invis ||
            owner.whoAmI != Main.myPlayer || !owner.active || owner.dead || owner.ghost ||
            Math.Abs(owner.fullRotation) > .01f) return false;
        var track = owner.GetModPlayer<JewelRelay>();
        return track.Slot >= 0 && !track.Hidden && (track.Stage > 0 || track.Window > 0);
    }

    static readonly Color Bronze = new(255,208,121);
    static readonly Color Thread = new(157,231,216);
    static readonly Color Outline = new(17,22,42);
    static readonly Rectangle Pixel = new(0,0,1,1);

    static void Bar(ref PlayerDrawSet d, Vector2 centre, int w, int h, Color color)
    {
        var start = new Vector2(MathF.Round(centre.X - .5f * w), MathF.Round(centre.Y - .5f * h));
        d.DrawDataCache.Add(new DrawData(TextureAssets.MagicPixel.Value, start, Pixel, color,
            0f, Vector2.Zero, new Vector2(w,h), SpriteEffects.None, 0f));
    }

    // The positional gifts show four small boundary stitches, not a full
    // translucent circle that could be mistaken for a boss's warning.
    static void Trace(ref PlayerDrawSet d, Vector2 at, int radius, Color hue)
    {
        if (at.X < -radius - 12 || at.Y < -radius - 12 ||
            at.X > Main.screenWidth + radius + 12 || at.Y > Main.screenHeight + radius + 12) return;
        if (radius <= 0) {
            Bar(ref d, at, 7, 3, Outline * .75f);
            Bar(ref d, at, 3, 7, Outline * .75f);
            Bar(ref d, at, 5, 1, hue);
            Bar(ref d, at, 1, 5, hue);
            return;
        }
        for (int k = -1; k <= 1; k += 2) {
            var x = at + Vector2.UnitX * (k * radius);
            var y = at + Vector2.UnitY * (k * radius);
            Bar(ref d,x,4,10,Outline * .6f); Bar(ref d,x,2,8,hue);
            Bar(ref d,y,10,4,Outline * .6f); Bar(ref d,y,8,2,hue);
        }
    }

    protected override void Draw(ref PlayerDrawSet d)
    {
        var p = d.drawPlayer;
        var t = p.GetModPlayer<JewelRelay>();
        if (t.Slot < 0 || t.Hidden || t.Stage == 0 && t.Window == 0) return;
        ref readonly var plan = ref t.Plan;
        bool active = t.Window > 0;
        bool lit = active ? t.Sounding : t.Forecast() != JewelStep.Wait;
        var centre = d.Position + p.Size * .5f - Main.screenPosition;
        var badge = centre + new Vector2(26, 11 * p.gravDir);
        var tint = Atlas.Data[t.Slot / 4].Pearl;
        if (!Glass.Quiet) {
            if (active) {
                int radius = plan.Gift switch {
                    JewelGift.Post => 112, JewelGift.Pool => 144, JewelGift.Trail => 160, _ => 0
                };
                if (radius != 0) {
                    var anchor = plan.Gift == JewelGift.Pool ? t.Finish.Spot : t.Finish.Origin;
                    Trace(ref d,centre + (anchor - p.Center),radius,tint * .74f);
                }
            }
            else {
                // A fixed point is helpful only when the next step asks you
                // to measure a displacement, not for a standard flank change.
                Vector2 anchor = t.Slot switch {
                    19 or 29 or 43 or 51 or 63 => t.First.Spot,
                    5 or 6 or 9 or 21 or 23 or 28 or 30 or 31 or 36 or 37 or 38 or
                    48 or 58 or 65 or 66 or 71 or 74 or 77 => t.First.Origin,
                    _ => p.Center
                };
                if (Vector2.DistanceSquared(anchor,p.Center) > 36 * 36)
                    Trace(ref d,centre + (anchor - p.Center),0,tint * .72f);
            }
        }

        // The same 2x asset is legible at its original pixel grid here.
        var art = Ink.Art(plan.Glyph);
        float lift = active && !Glass.Quiet ? Math.Max(0f,1f-(plan.Span-t.Window)/12f) : 0f;
        badge.Y -= lift * 3 * p.gravDir;
        float shine = lit ? .93f : .57f;
        d.DrawDataCache.Add(new DrawData(art, new Vector2(MathF.Round(badge.X),MathF.Round(badge.Y)),
            null, Color.White * shine, 0f, new Vector2(art.Width*.5f,art.Height*.5f),
            .5f, SpriteEffects.None, 0f));

        var thread = badge + new Vector2(0,14 * p.gravDir);
        float left = active ? t.Window / (float)plan.Span : (plan.Grace - t.Age) / (float)plan.Grace;
        int width = Math.Clamp((int)Math.Ceiling(left * 16f),1,16);
        var tone = active ? Bronze : t.Stage == 2 ? Thread : tint;
        Bar(ref d,thread,18,4,Outline * .85f);
        Bar(ref d,thread + new Vector2((width - 16)*.5f,0),width,2,tone * shine);
        if (!lit) return;
        var pin = badge + new Vector2(11,-9 * p.gravDir);
        Bar(ref d,pin,5,5,Outline * .84f);
        Bar(ref d,pin,5,1,Bronze);
        Bar(ref d,pin,1,5,Bronze);
        if (lift > 0) Bar(ref d,pin,3,3,tint * (Glass.Flash * lift));
    }
}
