using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static System.MathF;

namespace Aftertides;

public sealed partial class TideHud
{
    // Hand-drawn at the same 2x pixel grid as the shore props. Left: a local
    // beat/charge dial. Middle: the *objective* stamps. Right: expedition time
    // and the sail you are on course to earn. No flashing full-width panels.
    static readonly Color Honed = new(255,206,115), Cameo = new(255,236,182), Ember = new(255,146,117),
        Jade = new(128,239,203), Nickel = new(204,229,251), Copper = new(235,168,118);
    static int flight = -1, identity = -1, tick, lit, seal, oldGrade, pop, loss, stung, nearAt;
    const int CaseWidth = 448;
    const int Dia = 72;
    const int DialX = 49, DialY = 49, ClockX = 403;
    static readonly Vector2[] Marks = CompassTicks();
    static Vector2[] CompassTicks()
    {
        var points = new Vector2[Dia + 1];
        for (int j = 0; j <= Dia; j++)
        {
            float angle = MathHelper.TwoPi * j / Dia;
            points[j] = new(Sin(angle), -Cos(angle));
        }
        return points;
    }
    static void PlaceClock(int w, int h, bool result)
    {
        // Stay out of the hotbar and right-hand minimap even at 800x600.
        z = Math.Clamp(Math.Min(w / 1240f, h / 720f), .87f, 1.14f);
        int side = (int)(CaseWidth * z);
        int edge = Main.mapStyle == 1 ? Math.Min(w / 3, 269) : 32;
        ox = Math.Max(10, Math.Min((w - side) / 2, w - side - edge));
        if (Main.playerInventory && w > 1100) ox = Math.Min(w - side - edge, Math.Max(ox, 564));
        oy = result ? (int)(h * .192f) :
            w >= 1530 ? 18 : Math.Min(88, Math.Max(78, (int)(h * .115f)));
    }
    static void Patch(Texture2D chart, int ux, int uy, int sw, int sh, int x, int y, Color color)
    {
        var r = R(x, y, sw, sh);
        Batch.Draw(chart, r, new Rectangle(ux, uy, sw, sh), color);
    }
    static void Case(Texture2D chart, float a)
    {
        Patch(chart, 0, 0, CaseWidth, 100, 0, 0, Color.White*a);
    }
    static void DrawInk(Texture2D chart, int glyph, int x, int y, int row, float a)
        => Patch(chart, 20 * glyph, 100 + row * 16, 18, 14, x-9, y-7, Color.White*a);
    static void Timepiece(Texture2D chart, int seconds, int grade, float a, bool urgent)
    {
        int time = Math.Clamp(seconds, 0, 5999);
        var plate = grade == 3 ? Honed : grade == 2 ? Nickel : grade == 1 ? Copper : Mist;
        var ink = (urgent ? Ember : White) * a;
        void Digit(int n, int x) => Patch(chart, n * 12, 148, 10, 14, x, 41, ink);
        Digit(time/600, 376); Digit(time/60%10, 388); Digit(10, 398);
        Digit(time/10%6, 408); Digit(time%10, 420);
        if (grade > 0)
        {
            Patch(chart, 136, 148, 20, 16, ClockX-10, 21, plate*a);
            Txt(Soundings.Trophy(grade), ClockX, 56, .65f, plate*a, .5f, 47);
        }
        else
            Txt(S("收帆", "Back"), ClockX, 56, .64f, Mist*a, .5f, 44);
    }
    static int SailRank(bool gale, int errors, int age, int cap) =>
        gale ? errors <= 2 ? 3 : 2 : errors <= 1 && 4L*age <= 3L*cap ? 2 : 1;

