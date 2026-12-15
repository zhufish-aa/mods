using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.GameContent;

namespace Aftertides;

public sealed partial class TideHud
{
    // These are choices, not a power ranking. Each pair is based on the
    // entry guardian's jewel and the actual movement of the two successors.
    static string TrialNote(int i, int k) => (i, k) switch
    {
        (1, 0) => S("等她低飞再靠近，别顶着灯柱追。", "Close in when she dips. Avoid the lamps."),
        (2, 0) => S("等它俯冲到近身，借回旋打第二下。", "Catch the dive; land the return up close."),
        (1, 1) => S("命中后退五格，借灯阵的缺口补射。", "Retreat five tiles and shoot through a gap."),
        (2, 1) => S("穿过俯冲线，再回身远射。", "Cross the dive, then fire from farther off."),
        (1, 2) => S("远处续法，苇书的双灯能追敌。", "Cast at range. Reed Psalm tracks its target."),
        (2, 2) => S("等它收翼蓄力，在八格外续法。", "Cast from eight tiles as it folds its wings."),
        (1, 3) => S("先让仆从碰到她，再指定她为目标。", "Let a minion hit, then mark the Lady."),
        (2, 3) => S("等它停下瞄准，再指定给仆从。", "Mark the kite when it pauses to aim."),

        (6, 0) => S("趁它横移贴近，十格外起手、六格内收。", "Intercept its pass: ten tiles out, then six."),
        (7, 0) => S("先等它从树顶降下来，再打近身。", "Wait until it descends to close the gap."),
        (6, 1) => S("跑射后找缺齿，横移五格再停射一发。", "Run five tiles; stop and fire in the gap."),
        (7, 1) => S("躲过根须后，落在平台上停稳补射。", "Clear the roots; land and fire at rest."),
        (6, 2) => S("看准缺齿，站定起手再向外跑。", "Start still, then run out through the gap."),
        (7, 2) => S("先定身施法，种子开花时背离它。", "Start still and run away as seeds bloom."),
        (6, 3) => S("让它自己换边，少横移，仆从接击。", "Hold your lane as it crosses overhead."),
        (7, 3) => S("等先知从左换到右，跳过根须留原位。", "Jump the roots while it changes sides."),

        (11, 0) => S("他常悬在上方，横穿双手瞄准中线。", "Cross under his hands to meet the centre."),
        (12, 0) => S("等魟横游过来，对齐它再补一击。", "Line up as the ray passes overhead."),
        (11, 1) => S("先对齐圣徒，再沿熄灭的一边拉开。", "Start under him, retreat on the unlit side."),
        (12, 1) => S("魟掠过时开射，第二击拉开十格以上。", "Start below it, then fire over ten tiles aside."),
        (11, 2) => S("圣徒常悬高处，井口棱镜难收尾。", "He stays high. The Well Prism is harder here."),
        (12, 2) => S("借魟上下穿行，耗 16 法力后朝下收尾。", "Spend 16 mana, then hit as the ray dips."),
        (11, 3) => S("全程指定他，等他换高度再接一击。", "Keep him marked through a height change."),
        (12, 3) => S("指定魟，等它上下游过六格再命中。", "Mark it through six tiles of vertical travel."),

        (16, 0) => S("静止起手，借仪盘绕圈升空再向下打。", "Start still. Rise as it circles; strike down."),
        (17, 0) => S("等灯塔停住，越过塔顶再收尾。", "Wait for a pause, then rise above the tower."),
        (16, 1) => S("退八格，等两道刻线之间有空再停。", "Retreat eight tiles; stop between spokes."),
        (17, 1) => S("扫光经过再站定，别在光束里硬停。", "Stop only after the beam sweeps past."),
        (16, 2) => S("法力略过半时起手，借仪盘停顿连施。", "Start just over half mana as the dial stops."),
        (17, 2) => S("在灯塔蓄光时连续施法，压到半蓝下。", "Cast below half mana while it winds up."),
        (16, 3) => S("先无伤一秒，等仪盘公转离开起点。", "Avoid a hit for a second as the dial orbits."),
        (17, 3) => S("等塔换位十格，别在扫光中硬接。", "Let it shift ten tiles. Dodge the sweep."),
        _ => ""
    };

