using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.Drawing;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;

namespace Aftertides;

// The daytime and nighttime picture strips are side by side. Tile frames in
// saves are always style 0; time, wind and postmarks change the drawing only.
public abstract class PostFurniture : ModTile
{
    public abstract int Shore { get; }
    protected abstract bool Small { get; }
    int Width => Small ? 3 : IsletPost.W;
    int Height => Small ? 3 : IsletPost.H;
    public override string Texture => "Aftertides/Assets/Islets/" + (Small ? "Globe" : "Station") + Shore;

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileLighted[Type] = true;
        Main.tileNoAttach[Type] = true;
        TileID.Sets.DisableSmartCursor[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x4);
        var data = TileObjectData.newTile;
        data.Width = Width; data.Height = Height;
        data.Origin = new Point16(Width / 2, Height - 1);
        int[] cells = new int[Height]; Array.Fill(cells, 16);
        data.CoordinateHeights = cells;
        data.CoordinateWidth = 16; data.CoordinatePadding = 2;
        data.DrawYOffset = 0; data.LavaDeath = false;
        var support = AnchorType.SolidTile | AnchorType.SolidWithTop | AnchorType.SolidSide;
        if (Small) support |= AnchorType.Table;
        data.AnchorBottom = new AnchorData(support, Width, 0);
        TileObjectData.addTile(Type);
        AnimationFrameHeight = Height * 18;
        AddMapEntry(IsletPost.Tint(Shore), CreateMapEntryName());
        DustType = Small ? DustID.GemSapphire : DustID.GoldCoin;
    }

    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;
    public override void AnimateTile(ref int frame, ref int frameCounter)
    {
        if (++frameCounter >= 7) { frameCounter = 0; frame = (frame + 1) % 12; }
    }
    public override void AnimateIndividualTile(int type, int i, int j, ref int frameXOffset, ref int frameYOffset)
    {
        frameXOffset = Main.dayTime ? 0 : Width * 18;
        int left = i - Main.tile[i, j].TileFrameX / 18;
        frameYOffset = ((Main.tileFrame[type] + Math.Abs(left) % 12) % 12) * AnimationFrameHeight;
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        var t = Main.tile[i, j];
        if (t.IsActuated) return;
        int col = t.TileFrameX / 18, row = t.TileFrameY / 18;
        float strength = Small ? (col == 1 && row == 1 ? .54f : 0f) :
            (col % 3 == 1 && row == 5 ? .77f : (col == 4 && row == 2 ? .62f : 0f));
        if (strength <= 0f) return;
        var tone = Color.Lerp(IsletPost.Tint(Shore), new Color(130, 196, 255), Main.dayTime ? 0f : .30f);
        Vector3 c = tone.ToVector3() * strength;
        r = c.X; g = c.Y; b = c.Z;
    }

    protected static Point Start(int i, int j)
    {
        var t = Main.tile[i, j];
        return new Point(i - t.TileFrameX / 18, j - t.TileFrameY / 18);
    }

    protected static void Cursor(string label)
    {
        var p = Main.LocalPlayer;
        p.noThrow = 2;
        p.cursorItemIconEnabled = true; p.cursorItemIconID = -1;
        p.cursorItemIconText = label;
    }
}

public abstract class PostalStation : PostFurniture
{
    protected override bool Small => false;
    public override void KillMultiTile(int i, int j, int frameX, int frameY) => IsletPost.Forget(new Point(i, j), Shore);
    public override void MouseOver(int i, int j)
    {
        var o = Start(i, j);
        Cursor(SkyRelay.AtDesk(o, i, j) ? SkyRelay.Sign() :
            IsletPost.Hover(o, Shore, i == o.X + 4 && j == o.Y + 7));
    }
    public override bool RightClick(int i, int j)
    {
        var o = Start(i, j);
        if (SkyRelay.AtDesk(o, i, j)) SkyRelay.OpenDesk(o, Shore);
        else IsletPost.Tap(i, j);
        return true;
    }
    public override void PostDraw(int i, int j, SpriteBatch spriteBatch)
    {
        var t = Main.tile[i, j];
        if (t.TileFrameX != 4 * 18 || t.TileFrameY != 0 || t.IsActuated || !TileDrawing.IsVisible(t)) return;
        IsletPost.DrawRoute(spriteBatch, new Point(i - 4, j), Shore);
        SkyRelay.DrawHarbour(spriteBatch, new Point(i - 4, j), Shore);
    }
}
public sealed class SwallowmastPost : PostalStation { public override int Shore => 0; }
public sealed class ReedglassPost : PostalStation { public override int Shore => 1; }
public sealed class SlumberwhalePost : PostalStation { public override int Shore => 2; }
public sealed class AsterwheelPost : PostalStation { public override int Shore => 3; }

