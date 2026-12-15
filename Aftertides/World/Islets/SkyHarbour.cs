using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;

namespace Aftertides;

public sealed partial class SkyRelay
{
    static bool FreeSky(Vector2 at, float size)
    {
        int x0 = (int)((at.X - 44 * size) / 16), y0 = (int)((at.Y - 34 * size) / 16);
        int x1 = (int)((at.X + 44 * size) / 16), y1 = (int)((at.Y + 34 * size) / 16);
        if (!WorldGen.InWorld(x0, y0, 5) || !WorldGen.InWorld(x1, y1, 5)) return false;
        for (int x = x0; x <= x1; x++)
            for (int y = y0; y <= y1; y++)
            {
                var t = Main.tile[x, y];
                if (t.HasTile || t.WallType != 0 || t.LiquidAmount > 0) return false;
            }
        return true;
    }

    internal static void DrawHarbour(SpriteBatch b, Point origin, int shore)
    {
        if (Main.gameMenu || Main.dedServ || Main.myPlayer >= Main.maxPlayers) return;
        DrawCommunity(b, origin, shore, Main.LocalPlayer);
    }

    static void DrawCommunity(SpriteBatch b, Point origin, int shore, Player p)
    {
        var h = p.GetModPlayer<SkyCrew>();
        var bell = p.GetModPlayer<PostHand>();
        bool music = bell.Track >= 0 && bell.Stage == origin && bell.SentAge == 0;
        bool atWork = h.Mission >= 0 && h.Place == origin;
        bool close = IsletPost.InEarshot(p, origin);
        var roof = origin.ToVector2() * 16 + new Vector2(72, 0);
        var view = Main.screenPosition - (Main.drawToScreen ? Vector2.Zero : new Vector2(Main.offScreenRange));
        DrawQuay(b, origin, shore, view);
        int pending = Next();
        float t = Glass.Quiet ? 0 : Clock;
        if (close && !music && p.GetModPlayer<HomeGuide>().Leg < 0)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                // These are the actual bottom-corner hit zones. Never put a
                // guide over a bell while a phrase is being answered.
                int icon = atWork && h.Mission < 2 ? (side == -1 ? 14 : 15) : 0;
                if (atWork && h.Mission is 4 or 5 && side == (h.Mission == 4 ? -1 : 1)) icon = 12;
                var where = roof - view + new Vector2(side * 52, 116);
                if (atWork && Lane(p, origin) == side)
                    Ink.Line(b, where + new Vector2(-15, 10), where + new Vector2(15, 10), 2f, Wake);
                Glyph(b, icon, where, .71f, Ready(pending) || atWork ? 1f : .81f, side == 1 && icon == 0);
            }
            if (atWork && h.Mission < 2 && Lane(p, origin) == 0)
                Ink.Line(b, roof - view + new Vector2(-17, 126), roof - view + new Vector2(17, 126), 2f, Wake);
        }

        bool registered = IsletPost.Origin(shore) == origin;
        for (int k = 0; k < 4; k++)
        {
            int route = Choice(k);
            if (route < 0) continue;
            bool settled = registered && Home(k) == shore;
            int side = (k & 1) == 0 ? -1 : 1;
            float rhythm = t * (.83f + .11f * k) + shore * 1.7f + k;
            // The existing wing murals extend 80 px above the roof despite
            // having no tiles there. Give the fleet its own unobstructed tier.
            float reach = k < 2 ? 136 : 244;
            float y = k < 2 ? -126 : -138;
            if (!settled)
            {
                // One shared flock. Each port gets calls from its neighbours;
                // the family that settled here stays even between visits.
                float loop = (t + 4.7f * shore + k * 6f) % 24f;
                if (Glass.Quiet || loop > 7) continue;
                float drift = loop / 7f;
                var guest = roof + new Vector2(side * (226 - drift * 452), -213 + 15 * Sin(drift * PI));
                if (FreeSky(guest, .52f))
                    Resident(b, route, guest - view, Frame(k * 2), .52f, .78f * Min(1f, Sin(drift * PI) * 3f), side > 0);
                continue;
            }
            Vector2 at = roof + new Vector2(side * reach, y);
            bool turn = false;
            switch (route)
            {
                case 0:
                    at.X += 12 * Sin(rhythm); at.Y += 6 * Sin(rhythm * 2);
                    turn = Cos(rhythm) < 0;
                    break;
                case 1: at.Y += 3 * Cos(rhythm); break;
                case 2: at.Y += 2 * Sin(rhythm); break;
                case 3: at.X += 12 * Cos(rhythm); at.Y += 4 * Sin(rhythm * 2); break;
                case 4: at.X += 11 * Cos(rhythm * .7f); at.Y += 11 * Sin(rhythm); break;
                case 5: at.X += 6 * Sin(rhythm); at.Y += 12 * Cos(rhythm * .67f); break;
                case 6: at.Y += 5 * Cos(rhythm); break;
                case 7: at.X += 5 * Cos(rhythm); at.Y += 7 * Sin(rhythm); break;
            }
            at = new Vector2(Round(at.X), Round(at.Y));
            if (!FreeSky(at, .93f)) continue;
            var pos = at - view;
            Resident(b, route, pos, Frame(k + shore), .93f, 1, turn);
            if (Glass.Quiet) continue;
            switch (route)
            {
                case 0:
                    if (Main.dayTime) Glyph(b, 19, pos + new Vector2(turn ? -36 : 36, -17 + 4 * Sin(t * 5)), .69f, 1, turn);
                    break;
                case 1:
                    if (!Main.dayTime) Glyph(b, 21, pos + new Vector2(15 * Cos(t), 22), .50f);
                    break;
                case 2:
                    var lantern = pos + new Vector2(5 * Sin(rhythm), -15);
                    Ink.Cross(b, lantern, Parchment, Main.dayTime ? 8 : 16, .64f, rhythm);
                    break;
                case 3:
                    Glyph(b, 21, pos + new Vector2(20 * Cos(rhythm), -20 + 3 * Sin(t * 4)), .44f, .92f);
                    break;
                case 4:
                case 5:
                    for (int n = 0; n < 3; n++)
                    {
                        float rise = (t * .55f + n / 3f) % 1;
                        Glyph(b, 6, pos + new Vector2(27 + 5 * Sin(rhythm + n), -7 - 20 * rise), .32f, Sin(PI * rise));
                    }
                    break;
                case 6:
                case 7:
                    int star = Main.dayTime ? 10 : 11;
                    Glyph(b, star, pos + new Vector2(33 * Cos(rhythm), 21 * Sin(rhythm)), .58f);
                    if (route == 7) Glyph(b, 19, pos - new Vector2(33 * Cos(rhythm), 21 * Sin(rhythm)), .66f);
                    break;
            }
        }

        if (!music && !atWork && pending == 4) ReturnVisit(b, origin, shore, roof, view, p);
        if (music || !atWork && !Ready(pending)) return;
        int visitor = atWork ? h.Mission : pending * 2 + (Main.dayTime ? 0 : 1);
        var centre = roof + new Vector2(0, -79);
        if (!atWork) centre.Y += 5 * Sin(t * 1.2f + shore);
        else if (visitor < 2) centre += new Vector2((h.Board.A - 3) * 11, (h.Board.B - 2) * 6);
        else if (visitor < 4) centre.X += 8 * Sin(h.Board.A);
        else if (visitor < 6) centre += new Vector2(40 * (visitor == 4 ? -1 : 1), -3 * h.Board.B);
        else centre.X += (SkyPlay.Stars[h.Board.A].X - 168) * .22f;
        float guestSize = atWork ? .86f : .68f;
        if (!FreeSky(centre, guestSize)) return;
        Resident(b, visitor, centre - view, Frame(shore), guestSize);
        if (atWork)
        {
            if (visitor is 4 or 5 && SkyPlay.Measured(visitor, h.Board))
                Glyph(b, 6, centre - view + new Vector2(0, 28), .59f);
            if (visitor is 6 or 7)
                Glyph(b, 19, centre - view + new Vector2(22, -14), .73f);
        }
        else Glyph(b, 0, centre - view + new Vector2(23, 10), .62f);
    }

    // Only the owner needs steering marks. All peers still receive the
    // host's normal projectile removals; the client never decides a catch.
    public override void PostDrawTiles()
    {
        if (Main.dedServ || Main.gameMenu || Main.mapFullscreen || Main.myPlayer >= Main.maxPlayers) return;
        var p = Main.LocalPlayer;
        if (!Alive(p)) return;
        var h = p.GetModPlayer<SkyCrew>();
        var nav = p.GetModPlayer<Navigator>();
        bool primed = h.Style >= 0 && nav.Solo >= 0 && nav.Charge >= Navigator.Full && nav.Rest == 0;
        if (h.Flight <= 0 && !primed) return;
        var b = Main.spriteBatch;
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, null, null, Main.GameViewMatrix.TransformationMatrix);
        if (h.Flight > 0) DrawTail(b, h, Main.screenPosition);
        else Resident(b, CounterRoute(p), p.Center - Main.screenPosition + new Vector2(35, p.height * .5f + 14), Frame(), .33f, .90f);
        b.End();
    }

    static void DrawTail(SpriteBatch b, SkyCrew h, Vector2 view)
    {
        var pin = h.Pin - view;
        var here = h.Player.Center - view;
        var tint = IsletPost.Tint(h.Song / 2);
        var arc = h.Shape();
        float fade = Min(1f, (h.Flight + 2f) / 10f);
        void Dashed(Vector2 a, Vector2 end)
        {
            float d = Vector2.Distance(a, end);
            int steps = Math.Clamp((int)(d / 14), 2, 48);
            for (int i = 0; i < steps; i++)
                Ink.Line(b, Vector2.Lerp(a, end, i / (float)steps), Vector2.Lerp(a, end, (i + .43f) / steps), 1.35f, tint * (.70f * fade));
        }
        void Ring(Vector2 centre, float rad, float opacity)
        {
            int n = rad > 60 ? 36 : 20;
            for (int i = 0; i < n; i++)
            {
                float a = i * MathHelper.TwoPi / n;
                Ink.Line(b, centre + a.ToRotationVector2() * rad, centre + (a + 4.8f / n).ToRotationVector2() * rad,
                    1.8f, tint * (opacity * fade));
            }
        }
        void Bright(Vector2 a, Vector2 end)
        {
            Ink.Line(b, a, end, 4f, Fabric * (.43f * fade));
            Ink.Line(b, a, end, 2f, tint * (.91f * fade));
            if (!Glass.Quiet) Ink.Line(b, a, end, Min(10, arc.Reach * .65f), Ink.Add(tint, .16f * fade));
        }
        void Emblem(Vector2 a) => Resident(b, h.Song, a, Frame(), .42f, fade, h.Face < 0);
        if (arc.Reach > 0 && h.Song != 1)
        {
            Bright(arc.A - view, arc.B - view);
            if (arc.Triangle)
            {
                Bright(arc.B - view, arc.C - view);
                Bright(arc.C - view, arc.A - view);
            }
        }
        switch (h.Song)
        {
            case 0:
                Glyph(b, 19, h.Bird - view, 1.11f, fade, h.Face == -1);
                break;
            case 1:
                Ring(pin, h.Stage == 0 ? 112 : h.Stage == 1 ? 54 : 125, h.Stage == 2 ? .90f : .56f);
                Emblem(pin);
                if (h.Stage == 1) Dashed(here, pin);
                break;
            case 2:
                var at = pin + new Vector2(144 * h.Face, 0);
                Emblem(at - Vector2.UnitY * 114);
                if (arc.Reach == 0) Dashed(at - Vector2.UnitY * 114, at + Vector2.UnitY * 114);
                break;
            case 3:
                if (h.Stage == 0)
                {
                    Ring(pin, 152, .36f); Dashed(here, pin);
                }
                else Glyph(b, 21, h.Nail - view, .8f, fade);
                Glyph(b, 21, pin, .8f, fade);
                break;
            case 4:
                if (arc.Reach > 0)
                {
                    Glyph(b, 6, arc.A - view, .71f, fade); Glyph(b, 6, arc.B - view, .71f, fade);
                }
                else Emblem(here - new Vector2(0, 55 * h.Gravity));
                break;
            case 5:
                if (h.Stage < 2)
                {
                    var deep = pin + new Vector2(0, 76 * h.Gravity);
                    Dashed(pin, deep);
                    Glyph(b, h.Stage == 0 ? 6 : 12, h.Stage == 0 ? deep : here + new Vector2(30, 0), .79f, fade);
                }
                else Emblem(h.Nail - view);
                break;
            case 6:
                if (h.Stage < 2)
                {
                    Dashed(h.NearStar - view, h.FarStar - view);
                    Glyph(b, h.Stage == 1 ? 17 : 10, h.NearStar - view, 1, fade);
                    Glyph(b, 10, h.FarStar - view, 1, fade);
                }
                else Emblem(pin);
                break;
            case 7:
                Glyph(b, 11, pin, 1, fade);
                if (h.Stage == 0) { Ring(pin, 114, .42f); Dashed(pin, here); }
                else
                {
                    Glyph(b, 10, h.Nail - view, 1, fade);
                    if (h.Stage == 1)
                    {
                        Dashed(pin, h.Nail - view);
                        Dashed(h.Nail - view, here);
                        Ring(h.Nail - view, 114, .4f);
                    }
                    else Glyph(b, 11, h.Knot - view, 1, fade);
                }
                break;
        }
    }
}
