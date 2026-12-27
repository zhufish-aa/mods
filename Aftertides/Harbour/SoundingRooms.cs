using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

// Both rooms are cut only during the initial survey. Never regenerate a vault
// or put a roof over somebody's mine on a later visit to the world.
public sealed partial class HarbourWorld
{
    public override void PostWorldGen()
    {
        if (!Authority || GenVars.structures == null || Main.maxTilesX < 2800 || Main.maxTilesY < 840 ||
            Othersea.Active || Reflection.Here || Main.remixWorld) return;
        bool[] geology = KarstWorld.BankGeology();
        bool[] safe = (bool[])geology.Clone();
        for (int t = 0; t < safe.Length; ++t)
            if (KarstWorld.Valuable((ushort)t)) safe[t] = false;
        if (Wreck == default) StrandWreck(safe);
        if (SaltRoom == default) SearchSalt(geology);
        if (Site(ChartPoint.Sky) == default) CloudLake();
        Mod.Logger.Info($"Aftertides landings: wreck {Wreck}, salt grotto {SaltRoom}, sky pool {Site(ChartPoint.Sky)}.");
    }

    static bool Vacant(Rectangle area, bool[] safe, bool allowWater)
    {
        if (!WorldGen.InWorld(area.Left, area.Top, 45) || !WorldGen.InWorld(area.Right, area.Bottom, 45) ||
            !GenVars.structures.CanPlace(area, safe, 2)) return false;
        // Survey each cell positively. The vanilla structure map alone doesn't
        // describe modded wiring, a custom wall, a chest or a reserved empty berth.
        for (int x = area.Left - 1; x <= area.Right; ++x)
        for (int y = area.Top - 1; y <= area.Bottom; ++y) {
            var t = Main.tile[x,y];
            if (!KarstWorld.BankAccepts(t, safe) || t.HasTile && Main.tileContainer[t.TileType] ||
                !allowWater && t.LiquidAmount != 0) return false;
        }
        return true;
    }

    static void StrandWreck(bool[] safe)
    {
        bool right = Main.dungeonX < Main.maxTilesX / 2;
        // Rank both shores before committing. A mast above a tide line and a
        // flooded bilge are worth searching a little way up the other beach.
        Point best = default;
        int score = int.MaxValue;
        for (int pass=0;pass<2;pass++)
        for (int offset=130;offset<488;offset+=3) {
            int x = right ^ (pass==1) ? Main.maxTilesX-offset : offset;
            int y = Math.Max(80,(int)(Main.worldSurface*.51));
            while (y < Main.worldSurface+40 && !WorldGen.SolidTile(x,y)) y++;
            if (y >= Main.worldSurface+40) continue;
            for (int under=11;under>=5;under-=3) {
                int deck = y-under;
                int support = 0, buried = 0, wet = 0, submerged = 0;
                for (int u=-23;u<=23;u++) {
                    if (WorldGen.SolidTile(x+u,deck+14)) support++;
                    if (WorldGen.SolidTile(x+u,deck-3)) buried++;
                    if (Main.tile[x+u,deck+5].LiquidAmount>0) wet++;
                    if (Main.tile[x+u,deck-1].LiquidAmount>0) submerged++;
                }
                if (support<16 || buried>15) continue;
                int cost=buried*8 + submerged*4 + (wet==0 ? 56 : Math.Abs(24-wet)) +
                    Math.Abs(346-offset)/8 + Math.Abs(support-36)/2 + pass*2;
                if (cost>=score) continue;
                Rectangle lot=new(x-27,deck-18,55,34);
                if (!Vacant(lot,safe,true)) continue;
                best=new Point(x,deck);
                score=cost;
            }
        }
        if (best==default) return;
        var site = new Rectangle(best.X-27,best.Y-18,55,34);
        GenVars.structures.AddProtectedStructure(site,2);
        BuildHull(best.X,best.Y);
        Frame(site);
    }

    static void Block(int x, int y, int type)
    {
        Tile t = Main.tile[x,y];
        t.ClearEverything();
        if (type >= 0) t.ResetToType((ushort)type);
    }
    static void Frame(Rectangle area)
    {
        for (int x = area.Left; x < area.Right; x++)
        for (int y = area.Top; y < area.Bottom; y++) {
            var t = Main.tile[x,y];
            if (t.HasTile && !Main.tileFrameImportant[t.TileType]) WorldGen.TileFrame(x, y, true);
            if (t.WallType != 0) WorldGen.SquareWallFrame(x, y);
        }
    }

