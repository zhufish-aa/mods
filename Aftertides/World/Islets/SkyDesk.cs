using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using Terraria;
using Terraria.GameContent;
using Terraria.ID;
using Terraria.UI;
using static Aftertides.Atlas;
using static System.MathF;

namespace Aftertides;

// The itinerary is modal only over the desk. During a crossing the chart
// occupies the top of the screen; the actual character must be free to walk.
public sealed partial class SkyRelay
{
    static bool desk, held, lettingGo, firstLanding;
    internal static bool LedgerVisible=>desk;
    static int deskShore, page, finale = -1, bowl = -1, awaiting, noteTime;
    static Point deskAt;
    static SkyMove message;
    static float scale;
    static int left, top;
    static readonly Color Fabric = new(14, 29, 46);
    static readonly Color Canvas = new(23, 45, 63);
    static readonly Color WireEdge = new(73, 102, 112);
    static readonly Color Parchment = new(255, 231, 175);
    static readonly Color Newsprint = new(224, 242, 234);
    static readonly Color Fog = new(160, 191, 203);
    static readonly Color Wake = new(131, 232, 196);
    static readonly Color Rust = new(255, 158, 125);
    static SpriteBatch Batch => Main.spriteBatch;
    static float Clock => Main.GlobalTimeWrappedHourly;
    static int Frame(int offset = 0) => ((int)(Clock * 6) + offset) & 7;

    internal static bool AtDesk(Point origin, int i, int j)
    {
        if (Main.dedServ || Main.myPlayer >= Main.maxPlayers || j != origin.Y + 7 ||
            Math.Abs(i - origin.X - 4) < 2) return false;
        var h = Main.LocalPlayer.GetModPlayer<PostHand>();
        return h.Track < 0 || h.SentAge > 0 || h.Stage != origin;
    }
    internal static string Sign() => Caption + " · " + NextLine();

    static void HideDesk()
    {
        desk = firstLanding = false;
        deskAt = default; awaiting = noteTime = 0;
        bowl = finale = -1;
        message = SkyMove.None;
    }
    static void CloseDesk(SkyCrew h)
    {
        if (h.Mission >= 0) ClickMove(Stop);
        HideDesk();
        lettingGo = true;
    }
    internal static void OpenDesk(Point o, int shore)
    {
        if (Main.netMode == NetmodeID.Server || desk) return;
        var p = Main.LocalPlayer;
        if (!Alive(p) || !Nearby(p, o) || p.GetModPlayer<HomeGuide>().Leg >= 0) return;
        if (Atlas.Busy() || Crossing.Running)
        {
            Main.NewText(L("海面平静后再来接候鸟吧。", "Return for the flock when the sea is calm."), Parchment);
            return;
        }
        HideDesk();
        var h = p.GetModPlayer<SkyCrew>();
        desk = held = true; lettingGo = false;
        deskAt = o; deskShore = shore; page = Math.Min(3, Next());
        if (Next() == 4 && h.Style >= 0) page = h.Style / 2;
        Main.playerInventory = false;
        p.mouseInterface = true;
        Mark(o, shore);
    }

    static void Notice(SkyCrew h, SkyMove answer)
    {
        awaiting = 0;
        if (answer == SkyMove.Cancel) { HideDesk(); return; }
        if (!desk)
        {
            if (answer == SkyMove.Start && h.Mission >= 0) ClickMove(Stop);
            return;
        }
        message = answer; noteTime = 128;
        if (answer is SkyMove.Won or SkyMove.Fresh)
        {
            firstLanding = answer == SkyMove.Fresh;
            finale = h.Worn;
        }
        if (answer != SkyMove.Denied) bowl = -1;
        if (!Main.dedServ && answer is SkyMove.Start or SkyMove.Advance or SkyMove.Won or SkyMove.Fresh or SkyMove.Wear)
        {
            int pitch = answer is SkyMove.Won or SkyMove.Fresh ? 5 : 1 + h.Step % 4;
            Soundboard.Chime(Apron(deskAt), pitch);
        }
    }

