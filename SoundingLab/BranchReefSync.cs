using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Terraria.ID;
using Terraria.ModLoader.IO;
using T = Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // No sockets, game saves, player files or transport injection. This fixture
    // calls only the new world system's reader using private MemoryStreams.
    void ReefSync()
    {
        var map = new DeepMap();
        Check(ReefFixtureReady() &&
            T.netMode == NetmodeID.Server && T.myPlayer == 255 && map.Present && !map.Up && !map.Song,
            "pristine ecological survey required");
        var system = map.System;
        byte[] Snapshot() => JipBytes(system.NetSend);
        var original = Snapshot();
        const string key = "downsea.v1";
        Check(original.Length >= 39 && original[0] == 1 && original[33] == 0 && original[34] == 0,
            "v1 header and unearned ecology");
        var tag = new TagCompound();
        system.SaveWorldData(tag);
        Check(tag.GetByteArray(key).SequenceEqual(original), "save/network survey parity");
        using var disk = new MemoryStream();
        TagIO.ToStream(tag, disk, true);
        disk.Position = 0;
        var saved = TagIO.FromStream(disk, true);

        // Darkness, upwelling and final song are protocol fixtures, not
        // simulated player achievements. A distinct last-good state prevents
        // 'ignored or decoded the original bytes' from accidentally passing.
        byte[] Stage(byte up, byte song)
        {
            var bytes = (byte[])original.Clone();
            bytes[33] = up;
            bytes[34] = song;
            return bytes;
        }
        var lit = Stage(1, 1);
        byte[] empty = { 0 };
        void Replay(byte[] bytes, string label)
        {
            JipRead(bytes, system.NetReceive, label);
            Check(Snapshot().SequenceEqual(bytes), "valid replay " + label);
        }

        int broken = 0, network = 0, local = 0, samples = 0, badTypes = 0;
        var examples = new List<string>();
        void Reject(string label, byte[] bytes)
        {
            samples++;
            void Failed(string phase, string error)
            {
                broken++;
                if (examples.Count < 8) examples.Add(label + ":" + phase + ":" + error);
            }
            try
            {
                using var stream = new MemoryStream(bytes, false);
                using var reader = new BinaryReader(stream);
                system.NetReceive(reader);
                if (!lit.SequenceEqual(Snapshot()))
                    Failed("receive", "last-good state lost");
                else
                    network++;
            }
            catch (Exception e)
            {
                Failed("receive", e.GetType().Name);
            }
            // Never let a failed receive pre-clear the subsequent tag test.
            Replay(lit, "reset synthetic load");
            try
            {
                system.LoadWorldData(new TagCompound { [key] = bytes });
                if (!Snapshot().SequenceEqual(empty) || map.Present || map.Up || map.Song)
                    Failed("load", "untrusted state retained");
                else
                    local++;
            }
            catch (Exception e)
            {
                Failed("load", e.GetType().Name);
            }
            Replay(lit, "reset synthetic receiver");
        }

        int oldNet = T.netMode, oldOwner = T.myPlayer;
        try
        {
            T.netMode = NetmodeID.MultiplayerClient;
            T.myPlayer = 0;
            system.ClearWorld();
            Check(!map.Present && Snapshot().SequenceEqual(empty), "cold synthetic receiver");
            Replay(original, "first load");
            Replay(original, "duplicate");
            Replay(Stage(1, 0), "upwelling only");
            Check(map.Up && !map.Song, "first earned stage");
            Replay(lit, "upwelling and chorus");
            Check(map.Up && map.Song, "second earned stage");
            Replay(empty, "legacy connection");
            Check(!map.Present && !map.Up && !map.Song && !map.Guide(actor, out _), "no stale survey in old world");
            system.LoadWorldData(saved);
            Check(Snapshot().SequenceEqual(original), "TagIO fresh-world round trip");
            system.LoadWorldData(new TagCompound());
            Check(Snapshot().SequenceEqual(empty), "legacy tag has no residue");
            Replay(lit, "established receiver");

            for (int cut = 0; cut < original.Length; cut++)
                Reject("prefix-" + cut, original.AsSpan(0, cut).ToArray());
            Reject("chorus-before-upwelling", Stage(0, 1));
            Reject("up-2", Stage(2, 0));
            Reject("chorus-2", Stage(1, 2));
            var invalidFlag = (byte[])original.Clone();
            invalidFlag[0] = 2;
            Reject("present-2", invalidFlag);
            void BadWord(int offset, string label)
            {
                var bytes = (byte[])original.Clone();
                bytes[offset] = bytes[offset + 1] = 0;
                Reject(label, bytes);
            }
            // Rectangles and anchors must be wholly in-world. Zeroing a
            // coordinate or a dimension is always invalid for this schema.
            for (int i = 1; i < 33; i += 2)
                BadWord(i, "header-word-" + i);
            int cursor = 35;
            var starts = new int[4];
            var counts = new List<int>();
            for (int track = 0; track < 4; track++)
            {
                int width = track == 3 ? 8 : 4;
                int count = original[cursor++];
                starts[track] = cursor;
                counts.Add(count);
                for (int i = 0; i < count; i++)
                {
                    for (int j = 0; j < width; j += 2)
                        BadWord(cursor + j, $"track-{track}-{i}-{j}");
                    cursor += width;
                }
            }
            Check(cursor == original.Length, "survey v1 layout: no unread data");
            // All these coordinates remain in bounds. Reject contradictory
            // anchors, not merely out-of-map coordinates and short frames.
            int structuralStart = samples;
            int U16(int p) => original[p] | (original[p + 1] << 8);
            void Shift(int at, int value, string why)
            {
                byte[] bytes = (byte[])original.Clone();
                bytes[at] = (byte)(value & 255);
                bytes[at + 1] = checked((byte)(value >> 8));
                Reject(why, bytes);
            }
            int rib = starts[2];
            Check(counts[0] >= 1 && counts[1] >= 1 && counts[2] >= 3 &&
                U16(starts[0]) == U16(17) && U16(starts[0] + 2) == U16(19) &&
                U16(starts[1]) == U16(25) + 11 && U16(starts[1] + 2) == U16(27),
                "first landmark and first air pocket on the generated fixture");
            int floor = U16(11) + U16(15) - 1;
            Check(U16(rib) == U16(29) && U16(rib + 2) == U16(31) &&
                U16(rib) < U16(rib + 4) && U16(rib + 4) < U16(rib + 8) &&
                U16(rib + 2) == floor && U16(rib + 6) == floor && U16(rib + 10) == floor,
                "three distinct ordered ribs across the whale room floor");
            Shift(starts[0], U16(17) + 1, "moved-first-pod-x");
            Shift(starts[0] + 2, U16(19) + 1, "moved-first-pod-y");
            Shift(starts[1], U16(25) + 10, "moved-main-vent-x");
            Shift(starts[1] + 2, U16(27) + 1, "moved-main-vent-y");
            Shift(rib, U16(rib) + 1, "detached-first-note");
            Shift(rib + 4, U16(rib), "same-note-one-two");
            Shift(rib + 8, U16(rib + 4), "same-note-two-three");
            Shift(rib + 4, U16(rib + 8) + 1, "reversed-final-pair");
            Shift(rib + 6, floor - 1, "second-note-above-floor");
            Shift(rib + 10, floor - 1, "third-note-above-floor");
            Shift(rib + 8, U16(9) + U16(13), "last-note-beyond-whale");

            // In-bounds well mutations must not turn a bad cap into a
            // different guide target or replace a valid current survey.
            int firstWell = starts[3];
            int nWells = counts[3];
            Check(nWells > 0, "at least one native climbing well");
            bool crown = U16(firstWell + 4) == 5;
            int firstVine = firstWell + (crown ? 8 : 0);
            int natural = nWells - (crown ? 1 : 0);
            Check(natural is >= 1 and <= 48, "native count of current ridges");
            var seen = new HashSet<(int, int, int)>();
            int tall = -1;
            for (int n = 0; n < natural; n++)
            {
                int offset = firstVine + n * 8;
                int high = U16(offset + 6);
                Check(U16(offset + 4) == 3 && high >= 19 && (high - 3) % 8 == 0 &&
                    seen.Add((U16(offset), U16(offset + 2), high)), "well dimensions and uniqueness");
                if (high >= 27) tall = offset;
            }
            if (crown)
                Check(U16(firstWell) + 2 == U16(17) && U16(firstWell + 2) < U16(19) &&
                    U16(firstWell + 2) + U16(firstWell + 6) == U16(19) + 1,
                    "crown must remain directly above the registered mouth");

            // Rewrite the count and actual tail together, not a dangling
            // prefix of a packet; each case is a complete standalone frame.
            byte[] ResizeWells(int count)
            {
                var frame = new byte[firstWell + 8 * count];
                Array.Copy(original, frame, Math.Min(original.Length, frame.Length));
                frame[firstWell - 1] = checked((byte)count);
                return frame;
            }
            void Put(byte[] frame, int offset, int value)
            {
                frame[offset] = (byte)(value & 255);
                frame[offset + 1] = checked((byte)(value >> 8));
            }
            int ordinaryBefore = samples;
            Shift(firstVine + 4, 2, "well-too-narrow");
            Shift(firstVine + 6, 11, "well-too-shallow");
            if (tall >= 0) Shift(tall + 6, U16(tall + 6) - 1, "well-off-rhythm");
            var duplicate = ResizeWells(natural >= 2 ? nWells : nWells + 1);
            Array.Copy(original, firstVine, duplicate, firstVine + 8, 8);
            Reject("duplicate-current", duplicate);
            Reject("no-current", ResizeWells(crown ? 1 : 0));

            // Test the protocol limit independently of duplicate detection.
            // None of these synthetic entries is applied to the live world.
            var tooMany = ResizeWells(49);
            int xmin = U16(1), ymin = U16(3), extentWidth = U16(5), extentHeight = U16(7);
            Check(extentWidth >= 51 && extentHeight >= 19, "room for 49 distinct corrupt fields");
            for (int i = 0; i < 49; i++)
            {
                int pos = firstWell + i * 8;
                Put(tooMany, pos, xmin + i * Math.Min(4, (extentWidth - 3) / 48));
                Put(tooMany, pos + 2, ymin);
                Put(tooMany, pos + 4, 3);
                Put(tooMany, pos + 6, 19);
            }
            Reject("49-distinct-currents", tooMany);
            int commonCases = samples - ordinaryBefore, crownBefore = samples;
            if (crown)
            {
                int shifted = U16(firstWell) + 6 <= xmin + extentWidth ? 1 : -1;
                Shift(firstWell, U16(firstWell) + shifted, "crown-off-axis");
                Shift(firstWell + 4, 4, "crown-width");
                Shift(firstWell + 6, U16(firstWell + 6) - 1, "crown-short-of-mouth");
                var late = ResizeWells(nWells);
                Array.Copy(original, firstWell, late, firstVine, 8);
                Array.Copy(original, firstVine, late, firstWell, 8);
                Reject("late-registration", late);
                var flat = ResizeWells(nWells);
                Put(flat, firstWell + 2, U16(19));
                Put(flat, firstWell + 6, 1);
                Reject("crown-has-no-shaft", flat);
            }
            int capCases = samples - crownBefore;
            Check(commonCases >= 5 && capCases == (crown ? 5 : 0), "all shaft mutations attempted");
            Write($"TREK-REEF-COLUMNS natural={natural} crown={crown} malformed={commonCases} malformedCap={capCases}");

            // A save owns its complete byte array. NetReceive, in contrast,
            // must consume exactly one survey without swallowing its neighbour.
            using (var stream = new MemoryStream(original.Concat(new byte[] { 0xc7, 0x35 }).ToArray(), false))
            using (var reader = new BinaryReader(stream))
            {
                system.NetReceive(reader);
                Check(stream.Position == original.Length && Snapshot().SequenceEqual(original) &&
                    reader.ReadByte() == 0xc7 && reader.ReadByte() == 0x35, "next framed data preserved");
            }
            void WrongTag(object value, string label)
            {
                Replay(lit, "last-good before malformed disk tag");
                try
                {
                    system.LoadWorldData(new TagCompound { [key] = value });
                    if (Snapshot().SequenceEqual(empty) && !map.Present && !map.Up && !map.Song)
                    {
                        badTypes++;
                        return;
                    }
                    broken++;
                    if (examples.Count < 8) examples.Add(label + ":bad tag retained");
                }
                catch (Exception e)
                {
                    broken++;
                    if (examples.Count < 8) examples.Add(label + ":" + e.GetType().Name);
                }
            }
            WrongTag("invalid", "text");
            WrongTag(7, "scalar");
            WrongTag(new TagCompound(), "nested");
            WrongTag(original.Concat(new byte[] { 0 }).ToArray(), "standalone trailing byte");
            WrongTag(new byte[] { 0, 1 }, "legacy trailing byte");
            Write($"TREK-REEF-SCHEMA inBoundsContradictions={samples - structuralStart} badDiskValuesCleared={badTypes}/5 followingBytesRetained=2");
            Write($"TREK-REEF-SYNC bytes={original.Length} counts={string.Join("/", counts)} " +
                $"cutPoints={original.Length} cases={samples} netPreserved={network} damagedTagsCleared={local} failures={broken}");
        }
        finally
        {
            try
            {
                system.LoadWorldData(saved);
            }
            finally
            {
                T.netMode = oldNet;
                T.myPlayer = oldOwner;
            }
            Check(Snapshot().SequenceEqual(original) && T.netMode == NetmodeID.Server && actor == T.player[0],
                "authority restored after receiver tests");
        }
        Check(broken == 0 && network == samples && local == samples && badTypes == 5, "reef receiver: " + string.Join("; ", examples));
        Write($"TREK-REEF-SYNC-PASS invalidReads={samples * 2 + badTypes} authorityRestored=true sockets=0 diskWrites=0");
    }
}