    static void BuildHull(int x, int deck)
    {
        // One broken mast, exposed bow, open cargo hold, a lower flooded
        // gallery and the captain's raised stern cabin. All three routes meet.
        int boards = TileType<DeckTimber>(), rib = TileType<KeelTimber>(), rope = TileType<Rungs>();
        int lining = WallType<HoldLining>(), rigging = WallType<YardLining>();
        // Liquid settling has already run by PostWorldGen. Carry the local
        // waterline across a cut made in wet sand instead of trapping air
        // below the sea. Only the interior of this newly reserved lot changes.
        var levels = new List<int>(53);
        for (int offset=-26;offset<=26;offset++) {
            for (int v=-16;v<=10;v++) {
                Tile water=Main.tile[x+offset,deck+v];
                if (water.HasTile) break;
                if (water.LiquidAmount<128 || water.LiquidType!=LiquidID.Water) continue;
                if (Main.tile[x+offset,deck+v+1].LiquidAmount>0) levels.Add(v);
                break;
            }
        }
        levels.Sort();
        int waterline=levels.Count>=5 ? Math.Min(8,levels[levels.Count/2]) : 8;
        void Plank(int dx, int dy, int type)
        {
            int i = x + dx, j = deck + dy;
            byte water = Main.tile[i,j].LiquidType==LiquidID.Water ? Main.tile[i,j].LiquidAmount : (byte)0;
            Block(i, j, type);
            if ((type<0 || type==rope) && (water>0 || dy>=waterline)) {
                var space=Main.tile[i,j];
                space.LiquidType=LiquidID.Water;
                space.LiquidAmount=dy>=waterline ? (byte)255 : water;
            }
            Main.tile[i,j].WallType = (ushort)(dy < 0 && dx >= -11 ? rigging : lining);
        }
        for (int u = -26; u <= 26; ++u) {
            int bottom = 13 - (int)(Math.Pow(Math.Abs((u + 2) / 29f), 3.5) * 12);
            int top = u < -11 ? -8 + Math.Max(0, -u-22) :
                u <= 4 ? -16 : u <= 17 ? -8 : u >= 21 ? -4 : 0;
            for (int v = top; v <= bottom; v++) {
                // Removable rigging and spars sit behind the walking surface.
                // No pole cuts through the route between the stern and bow.
                if (v < 0 && u >= -11) { Plank(u,v,-1); continue; }
                bool hatch = u is >= -1 and <= 3;
                bool broken = u is >= 18 and <= 20;
                int mat = (v == bottom || u is -26 or 26 || v == top && u < -11 || u == -12 && v < -4) ? rib :
                    v == bottom - 1 || (v == 0 && !hatch && !broken) ||
                    (v == 6 && u is > -24 and < 20 && u is not (>= -18 and <= -15) && !broken) ? boards :
                    u is 1 or -16 && v > 0 && (u != -16 || v >= 6) ? rope : -1;
                if (u is 21 or 22 or 23 && v is >= 3 and < 6) mat = -1;
                Plank(u,v,mat);
            }
        }
        // Rope through the open midships hatch, and spare deck supplies.
        for (int y = -3; y <= 5; y++) Plank(1,y,rope);
        for (int i = -23; i <= -14; i++) {
            Plank(i,0,boards);
            for (int j = -3; j < 0; j++) Plank(i,j,-1);
        }
        PlaceRelic(ChartPoint.Cabin, x-22, deck-2, TileType<CaptainsLock>(), 3, 2);
        Supplies(x-8, deck+5, false);
    }

