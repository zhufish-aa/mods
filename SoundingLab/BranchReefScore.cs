using System;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // Opt in only. The original journeys, map survey and old-world workshop
    // retain their own entry guards. This observer is not a second game loop.
    static string MarkRequest => Environment.GetEnvironmentVariable("AFTERTIDES_MARKS");
    static bool MarkBeds => MarkRequest == "beds";
    static void MarkGuard(string mode)
    {
        string request = MarkRequest;
        if (string.IsNullOrEmpty(request) || request == "0") return;
        bool route = mode is "reefwalk" or "reefhike" or "reefrise";
        bool bed = (mode == "reefmap" && T.worldName == "Driftglass48") ||
            (mode == "reefbed" && T.worldName == "DriftglassTrail");
        Check((route && request is "1" or "music") || (bed && request == "beds"),
            "MARKS=1/music needs a reef journey; beds needs reefmap/48 or reefbed/Trail");
        if (bed)
            Check(new[]{ "AFTERTIDES_POST", "AFTERTIDES_VEILS", "AFTERTIDES_BREEZE" }
                .All(k => string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(k))),
                "remote/legacy music-bed witness excludes POST, VEILS and BREEZE");
    }

    sealed partial class Trek
    {
        ReefScore score;
        void BeginMarks(DeepMap sea)
        {
            if (MarkRequest is not ("1" or "music" or "beds")) return;
            Check(score == null && tick == 0 && T.dedServ && T.netMode == NetmodeID.Server &&
                !T.hardMode && !NPC.downedMoonlord && actor.active && !actor.dead &&
                (T.worldName == "DriftglassTrail" && MarkBeds && !sea.Present ||
                 ReefFixtureReady() && sea.Present), "song witness isolation");
            score = new ReefScore(this, sea, MarkRequest != "music");
            score.PointAt("spawn");
        }

        // Dedicated servers skip the audio mixer and ShelfListener.PostUpdate.
        // Drive ONLY its production decision method on every third real player
        // step. Do not set a slot, impersonate a client or advance the clock.
        sealed partial class ReefScore
        {
            const BindingFlags Instance = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic;
            readonly Trek run;
            readonly Player player;
            readonly DeepMap sea;
            readonly Action<int> sample;
            readonly Func<int> now;
            readonly Func<int, string> track;
            readonly ModSceneEffect effect;
            readonly Wayfinder lamp;
            readonly string[] paths = { "Music/InverseRoots", "Music/InverseSea", "Music/InverseWhale" };
            public int Playing => now();
            int pulses, reads, changes, bands, played, lastBand = -2, streak, expected = -1;
            int locates, bearings, lampMask;
            delegate bool Wayfinder(Player player, out Vector2 position, out int kind);

            public ReefScore(Trek t, DeepMap map, bool withLamp)
            {
                run = t; player = t.actor; sea = map;
                Type scene = ProgramType("DownseaMusic") ?? throw new TypeLoadException("DownseaMusic");
                Type ears = ProgramType("ShelfListener") ?? throw new TypeLoadException("ShelfListener");
                track = scene.GetMethod("Entry", LocalStatic).CreateDelegate<Func<int, string>>();
                effect = ModContent.GetContent<ModSceneEffect>().SingleOrDefault(m => m.GetType() == scene);
                Check(Enumerable.Range(0, 3).All(i => track(i) == paths[i]) &&
                    new[]{ int.MinValue, -1, 3, int.MaxValue }.All(i => track(i) == null),
                    "three named biome themes and neutral invalid layers");
                object listener = typeof(Player).GetMethods().Single(m => m.Name == "GetModPlayer" &&
                    m.IsGenericMethodDefinition && m.GetParameters().Length == 0).MakeGenericMethod(ears).Invoke(player, null);
                Check(listener is ModPlayer owned && owned.Player == player, "listener belongs to actual traveller");
                var accept = ears.GetMethod("Sample", Instance);
                var playing = ears.GetProperty("Playing", Instance).GetMethod;
                sample = accept.CreateDelegate<Action<int>>(listener);
                now = playing.CreateDelegate<Func<int>>(listener);
                Check(now() == -1, "fresh traveller has no inherited track");
                // This is only a synthetic decision-boundary check on a detached
                // listener. None of these calls touches the traveller's listener.
                var other = (ModPlayer)Activator.CreateInstance(ears);
                Action<int> feed = accept.CreateDelegate<Action<int>>(other);
                Func<int> chosen = playing.CreateDelegate<Func<int>>(other);
                void Take(int band, int n, int wanted)
                {
                    for (int i = 0; i < n; i++)
                    {
                        feed(band);
                        Check(chosen() == wanted && now() == -1,
                            $"isolated theme decision: band={band} sample={i+1} wanted={wanted} got={chosen()}");
                    }
                }
                Take(0, 3, -1); Take(0, 1, 0);
                Take(1, 89, 0); Take(0, 1, 0); Take(1, 89, 0); Take(1, 1, 1);
                // A 69-tick dip into a whale corridor occurred twice on
                // the instrumented spring run. It must not steal the tune.
                Take(2, 23, 1); Take(1, 1, 1);
                Take(0, 80, 1); Take(1, 1, 1); // 240-tick side corridor
                Take(2, 89, 1); Take(2, 1, 2);
                Take(-1, 9, 2); Take(2, 1, 2); Take(9, 9, 2); Take(-1, 1, -1);
                foreach (Action rewind in new Action[]{ other.OnEnterWorld, other.UpdateDead, other.PlayerDisconnect })
                {
                    Take(1, 3, -1); Take(1, 1, 1); Take(2, 89, 1);
                    rewind();
                    Check(chosen() == -1 && now() == -1, "world/death/disconnect resets own listener only");
                    Take(2, 3, -1); Take(-1, 1, -1);
                }
                if (withLamp)
                {
                    Type signs = ProgramType("FieldTales") ?? throw new TypeLoadException("FieldTales");
                    lamp = signs.GetMethod("Bearing", LocalStatic).CreateDelegate<Wayfinder>();
                    LoadChart();
                }
                CheckMuted();
                run.Write($"TREK-REEF-SCORE-START t={run.tick} sceneLoaded={effect!=null} lamp={withLamp} " +
                    "isolatedDecision=true every=3 dwell=4/90/10 reset=world/death/disconnect audio=false");
            }

            void CheckMuted()
            {
                Check(T.dedServ && T.netMode == NetmodeID.Server &&
                    (effect == null || !effect.IsSceneEffectActive(player) && effect.Music == -1),
                    "a dedicated observer never enters the audio scene");
            }

            public void Hear(int tick)
            {
                Check(++pulses == tick && T.GameUpdateCount == (uint)tick && now() == expected,
                    "one local decision clock per real update, without server double-sampling");
                if (tick % 3 != 0) return;
                var clock = themeCost.Start();
                int band = sea.Zone(player.Center);
                sample(band);
                themeCost.Stop(clock);
                SideEntry(band, tick);
                Check(band >= -1 && band <= 2, "unexpected biome zone");
                reads++;
                // Run-length encoding of the actual input stream: a reader
                // can reconstruct all samples, including rejected crossings,
                // without access to the selector or a second game process.
                if (band != lastBand)
                {
                    bands++;
                    run.Write($"TREK-REEF-BAND t={tick} zone={band} at={player.Center/16}");
                }
                streak = band == lastBand ? streak + 1 : 1;
                lastBand = band;
                int previous = expected;
                int limit = band == -1 ? 10 : previous == -1 ? 4 : 90;
                if (previous != band && streak >= limit) expected = band;
                int actual = now();
                Check(actual == expected && track(actual) == (expected < 0 ? null : paths[expected]),
                    $"live theme lag at {tick}: zone={band}, dwell={streak}, expected={expected}, got={actual}");
                if (actual != previous)
                {
                    changes++;
                    if (actual >= 0) played |= 1 << actual;
                    run.Write($"TREK-REEF-SCORE t={tick} was={previous} band={band} held={streak} playing={actual} " +
                        $"track={track(actual) ?? "none"} at={player.Center / 16}");
                }
                if (lamp != null && tick % 18 == 0)
                    InspectLamp(band, false, "path");
            }

            public void PointAt(string label)
            {
                int band = sea.Zone(player.Center);
                CheckMuted();
                if (lamp != null) InspectLamp(band, true, label);
                if (label == "crown") crownSeen = true;
                locates++;
                run.Write($"TREK-REEF-LISTEN label={label} t={run.tick} band={band} playing={now()} at={player.Center / 16}");
            }

            bool crownSeen;
            public void BeforeCut(int col, int row)
            {
                if (!crownSeen && sea.Cap != sea.Mouth && sea.Cap.X == col && row == sea.Cap.Y + 1)
                    PointAt("crown");
            }

            public void End(bool bed)
            {
                CheckMuted();
                Check(reads == run.tick / 3 && pulses == run.tick && played == 7 && changes >= 3 &&
                    now() == expected && locates >= 8, "all themes must actually enter on one route");
                if (lamp != null)
                    Check(bearings >= reads / 6 && (sea.Present ? lampMask != 0 : lampMask == 0),
                        "no hidden fallback to a missing lamp observer");
                FlushSide();
                themeCost.Finish(run, "zone+sample", reads);
                if (lamp != null)
                {
                    lampCost.Finish(run, "bearing", bearings);
                    ConfirmBearings(bed);
                }
                run.Write($"TREK-REEF-SCORE-END t={run.tick} reads={reads} bands={bands} changes={changes} played={played} " +
                    $"points={locates} bearingReads={bearings} kinds={lampMask} playing={now()} beds={bed} audio=false");
            }
        }
    }
}