    public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers)
    {
        int i = layers.FindIndex(x => x.Name == "Vanilla: Mouse Text");
        if (i < 0) i = layers.Count;
        layers.Insert(i, new LegacyGameInterfaceLayer("Aftertides: Swallow Route", DrawSky, InterfaceScaleType.UI));
    }
    public override void UpdateUI(GameTime gameTime)
    {
        if (Main.gameMenu || Main.myPlayer >= Main.maxPlayers) return;
        var p = Main.LocalPlayer;
        if (lettingGo)
        {
            if (Main.mouseLeft || Main.mouseRight) p.mouseInterface = true;
            else lettingGo = false;
        }
        if (!desk) return;
        if (awaiting > 0) awaiting--;
        if (noteTime > 0) noteTime--;
        if (!Alive(p) || !Nearby(p, deskAt) || Main.mapFullscreen || Main.keyState.IsKeyDown(Keys.Escape) ||
            Crossing.Running || Atlas.Busy() || !Main.tile[deskAt.X, deskAt.Y].HasUnactuatedTile)
        {
            CloseDesk(p.GetModPlayer<SkyCrew>());
            return;
        }
        p.mouseInterface = true;
    }

    static bool DrawSky()
    {
        if (!desk || Main.gameMenu || Main.myPlayer >= Main.maxPlayers) return true;
        // Only one foreground page receives a gesture, even on the closing
        // edge of the Atlas. The active puzzle and all its variables stay put.
        if(TideHud.ShoreCovered){held=Main.mouseLeft;return true;}
        var p = Main.LocalPlayer;
        p.mouseInterface = true;
        var h = p.GetModPlayer<SkyCrew>();
        bool click = Main.mouseLeft && !held && awaiting == 0 && h.Cool == 0 && !Main.gamePaused;
        held = Main.mouseLeft;
        DrawLedger(h, deskShore, page, finale, click);
        return true;
    }

    // All coordinates below are UI-space, including Main.mouseX/Y inside the
    // UI layer. Scale once, allowing small modes and the user's UI scale.
    static void Place(int w, int h, bool atTop)
    {
        int sw = Main.screenWidth, sh = Main.screenHeight;
        scale = Min(1.13f, Min((sw - 22f) / w, (sh * (atTop ? .49f : 1f) - 16f) / h));
        scale = Max(.34f, scale);
        left = (sw - (int)(w * scale)) / 2;
        top = atTop ? 8 : (sh - (int)(h * scale)) / 2;
    }
    static Vector2 U(float x, float y) => new(left + x * scale, top + y * scale);
    static Rectangle Box(int x, int y, int w, int h) => new(left + (int)Round(x * scale), top + (int)Round(y * scale),
        Math.Max(1, (int)Ceiling(w * scale)), Math.Max(1, (int)Ceiling(h * scale)));
    static bool Over(int x, int y, int w, int h) => Box(x, y, w, h).Contains(Main.mouseX, Main.mouseY);
    static void Surface(TideHud.Plate kind,int x,int y,int w,int h,float opacity=1)
        => TideHud.Surface(Batch,Box(x,y,w,h),scale,kind,Color.White*opacity);

    static void Bezel(int x,int y,int w,int h,Color tint)
    {
        var center=U(x+w*.5f,y+h*.5f);
        Batch.Draw(TideHud.Station,center,new Rectangle(2,334,78,78),tint,0,
            new Vector2(39),new Vector2(w/72f,h/72f)*scale,SpriteEffects.None,0);
    }

    static void Impression(TideHud.Enamel mark,int x,int y,float width)
        => TideHud.Insignia(Batch,mark,U(x,y),width*scale);

    static void Label(string line, float x, float y, float limit, float size, Color color, float align = 0)
    {
        if (string.IsNullOrEmpty(line) || limit <= 0) return;
        float width = FontAssets.MouseText.Value.MeasureString(line).X;
        float use = Min(size, limit / Max(1, width)) * scale;
        Utils.DrawBorderString(Batch, line, U(x, y), color, use, align, 0);
    }
    static void Wrap(string text, int x, int y, int width, float size, Color c, int lineHeight = 20)
    {
        var face = FontAssets.MouseText.Value;
        if (face.MeasureString(text).X * size <= width) { Label(text, x, y, width, size, c); return; }
        int pivot = 0, best = int.MaxValue;
        for (int k = 1; k < text.Length - 1; k++)
        {
            if (!Atlas.Zh && text[k] != ' ') continue;
            if (Atlas.Zh && "，。；：！？、".Contains(text[k])) continue;
            // Keep paired Chinese terms intact by preferring the nearest
            // clause boundary. English still breaks only at spaces.
            int penalty = Math.Abs(2 * k - text.Length);
            if (Atlas.Zh && !"，。；：！？、".Contains(text[k - 1])) penalty += text.Length;
            if (penalty < best) { pivot = k; best = penalty; }
        }
        if (pivot == 0) { Label(text, x, y, width, size, c); return; }
        Label(text[..pivot], x, y, width, size, c);
        Label(text[pivot..].TrimStart(), x, y + lineHeight, width, size, c);
    }
    static void Glyph(SpriteBatch b, int n, Vector2 pos, float size = 1, float a = 1, bool flip = false)
    {
        b.Draw(Ink.Art("Islets/Relay/Kites"), pos, new Rectangle(n % 8 * 32 + 2, n / 8 * 32 + 2, 28, 28),
            Color.White * a, 0, new Vector2(14), size, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }
    static void Stamp(int n, float x, float y, float size = 1, float a = 1) => Glyph(Batch, n, U(x, y), scale * size, a);
    static void Resident(SpriteBatch b, int r, Vector2 p, int tick, float size, float alpha = 1, bool flip = false)
    {
        b.Draw(Ink.Art("Islets/Relay/Flock"), p, new Rectangle(88 * (tick & 7), 68 * r, 88, 68),
            Color.White * alpha, 0, new Vector2(44, 34), size, flip ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
    }
    static void Casement(int r, int x, int y, float zoom, float a = 1)
    {
        int w = (int)(308 * zoom), h = (int)(96 * zoom);
        Batch.Draw(Ink.Art("Islets/Relay/Windows"), Box(x, y, w, h), new Rectangle(308 * (r % 2), 96 * (r / 2), 308, 96), Color.White * a);
        float time = Glass.Quiet ? 0 : Clock;
        float travel = r switch { 0 => 30, 4 or 5 => 21, 3 => 11, _ => 3 };
        Vector2 pivot = U(x + (154 + travel * Sin(time * .91f + r)) * zoom, y + (46 + 4 * Sin(time * 1.7f + r)) * zoom);
        Resident(Batch, r, pivot, Frame(r), scale * zoom * 1.12f, a);
        Surface(TideHud.Plate.Rim,x-1,y-1,w+2,h+2,.8f);
    }
    static bool Button(string caption, int x, int y, int w, int h, bool click, Color color, bool enabled = true, bool focus = false)
    {
        bool over = enabled && Over(x, y, w, h);
        if(caption=="X")
        {
            float diameter=Min(w,h)+1;
            Batch.Draw(TideHud.Station,U(x+w*.5f,y+h*.5f),new Rectangle(over?146:104,260,34,34),
                Color.White,0,new Vector2(17),scale*diameter/34f,SpriteEffects.None,0);
        }
        else
        {
            var plate=!enabled?TideHud.Plate.Locked:over?TideHud.Plate.Hover:focus?TideHud.Plate.Chosen:TideHud.Plate.Key;
            Surface(plate,x,y,w,h);
            Label(caption,x+w/2f,y+(h-21)/2f+2,w-14,.89f,
                enabled?over?Color.White:color:Fog*.76f,.5f);
        }
        return over && click;
    }
    static void Sheet(int w,int h,Color edge)
    {
        Surface(TideHud.Plate.Underlay,3,5,w,h,.6f);
        Surface(TideHud.Plate.Sheet,0,0,w,h);
        TideHud.Surface(Batch,Box(0,0,w,h),scale,TideHud.Plate.Rim,Color.Lerp(Color.White,edge,.12f));
    }

    static void DrawLedger(SkyCrew h, int shore, int chapter, int ending, bool click)
    {
        if (h.Mission >= 0) { DrawPlay(h, click); return; }
        Place(696, 438, false);
        var color = IsletPost.Tint(chapter);
        Sheet(696, 438, color);
        Impression(TideHud.Enamel.Swallow,36,25,34);
        if (Homeflight.Knotted && Next() == 4) HomeBoat(Batch, U(348, 24), scale * .45f, Clock);
        Label(Caption, 63, 14, 252, 1.1f, Parchment);
        Label(IsletPost.NameOf(shore) + "  ·  " + Next() + "/4", 624, 15, 275, .91f, Fog, 1);
        if (Button("X", 644, 12, 34, 27, click, Rust)) { CloseDesk(h); return; }
        for (int k = 0; k < 4; k++)
        {
            string flag = Choice(k) >= 0 ? L("已归 · ","Home · ") : (k + 1) + "  ";
            if (Button(flag + RingName(k), 20 + k * 165, 48, 160, 35, click, IsletPost.Tint(k), true, chapter == k))
            {
                page = k; finale = -1; noteTime = 0;
                return;
            }
        }
        if ((uint)ending < 8)
        {
            DrawEnding(ending, click);
            return;
        }
        Impression(TideHud.Enamel.Letter,36,103,28);
        Label(LetterFrom(chapter), 61, 94, 615, .92f, Newsprint);
        for (int k = 0; k < 2; k++)
        {
            int x = 20 + k * 336, route = chapter * 2 + k;
            bool known = Solved(route), home = Choice(chapter) == route, active = h.Style == route;
            bool inspecting=known && Over(x+6,129,308,96);
            Surface(home?TideHud.Plate.Selected:inspecting?TideHud.Plate.Hover:TideHud.Plate.Turned,x,123,320,244);
            Casement(route, x + 6, 129, 1, Ready(chapter) ? 1 : .62f);
            if (known)
            {
                Surface(TideHud.Plate.Locked,x+10,132,36,31,.94f);
                Stamp(home ? 18 : 17, x + 28, 147,.83f);
                if(inspecting) Impression(TideHud.Enamel.Letter,x+285,200,39);
                if (click && Over(x + 6, 129, 308, 96))
                {
                    firstLanding = home; finale = route;
                    return;
                }
            }
            Label(Course(route), x + 12, 231, 188, .95f, color);
            Label(Pennant(route), x + 308, 232, 104, .84f, active ? Wake : Parchment, 1);
            Label(Errand(route), x + 12, 256, 296, .84f, Newsprint);
            Wrap(Aftertides.Bound + " · " + Practise(route), x + 12, 280, 296, .79f, Fog, 19);
            bool available = Ready(chapter);
            string sail = available ? known ? L("重走", "Replay") : L("启程", "Set out") : L("未抵达", "Not here yet");
            if (Button(sail, x + 10, 326, known ? 136 : 300, 31, click, color, available))
            {
                Order(false, route);
                return;
            }
            if (known && Button(active ? L("收起引航", "Stow guide") : L("选作引航", "Take guide"),
                x + 154, 326, 156, 31, click, active ? Wake : Parchment, available, active))
            {
                Order(true, active ? -1 : route);
                return;
            }
        }

        if (Next() == 4) { DrawReturnFooter(h, click); return; }
        string foot = !Ready(chapter) ? LockText(chapter) : Choice(chapter) >= 0 ?
            Dwelling(Choice(chapter)) + " · " + IsletPost.NameOf(Home(chapter)) +
                L("   点已走过的插画重读结局。", "   Select a finished picture to reread its ending.") :
            L("首次走通的分支在此安家，决定下段支援。另一路仍可重走，解锁引航。",
              "The first ending settles here and helps next chapter. Both guides can be learned.");
        if (noteTime > 0 && message == SkyMove.Denied) foot = Feedback(message, 0);
        Label(foot, 22, 378, 650, .85f, Ready(chapter) ? Fog : Rust);
        Label(Aftertides.Bound + " · " + Pennant(h.Style) + L("   仅接可答音符，光束与花种照常躲避。", "   Ordinary notes only. Dodge beams and seeds as usual."),
            22, 404, 650, .88f, h.Style >= 0 ? Wake : Parchment);
    }

    static void DrawEnding(int r, bool click)
    {
        var tint = IsletPost.Tint(r / 2);
        Surface(TideHud.Plate.Selected,111,94,474,156);
        Casement(r, 117, 100, 1.5f);
        Impression(TideHud.Enamel.Letter,571,229,56);
        string home = firstLanding ? L("安家于", "Settled at ") + IsletPost.NameOf(Home(r / 2)) : L("另一条航线", "Another passage");
        Label(Dwelling(r) + " · " + home, 348, 254, 620, 1.06f, tint, .5f);
        Wrap(Ending(r), 56, 289, 584, .95f, Newsprint, 23);
        Label(Pennant(r) + " · " + Practise(r), 56, 347, 584, .85f, Parchment);
        if (Button(L("收好航海札记", "Keep this entry"), 229, 384, 238, 36, click, tint, true, true))
        {
            finale = -1; noteTime = 0;
        }
    }
}