    static Color CallTone(Call mark) => mark switch {
        Call.Leave => Ember, Call.Now => Honed, Call.Soon => Cameo, Call.Hold => Jade, _ => White
    };
    static float PulseAt(int when, int duration) => Math.Clamp(1 - (Crossing.Age - when)/(float)duration, 0, 1);
    static void TrackReading(ReadingCard card, int rank, bool near)
    {
        bool fresh = flight != Crossing.Session || identity != Crossing.Route || tick > Crossing.Age;
        if (fresh)
        {
            flight = Crossing.Session; identity = Crossing.Route;
            pop = stung = loss = nearAt = -10000;
        }
        else
        {
            if (Crossing.Errors > seal) stung = Crossing.Age;
            else if (card.Filled > lit) pop = Crossing.Age;
            if (rank < oldGrade) loss = Crossing.Age;
        }
        tick = Crossing.Age; seal = Crossing.Errors; lit = card.Filled; oldGrade = rank;
        if (near) nearAt = tick;
    }
    static float EaseGlass(float x)
    {
        x = Math.Clamp(x, 0, 1);
        return x*x*(3 - 2*x);
    }
    static void Face(int i, Wake q, ReadingCard card, float a)
    {
        var chart = Ink.Art("UI/TideScale");
        var centre = V(DialX, DialY);
        bool reverse = q.Kind == TaskKind.Gear && Crossing.Step % 2 != 0;
        void Insert(int frame, Color color)
        {
            Rectangle src = new((frame % 13)*72, (frame / 13)*72, 72, 72);
            Batch.Draw(chart, centre, src, color*a, 0, new Vector2(36), z,
                reverse ? SpriteEffects.FlipHorizontally : SpriteEffects.None, 0);
        }
        // A precision dial is not a world-space warning. Keep its pointer
        // directly on the logical clock; only its decoration is eased.
        int window = q.Kind switch { TaskKind.Dock => 73, TaskKind.Gear => 74, TaskKind.Step => 75, _ => -1 };
        int end = Math.Clamp((int)MathF.Floor(card.Meter*Dia), 0, Dia);
        Insert(card.Meter < 0 ? 76 : 0, Color.White);
        if (end > 0)
        {
            Color cue = window >= 0 ? new Color(94,191,191) :
                card.Call == Call.Leave ? Ember : card.Call is Call.Now or Call.Soon ? Honed : Jade;
            Insert(end, cue);
        }
        if (window >= 0) Insert(window, Honed);
        float error = EaseGlass(PulseAt(stung, 28));
        if (error > 0) Insert(Dia, Ember*error);
        if (card.Meter >= 0)
        {
            var pos = centre + Marks[reverse ? Dia-end : end]*(31*z);
            Batch.Draw(chart, pos, new Rectangle(394,436,14,14), Color.White*a, 0, new Vector2(7), z*.82f, SpriteEffects.None, 0);
        }
        float active = Glass.Quiet ? 0 : PulseAt(pop, 24);
        float tilt = Glass.Quiet ? 0 : Sin(Crossing.Age * .065f)*.042f;
        float spring = active*active*Cos((1-active)*5);
        if(i==19&&q.Kind is TaskKind.Seal or TaskKind.Register or TaskKind.Letter)
            Insignia(Batch,Enamel.Letter,centre,z*(49+spring*4),a);
        else Crossing.Sign(Batch, i, centre, z*(.82f+spring*.08f), tilt, a);
        if (active <= 0) return;
        int age = Crossing.Age - pop;
        for (int j = 0; j < 3; j++)
        {
            float t = (age - j*1.5f)/20f;
            if (t < 0 || t >= 1) continue;
            float fade = 1 - t;
            int cel = t < .16f ? 0 : t < .41f ? 1 : t < .76f ? 2 : 3;
            var ray = Marks[9 + j*23];
            var pos = centre + (ray*(43 - (19+j)*fade*fade) + new Vector2(0, 5*t*t))*z;
            Batch.Draw(chart, pos, new Rectangle(48 + cel*24,440,22,22), Color.White*(a*EaseGlass(1.37f*fade)),
                .17f*j + .43f*t, new Vector2(11), (.65f+.26f*fade*fade)*z, SpriteEffects.None, 0);
        }
    }
    // Reused by the chart and the actual pans. Positions are in the caller's
    // render space, not the Atlas transform. Meter/threshold never interpolate.
    internal static void TidalPan(SpriteBatch b, Vector2 centre, bool sun, int value, float scale, float opacity)
    {
        if(opacity<=0||scale<=0)return;
        var chart=Ink.Art("UI/TideScale");
        Color tint=Color.White*Math.Clamp(opacity,0,1);
        int x=(int)MathF.Round(centre.X-39*scale), y=(int)MathF.Round(centre.Y-7*scale);
        int source=sun?180:268;
        int h=Math.Max(1,(int)MathF.Round(14*scale));
        int Span(int pixels)=>Math.Max(1,(int)MathF.Round(pixels*scale));
        void GlassBand(int sx,int sy,int left,int width)
        {
            Rectangle src=new(sx,sy,width,14);
            Rectangle dest=new(x+left,y,Span(width),h);
            b.Draw(chart,dest,src,tint);
        }
        GlassBand(source,436,0,78);
        int fill=Math.Clamp(value,0,148)*78/148;
        if(fill>0)GlassBand(source,452,0,fill);
        GlassBand(value>=100?376:362,436,Span(48),10);
    }
    static bool SunOnLeft()=>Crossing.ScalePan(0).X<Crossing.ScalePan(1).X;
    static void Balance(float a)
    {
        bool lightLeft=SunOnLeft();
        void Pan(bool sun, int value)
        {
            bool left=sun==lightLeft;
            Color c=sun?Honed:new Color(136,202,251);
            TidalPan(Batch,V(left?180:271,74),sun,value,z,a);
            Txt(sun?S("日","Sun"):S("月","Moon"),left?134:317,64,.60f,c*a,left?1:0,30);
        }
        Pan(true,Crossing.Value);Pan(false,Crossing.Other);
    }
    static void Roots(Texture2D chart, float a)
    {
        int amber = Math.Clamp(Crossing.Stock, 0, 4);
        int glass = Math.Clamp(Crossing.Other, 0, 4-amber);
        Txt(S("左暖", "Amber"), 165, 65, .65f, Honed*a, 1, 42);
        Txt(S("右清", "Glass"), 285, 65, .65f, Jade*a, 0, 42);
        for (int k = 0; k < 4; k++)
        {
            int x = 186 + k*26;
            if (k < amber || k >= 4-glass)
                Patch(chart, k < amber ? 210 : 230, 148, 18, 14, x-9, 67, Color.White*a);
            else DrawInk(chart, 7, x, 74, 1, a);
        }
    }
    static void Seals(Texture2D chart, ReadingCard card, float a)
    {
        int n = Math.Max(card.Total, 1);
        if (n > 9) return;
        int span = Math.Min(33, 190/n);
        int x = 225-(n-1)*span/2;
        for (int j = 0; j < n; j++)
        {
            bool complete = card.Mask >= 0 ? (card.Mask & (1<<j)) != 0 : j < card.Filled;
            bool live = !complete && (card.Mask >= 0 || j == card.Filled);
            int y = 74;
            if (complete && j == card.Filled-1 && !Glass.Quiet)
                y -= (int)MathF.Round(3*Sin(MathHelper.Pi*PulseAt(pop, 20)));
            DrawInk(chart, card.Glyph, x+j*span, y, complete ? 0 : live ? 2 : 1, a);
        }
    }
    static void WindMarks(ReadingCard card,float a)
    {
        // Show the physical states, not a linear percentage. The art on
        // each unlit vane is a hollow mark; lit vanes carry a glint.
        Txt(S($"第 {Crossing.Step/2+1} 组",$"Set {Crossing.Step/2+1}"),163,65,.67f,Cameo*a,1,58);
        int start=225-(card.Total-1)*18;
        for(int j=0;j<card.Total;j++)
        {
            bool on=(card.Mask & (1<<j))!=0;
            int x=start+36*j;
            if(Crossing.Marker==j)TargetClasp(Batch,V(x,74),21*z,Color.White*a);
            Patch(Station,on?296:358,260,on?18:10,on?18:10,x-(on?9:5),on?65:69,
                (on?Color.White:Cameo)*a);
        }
        Txt(S("全亮","Light all"),285,65,.67f,Jade*a,0,62);
    }
    static void LetterMarks(Wake q,float a)
    {
        if(q.Kind==TaskKind.Seal)
        {
            Txt(S("左 · 自己","Left · Self"),209,65,.66f,Cameo*a,1,103);
            Patch(Station,342,260,10,10,220,69,Color.White*a);
            Txt(S("右 · 后来人","Right · Next"),241,65,.66f,Jade*a,0,103);
            return;
        }
        string what=S("寄给","To: ")+Addressee(Crossing.Recipient);
        if(q.Kind==TaskKind.Letter&&Vector2.DistanceSquared(Main.LocalPlayer.Center,q.Spot)<=q.Radius*q.Radius)
            what+=S("   ·   站稳读完","   ·   Hold to read");
        Txt(what,225,64,.69f,Cameo*a,.5f,247);
    }
    static void VoyagePlate(int w, int h)
    {
        if (!Crossing.Running || Main.mapFullscreen || Crossing.Step >= Crossing.Goal) return;
        int i = Crossing.Route;
        var p = Main.LocalPlayer;
        var q = Crossing.Sample();
        var card = ReadDeck(q, p);
        var rank = SailRank(Crossing.Storm, Crossing.Errors, Crossing.Age, Crossing.Cap);
        bool near = Crossing.Near(p.Center);
        TrackReading(card, rank, near);
        // Joining a world should not advertise another crew's clock across the
        // map. Give a contributor a short way back if they leave the encounter.
        if (!near && p.whoAmI != Crossing.Captain && Crossing.Age - nearAt > 144) return;
        PlaceClock(w, h, false);
        var chart = Ink.Art("Passages/ShipLog");
        float a = 1;
        Case(chart, a);
        Face(i, q, card, a);
        Timepiece(chart, (Crossing.Remain + 59) / 60, rank, a, Crossing.Remain <= 600);
        string label=q.Kind is TaskKind.Seal or TaskKind.Register or TaskKind.Letter ? card.Goal : card.Goal + $"  {card.Filled}/{card.Total}";
        Txt(Soundings.At(i).Title, 95, 19, .79f, Cameo*a, 0, 131);
        Txt(label, 355, 19, .78f, Jade*a, 1, 122);
        string action = card.Action;
        Color c = CallTone(card.Call);
        if (!near)
        {
            action = Crossing.Center.X < p.Center.X ? S("掉队了，向左回航", "Off course! Return left") :
                S("掉队了，向右回航", "Off course! Return right");
            c = Ember;
        }
        Txt(action, 225, 40, .89f, c*a, .5f, 258);
        if (q.Kind == TaskKind.Scale) Balance(a);
        else if (i == 7) Roots(chart, a);
        else if(q.Kind==TaskKind.Vane) WindMarks(card,a);
        else if(q.Kind is TaskKind.Seal or TaskKind.Register or TaskKind.Letter) LetterMarks(q,a);
        else Seals(chart, card, a);
        float warning = PulseAt(loss, 142);
        if (warning > 0)
        {
            string reason = rank == 2 ? S("金帆未达，仍可拿银帆", "Gold missed. Silver still in reach.") :
                Crossing.Errors > 1 ? S("仍可拿铜帆，材料照常结算", "Bronze and materials still in reach.") :
                S("银帆时限已过，仍可拿铜帆", "Silver time passed. Bronze in reach.");
            Txt(reason, 224, 95, .74f, Cameo*EaseGlass(warning*4), .5f, 322);
        }
        else if (rank > 1 && Crossing.Errors == (Crossing.Storm ? 2 : 1) && PulseAt(stung, 126) > 0)
        {
            string note = rank == 3 ? S("再失误一次，就会错过金帆", "One more miss costs gold") :
                S("再失误一次，就会错过银帆", "One more miss costs silver");
            Txt(note, 224, 95, .73f, Cameo*EaseGlass(PulseAt(stung, 126)*4), .5f, 332);
        }
        else if (!Crossing.Storm && rank == 2)
        {
            int left = Crossing.Cap * 3 / 4 - Crossing.Age;
            if (left < 300)
            {
                int seconds = Math.Max(1, (left + 59) / 60);
                Txt(S($"银帆还剩 {seconds} 秒", $"{seconds} s left for silver"), 224, 95, .74f, Cameo, .5f, 275);
            }
        }
    }

