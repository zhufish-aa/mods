using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;

namespace Aftertides;

// Server-surveyed flags, not local tile guesses. On a client a distant
// lookout may not even have been streamed into Main.tile yet.
public sealed partial class Strand
{
    internal static bool BothLandings(int k) => (uint)k < 5 && (open & lookouts & (1 << k)) != 0;
}

public sealed partial class TideHud
{
    static int beforeShore = -1;
    static bool beforeMap;
    static int Port(int area, int k) => area switch {
        0 => KarstPlan.Routes[k],
        1 => k switch { 0 => 2, 1 => 1, 2 => 11, _ => 12 },
        2 => Cloudbank.Routes[k],
        _ => Strand.RouteAt(k)
    };
    static int StopAt(int i) => Landfall.Region(i) switch {
        0 => Array.IndexOf(KarstPlan.Routes, i),
        1 => RelayLandfall.Shore(i),
        2 => Array.IndexOf(Cloudbank.Routes, i),
        _ => Strand.Index(i)
    };
    static int RiverStop(Player p)
    {
        int current = p.GetModPlayer<RainJourney>().Dock;
        if (current >= 0) return current;
        return Cloudbank.Restored && !Cloudbank.Returned ? 4 : 0;
    }
    static int FirstIn(int area)
    {
        switch (area)
        {
            case 0: return Main.dayTime ? 0 : 19;
            case 1: return Atlas.ReplyPort();
            case 2: return Cloudbank.Routes[RiverStop(Main.LocalPlayer)];
            default:
                for (int k = 0; k < 5; k++) if (!Strand.CanMake(k) && Strand.BothLandings(k)) return Strand.RouteAt(k);
                for (int k = 0; k < 5; k++) if (!Strand.CanMake(k)) return Strand.RouteAt(k);
                return Strand.RouteAt(0);
        }
    }
    static int Kindled()
    {
        int count = 0;
        for (int k = 0; k < 5; k++) if (Strand.Marks(k) == 7) count++;
        return count;
    }
    static int CrossedWays => (KarstWorld.Crossed(false) ? 1 : 0) + (KarstWorld.Crossed(true) ? 1 : 0);
    static string Emblem(int area, int k) => area switch {
        0 => "Soundings/MigrantGill",
        1 => "Islets/Map" + k,
        2 => "Cloudbank/ClimbingKoi",
        _ => "Strands/Lantern" + k
    };
    static string Summary(int area) => area switch {
        0 => S($"洄游   {CrossedWays} / 2", $"Runs   {CrossedWays} / 2"),
        1 => S($"邮戳   {IsletPost.Stamps} / 8", $"Letters   {IsletPost.Stamps} / 8"),
        2 => S($"送渡   {(Cloudbank.Returned ? 2 : Cloudbank.Restored ? 1 : 0)} / 2",
            $"Trips   {(Cloudbank.Returned ? 2 : Cloudbank.Restored ? 1 : 0)} / 2"),
        _ => S($"点灯   {Kindled()} / 5", $"Courts   {Kindled()} / 5")
    };
    static void DrawDistrict(int i, bool click)
    {
        int area = Landfall.Region(i), stop = StopAt(i);
        bool hot = Over(509, 463, 366, 91);
        var tint = Sea;
        Leaf(509, 463, 366, 91, tint, hot);
        Stamp(Ink.Art(Emblem(area, stop)), 539, 506, 48);
        Txt(Landfall.Area(i), 568, 469, .89f, tint, 0, 150);
        Txt(Summary(area), 861, 472, .71f, Mist, 1, 137);
        string hook = area switch {
            0 when !KarstWorld.Present => S("自建鱼池也能护送幼鱼，换洄游鳃。", "Build a pond. Rescue fry for swimming gills."),
            0 => Main.dayTime ? S("下井接幼鱼，攒息珠做洄游鳃。", "Carry fry from the creel for swimming gills.") :
                S("夜里水路反转，从水灯送鱼回篓。", "At night take fish from lamp to creel."),
            1 => S("拨铃回信，或到柜台角学习引航。", "Ring a reply or learn a guide at the desk."),
            2 when !Main.hardMode => S("困难模式开启后，沿逆瀑送鲤换鳞。", "Hardmode: carry fry up the falls for scales."),
            2 when Cloudbank.Restored => S("送雨回渡口，双鳞锻一把抓钩。", "Carry rain home. Forge a hook with both scales."),
            2 => S("从西帆渡出发，护送幼鲤攀逆瀑。", "From Sail Quay carry fry up the falls."),
            _ when Strand.CanMake(stop) => S("滩灯已能制作，带一盏回家。", "This lantern is ready to craft."),
            _ when !Strand.BothLandings(stop) => S("遗址缺损，改走就地远征也能制灯。", "Damaged site. Sail locally for a lantern."),
            _ => S("两侧高台各有星火，点亮后回中央。", "Light both ledges, then return to the middle.")
        };
        Txt(hook, 568, 497, .74f, White, 0, 293);
        Txt(S("岸上支线   >   四地任选", "Shore guide   >   All four coasts"), 568, 523, .70f, hot ? White : Bone, 0, 293);
        if (hot && click) VisitDistrict(i);
    }
    static void VisitDistrict(int i)
    {
        beforeMap = passage && worldChart;
        beforeShore = selected;
        passage = outfitting = fromBoss = worldChart = false;
        ashore = true;
        Turn(i);
        TickPage();
    }
    static void ReturnFromShore()
    {
        int i = beforeShore >= 0 ? beforeShore : selected;
        ashore = false;
        Turn(i);
        passage = worldChart = beforeMap;
        beforeMap = false; beforeShore = -1;
        TickPage();
    }
    static string CheckMark(bool yes) => yes ? " +" : " -";
    static string LabelFor(int area, int k)
    {
        if (area == 0) return k == 0 ? S("白昼 · 送幼鱼", "Day · The fry") : S("夜晚 · 迎归鱼", "Night · The return");
        if (area == 1) return IsletPost.NameOf(k);
        if (area == 2) return Cloudbank.Title(k);
        return Strand.NameFor(Strand.RouteAt(k));
    }
    static string DetailFor(int area, int k)
    {
        if (area == 0) return KarstWorld.Crossed(k != 0) ? S("已走过", "Done") : S("待护送", "Waiting");
        if (area == 1)
            return S("朝", "D") + CheckMark(IsletPost.Has(2*k)) + S("   夜", "   N") + CheckMark(IsletPost.Has(2*k + 1));
        if (area == 2) return Cloudbank.Berth(k) == default ? S("未连", "Missing") :
            k == RiverStop(Main.LocalPlayer) ? S("下一站", "Next") : S("已连", "Linked");
        int flags = Strand.Marks(k);
        if (flags == 7) return S("已点亮", "Lit");
        if (!Strand.BothLandings(k)) return Strand.CanMake(k) ? S("可制灯", "Craft") : S("缺损", "Ruins");
        return S("左", "L") + CheckMark((flags & 1) != 0) + S("   右", "   R") + CheckMark((flags & 2) != 0);
    }

