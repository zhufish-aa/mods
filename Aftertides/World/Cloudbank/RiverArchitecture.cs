using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using static Aftertides.Atlas;

namespace Aftertides;

// All the scenery is breakable. Only a surviving wall at the matching address
// contributes its original 8x8 patch. A painted panel, or one at another site,
// draws as normal masonry. No sprite sits over player construction.
public sealed class GalleryWall : ModWall
{
    public override string Texture => "Aftertides/Assets/Cloudbank/Cypress";
    public override void SetStaticDefaults()
    {
        Main.wallLight[Type] = true;
        DustType = DustID.WoodFurniture;
        AddMapEntry(new Color(69, 88, 107), CreateMapEntryName());
    }
    internal static Vector2 DrawAt(int i, int j) =>
        new Vector2(i * 16 - (int)Main.screenPosition.X, j * 16 - (int)Main.screenPosition.Y)
        + (Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange));
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        Point o = Cloudbank.Natural;
        int x = i - o.X, y = j - o.Y;
        if (o == default || (uint)x >= CloudbankPlan.Width || (uint)y >= CloudbankPlan.Height) return;
        byte lamp = CloudbankPlan.Light[x,y];
        if (lamp == 0) return;
        Tile t = Main.tile[i,j];
        if (t.IsWallInvisible || t.WallColor != 0 || t.HasUnactuatedTile && Main.tileBlockLight[t.TileType]) return;
        float a = lamp > 2 ? .48f : .68f;
        if ((x < 159 && Cloudbank.Restored) || Cloudbank.Returned) a += .15f;
        if ((lamp & 1) == 0) { r = .27f*a; g = .88f*a; b = a; }
        else { r = a; g = .66f*a; b = .34f*a; }
    }
    public override bool PreDraw(int i, int j, SpriteBatch b)
    {
        Point origin = Cloudbank.Natural;
        int x = i - origin.X, y = j - origin.Y;
        if (origin == default || (uint)x >= CloudbankPlan.Width || (uint)y >= CloudbankPlan.Height
            || CloudbankPlan.Behind[y][x] != 'G') return true;
        Tile t = Main.tile[i,j];
        if (t.IsWallInvisible || t.WallColor != 0) return true;
        Color tint = t.IsWallFullbright ? Color.White : Color.Lerp(Lighting.GetColor(i, j), new Color(176,198,218), .32f);
        Rectangle src = new Rectangle(x*8,y*8,8,8);
        string sheet = "Cloudbank/Facade";
        if (Cloudbank.Restored && y >= 73 && y < 83) {
            bool west = x >= 137 && x < 149;
            if (west || Cloudbank.Returned && x >= 170 && x < 182) {
                // The rescued family reappears only through surviving glass.
                int col = (west ? 0 : 2) + (Cloudbank.Returned ? 1 : 0);
                int frame = (int)(Main.GameUpdateCount / 7 % 12);
                src = new Rectangle(col*96+(x-(west ? 137 : 170))*8,frame*80+(y-73)*8,8,8);
                sheet = "Cloudbank/Frieze";
                tint = Color.Lerp(tint,Color.White,.37f);
            }
        }
        b.Draw(Ink.Art(sheet), DrawAt(i,j), src, tint,
            0, Vector2.Zero, 2f, SpriteEffects.None, 0);
        return false;
    }
}

