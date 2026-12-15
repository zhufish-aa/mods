using System;
using System.IO;
using System.Linq;

namespace SoundingLab;

public sealed partial class Probe
{
    sealed partial class Trek
    {
        sealed partial class WireWatch
        {
            // Negative tests for our OWN, already-serialized standalone report.
            // Entirely in memory; no remote connection, packet transport or
            // game-world load. Start from a known good live client every time.
            void RejectDamaged(byte[] original, byte[] full, byte[] delta)
            {
                int header = index == 19 ? 24 : 23;
                Check(full.Length == header + 40 && delta.Length == header &&
                    full[header - 1] == 1 && delta[header - 1] == 0, "known full and delta framing");
                void Try(string name, byte[] sample)
                {
                    cases++;
                    string result = null;
                    try
                    {
                        Report(sample);
                        if (!original.SequenceEqual(World()))
                            result = "state";
                    }
                    catch (Exception ex) when (ex is IOException or FormatException or ArgumentException or OverflowException)
                    {
                        result = ex.GetType().Name;
                    }
                    if (result == null)
                    {
                        rejected++;
                        return;
                    }
                    trek.ContractFailures.Add($"{name}:{result}");
                    // Start the next check from a clean, real snapshot. Never
                    // copy a damaged client value to the author or another test.
                    ClearReceiver();
                    JipRead(original, system.NetReceive, "recover from " + name);
                    Check(original.SequenceEqual(World()), "fresh snapshot after " + name);
                }

                for (int n = 0; n < full.Length; n++)
                    Try("short-full-" + n, full[..n]);
                for (int n = 0; n < delta.Length; n++)
                    Try("short-delta-" + n, delta[..n]);

                // The field locations below describe our private test contract.
                // Each invalid full header is paired with changed coordinates;
                // rejecting only the header while applying the geometry fails.
                const int epoch = 1, captain = 3, age = 6, step = 8, stock = 13, other = 17, recipient = 22;
                byte[] Alter(int location, Action<BinaryWriter> put, bool shift = false)
                {
                    var copy = full.ToArray();
                    using var stream = new MemoryStream(copy);
                    using var writer = new BinaryWriter(stream);
                    if (shift)
                    {
                        stream.Position = header;
                        writer.Write(BitConverter.ToSingle(full, header) + 16f);
                    }
                    stream.Position = location;
                    put(writer);
                    return copy;
                }

                Try("unknown-route", new byte[] { 20 });
                Try("captain-and-quays", Alter(captain, w => w.Write(byte.MaxValue), true));
                Try("step-and-quays", Alter(step, w => w.Write((byte)stages), true));
                Try("invalid-age", Alter(age, w => w.Write(ushort.MaxValue)));
                Try("nonfinite-pier", Alter(header, w => w.Write(float.NaN)));
                Try("outside-world", Alter(header, w => w.Write(-16f)));
                Try("unknown-session", Alter(epoch, w => w.Write((ushort)0)));
                Try("extra-byte", Alter(age, w => w.Write((ushort)(ActiveStat("Age") + 1))).Append((byte)0).ToArray());
                var unrelatedDelta = delta.ToArray();
                unrelatedDelta[epoch] ^= 1;
                Try("other-session-delta", unrelatedDelta);
                Try("older-delta", openingDelta);
                Try("older-full", opening);
                if (index == 0)
                    Try("excess-rescues", Alter(stock, w => w.Write((short)4)));
                if (index == 7)
                    Try("excess-roots", Alter(other, w => w.Write((short)5)));
                if (index == 9)
                {
                    Try("unknown-lit-vane", Alter(stock, w => w.Write((short)8)));
                    Try("wrong-vane-goal", Alter(other, w => w.Write((short)7)));
                }
                if (index == 19)
                {
                    Try("invalid-wax-and-quays", Alter(recipient, w => w.Write((sbyte)2), true));
                    Try("missing-wax", Alter(recipient, w => w.Write((sbyte)-1)));
                }
                trek.Write($"TREK-CONTRACT #{index + 1:00} refused={rejected}/{cases} " +
                    $"short={full.Length + delta.Length} issues=[{string.Join(",", trek.ContractFailures)}]");
            }
        }
    }
}
