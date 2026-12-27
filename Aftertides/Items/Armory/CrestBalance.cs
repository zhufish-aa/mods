// Visual and audio mixing for groups of identical familiars. Presentation
// only. No projectile scans, slot reservations, networking or changes to AI.
using System;
using Terraria;

namespace Aftertides;

public sealed partial class WakeGrip
{
    // The fourth weapon of each family is a summon. No mutable state is
    // shared between owners, unlike a global per-sound cooldown.
    readonly int[] crestCounts = new int[21];
    readonly (int source, ulong until)[] crestVoices = new (int, ulong)[42];
    ulong crestTick;

    internal float CrestWeight(int slot)
    {
        if (crestTick != Main.GameUpdateCount) {
            Array.Clear(crestCounts);
            crestTick = Main.GameUpdateCount;
        }
        return crestCounts[slot / 4]++ switch {
            0 => 1, 1 => .61f, 2 => .42f, 3 => .32f, _ => .21f
        };
    }

    // A dry attack and a hit can sound on the same tick. Closely spaced
    // copies from other members are merged into the first onset. A single
    // familiar playing a deliberate double strike keeps both beats.
    internal bool CrestVoice(int slot, int source, bool hit)
    {
        ref var lane = ref crestVoices[(slot / 4) * 2 + (hit ? 1 : 0)];
        ulong now = Main.GameUpdateCount;
        ulong gap = hit ? 8u : 10u;
        if (lane.source != source && now < lane.until && lane.until - now <= gap) return false;
        lane = (source, now + gap);
        return true;
    }
}