    static void Decide(int i, bool click)
    {
        var f = Atlas.Bearings(i, school);
        if (f.Twin)
        {
            int jewel = JewelBook.For(f.Entry, school);
            bool worn = Main.LocalPlayer.GetModPlayer<JewelRelay>().Slot == f.Entry * 4 + school;
            bool focus = Over(650, 210, 225, 38);
            Txt(f.Entry == 0 ? S("两位都要打", "BOTH, ANY ORDER") : S("先挑一位", "PICK EITHER"),
                509, 216, .90f, Bone, 0, 135);
            TabFace(650, 210, 225, 38, false, focus);
            PatternIcon(jewel, 671, 229, 32);
            Txt((worn ? S("已戴 · ", "Worn · ") : S("连携 · ", "Link · ")) +
                Lang.GetItemNameValue(jewel) + "  >", 694, 216, .74f, focus ? White : Sea, 0, 171);
            if (focus)
            {
                Tooltip(JewelBook.Hint(f.Entry, school) + "\n" + S("查看这件首饰的图纸和连携条件。", "Open the jewel's pattern and link conditions."));
                if (click)
                {
                    Turn(f.Entry); readPart = 4; passage = outfitting = fromBoss = true; worldChart = false;
                    TickPage(); return;
                }
            }
        }
        else
        {
            string rubric = f.Entry < 0 ? S("归航以后", "EPILOGUE") : f.Bypass ? S("正线与绕行", "TWO ROUTES") : S("下一程", "UP NEXT");
            string detail = f.Entry < 0 ? S("仍可补完旧线", "Revisit old routes") :
                f.Bypass ? S("没打的那位可以回头补", "You can return for the other prize") :
                S("点击查看，不会开战", "Preview, no summon");
            Txt(rubric, 509, 216, .94f, Bone, 0, 150);
            Txt(detail, 875, 218, .73f, Mist, 1, 212);
        }
        if (Pitch(f.First, f, 257, click) || Pitch(f.Other, f, 360, click)) return;
        DrawDistrict(i, click);
    }