public abstract class EchoDisplay : PostFurniture
{
    protected override bool Small => true;
    int Track(int i, int j)
    {
        int column = Main.tile[i, j].TileFrameX / 18;
        return 2 * Shore + (column == 1 ? (Main.dayTime ? 0 : 1) : column / 2);
    }
    public override void MouseOver(int i, int j)
    {
        int tune = Track(i, j);
        Cursor(IsletPost.AddressName(tune) + (IsletPost.Has(tune) ?
            Atlas.L(" · 右键重听", " · Right-click to replay") : Atlas.L(" · 未收到", " · Not received")));
    }
    public override bool RightClick(int i, int j)
    {
        if (Main.netMode == NetmodeID.Server) return false;
        var p = Main.LocalPlayer;
        if (p.dead || p.ghost) return false;
        int tune = Track(i, j);
        if (!IsletPost.Has(tune))
        {
            Main.NewText(IsletPost.AddressName(tune) + Atlas.L("尚未寄达。去驿亭拨铃。", " is still in transit. Ring the post bells."), IsletPost.Tint(Shore));
            return true;
        }
        Point origin = Start(i, j);
        p.GetModPlayer<PostHand>().Replay(tune, origin.ToVector2() * 16 + new Vector2(24));
        return true;
    }
}
public sealed class SailDisplay : EchoDisplay { public override int Shore => 0; }
public sealed class ReedDisplay : EchoDisplay { public override int Shore => 1; }
public sealed class WhaleDisplay : EchoDisplay { public override int Shore => 2; }
public sealed class OrbitDisplay : EchoDisplay { public override int Shore => 3; }

