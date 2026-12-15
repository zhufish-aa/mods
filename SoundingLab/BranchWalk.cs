using System;
using System.IO;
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
    // Optional renderer implemented only by the private FieldLens fixture.
    // This signature has no runtime dependency when the observer is absent.
    partial void CaptureField(int site, int tick, string moment, Player player);
    partial void CaptureReef(int tick, string moment, Player player);
    partial void CaptureReefMotion(int tick, Player player);

    // Branch fixture entry (AFTERTIDES_TREK). No saved character is loaded.
    // reefhike: short surface approach, copper pick, cord ladder back to spawn.
    // reefrise: same walk, with isolated gate flags for the late interactions.
    // reefwalk: from spawn to the mouth, mid, air pocket, whale ribs and back.
    // reefbed: old-world workbench and three local beds on DriftglassTrail.
    // reefsync: isolated in-memory network + tag replay on new DeepReef fixtures.
    // reefmap: legacy DriftglassTrail, isolated 19..50; see BranchEcotone.cs.
    // DriftglassTrail: trestle | balcony | coastroad | east | headwind | refit03 | chorus | west | silver | river | letters | replies | mangrove | rehearsal08 | coasts | surfretry | survey
    // DriftglassStairs: booksave then bookload. Only the harness may save Stairs.
    // DriftglassTrail: port01 .. port20 or port-set names in BranchPorts.cs.
    // Use generator seed 2021436401, classic small world. Routes are intentionally
    // tied to these QA maps, NOT to the player's map or any release code.
    partial void PatchVeils();

    void BranchWalk(string mode)
    {
        MarkGuard(mode);
        bool deep = mode is "reefmap" or "reefsync" or "reefwalk" or "reefrise" or "reefhike";
        string expected = deep ? T.worldName : mode is "booksave" or "bookload" ? "DriftglassStairs" : "DriftglassTrail";
        (int width, int height) = deep ? ReefFixture(expected) : (4200, 1200);
        string world = Path.GetFullPath(Path.Combine(Lab, "Worlds", expected + ".wld"));
        bool reload = mode == "bookload";
        Check(T.dedServ && T.netMode == NetmodeID.Server && T.worldName == expected &&
            !T.ActiveWorldFileData.IsCloudSave && T.maxTilesX == width && T.maxTilesY == height &&
            Path.GetFullPath(T.ActiveWorldFileData.Path).Equals(world, StringComparison.OrdinalIgnoreCase) &&
            Netplay.Clients?.Any(c => c?.Socket?.IsConnected() == true) != true,
            "isolated named branch fixture only");
        if (deep && expected != "DriftglassTrail")
        {
            string issue = ReefFixtureIssue();
            Check(issue == null, "isolated branch world: " + issue);
        }
        Check(reload
                ? Voyage.Completed == 5u && Landfall.Stamps == 1 && Crossing.Completed == 1
                : Voyage.Progress == 0 && Landfall.Stamps == 0 && Crossing.Completed == 0,
            "wrong story checkpoint for " + mode);
        T.GameViewMatrix = new Terraria.Graphics.SpriteViewMatrix(device);
        T.screenWidth = W;
        T.screenHeight = H;
        T.myPlayer = 255;
        for (int j = 0; j < T.combatText.Length; j++)
            T.combatText[j] ??= new CombatText();
        Terraria.GameContent.FontAssets.CombatText = new[]
        {
            Supply(font),
            Supply(font)
        };
        actor = T.player[0] = new Player();
        actor.whoAmI = 0;
        actor.active = true;
        actor.dead = actor.ghost = false;
        actor.name = "Coastwise";
        actor.Bottom = new Vector2(T.spawnTileX * 16 + 8, T.spawnTileY * 16);
        var seed = actor.GetModPlayer<Navigator>().AddStartingItems(false).ToList();
        Check(seed.Count == 1 && seed[0].type == ModContent.ItemType<TideAtlas>(), "actual Atlas starter");
        actor.inventory[0] = seed[0];
        ModContent.GetInstance<Landfall>().PostUpdateWorld();
        Write($"TREK {mode} world={T.worldName} spawn={actor.Center / 16} surface={T.worldSurface} time={T.time} day={T.dayTime} start={seed[0].Name}");
        if (mode == "reefmap")
        {
            ReefMap();
            if (MarkBeds) new Trek(this, mode).ReefBed();
            if (T.worldName != "DriftglassTrail" && ReefFixtureReady() && new DeepMap().Present)
                PatchVeils();
            return;
        }
        if (mode is "reefwalk" or "reefrise" or "reefhike")
        {
            new Trek(this, mode).ReefWalk();
            return;
        }
        if (mode == "reefsync")
        {
            ReefSync();
            return;
        }
        if (mode == "reefbed")
        {
            new Trek(this, mode).ReefBed();
            return;
        }
        if (mode == "survey")
        {
            Write($"KARST entrance={KarstWorld.Entrance} buried={KarstWorld.Buried} pumps={KarstWorld.Pump(0)}/{KarstWorld.Pump(1)}/{KarstWorld.Pump(2)} river={Cloudbank.Natural}");
            for (int i = 0; i < 20; i++)
            {
                bool found = Landfall.Site(i, out Vector2 point);
                Write($"ADDRESS #{i + 1}: {Landfall.Area(i)} / {Landfall.Place(i)} at={point / 16} safe={found && Landfall.SafeLanding(actor, point)} offset={(point - actor.Center) / 16}");
            }

            // Debug-only passability map of this generated test world; no chests,
            // minerals, wall ids, NPCs, personal data or inventory.
            int h = Math.Min(T.maxTilesY - 10, (int)T.worldSurface + 400);
            char[] row = new char[T.maxTilesX];
            using (var writer = new StreamWriter(Log + "DriftglassTrail-passability.txt", false))
            {
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < row.Length; x++)
                    {
                        var tile = T.tile[x, y];
                        int type = tile.TileType;
                        row[x] = tile.HasUnactuatedTile && type == TileID.Rope ? '|' :
                            tile.HasUnactuatedTile && T.tileSolidTop[type] ? '=' :
                            tile.HasUnactuatedTile && T.tileSolid[type] ? '#' :
                            tile.LiquidAmount > 0 ? '~' : '.';
                    }

                    writer.WriteLine(row);
                }
            }

            Write($"TREK-SURVEY {row.Length}x{h}");
            return;
        }

        if (mode == "chorus")
        {
            new Trek(this, mode).FirstVoice();
            return;
        }

        if (mode == "rehearsal08")
        {
            new Trek(this, mode).GardenRehearsal();
            return;
        }

        if (RunPortSet(mode))
            return;
        string[] tests = mode switch
        {
            "coasts" => new[] { "surfretry", "west", "silver" },
            "letters" => new[] { "west", "silver" },
            "replies" => new[] { "wingpost", "postnight" },
            _ => new[] { mode }
        };
        foreach (string trial in tests)
        {
            Check(trial is "east" or "headwind" or "refit03" or "surfretry" or "west" or "silver" or "trestle" or
                "booksave" or "bookload" or "river" or "mangrove" or "balcony" or "coastroad" ||
                mode == "replies", "unrecognised travel test");
            if (trial != tests[0])
            {
                // A new disposable character for each independent leg. The world
                // retains all discoveries; no stamps, ranks, rewards or timers seeded.
                NewTraveller();
            }

            if (trial == "postnight")
            {
                // An explicit time-of-night fixture. We do not claim to have
                // simulated the hours between the two journeys or any kills.
                bool day = T.dayTime;
                double time = T.time;
                try
                {
                    T.dayTime = false;
                    T.time = 3600;
                    new Trek(this, trial).Run();
                }
                finally
                {
                    T.dayTime = day;
                    T.time = time;
                }
            }
            else
                new Trek(this, trial).Run();
        }
    }

    void NewTraveller()
    {
        actor.active = false;
        actor = T.player[0] = new Player();
        actor.whoAmI = 0;
        actor.active = true;
        actor.dead = actor.ghost = false;
        actor.name = "Coastwise";
        actor.Bottom = new Vector2(T.spawnTileX * 16 + 8, T.spawnTileY * 16);
        actor.inventory[0] = actor.GetModPlayer<Navigator>().AddStartingItems(false).Single();
    }

    // One pilot per character. The surrounding ModSystem owns the renderer,
    // console log and in-memory server player; nothing here writes a save.
    sealed partial class Trek
    {
        readonly Probe host;
        readonly string mode;
        readonly Crossing route = ModContent.GetInstance<Crossing>();
        readonly Strand strand = ModContent.GetInstance<Strand>();
        Player actor => host.actor;

        int duration, initial, tick, lifts, changed = -100, drank, lastGravity;
        float distance, peakStep;
        bool mid, nightfall;
        public Trek(Probe host, string mode)
        {
            this.host = host;
            this.mode = mode;
        }

        void Write(string s) => host.Write(s);
        string Why(int i) => host.Why(i);
        object Ask(string name, params object[] inputs) => host.Ask(name, inputs);
        void BranchPanel(int i, bool sail) => host.BranchPanel(i, sail);
        void ClickWaypoint(int i, int launch) => host.ClickWaypoint(i, launch);
        void AdvanceClock(int n) => host.AdvanceClock(n);
        public void Run()
        {
            // Each run assumes only the named STORY encounters. The tested activities,
            // rank, stamp and items must be earned. DriftglassTrail may already
            // have the Rose Terrace lamps lit from a previous decoration test.
            bool reload = mode == "bookload";
            bool balcony = mode == "balcony", road = mode == "coastroad";
            bool basic = mode is "trestle" or "booksave" or "bookload" || balcony || road;
            bool east = mode is "east" or "headwind" or "refit03" or "surfretry" || basic && !balcony;
            mid = mode is "silver" or "river" or "mangrove";
            bool morning = mode == "wingpost", mangrove = mode == "mangrove";
            nightfall = mode == "postnight";
            int[] fixtures = mode switch
            {
                "coastroad" => new[] { 0 },
                "balcony" => new[] { 0, 1 },
                "mangrove" => new[] { 0, 1, 2, 3, 4, 5, 7 },
                _ when east => new[] { 0, 2 },
                _ => Enumerable.Range(0, morning ? 3 : nightfall ? 12 : mid ? 7 : 4).ToArray()
            };
            if (!reload)
            {
                if (!road)
                    NPC.downedBoss1 = true;
                if (!east && !morning && !balcony)
                    NPC.downedBoss2 = true;
                if (mid || nightfall)
                    NPC.downedBoss3 = T.hardMode = NPC.downedMechBossAny = true;
                if (nightfall)
                    NPC.downedPlantBoss = NPC.downedGolemBoss = NPC.downedMoonlord = true;
                foreach (int i in fixtures)
                    if (!Voyage.Cleared(i))
                    {
                        Check(Why(i) == "", "story order " + i);
                        Voyage.Record(i);
                    }
            }

            actor.ConsumedLifeCrystals = basic || nightfall ? 0 : mid ? 15 : east || morning ? 5 : 10;
            actor.statLife = actor.statLifeMax = actor.statLifeMax2 = 100 + actor.ConsumedLifeCrystals * 20;
            if (basic && !reload)
            {
                actor.inventory[1] = new Item(ItemID.Rope, road ? 520 : 120);
                actor.inventory[2] = new Item(ItemID.Wood, road ? 400 : balcony ? 180 : 50);
            }
            else if (!basic && !nightfall)
            {
                actor.armor[3] = new Item(ItemID.HermesBoots);
                actor.armor[4] = new Item(mid ? ItemID.FairyWings : ItemID.CloudinaBottle);
                if (mode == "refit03")
                {
                    actor.inventory[3] = new Item(ItemID.CopperPickaxe);
                    actor.inventory[4] = new Item(ItemID.IronAnvil);
                    Write("TREK-SUPPLIES one copper pickaxe and one iron anvil. No ore, stamp, silk, or weapon supplied.");
                }
                else if (east && mode != "headwind")
                    actor.armor[5] = new Item(ItemID.Flipper);
                actor.inventory[1] = new Item(ItemID.GravitationPotion, mangrove ? 2 : 1);
                actor.inventory[2] = new Item(ItemID.SwiftnessPotion);
                if (mode == "river")
                {
                    actor.inventory[3] = new Item(ItemID.IronAnvil);
                    actor.inventory[4] = new Item(ItemID.Chain, 8);
                }
            }

            duration = actor.inventory[1].buffTime;
            initial = Landfall.Stamps;
            if (reload)
                Write("TREK-BEGIN new empty character, existing chart, no fixtures");
            else if (nightfall)
                Write("TREK-BEGIN night fixture: 100hp fresh traveller, Atlas only. Story 1-12, vanilla through Moon Lord. No #13, no inherited gear.");
            else if (road)
                Write("TREK-BEGIN coastroad: only boss #1, not Eye. 100hp; no gear, buffs, wings. Supplies: 520 rope and 400 wood.");
            else if (balcony)
                Write("TREK-BEGIN balcony: story 1+2; 100hp; no gear, buffs, wings. Supplies: 120 rope, 180 wood.");
            else if (basic)
                Write("TREK-BEGIN trestle: story 1+3; 100hp; no gear, buffs, wings. Supplies: 120 rope, 50 wood.");
            else
                Write($"TREK-BEGIN {mode} bosses={string.Join(",", fixtures.Select(i => i + 1))} hp={actor.statLife} gear={string.Join(" / ", actor.armor.Where(i => !i.IsAir).Select(i => i.Name))} potions={(mangrove ? 2 : 1)}xGravity+1xSwiftness; no collision bypass, encounters or time skip.");
            Rest(50);
            if (morning || nightfall)
            {
                PairedPosts();
                return;
            }

            if (mangrove)
            {
                Mangrove();
                return;
            }

            if (mode == "river")
            {
                River();
                return;
            }

            if (reload)
            {
                ReadBack();
                return;
            }

            if (road)
            {
                Pin(0);
                CoastRoad();
                return;
            }

            Pin(east ? 2 : mid ? 5 : 1);
            if (balcony)
            {
                WestTrestle();
                Bell(1);
                Passage(1);
                Check(Voyage.Completed == 3u && Landfall.Stamps == 1 && !Landfall.Has(14) && lifts == 0 && actor.wings == 0 &&
                      actor.statLife == 100 && Count(ModContent.ItemType<LanternGlass>()) == 0, "clean western branch");
                FootfallReport();
                Write($"TREK-PASS balcony #02 on foot via #15: t={tick} travel={distance / 16:F1} maxStep={peakStep:F1}. No potion, gear or ferry.");
                return;
            }

            if (basic)
            {
                Trestle();
                Bell(2);
                Passage(2);
                CollectLeaf();
                Check(initial + 1 == Landfall.Stamps && lifts == 0 && actor.wings == 0 && actor.statLife == 100, "ordinary trip");
                FootfallReport();
                Write($"TREK-PASS trestle #03 from spawn with starter Atlas, wood and rope. travel={distance / 16:F1} t={tick} maxStep={peakStep:F1}. No potion, wings or ferry.");
                return;
            }

            Unbottle();
            if (mode == "headwind")
            {
                Headwind();
                return;
            }
            if (mode == "refit03")
            {
                Refit03();
                return;
            }
            if (!mid)
            {
                int sky = east ? 2 : 1;
                Berth(sky);
                Bell(sky);
                Passage(sky);
                int next = east ? 0 : 3;
                Pin(next);
                if (east)
                    Karst();
                else
                {
                    Above(Site(3).X - 25 * 16);
                    Restore(3);
                }

                Passage(next);
                DockTransit(next, sky);
                if (east)
                    Fry();
            }
            else
            {
                Check(!Voyage.Cleared(7) && !(bool)Ask("Alternate", 8) && Why(8) != "", "shortcut not given");
                Above(Site(5).X - 24 * 16);
                Restore(5);
                Passage(5);
                Check(!(bool)Ask("Alternate", 8) && Why(8) != "", "one crossing insufficient");
                Pin(6);
                Berth(6);
                Passage(6);
                Check((int)C("Stars", 6) >= 2 && (bool)Ask("Alternate", 8) && Why(8) != "" && !NPC.downedPlantBoss, "cut available but Plantera still required");
                NPC.downedPlantBoss = true; // Explicit second vanilla fixture only.
                Check(Why(8) == "" && Why(7) == "" && !Voyage.Cleared(7) && (int)Ask("Next") == 8, "skip one without erasing its fight");
                Write("TREK-CUT #06 + #07 silver -> #09 after Plantera, #08 still available and undefeated.");
                DockTransit(6, 5);
                if (initial >= 2 && Landfall.Has(1) && IsletPost.Has(2))
                    DockTransit(6, 1);
            }

            Check(Landfall.Stamps == initial + 2 && Crossing.Completed == Landfall.Stamps, "two real routes");
            Write($"TREK-PASS {mode} stamps=+2 t={tick} distance={distance / 16:F1} tiles peakNativeDelta={peakStep:F1}px gravityFlips={lifts} lastFlip={lastGravity}/{duration}t. No map edits, no free transit, no random spawns.");
        }
    }

    // Unlike the first-visit helper in Walk, re-enter a previously tracked
    // chart and switch chapter there without pressing Depart by mistake.
    void BranchPanel(int route, bool ferry, bool reef = false, bool? attemptGale = null)
    {
        var ui = typeof(TideHud);
        object Get(string k) => ui.GetField(k, LocalStatic)!.GetValue(null);
        int prev = T.myPlayer, w = T.screenWidth, h = T.screenHeight, oldX = T.mouseX, oldY = T.mouseY;
        bool held = T.mouseLeft, wasPicking = actor.mouseInterface;
        void Draw(int x, int y, bool down)
        {
            float z = (float)Get("z");
            T.mouseX = (int)Get("ox") + (int)(x * z);
            T.mouseY = (int)Get("oy") + (int)(y * z);
            T.mouseLeft = down;
            device.SetRenderTarget(target);
            device.Clear(new Color(13, 23, 26));
            batch.Begin(Microsoft.Xna.Framework.Graphics.SpriteSortMode.Deferred, Microsoft.Xna.Framework.Graphics.BlendState.AlphaBlend, Microsoft.Xna.Framework.Graphics.SamplerState.PointClamp, null, null);
            try
            {
                Call(ui, "DrawHud");
            }
            finally
            {
                batch.End();
                device.SetRenderTarget(null);
            }
        }

        void Tap(int x, int y)
        {
            Draw(x, y, false);
            Draw(x, y, true);
        }

        try
        {
            T.myPlayer = 0;
            T.screenWidth = W;
            T.screenHeight = H;
            Call(ui, "Open");
            Draw(10, 10, false);
            if (reef)
            {
                Tap(99, 42);
                Check((bool)Get("habitat") && !(bool)Get("tracking"), "reef tab, no pre-existing track");
                Tap(206, 519);
                Check(!(bool)Get("open") && (bool)Get("tracking") &&
                    (int)typeof(Landfall).GetField("Tracked", LocalStatic)!.GetValue(null) < 0,
                    "reef compass replaces the route pin");
                Draw(10, 10, false);
                return;
            }
            Tap(332 + route / 5 * 142, 43);
            Tap(110 + route % 5 * 170, 139);
            Check((int)Get("selected") == route, "ui target");
            if (!(bool)Get("worldChart"))
                Tap(777, 509);
            Check((bool)Get("worldChart"), "map open");
            if (attemptGale is bool eligible)
            {
                Check(!(bool)Get("tempest"), "chart enters in fair weather");
                Tap(789, 462);
                Check((bool)Get("tempest") == eligible, "weather toggle follows earned rank");
                Tap(733, 518);
                Check(!(bool)Get("open") && (bool)GetPass("Running") && (bool)GetPass("Offshore")
                    && (bool)GetPass("Storm") == eligible, "launch the selected weather from the chart");
                return;
            }

            Tap(ferry ? 263 : 99, 520);
            Check(!(bool)Get("open") && (int)typeof(Landfall).GetField("Tracked", LocalStatic)!.GetValue(null) == route, "chart button " + (route + 1));
            Draw(10, 10, false);
        }
        finally
        {
            T.myPlayer = prev;
            T.screenWidth = w;
            T.screenHeight = h;
            T.mouseX = oldX;
            T.mouseY = oldY;
            T.mouseLeft = held;
            actor.mouseInterface = wasPicking;
        }
    }
}
