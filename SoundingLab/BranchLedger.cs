using System;
using System.IO;
using System.Linq;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using T = Terraria.Main;
using Terraria.ModLoader.IO;
using Aftertides;

namespace SoundingLab;

public sealed partial class Probe
{
    // Only round-trip an IN-MEMORY snapshot of the two real world systems.
    // No live data is reloaded, no file is created and no world is modified.
    void PortLedger(uint passport, int[] ranks, int[] times)
    {
        Check(!(bool)GetPass("Running") && passport == Landfall.Passport, "settled passport");
        var crossing = new TagCompound();
        var travel = new TagCompound();
        ModContent.GetInstance<Crossing>().SaveWorldData(crossing);
        ModContent.GetInstance<Landfall>().SaveWorldData(travel);
        using var stream = new MemoryStream();
        TagIO.ToStream(new TagCompound { ["crossing"] = crossing, ["travel"] = travel }, stream, true);
        stream.Position = 0;
        var decoded = TagIO.FromStream(stream, true);
        var log = decoded.GetCompound("crossing");
        var rows = log.GetList<TagCompound>("passages.v1");
        var tides = (Array)ProgramType("Atlas").GetField("Data", LocalStatic).GetValue(null);
        Check((uint)decoded.GetCompound("travel").GetInt("landfalls.1") == passport &&
            rows.Count == Landfall.Stamps && rows.Count == Crossing.Completed &&
            rows.Select(row => row.GetString("key")).Distinct().Count() == rows.Count, "exactly one serialized voyage per port");
        for (int i = 0; i < 20; i++)
        {
            string key = (string)ReadMark(tides.GetValue(i), "Key");
            var entry = rows.SingleOrDefault(row => row.GetString("key") == key);
            if ((passport & (1u << i)) == 0)
            {
                Check(entry == null && ranks[i] == 0 && times[i] == 0, "no unearned row at " + key);
                continue;
            }
            Check(entry != null && entry.GetInt("medal") == ranks[i] && entry.GetInt("count") == 1 &&
                entry.GetInt("fastest") == times[i] && times[i] > 0, "preserved first voyage at " + key);
        }
        int Choice(int i, string member, string field, int max)
        {
            if ((passport & (1u << i)) == 0)
            {
                Check(!log.ContainsKey(field), "absent result stays absent: " + field);
                return -1;
            }
            int wanted = Convert.ToInt32(GetPass(member));
            Check(wanted >= 0 && wanted <= max && log.ContainsKey(field) &&
                Convert.ToInt32(log[field]) == wanted, "physical choice serialized: " + field);
            return wanted;
        }
        int roots = Choice(7, "Grove", "orchard", 4);
        int wax = Choice(19, "Letter", "letter", 1);
        // Verify actual outgoing world snapshots independently. This does
        // not invoke a receiver on the live server or imply multiplayer I/O.
        using var wire = new MemoryStream();
        using var writer = new BinaryWriter(wire);
        ModContent.GetInstance<Landfall>().NetSend(writer);
        ModContent.GetInstance<Crossing>().NetSend(writer);
        writer.Flush();
        wire.Position = 0;
        using var reader = new BinaryReader(wire);
        Check(reader.ReadUInt32() == passport, "outgoing world passport");
        var survey = (ushort[])typeof(Landfall).GetField("Survey", LocalStatic).GetValue(null);
        Check(survey.Length == Landfall.Samples, "declared survey length");
        for (int sample = 0; sample < Landfall.Samples; sample++)
            Check(reader.ReadUInt16() == survey[sample], "outgoing surface profile");
        for (int i = 0; i < 20; i++)
        {
            Check(reader.ReadByte() == ranks[i] && reader.ReadUInt16() == times[i] &&
                reader.ReadUInt16() == (ranks[i] > 0 ? 1 : 0), "outgoing passage record " + (i + 1));
        }
        Check(reader.ReadSByte() == roots, "outgoing grove, including zero and no garden");
        Check(reader.ReadSByte() == wax && reader.ReadSByte() == -1 && wire.Position == wire.Length,
            "outgoing delivery, including self or no letter, and a closed voyage");
        Write($"TREK-SNAPSHOT outgoingBytes={wire.Length} passport=0x{passport:X5} rankRows=20 warm={roots} wax={wax}");
        Write($"TREK-RECORDS mask=0x{passport:X5} rows={rows.Count} warm={roots} wax={wax} compressedBytes={stream.Length} RAM tag round-trip only");
    }
    sealed partial class Trek
    {
        // Ask the same visibility gates used by DrawWaters. This checks
        // the presence and location of a return scene, not how it looks.
        void Keepsake(int i, bool expected, bool revisit = false)
        {
            Vector2 camera = actor.Center - new Vector2(W, H) / 2;
            bool Visible(Vector2 view, out Vector2 anchor)
            {
                object[] args = i == 7
                    ? new object[] { view, Vector2.Zero }
                    : new object[] { i, view, Vector2.Zero };
                bool visible = (bool)C(i == 7 ? "VisibleGarden" : "VisibleKeepsake", args);
                anchor = (Vector2)args[^1];
                return visible;
            }
            Check(Landfall.At(i, actor.Center) && Visible(camera, out var at) == expected &&
                (!expected || Vector2.DistanceSquared(Site(i), at) < .01f) &&
                !Visible(camera - new Vector2(4700, 0), out _), "persistent site visibility and culling #" + (i + 1));
            Write($"TREK-RETURN #{i + 1:00} visible={expected} revisit={revisit} actualSite={Site(i) / 16}");
        }

