using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.Enums;
using Terraria.GameContent.ObjectInteractions;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ObjectData;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

public abstract class SurveyRelic : ModTile
{
    internal virtual bool Mineral => false;
    internal virtual bool Outer => false;
    public override string Texture => "Aftertides/Assets/Harbour/" + Name;

    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = Main.tileNoAttach[Type] = Main.tileLighted[Type] = true;
        Main.tileSpelunker[Type] = !Outer;
        DustType = Mineral ? DustID.BlueCrystalShard : DustID.GoldCoin;
        HitSound = Mineral ? SoundID.Tink : SoundID.Dig;
        var d = TileObjectData.newTile;
        d.CopyFrom(TileObjectData.Style3x2);
        d.Width = Mineral ? 4 : 3;
        d.Height = Mineral ? 3 : 2;
        d.CoordinateHeights = Mineral ? new[] { 16,16,16 } : new[] { 16,16 };
        d.Origin = new Point16(1, d.Height-1);
        d.AnchorBottom = AnchorData.Empty;
        d.WaterDeath = d.LavaDeath = false;
        TileObjectData.addTile(Type);
        AddMapEntry(Mineral ? new Color(143,225,248) : new Color(238,186,73), CreateMapEntryName());
    }

    ChartPoint At(int i,int j)
    {
        var t = Main.tile[i,j];
        return HarbourWorld.Find(new Point(i - t.TileFrameX / 18, j - t.TileFrameY / 18));
    }

    public override bool HasSmartInteract(int i,int j,SmartInteractScanSettings settings) => !Mineral && !HarbourWorld.Claimed(At(i,j));
    public override bool CanExplode(int i,int j) => false;
    public override bool CanReplace(int i,int j,int tileTypeBeingPlaced) => false;
    public override bool CanKillTile(int i,int j,ref bool damaged) =>
        Mineral || At(i,j) == ChartPoint.Count || HarbourWorld.Claimed(At(i,j));
    public override void KillMultiTile(int i,int j,int frameX,int frameY)
    {
        if (Mineral) HarbourWorld.BreakSalt(i,j);
    }
    public override bool RightClick(int i,int j)
    {
        if (Mineral) return false;
        var q = At(i,j);
        if (q == ChartPoint.Count || HarbourWorld.Claimed(q)) return false;
        HarbourWorld.Request(Main.LocalPlayer, Dispatch.Chest, (int)q);
        return true;
    }
    public override void MouseOver(int i,int j)
    {
        if (HarbourWorld.Claimed(At(i,j))) return;
        var p = Main.LocalPlayer;
        p.noThrow = 2;
        p.cursorItemIconEnabled = true;
        p.cursorItemIconID = Mineral ? ItemID.CopperPickaxe : Outer ? ItemType<WindowGlass>() : ItemType<InletCrate>();
    }
    public override void SetDrawPositions(int i,int j,ref int width,ref int offsetY,ref int height,ref short x,ref short y)
    {
        if (!Mineral && HarbourWorld.Claimed(At(i,j))) x += 54;
    }
    public override void PostDraw(int i, int j, Microsoft.Xna.Framework.Graphics.SpriteBatch b)
    {
        var tile = Main.tile[i,j];
        if (tile.TileFrameX!=18 || tile.TileFrameY!=0 || tile.IsTileInvisible || tile.TileColor!=0 ||
            HarbourWorld.Claimed(At(i,j)) || Main.gameMenu || Main.dedServ) return;
        var key = new Vector2(i*16+8,j*16+8) - Main.screenPosition +
            (Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange));
        Color light=Mineral ? new Color(104,239,255) : new Color(255,197,68);
        Ink.Haze(b,key,light,.35f,22);
        if (Glass.Quiet) return;
        float phase=(Main.GlobalTimeWrappedHourly*.38f+i*.14f)%1f;
        if (phase<.15f) {
            float k=MathF.Sin(MathHelper.Pi*phase/.15f)*Glass.Flash;
            Ink.Cross(b,key+new Vector2(4,-3),new Color(255,251,205),8*k,k,.11f);
        }
    }
    public override void ModifyLight(int i,int j,ref float r,ref float g,ref float b)
    {
        if (HarbourWorld.Claimed(At(i,j))) return;
        float k = .71f+.08f*MathF.Sin((float)Main.GlobalTimeWrappedHourly*3);
        r = k*(Mineral ? .44f : 1f);
        g = k*.78f;
        b = k*(Mineral ? 1f : .25f);
    }
}
public sealed class CaptainsLock : SurveyRelic { }
public sealed class MotherSalt : SurveyRelic { internal override bool Mineral => true; }
public sealed class OldGoldLock : SurveyRelic { internal override bool Outer => true; }

