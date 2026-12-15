using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public sealed class PostHand : ModPlayer
{
    // Authority: one short, in-memory performance per player. The client's
    // presentation clock is deliberately separate from the server's lock.
    internal Point Address;
    internal int Route = -1, Time, Wait, Step, Teach;
    internal bool Clean;
    internal int Outbound;
    internal Point Stage;
    internal int Track = -1, Age, Answer, Since, Pulse = -1, PulseAge, SentAge, Action;
    internal bool Assisted, Twin;
    int record = -1, playAge, replayWait;
    Vector2 cabinet;

    internal void ClearPhrase()
    {
        Route = -1; Address = default; Step = Teach = Time = 0; Clean = true;
    }
    void ClearAll()
    {
        ClearPhrase();
        Wait = Outbound = replayWait = SentAge = 0;
        Track = Pulse = record = -1;
    }
    public override void OnEnterWorld() => ClearAll();
    public override void UpdateDead() => ClearAll();

    internal void Replay(int tune, Vector2 at)
    {
        if (replayWait > 0 || Track >= 0 && SentAge == 0) return;
        record = tune;
        playAge = 0;
        replayWait = IsletPost.PreviewTicks(tune);
        cabinet = at;
        IsletPost.PrintLetter(tune);
    }

    internal void Begin(Point o, int tune)
    {
        Stage = o; Track = tune; record = Pulse = -1;
        Age = Answer = SentAge = Since = Action = 0;
        Assisted = Twin = false;
    }

    internal void Ring(int n, bool twin = false)
    {
        if (Track < 0) return;
        Pulse = n;
        Twin = twin;
        PulseAge = 0;
        Vector2 where = Stage.ToVector2() * 16f + new Vector2(24 + n * 48, 82);
        IsletPost.Play(Track, n, where);
    }

    // Advancing these timers in PostUpdate (not draw) also works with skipped
    // frames or an open map. Preview ticks are the same at every frame rate.
    public override void PostUpdate()
    {
        if (Wait > 0) Wait--;
        if (Teach > 0) Teach--;
        if (Time > 0 && (--Time <= 0 || !IsletPost.InEarshot(Player, Address))) ClearPhrase();
        if (Main.dedServ || Player.whoAmI != Main.myPlayer) return;
        if (Outbound > 0) Outbound--;
        if (replayWait > 0) replayWait--;
        if (record >= 0)
        {
            int n = IsletPost.Attack(record, ++playAge);
            if (n >= 0) IsletPost.Play(record, n, cabinet);
            if (playAge >= IsletPost.PreviewTicks(record)) record = -1;
        }
        if (Track < 0) return;
        if (SentAge > 0)
        {
            if (++SentAge > 96) { Track = -1; SentAge = 0; }
            return;
        }
        if (++Since >= 3600 || !IsletPost.InEarshot(Player, Stage)) { Track = -1; return; }
        PulseAge++;
        int cue = IsletPost.Attack(Track, ++Age);
        if (cue >= 0) Ring(cue, IsletPost.Broad(Track, Age));
        if (Twin && PulseAge == 12 && Age < IsletPost.PreviewTicks(Track))
            IsletPost.QuietEcho(Track, Pulse, Stage);
        if (Age == IsletPost.PreviewTicks(Track))
        {
            Since = 0;
            CombatText.NewText(Player.Hitbox, IsletPost.Tint(Track / 2), Atlas.L("轮到你了", "Your turn"));
        }
    }
}

public sealed partial class IsletPost
{
    // No absolute pitch or tight timing is required. Short and long strokes
    // vary for each postcard; responses only check the order of the bells.
    static readonly string[] Calls =
    {
        "0121", "2101", "20121", "12012", "1021", "2010", "2101202", "2012102"
    };
    static readonly string[] Durations =
    {
        "1102", "0112", "20102", "01112", "0202", "2020", "1010012", "0102012"
    };
    // The bellkeeper's call and the expected reply are deliberately distinct:
    // swallows imitate, lanterns reflect, whales sustain, planets turn. Keep
    // this transformation on the authority, never a client-submitted answer.
    static readonly string[] Tunes = MakeReplies();
    static string[] MakeReplies()
    {
        string[] result = new string[8];
        for (int tune = 0; tune < 8; tune++)
        {
            string call = Calls[tune], answer = "";
            for (int k = 0; k < call.Length; k++)
            {
                switch (tune / 2)
                {
                    case 0: answer += call[k]; break;
                    case 1: answer += call[call.Length - k - 1]; break;
                    case 2:
                        answer += call[k];
                        if (Durations[tune][k] == '2') answer += call[k];
                        break;
                    case 3:
                        int step = tune == 6 ? 1 : 2;
                        answer += (char)('0' + (call[k] - '0' + step) % 3);
                        break;
                }
            }
            result[tune] = answer;
        }
        return result;
    }