    static bool Pitch(Bearing option, Fork fork, int y, bool click)
    {
        int i = option.At;
        bool hot = Over(509, y, 366, 95);
        bool gale = false;
        var hue = Atlas.Data[i].Pearl;
        var cargo = Atlas.Rewards[i];
        string title, body, status, tip;
        string icon = "Chart/" + Atlas.Data[i].Key;
        switch (option.Kind)
        {
            case BearingKind.Tide:
            case BearingKind.Late:
                string gate = Atlas.Gate(i);
                bool late = option.Kind == BearingKind.Late;
                bool same = !WakeBook.Valid(4 * i + school);
                bool cut = fork.Bypass && i == fork.Entry + 3;
                string label = late ? S("补战", "Revisit") : cut ? S("绕行", "Detour") : "";
                title = $"{i+1:00}   " + Atlas.Data[i].Name;
                status = gate != "" ? gate : late ? S("已绕过，可回来取战利品", "Optional · still has loot") :
                    cut ? Atlas.SoundingName(i) + S("已通航", " open") :
                    same ? S("本职业主手直接掉落", "Drops your weapon") :
                    S("可挑战", "Ready");
                string advice = fork.Twin ? TrialNote(i, school) : "";
                body = advice != "" ? advice : cargo.Relic + "  ·  " + cargo.Perk;
                if (!fork.Twin && body.Length > (Atlas.Zh ? 25 : 50))
                    body = S("战利品：", "Loot: ") + cargo.Name + "  /  " + cargo.Relic;
                tip = cargo.Name + "  ·  " + cargo.Tip + "\n" + cargo.Relic + "  ·  " + cargo.Perk;
                if (fork.Twin)
                {
                    var jewel = JewelBook.For(fork.Entry, school);
                    bool worn = Main.LocalPlayer.GetModPlayer<JewelRelay>().Slot == fork.Entry * 4 + school;
                    tip += "\n" + (worn ? S("已戴：", "Wearing: ") : S("配合：", "Try with: ")) + Lang.GetItemNameValue(jewel)
                        + "\n" + JewelBook.Hint(fork.Entry, school);
                    // Players should see the guaranteed prize even without hover.
                    if (gate == "") status = (same ? S("本职掉落 · ", "Your drop · ") : S("掉落 · ", "Drops · ")) + cargo.Name + " / " + cargo.Relic;
                }
                if (label != "" && gate != "") status = label + "  ·  " + status;
                if (gate != "") hue = Bone;
                if (cut) tip += "\n" + Atlas.Course(i);
                break;
            case BearingKind.Silver:
                title = Atlas.SoundingName(8) + S("   /   绕行", "   /   Detour");
                body = i == 5 ? S("先完成 06 霜迹，再取 07 或 08 银帆。", "Sail 06, then silver or better on 07 or 08.") :
                    S($"第 {i+1:00} 线剩 1/4 时间，至多失误一次。", $"Sail {i+1:00} with 25% time left, at most one miss.");
                status = NPC.downedPlantBoss ? S("世纪之花已击败", "Plantera cleared") : S("第 09 战仍需击败世纪之花", "09 still requires Plantera");
                tip = Atlas.Course(8);
                icon = "Passages/LanternGlass";
                break;
            case BearingKind.Home:
                title = Atlas.SoundingName(13) + $"  ·  {Atlas.PairsForPassage}/2";
                int shore = RelayLandfall.Shore(i), phase = Main.dayTime ? 0 : 1;
                body = S("在任意两座邮驿各回一封朝笺和夜笺。", "Play a day and a night reply at two posts.");
                status = IsletPost.Origin(shore) == default ? S("工作台建造", "Build: ") + IsletPost.NameOf(shore) :
                    IsletPost.Has(shore * 2 + phase) ? S("等昼夜交替，再到", "Next phase: ") + IsletPost.NameOf(shore) :
                    S("现在去", "Now: ") + IsletPost.AddressName(shore * 2 + phase);
                tip = Atlas.Course(13);
                icon = "Islets/Map" + shore;
                break;
            case BearingKind.Gold:
                title = Atlas.SoundingName(18) + S($"  ·  金帆 {Atlas.GoldForPassage}/3", $"  ·  Gold {Atlas.GoldForPassage}/3");
                gale = Crossing.Stars(i) > 0;
                body = Crossing.Stars(15) == 0 ? S("先完成 16 午夜花圃，再补齐三线金帆。", "Sail 16 first. Earn gold on three routes.") :
                    gale ? S("逆风至多错两次，选一条没拿金帆的。", "At most two misses in a gale on a new route.") :
                    S("先跑顺风，再用逆风冲金帆。", "Finish fair first, then try a gale for gold.");
                status = $"{i+1:00}   " + Soundings.At(i).Title + (gale ? S("   /   逆风", "   /   Gale") : S("   /   顺风", "   /   Fair"));
                tip = Atlas.Course(18);
                icon = "Passages/SeabedInk";
                break;
            case BearingKind.Letter:
                title = S("补一封拾遗  ·  ", "Shore  ·  ") + ShoreBook.Title(i);
                body = ShoreBook.Pitch(i);
                status = Atlas.Data[i].Name;
                tip = ShoreBook.Hint(i);
                icon = "Heritage/" + Atlas.Data[i].Key;
                break;
            case BearingKind.Encore:
                gale = Crossing.Stars(i) > 0;
                title = Soundings.At(i).Title;
                body = gale ? S("逆风归航，至多失误两次拿金帆。", "Gale: at most two misses for gold.") : S("留在原地，也能完成这条航线。", "This passage can be sailed anywhere.");
                status = S($"归航 {Crossing.Completed}/20   ·   金帆 {Crossing.Gold}/20", $"Sailed {Crossing.Completed}/20   ·   Gold {Crossing.Gold}/20");
                tip = Soundings.At(i).Notes;
                break;
            case BearingKind.Duet:
                title = S("和鸣  ·  ", "Duet  ·  ") + Atlas.Data[i].Name;
                body = S("用回潮消去音符，再赢下这场战斗。", "Clear a note with Countertide, then win.");
                status = S($"浮光冠   {ReefLedger.Adornments}/20", $"Diadem   {ReefLedger.Adornments}/20");
                tip = S("在砧边用盐蓝矿 ×8、坠落之星 ×2、链条 ×2 制作浮光冠。", "Anvil: 8 Salt Azurite, 2 Fallen Stars, 2 Chains.");
                icon = "Gear/Diadem";
                break;
            case BearingKind.Album:
                title = Atlas.Data[i].Song;
                body = S("点此回到图鉴，试听这位潮主的乐章。", "Return to the portrait to play its music.");
                status = S("潮主、拾遗、和鸣、金帆均已集齐", "All bosses, notes, duets and gold complete");
                tip = body;
                icon = "Gear/HarmonicShard";
                break;
            default:
                int heard = System.Numerics.BitOperations.PopCount((uint)ReefWorld.Voices);
                title = S("悬潮礁   /   听歌寻矿", "Drift Reef   /   Choir");
                body = ReefWorld.Survey.Count != 0 ? S("跟随光圈听歌，收和鸣碎片。", "Stay in the singer's circle for a shard.") :
                    S("把 62 块礁矿放在一起，招来歌者。", "Cluster 62 reef ores to attract a singer.");
                status = S($"歌者 {heard}/4   ·   ", $"Voices {heard}/4   ·   ") + (ReefWorld.Survey.Count != 0 ?
                    S("可追踪最近的礁", "Track the nearest reef") : S("可自建礁群", "Build a home reef"));
                tip = S("本章矿也随潮主掉落。和鸣碎片用来制作护符、八音匣。", "Guardians drop ore too. Shards are used for charms and music boxes.");
                icon = "Gear/HarmonicShard"; hue = Sea;
                break;
        }
        Leaf(509, y, 366, 95, hue, hot);
        Stamp(Ink.Art(icon), 538, y + 30, 48);
        Txt(title, 568, y + 7, .86f, White, 0, 276);
        Txt(">", 860, y + 7, .85f, hot ? White : hue, .5f);
        Txt(status, 568, y + 34, .72f, hue, 0, 295);
        Txt(body, 522, y + 64, .74f, Mist, 0, 340);
        if (!hot) return false;
        Tooltip(tip);
        if (!click) return false;
        switch (option.Kind)
        {
            case BearingKind.Silver:
            case BearingKind.Gold:
            case BearingKind.Encore: PassageFromNotes(i, false, gale); break;
            case BearingKind.Home: VisitDistrict(i); break;
            case BearingKind.Letter: ReadNotes(i); TickPage(); break;
            case BearingKind.Reef: habitat = true; TickPage(); break;
            default: GoToTide(i); break;
        }
        return true;
    }