public sealed class UpflowWall : ModWall
{
    public override string Texture => "Aftertides/Assets/Cloudbank/Rill";
    public override void SetStaticDefaults()
    {
        Main.wallLight[Type] = true;
        DustType = DustID.Water;
        AddMapEntry(new Color(62,191,192), CreateMapEntryName());
    }
    public override bool PreDraw(int i, int j, SpriteBatch b)
    {
        Tile t = Main.tile[i,j];
        if (t.IsWallInvisible || t.WallColor != 0) return true;
        int scroll = (int)((Main.GameUpdateCount % 168) * 64 / 168);
        int x = (i & 7)*8, y = ((j & 7)*8 + scroll) & 63;
        var tint = t.IsWallFullbright ? Color.White : Color.Lerp(Lighting.GetColor(i,j), Color.White, .68f);
        b.Draw(Ink.Art("Cloudbank/Current"), GalleryWall.DrawAt(i,j), new Rectangle(x,y,8,8),
            tint, 0, Vector2.Zero, 2f, SpriteEffects.None, 0);
        return false;
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        if (i % 3 == 0 && j % 6 == 0) { r = .08f; g = .38f; b = .43f; }
    }
}

// Four distinct 8x4 masonry patterns with separately cut exposed edges.
public abstract class RiverStone : ModTile
{
    public abstract int Kind { get; }
    public override string Texture => "Aftertides/Assets/Cloudbank/Mass" + Kind;
    public override void SetStaticDefaults()
    {
        Main.tileSolid[Type] = true;
        Main.tileBlockLight[Type] = true;
        AddMapEntry(Kind switch {
            0 => new Color(54, 85, 100), 1 => new Color(171,118,77),
            2 => new Color(175,69,54), _ => new Color(124,241,215)
        }, CreateMapEntryName());
        MineResist = Kind == 3 ? 2.4f : 1.1f;
        MinPick = Kind == 3 ? 100 : 0;
        HitSound = SoundID.Tink;
        DustType = Kind == 3 ? DustID.GemEmerald : DustID.Stone;
        if (Kind == 3) {
            Main.tileLighted[Type] = true;
            Main.tileSpelunker[Type] = true;
            TileID.Sets.Ore[Type] = true;
            RegisterItemDrop(ModContent.ItemType<RainSpar>());
        }
    }
    static bool Outside(int x, int y)
    {
        var t = Main.tile[x,y];
        return !t.HasUnactuatedTile || !Main.tileSolid[t.TileType] || Main.tileSolidTop[t.TileType];
    }
    public override void SetDrawPositions(int i, int j, ref int width, ref int offsetY, ref int height,
        ref short tileFrameX, ref short tileFrameY)
    {
        if (!WorldGen.InWorld(i, j, 2)) return;
        int rim = (Outside(i,j-1) ? 1 : 0) | (Outside(i,j+1) ? 2 : 0)
            | (Outside(i-1,j) ? 4 : 0) | (Outside(i+1,j) ? 8 : 0);
        tileFrameX = (short)(18 * (i & 7));
        tileFrameY = (short)(18 * ((j & 3) + rim * 4));
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        if (Kind == 3) { r = .13f; g = .53f; b = .45f; }
    }
}
public sealed class RainBasalt : RiverStone { public override int Kind => 0; }
public sealed class CopperSill : RiverStone { public override int Kind => 1; }
public sealed class VermilionTile : RiverStone { public override int Kind => 2; }
public sealed class RainSparVein : RiverStone { public override int Kind => 3; }

