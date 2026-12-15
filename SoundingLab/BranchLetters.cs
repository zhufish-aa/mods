using System;
using System.Linq;
using System.Collections.Generic;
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
        void Bell(int i, bool revisit = false)
        {
            int shore = RelayLandfall.Shore(i), tune = 2 * shore + (T.dayTime ? 0 : 1);
            var o = IsletPost.Origin(shore);
            Check(IsletPost.Has(tune) == revisit && Landfall.Has(i) == (revisit || nightfall), "post status");
            int token = (int)Call(typeof(IsletPost), "Miniature", shore), parcel = (int)Call(typeof(IsletPost), "Cargo", shore);
            int count = Count(parcel), mini0 = Count(token);
            bool owes = (bool)Call(typeof(IsletPost), "MissingParcel", tune);
            bool priorWind = actor.HasBuff(ModContent.BuffType<Letterwind>());
            float prior = actor.moveSpeed;
            Check(IsletPost.Visit(actor, o.X + 4, o.Y + 6), "right-click station");
            var notes = new List<int>();
            for (int n = 1; n <= IsletPost.PreviewTicks(tune); n++)
            {
                Pulse();
                int bell = (int)Call(typeof(IsletPost), "Attack", tune, n);
                if (bell >= 0)
                    notes.Add(bell);
            }

            var reply = notes.ToList();
            if (shore == 1)
                reply.Reverse();
            if (nightfall && shore == 1 && !revisit)
            {
                int other = 2;
                Check(!Landfall.CanFerry(actor, other), "stay while listening");
                Rest(17);
                Check(IsletPost.Visit(actor, o.X + 1 + 3 * ((reply[0] + 1) % 3), o.Y + 6), "wrong first answer");
                Check(!IsletPost.Has(tune) && Count(token) == mini0 && Count(parcel) == count &&
                    !(bool)Ask("Alternate", 13), "no paid miss or shortcut");
                Rest(15);
                Check(IsletPost.Visit(actor, o.X + 4, o.Y + 7), "click the wax seal to replay");
                Rest(IsletPost.PreviewTicks(tune) + 2);
                Write("TREK-REHEARSE night lantern: wrong first bell, no payout, wax-seal replay, then correct reversed tune.");
            }

            foreach (int bell in reply)
            {
                Rest(18);
                Check(IsletPost.Visit(actor, o.X + 1 + 3 * bell, o.Y + 6), "right-click bell " + bell);
            }

            Haul();
            Check(IsletPost.Has(tune) && Count(token) - mini0 == (revisit ? 0 : 1) && Count(parcel) - count == (owes ? 1 : 0), "no early parcel, real miniature");
            bool wind = actor.HasBuff(ModContent.BuffType<Letterwind>());
            Write($"TREK-BELL shore={shore} heard={string.Concat(notes)} replied={string.Concat(reply)} miniature={Count(token)} parcel={Count(parcel) - count} wind={wind} speed={prior:F2}->{actor.moveSpeed:F2} noFall={actor.noFallDmg} treasure={actor.findTreasure}");
            Check(wind && actor.noFallDmg && (T.dayTime ? (priorWind ? Math.Abs(actor.moveSpeed - prior) < .01f : actor.moveSpeed > prior + .10f) : actor.findTreasure), "day speed never stacks, night letter reveals treasure");
        }

        void CheckKiteScene(Vector2? run = null, Vector2? landing = null)
        {
            var folio = ProgramType("ShoreBook");
            var marks = folio.GetProperty("Footprints", LocalStatic);
            Check(marks != null, "footprint record API available");
            uint mask = (uint)marks.GetValue(null);
            if (!run.HasValue && mask == 0)
            {
                Write("TREK-KEEPSAKE legacy Stairs file predates location records; no retroactive scene.");
                return;
            }

            Check(mask == 4u, "kite is the only logged site");
            var saved = (Array)folio.GetField("sites", LocalStatic)!.GetValue(null);
            object pair = saved.GetValue(2);
            const System.Reflection.BindingFlags flags = System.Reflection.BindingFlags.Instance |
                System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic;
            Vector2 PointOf(string field) => (Vector2)pair.GetType().GetProperty(field, flags)!.GetValue(pair);
            Vector2 a = PointOf("A"), b = PointOf("B");
            if (run.HasValue)
            {
                // The persistent format stores tile centres, not exact pixels.
                Check(landing.HasValue && Vector2.Distance(a, run.Value) <= 11.4f && Vector2.Distance(b, landing.Value) <= 11.4f,
                      "keepsake matches the actual run and landing");
            }

            Check(Math.Abs(a.X - b.X) >= 6 * 16 && Vector2.Distance(a, Site(2)) <= 48,
                  "keepsake at the natural site, not the global spawn");
            Write($"TREK-KEEPSAKE #{3:00} mask=0x{mask:X5} run={a / 16} landed={b / 16}");
        }

        void ReadBack()
        {
            Check(NPC.downedBoss1 && Voyage.Cleared(0) && Voyage.Cleared(2) && !Voyage.Cleared(1) &&
                (int)C("Total", 2) == 1 && (int)C("Stars", 2) == 2 && Landfall.Has(2) && IsletPost.Has(0) && IsletPost.Stamps == 1, "story, letter, port and actual record restored");
            Check(actor.inventory.Count(v => !v.IsAir) == 1 && actor.HasItem(ModContent.ItemType<TideAtlas>()), "clean traveller");
            int ropes = 0, platforms = 0;
            for (int x = 2318; x < 2417; x++)
                for (int y = 140; y < 255; y++)
                {
                    var t = T.tile[x, y];
                    if (!t.HasUnactuatedTile)
                        continue;
                    if (t.TileType == TileID.Rope)
                        ropes++;
                    if (y == 144 && t.TileType == TileID.Platforms)
                        platforms++;
                }

            Write($"TREK-READBACK ropes={ropes} platforms={platforms} chart={Site(2) / 16} bossMask={Voyage.Completed} gate={Why(1)}");
            Check(ropes == 107 && platforms == 72 && Why(1) == "", "real trestle and other branch persist");
            if (ProgramType("ShoreBook")is Type leaf)
            {
                Check((bool)Call(leaf, "Done", 2) && !((bool)Call(leaf, "Done", 1)) &&
                    T.tile[2430, 147].HasTile && T.tile[2430, 147].TileType == TileID.WorkBenches, "leaf and authentic bench");
                Check(T.recipe.Take(Recipe.numRecipes).Any(r => r.createItem.type == Heritage.Seal(2) &&
                    r.requiredItem.Any(it => it.type == ModContent.ItemType<SoundingSilk>()) && r.Conditions.All(c => c.IsMet())), "leaf recipe persists");
                CheckKiteScene();
                Write("TREK-LEAF restored page and workbench; alternate warrant unlocked.");
            }

            Check(Landfall.CanFerry(actor, 2) && !Landfall.CanFerry(actor, 1), "reloaded ferry selective");
            int old = T.netMode;
            try
            {
                T.netMode = NetmodeID.SinglePlayer;
                BranchPanel(2, true);
            }
            finally
            {
                T.netMode = old;
            }

            Check(Vector2.Distance(actor.Center, Site(2)) < 1, "Atlas ferry from spawn after reload");
            Rest(14);
            Bell(2, true);
            Check(Count(ModContent.ItemType<SoundingSilk>()) == 0 && Count(ModContent.ItemType<BottledSail>()) == 0 &&
                Count(Heritage.Seal(2)) == 0 && IsletPost.Stamps == 1, "no repeated first-visit drops on return");
            Write("TREK-PASS bookload clean traveller used the unlocked spawn ferry and earned wind again; no duplicate silk, stamp, miniature or seal.");
        }

        void CollectLeaf()
        {
            var bookType = ProgramType("ShoreBook");
            Check(bookType != null, "shore pages must be installed in this build");
            var h = typeof(Player).GetMethods().Single(m => m.Name == "GetModPlayer" && m.IsGenericMethodDefinition && m.GetParameters().Length == 0)
                .MakeGenericMethod(ProgramType("ShoreHand")).Invoke(actor, null);
            int State(string name) => (int)h.GetType().GetProperty(name)!.GetValue(h);
            bool Done() => (bool)Call(bookType, "Done", 2);
            bool Tap(int cue) => (bool)Call(bookType, "Request", actor, 2, cue);
            int silk = ModContent.ItemType<SoundingSilk>(), seal = Heritage.Seal(2);
            var pattern = T.recipe.Take(Recipe.numRecipes).Single(r => r.createItem.type == seal &&
                r.requiredItem.Any(it => it.type == silk) && r.requiredTile.Contains(TileID.WorkBenches));
            Check(!Done() && !pattern.Conditions.All(c => c.IsMet()), "no free seal before the kite");
            Rest(24);
            Check(Tap(0) && State("Page") == 2, "accept the kite page");
            Rest(15);
            Check(Tap(1) && State("Stage") == 1, "launch kite on firm ground");
            Vector2 origin = actor.Center;
            for (int n = 0; n < 125 && State("Stage") == 1; n++)
                Pulse(1);
            Check(State("Stage") == 2 && actor.Center.X - origin.X >= 112, "seven tile runway");
            float ran = actor.Center.X - origin.X;
            for (int n = 0; n < 18 && origin.Y - actor.Center.Y < 51; n++)
                Pulse(0, true);
            float height = origin.Y - actor.Center.Y;
            Check(Tap(1) && State("Stage") == 3, "release in the air");
            for (int n = 0; n < 130 && Math.Abs(actor.velocity.Y) > .1f; n++)
                Pulse();
            Rest(14);
            Check(Tap(1) && Done() && State("Page") == -1 && pattern.Conditions.All(c => c.IsMet()), "kite landed and pattern unlocked");
            CheckKiteScene(origin, actor.Center);
            Write($"TREK-LEAF #03 runway={ran / 16:F2} jump={height / 16:F2} tiles; earned the alternate recipe without progress edits.");
            void Craft(Recipe r)
            {
                Owner(() =>
                {
                    actor.AdjTiles();
                    Recipe.FindRecipes();
                    CraftFromCursor(r);
                });
            }

            int wood = Count(ItemID.Wood);
            var bench = T.recipe.Take(Recipe.numRecipes).First(r => r.createItem.type == ItemID.WorkBench &&
                r.requiredItem.Any(it => it.type == ItemID.Wood) && r.requiredTile.Count == 0);
            Craft(bench);
            Check(wood - Count(ItemID.Wood) == 10, "workbench used leftover wood");
            Land(Site(2) - new Vector2(16 * 16, 0));
            int oldX = Player.tileTargetX, oldY = Player.tileTargetY, oldMouseX = T.mouseX, oldMouseY = T.mouseY;
            try
            {
                int slot = Array.FindIndex(actor.inventory, it => it.type == ItemID.WorkBench);
                ClickBlock(slot, 2430, 147);
            }
            finally
            {
                T.mouseX = oldMouseX;
                T.mouseY = oldMouseY;
                Player.tileTargetX = oldX;
                Player.tileTargetY = oldY;
            }

            actor.selectedItem = 0;
            Rest(55);
            int beforeSilk = Count(silk), beforeSeal = Count(seal);
            Craft(pattern);
            Check(Count(silk) == beforeSilk - 2 && Count(seal) == beforeSeal + 1 && Landfall.Stamps == 1, "measured 2:1 conversion, no free port");
            Write($"TREK-LEAF bench made and placed, wood={wood}->{Count(ItemID.Wood)} silk={beforeSilk}->{Count(silk)} seal={beforeSeal}->{Count(seal)}. Physical stamp unchanged.");
            Land(Site(2));
        }

        void PairedPosts()
        {
            int glass = ModContent.ItemType<LanternGlass>(), silk = ModContent.ItemType<SoundingSilk>();
            if (mode == "wingpost")
            {
                Check(T.dayTime && !T.hardMode && IsletPost.Stamps == 0 && Landfall.Stamps == 0, "empty day chart");
                Pin(2);
                Unbottle();
                Berth(2);
                Bell(2);
                Passage(2);
                Check(!Landfall.CanFerry(actor, 1), "cannot sail to a mere pin");
                Pin(1);
                Berth(1);
                Bell(1);
                Passage(1);
                Check(IsletPost.Has(0) && IsletPost.Has(2) && IsletPost.Stamps == 2 && Landfall.Stamps == 2 &&
                      Count(glass) == 0 && !(bool)Ask("Alternate", 13), "two open questions, not two replies");
                Write($"TREK-PAIR day two letters and two earned berths. travel={distance / 16:F1} t={tick} gravityFlips={lifts} lastFlip={lastGravity}/{duration}t.");
                return;
            }

            Check(!T.dayTime && Voyage.Completed == 4095u && actor.inventory.Count(i => !i.IsAir) == 1 &&
                  !actor.findTreasure && Why(12) == "" && Why(13) != "" && !(bool)Ask("Alternate", 13) &&
                  (int)Ask("Next") == 12, "two day letters, #12 down, normal #13 before departure");
            SailTo(2);
            Bell(2);
            Check(IsletPost.Has(1) && IsletPost.Stamps == 3 && Count(silk) == 1 && actor.findTreasure &&
                  Why(13) != "" && !(bool)Ask("Alternate", 13) && (int)Ask("Next") == 12, "one answer short");
            SailTo(1);
            Bell(1);
            Check(IsletPost.Has(3) && IsletPost.Stamps == 4 && Count(glass) == 1 &&
                  (bool)Call(typeof(IsletPost), "MissingParcel", 2) && !(bool)Call(typeof(IsletPost), "MissingParcel", 3),
                  "reply parcel distinct from the old daytime parcel");
            Check(!Voyage.Cleared(12) && Why(12) == "" && Why(13) == "" && (bool)Ask("Alternate", 13) &&
                  (int)Ask("Next") == 13 && Landfall.Stamps == 2 && Crossing.Completed == 2 &&
                  Count(Heritage.Seal(2)) == 0 && Count(Heritage.Seal(1)) == 0, "new path, not automatic kills or marks");
            Write("TREK-PASS replies #03 and #02 day/night pairs: next #13 -> #14 only on fourth letter, #13 still live. Two night ferries, treasure sense, one silk + one glass, day parcel still waiting.");
        }
    }
}
