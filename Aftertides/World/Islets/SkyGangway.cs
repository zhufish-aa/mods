using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using static Aftertides.Atlas;

namespace Aftertides;

public sealed partial class SkyRelay
{
    // The rails are a picture, not another obstacle or a target. The two
    // ends of Reedglass remember separate journeys, many chapters apart.
    static int RouteAt(int shore, int side) => shore switch
    {
        0 => 2,
        1 when side == 0 => 1,
        1 => 15,
        2 => 11,
        _ => 12
    };

    static string HarbourNote(int shore)
    {
        if (shore == 1)
        {
            bool lit = Crossing.Stars(1) > 0, garden = Crossing.Stars(15) > 0;
            if (lit && garden) return L("渡灯还亮着，莲花也开了。", "The lamp is still lit. The lotuses have opened.");
            if (lit) return L("雾里还看得见那双眼睛。", "Two eyes still glow in the fog.");
            return garden ? L("花开了，摆渡人还没到。", "The flowers are here before the ferryman.") : "";
        }
        if (Crossing.Stars(RouteAt(shore, 0)) == 0) return "";
        return shore switch
        {
            0 => L("风鼓起了你补好的帆。", "Your mended sail is catching wind."),
            2 => L("两岸都有人守夜。", "Both shores have someone on watch."),
            _ => L("昨天的时针又走了。", "Yesterday's clock runs once more.")
        };
    }

    // A sill is fifteen intact tiles beside, not underneath, the post.
    // A wall, block, wire or painted ledge always takes precedence.
    static bool ClearSill(int x, int y, int shore)
    {
        if (!WorldGen.InWorld(x, y - 4, 3) || !WorldGen.InWorld(x + 14, y, 3)) return false;
        int stone = IsletPost.Masonry(shore);
        for (int i = x; i <= x + 14; i++)
        {
            var t = Main.tile[i, y];
            if (!t.HasUnactuatedTile || t.TileType != stone || t.TileColor != 0 || t.IsHalfBlock ||
                t.Slope != SlopeType.Solid || t.WallType != 0 || !TileDrawing.IsVisible(t)) return false;
            for (int j = y - 4; j < y; j++)
            {
                var air = Main.tile[i, j];
                if (air.HasTile || air.WallType != 0 || air.LiquidAmount > 0 ||
                    air.HasActuator || air.RedWire || air.GreenWire || air.BlueWire || air.YellowWire) return false;
            }
        }
        return true;
    }
    static void DrawQuay(SpriteBatch b, Point o, int shore, Vector2 view)
    {
        int y = o.Y + IsletPost.H;
        bool crossing = Crossing.Near(Apron(o));
        for (int side = 0; side < 2; side++)
        {
            int x = o.X + 4 + (side == 0 ? -20 : 6);
            if (!ClearSill(x, y, shore)) continue;
            bool done = Crossing.Stars(RouteAt(shore, side)) > 0;
            int state = (shore * 2 + side) * 2 + (done ? 1 : 0);
            int f = Glass.Quiet ? 1 : Frame(side * 3 + 2 * shore);
            Vector2 at = new Vector2(x * 16, y * 16 - 50) - view;
            Color tone = Main.dayTime || done ? Color.White : new Color(188, 203, 221);
            b.Draw(Ink.Art("Islets/Relay/Gangway"), at, new Rectangle(f * 240, state * 52, 240, 52),
                tone * (crossing ? .43f : .92f));
        }
    }
}