public abstract class RiverMachine : ModTile
{
    public abstract int Dock { get; }
    public override string Texture => "Aftertides/Assets/Cloudbank/Pier" + Dock;
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileLighted[Type] = true;
        Main.tileNoAttach[Type] = true;
        TileID.Sets.DisableSmartCursor[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style3x4);
        var d = TileObjectData.newTile;
        d.Width = Cloudbank.Columns; d.Height = Cloudbank.Rows;
        d.Origin = new Point16(4, Cloudbank.Rows - 1);
        d.CoordinateWidth = 16; d.CoordinatePadding = 2;
        int[] heights = new int[Cloudbank.Rows]; Array.Fill(heights, 16);
        d.CoordinateHeights = heights; d.DrawYOffset = 0;
        d.LavaDeath = false;
        d.AnchorBottom = new AnchorData(AnchorType.SolidTile | AnchorType.SolidSide, Cloudbank.Columns, 0);
        TileObjectData.addTile(Type);
        AnimationFrameHeight = Cloudbank.Rows * 18;
        AddMapEntry(Cloudbank.Tint(Dock), CreateMapEntryName());
        DustType = DustID.GoldCoin;
    }
    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;
    public override void AnimateTile(ref int frame, ref int frameCounter)
    {
        if (++frameCounter >= 7) { frameCounter = 0; frame = (frame + 1) % 8; }
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    {
        var t = Main.tile[i,j];
        if (t.IsActuated || t.TileFrameY != 5 * 18 ||
            (t.TileFrameX != 2*18 && t.TileFrameX != 6*18)) return;
        var c = Cloudbank.Tint(Dock).ToVector3() * (Cloudbank.Restored ? .95f : .64f);
        r = c.X; g = c.Y; b = c.Z;
    }
    internal static Point Support(int i, int j)
    {
        var t = Main.tile[i,j];
        return new Point(i - t.TileFrameX / 18 + 4, j - t.TileFrameY / 18 + Cloudbank.Rows);
    }
    public override void KillMultiTile(int i, int j, int frameX, int frameY)
        => Cloudbank.Unlink(new Point(i+4, j+Cloudbank.Rows), Dock);
    public override void MouseOver(int i, int j) =>
        Cloudbank.Cursor(Cloudbank.Title(Dock) + " · " + Cloudbank.Action(Dock, Support(i,j)));
    public override bool RightClick(int i, int j) { Cloudbank.Tap(i,j); return true; }
}
public sealed class SailLanding : RiverMachine { public override int Dock => 0; }
public sealed class CrownMill : RiverMachine { public override int Dock => 1; }
public sealed class MirrorCistern : RiverMachine { public override int Dock => 2; }
public sealed class StarGlass : RiverMachine { public override int Dock => 3; }
public sealed class BalanceCrane : RiverMachine { public override int Dock => 4; }

// A placable board stores no server state. Each reader turns their own page.
public sealed class RainLedger : ModTile
{
    public override string Texture => "Aftertides/Assets/Cloudbank/Board";
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileLighted[Type] = true;
        Main.tileNoAttach[Type] = true;
        TileObjectData.newTile.CopyFrom(TileObjectData.Style1x1);
        TileObjectData.newTile.AnchorBottom = AnchorData.Empty;
        TileObjectData.newTile.AnchorWall = true;
        TileObjectData.newTile.CoordinateHeights = new[] { 16 };
        TileObjectData.newTile.LavaDeath = false;
        TileObjectData.addTile(Type);
        DustType = DustID.WoodFurniture;
        AddMapEntry(new Color(245,209,143), CreateMapEntryName());
    }
    public override void ModifyLight(int i, int j, ref float r, ref float g, ref float b)
    { r = .80f; g = .59f; b = .31f; }
    public override bool HasSmartInteract(int i, int j, SmartInteractScanSettings settings) => true;
    public override void MouseOver(int i, int j) => Cloudbank.Cursor(L("雨簿 · 右键翻页", "Rain ledger · Right-click to read"));
    public override bool RightClick(int i, int j)
    {
        if (Main.netMode == NetmodeID.Server) return false;
        var journey = Main.LocalPlayer.GetModPlayer<RainJourney>();
        if (journey.Book != new Point(i,j)) {
            journey.Book = new Point(i,j);
            var k = new Point(i-Cloudbank.Natural.X, j-Cloudbank.Natural.Y);
            journey.Page = Math.Max(0, Array.IndexOf(CloudbankPlan.Plaques, k));
        }
        else journey.Page = (journey.Page+1) % CloudbankPlan.Plaques.Length;
        Main.NewText(L("雨簿 ", "Ledger ") + (journey.Page+1) + "/10 · " + Cloudbank.Page(journey.Page), new Color(247,220,167));
        return true;
    }
}