    // tML does not always wrap long MouseText strings. Keep all conditions in
    // the tooltip, including the last line on small UI sizes.
    // Measuring every growing prefix on every hover is quadratic and can
    // cause a hitch while crossing a dense page. Keep one exact rendered
    // result, invalidating it on content, font, language or width changes.
    static string tipSource,tipResult;
    static int tipWidth;
    static bool tipChinese;
    static object tipFont;
    static string WrapNote(string text,int width,bool chinese)
    {
        var face=FontAssets.MouseText.Value;
        if(tipSource==text&&width==tipWidth&&chinese==tipChinese&&ReferenceEquals(tipFont,face))return tipResult;
        var output=new System.Text.StringBuilder(text.Length+32);
        foreach(string paragraph in text.Replace("\r","").Split('\n'))
        {
            string rest=paragraph;
            while(rest.Length>1&&face.MeasureString(rest).X>width)
            {
                int low=1,high=rest.Length-1;
                while(low<high)
                {
                    int mid=(low+high+1)/2;
                    if(face.MeasureString(rest[..mid]).X<=width)low=mid;
                    else high=mid-1;
                }
                int at=low;
                if(!chinese)
                {
                    int word=rest.LastIndexOf(' ',at);
                    if(word>0)at=word;
                }
                else
                {
                    // Do not orphan a closing mark or split a recipe quantity.
                    int split=at;
                    while(split>1&&("，。！？；：、）】」".Contains(rest[split])||
                          "（【「×".Contains(rest[split-1])||
                          char.IsAsciiLetterOrDigit(rest[split-1])&&char.IsAsciiLetterOrDigit(rest[split])))split--;
                    if(split>1)at=split;
                }
                if(at>1&&char.IsLowSurrogate(rest[at]))at--;
                output.AppendLine(rest[..at].TrimEnd());
                rest=rest[at..].TrimStart();
            }
            output.AppendLine(rest);
        }
        tipSource=text;tipWidth=width;tipChinese=chinese;tipFont=face;
        return tipResult=output.ToString().Replace("\r","").TrimEnd();
    }
    static void Tooltip(string text)
    {
        int width=Math.Clamp((int)(Main.screenWidth*.72f),260,630);
        Main.instance.MouseText(WrapNote(text,width,Atlas.Zh));
    }
}