public sealed partial class HarbourWorld
{
    internal static ChartPoint Find(Point p)
    {
        if (p != default) for (int i = 0; i < sites.Length; ++i) if (sites[i] == p) return (ChartPoint)i;
        return ChartPoint.Count;
    }

    static bool Present(ChartPoint key, int type)
    {
        var q = Site(key);
        if (q == default) return false;
        for (int i = 0; i < 3; i++)
        for (int j = 0; j < 2; j++) {
            var t = Main.tile[q.X+i,q.Y+j];
            if (!t.HasUnactuatedTile || t.TileType != type || t.TileFrameX != 18*i || t.TileFrameY != 18*j) return false;
        }
        return true;
    }

    static void Open(Player p, ChartPoint where)
    {
        bool cabin = where == ChartPoint.Cabin;
        if (!Authority || !Live(p) || Claimed(where) || (cabin ? !Home :
            !Reflection.Here || where is < ChartPoint.GoldOne or > ChartPoint.GoldFour)) return;
        Point at = Site(where);
        if (!Present(where,cabin ? TileType<CaptainsLock>() : TileType<OldGoldLock>())) return;
        Vector2 target = at.ToWorldCoordinates(24,16);
        if (Vector2.DistanceSquared(target,p.Center) > 124*124 ||
            !Collision.CanHitLine(p.Center,1,1,target,1,1)) return;
        if (cabin) {
            if (!Summon(KeeperKind.Pincer,p,target + new Vector2(186,-23))) { Tell(p,1); return; }
            charted = true;
        }
        // Set the claim before spawning any item. Duplicate right clicks,
        // concurrent players and reconnects all see the same open chest.
        opened |= 1 << (int)where;
        Sync();
        var src = p.GetSource_TileInteraction(at.X,at.Y);
        p.QuickSpawnItem(src, cabin ? ItemType<InletCrate>() : ItemType<MirrorCrate>());
        p.QuickSpawnItem(src, cabin ? ItemType<SaltAzurite>() : ItemType<WindowGlass>(), cabin ? 9 : 5);
        p.QuickSpawnItem(src, cabin ? ItemType<BrineShell>() : ItemType<MirrorKoi>(), 3);
        OpenedAt(p,target);
    }

    internal static void BreakSalt(int i, int j)
    {
        if (!Authority || !Home || WorldGen.gen || Claimed(ChartPoint.Salt) || SaltRoom != new Point(i,j)) return;
        opened |= 1 << (int)ChartPoint.Salt;
        charted = true;
        Sync();
        Item.NewItem(new EntitySource_TileBreak(i,j),i*16,j*16,64,48,ItemType<SaltAzurite>(),7);
        // When mined during an invasion, the snail stays at its bed. It
        // wakes as soon as a living player returns, even across a save/load.
        WakeSnail();
    }
}

public sealed class CoralSprig : ModTile
{
    public override string Texture => "Aftertides/Assets/Harbour/CoralSprig";
    public override void SetStaticDefaults()
    {
        Main.tileFrameImportant[Type] = true;
        Main.tileLighted[Type] = Main.tileSpelunker[Type] = true;
        TileID.Sets.Ore[Type] = true;
        MinPick = 200;
        MineResist = 1.4f;
        HitSound = SoundID.Tink;
        DustType = DustID.GemRuby;
        RegisterItemDrop(ItemType<UpwellingCoral>());
        AddMapEntry(new Color(255,110,93),CreateMapEntryName());
    }
    public override bool CanExplode(int i,int j) => false;
    public override bool CanReplace(int i,int j,int tileTypeBeingPlaced) => false;
    public override bool TileFrame(int i,int j,ref bool resetFrame,ref bool noBreak) => false;
    // Anchor to the porous rear wall. Re-form a new crown at the exposed
    // end after each mined cell, without copying drops or touching neighbours.
    public override void SetDrawPositions(int i,int j,ref int width,ref int offsetY,ref int height,
        ref short tileFrameX,ref short tileFrameY)
    {
        bool Part(int y) => WorldGen.InWorld(i,y,2) && Main.tile[i,y].HasUnactuatedTile &&
            Main.tile[i,y].TileType==Type;
        int up=0, down=0;
        while (up<2 && Part(j-up-1)) up++;
        while (up+down<2 && Part(j+down+1)) down++;
        tileFrameX=(short)(18*(3*(up+down)+tileFrameX/18%3));
        tileFrameY=(short)(18*up);
    }
    // Light the cut faces independently of the small pool of coloured
    // light on the wall. Multiplying both by red loses the ivory inclusions.
    public override void DrawEffects(int i,int j,Microsoft.Xna.Framework.Graphics.SpriteBatch batch,
        ref Terraria.DataStructures.TileDrawInfo drawData)
    {
        Tile cell = Main.tile[i,j];
        if (cell.IsTileInvisible || cell.TileColor!=0 || cell.IsActuated) return;
        var top=Main.tile[i,j-1];
        bool crown=!top.HasUnactuatedTile || top.TileType!=Type;
        float glint=Glass.Quiet ? 0 : MathF.Pow(Math.Max(0,MathF.Cos(
            Main.GlobalTimeWrappedHourly*2.41f + i*.58f + j*.39f)),6)*.18f;
        drawData.tileLight=Color.Lerp(drawData.tileLight,Color.White,(crown?.74f:.48f)+glint);
    }
    public override void ModifyLight(int i,int j,ref float r,ref float g,ref float b)
    {
        var cell=Main.tile[i,j];
        if (cell.IsTileInvisible || cell.IsActuated) return;
        float k=.51f+(Glass.Quiet ? 0 : .055f*MathF.Sin(Main.GlobalTimeWrappedHourly*2+i*.51f));
        r = k; g = k*.42f; b = k*.27f;
    }
}

