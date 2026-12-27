using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.WorldBuilding;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

public sealed partial class HarbourWorld
{
    static bool FreePool(int x,int y,bool sky)
    {
        var lot = new Rectangle(x-26,y-9,53,27);
        if (!WorldGen.InWorld(lot.Left,lot.Top,44) || !WorldGen.InWorld(lot.Right,lot.Bottom,44) ||
            sky && !GenVars.structures.CanPlace(lot,2)) return false;
        for (int i = lot.Left; i < lot.Right; ++i)
        for (int j = lot.Top; j < lot.Bottom; ++j) {
            var t = Main.tile[i,j];
            if (t.HasTile || t.WallType != 0 || t.LiquidAmount > 0 || t.RedWire || t.BlueWire ||
                t.GreenWire || t.YellowWire || t.HasActuator || t.TileColor > 0 || t.WallColor > 0) return false;
        }
        return true;
    }

    // 35 columns with one uninterrupted water surface, deeper than the 300
    // cell threshold for full fishing power. The rim is solid on both sides.
    static void Pool(int x,int y,ChartPoint key)
    {
        bool sky = key == ChartPoint.Sky;
        sites[(int)key] = new Point(x,y);
        if (sky) GenVars.structures.AddProtectedStructure(new Rectangle(x-26,y-9,53,27),2);
        for (int dx = -24; dx <= 24; dx++) {
            int rim = Math.Abs(dx);
            int bed = 12 - Math.Max(0,rim-11) - (int)(Math.Cos(dx*.47)*1.4);
            int keel = Math.Min(16,bed + (int)(3 + Math.Sin(dx*.65)*1.8) + (dx+18)%3);
            for (int j = -1; j <= keel; ++j) {
                int type = sky ? (j >= keel - 1 ? TileID.RainCloud : TileID.Cloud) : TileType<Thalassite>();
                if (rim < 18 && j < bed) {
                    if (j < 0) continue;
                    Tile t = Main.tile[x+dx,y+j];
                    t.LiquidType = LiquidID.Water;
                    t.LiquidAmount = 255;
                } else {
                    if (sky && rim >= 19 && j >= 0 && j < 3) type = Atlas.Seam(0);
                    Block(x+dx,y+j,type);
                }
            }
        }
        if (sky) Frame(new Rectangle(x-24,y-1,49,18));
    }

    static void CloudLake()
    {
        // A neighbouring island, never a cut in the singer's original reef.
        var sitesToTry = new System.Collections.Generic.List<Point>(ReefWorld.Survey);
        for (int i = 0; i < 4; ++i) if (IsletPost.Origin(i) != default) sitesToTry.Add(IsletPost.Origin(i));
        foreach (var at in sitesToTry)
        foreach (int dy in new[] { 0, 20, -19, 38 })
        foreach (int dx in new[] { 67,-67, 87,-87 }) {
            int x = at.X + dx, y = at.Y + dy;
            if (!FreePool(x,y,true)) continue;
            Pool(x,y,ChartPoint.Sky);
            return;
        }
        for (int x = 500; x < Main.maxTilesX-500; x += 31)
            if (FreePool(x,91,true)) { Pool(x,91,ChartPoint.Sky); return; }
    }

    internal static void StarPools()
    {
        foreach (var (key,goal) in new[] { (ChartPoint.StarHarbour,Othersea.Ports[0].X),
            (ChartPoint.StarWest,750), (ChartPoint.StarEast,3320) }) {
            bool done = false;
            for (int r = 0; r < 18 && !done; ++r)
            foreach (int dy in new[] { 0, -42, 48, 102, -96, 146 }) {
                int x = goal + (r % 2 == 0 ? 1 : -1)*(80+19*r);
                int y = 700+dy;
                if (Othersea.Reserved(x,y) || !FreePool(x,y,false)) continue;
                Pool(x,y,key);
                done = true;
                break;
            }
        }
    }

    // Gold chests are placed only on an existing shared ledge. The two
    // phases see the same coffer, and claim exactly one reward from it.
    internal static void OldGold()
    {
        MirrorPool();
        int found = 0;
        foreach (int band in new[] { 14, 5, 1, 3, 4, 2, 7, 6, 9, 10, 11, 13, 12, 15, 8 }) {
            Point p = Reflection.Sites[band];
            if (p == default) continue;
            bool placed = false;
            for (int s = 0; s < 116 && !placed; ++s) {
                int x = p.X + (s % 2 == 0 ? -1 : 1)*(12 + s/2);
                for (int y = p.Y-12; y < p.Y+25; ++y) {
                    if (!WorldGen.InWorld(x,y,46) || !WorldGen.SolidTile(x,y)) continue;
                    bool clear = true;
                    for (int u = 0; u < 3; ++u) {
                        if (!WorldGen.SolidTile(x+u,y)) clear = false;
                        for (int v = 1; v <= 4; ++v)
                            if (Main.tile[x+u,y-v].HasTile || Main.tile[x+u,y-v].LiquidAmount > 0) clear = false;
                    }
                    if (!clear) continue;
                    PlaceRelic((ChartPoint)((int)ChartPoint.GoldOne+found++),x,y-2,TileType<OldGoldLock>(),3,2);
                    placed = true;
                    break;
                }
            }
            if (found == 4) break;
        }
    }

    static void MarkCoffers(Action<Vector2, Color, int> highlight, Color shade)
    {
        if (!Reflection.Here) return;
        for (ChartPoint k = ChartPoint.GoldOne; k <= ChartPoint.GoldFour; ++k)
            if (Site(k) != default && !Claimed(k)) highlight(Site(k).ToWorldCoordinates(24,-4),shade,10);
    }
}
