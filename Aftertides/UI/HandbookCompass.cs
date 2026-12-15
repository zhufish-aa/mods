using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Map;
using Terraria.ModLoader;
using Terraria.UI;

namespace Aftertides;

public sealed partial class KarstWorld
{
    // An old world can use a hand-made pond but has no chartable address.
    // Never read another player's distant, unstreamed tile sections.
    internal static bool CanFind(int part) =>
        Present && (Main.netMode == NetmodeID.MultiplayerClient || Whole(Pump(part), part));
}

public sealed partial class TideHud
{
    static int shorePin = -1;
    static bool tourStarted;
    static int posted = -1;
    internal readonly record struct Waypoint(Vector2 At, string Name, string Action, int Near = 4);
    // The well has a real dog-leg. A bearing to the final chamber would aim
    // straight through rock while on the first rope. Derive each leg from
    // this world's mirrored plan; never assume an east coast or fixed seed.
    static bool Descent(Player p, out Waypoint pin)
    {
        pin = default;
        if (!KarstWorld.Present) return false;
        Point inlet = KarstWorld.TileAt(new Point(KarstPlan.Mouth, 0));
        Point shore = KarstWorld.Entrance;
        float x = p.Center.X/16 - .5f, y = p.Center.Y/16;
        if (x < Math.Min(shore.X, inlet.X) - 3 || x > Math.Max(shore.X, inlet.X) + 3 ||
            y < shore.Y - 3 || y > inlet.Y + 26) return false;
        bool bend = Math.Abs(shore.X - inlet.X) >= 4;
        Vector2 landing = new(inlet.X*16+8, (inlet.Y-2)*16 - p.height*.5f);
        bool beside = Math.Abs(x - shore.X) < 3;
        if (y < inlet.Y - 5 && beside && !KarstWorld.Buried)
        {
            pin = new(new Vector2(shore.X*16+8, landing.Y), S("井口 · 沿吊绳下行", "Wellhead · descend the rope"),
                bend ? S("到横廊再转弯", "Turn in the gallery") : S("沿绳继续向下", "Keep going down"), 1);
            return true;
        }
        if (bend && y >= inlet.Y - 9 && y < inlet.Y && Math.Abs(x - inlet.X) > 1.5f)
        {
            string side = x < inlet.X ? S("向右", "right") : S("向左", "left");
            pin = new(landing, S($"沿横廊{side}找第二根绳", $"Turn {side} to the next rope"),
                S("抓绳向下", "Catch the rope and descend"), 1);
            return true;
        }
        if (Math.Abs(x - inlet.X) > 2 || y < inlet.Y - 9) return false;
        int end = 0;
        while (end < KarstPlan.H && KarstPlan.At(KarstPlan.Mouth, end) == ':') end++;
        if (y >= inlet.Y + end - 3 || end <= 3) return false;
        pin = new(new Vector2(inlet.X*16+8, (inlet.Y+end-1)*16-p.height*.5f),
            bend ? S("第二根绳 · 下到井室", "Second rope · enter the well") : S("顺绳下到井室", "Descend into the well"),
            S("松绳，在木台落脚", "Let go and land"), 1);
        return true;
    }
    static bool TryKarst(Player p, int i, out Waypoint pin)
    {
        pin = default;
        var dive = p.GetModPlayer<KarstDiver>();
        if (!KarstWorld.Present || dive.Stage != 0 && !dive.Natural) return false;
        if (dive.Stage == 0 && KarstWorld.CanFind(dive.Target) && Descent(p, out pin)) return true;
        if (dive.Stage == 0 && Landfall.Approach(p, i, out var entry))
        {
            if (!KarstWorld.CanFind(dive.Target)) return false;
            pin = new(entry, Landfall.EntranceLabel, S("靠近绳索，按上抓绳", "Move to the rope and press Up"));
            return true;
        }
        if (dive.Target >= 0)
        {
            if (!KarstWorld.CanFind(dive.Target)) return false;
            string action = dive.Stage == 0 ? S("右键接鱼", "Right-click for the fish") :
                dive.Stage == 2 ? S("右键换息", "Right-click to change air") : S("右键放鱼", "Right-click to release");
            pin = new(KarstWorld.Pump(dive.Target).ToVector2()*16 + new Vector2(8, -28), KarstWorld.StationName(dive.Target), action);
            return true;
        }
        float closest = float.MaxValue;
        foreach (var q in KarstPlan.Brine)
        {
            var cell = KarstWorld.TileAt(q);
            if (Main.netMode != NetmodeID.MultiplayerClient && !KarstWorld.Water(cell.X, cell.Y)) continue;
            var at = cell.ToVector2()*16 + new Vector2(8, -12);
            float d = Vector2.DistanceSquared(p.Center, at);
            if (d >= closest) continue;
            closest = d;
            pin = new(at, S("清水池", "Clear pool") + $"  {100 * dive.Soak / KarstWorld.Bath}%",
                S("双脚泡在清水里", "Dip your feet in water"), 2);
        }
        return closest < float.MaxValue;
    }
    static bool FindWay(Player p, int i, out Waypoint pin)
    {
        pin = default;
        if ((uint)i >= Atlas.Count) return false;
        int k = StopAt(i);
        switch (Landfall.Region(i))
        {
            case 0:
                return TryKarst(p, i, out pin);
            case 1:
                if (!RelayLandfall.Destination(i, out var post)) return false;
                int letter = k * 2 + (Main.dayTime ? 0 : 1);
                var hand = p.GetModPlayer<PostHand>();
                if (hand.Track >= 0 && hand.Track / 2 == k && hand.SentAge <= 0) letter = hand.Track;
                pin = new(post, IsletPost.AddressName(letter), S("右键听铃，柜台下角选引航", "Ring bells or use either counter corner"));
                return true;
            case 2:
                int next = RiverStop(p);
                if (!Main.hardMode) return false;
                for (int n = 0; n < 5; n++) if (Cloudbank.Berth(n) == default) return false;
                var d = Cloudbank.Berth(next);
                pin = new(Cloudbank.Pier(d) - new Vector2(0, 30), Cloudbank.Title(next), Cloudbank.Action(next, d));
                return true;
            default:
                if (!Strand.BothLandings(k) || Strand.Restored(i)) return false;
                var here = Strand.Position(k);
                int marks = Strand.Marks(k);
                int ledge = marks == 1 ? 1 : marks == 2 ? 0 : marks == 3 ? 2 : p.Center.X > here.X * 16 + 8 ? 1 : 0;
                var goal = here.ToVector2() + Strand.Offset(k, ledge).ToVector2();
                string name = Strand.NameFor(i) + (ledge == 0 ? S("  ·  左", "  ·  Left") :
                    ledge == 1 ? S("  ·  右", "  ·  Right") : S("  ·  中央", "  ·  Centre"));
                pin = new(goal * 16 + new Vector2(8, -p.height * .5f), name, S("松开绳索，落脚站稳", "Let go and land here"), 1);
                return true;
        }
    }
    static string Travel(Player p, Waypoint pin)
    {
        var t = (pin.At - p.Center) / 16;
        int dx = (int)MathF.Round(MathF.Abs(t.X)), dy = (int)MathF.Round(MathF.Abs(t.Y));
        if (dx <= pin.Near && dy <= pin.Near) return pin.Action;
        string x = dx == 0 ? "" : (t.X < 0 ? S("西 ", "W ") : S("东 ", "E ")) + dx;
        string y = dy == 0 ? "" : (t.Y < 0 ? S("上 ", "Up ") : S("下 ", "Down ")) + dy;
        return x + (dx != 0 && dy != 0 ? "   " : "") + y + S(" 格", " tiles");
    }
    static void PinShore(int i)
    {
        Landfall.Tracked = -1;
        tracking = false;
        shorePin = i;
        tourStarted = false;
        posted = -1;
        if (Landfall.Region(i) == 1)
        {
            int tune = 2 * StopAt(i) + (Main.dayTime ? 0 : 1);
            if (!IsletPost.Has(tune) || IsletPost.MissingParcel(tune)) posted = tune;
        }
    }
    static bool StopFollowing(Player p)
    {
        // Automatically put away a spent pointer rather than leading the
        // player back to start. Never end or reset the underlying activity.
        int area = Landfall.Region(shorePin);
        if (area == 0 || area == 2)
        {
            bool active = area == 0 ? p.GetModPlayer<KarstDiver>().Stage > 0 : p.GetModPlayer<RainJourney>().Dock >= 0;
            if (tourStarted && !active) return true;
            tourStarted = active;
        }
        else if (area == 1 && posted >= 0 && IsletPost.Has(posted) && !IsletPost.MissingParcel(posted)) return true;
        return false;
    }
    static void SideCompass(int w, int h)
    {
        var p = Main.LocalPlayer;
        if (p.dead || !p.active || Main.playerInventory || !p.HasItem(ModContent.ItemType<TideAtlas>())) return;
        if (StopFollowing(p) || !FindWay(p, shorePin, out var pin)) { shorePin = -1; return; }
        if (ShoreBook.Current >= 0) return;
        var v = pin.At - p.Center;
        bool close = MathF.Abs(v.X) <= pin.Near * 16 && MathF.Abs(v.Y) <= pin.Near * 16;
        ShowBearing(w, h, v, close, pin.Name, Travel(p, pin), Emblem(Landfall.Region(shorePin), StopAt(shorePin)));
    }
    internal static bool PinOnMap(Player p, out Waypoint target)
    {
        target = default;
        if (Crossing.Running || ShoreBook.Current >= 0 || tracking || p.dead || !p.active ||
            !p.HasItem(ModContent.ItemType<TideAtlas>())) return false;
        if (Landfall.Tracked >= 0)
            return Landfall.Region(Landfall.Tracked) == 0 && Descent(p, out target);
        return shorePin >= 0 && FindWay(p, shorePin, out target);
    }
    internal static string MapCue(Player p, Waypoint pin) => pin.Name + "\n" + Travel(p, pin);
}

public sealed class HandbookNeedle : ModMapLayer
{
    public override void Draw(ref MapOverlayDrawContext context, ref string text)
    {
        if (Main.dedServ || Main.gameMenu || Main.myPlayer >= Main.maxPlayers) return;
        var p = Main.LocalPlayer;
        if (!TideHud.PinOnMap(p, out var target)) return;
        var result = context.Draw(Ink.Art("Gear/HarmonicShard"), target.At/16 - new Vector2(0, target.Near==1?0:5), Alignment.Center);
        if (result.IsMouseOver) text = TideHud.MapCue(p, target);
    }
}