public sealed partial class HarbourWorld
{
    static int growthX, newCoral;
    static void ForgetGrowth() => growthX = newCoral = 0;
    static bool ClearBud(int x,int y)
    {
        Tile t = Main.tile[x,y];
        return !t.HasTile && !t.HasActuator && !t.RedWire && !t.BlueWire && !t.GreenWire && !t.YellowWire &&
            !t.IsWallInvisible && !t.IsWallFullbright && !t.IsTileInvisible && !t.IsTileFullbright &&
            t.TileColor == 0 && t.WallColor == 0 &&
            t.WallType == DeepReef.Veil(1) && (t.LiquidAmount == 0 || t.LiquidType == LiquidID.Water);
    }

    static bool GrowAt(int x,int y)
    {
        if (!ClearBud(x,y)) return false;
        var baseTile = Main.tile[x,y+1];
        if (!baseTile.HasUnactuatedTile || baseTile.TileType != DeepReef.Stone(1) ||
            baseTile.TileColor > 0 || baseTile.IsHalfBlock || baseTile.Slope != SlopeType.Solid) return false;
        if (Math.Abs(x-DeepReef.Source.X) <= 25 && Math.Abs(y-DeepReef.Source.Y) < 18) return false;
        foreach (var address in DeepReef.Signs(1))
            if (Math.Abs(address.X-x) <= 5 && Math.Abs(address.Y-y) <= 6) return false;
        // A non-solid pickable outcrop. Keep every drop of water, wall,
        // support, colour, breathing pocket and protected spring intact.
        int high = 1 + Math.Abs((x*37 ^ y*23) % 3);
        for (int n = 0; n < high && ClearBud(x,y-n); n++) {
            var t = Main.tile[x,y-n];
            t.TileType = (ushort)TileType<CoralSprig>();
            t.HasTile = true;
            t.TileFrameX = (short)(18 * ((x + y)%3));
            t.TileFrameY = 0;
            ++newCoral;
        }
        if (Main.netMode == NetmodeID.Server) NetMessage.SendTileSquare(-1,x,y-1,3);
        return true;
    }

    // Small beds with a gap between them. Stable grouping conserves gameplay
    // RNG, including when the world is saved halfway through the survey.
    static bool InBloom(int x,int y)
    {
        int bx = x / 12, by = y / 9;
        uint band = unchecked((uint)(bx*374761393 + by*668265263 + Main.worldID));
        band ^= band >> 13;
        band = unchecked(band*1274126177u);
        band ^= band >> 16;
        if (band % 10 > 1) return false;
        int middle = (int)(band / 10 % 8) + 2;
        return Math.Abs(x % 12-middle) <= 2;
    }

    static void GrowCoral()
    {
        if (grown || !NPC.downedPlantBoss || !DeepReef.Upwelling || !DeepReef.Present) return;
        var area = DeepReef.Extent;
        // Work is bounded even in large worlds. A reload midway is safe:
        // the scan is idempotent, and occupied cells are never replaced.
        for (int n = 0; n < 4 && growthX < area.Width; n++, growthX++) {
            int x = area.Left+growthX;
            for (int y = area.Top+2; y < area.Bottom-1; y++)
                if (InBloom(x,y)) GrowAt(x,y);
        }
        if (growthX < area.Width) return;
        grown = true;
        Sync();
        if (newCoral > 0) Announce("Coral", new Color(255,154,126));
    }
}
