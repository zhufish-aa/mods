using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

// Purely visual response to receiving a letter. No timers to synchronize,
// no edits to a tile, no mutation of postmark data, no new world entities.
public sealed class PostedVignettes : GlobalTile
{
    public override void PostDraw(int i, int j, int type, SpriteBatch spriteBatch)
    {
        if (type < TileID.Count || Main.dedServ || Main.gameMenu) return;
        if (TileLoader.GetTile(type) is not PostalStation station) return;
        var t = Main.tile[i, j];
        if (t.TileFrameX != 72 || t.TileFrameY != 0 || t.IsActuated || !TileDrawing.IsVisible(t)) return;
        Skyline(spriteBatch, new Point(i - 4, j), station.Shore);
    }

    // Each delivery leaves a
    // little vignette per letter, from the first red thread to the last whistle.
    // Never draw one over an occupied air pocket or a player's construction.
    static void Skyline(SpriteBatch b, Point origin, int shore)
    {
        if (Main.dedServ || Main.gameMenu) return;
        var ground = origin.ToVector2() * 16f + new Vector2(72, 128);
        var screen = Main.screenPosition - (Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange));
        float clock = Main.GlobalTimeWrappedHourly;
        for (int n = 0; n < 2; n++)
        {
            int tune = shore * 2 + n;
            if (!IsletPost.Has(tune)) continue;
            float phase = clock * (shore == 0 ? 1.47f : .91f) + n * 2.7f + shore;
            int side = n == 0 ? -1 : 1;
            float reach = (shore, n) switch
            {
                (0, 0) => 112f, (0, 1) => 120f,
                (1, 0) => 96f, (1, 1) => 136f,
                (2, 0) => 120f, (2, 1) => 136f, _ => 128f
            };
            float walk = MathF.Sin(phase) * (reach - 92f);
            float rise = shore switch
            {
                0 => 115 + 19 * MathF.Sin(phase * 2),
                1 => 82 + 14 * MathF.Cos(phase),
                2 => 93 + 13 * MathF.Cos(phase * 2), _ => 119 - 21 * MathF.Cos(phase)
            };
            var at = ground + new Vector2(side * (reach + MathF.Round(walk)), -MathF.Round(rise));
            int x = (int)(at.X / 16), y = (int)(at.Y / 16);
            if (!WorldGen.InWorld(x, y, 5)) continue;
            bool clear = true;
            for (int i = x - 1; i <= x + 1 && clear; i++)
                for (int j = y - 1; j <= y + 1; j++)
                {
                    var t = Main.tile[i, j];
                    if (t.HasTile || t.WallType != 0 || t.LiquidAmount != 0) { clear = false; break; }
                }
            if (!clear) continue;
            int frame = (int)(Main.GameUpdateCount / (shore == 0 ? 5u : 9u) % 8);
            bool turn = (shore == 0 || shore == 2 && n == 0) && side * MathF.Cos(phase) < 0;
            var alpha = Main.dayTime == (n == 0) ? 1f : .78f;
            b.Draw(Ink.Art("Islets/MailArts"), at - screen, new Rectangle(tune * 32, frame * 32, 32, 32),
                Color.White * alpha, 0f, new Vector2(16), 1f, turn ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0f);
        }
    }

}