    static void SearchSalt(bool[] geology)
    {
        Point aim = KarstWorld.Present ? KarstWorld.TileAt(new Point(KarstPlan.W/2, KarstPlan.H)) :
            new Point(Main.dungeonX < Main.maxTilesX / 2 ? Main.maxTilesX - 480 : 480, (int)Main.worldSurface+52);
        int min = (int)Main.worldSurface + 26, max = Math.Min(Main.maxTilesY - 311,
            GenVars.lavaLine > min + 60 ? GenVars.lavaLine - 27 : Main.maxTilesY - 311);
        if (min >= max) return;

        bool Try(int x, int y, bool allowWater)
        {
            if (x < 95 || x >= Main.maxTilesX-95 || y < min || y > max ||
                Math.Abs(Main.spawnTileX-x)<177 || !WorldGen.SolidTile(x,y)) return false;
            Rectangle lot = new(x-25,y-12,51,27);
            if (!Vacant(lot,geology,allowWater) || !BuildSalt(x,y)) return false;
            GenVars.structures.AddProtectedStructure(lot,2);
            Frame(lot);
            return true;
        }

        // Search below the final well first. A near pocket containing ordinary
        // ground water is preferable to a dry cave on the other side of the map.
        // The sealed lower basin cannot drain into the old gallery.
        int level = Math.Clamp(aim.Y+21,min,max);
        if (KarstWorld.Present) {
            for (int radius=0; radius<115; radius+=4)
            for (int run=0; run<=radius; run+=4) {
                int y = level + radius-run;
                if (Try(aim.X-run,y,true) || run>0 && Try(aim.X+run,y,true)) return;
            }
        }
        // Expand in all directions once the foot of the well is blocked.
        // Don't dig hundreds of tiles downward before trying the next column.
        for (int pass=0; pass<2; pass++) {
            int baseX = pass == 0 ? aim.X : Main.maxTilesX-aim.X;
            int limit = Math.Max(1104,Math.Max(level-min,max-level));
            for (int r=0; r<=limit+6; r+=6) {
                if (r <= 1104) {
                    for (int j=0; j<=r; j+=6)
                        if (Try(baseX-r,level+j,true) || r>0 && Try(baseX+r,level+j,true) ||
                            j>0 && (Try(baseX-r,level-j,true) || Try(baseX+r,level-j,true))) return;
                }
                for (int i=0; i<r && i<=1104; i+=6)
                    if (Try(baseX-i,level+r,true) || i>0 && Try(baseX+i,level+r,true) ||
                        Try(baseX-i,level-r,true) || i>0 && Try(baseX+i,level-r,true)) return;
            }
        }
    }