// Small edge-aware masonry set. The canopy and keels are painted only when
// they have room. A new wall, building, liquid or paint always takes priority.
public abstract class PostalBlock : ModTile
{
    public abstract int Shore { get; }
    public override string Texture => "Aftertides/Assets/Islets/Stone" + Shore;
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = true;
        Main.tileBlockLight[Type] = true;
        MineResist = 1f;
        DustType = DustID.Stone;
        HitSound = SoundID.Tink;
        AddMapEntry(Color.Lerp(new Color(40, 41, 72), IsletPost.Tint(Shore), .42f), CreateMapEntryName());
    }
    static bool Open(int x, int y)
    {
        var t = Main.tile[x, y];
        return !t.HasUnactuatedTile || !Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType];
    }
    public override void SetDrawPositions(int i, int j, ref int width, ref int offsetY, ref int height,
        ref short tileFrameX, ref short tileFrameY)
    {
        if (!WorldGen.InWorld(i, j, 2)) return;
        int edges = (Open(i, j - 1) ? 1 : 0) | (Open(i, j + 1) ? 2 : 0) |
                    (Open(i - 1, j) ? 4 : 0) | (Open(i + 1, j) ? 8 : 0);
        tileFrameX = (short)(18 * (i & 7));
        tileFrameY = (short)(18 * ((j & 3) + edges * 4));
    }

    static bool EmptyStrip(int i, int j, int sign)
    {
        for (int u = -2; u <= 2; u++)
            for (int v = 1; v <= 7; v++)
            {
                var t = Main.tile[i + u, j + v * sign];
                if (t.HasTile || t.WallType != 0 || t.LiquidAmount > 0) return false;
            }
        return true;
    }

    public override void PostDraw(int i, int j, SpriteBatch b)
    {
        if (!WorldGen.InWorld(i, j, 9)) return;
        var t = Main.tile[i, j];
        if (t.IsActuated || t.IsHalfBlock || t.Slope != SlopeType.Solid || t.TileColor != 0 ||
            t.WallType != 0 || !TileDrawing.IsVisible(t)) return;
        bool roof = !Main.tile[i, j - 1].HasTile, keel = !Main.tile[i, j + 1].HasTile;
        var offset = Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange);
        var pos = new Vector2(i * 16 + 8, j * 16) - Main.screenPosition + offset;
        var color = Lighting.GetColor(i, j);
        if (!roof && !keel)
        {
            // Interior portholes are a property of uninterrupted masonry;
            // they disappear as soon as the measured wall is opened up.
            var known = IsletPost.Origin(Shore);
            bool naturalRow = known != default && Math.Abs(known.X + 4 - i) <= 34 &&
                Math.Abs(j - known.Y - IsletPost.H) <= 9;
            int x = naturalRow ? i - known.X - 4 : i, y = naturalRow ? j - known.Y - IsletPost.H : j;
            if (x % 5 != 0 || (naturalRow ? y != (Shore == 2 ? 1 : 2) : y % 4 != 0)) return;
            if (!Same(i - 1, j) || !Same(i + 1, j) || !Same(i, j - 1) || !Same(i, j + 1)) return;
            b.Draw(Ink.Art("Islets/Insets"), pos - new Vector2(8, 0),
                new Rectangle(16 * Shore, 0, 16, 16), color);
            return;
        }

        if (roof && WorldGen.InWorld(i, j, 23) && Wing(b, i, j, pos, color)) roof = false;
        // Even narrow outcrops get their own weather vane; rows of masonry
        // retain a four-block rhythm. Bottom nets are offset by two blocks.
        bool edge = !Main.tile[i - 1, j].HasTile && !Main.tile[i + 1, j].HasTile;
        int salt = (int)(unchecked((uint)(i * 1823 ^ j * 7177 ^ Shore * 223) * 0x9E3779B9u) >> 1);
        salt ^= salt >> 13;
        bool upright = roof && (edge || (i + Shore) % 4 == 0) && EmptyStrip(i, j, -1);
        if (roof && !upright && salt % 3 != 0)
        {
            var above = Main.tile[i, j - 1];
            if (above.LiquidAmount == 0 && above.WallType == 0)
                b.Draw(Ink.Art("Islets/Insets"), pos - new Vector2(8, 15),
                    new Rectangle(16 * Shore, 16, 16, 16), color);
        }
        keel = keel && (edge || (i + Shore) % 4 == 2) && EmptyStrip(i, j, 1);
        if (!upright && !keel) return;
        var tex = Ink.Art("Islets/Fringe" + Shore);
        var facing = (salt & 4) == 0 ? SpriteEffects.None : SpriteEffects.FlipHorizontally;
        int column = (salt >> 5) % 4 * 64;
        float wind = .025f * MathF.Sin(Main.GlobalTimeWrappedHourly * 1.8f + i * .34f);
        if (upright) b.Draw(tex, pos + new Vector2(0, 2), new Rectangle(column, 0, 64, 112), color,
            wind * .45f, new Vector2(32, 112), 1f, facing, 0);
        if (keel) b.Draw(tex, pos + new Vector2(0, 14), new Rectangle(column, 112, 64, 112), color,
            wind, new Vector2(32, 0), 1f, facing, 0);
    }

    bool Same(int i, int j)
    {
        var tile = Main.tile[i, j];
        return tile.HasUnactuatedTile && tile.TileType == Type && !tile.IsHalfBlock &&
            tile.Slope == SlopeType.Solid && TileDrawing.IsVisible(tile);
    }

    // Each side elevation is mounted on a real, removable ledge, not drawn
    // over arbitrary empty sky. A player can also build the exact arrangement
    // at home. Test the station itself, not a global marker or player state.
    static readonly int[] West = { -13, -11, -14, -15 };
    static readonly int[] East = { 14, 16, 16, 15 };
    bool Wing(SpriteBatch batch, int i, int j, Vector2 pos, Color color)
    {
        // Keep compact private gardens and old islands readable. New maps
        // carry the same paired structures sixteen tiles further out.
        for (int n = 0; n < 4; n++)
        {
            int side = n & 1, stretch = n < 2 ? 0 : 16;
            int dx = side == 0 ? West[Shore] - stretch : East[Shore] + stretch;
            int height = side == 1 && Shore == 0 ? 3 : 4;
            if (!WorldGen.InWorld(i - dx, j + height - 1, 3)) continue;
            var marker = Main.tile[i - dx, j + height - 1];
            if (!marker.HasUnactuatedTile || marker.TileType != IsletPost.Station(Shore) ||
                marker.TileFrameX != 72 || marker.TileFrameY != 126 || !TileDrawing.IsVisible(marker)) continue;
            for (int x = i - 3; x <= i + 3; x++)
                for (int y = j - 9; y < j; y++)
                {
                    var space = Main.tile[x, y];
                    if (space.HasTile || space.WallType != 0 || space.LiquidAmount != 0 ||
                        space.RedWire || space.GreenWire || space.BlueWire || space.YellowWire || space.HasActuator)
                        return false;
                }
            var tex = Ink.Art("Islets/Wings" + Shore);
            int frame = (int)(Main.GameUpdateCount / 7 % 12);
            int col = (Main.dayTime ? 0 : 2) + side;
            var tint = Color.Lerp(color, Color.White, Main.dayTime ? .05f : .32f);
            batch.Draw(tex, pos - new Vector2(56, 142), new Rectangle(col * 112, frame * 144, 112, 144), tint);
            return true;
        }
        var address = IsletPost.Origin(Shore);
        if (address == default) return false;
        int u = i - address.X - 4, v = j - address.Y - IsletPost.H;
        if (v == 0 && Math.Abs(u) <= 21) return true;
        return v >= -4 && v <= 0 && (Math.Abs(u - West[Shore]) <= 4 || Math.Abs(u - East[Shore]) <= 4 ||
            Math.Abs(u - West[Shore] + 16) <= 4 || Math.Abs(u - East[Shore] - 16) <= 4);
    }
}
public sealed class KeelBlock : PostalBlock { public override int Shore => 0; }
public sealed class GardenBlock : PostalBlock { public override int Shore => 1; }
public sealed class ScrimshawBlock : PostalBlock { public override int Shore => 2; }
public sealed class StarvaultBlock : PostalBlock { public override int Shore => 3; }
