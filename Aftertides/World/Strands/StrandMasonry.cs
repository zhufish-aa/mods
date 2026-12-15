using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent.Drawing;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public sealed partial class Strand
{
    internal static int Material(int k) => k switch
    {
        0 => ModContent.TileType<KintsugiCourse>(),
        1 => ModContent.TileType<HartshoreCourse>(),
        2 => ModContent.TileType<SuntrapCourse>(),
        3 => ModContent.TileType<RosebalconyCourse>(),
        _ => ModContent.TileType<NightwatchCourse>()
    };
    static readonly Color[] Glaze = { new(116, 203, 206), new(154, 226, 255), new(255, 188, 84),
        new(255, 134, 145), new(249, 187, 119) };
    internal static Color Tint(int k) => Glaze[k];
    internal static string Status(int k)
    {
        if ((open & lookouts & (1 << k)) == 0 && Marks(k) != 7)
            return Atlas.L("遗址受损。完成对应远征，也能制作滩灯。", "Ruins damaged. Finish this passage to craft the lantern.");
        return Marks(k) switch
        {
            0 => Atlas.L("爬上两侧的绳索，踩亮高台上的星火，再回到这里。", "Climb the ropes. Touch down on both lights, then return here."),
            1 => Atlas.L("右岸还有一盏。", "Visit the right-hand light."),
            2 => Atlas.L("还缺左岸的灯火。", "Visit the left-hand light."),
            3 => Atlas.L("两盏都亮了，站回路中央的星火上。", "Both are lit. Stand on the light in the middle."),
            _ => Atlas.L("可在工作台用石块、玻璃和火把制作滩灯。", "Craft a lantern at a workbench with stone, glass and a torch.")
        };
    }
    internal static string Line(int k) => k switch
    {
        0 => Atlas.L("窑门上有一行小字：摔碎的碗不收钱。若是月亮，请帮忙扶住另一半。",
            "A potter’s sign: Bowls mended free. If it’s the moon, hold the other half."),
        1 => Atlas.L("两行蹄印，一行去林子，一行来人间。归途的那一行印得浅些。",
            "Two tracks. One goes into the woods, one comes to us. The homeward prints are lighter."),
        2 => Atlas.L("第七日，石匠悄悄把日晷掰弯了。他想让孩子们早一点看见星星。",
            "On the seventh day the mason bent the dial. He wanted the children to see the stars."),
        3 => Atlas.L("舞单最末一行没有名字，只别着一截细细的红珊瑚。", 
            "Where a name should be on the last line of the dance card, a sprig of red coral."),
        _ => Atlas.L("值夜簿：船已平安入港。旅客一名。没有影子。", 
            "Night log: Arrived safely. One passenger. No shadow.")
    };
    internal static bool Here(int k, int x, int y)
    {
        var o = berths[k];
        return o != default && Math.Abs(x - o.X) <= OX && y >= o.Y - OY && y < o.Y + Rows - OY;
    }
    internal static int AtPin(int k, int x, int y)
    {
        var o = berths[k];
        if (o == default || Math.Abs(x - o.X) > 25) return -1;
        for (int j = 0; j < 3; j++)
        {
            var q = Offset(k, j);
            if (o.X + q.X == x && o.Y + q.Y == y) return j;
        }
        return -1;
    }
    static int visit = -1, previous;
    static void ForgetVisit() { visit = -1; previous = 0; }
    public override void PostUpdateEverything()
    {
        if (Main.dedServ || Main.gameMenu || Main.myPlayer >= Main.maxPlayers) return;
        var player = Main.LocalPlayer;
        if (!player.active || player.dead || player.ghost) { ForgetVisit(); return; }
        int site = -1;
        for (int k = 0; k < Count; k++)
        {
            if (berths[k] == default) continue;
            var dist = player.Center - berths[k].ToVector2() * 16;
            if (Abs(dist.X) >= (visit == k ? 825 : 485) || Abs(dist.Y) >= (visit == k ? 695 : 315)) continue;
            site = k; break;
        }
        if (site < 0) { ForgetVisit(); return; }
        if (site != visit)
        {
            visit = site; previous = Marks(site);
            if (!Crossing.Running && !Atlas.Busy() && previous != 7 && (open & lookouts & (1 << site)) != 0)
                Main.NewText(NameFor(Routes[site]) + " · " + Status(site), Tint(site));
            return;
        }
        int next = Marks(site);
        if (next == previous) return;
        previous = next;
        if (Crossing.Running || Atlas.Busy()) return;
        Soundboard.Chime(player.Center, next == 7 ? 5 : next == 3 ? 3 : 1);
        if (next == 7) Main.NewText(Line(site), new Color(255, 230, 176));
        Main.NewText(Status(site), Tint(site));
    }
}