    // Plan the entire excavation first. Keep each ordinary vein or gem as
    // its original tile id in the same room. No changes on a failed proposal.
    static bool BuildSalt(int x, int y)
    {
        int rock = TileType<GeodeRock>(), ledge = TileType<SaltLedge>(), glaze = TileType<BreathingSeam>();
        var cells = new List<(Point At,int Type)>(1200);
        var veins = new List<(Point At,int Type)>();
        var sockets = new List<int>(180);
        int wall = WallType<CrystalLining>();
        int wet = 0;

        for (int u = -24; u <= 24; u++) {
            int top = -9 + (int)(Math.Sin(u*.55)*1.5 + 3*Math.Pow(u/24f,4) + Math.Cos(u*1.12)*.8);
            int rim = Math.Abs(u+4);
            int depth = rim <= 16 ? Math.Clamp(15 - (int)(1.3*Math.Sin(u*.62) +
                10*Math.Pow(Math.Max(0,rim-7)/9f,2.15)) - (u is >= -4 and <= -1 ? 2 : 0),4,13) : 1;
            for (int v = top; v <= depth+1; v++) {
                int tile = -1;
                bool cap = v == top || Math.Abs(u) >= 23 || v >= depth;
                if (cap) tile = v == depth && u is -12 or -11 or 4 ? glaze : rock;
                if (cap && v == top && u is >= -14 and <= -12 or >= 10 and <= 13) tile = ledge;
                // Dry shelf and a weathered overhang at the far end.
                if (u >= 13 && v >= -2) tile = v == -2 || v < 1 && u % 6 < 3 ? ledge : rock;
                if (v == top+1 && u is -13 or 12 or 13) tile = ledge;
                if (u is >= -10 and <= -3 && v == -3) tile = ledge;
                if (u is >= -9 and <= -7 && v == -2) tile = rock;
                if (v == 0 && u is >= 8 and <= 12) tile = ledge;
                if (u is >= 10 and <= 12 && v==-1) tile = ledge;
                if (u is >= 14 and <= 20 && v is >= -6 and <= -3) tile = -1;
                // A low shelf, a swim-through and a second dry landing leave
                // the upper water surface continuous for a full-power cast.
                if (u < -19 && v >= -1 && v < depth) tile = v == -1 ? ledge : rock;
                if (v>8 && u is >= -17 and <= -14 && v-u>25) tile = rock;
                if (u is -6 or -5 && v==depth-1) tile = ledge;
                if (u is >= 2 and <= 6 && v>=10+Math.Abs(u-4)/2 && v<depth)
                    tile = v==10 ? ledge : rock;
                if (u is >= -14 and <= -11 && v>=10 && v<depth) tile = rock;
                Point at = new(x+u,y+v);
                Tile t = Main.tile[at.X,at.Y];
                if (t.HasTile && KarstWorld.Valuable(t.TileType)) veins.Add((at,t.TileType));
                if (t.LiquidAmount > 0) wet++;
                if (tile==rock && cap && !(u>=13 && v<0) && v!=-3) sockets.Add(cells.Count);
                cells.Add((at,tile));
            }
        }
        // Retain a natural flooded gallery if most of it is already a lake.
        if (veins.Count > sockets.Count || wet > 310) return false;
        foreach (var vein in veins) {
            int nearest = 0, distance = int.MaxValue;
            for (int i=0; i<sockets.Count; i++) {
                var place = cells[sockets[i]].At;
                int dx=place.X-vein.At.X, dy=place.Y-vein.At.Y;
                int cost=dx*dx+dy*dy;
                if (cost<distance) { distance=cost; nearest=i; }
            }
            int index=sockets[nearest];
            cells[index]=(cells[index].At,vein.Type);
            sockets[nearest]=sockets[^1];
            sockets.RemoveAt(sockets.Count-1);
        }
        foreach (var (at,type) in cells) {
            Block(at.X,at.Y,type);
            Tile t=Main.tile[at.X,at.Y];
            t.WallType=(ushort)wall;
            if (at.Y>y && type<0) { t.LiquidType=LiquidID.Water; t.LiquidAmount=255; }
        }
        PlaceRelic(ChartPoint.Salt,x+15,y-5,TileType<MotherSalt>(),4,3);
        Supplies(x-7,y-4,true);
        GetInstance<Aftertides>().Logger.Info($"Salt grotto under {x},{y}: {veins.Count} original minerals preserved.");
        return true;
    }

    static void Supplies(int x, int y, bool salt)
    {
        int index = WorldGen.PlaceChest(x,y,TileID.Containers,false,1);
        if ((uint)index >= Main.maxChests || Main.chest[index] == null) return;
        var chest = Main.chest[index];
        chest.item[0] = new Item(salt ? ItemType<SaltBlindfish>() : ItemType<TideCockle>(), 3);
        chest.item[1] = new Item(salt ? ItemID.SpelunkerPotion : ItemID.GillsPotion, 2);
        chest.item[2] = new Item(ItemType<InletCrate>());
        chest.item[3] = new Item(ItemID.Rope, 55);
        chest.item[4] = new Item(ItemType<BrineShell>(), 4);
    }

    internal static void PlaceRelic(ChartPoint point, int x, int y, int type, int width, int height)
    {
        sites[(int)point] = new Point(x,y);
        for (int i = 0; i < width; ++i)
        for (int j = 0; j < height; ++j) {
            Tile t = Main.tile[x+i,y+j];
            t.ResetToType((ushort)type);
            t.TileFrameX = (short)(18*i);
            t.TileFrameY = (short)(18*j);
        }
    }
}