    internal static string Rule(int tune) => tune switch
    {
        0 or 1 => Atlas.L("燕子学舌：照原顺序右键拨铃。", "Imitate the swallow: right-click the bells in the order heard."),
        2 or 3 => Atlas.L("水面倒影：从最后一声开始，倒序拨铃。", "Reflected lanterns: play the last bell first and work backwards."),
        4 or 5 => Atlas.L("长鲸换气：单音敲一下，双音符同一枚铃敲两下。", "Whale song: strike once for a single mark, twice on the same bell for a pair."),
        6 => Atlas.L("白昼顺行：每声向右移一铃。左→中，中→右，右→左。", "Day orbit: move one bell right. Left to centre, centre to right, right to left."),
        _ => Atlas.L("入夜逆行：每声向左移一铃。左→右，中→左，右→中。", "Night orbit: move one bell left. Left to right, centre to left, right to centre.")
    };
    const int Lead = 54;
    public static string Phrase(int tune) => Tunes[tune];
    static int Gap(int tune, int n) => 17 + 6 * (Durations[tune][n] - '0');
    public static int PreviewTicks(int tune)
    {
        int total = Lead;
        for (int j = 0; j < Calls[tune].Length; j++) total += Gap(tune, j);
        return total;
    }
    internal static int Attack(int tune, int tick)
    {
        int beat = Lead;
        for (int j = 0; j < Calls[tune].Length; j++)
        {
            if (beat == tick) return Calls[tune][j] - '0';
            beat += Gap(tune, j);
        }
        return -1;
    }
    internal static bool InEarshot(Player p, Point o) =>
        Vector2.DistanceSquared(p.Center, o.ToVector2() * 16 + new Vector2(72, 88)) < 320 * 320;

    internal static bool Broad(int tune, int tick)
    {
        if (tune / 2 != 2) return false;
        int beat = Lead;
        for (int j = 0; j < Calls[tune].Length; j++)
        {
            if (beat == tick) return Durations[tune][j] == '2';
            beat += Gap(tune, j);
        }
        return false;
    }

    static readonly SoundStyle?[] Chimes = new SoundStyle?[24];
    static SoundStyle Voice(string key, float volume) => new SoundStyle("Aftertides/Sounds/Islets/" + key)
    {
        Volume = volume, PitchVariance = 0, MaxInstances = 2, SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest
    };
    internal static void Play(int tune, int n, Vector2 pos)
    {
        if (Main.dedServ) return;
        var voice = Chimes[3 * tune + n] ??= Voice("Note" + tune + n, .58f);
        SoundEngine.PlaySound(voice, pos);
        if (!Glass.Quiet) Ink.Burst(pos, Tint(tune / 2), 5, 1.4f);
    }

    internal static void QuietEcho(int tune, int n, Point origin)
    {
        if (Main.dedServ || n < 0) return;
        var where = origin.ToVector2() * 16 + new Vector2(24 + n * 48, 82);
        SoundEngine.PlaySound(Voice("Note" + tune + n, .29f), where);
    }

    static string Bell(int n) => n switch
    {
        0 => Atlas.L("左铃", "Left"), 1 => Atlas.L("中铃", "Centre"), _ => Atlas.L("右铃", "Right")
    };
    internal static void PrintLetter(int tune) =>
        Main.NewText(AddressName(tune) + "  " + Letter(tune), Tint(tune / 2));

    static void Show(Player p, Point o, int tune, int step, int flags)
    {
        if (Main.dedServ || p.whoAmI != Main.myPlayer) return;
        var h = p.GetModPlayer<PostHand>();
        int action = flags & 7;
        if (action == Listen)
        {
            h.Begin(o, tune);
            h.Answer = step;
            Main.NewText(AddressName(tune) + "  " + Rule(tune), Tint(tune / 2));
            CombatText.NewText(p.Hitbox, Tint(tune / 2), Atlas.L("先听铃", "Listen"));
            return;
        }
        if (h.Track != tune || h.Stage != o)
        {
            h.Begin(o, tune);
            h.Age = PreviewTicks(tune);
        }
        h.Action = action;
        h.Age = Math.Max(h.Age, PreviewTicks(tune));
        h.Since = 0;
        h.Answer = step;
        if (action == Miss)
        {
            h.Assisted = true;
            SoundEngine.PlaySound(Voice("Paper", .34f), p.Center);
            CombatText.NewText(p.Hitbox, Tint(tune / 2), Bell(Tunes[tune][step] - '0'));
            return;
        }
        h.Assisted = false;
        if (action == Right) { h.Ring(Tunes[tune][Math.Max(0, step - 1)] - '0'); return; }

        h.Ring(Tunes[tune][^1] - '0');
        h.SentAge = 1;
        h.Answer = Tunes[tune].Length;
        SoundEngine.PlaySound(Voice("Seal", .50f), p.Center);
        if (!Glass.Quiet) Ink.Burst(o.ToVector2() * 16 + new Vector2(72, 20), Tint(tune / 2), 13, 2.8f);
        bool perfect = (flags & Perfect) != 0;
        CombatText.NewText(p.Hitbox, Tint(tune / 2), perfect ?
            Atlas.L("一气呵成 · 6 分钟", "Perfect · 6 min") : Atlas.L("捎信风 · 3 分钟", "Letterwind · 3 min"));
        if ((flags & (First | Parcel)) == 0) return;
        PrintLetter(tune);
        string receipt = (flags & First) != 0 ? Atlas.L($"新邮戳 {Stamps}/8", $"New postmark {Stamps}/8") :
            Atlas.L("回访", "Return visit");
        if ((flags & Parcel) != 0) receipt += Atlas.L(" · 收到远征包裹", " · Expedition parcel delivered");
        if ((flags & Last) != 0) receipt += Atlas.L(" · 脚系红绳的信燕回来了！", " · The red-thread swallow is home!");
        Main.NewText(receipt, Tint(tune / 2));
    }