// Real individually removable walls, not a world-space image drawn over player
// buildings. Each cell clips its own part of the artwork and respects darkness.
// There are no server-side animation ticks; walls are never swapped at runtime.
public sealed class StrandFresco : ModWall
{
    static readonly string[] Scenery = { "Strands/Scene0", "Strands/Scene1", "Strands/Scene2", "Strands/Scene3", "Strands/Scene4" };
    public override string Texture => "Aftertides/Assets/Strands/Plaster";
    public override void SetStaticDefaults()
    {
        Main.wallHouse[Type] = false;
        Main.wallLight[Type] = true;
        DustType = DustID.Stone;
        AddMapEntry(new Color(82, 96, 116), CreateMapEntryName());
    }
    // The bank underfoot comes to life before the centrepiece. Use actual
    // Terraria lighting for the pool around a flame; no bright tile-sized boxes.
    static bool Bank(int k, int u) => u < -9 ? (Strand.Marks(k) & 1) != 0 :
        u > 9 ? (Strand.Marks(k) & 2) != 0 : Strand.Marks(k) == 7;
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        var t = Main.tile[i, j];
        if (t.IsWallInvisible || t.WallColor > 0 || (t.HasUnactuatedTile && Main.tileBlockLight[t.TileType])) return;
        for (int k = 0; k < 5; k++)
        {
            if (!Strand.Here(k, i, j)) continue;
            var o = Strand.Position(k);
            int u = i - o.X, v = j - o.Y;
            if (Strand.Plan[k][Strand.OY + v][Strand.OX + u] != '*') return;
            float amount = Bank(k, u) ? .39f : .16f;
            if (k == 4 && u == -25 && v == -17 && Bank(k, u)) amount = .91f;
            var tone = Strand.Tint(k).ToVector3() * amount;
            r = tone.X; g = tone.Y; b = tone.Z;
            return;
        }
    }
    public override bool PreDraw(int i, int j, SpriteBatch b)
    {
        var t = Main.tile[i, j];
        if (t.IsWallInvisible) return false;
        if (t.WallColor != 0) return true;
        var screen = Main.screenPosition - (Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange));
        var pos = new Vector2(i * 16 - (int)screen.X, j * 16 - (int)screen.Y);
        Color c = t.IsWallFullbright ? Color.White : Lighting.GetColor(i, j);
        for (int k = 0; k < 5; k++)
        {
            var o = Strand.Position(k);
            if (o == default || Math.Abs(i - o.X) > Strand.OX) continue;
            int u = i - o.X, v = j - o.Y;
            if (v >= Strand.Rows - Strand.OY && v <= 92)
            {
                foreach (int x in Strand.Piers[k])
                {
                    if (u != x && u != x + 1) continue;
                    b.Draw(Ink.Art("Strands/Shafts"), pos,
                        new Rectangle(32 * k + (u - x) * 16, (v & 3) * 16, 16, 16), c);
                    return false;
                }
            }
            if (!Strand.Here(k, i, j)) continue;
            int xCell = Strand.OX + u, yCell = Strand.OY + v;
            char code = Strand.Plan[k][yCell][xCell];
            if (code != 'w' && code != '*') return true;
            bool lit = Bank(k, u);
            // Leave the active lane cues and combat tells in the foreground.
            // A distant expedition does not dim another player's landmark.
            bool hush = Crossing.Running && Crossing.Near(o.ToVector2() * 16);
            c = hush ? Color.Lerp(c, new Color(71, 83, 101), .55f) : Color.Lerp(c, Color.White, .19f);
            // One texture for the base, the centrepiece and both animated banks.
            // The sprite batch need not switch bindings twice per painted cell.
            var sheet = Ink.Art(Scenery[k]);
            b.Draw(sheet, pos,
                new Rectangle(xCell * 16, (yCell + (lit ? Strand.Rows : 0)) * 16, 16, 16), c);
            if (u is >= -9 and <= 9 && v is >= -16 and <= -5)
            {
                int frame = !lit ? 8 : hush || Glass.Quiet ? 1 : (int)(Main.GameUpdateCount / 9 % 8);
                int left = frame < 5 ? 1040 : (frame - 5) * 304;
                int top = frame < 5 ? frame * 192 : 960;
                var from = new Rectangle(left + (u + 9) * 16, top + (v + 16) * 16, 16, 16);
                b.Draw(sheet, pos, from, Color.Lerp(c, Color.White, hush ? .06f : lit ? .68f : .21f));
            }
            else if (lit && Math.Abs(u) is >= 12 and <= 29)
            {
                int start = u > 0 ? Strand.Bands[k].Y : Strand.Bands[k].X;
                if ((uint)(v - start) < 6)
                {
                    int frame = hush || Glass.Quiet ? 1 : (int)(Main.GameUpdateCount / 9 % 8);
                    int xFrame = u > 0 ? u + 6 : u + 29;
                    var from = new Rectangle(frame / 2 * 288 + xFrame * 8,
                        1152 + (frame % 2 * 6 + v - start) * 8, 8, 8);
                    b.Draw(sheet, pos, from, Color.Lerp(c, Color.White, hush ? .06f : .49f),
                        0f, Vector2.Zero, 2f, SpriteEffects.None, 0f);
                }
            }
            return false;
        }
        return true;
    }
}