    // Each activity is independent. The chapter tabs still go straight back
    // to the boss pages; the four local tabs never call a boss or start a run.
    static void DrawFieldGuide(bool click)
    {
        int i = selected, area = Landfall.Region(i), stop = StopAt(i);
        bool back = Over(31, 210, 102, 38);
        Button(31, 210, 102, 38, Mist, S("< 返回", "< BACK"), true, back, .74f);
        if (click && back) { ReturnFromShore(); return; }
        for (int a = 0; a < 4; a++)
        {
            int x = 143 + a * 185;
            bool hover = Over(x, 210, 177, 38);
            bool here = a == area;
            TabFace(x, 210, 177, 38, here, hover);
            Txt(Landfall.Area(Port(a, 0)), x + 88, 217, .82f, here ? Sea : hover ? White : Mist, .5f, 167);
            if (hover && click && !here) { Turn(FirstIn(a)); TickPage(); return; }
        }
        Rule(337, 264, 284, true);
        Txt(S("岸上支线", "FIELD NOTES"), 32, 265, .88f, Bone, 0, 146);
        Txt(Summary(area), 322, 268, .75f, Sea, 1, 143);
        var p = Main.LocalPlayer;
        int limit = area == 1 ? 4 : area == 0 ? 2 : 5;
        if (area == 0)
        {
            var fish = p.GetModPlayer<KarstDiver>();
            stop = fish.Stage == 0 ? Main.dayTime ? 0 : 1 : fish.Night ? 1 : 0;
        }
        for (int k = 0; k < limit; k++)
        {
            int y = 301 + k * 51;
            bool hover = Over(31, y, 292, 46) && area != 0;
            bool here = k == stop;
            string art = area == 0 ? (k == 0 ? "Soundings/NurseryKit" : "Soundings/HomingKit") :
                area == 2 ? "Cloudbank/Kit" + k : Emblem(area, k);
            if (hover || here) Leaf(31, y, 292, 46, here ? Sea : Mist, hover);
            Stamp(Ink.Art(art), 55, y + 23, 38);
            Txt(LabelFor(area, k), 80, y + 11, .79f, here ? White : Mist, 0, 146);
            Txt(DetailFor(area, k), 314, y + 13, .68f, here ? Sea : Mist, 1, 86);
            if (hover && click) { Turn(Port(area, k)); TickPage(); return; }
        }
        var sheet = area switch {
            0 => Creek(p, stop == 1),
            1 => Letters(stop),
            2 => Falls(p, stop),
            _ => Lanterns(stop)
        };
        if (area == 0)
        {
            Rule(31, 417, 292);
            Stamp(Ink.Art("Soundings/GillwheelKit"), 54, 454, 41);
            Txt(S("昼行先入水，夜行先换息。", "Water first by day, air at night."), 80, 440, .77f, White, 0, 234);
            Couple(S("接鱼后即使日夜交替，也沿出发时的路线送完。", "Even if day turns to night, finish the route you started."),
                35, 488, 285, .75f, Mist);
        }
        if (area == 1)
            Txt(S($"成对来信   {Atlas.PairsForPassage} / 4   ·   引航   {SkyRelay.Next()} / 4",
                $"Paired   {Atlas.PairsForPassage} / 4   ·   Guides   {SkyRelay.Next()} / 4"), 33, 516, .74f, Bone, 0, 288);

        Stamp(Ink.Art(Emblem(area, StopAt(i))), 382, 289, 46);
        Txt(sheet.Title, 418, 262, .95f, White, 0, 448);
        Txt(sheet.Caption, 418, 290, .74f, Sea, 0, 448);
        Couple(sheet.Next, 359, 326, 506, .83f, White);
        Couple(sheet.Payoff, 359, 381, 506, .78f, Bone);
        Leaf(357, 433, 512, 57, Mist, Over(357, 433, 512, 57));
        Couple(sheet.Note, 368, 439, 490, .73f, Mist);
        if (Over(357, 433, 512, 57)) Tooltip(sheet.More);
        bool map = Over(357, 505, 200, 45), point = Over(567, 505, 302, 45);
        bool available = FindWay(p, i, out var pin);
        bool watching = shorePin == i || shorePin >= 0 && Landfall.Region(shorePin) == area && (area == 0 || area == 2);
        bool onboard = Crossing.Running || ShoreBook.Current >= 0;
        bool canFollow = watching || available && !onboard;
        string title = watching ? S("收起支线指针", "Hide guide") :
            onboard ? S("先结束远征或拾遗", "Finish your errand or voyage") :
            available ? S("追踪  ·  ", "Track  ·  ") + pin.Name : S("本站尚未就绪", "No target here");
        Button(357, 505, 200, 45, Mist, S("实地海图  >", "World chart  >"), true, map, .78f);
        Button(567, 505, 302, 45, Sea, title, canFollow, point, .81f);
        if (map && click) { PassageFromNotes(i, true); return; }
        if (point)
        {
            if (available && !onboard) Tooltip(pin.Name + "\n" + Travel(p, pin) + "\n" +
                S("支线指针会替换原有追踪，不会传送。", "Replaces your compass. No teleport."));
            else if (!onboard) Tooltip(sheet.More);
            if (click && canFollow)
            {
                if (watching) { shorePin = -1; TickPage(); }
                else { PinShore(i); Close(); }
            }
        }
    }

    readonly record struct PageNote(string Title, string Caption, string Next, string Payoff, string Note, string More);
}
