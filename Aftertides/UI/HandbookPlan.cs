using System;
using Terraria;

namespace Aftertides;

// A reading aid, not another progression system. No flags, grants, new summon
// gates or kill order overrides. The two course cards just turn Atlas pages.
internal enum BearingKind { Tide, Late, Silver, Home, Gold, Letter, Encore, Duet, Reef, Album }
internal readonly record struct Bearing(BearingKind Kind, int At);
internal readonly record struct Fork(Bearing First, Bearing Other, int Entry, bool Twin, bool Bypass);

internal static partial class Atlas
{
    internal static int PairsForPassage => HarbourPairs();
    internal static int GoldForPassage => GoldBound();

    // Prefer a playable reply over waiting out a whole day. An existing paired
    // letter is worth more than a second unpaired letter at another station.
    internal static int ReplyPort()
    {
        int phase = Main.dayTime ? 0 : 1;
        int best = -1, score = -1;
        for (int n = 0; n < 4; n++)
        {
            int tune = 2 * n + phase;
            bool now = !IsletPost.Has(tune), opposite = IsletPost.Has(tune ^ 1);
            if (!now && opposite) continue;
            int value = (now ? 4 : 0) + (IsletPost.Origin(n) != default ? 2 : 0) + (opposite ? 1 : 0);
            if (value > score) { score = value; best = n; }
        }
        return best switch { 0 => 2, 1 => 1, 2 => 11, _ => 12 };
    }

    // Prefer sailed routes: once you know a crossing you can immediately choose
    // Gale. The current entry is a good first passage if no other one is known.
    static int GoldTrial(int page)
    {
        if (!Signed(15)) return 15;
        if (page < 18 && Signed(page) && Crossing.Stars(page) != 3) return page;
        int best = -1;
        for (int i = 0; i < 18; i++)
        {
            if (!Signed(i) || Crossing.Stars(i) == 3) continue;
            if (best < 0 || Soundings.At(i).Seconds < Soundings.At(best).Seconds) best = i;
        }
        if (best >= 0) return best;
        for (int i = 0; i < 18; i++) if (Voyage.Cleared(i) && !Signed(i)) return i;
        return 15;
    }

    static Bearing Diversion(int fork, int page)
    {
        if (Alternate(fork)) return new(BearingKind.Tide, fork);
        if (fork == 8) return new(BearingKind.Silver, !Signed(5) ? 5 : Voyage.Cleared(6) ? 6 : 7);
        if (fork == 13) return new(BearingKind.Home, ReplyPort());
        return new(BearingKind.Gold, GoldTrial(page));
    }

    static Bearing Unfinished(int page, int ignore = -1)
    {
        int At(int n) => (n + page) % Count;
        for (int j = 1; j <= Count; j++)
        {
            int i = At(j);
            if (i != ignore && Voyage.Cleared(i) && !ShoreBook.Done(i))
                return new(BearingKind.Letter, i);
        }
        for (int j = 1; j <= Count; j++)
        {
            int i = At(j);
            if (i != ignore && Voyage.Cleared(i) && Crossing.Stars(i) == 0)
                return new(BearingKind.Encore, i);
        }
        for (int j = 1; j <= Count; j++)
        {
            int i = At(j);
            if (i != ignore && Voyage.Cleared(i) && !ReefLedger.InTune(i))
                return new(BearingKind.Duet, i);
        }
        for (int j = 1; j <= Count; j++)
        {
            int i = At(j);
            if (i != ignore && Voyage.Cleared(i) && Crossing.Stars(i) < 3)
                return new(BearingKind.Encore, i);
        }
        return new(BearingKind.Album, page);
    }

    // A detour leaves an honestly blank portrait. While the following volume
    // is blocked by an original Terraria milestone, don't imply the blank must
    // be filled to proceed. Offer it separately, as a voluntary late call.
    internal static Fork Bearings(int page, int school)
    {
        Bearing TideAt(int index) => new(BearingKind.Tide, index);
        Bearing reef = new(BearingKind.Reef, page);
        int skipped = -1;
        for (int start = 0; start < Count; start += 5)
        {
            int left = start + 1, right = start + 2, join = start + 3;
            bool a = Voyage.Cleared(left), b = Voyage.Cleared(right);
            Bearing Optional() => skipped >= 0 ? new(BearingKind.Late, skipped) : reef;
            if (!Voyage.Cleared(start)) return new(TideAt(start), Optional(), start, false, false);
            if (!Voyage.Cleared(join))
            {
                if (!a && !b)
                {
                    // Changing schools highlights the matching guaranteed drop;
                    // both remain selectable. Never imply the other is forbidden.
                    bool preferRight = !WakeBook.Valid(right * 4 + school) || start == 10 && school == 2;
                    return new(TideAt(preferRight ? right : left), TideAt(preferRight ? left : right), start, true, false);
                }
                if (!a || !b)
                {
                    var normal = TideAt(!a ? left : right);
                    if (start == 0) return new(normal, Optional(), start, false, false);
                    var side = Diversion(join, page);
                    return side.Kind == BearingKind.Tide
                        ? new(side, normal, start, false, true)
                        : new(normal, side, start, false, true);
                }
                return new(TideAt(join), Optional(), start, false, false);
            }
            if (!a || !b) skipped = !a ? left : right;
            if (!Voyage.Cleared(start + 4))
                return new(TideAt(start + 4), Optional(), start, false, false);
        }
        if (skipped >= 0)
        {
            for (int k = 0; k < Count; k++)
                if (k != skipped && !Voyage.Cleared(k)) return new(new(BearingKind.Late, skipped), new(BearingKind.Late, k), -1, false, false);
            return new(new(BearingKind.Late, skipped), Unfinished(page, skipped), -1, false, false);
        }
        var first = Unfinished(page);
        var second = Unfinished(page, first.At);
        return new(first, second.Kind == BearingKind.Album ? reef : second, -1, false, false);
    }
}