public abstract class StrandCourse : ModTile
{
    public abstract int Site { get; }
    public override string Texture => "Aftertides/Assets/Strands/Ashlar" + Site;
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = true;
        Main.tileBlockLight[Type] = true;
        Main.tileLighted[Type] = true;
        DustType = DustID.Stone; HitSound = SoundID.Tink;
        MineResist = .85f;
        AddMapEntry(Color.Lerp(Strand.Tint(Site), new Color(40, 39, 65), .39f), CreateMapEntryName());
    }
    bool Gap(int i, int j)
    {
        var t = Main.tile[i, j];
        return !t.HasUnactuatedTile || t.TileType != Type || t.IsHalfBlock || t.Slope != SlopeType.Solid;
    }
    public override void SetDrawPositions(int i, int j, ref int width, ref int offsetY, ref int height,
        ref short tileFrameX, ref short tileFrameY)
    {
        if (!WorldGen.InWorld(i, j, 1)) return;
        int bits = (Gap(i, j - 1) ? 1 : 0) | (Gap(i, j + 1) ? 2 : 0) |
                   (Gap(i - 1, j) ? 4 : 0) | (Gap(i + 1, j) ? 8 : 0);
        tileFrameX = (short)((i & 7) * 18);
        tileFrameY = (short)((bits * 4 + (j & 3)) * 18);
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        int mark = Strand.AtPin(Site, i, j);
        if (mark < 0 || Main.tile[i, j].IsActuated) return;
        Vector3 tint = Strand.Tint(Site).ToVector3() * ((Strand.Marks(Site) & (1 << mark)) != 0 ? .82f : .53f);
        r = tint.X; g = tint.Y; b = tint.Z;
    }
    public override void MouseOver(int i, int j)
    {
        if (!Strand.Here(Site, i, j)) return;
        var p = Main.LocalPlayer;
        p.noThrow = 2; p.cursorItemIconEnabled = true; p.cursorItemIconID = -1;
        p.cursorItemIconText = Strand.NameFor(Strand.RouteAt(Site)) + Atlas.L(" · 右键读题记", " · Read inscription");
    }
    public override bool RightClick(int i, int j)
    {
        if (Main.netMode == NetmodeID.Server || !Strand.Here(Site, i, j)) return false;
        var q = Main.LocalPlayer;
        if (Vector2.DistanceSquared(q.Center, new Vector2(i * 16 + 8, j * 16 + 8)) > 160 * 160) return false;
        int k = Site;
        if (Strand.Marks(k) == 7) Main.NewText(Strand.Line(k), new Color(250, 224, 180));
        Main.NewText(Strand.NameFor(Strand.RouteAt(k)) + " · " + Strand.Status(k), Strand.Tint(k));
        return true;
    }
    public override void PostDraw(int i, int j, SpriteBatch b)
    {
        int k = Site, mark = Strand.AtPin(k, i, j);
        if (mark < 0 || !WorldGen.InWorld(i, j, 6)) return;
        var tile = Main.tile[i, j];
        if (tile.IsActuated || tile.TileColor > 0 || tile.IsHalfBlock || tile.Slope != SlopeType.Solid ||
            !TileDrawing.IsVisible(tile)) return;
        var screen = Main.screenPosition - (Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange));
        var p = new Vector2(i * 16 + 8 - (int)screen.X, j * 16 - (int)screen.Y);
        int state = Strand.Marks(k);
        bool set = (state & (1 << mark)) != 0;
        int medal = Crossing.Stars(Strand.RouteAt(k));
        var tint = Strand.Tint(k);
        b.Draw(Ink.Art("Strands/Nameplates"), p - new Vector2(8, 0),
            new Rectangle(k * 16, mark == 2 ? 16 * medal : 0, 16, 16), Color.Lerp(Lighting.GetColor(i, j), Color.White, .5f));
        if (Crossing.Running || (mark == 2 && state != 3 && !set)) return;
        for (int dx = -1; dx <= 1; dx++) for (int dy = 1; dy <= 3; dy++)
        {
            Tile t = Main.tile[i + dx, j - dy];
            if (t.HasTile || t.LiquidAmount > 0 || (t.WallType != 0 && t.WallType != ModContent.WallType<StrandFresco>())) return;
        }
        float bob = Glass.Quiet || set ? 0f : 3f * Sin(Main.GlobalTimeWrappedHourly * 2.25f + mark);
        var at = p - new Vector2(0, (set ? 16 : 27) + Round(bob));
        Ink.Haze(b, at, tint, set ? .19f : .35f, set ? 17 : 23);
        b.Draw(Ink.Art("Strands/Wisps"), at - new Vector2(16),
            new Rectangle(k * 32, set ? 32 : 0, 32, 32), Color.White);
    }
}
public sealed class KintsugiCourse : StrandCourse { public override int Site => 0; }
public sealed class HartshoreCourse : StrandCourse { public override int Site => 1; }
public sealed class SuntrapCourse : StrandCourse { public override int Site => 2; }
public sealed class RosebalconyCourse : StrandCourse { public override int Site => 3; }
public sealed class NightwatchCourse : StrandCourse { public override int Site => 4; }
