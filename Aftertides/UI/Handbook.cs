using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public sealed partial class TideHud
{
    // Nothing here is a world flag. The notice may fade while the player is
    // sorting a bag. Keep the letter until the next actual use of the Atlas.
    static int unread = -1, notebook = -1, lastRead = -1;
    static bool ashore, choseSchool;
    internal static bool Reading => open;
    internal static bool TrackingReef => tracking || shorePin >= 0;
    static void RememberLetter()
    {
        if (Crossing.AnchorNotice > 0 && Crossing.LastTier != 0 && (uint)Crossing.LastReturn < Atlas.Count)
            unread = Crossing.LastReturn;
    }

    static void Turn(int i) { selected = i; chapter = i / 5; }
    static void TickPage() => SoundEngine.PlaySound(SoundID.MenuTick);
    static void PutAway()
    {
        viewingGrove=readingWhale=false;
        notebook = beforeShore = -1;
        ashore = beforeMap = false;
    }
    static void ResetHandbook()
    {
        PutAway();
        unread = lastRead = -1;
        choseSchool = false;
        school = 0;
        shorePin = -1;
        kitRates = null;
    }
    static int Bookmark()
    {
        if (Voyage.Cleared(selected)) return selected;
        if (Voyage.Cleared(lastRead)) return lastRead;
        if (Voyage.Cleared(Crossing.LastReturn)) return Crossing.LastReturn;
        for (int j = Atlas.Count - 1; j >= 0; j--) if (Voyage.Cleared(j)) return j;
        return 0;
    }
    static void ReadNotes(int i)
    {
        ForgetPassage();
        Turn(i);
        readingWhale=false;
        notebook = lastRead = i;
        var p = Main.LocalPlayer;
        if (!choseSchool)
        {
            int worn = p.GetModPlayer<JewelRelay>().Slot;
            if ((uint)worn < 80) school = worn % 4;
            else if (p.armor[0].ModItem is TidalRaiment hat) school = hat.School;
            else
            {
                // Opening the Atlas puts the book in hand. An actual weapon in
                // the hotbar says more than this transient held-item state.
                int best = 0;
                for (int j = 0; j < 10; j++)
                {
                    Item item = p.inventory[j];
                    if (item == null || item.IsAir || item.damage <= best || item.pick + item.axe + item.hammer != 0) continue;
                    for (int k = 0; k < 4; k++) if (item.DamageType.CountsAsClass(WakeBook.Class(k)))
                    {
                        school = k; best = item.damage; break;
                    }
                }
            }
        }
    }
    static void GoToTide(int i)
    {
        ForgetPassage();
        Turn(i);
        TickPage();
    }
    static void PassageFromNotes(int i, bool map, bool gale = false)
    {
        Turn(i);
        ashore = outfitting = fromBoss = false;
        passage = true;
        worldChart = map;
        tempest = gale && Crossing.Stars(i) > 0;
        TickPage();
    }
    static bool JournalButton(bool click)
    {
        int page = Bookmark();
        bool hot = Over(535, 322, 156, 35);
        string label = Voyage.Cleared(page) ? S("航程手记  >", "LOGBOOK  >") : S("新手上路  >", "FIRST SAIL  >");
        Button(535, 322, 156, 35, Bone, label, true, hot, .71f);
        if (hot) Main.instance.MouseText(Voyage.Cleared(page)
            ? Atlas.Data[page].Name + S(" · 拾遗、远征、换装与下一站", " · Errands, voyages, outfits and what comes next")
            : S("第一次出海？先认识图志和四处海岸。", "Meet the Atlas and the four coasts."));
        if (!click || !hot) return false;
        ReadNotes(page); TickPage(); return true;
    }

    // A bounded pair of lines with a natural break. In particular, extra-wide
    // English and long names from other language packs cannot push buttons down.
    static void Couple(string text, int x, int y, int width, float size, Color ink, int lead = 21)
    {
        var font = FontAssets.MouseText.Value;
        if (font.MeasureString(text).X * size <= width) { Txt(text, x, y, size, ink, 0, width); return; }
        int at = 0, cost = int.MaxValue;
        for (int j = 1; j < text.Length - 1; j++)
        {
            if (Atlas.Zh ? "。；，、：？！）".Contains(text[j]) : text[j] != ' ') continue;
            int penalty = Math.Abs(j * 2 - text.Length);
            if (Atlas.Zh && !"。；，、：？！".Contains(text[j-1])) penalty += text.Length / 3;
            if (penalty < cost) { at = j; cost = penalty; }
        }
        if (at == 0) { Txt(text, x, y, size, ink, 0, width); return; }
        Txt(text[..at], x, y, size, ink, 0, width);
        Txt(text[at..].TrimStart(), x, y + lead, size, ink, 0, width);
    }

    static void Leaf(int x, int y, int w, int h, Color tint, bool hot)
    {
        Mount(hot ? Plate.Turned : Plate.Sheet, x, y, w, h);
        Mount(Plate.LeafEdge, x, y, w, h, tint * (hot ? .92f : .61f));
    }

    static void DrawHandbook(bool click)
    {
        int i = notebook;
        if(readingWhale&&i is 13 or 14&&Voyage.Cleared(13)){ WhalePage(click);return; }
        bool learned = Voyage.Cleared(i);
        var tint = Atlas.Data[i].Pearl;
        bool back = Over(31, 210, 102, 38);
        Button(31, 210, 102, 38, Mist, S("< 图鉴", "< BOSS"), true, back, .74f);
        if (back && click) { GoToTide(i); return; }
        Txt(learned ? S("航程手记", "LOGBOOK") + $"   /   {i + 1:00}" : S("写在第一次出海前", "YOUR FIRST SAIL"),
            147, 216, .91f, tint, 0, 184);
        if(i is 13 or 14&&Voyage.Cleared(13)){
            bool toWhale=Over(338,210,139,38);
            Button(338,210,139,38,Bone,S("绾潮  ·  支线","Knotted tide"),true,toWhale,.74f);
            if(toWhale&&click){readingWhale=true;TickPage();return;}
        }else if (learned)
        {
            int completed = 0;
            for (int k = 0; k < Atlas.Count; k++) if (ShoreBook.Done(k)) completed++;
            Txt(S($"拾遗   {completed} / 20", $"NOTES   {completed} / 20"), 477, 219, .73f, Bone, 1, 137);
        }
        Rule(491, 217, 336, true);
        if (!learned) { FirstSail(click); return; }

        // Each entry is also an explicit way back to its activity. Never grant
        // a reward, mark a letter, or start an encounter merely by turning a page.
        bool active = ShoreBook.Active(i), done = ShoreBook.Done(i);
        bool hot = Over(31, 257, 446, 77);
        bool restart = ShoreBook.Shift, acting = restart || !done && !active;
        bool canRead = !acting || ShoreBook.Ready(Main.LocalPlayer);
        Leaf(31, 257, 446, 77, done ? Bone : tint, hot);
        Stamp(Ink.Art("Heritage/" + Atlas.Data[i].Key), 63, 294, 48);
        Txt(ShoreBook.Title(i), 95, 264, .95f, White, 0, 251);
        string state = active ? S("进行中", "Active") : done ? S("留念", "Kept") : S("拾遗", "New");
        Txt(state, 95, 298, .70f, done ? Bone : Sea, 0, 60);
        Txt(ShoreBook.Pitch(i), 158, 298, .72f, White, 0, 306);
        Button(354, 263, 113, 31, done ? Bone : Sea, canRead ? ShoreBook.Label(i) : S("忙碌中", "Busy"), canRead, hot, .74f);
        if (hot)
        {
            Tooltip(canRead ? ShoreBook.Hint(i) : ShoreBook.PauseText + "\n" + ShoreBook.Pitch(i));
            if (click && canRead)
            {
                if (acting) { Landfall.Tracked = shorePin = -1; tracking = false; }
                Close();
                ShoreBook.Toggle(i);
                return;
            }
        }

        var plan = PackPlan(i);
        var route = Soundings.At(i);
        int stars = Crossing.Stars(i);
        bool field = Landfall.Site(i, out _), stamped = Landfall.Has(i);
        bool local = Over(31, 389, 215, 57), chart = Over(254, 389, 223, 57);
        Crossing.Sign(Batch, i, V(59, 362), z * .79f);
        Txt(route.Title, 93, 348, .90f, White, 0, 213);
        Txt(Soundings.Trophy(stars) + S($"   /   {route.Seconds} 秒", $"   /   {route.Seconds} s"), 475, 350, .76f, stars > 0 ? Bone : Mist, 1, 160);
        if (Over(31, 338, 446, 47))
            Tooltip(field && HasKeepsake(i) ? FieldStory(i) : LocalCourse(i,route.Notes));
        Leaf(31, 389, 215, 57, Sea, local);
        Leaf(254, 389, 223, 57, Bone, chart);
        Txt(S("就地远征   >", "Local route   >"), 43, 393, .80f, Sea, 0, 193);
        int shortfall = plan.Course.Missing.Thread;
        string mission = plan.Standard && shortfall > 0 && !OpenBagFirst(plan, i)
            ? S("还差 ", "Need ") + Soundings.SpoolName(i / 5) + " ×" + shortfall
            : Soundings.SpoolName(i / 5) + "  ×4–5";
        Txt(mission, 43, 418, .72f, White, 0, 193);
        Txt(field ? Landfall.Place(i) + "   >" : S("查看海图   >", "World chart   >"), 266, 393, .80f, Bone, 0, 200);
        Txt(!field ? S("此站缺席，可在本地出发", "Port missing. Sail locally.") :
            HasKeepsake(i) ? FieldNote(i) :
            stamped ? S("已盖印，可搭船重访", "Stamped · return by ferry") : S("顺风另得航印 ×1，可改制", "Fair: +1 seal and refits"),
            266, 418, .72f, White, 0, 201);
        if (local || chart)
        {
            string why = local ? S("就地顺风归航：章材 ×4–5，也记帆级。无需远行。", "Fair: earn 4–5 materials and a medal without travelling.")
                : !field ? S("本世界没有可用码头。就地远征照常给章材和帆级。", "No usable berth. Local routes still pay materials and medals.")
                : S("到站再启航。顺风另得 1 枚航印，逆风另得 2 枚。盖印后可改制，也能从出生点搭船。", "Sail at the port for one extra seal in fair weather or two in a gale.\nStamp it to unlock refits and the ferry from spawn.");
            if(field&&HasKeepsake(i))
                why+="\n"+(local ? S("想把选择留在本世界？从右侧码头出发。", "Start at the port on the right to keep your choice.") : FieldStory(i));
            Tooltip((local||!field ? LocalCourse(i,route.Notes) : route.Notes) + "\n" + why);
            if (click) { PassageFromNotes(i, chart); return; }
        }
        if (Fitting(i, plan, click)) return;
        Decide(i, click);
    }

    static bool Owned(Player p,int type) => p.HasItem(type)||Wearing(p,type);
    static bool Wearing(Player p,int type)
    {
        // Functional slots only; a vanity set does not currently protect you.
        for (int j = 0; j < 10 && j < p.armor.Length; j++)
            if (p.armor[j] != null && p.armor[j].type == type && (j < 3 || p.IsItemSlotUnlockedAndUsable(j))) return true;
        int equipped = p.GetModPlayer<JewelRelay>().Slot;
        return (uint)equipped < 80 && JewelBook.For(equipped / 4, equipped % 4) == type;
    }
    static bool Fitting(int i, FitPlan plan, bool click)
    {
        Txt(S("配装", "Outfit"), 32, 466, .82f, Bone, 0, 66);
        for (int k = 0; k < 4; k++)
        {
            int x = 103 + k * 94;
            bool hot = Over(x, 458, 90, 34);
            if (hot && click) { school = k; choseSchool = true; TickPage(); return true; }
            var c = k == school ? Bone : hot ? White : Mist;
            TabFace(x, 458, 90, 34, k == school, hot);
            Txt(Soundings.School(k), x + 45, 464, .74f, c, .5f, 84);
            if (hot) Main.instance.MouseText(Wardrobe.Name(i, k) + "\n" + Wardrobe.Perk(i, k));
        }
        bool ready = plan.Standard && !plan.Trophy && plan.Course.Missing == default;
        string name = Wardrobe.Name(i, school);
        bool focus = Over(31, 497, 446, 58);
        PatternIcon(Portfolio(i, school, plan.Inspect), 59, 526, 45);
        Txt(name + S($"   ·   本职装备 {plan.Count}/5", $"   ·   Owned {plan.Count}/5"), 91, 500, .79f, White, 0, 266);
        Txt(KitStatus(plan, i), 91, 526, .73f, ready ? Sea : Bone, 0, 264);
        Button(363, 504, 113, 44, Sea, S("图纸   >", "Patterns  >"), true, focus, .76f);
        if (focus)
        {
            Tooltip(KitHint(plan, i));
            if (click)
            {
                readPart = plan.Inspect;
                passage = outfitting = fromBoss = true;
                worldChart = false;
                TickPage(); return true;
            }
        }
        return false;
    }

    static void FirstSail(bool click)
    {
        Txt(S("先去找那口会走路的钟", "Find the walking bell"), 32, 262, 1f, Bone, 0, 445);
        Couple(S("把图志放进快捷栏，找一段能跑能跳的空地。点右边的潮主，再点「唤醒潮主」。",
            "Keep the Atlas in your hotbar. Find space to run and jump. Pick the guardian on the right, then Call the Tide."), 33, 300, 440, .81f, White);
        Couple(S("听第二响再跳。擦过五枚音符后，按 [" + Aftertides.Bound + "] 回潮，清掉身边的普通弹幕。",
            "Jump on the second chime. Graze five notes, then press [" + Aftertides.Bound + "] to clear nearby ordinary shots."), 33, 364, 440, .81f, Sea);
        Couple(S("打完再打开图志。手记里有岸边的小事、四种职业的图纸，还有能留着以后再走的航线。",
            "Open the Atlas after victory for a shore errand, patterns for four schools and an optional passage."), 33, 430, 440, .81f, White);
        Txt(!NPC.downedBoss1?S("首战不用先打克苏鲁之眼，图志也不会消耗。","No Eye required for fight 01. The Atlas is reusable."):
            S("失败也能重来，图志不会消耗。","Retry freely. The Atlas is never consumed."),33,515,.80f,Mist,0,440);
        Decide(0, click);
    }
}
