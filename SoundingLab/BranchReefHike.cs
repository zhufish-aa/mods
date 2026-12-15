using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        // An intentionally different start: no potion, boots, horseshoe,
        // mirror, flight or late-game inventory. The cord, flipper and pick
        // are explicit fixture supplies, not loot earned on this journey.
        const int Laces = 140;
        Vector2 hikeHome;
        int rootItem, rootExpected, rootBlocks;
        bool gatheringRoots;
        int LooseRoots() => T.item.Where(a => a != null && a.active && a.type == rootItem).Sum(a => a.stack);

        void HikeTick()
        {
            Check(actor.gravDir == 1 && !actor.noFallDmg && actor.wings == 0 && !actor.mount.Active &&
                !actor.HasBuff(BuffID.Swiftness) && !actor.HasBuff(BuffID.Gravitation) && !T.hardMode,
                "ordinary surface hiker only");
            if (!gatheringRoots) return;
            // The isolated server slot is not an owner. Tick actual drops
            // once per movement frame and run vanilla pickup only on contact.
            bool touched = false;
            for (int i = 0; i < T.maxItems; i++)
            {
                var d = T.item[i];
                if (d == null || !d.active || d.type != rootItem) continue;
                d.UpdateItem(i);
                if (!d.active) continue;
                if (d.playerIndexTheItemIsReservedFor == 255) d.FindOwner(i);
                if (d.noGrabDelay == 0 && d.Hitbox.Intersects(actor.Hitbox))
                    touched = true;
            }
            if (!touched) return;
            int before = Count(rootItem), outside = LooseRoots();
            Owner(() => pickup(actor, actor.whoAmI));
            int transfer = Count(rootItem) - before;
            Check(transfer >= 0 && transfer == outside - LooseRoots(),
                "native pickup must balance ground and inventory quantities");
        }

        void SurfaceLeg(Vector2 end, string label)
        {
            int start = tick, stuck = 0, jumping = 0;
            bool splitFooting = label == "overhang";
            int budget = 280 + (int)(Math.Abs(end.X - actor.Center.X) * .9f);
            Vector2 from = actor.Center;
            while (tick - start < budget)
            {
                var delta = end - actor.Center;
                if (Math.Abs(delta.X) < (splitFooting ? 2 : 5) && Math.Abs(delta.Y) < 4 && actor.velocity.Y == 0 &&
                    Math.Abs(actor.velocity.X) < .2f && !actor.pulley && !actor.wet) break;
                if (Math.Abs(delta.X) > 9 && Math.Abs(actor.velocity.X) < .1f && Math.Abs(actor.velocity.Y) < .1f)
                    stuck++;
                else
                    stuck = 0;
                if (stuck >= 4 && actor.releaseJump)
                {
                    jumping = 13;
                    stuck = 0;
                }
                bool swim = actor.wet && Math.Abs(delta.X) > 5 * 16 && tick % 13 != 12;
                Pulse(Steer(end.X, splitFooting ? 1.3f : 2f), jumping > 0 || swim || actor.pulley);
                if (jumping > 0) jumping--;
            }
            Write($"TREK-REEF-SURFACE-HIKE {label} dt={tick - start} from={from / 16} goal={end / 16} " +
                $"actual={actor.Center / 16} wet={actor.wet} v={actor.velocity}");
            Check(tick - start < budget && !actor.wet && Vector2.Distance(actor.Center, end) <= 7,
                "surface hike blocked on " + label);
        }

        int BuildCord(int pole, int low, int top)
        {
            int placed = 0, before = Count(ItemID.Rope);
            Check(low >= top && before >= low - top + 1 && actor.inventory[1].type == ItemID.Rope,
                "finite rope budget and starting item");
            int slot = actor.selectedItem, x = T.mouseX, y = T.mouseY, tx = Player.tileTargetX, ty = Player.tileTargetY;
            try
            {
                for (int v = low; v >= top; v--)
                {
                    if (actor.Center.Y - v * 16 > 48)
                    {
                        // Vanilla may stop a player one body below the end
                        // of a short rope. Do not require the player to climb
                        // beyond its end; ItemCheck enforces the real range.
                        for (int n = 0; n < 45 && actor.Center.Y - v * 16 > 40; n++)
                        {
                            Pulse(up:true);
                            if (actor.pulley && n >= 4 && actor.velocity.Y == 0) break;
                        }
                        Check(actor.pulley && actor.Center.Y - v * 16 <= 60,
                            $"extend the rope at {v} from {actor.Center / 16} held={actor.pulley} v={actor.velocity}");
                    }
                    ClickBlock(1, pole, v);
                    placed++;
                    if (placed % 35 == 0)
                        Write($"TREK-REEF-CORD t={tick} placed={placed} at={actor.Center / 16} " +
                            $"left={Count(ItemID.Rope)} pulley={actor.pulley}");
                }
                // Finish the actual placement before switching back to the
                // atlas. A half-used rope animation must never draw a
                // different held item on the following observation frame.
                for (int n = 0; n < 35 && (actor.itemAnimation > 0 || actor.itemTime > 0 ||
                    !actor.releaseUseItem); n++) Pulse();
                Check(actor.itemAnimation == 0 && actor.itemTime == 0, "rope use has actually completed");
            }
            finally
            {
                actor.controlUseItem = false;
                actor.selectedItem = slot;
                T.mouseX = x; T.mouseY = y;
                Player.tileTargetX = tx; Player.tileTargetY = ty;
            }
            int intact = 0;
            for (int n = low; n >= top; n--)
            {
                var tile = T.tile[pole, n];
                if (tile.HasUnactuatedTile && tile.TileType == TileID.Rope) intact++;
            }
            Check(intact == placed && before - Count(ItemID.Rope) == placed, "actual rope placements must balance");
            return placed;
        }

        // Surface relief has not been flattened by the reef generator.
        // Detect a real overhang on the line to the well, not a world ID or
        // a scripted X coordinate. Ordinary stairs and pools need no cord.
        int approachCord;
        int SurfaceRoof(int x, int from, int to)
        {
            for (int y = from; y <= to; y++)
            {
                var t = T.tile[x, y];
                if (t.HasUnactuatedTile && T.tileSolid[t.TileType] && !T.tileSolidTop[t.TileType])
                    return y;
            }
            return -1;
        }

        void HikeOverhang(DeepMap sea)
        {
            int side = Math.Sign(sea.Cap.X - T.spawnTileX);
            int lo = Math.Max(30, Math.Min(T.spawnTileY, sea.Cap.Y) - 48);
            int hi = Math.Max(T.spawnTileY, sea.Cap.Y) + 32;
            int reserve = sea.Mouth.Y - sea.Cap.Y + 5;
            int start = T.spawnTileX;
            for (int lip = start + side; (sea.Cap.X - lip) * side > 6; lip += side)
            {
                int ground = SurfaceRoof(lip - side, lo, hi);
                int shelf = SurfaceRoof(lip, lo, hi);
                if (shelf < 0 || ground - shelf < 7 || ground - shelf > 16 ||
                    !Open(lip, shelf + 3, false) || !Open(lip, shelf + 4, false)) continue;

                int pole = 0, foot = -1, top = shelf - 11, offset = 0;
                for (int distance = 2; distance <= 7; distance++)
                {
                    int x = lip - side * distance;
                    int y = SurfaceRoof(x, lo, hi);
                    if (y < 0 || y <= shelf || y - top + reserve > Count(ItemID.Rope)) continue;
                    var baseTile = T.tile[x, y];
                    bool support = WorldGen.SolidTile(x, y);
                    // A half-step or tree can border the only full block.
                    // A two-tile opening still admits a 20 px traveller.
                    // Measure the shared support and bias the stance 5 px
                    // toward the open side without moving the rope target.
                    int lean = 0;
                    bool floor = (ReefGrid.Posture(x * 2 + 1, y - 1) & ReefPath.Ground) != 0;
                    if (!floor && support)
                        foreach (int direction in new[] { side, -side })
                            if ((ReefGrid.Posture(x * 2 + 1 + direction, y - 1) & ReefPath.Ground) != 0)
                            {
                                lean = direction * 5;
                                floor = true;
                                break;
                            }
                    int stop = -1;
                    for (int v = top; v < y; v++)
                        if (!Open(x, v, true)) { stop = v; break; }
                    Write($"TREK-REEF-ANCHOR distance={distance} at={x},{y} type={baseTile.TileType} " +
                        $"slope={baseTile.Slope} half={baseTile.IsHalfBlock} base={support} body={floor} lean={lean} " +
                        $"occupied={(stop < 0 ? "-" : stop + ":" + T.tile[x, stop].TileType)}");
                    if (!support || !floor || stop >= 0) continue;
                    pole = x; foot = y; offset = lean;
                    break;
                }
                Write($"TREK-REEF-CRAG lip={lip},{shelf} height={ground - shelf} " +
                    $"choice={pole},{foot} reserve={reserve} top={top}");
                Check(pole > 0, "no safe rope footing outside the natural overhang");
                SurfaceLeg(DeepMap.Stand(new Point(pole, foot - 1)) + new Vector2(offset, 0), "overhang");
                int paid = BuildCord(pole, foot - 1, top);
                approachCord += paid;
                Check(Count(ItemID.Rope) >= reserve && paid == foot - top,
                    "reserve enough cord for the separate return ladder");
                for (int n = 0; n < 85 && actor.Bottom.Y > (shelf - 6) * 16; n++) Pulse(up:true);
                Check(actor.pulley && actor.Bottom.Y <= (shelf - 6) * 16,
                    "reached a real grip above the cliff");
                ReefFrame("overhang");
                for (int k = 0; k < 68; k++)
                {
                    Pulse(side, jump:k < 14);
                    if (!actor.pulley && (actor.Center.X / 16 - lip - .5f) * side > 1.0f)
                        break;
                }
                Write($"TREK-REEF-CRAG-OUT paid={paid} at={actor.Center / 16} lip={lip},{shelf} v={actor.velocity}");
                Check(!actor.pulley && (actor.Center.X / 16 - lip - .5f) * side > 1.0f &&
                    actor.Bottom.Y < (shelf + 1) * 16, "crossed over, not into, the cliff");
            }
        }

        void HikeToMouth(DeepMap sea)
        {
            Point cap = sea.Cap, mouth = sea.Mouth;
            int slot = actor.selectedItem, x = T.mouseX, y = T.mouseY, tx = Player.tileTargetX, ty = Player.tileTargetY;
            Check(cap != mouth && mouth.X == cap.X && cap.Y < mouth.Y &&
                Math.Abs(T.spawnTileX - cap.X) <= 280 && mouth.Y - cap.Y + 5 <= Laces,
                "nearby walkable well within the fixed rope allowance");
            actor.inventory[1] = new Item(ItemID.Rope, Laces);
            actor.inventory[3] = new Item(ItemID.CopperPickaxe);
            actor.armor[3] = new Item(ItemID.Flipper);
            rootItem = ModContent.GetContent<ModItem>().Single(it => it.GetType() == ProgramType("RootReefBlock")).Type;
            int substrate = ModContent.GetContent<ModTile>().Single(it => it.GetType() == ProgramType("RootReef")).Type;
            Check(Count(rootItem) == 0 && LooseRoots() == 0 && Count(ItemID.Rope) == Laces,
                "no pre-existing quarry material");
            int projected = 0;
            for (int v = cap.Y + 1; v <= mouth.Y; v++)
                for (int u = cap.X - 1; u <= cap.X + 1; u++)
                {
                    var tile = T.tile[u, v];
                    Check(IsShaftRock(tile), $"not a natural mining band at {u},{v}");
                    if (!RockAt(tile)) continue;
                    projected++;
                    if (tile.TileType == substrate) rootExpected++;
                }
            Check(rootExpected > 0, "natural RootReef bands");
            EnsurePickup();
            Write($"TREK-REEF-FIXTURE 100hp Atlas copper pick Flipper rope={Laces} shaft={mouth.Y - cap.Y} " +
                "ordinary gravity, no speed or fall gear, no transport or progression, no enemy simulation");
            Rest(18);
            hikeHome = actor.Center;
            Check(actor.velocity == Vector2.Zero && actor.statLife == 100 && !actor.wet &&
                sea.Zone(hikeHome) < 0, "settled on the native spawn surface");
            HikeOverhang(sea);
            SurfaceLeg(DeepMap.Stand(cap), "outward");
            Check(sea.Guide(actor, out var hint) && hint == ReefPin(mouth), "well cover points down to mouth");
            ReefFrame("crown");
            try
            {
                gatheringRoots = true;
                ClearVertical(mouth, cap.Y + 1);
                Rest(24);
            }
            finally
            {
                gatheringRoots = false;
                actor.controlUseItem = false;
                actor.selectedItem = slot;
                T.mouseX = x; T.mouseY = y;
                Player.tileTargetX = tx; Player.tileTargetY = ty;
            }
            rootBlocks = Count(rootItem);
            int loose = LooseRoots();
            Write($"TREK-REEF-QUARRY expected={rootExpected} picked={rootBlocks} loose={loose} " +
                $"cuts={dug}/{projected} actual={actor.Center / 16}");
            Check(dug == projected && rootBlocks > 0 && rootBlocks + loose == rootExpected &&
                !LocalHands.Sunk && !LocalHands.Rig, "full cost and natural drop conservation in the entrance");
        }

        // Prefer the original level landing. On a natural hillside its
        // supporting tile may be higher, or there may be no level tile on
        // the home side. Find the closest full-width foothold by measuring
        // half-grid postures on the actual bank. No placement or excavation
        // is made to ease the jump.
        static int HomeBank(Point cap, int side, out int foot)
        {
            foot = cap.Y;
            int origin = cap.X * 2 + 1;
            for (int gap = 3; gap >= 2; gap--)
            {
                int u = origin + 2 * gap * side;
                if (WorldGen.SolidTile(u / 2, cap.Y + 1) &&
                    (ReefGrid.Posture(u, cap.Y) & ReefPath.Ground) != 0)
                    return u;
            }
            int lip = -1, best = int.MaxValue;
            for (int half = 4; half <= 10; half++)
            {
                int u = origin + half * side;
                for (int dy = -3; dy <= 2; dy++)
                {
                    int floor = cap.Y + dy;
                    if ((ReefGrid.Posture(u, floor) & ReefPath.Ground) == 0) continue;
                    // Demand support under both toes, with room to stop
                    // four pixels to either side, not a 2 px edge graze.
                    bool clear = true;
                    for (int x = (u * 8 - 14) >> 4; x <= (u * 8 + 13) >> 4; x++)
                        if (!WorldGen.SolidTile(x, floor + 1)) clear = false;
                    // The arc must not cross a ceiling, roof or wet pocket.
                    int high = Math.Min(cap.Y, floor) - 2;
                    for (int n = 0; n <= half && clear; n++)
                        for (int h = high; h >= high - 3; h--)
                            if ((ReefGrid.Posture(origin + side * n, h) & ReefPath.Pass) == 0)
                                clear = false;
                    int cost = 3 * Math.Abs(dy) + half;
                    if (!clear || cost >= best) continue;
                    lip = u;
                    foot = floor;
                    best = cost;
                }
            }
            return lip;
        }

        // A continuous natural slope can have no horizontal landing in
        // range. Never pretend the crest is a jump target: ascend on foot
        // to the first wide patch of flat ground, then measure the position.
        int UphillRest(Point cap, int side, out int foot)
        {
            int origin = cap.X * 2 + 1;
            foot = cap.Y;
            int last = Math.Min(88, (int)(Math.Abs(hikeHome.X / 8 - origin)) - 4);
            for (int n = 12; n <= last; n++)
            {
                int u = origin + n * side;
                int y = SurfaceRoof(u / 2, cap.Y - 32, cap.Y + 1);
                if (y < 0 || (ReefGrid.Posture(u, y - 1) & ReefPath.Ground) == 0) continue;
                bool solid = true;
                for (int x = (u * 8 - 15) >> 4; x <= (u * 8 + 14) >> 4; x++)
                    if (!WorldGen.SolidTile(x, y)) solid = false;
                if (!solid) continue;
                foot = y - 1;
                return u;
            }
            return -1;
        }

        void ClimbHome(DeepMap sea, byte[] prior)
        {
            int started = tick, initially = Count(ItemID.Rope), placed = 0;
            Point cap = sea.Cap, mouth = sea.Mouth;
            int side = Math.Sign(hikeHome.X - actor.Center.X);
            Check(side != 0 && initially + approachCord == Laces && actor.velocity.Y == 0 &&
                Math.Abs(actor.Center.X - DeepMap.Stand(mouth).X) < 7, "measured start of the return ladder");
            int lip = HomeBank(cap, side, out int foot);
            bool slope = lip < 0;
            if (slope)
                lip = UphillRest(cap, side, out foot);
            Check(lip > 0, "supported bank or crest on the home side of the shaft");
            Write($"TREK-REEF-BANK-HOME cap={cap} exit={lip * .5f},{foot} rise={cap.Y - foot} " +
                $"halfWidth={Math.Abs(lip - 2 * cap.X - 1)} slope={slope}");
            int slot = actor.selectedItem, x = T.mouseX, y = T.mouseY, tx = Player.tileTargetX, ty = Player.tileTargetY;
            float ascent = upVine;
            try
            {
                gatheringRoots = true;
                placed = BuildCord(cap.X, mouth.Y, cap.Y - 4);
                if (!actor.pulley)
                    GrabVine(new ReefPath.Goal(ReefPath.Action.Take, 2 * cap.X + 1, (int)(actor.Bottom.Y / 16) - 1));
                int gripY = foot < cap.Y ? cap.Y - 1 : cap.Y;
                RideVine(new ReefPath.Goal(ReefPath.Action.Climb, 2 * cap.X + 1, gripY));
                ReefFrame("ropehome");
                Write($"TREK-REEF-LIP ladder={placed} from={actor.Bottom / 16} target={lip / 2f},{foot + 1} side={side}");
                if (!slope)
                    WalkShelf(new ReefPath.Goal(ReefPath.Action.Leave, lip, foot), true, true,
                        highBank: foot < cap.Y);
                else
                {
                    // The first jump only clears the well. The rest of the
                    // climb uses the ordinary surface walking/jump policy.
                    var before = actor.Bottom;
                    for (int n = 0; n < 14; n++) Pulse(side, jump:true);
                    Write($"TREK-REEF-TRANSFER from={before/16} to={actor.Bottom/16} held={actor.pulley} v={actor.velocity}");
                    Check(!actor.pulley && actor.Bottom.Y < before.Y && (actor.Center.X - before.X) * side > 0,
                        "jumped off the ladder toward the natural hillside");
                    SurfaceLeg(new Vector2(lip * 8, (foot + 1) * 16 - 21), "hilltop");
                }
            }
            finally
            {
                gatheringRoots = false;
                actor.controlUseItem = false;
                actor.selectedItem = slot;
                T.mouseX = x; T.mouseY = y;
                Player.tileTargetX = tx; Player.tileTargetY = ty;
            }
            int intact = 0;
            for (int v = cap.Y - 4; v <= mouth.Y; v++)
            {
                var tile = T.tile[cap.X, v];
                if (tile.HasUnactuatedTile && tile.TileType == TileID.Rope) intact++;
            }
            Check(placed == mouth.Y - cap.Y + 5 && placed == intact && initially - Count(ItemID.Rope) == placed &&
                upVine - ascent >= (mouth.Y - cap.Y - 5) * 16 && !actor.pulley &&
                Math.Abs(actor.Bottom.Y - (foot + 1) * 16) <= 2 && Math.Abs(actor.Bottom.X - lip * 8) <= 6 &&
                actor.velocity.Y == 0 && !actor.wet,
                "entire paid-for rope ladder and measured ascent to the surface");
            Write($"TREK-REEF-OUT t={tick} ladder={placed} climb={(upVine - ascent) / 16:F1} " +
                $"at={actor.Center / 16} duration={tick - started}");
            SurfaceLeg(hikeHome, "home");
            FootfallReport();
            CheckReefState(sea, prior, false, false);
            Check(Count(rootItem) >= rootBlocks && Count(rootItem) + LooseRoots() == rootExpected &&
                Voyage.Progress == 0 && Landfall.Stamps == 0 && Crossing.Completed == 0 && lifts == 0 &&
                actor.statLife == 100 && peakStep <= 33 && !LocalHands.Rig && !LocalHands.Sunk &&
                T.netMode == NetmodeID.Server && T.myPlayer == 255 && ReefFixtureReady(), "round trip remained isolated");
            Write($"TREK-REEF-HIKE-PASS world={T.worldName} ticks={tick} path={distance/16:F1} peak={peakStep:F1} " +
                $"hp={actor.statLife} cuts={dug} rope={placed + approachCord} approach={approachCord} left={Count(ItemID.Rope)} roots={Count(rootItem)}/{rootExpected} " +
                $"longestDrop={longestDrop} return=spawn finalError={Vector2.Distance(hikeHome, actor.Center):F1}px noFlight=true");
        }
    }
}