    static string VoyageFooter(int i,int tier)
    {
        if(tier<=0)return S("重开图志，再次启航","Reopen the Atlas to try again");
        if(HasKeepsake(i))
        {
            // The trip has ended: live Offshore and the selection counters
            // have already reset. A trial must not take credit for a prior save.
            if(Crossing.LastOffshore)return i==7?GroveArrival():FieldNote(i);
            return i==7?S("试栽结束，实地树林未变","Trial complete. Grove unchanged"):
                S("试寄结束，港口留信未变","Trial complete. Letter unchanged");
        }
        return tier==3?S("金帆   ·   和鸣碎片 ×1","Gold   ·   Harmonic shard ×1"):
            S("图志里可查下一程","See your Atlas for the next leg");
    }

    static void LandedPlate(int w, int h)
    {
        if ((uint)Crossing.LastReturn >= Atlas.Count || Crossing.AnchorNotice <= 0 || Main.mapFullscreen) return;
        int i = Crossing.LastReturn, tier = Crossing.LastTier;
        float a = EaseGlass(Crossing.AnchorNotice/45f);
        PlaceClock(w, h, true);
        var chart = Ink.Art("Passages/ShipLog");
        Case(chart, a);
        Crossing.Sign(Batch, i, V(DialX,DialY), z*.84f, 0, a);
        if (tier < 0)
        {
            Stamp(Ink.Art("Gear/TideAtlas"), ClockX, 49, 41, a);
            Txt(Atlas.Data[i].Name, 95, 19, .85f, Cameo*a, 0, 163);
            Txt(S("战后手记","Logbook"), 355, 19, .76f, Jade*a, 1, 92);
            Txt(S("打开潮汐图志，挑选下一程", "Open the Atlas to choose your course"), 225, 40, .85f, White*a, .5f, 258);
            Txt(S("拾遗   ·   远征   ·   职业图纸", "Errands   ·   Passage   ·   Patterns"), 225, 64, .63f, Mist*a, .5f, 220);
        }
        else
        {
            Timepiece(chart, Crossing.LastTime/60, tier, a, false);
            Txt(Soundings.At(i).Title, 95, 19, .84f, Cameo*a, 0, 161);
            Txt(tier > 0 ? S("归航","Home") : S("收帆","Returned"), 355, 19, .77f, Jade*a, 1, 91);
            string reward=tier>0?Soundings.SpoolName(i/5)+"  ×"+Crossing.LastReward:
                S("没有损失道具，随时可以重来","Nothing lost. Retry anytime.");
            bool home=tier>0&&HasKeepsake(i);
            if(home&&tier==3)reward+=S(" · 和鸣碎片 ×1"," · Shard ×1");
            Txt(reward,225,40,.89f,White*a,.5f,258);
            Txt(VoyageFooter(i,tier),225,64,home?.70f:.64f,(home?Cameo:Mist)*a,.5f,home?254:220);
        }
    }
}