    static bool Active(PostHand h, Point o, int shore) =>
        h.Track >= 0 && h.Track / 2 == shore && h.Stage == o;
    internal static string Hover(Point origin, int shore, bool envelope)
    {
        var h = Main.LocalPlayer.GetModPlayer<PostHand>();
        int phase = 2 * shore + (Main.dayTime ? 0 : 1);
        if (!Active(h, origin, shore) || h.SentAge > 0)
        {
            string action = !Has(phase) ? Atlas.L("右键听铃", "Right-click to listen") :
                MissingParcel(phase) ? Atlas.L("右键取件", "Right-click for parcel") : Atlas.L("右键重奏", "Right-click to replay");
            return AddressName(phase) + " · " + action;
        }
        if (h.Age < PreviewTicks(h.Track))
            return h.Pulse < 0 ? Atlas.L("先听一遍", "Listen first") :
                Atlas.L("听铃 · ", "Listen · ") + Bell(h.Pulse) + (h.Twin ? " ×2" : "");
        if (envelope) return Atlas.L("右键信封重听，保留进度", "Right-click the letter to listen again");
        string prompt = h.Assisted || h.Since >= 145 ? Bell(Tunes[h.Track][h.Answer] - '0') :
            Atlas.L("右键回应", "Right-click to answer");
        return $"{prompt}  {h.Answer}/{Tunes[h.Track].Length}";
    }

    // A tiny, shape-coded score above the roof, not a global HUD. Muted play
    // is supported: each note shows its own position, then becomes a filled pip.
    internal static void DrawRoute(SpriteBatch b, Point origin, int shore)
    {
        if (Main.dedServ || Main.gameMenu || Main.myPlayer >= Main.maxPlayers) return;
        var p = Main.LocalPlayer;
        if (!p.active || p.dead || !InEarshot(p, origin)) return;
        var h = p.GetModPlayer<PostHand>();
        var center = origin.ToVector2() * 16 + new Vector2(72, -17) - Main.screenPosition +
            (Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange));
        int tune = 2 * shore + (Main.dayTime ? 0 : 1);
        bool active = Active(h, origin, shore);
        var tex = Ink.Art("Islets/Signs");
        void Mark(int k, float x, float y, float scale = 1f, float alpha = 1f)
        {
            var at = center + new Vector2((int)MathF.Round(x), (int)MathF.Round(y));
            b.Draw(tex, at, new Rectangle(k * 24, 0, 24, 24), Color.White * alpha,
                0f, new Vector2(12), scale, SpriteEffects.None, 0f);
        }
        Mark(Has(2 * shore) ? 1 : 0, -53, 0);
        Mark(Has(2 * shore + 1) ? 3 : 2, 53, 0);
        if (!active)
        {
            Mark(!Has(tune) || MissingParcel(tune) ? 4 : 11, 0,
                2 * MathF.Sin(Main.GlobalTimeWrappedHourly * 3.2f));
            return;
        }
        if (h.SentAge > 0)
        {
            float z = h.SentAge / 96f;
            Mark(4, 76 * z * z, -52 * z - 9 * MathF.Sin(z * MathHelper.Pi),
                1f, Math.Min(1, (1f - z) * 3));
            return;
        }
        int len = Tunes[h.Track].Length;
        bool listening = h.Age < PreviewTicks(h.Track);
        for (int n = 0; n < len; n++)
            Mark(n < h.Answer ? 7 : (n == h.Answer && !listening ? 8 : 6), 11 * (n - (len - 1) * .5f), 0);
        int cue = !listening && (h.Assisted || h.Since >= 145) ? Tunes[h.Track][h.Answer] - '0' :
            (h.PulseAge < (listening ? (h.Twin ? 26 : 17) : 11) ? h.Pulse : -1);
        if (cue < 0) return;
        float dx = (cue - 1) * 48;
        var tone = Tint(shore);
        if (!Glass.Quiet) Ink.Haze(b, center + new Vector2(dx, -24), tone, .31f, 24f);
        float height = -24 - 2 * MathF.Sin(Main.GlobalTimeWrappedHourly * 7);
        if (listening && h.Twin)
        {
            Mark(11, dx - 9, height, .8f);
            Mark(11, dx + 9, height - 3, .8f);
        }
        else Mark(listening ? 11 : 5, dx, height);
    }
}