        // Continue as the last real pilot, with #20's existing inventory.
        // Exercise one full circuit through the chart, not 380 teleports.
        // #02 and #16 are distinct passages at the SAME physical landing.
        public void RoundTrip()
        {
            const uint full = 0xfffffu;
            Check(Landfall.Passport == full && Landfall.At(19, actor.Center) && Crossing.Completed == 20,
                "full earned passport required for return circuit");
            int letters = Count(Heritage.Seal(19));
            int warm = Convert.ToInt32(GetPass("Grove")), wax = Convert.ToInt32(GetPass("Letter"));
            int owner = T.myPlayer, net = T.netMode, eligible = 0, here = 0;
            var sites = Enumerable.Range(0, 20).Select(Site).ToArray();
            Check(sites[1] == sites[15] && sites.Distinct().Count() == 19, "one shared pier on the fixture");
            for (int destination = 0; destination < 20; destination++)
            {
                int source = (destination + 19) % 20;
                Check(Landfall.At(source, actor.Center) && Landfall.Berth(actor), "stand on the earned departure pier");
                for (int j = 0; j < 20; j++)
                {
                    bool away = sites[j] != sites[source];
                    Check(Landfall.CanFerry(actor, j) == away, $"return eligibility {source + 1} -> {j + 1}");
                    if (away)
                        eligible++;
                    else
                        here++;
                }
                SailTo(destination);
                if (destination is 7 or 9 or 19)
                    Keepsake(destination, true, true);
                Check((T.myPlayer, T.netMode) == (owner, net) && Landfall.At(destination, actor.Center) &&
                    Landfall.Passport == full && Count(Heritage.Seal(19)) == letters &&
                    Convert.ToInt32(GetPass("Grove")) == warm && Convert.ToInt32(GetPass("Letter")) == wax,
                    "ferry never consumes the warrant, resets a choice, or creates a second award");
            }
            Check(eligible == 378 && here == 22 && Landfall.At(19, actor.Center), "closed circuit with one shared pier");
            Write($"TREK-CIRCUIT physical=19 entries=20 departures=20 eligible={eligible} samePier={here} warm={warm} wax={wax}");
        }
    }
}
