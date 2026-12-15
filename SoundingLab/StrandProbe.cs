using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T = Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe
{
    // Invoked only in the lab. No time skip, natural tile edits or user saves.
    // The exact production survey, collision and landing tests are used. This
    // is an instantaneous position solver, NOT input playback or multi-client QA.
    void StrandChecks()
    {
        var system = ModContent.GetInstance<Strand>();
        var save = new TagCompound();
        system.SaveWorldData(save);
        var type = typeof(Strand);
        int[] routes = { 3, 5, 8, 14, 17 };
        var player = new Player { active = true, whoAmI = 0, gravDir = 1, dead = false, ghost = false };
        var locations = new Dictionary<int, Vector2>();
        var copy = (Vector2[])typeof(Crossing).GetField("Quays", LocalStatic).GetValue(null);
        var prior = (Vector2[])copy.Clone();
        int checks = 0, climbs = 0;
        try
        {
            Check(!Strand.Destination(-1, out _) && !Strand.Destination(0, out _) &&
                !Strand.Destination(int.MaxValue, out _), "Strand rejects undefined routes");
            system.LoadWorldData(new TagCompound());
            Check(routes.All(n => !Strand.Destination(n, out _)), "Absent legacy strand data");
            system.LoadWorldData(new TagCompound
            {
                ["strand.v1"] = new List<TagCompound>{
                    new TagCompound { ["route"] = 3, ["x"] = int.MaxValue, ["y"] = int.MinValue, ["marks"] = 7 },
                    new TagCompound { ["route"] = 5, ["x"] = -1, ["y"] = 2, ["marks"] = 4 },
                    new TagCompound { ["route"] = 99, ["x"] = 200, ["y"] = 200, ["marks"] = 7 }
                }
            });
            Check(routes.All(n => !Strand.Destination(n, out _) && !Strand.Restored(n)), "Damaged strand anchors rejected");
            system.LoadWorldData(save);
            for (int k = 0; k < 5; k++)
            {
                int route = routes[k];
                var origin = (Point)Call(type,"Position",k);
                if (origin == default)
                {
                    Write($"Strand {route + 1:00} no natural dock in this world; use local passage.");
                    continue;
                }
                Check(Strand.Destination(route, out var at), "Strand available " + route);
                Check(at == origin.ToVector2() * 16 + new Vector2(8, -21), "Snapped feet " + route);
                Check(locations.Values.All(p => Math.Abs(p.X - at.X) >= 106 * 16), "No overlapping strand sites");
                Check(Math.Abs(origin.X - T.spawnTileX) >= 275 && Math.Abs(origin.X - T.dungeonX) >= 165, "Spawn and dungeon margins");
                Check(Landfall.Site(route, out var marked) && marked == at && Landfall.At(route, at), "Map and launch coordinates agree");
                Check(Landfall.SafeLanding(player, at), "Safe return point " + route);
                Check((bool)C("LayQuays",at,route), "Real lane layout " + route);
                int spacing = route < 5 ? 94 : route < 10 ? 124 : 152;
                for (int j = 0; j < copy.Length; j++)
                {
                    var stop = copy[j];
                    int offset = (j - 2) * spacing;
                    int deck = (int)Call(type,"Deck",k,(int)Math.Floor((offset + 8) / 16f));
                    Check(Vector2.DistanceSquared(stop,at + new Vector2(offset,16 * deck)) < 1.21f,
                        "Quay snaps to its intended terrace " + route + " / " + j);
                    Check(!Collision.SolidCollision(stop - new Vector2(10,21),20,42), "No wall collision " + route);
                    var down = Collision.TileCollision(stop - new Vector2(10,21), new Vector2(0,6),20,42);
                    Check(down.Y < 1.1f, "Reachable solid landing " + route + " at " + stop);
                    checks++;
                }
                int walls = 0, ropes = 0, stones = 0;
                for (int dx = -32; dx <= 32; dx++)
                {
                    for (int dy = -23; dy <= 6; dy++)
                    {
                        var t = T.tile[origin.X + dx,origin.Y + dy];
                        if (t.WallType == ModContent.WallType<StrandFresco>()) walls++;
                        if (t.HasTile && t.TileType == TileID.Rope) ropes++;
                        if (t.HasTile && TileLoader.GetTile(t.TileType) is StrandCourse) stones++;
                    }
                }
                Check(walls > 75 && ropes > 18 && stones > 100, "Physical mural, ropes, walks " + route);
                // Check the construction itself, not only each scripted pose.
                // The climbing corridor occupies the outer face of the rope;
                // its 20px width must not clip either sunken or raised decks.
                for (int side = 0; side < 2; side++)
                {
                    int dir = side == 0 ? -1 : 1;
                    var seat = (Point)Call(type,"Offset",k,side);
                    int shaftX = origin.X + dir * 30;
                    int yy = origin.Y + seat.Y - 2;
                    while (yy <= origin.Y + 80)
                    {
                        var t = T.tile[shaftX, yy];
                        if (!t.HasUnactuatedTile || t.TileType != TileID.Rope) break;
                        Check(t.LiquidAmount == 0, "Dry climb " + route + "/" + side);
                        if (yy <= origin.Y + 6)
                        {
                            var top = new Vector2(shaftX * 16 + 8 + dir * 4 - 10,yy * 16 - 21);
                            Check(!Collision.SolidCollision(top,20,42), "Climb clearance " + route + "/" + side);
                        }
                        yy++;
                    }
                    Check(yy > origin.Y + 6 && yy <= origin.Y + 80, "Unbroken rope " + route + "/" + side);
                    int gap = 0;
                    for (; gap <= 4; gap++)
                    {
                        var t = T.tile[shaftX,yy + gap];
                        if (t.HasUnactuatedTile && T.tileSolid[t.TileType]) break;
                    }
                    Check(gap <= 4, "Rope within reach of dry ground " + route + "/" + side);
                    climbs++;
                }
                locations.Add(route,at);
                bool Visit(int mark) => (bool)Call(type,"Footfall",player,k,mark);
                Vector2 Feet(int mark) => (origin.ToVector2() + ((Point)Call(type,"Offset",k,mark)).ToVector2()) * 16 + new Vector2(8,0);
                int mask = (int)Call(type,"Marks",k);
                player.Bottom = Feet(2);
                if (mask < 3) Check(!Visit(2), "Cannot light centre first");
                for (int pass = 0; pass < 2; pass++)
                {
                    int j = (pass+k)&1;
                    if ((mask & 1 << j) != 0) continue;
                    player.Bottom = Feet(j) + new Vector2(100,0);
                    Check(!Visit(j), "No remote discovery");
                    player.Bottom = Feet(j);
                    player.dead = true; Check(!Visit(j), "No ghost discovery"); player.dead = false;
                    player.velocity = new Vector2(0,4);
                    Check(!Visit(j), "Fly-by not counted");
                    player.velocity = Vector2.Zero;
                    Check(Visit(j) && !Visit(j), "A lookout commits once");
                }
                if (mask != 7)
                {
                    player.Bottom = Feet(2);
                    Check(Visit(2) && !Visit(2), "Centre lit once");
                }
                Check(Strand.Restored(route) && (bool)Call(type,"CanMake",k), "Cosmetic lantern available");
                Write($"Strand {route+1:00} x={origin.X} y={origin.Y} stones={stones} walls={walls} ropes={ropes} 5/5 quays + watch lights.");
            }
            var local = new TagCompound();
            system.SaveWorldData(local);
            system.ClearWorld(); system.LoadWorldData(local);
            bool Same() => locations.All(e => Strand.Destination(e.Key,out var v) && v == e.Value && Strand.Restored(e.Key));
            Check(Same(), "Strand saved addresses and lights");
            using var stream = new MemoryStream();
            using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, true)) system.NetSend(w);
            Check(stream.Length == 44, "Compact strand map");
            stream.Position = 0;
            system.ClearWorld();
            using var r = new BinaryReader(stream);
            system.NetReceive(r);
            if (T.netMode == NetmodeID.Server) Check(routes.All(n => !Strand.Destination(n,out _)), "No remote world injection");
            stream.Position = 0;
            ushort flags = r.ReadUInt16(); int docks = r.ReadByte(), towers = r.ReadByte();
            var coords = new Point[5];
            for (int i = 0; i < 5; i++) coords[i] = new Point(r.ReadInt32(),r.ReadInt32());
            Call(type,"ReadMap",flags,docks,towers,coords);
            Check(Same(), "Remote map decoder uses saved coordinates");
            Write($"Strand map: {locations.Count}/5 sites, {checks} grounded lanes, {climbs} climb corridors. Legacy, bounds, positions, central return, save and wire checks passed.");
        }
        finally
        {
            Array.Copy(prior,copy,prior.Length);
            system.ClearWorld(); system.LoadWorldData(save);
        }
    }
}