public abstract class CabinLining : ModWall
{
    internal abstract bool Ship { get; }
    public override string Texture => "Aftertides/Assets/Soundings/BrineLace";
    public override void SetStaticDefaults()
    {
        Main.wallHouse[Type] = false;
        Main.wallLight[Type] = this is YardLining;
        DustType = Ship ? DustID.WoodFurniture : DustID.Stone;
        AddMapEntry(Ship ? new Color(76,46,37) : new Color(41,63,92), CreateMapEntryName());
    }
    public override void ModifyLight(int i,int j,ref float r,ref float g,ref float b)
    {
        Tile t = Main.tile[i,j];
        if (t.IsWallInvisible || t.WallColor != 0 || t.HasUnactuatedTile && Main.tileBlockLight[t.TileType]) return;
        var anchor = Ship ? HarbourWorld.Wreck : HarbourWorld.SaltRoom;
        if (anchor == default) return;
        int dx = i-anchor.X, dy=j-anchor.Y;
        if (Ship) {
            // The lanterns, cabin windows and amber local spill have the same
            // physical wall coordinates. Removing a board removes its light.
            bool lamp = dx is 0 or 1 or 2 or 36 && dy is >= 3 and <= 6 ||
                dx == 28 && dy is -2 or -3;
            bool glass = dx is >= -2 and <= 9 && dy is >= -3 and <= -1;
            float warm = lamp ? 1.03f : glass ? .66f : this is YardLining ? .23f : .39f;
            r=warm; g=warm*.71f; b=warm*.48f;
        } else {
            bool lens = dy is >= -6 and <= -1 && dx is >= -20 and <= -13 ||
                dy is >= 10 and <= 16 && dx is >= -29 and <= -21;
            float light = lens ? .68f : .38f;
            r=light*.53f; g=light*.91f; b=light;
        }
    }

    public override void PostDraw(int i,int j,SpriteBatch b)
    {
        var anchor=Ship ? HarbourWorld.Wreck : HarbourWorld.SaltRoom;
        if (anchor==default || Main.gameMenu || Main.dedServ) return;
        int u=i-anchor.X, v=j-anchor.Y;
        var tile=Main.tile[i,j];
        if (tile.IsWallInvisible || tile.WallColor!=0 || tile.HasUnactuatedTile) return;
        Vector2 at=new Vector2(i*16+8,j*16+8)-Main.screenPosition+
            (Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange));
        float t=Main.GlobalTimeWrappedHourly;
        if (Ship) {
            if (u==28 && v==-2 || u==36 && v==6) {
                float power=Glass.Quiet ? .3f : .32f+.046f*MathF.Sin(3.8f*t)+.027f*MathF.Sin(11*t);
                Ink.Haze(b,at,new Color(255,166,58),power,36);
            }
        } else if (!Glass.Quiet && tile.LiquidAmount>120 && u is -27 or -23 or -13 && v==13) {
            // Air seeps through the joint of the flooded arch. Removing the
            // backing or draining the chamber removes the effect.
            for (int k=0;k<2;k++) {
                float age=(t*.44f+u*.27f+k*.33f+10)%1f;
                int lift=(int)(age*106);
                if (Main.tile[i,j-lift/16].LiquidAmount<100) continue;
                var position=at+new Vector2(2.5f*MathF.Sin(age*12+u+k),-lift);
                b.Draw(Ink.Art("Soundings/Bubbles"),position,new Rectangle(0,0,6,6),
                    Color.White*(.74f*(1-age)),0,Vector2.Zero,k==1 ? .7f : 1,SpriteEffects.None,0);
            }
        }
    }

    public override bool PreDraw(int i, int j, SpriteBatch b)
    {
        var current = Main.tile[i,j];
        if (current.IsWallInvisible || current.WallColor != 0) return true;
        var p = Ship ? HarbourWorld.Wreck : HarbourWorld.SaltRoom;
        int dx = Ship ? i-p.X+4 : i-p.X+40;
        int dy = Ship ? j-p.Y+14 : j-p.Y+7;
        if (p == default || (uint)dx >= (Ship ? 53 : 51) || (uint)dy >= (Ship ? 30 : 27)) return true;
        var screen = new Vector2(i*16,j*16)-Main.screenPosition+
            (Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange));
        Color shade = current.IsWallFullbright ? Color.White :
            Color.Lerp(Ship ? this is YardLining ? new Color(159,162,188) : new Color(151,132,122) : new Color(122,146,179),
                Color.White,Lighting.GetColor(i,j).G / 255f);
        b.Draw(Ink.Art(Ship ? "Harbour/Cabin" : "Harbour/Grotto"), screen,
            new Rectangle(16*dx,16*dy,16,16), shade, 0, Vector2.Zero, 1, SpriteEffects.None, 0);
        return false;
    }
}
public sealed class YardLining : CabinLining { internal override bool Ship => true; }
public sealed class HoldLining : CabinLining { internal override bool Ship => true; }
public sealed class CrystalLining : CabinLining { internal override bool Ship => false; }
