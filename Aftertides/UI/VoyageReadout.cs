using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

public sealed partial class TideHud
{
    // A player cares about three rescued crabs, not six script transitions.
    // Keep long-term progress (stamps), the current verb, and the short local
    // clock separate. No progress, danger or scoring state originates here.
    enum Call { Go, Hold, Soon, Now, Leave }
    readonly record struct ReadingCard(string Goal, string Action, int Filled, int Total, int Glyph,
        float Meter, Call Call, int Mask = -1);

    static ReadingCard ReadDeck(Wake q, Player p)
    {
        int i = Crossing.Route, s = Crossing.Step, n = Crossing.Goal;
        int value = Crossing.Value, stock = Crossing.Stock;
        float f = Math.Clamp(q.Fraction, 0, 1);
        float load = q.Ticks > 0 ? Math.Clamp(value / (float)q.Ticks, 0, 1) : 0;
        bool at = Vector2.DistanceSquared(p.Center, q.Spot) <= q.Radius*q.Radius;
        bool left = q.Spot.X < p.Center.X;
        bool cold = Crossing.Elapsed < 0;
        string to = left ? S("左", "left") : S("右", "right");
        bool crest = false;
        if (q.Kind == TaskKind.Bellows)
        {
            float dx = (p.Center.X - q.Guide.X) * Crossing.Direction;
            crest = dx >= -8 && dx < 112 && Math.Abs(p.Center.Y - q.Guide.Y) < 58 && !cold;
        }
        ReadingCard Unit(string goal, string action, float meter = -1f, Call call = Call.Go,
                         int count = -1, int size = 0, int glyph = -1, int mask = -1)
        {
            int filled = count < 0 ? s : count;
            int total = size == 0 ? n : size;
            return new(goal, action, Math.Clamp(filled, 0, total), total, glyph < 0 ? i : glyph, meter, call, mask);
        }
        // Only the scene clock warns of a red sweep. Charge is conserved or
        // lost according to Conduct, so the movement prompt must be explicit.
        ReadingCard Sweep(string goal, string charge, string exit, float warning, int count = -1, int size = 0)
        {
            if (q.Danger) return Unit(goal, exit, load, Call.Leave, count, size);
            if (f >= warning - .14f) return Unit(goal, S("将变红，先退开", "Red soon. Step away"), load, Call.Soon, count, size);
            return Unit(goal, charge, load, at ? Call.Hold : Call.Go, count, size);
        }
        ReadingCard Meeting(string goal, string lead, string hit, int count = -1, int size = 0, int glyph = -1)
        {
            bool nearBeat = q.Ticks - Crossing.AgeBeat <= 32;
            return Unit(goal, nearBeat ? hit : lead, f,
                nearBeat ? at ? Call.Hold : Call.Now : Call.Go, count, size, glyph);
        }
        if (q.Combat)
        {
            int wave = (s / 2) + 1;
            string foe = i switch {
                4 => S("窃火者", "Thieves"), 9 => S("鲸虱", "Lice"),
                11 => S("灰灵", "Ashes"), 17 => S("白影", "Shades"),
                _ => S("旧潮", "Old tides")
            };
            string action = i switch {
                4 => S($"守住第 {wave} 炉，击退窃火者", $"Fire {wave}: repel the thieves"),
                9 => S($"城在升高，驱散第 {wave} 波鲸虱", $"City rising! Clear lice wave {wave}"),
                11 => S($"护住第 {wave} 盏烛，击退灰灵", $"Wick {wave}: drive out the ashes"),
                17 => S($"击退白影，护住第 {wave} 段水道", $"Buoy {wave}: hold off the shades"),
                _ => S("清退最后一波，护住归信", "Guard the mail from the old tide")
            };
            return Unit(foe, action, f, Call.Now, stock, Math.Max(1, q.Ticks), 20);
        }
        switch (q.Kind)
        {
            case TaskKind.Crab:
                return Unit(S("获救幼蟹", "Rescued"), at && p.Center.Y >= q.Spot.Y-15 ?
                    S("踩稳贝壳，等幼蟹探头", "Stay until the crab peeks out") :
                    Abs(q.Spot.X - p.Center.X) <= 28 ? S("落到贝壳上，别急着跳", "Land on the shell first") :
                    S($"去{to}边的潮池，踩稳贝壳", $"Step on the shell to the {to}"),
                    load, at ? Call.Hold : Call.Go, s/2, 3);
            case TaskKind.Dock:
                int waves = Math.Max(1, s/2 + 1 - stock);
                bool settled = Crossing.Marker >= 2, jumper = Crossing.Marker - 2 == p.whoAmI;
                string count = waves == 3 ? S("还有三浪  ·  ", "Three waves · ") :
                    waves == 2 ? S("还有两浪  ·  ", "Two waves · ") : S("最后一浪  ·  ", "Last wave · ");
                string move = !settled ? S("回贝壳站稳", "Land on the shell") :
                    !jumper ? S("让同伴越浪", "Let them jump") :
                    f < .55f ? S("踩稳，等浪尖", "Hold, wait for foam") :
                    f < .69f ? S("准备起跳", "Get ready") :
                    p.Center.Y <= q.Spot.Y - 24 ? S("保持在贝壳上方", "Stay above it") :
                    S("现在原地跳！", "Jump in place!");
                return Unit(S("获救幼蟹", "Rescued"), count + move, f,
                    !settled && f >= .42f ? Call.Leave :
                    jumper && f >= .69f ? Call.Now : f > .53f ? Call.Soon : Call.Hold, s/2, 3);
            case TaskKind.Lantern:
                bool captain = p.whoAmI == Crossing.Captain;
                return Unit(S("苇灯", "Lamps"), q.Danger ?
                    captain ? S("雾里别动，等灯再亮", "Fog: stay still until the light") :
                        S("雾来了，让船长停步", "Fog: the captain must stop") :
                    f > .47f ? S("雾要来了，准备停步", "Fog soon. Prepare to stop") :
                    at ? S("守着苇灯，等火苗亮起", "Stay until the wick catches") :
                        S("沿灯火前行，在亮处停步", "Stop beside the lit lamp"),
                    load, q.Danger ? Call.Leave : f > .47f ? Call.Soon : at ? Call.Hold : Call.Go);
            case TaskKind.Ring:
                return Unit(S("风眼", "Rings"), q.Spot.Y < p.Center.Y - 60 ?
                    S("跃进风眼，或等它落下来", "Leap or wait for it to dip") :
                    S($"穿过{to}侧风眼，借风再飞", $"Thread the ring on the {to}"), -1);
            case TaskKind.Seam:
                return Sweep(S("缝合", "Seams"), S("站上亮瓷，等金线合拢", "Stand on the lit tile"),
                    S("红线！离开瓷片", "Red! Leave the tile"), .70f);
            case TaskKind.Bellows:
                return Unit(S("鼓风", "Fires"), crest ? S("热浪逼近，跳起再回风箱", "Heat! Jump, then return") :
                    S("踩住风箱，留意热浪", "Hold the bellows; watch for heat"), load,
                    crest ? Call.Now : at ? Call.Hold : Call.Go, s/2, 3);
            case TaskKind.Ice:
                return Unit(S("霜印", "Prints"), s > 0 && Crossing.Marker == 1 && Vector2.DistanceSquared(p.Center, q.Guide) <= 42*42 ?
                    S("旧印在裂，快跳开！", "Ice cracking! Leave the print") :
                    q.Danger ? S("脚印快消失了，赶紧跟上", "The print is fading! Catch it") :
                    S($"踩亮{to}边的霜印", $"Catch the print on the {to}"),
                    1-f, q.Danger ? Call.Now : Call.Go);
            case TaskKind.Gear:
                return Unit(S("咬合", "Cogs"), f > .86f ? S("刻度已过，等下一圈", "Notch passed. Wait a turn") :
                    f >= .70f ? S("金线对齐，踩中齿轮！", "On gold! Stand on the cog") :
                    at ? S("踩稳，等指针进金线", "Stay put until the gold notch") :
                    S($"站到{to}侧齿轮上等金线", $"Wait on the {to} cog"),
                    f, f > .86f ? Call.Leave : f >= .70f ? Call.Now : f > .55f ? Call.Soon : Call.Go);
            case TaskKind.Seed:
                return Unit(Crossing.Offshore?S("种苗","Roots"):S("试栽","Trial"), q.Spot.Y < p.Center.Y - 35 ?
                    S("跳起，摘下枝头的种荚", "Jump to pluck the seed pod") :
                    S($"摘下{to}边枝头的种荚", $"Pick the pod to the {to}"),
                    -1, Call.Go, s/2, 4);
            case TaskKind.Plant:
                int bed=Crossing.Marker;
                bool rooted=bed is 0 or 1 && value>0;
                if(!Crossing.Offshore)
                {
                    string trial=!rooted?S("试栽：左暖右清，站稳选土","Trial: left amber, right glass"):
                        bed==0?S("暖床试栽，站稳。不改变实地","Trial amber. Grove unchanged"):
                        S("清床试栽，站稳。不改变实地","Trial glass. Grove unchanged");
                    return Unit(S("试栽","Trial"),trial,load,rooted?Call.Hold:Call.Go,s/2,4);
                }
                string planned=S("站稳选土：左补血，右扩回潮","Hold: left heals, right widens");
                string pay=bed==0?S("暖根 · 站稳，回潮多补 6 生命","Hold amber for +6 HP"):
                    stock==0&&Crossing.Other==3?S("全清 · 站稳，额外留一音","Hold all glass for one graze"):
                    S("清根 · 站稳，范围多 22 像素","Hold glass for +22 px reach");
                return Unit(S("种苗","Roots"),rooted?pay:planned,load,rooted?Call.Hold:Call.Go,s/2,4);
            case TaskKind.Shadow:
                return Meeting(S("避日", "Eclipses"), S("跟住蓝色月影", "Follow the blue shadow"),
                    at ? S("日冕收拢，留在影里", "Stay in shadow as it closes") : S("躲进蓝色月影！", "Into the blue shadow!"),
                    i == 19 ? s - 4 : s, i == 19 ? 2 : n, 8);
            case TaskKind.Vane:
                // Individual lamps can go out as well as light up.
                // A count alone must never imply they fill left-to-right.
                int mask=Crossing.Other is 1 or 3 or 7?Crossing.Other:(1<<(1+s/2))-1;
                int lights=stock&mask;
                int needed=System.Numerics.BitOperations.PopCount((uint)mask);
                int litCount=System.Numerics.BitOperations.PopCount((uint)lights);
                string vaneHint=lights==mask?S("风舵已齐，准备迎战鲸虱","Vanes set. Get ready for lice"):
                    mask==1?S("跳起，用头顶一下风舵","Jump and bump the vane"):
                    mask==3?S("跳碰暗舵，让两只同时点亮","Bump the dark vane. Light both"):
                    (lights&5)==5?S("两翼已亮，单独顶中舵","Both wings lit. Bump the centre"):
                    S("顶两翼会带动中舵，先点亮两翼","Side vanes flip the centre too");
                if(lights!=mask&&Crossing.Marker>=0&&Crossing.Marker<needed&&value==0&&
                    Vector2.DistanceSquared(p.Center,Crossing.VaneAt(Crossing.Marker))<=(q.Radius+4)*(q.Radius+4))
                    vaneHint=S("离开刚拨的舵，落稳再跳","Drop clear of that vane first");
                return Unit(S("风舵","Vanes"),vaneHint,-1,Call.Go,litCount,needed,9,lights);
            case TaskKind.Seal:
                bool choosing=value>0&&Crossing.Marker is 0 or 1;
                string addressee=choosing?
                    (Crossing.Marker==0?S("寄给自己，站稳压印","Hold to seal for your old self"):S("寄给后来人，站稳压印","Hold to seal for the next sailor")):
                    S("踩印即选：左自己，右后来人","Left: you. Right: next sailor");
                return Unit(Crossing.Offshore?S("收件人","To whom?"):S("试寄","Trial"),addressee,
                    load,choosing?Call.Hold:Call.Go,0,1,19);
            case TaskKind.Register:
                float offset=q.Spot.X-p.Center.X;
                bool aligned=Abs(offset)<=29;
                bool landed=Abs(p.Bottom.Y-q.Spot.Y-21)<=50;
                string bearing=offset<0?S("向左","left"):S("向右","right");
                string adjust=!aligned?
                    Abs(offset)>94?S($"{bearing}走，叠起两段海岸",$"Move {bearing} to align the shores"):
                        S($"快对上了，{bearing}轻挪",$"A little {bearing} to match"):
                    landed?S("合上了，停住脚步","Aligned. Hold still"):
                        S("回到平台，站稳让海岸合拢","Land on the deck and hold");
                return Unit(Crossing.Offshore?S("合岸","Align"):S("试寄","Trial"),adjust,load,aligned&&landed?Call.Hold:Call.Go,0,1,19);
            case TaskKind.Reflection:
                bool real = Vector2.DistanceSquared(q.Guide, p.Center) < 42*42;
                string side = q.Spot.X < q.Guide.X ? S("左", "left") : S("右", "right");
                return Unit(S("倒影", "Mirrors"), real ? S("这是真窗！去另一边", "Real window! Cross over") :
                    at ? S("站稳，接住倒影", "Hold the reflection") :
                    S($"去{side}边的倒影，别碰真窗", $"Reach the {side} reflection"),
                    load, real ? Call.Leave : at ? Call.Hold : Call.Go);
            case TaskKind.Wick:
                return Unit(S("守夜", "Candles"), at ? S("留在烛光里，直到灯芯亮起", "Stay until the wick catches") :
                    S($"停在{to}岸的烛台旁", $"Hold the {to} candle"), load, at ? Call.Hold : Call.Go, s/2, 3);
            case TaskKind.Post:
                return i == 19 ? Unit(S("航信", "Letters"), S("拿起下一封信，准备出海", "Gather the letters before sailing"), -1, Call.Go, s, 3) :
                    Unit(S("去程", "Marks"), S("穿过时印，记住来时的路", "Pass the seal. Remember the path"), -1, Call.Go, s, 3);
            case TaskKind.Echo:
                return Meeting(S("折返", "Echoes"), s == 5 ? S("回到井心，等最后的倒影", "Return to the middle") :
                    S("折回上一处，等倒影追来", "Return one stop and wait"),
                    at ? S("站稳，让昨天追上你", "Wait for yesterday to catch up") :
                    S("回到亮处，接住倒影！", "Catch the echo at its mark!"), s-3, 3);
            case TaskKind.Key:
                return Meeting(S("入拍", "Notes"), at&&s<n-1?S("站在琴键内侧，方便转身","Stay on the inner edge to turn"):S("先到音珠正下方的琴键","Stand below the falling note"),
                    at ? S("别离开，等音珠落下", "Hold this key for the beat") : S("落拍！踩上亮键", "Take the lit key now!"));
            case TaskKind.Step:
                return Unit(S("合舞", "Steps"), f < 1f/3 ? S("一拍，绕开花刺", "One. Avoid the thorns") :
                    f < 2f/3 ? S("二拍，靠近花环", "Two. Approach the wreath") :
                    S("三拍，留在花环里", "Three. Meet inside the wreath"),
                    f, f < 1f/3 ? Call.Go : f < 2f/3 ? Call.Soon : at ? Call.Hold : Call.Now);
            case TaskKind.Petals:
                return Unit(S("花开", "Bloom"), stock == 0 ? S($"第 {s/4+1} 轮，任选一朵点亮", $"Bed {s/4+1}: light any flower") :
                    q.Danger ? S("花光将灭，快去下一朵！", "Fading! Touch the next flower") :
                    S("趁花光还在，点亮另外几朵", "Light the rest before they fade"),
                    stock == 0 ? -1 : f, q.Danger ? Call.Now : Call.Go, s%4, 3, 15, stock);
            case TaskKind.Heart:
                return Unit(S("采种", "Seeds"), S("回花心，摘下种子", "Take the seed from the heart"),
                    load, at ? Call.Hold : Call.Go, s/4, 2);
            case TaskKind.Compass:
                return Sweep(S("定位", "Fixes"), p.wingsLogic>0&&at?S("轻点翅膀，跟住双针交点","Tap your wings to hold the point"):S("守住双针交点，等星亮","Stay where the needles cross"),
                    S("交点变红，快让开！", "Red! Leave the crossing"), .75f);
            case TaskKind.Light:
                return Sweep(S("浮标", "Buoys"), S("留在浮标旁，等火光亮起", "Stay to kindle the buoy"),
                    S("灯光扫过，离开浮标！", "Beam! Leave the buoy"), .75f, s/2, 3);
            case TaskKind.Scale:
                // Sample.Spot always polls the lower pan; using it as a target
                // would tell the sailor to leave just one tick after arrival.
                // Crossing takes time, so bank headroom above the gold mark.
                Vector2 day=Crossing.ScalePan(0),night=Crossing.ScalePan(1);
                int moon=Crossing.Other;
                float shared=Math.Clamp(Math.Min(value,moon)/100f,0,1);
                bool onDay=Vector2.DistanceSquared(p.Center,day)<=q.Radius*q.Radius;
                bool onNight=Vector2.DistanceSquared(p.Center,night)<=q.Radius*q.Radius;
                ReadingCard BalanceCard(string text,Call tone) => Unit(S("平衡","Balance"),text,shared,tone);
                if(onDay||onNight)
                {
                    int held=onDay?value:moon, far=onDay?moon:value;
                    if(far>=100)return BalanceCard(
                        S("守住这边，两盘都要过金线","Hold here. Clear both gold marks"),Call.Hold);
                    if(held<146)return BalanceCard(held<100?
                        S("先蓄满这盘，别急着换边","Fill this pan before you cross"):
                        S("过线后继续蓄，留够换边水量","Fill past gold for the crossing"),Call.Hold);
                }
                else
                {
                    // One pan hangs high. A player standing underneath it
                    // needs vertical help, not an order to run back across.
                    bool nearDay=value<100&&Abs(p.Center.X-day.X)<=q.Radius;
                    bool nearNight=moon<100&&Abs(p.Center.X-night.X)<=q.Radius;
                    if(nearDay||nearNight)return BalanceCard(p.Center.Y>(nearDay?day:night).Y?
                        S("轻点翅膀，贴近上方的盘","Tap your wings to reach the pan"):
                        S("收翅，落到下方的盘边","Drop to the pan below"),Call.Go);
                    if(value==moon)return BalanceCard(
                        S("选一盘，先蓄到金线以上","Fill either pan past gold first"),Call.Go);
                }
                bool toDay=value<moon;
                bool headLeft=(toDay?day:night).X<p.Center.X;
                return BalanceCard(toDay?
                    headLeft?S("往左，趁月潮没退快去日盘","Left to Sun. Moon is draining"):
                        S("往右，趁月潮没退快去日盘","Right to Sun. Moon is draining"):
                    headLeft?S("往左，趁日潮没退快去月盘","Left to Moon. Sun is draining"):
                        S("往右，趁日潮没退快去月盘","Right to Moon. Sun is draining"),Call.Now);
            case TaskKind.Letter:
                return Unit(Crossing.Offshore?S("回信","Mail"):S("试寄","Trial"),at?q.Cue:S("回到起点，在灯下读信","Read the reply under the lantern"),
                    load, at ? Call.Hold : Call.Go, 0, 1);
            default: return Unit(S("航程", "Course"), q.Cue, f);
        }
    }
}
