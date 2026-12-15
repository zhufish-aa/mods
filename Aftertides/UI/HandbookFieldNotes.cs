using System;
using Terraria;

namespace Aftertides;

public sealed partial class TideHud
{
    static PageNote Creek(Player p, bool night)
    {
        var fish = p.GetModPlayer<KarstDiver>();
        bool made = !KarstWorld.Present || fish.Stage != 0 && !fish.Natural;
        string start = night ? S("灯盏接鱼，转动风轮，再踩水送回鱼篓。", "Start at the lamp. Turn the wheel, soak, then return to the creel.") :
            S("鱼篓接鱼，先踩水再转风轮，最后送到灯盏。", "Start at the creel. Soak, spin the wheel, then reach the lamp.");
        string kit = S("工作台：8 石块和 4 沙块制 12 贝灰岩。\n三台各用 8 贝灰岩、6 木材，另备：\n鱼篓 6 蛛网；风轮 4 黏土；灯盏 3 玻璃和 1 火把。\n留一池清水，在池边摆好三件家具。",
            "Workbench: 8 stone + 4 sand yield 12 shell marl.\nEach station uses 8 marl + 6 wood and one extra:\ncreel: 6 cobwebs; wheel: 4 clay; lamp: 3 glass + 1 torch.\nPlace all three near clean water.");
        string note = made ? S("没有天然井也能自己建。指向这里，查看工作台的三张图纸。", "Build your own pond. Hover here for all three workbench plans.") :
            S("井口在海岸，下绳遇横廊就换绳。指向这里看鱼池图纸。", "Change ropes at the well gallery. Hover for pond plans.");
        string pay = S("工作台：息珠 ×4、玻璃 ×6、丝绸 ×2 制洄游鳃。能游泳，入水后移速 +12%，还能看见宝藏。",
            "Workbench: 4 pearls, 6 glass, 2 silk make gills. Swim, spot treasure and move 12% faster in water.");
        return new(LabelFor(0, night ? 1 : 0), KarstWorld.Next(p),
            start + S("家具用右键，脚在清水中泡满 1.5 秒。", " Right-click stations. Keep your feet in clean water for 1.5 s."), pay, note, kit);
    }
    static PageNote Letters(int k)
    {
        var hand = Main.LocalPlayer.GetModPlayer<PostHand>();
        bool playing = hand.Track >= 0 && hand.Track / 2 == k && hand.SentAge <= 0;
        int tune = playing ? hand.Track : k * 2 + (Main.dayTime ? 0 : 1);
        int next = SkyRelay.Next();
        bool known = IsletPost.Has(tune), parcel = IsletPost.MissingParcel(tune), missing = IsletPost.Origin(k) == default;
        string wood = Lang.GetItemNameValue(IsletPost.Ingredient(k)) + " ×" + (k == 0 ? 18 : 2);
        string kit = S($"工作台：木材 ×12、石块 ×10、玻璃 ×4、{wood}。摆好驿亭后右键听铃。", $"Workbench: 12 wood, 10 stone, 4 glass, {wood}. Place and right-click the bells.");
        string cue = playing ? S("正在回信 · 右键正中信封可重听", "Replying · right-click centre letter to replay") :
            missing ? S("还没登记地址，可在家建一座", "No address yet. Build a post at home.") :
            parcel && known ? S("重奏可补领本世界的远征包裹", "Play again for the world's unclaimed parcel") :
            known ? IsletPost.Has(tune ^ 1) ? S("朝夜两封都已送达", "Both letters delivered") :
                S("等昼夜交替，再来回另一封", "Return at the other time of day") :
            S("右键上方听铃，听完后右键左、中、右铃回复", "Listen above. Right-click left, centre or right bells.");
        string lesson = IsletPost.Rule(tune);
        string mail = S("任意两驿集齐朝夜笺，可绕行到第 14 战。", "Two day/night pairs count towards the 14 detour.");
        string desk = S("铃声结束后，右键任一驿亭柜台最下方的角，打开候鸟航路。", "Between songs, right-click any bottom corner of a desk for the migrant routes.");
        string route = next == 4 ? Homeflight.Knotted ? S("同卷两路都走过可系双旗。", "Learn both routes of a chapter to tie its flags.") :
            S("四卷都已通，试试引燕归航。", "All four open. Try the walk home.") :
            SkyRelay.Ready(next) ? S($"第 {next + 1} 卷可学引航。", $"Learn guide {next + 1}.") :
            S("下一卷先击败", "Next: defeat ") + Atlas.Data[next * 5].Name + "。";
        string more = kit + "\n" + S("右键正中的信封可重听，不会重置进度。", "Right-click centre letter to replay without losing progress.") +
            "\n" + Atlas.Course(13) + "\n" + desk + route;
        if (!missing) more += "\n" + S("去高空可沿山肩分段架绳，中途搭平台落脚补给。", "Rope up the slopes in stages. Stop on platforms to resupply.");
        if (known) more = IsletPost.Letter(tune) + "\n" + more;
        return new(IsletPost.AddressName(tune), cue, lesson,
            missing ? kit : desk + (Atlas.Zh ? "" : " ") + route,
            (missing ? mail : known ? IsletPost.Letter(tune) : mail) + S("  指向看详情", "  Hover for details"), more);
    }
    static string RiverKit(int k)
    {
        string extra = k switch {
            0 => S("丝绸 ×2", "2 silk"),
            1 => S("链条 ×6", "6 chain"),
            2 => S("水桶 ×1", "1 water bucket"),
            3 => S("坠落之星 ×2", "2 fallen stars"),
            _ => S("链条 ×4、火把 ×3", "4 chain, 3 torches")
        };
        return S("工作台：木材 ×18、玻璃 ×5，另加", "Workbench: 18 wood, 5 glass and ") + extra;
    }
    static PageNote Falls(Player p, int k)
    {
        var run = p.GetModPlayer<RainJourney>();
        int active = RiverStop(p);
        bool back = run.Dock >= 0 ? run.Returning : active == 4;
        int firstMissing = -1;
        for (int j = 0; j < 5; j++) if (Cloudbank.Berth(j) == default) { firstMissing = j; break; }
        bool missing = Cloudbank.Berth(k) == default;
        string primary = k switch {
            0 when run.Dock == 0 => S("右键西帆渡交雨，领月鳞与十二枚雨晶。", "Right-click to deliver rain. Collect a Moon Scale and 12 Rain Spar."),
            0 when run.Dock > 0 && !run.Returning => S("已经装船，别再点起点，否则会停航。逆瀑里按住上，按下穿过木台。", "Don't click the start again: it stops the run. Hold Up in the current, Down to drop."),
            0 => S("右键西帆渡装船，护送幼鲤。逆瀑里按住上，按下穿过木台。", "Right-click Sail Quay for fry. Hold Up in the current, Down to drop through platforms."),
            1 => S("先下坐骑。右踏板蓄水、左踏板泄水；水压落入亮带，回中间站稳。", "Dismount. Right pedal fills, left drains. When pressure enters the band, stand in the middle."),
            2 => back ? S("从横梁迎住落下的雨珠，跟着第二道亮线换边。", "Intercept falling rain and change sides as the next line lights up.") :
                S("在水井两侧追上浮的鱼卵，迎过去就算接到，不用挥动工具。", "Meet the rising eggs on either side of the well. Touch them; no tool needed."),
            3 => back ? S("归途多一颗星。先找金色那一颗，逐颗碰亮。", "An extra star on the return trip. Touch the gold ones in order.") :
                S("只碰亮起的金星，等下一颗亮了再动。走错顺序不算。", "Touch the gold star. Move on when the next one lights up."),
            _ when run.Dock == 4 => S("右键东衡坊交鲤，领日鳞与八枚雨晶。再点一次便可送雨返程。", "Right-click for a Sun Scale and 8 Rain Spar. Click again to carry rain home."),
            _ when run.Dock is >= 0 and < 4 && back => S("雨已装船，别再点起点，否则会停航。从问星台开始走回头路。", "Don't click the start again: it stops the run. Return via Star Terrace."),
            _ => Cloudbank.Restored ? S("右键东衡坊送雨，沿原路反向走，最后把雨交在西帆渡。", "Right-click for rain. Visit the stops in reverse, ending at Sail Quay.") :
                S("先从西帆渡送鲤到这里，才能装雨回去。", "Carry fry here from Sail Quay before taking rain back.")
        };
        string gap = S("五台两两间隔 44 至 350 格，左右各留 20 格空地；右键逐一接通。", "Space all pairs 44–350 tiles apart. Keep 20 tiles clear on each side. Right-click each to link.");
        string gain = S("在砧边用日鳞、月鳞、雨晶 ×12、链条 ×8 做逆瀑抓钩攀河鲤。往返后还剩 8 颗雨晶。", "Anvil: both scales + 12 Rain Spar + 8 chain make an upcurrent hook. A round trip leaves 8 spar.");
        string cue = firstMissing >= 0 ? S("尚缺：", "Missing: ") + Cloudbank.Title(firstMissing) :
            !Main.hardMode ? S("等困难模式开河，五处机关都要连通", "Hardmode and all five linked piers required") :
            S("下一站：", "Next: ") + Cloudbank.Title(active) + (run.Dock >= 0 ? "  ·  " + Cloudbank.Action(active, Cloudbank.Berth(active)) : "");
        return new(Cloudbank.Title(k), cue, missing ? RiverKit(k) : primary,
            missing ? gap : gain, missing ? gain : RiverKit(k) + S("  ·  指向看间距", "  ·  Hover for spacing"),
            gain + "\n" + RiverKit(k) + "\n" + gap);
    }
    static PageNote Lanterns(int k)
    {
        int i = Strand.RouteAt(k), flags = Strand.Marks(k);
        bool ready = Strand.CanMake(k), whole = Strand.BothLandings(k);
        var left = Strand.Offset(k, 0); var right = Strand.Offset(k, 1);
        string kit = S("工作台：石块 ×8、玻璃 ×3、火把 ×1，做一盏能带回家的滩灯。", "Workbench: 8 stone, 3 glass, a torch. Take a strand lantern home.");
        string step = whole && !ready ? S("在高台松开绳索，让双脚落地。左右不分先后，也可分头去点。两边都亮后，回中间站稳。",
            "Release the rope and land on both lookouts, in either order or with a friend. Light the middle last.") :
            ready ? kit : S("遗址缺损。先击败", "Ruins damaged. Defeat ") + Atlas.Data[i].Name +
                S("，再完成同页的「就地远征」，也能解锁滩灯配方。", ", then finish that page's local passage to unlock the lantern.");
        string offset = S($"从中央算：左 {Math.Abs(left.X)} 格上 {Math.Abs(left.Y)} 格，右 {right.X} 格上 {Math.Abs(right.Y)} 格。",
            $"From the centre: {Math.Abs(left.X)} left and {Math.Abs(left.Y)} up; {right.X} right and {Math.Abs(right.Y)} up.");
        string detail = flags == 7 ? Strand.Line(k) : S("站稳后，星火会为全船人点亮。远征途中暂不记点灯。", "Lights are shared. Footfalls do not count during a passage.");
        string tip = flags == 7 ? S("题字已显现。", "The inscription appears.") :
            ready ? S("已凭远征解锁滩灯", "Lantern unlocked on passage") :
            !whole ? S("改走第 ", "Use passage ") + $"{i+1:00}  ·  " + Soundings.At(i).Title : Strand.Status(k);
        return new(Strand.NameFor(i), tip, step, !ready ? kit : detail, !whole || flags == 7 ? ready ? S("其余滩灯与收藏进度，点左侧查看。", "Select another court on the left.") :
            S("下方点「实地海图」，再选就地远征。", "Open World Chart below, then choose the local route.") : offset, tip + "\n" + detail);
    }
}
