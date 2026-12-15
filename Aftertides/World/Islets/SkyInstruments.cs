using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using static Aftertides.Atlas;
using static System.MathF;

namespace Aftertides;

public sealed partial class SkyRelay
{
    static string Feedback(SkyMove m, int route) => m switch
    {
        SkyMove.Reef => L("会碰到风礁或飞出航道，换个站位。", "The hull or basket would hit a reef. Move across the post."),
        SkyMove.Thread when route == 0 => L("让船头穿过红结，别从旁边绕过。", "The bow must catch the red knot."),
        SkyMove.Thread => L("吊篮没接住雏鸟。退一步，提前调高度。", "The basket missed. Undo and change the previous height."),
        SkyMove.Berth => L("桅杆还对不准港口，退一步再试。", "Line the mast up with the harbour gate."),
        SkyMove.Fixed => L("这面镜子由上一段的伙伴扶着。", "Your companion holds that mirror steady."),
        SkyMove.Empty => L("这只碗已经空了。", "This bowl is empty."),
        SkyMove.Full => L("另一只碗装满了。", "The other bowl is full."),
        SkyMove.Count => L("小鲸还在等，先量好气。", "Measure the air before delivering it."),
        SkyMove.Walk => L("走到鲸鱼正下方再放气。", "Stand under the whale before releasing the air."),
        SkyMove.NoLink => L("两颗星之间没有路。", "These stars are not linked."),
        SkyMove.Used => L("这段红绳已经缝过了。", "This piece of thread is already sewn."),
        SkyMove.Tangled => L("这里是死路。退一步，先绕另一个弯。", "A dead end. Undo and take a different turn."),
        SkyMove.Denied => L("请站在完好的邮驿前，等铃声结束再试。", "Stand at an intact post and finish any bell sequence."),
        _ => ""
    };
    // Die-cut fibres, brass pivots and mirrored enamel are shared printed
    // parts, not beams in the world. Draw at the exact lengths of the puzzle.
    static void Filament(Vector2 start,Vector2 end,Color tint,float thickness,bool light=false)
        => TideHud.Filament(Batch,start,end,tint,scale*thickness,light);

    static void Thread(int x,int y,int u,int v,Color c,float width=4)
        => Filament(U(x,y),U(u,v),c,width);

    static void Dashes(Point a,Point b,Color tone)
    {
        Vector2 start=U(a.X,a.Y),span=U(b.X,b.Y)-start;
        int n=Math.Max(2,(int)Round(span.Length()/(16*scale)));
        for(int i=0;i<n;i++)
            Filament(start+span*(i/(float)n),start+span*((i+.62f)/n),tone,4.2f);
    }
    static void Inlay(int x,int y,int px,Color c,float size=1)
    {
        Batch.Draw(TideHud.Station,U(x,y),new Rectangle(px,260,10,10),c,0,
            new Vector2(5),size*scale,SpriteEffects.None,0);
    }
    static void Prism(int x,int y,bool reverse,Color tint,bool hot)
    {
        Surface(hot?TideHud.Plate.Hover:TideHud.Plate.Locked,x-15,y-14,30,28);
        Batch.Draw(TideHud.Atelier,U(x,y),new Rectangle(304,176,160,32),
            tint,reverse?-MathHelper.PiOver4:MathHelper.PiOver4,new Vector2(80,16),new Vector2(.188f,.32f)*scale,SpriteEffects.None,0);
    }

    static string LaneText(int k) => k switch
    {
        -1 => L("左 · 升", "Left: rise"),
        1 => L("右 · 降", "Right: dive"),
        _ => L("中 · 平", "Centre: hold")
    };

    static void DrawPlay(SkyCrew h, bool click)
    {
        const int width = 662;
        Place(width, 292, true);
        int r = h.Mission, chapter = r / 2;
        Color color = IsletPost.Tint(chapter);
        Sheet(width, 292, color);
        Label(RingName(chapter) + "  /  " + Course(r), 18, 11, 420, .99f, color);
        Label(h.Step + L(" 手", " moves"), 588, 14, 128, .79f, Fog, 1);
        if (Button("X", 611, 9, 34, 27, click, Rust)) { CloseDesk(h); return; }
        Surface(TideHud.Plate.Turned,14,43,374,198);
        Surface(TideHud.Plate.Rim,14,43,374,198,.56f);
        Label(Errand(r), 400, 48, 245, .88f, Newsprint);
        int action = chapter switch
        {
            0 => DrawWind(h, click),
            1 => DrawLight(h, click),
            2 => DrawWhales(h, click),
            _ => DrawNight(h, click)
        };
        if (Button(L("退一步", "Undo"), 401, 208, 115, 32, click, color, h.Step > 0)) action = Undo;
        if (Button(L("重置", "Reset"), 526, 208, 118, 32, click, Fog)) action = Restart;
        string alert = noteTime > 0 ? Feedback(message, r) : "";
        string foot = chapter == 0 ? L("在柜台前左右走动调帆，点航图或按钮前进。", "Walk along the post to steer, then click the chart or the button.")
            : AidLine(chapter, h.Aid);
        if (alert != "") foot = alert;
        if (awaiting > 0) foot = L("等候驿站应答…", "Waiting for the post...");
        Label(foot, 18, 255, 620, .88f, alert != "" ? Rust : Parchment);
        if (action >= 0) ClickMove(action);
    }

    static int DrawWind(SkyCrew h, bool click)
    {
        int route = h.Mission, lane = Lane(h.Player, h.Place);
        var slate = h.Board;
        int next = Math.Min(slate.A + 1, 7);
        int wind = SkyPlay.Wind(route, next);
        int X(int j) => 42 + 45 * j;
        int Y(int n) => 88 + 33 * n;
        for (int x = 0; x < 8; x++)
        {
            int col = X(x), drift = SkyPlay.Wind(route, x);
            if (next == x) Surface(TideHud.Plate.Hover,col-20,48,42,187,.48f);
            if (drift != 0) Stamp(drift < 0 ? 14 : 15, col, 60, .8f);
            else Inlay(col,60,342,WireEdge);
            for (int y = 0; y < 5; y++)
            {
                int row = Y(y);
                Inlay(col,row,342,WireEdge,.83f);
                float opacity = x <= slate.A ? .42f : 1f;
                if (SkyPlay.Rock(route, x, y)) Stamp(1, col, row, 1.02f, opacity);
                if (SkyPlay.Flag(route, x) == y) Stamp(route == 0 ? 2 : 3, col, row, 1.05f, opacity);
                if (x == 7 && y == 1) Stamp(4, col, row, 1.13f);
            }
        }
        int target = slate.B + wind + lane;
        int px = X(slate.A), py = Y(slate.B);
        var test = slate;
        SkyMove projected = SkyPlay.Sail(route, lane, ref test);
        Color guide = projected is SkyMove.Advance or SkyMove.Won ? Wake : Rust;
        int ty = Y(Math.Clamp(target, 0, 4));
        Thread(px, py, X(next), ty, guide * .97f, 5f);
        Bezel(X(next)-18,ty-16,36,33,guide);
        if (route == 1)
        {
            int hold = Y(slate.C);
            Thread(px - 10, hold, X(next) - 10, Y(slate.B + 1), Parchment * .68f, 3.5f);
            Thread(px + 5, py, px - 10, hold, Parchment, 4);
            Stamp(23, px - 10, hold, .87f);
            px += 6;
        }
        Stamp(5, px, py + (Glass.Quiet?0:1.5f * Sin(Clock * 3)), 1.21f);

        Label(L("左升一格，中间平飞，右降一格。", "Left rises, centre holds, right dives."), 401, 79, 243, .84f, Fog);
        Label(L("再加下一列的箭头风向。", "Then add the next column's wind."), 401, 103, 243, .84f, Fog);
        Label(route == 0 ? L("最后一格对准拱门。", "Finish at the arch.") :
            L("篮在上一步船头的下一格。", "Basket: one below the previous bow."), 401, 127, 243, .84f, Fog);
        string w = wind == 0 ? L("无风", "calm") : wind < 0 ? L("上风", "upwind") : L("下风", "downwind");
        if (Button(LaneText(lane) + " + " + w + L("  前行", "  Go"), 401, 162, 243, 35, click, guide, true, true) ||
            click && Over(15, 43, 373, 198)) return 0;
        return -1;
    }

    static Point MirrorAt(Point p) => new(201 + (p.X - 3) * 40, 142 + (p.Y - 2) * 30);
    static bool Ray(int r, int mask, int number)
    {
        Span<Point> points = stackalloc Point[28];
        bool solved = SkyPlay.Trace(r, mask, number, points, out int count, out int wet);
        var a = MirrorAt(points[0]);
        Color colour = number == 0 ? Parchment : new Color(117, 214, 255);
        for (int k = 1; k < count; k++)
        {
            var pair = MirrorAt(points[k]);
            var start=U(a.X,a.Y);
            var end=U(pair.X,pair.Y);
            Filament(start,end,colour*.27f,12,true);
            Filament(start,end,colour,7,true);
            if (!Glass.Quiet)
            {
                float t=(Clock*1.7f+.17f*k)%1;
                float q=t*t*(3-2*t);
                Batch.Draw(TideHud.Station,Vector2.Lerp(start,end,q),new Rectangle(296,260,18,18),
                    colour*(.85f*Sin(t*PI)),0,new Vector2(9),scale*.72f,SpriteEffects.None,0);
            }
            a = pair;
        }
        a = MirrorAt(points[0]);
        Stamp(8 + number, a.X, a.Y, .89f);
        a = MirrorAt(new Point(7, SkyPlay.Outlet(r, number)));
        Stamp(8 + number, a.X, a.Y, .89f, solved ? 1 : .56f);
        Bezel(a.X-16,a.Y-16,32,32,solved?Wake:colour);
        if (r == 2)
        {
            var drop = MirrorAt(new Point(2, 1));
            Stamp(6, drop.X, drop.Y, .8f, (wet & 1) == 0 ? .44f : 1);
            drop = MirrorAt(new Point(4, 2));
            Stamp(6, drop.X, drop.Y, .8f, (wet & 2) == 0 ? .44f : 1);
        }
        return solved;
    }
    static int DrawLight(SkyCrew h, bool click)
    {
        int r = h.Mission, action = -1, mask = h.Board.A;
        bool doubleLamp = r == 3;
        if (doubleLamp)
        {
            var a = MirrorAt(SkyPlay.Mirror(3, 1)); var b = MirrorAt(SkyPlay.Mirror(3, 4));
            Dashes(a, b, Rust * .73f);
        }
        bool sun = Ray(r, mask, 0), moon = doubleLamp && Ray(r, mask, 1);
        for (int n = 0; n < 6; n++)
        {
            var at = MirrorAt(SkyPlay.Mirror(r, n));
            int x = at.X, y = at.Y;
            bool frozen = n == SkyPlay.Lock(h.Aid);
            bool over = Over(x - 17, y - 15, 34, 30);
            bool pair = doubleLamp && (n == 1 || n == 4);
            Color rim = frozen ? Parchment : pair ? Rust : Wake;
            Prism(x,y,(mask>>n&1)==1,Color.Lerp(Color.White,rim,pair?.60f:.18f),over);
            if (frozen) Stamp(19, x + 9, y - 12, .72f);
            if (pair) Stamp(2,x+10,y+9,.45f);
            if (click && over) action = n;
        }
        Label(L("点斜镜，转动九十度。", "Click a mirror to turn it."), 401, 79, 243, .86f, Fog);
        Wrap(doubleLamp ? L("红线两镜联动。让日光和月光各自抵达右侧同形的孔。", "Red mirrors turn together. Match sun and moon to the two sockets on the right.") :
            L("两滴露水都亮起后，让光从右上角的太阳孔穿出去。", "Light both dewdrops, then send the ray out through the sun at top right."), 401, 105, 243, .83f, Fog, 22);
        Stamp(8, 418, 176, .82f); Stamp(sun ? 17 : 20, 454, 176, .85f);
        if (doubleLamp) { Stamp(9, 521, 176, .82f); Stamp(moon ? 17 : 20, 557, 176, .85f); }
        return action;
    }

    static void Measure(int x,int fill,int cap,bool mark,Color tone)
    {
        // Keep the ornate lip and foot intact. Only the uninterrupted glass
        // shaft stretches. One mouthful always occupies fourteen UI pixels.
        const int bottom=181;
        int top=bottom-14*cap;
        void GlassPiece(int start,int height,int v,int sourceHeight)
            => Batch.Draw(TideHud.Atelier,Box(x-49,start,98,height),
                new Rectangle(72,v,112,sourceHeight),Color.White);
        GlassPiece(top-22,23,172,36);
        GlassPiece(top,14*cap,208,106);
        GlassPiece(bottom-1,22,314,26);
        var dial=Ink.Art("UI/TideScale");
        for(int j=0;j<cap;j++)
        {
            int y=bottom-14*j;
            bool full=j<fill;
            var sample=full?new Rectangle(268,452,78,14):new Rectangle(268,436,78,14);
            Batch.Draw(dial,Box(x-20,y-13,40,13),sample,full?
                Color.Lerp(new Color(91,173,217),Color.White,.38f+.60f*j/cap):Color.White*.67f);
            Inlay(x-34,y-7,342,tone,full?.90f:.65f);
        }
        if(mark)
        {
            int tick=bottom-14*4;
            Batch.Draw(TideHud.Station,U(x-23,tick),new Rectangle(372,260,16,10),
                Rust,0,new Vector2(8,5),scale*.86f,SpriteEffects.None,0);
            Label("4",x+32,tick-10,15,.80f,Rust);
        }
        Label(fill + " / " + cap, x, 205, 98, .88f, tone, .5f);
    }
    static int DrawWhales(SkyCrew h, bool click)
    {
        int r = h.Mission, lane = Lane(h.Player, h.Place), action = -1;
        var s = h.Board;
        bool measured = SkyPlay.Measured(r, s);
        for (int k = 0; k < 3; k++)
        {
            int x = 82 + 119 * k, fill = s.Bowl(k), cap = SkyPlay.Capacity(k);
            bool over = Over(x - 48, 47, 96, 187);
            Color tone = bowl == k ? Parchment : over ? Newsprint : IsletPost.Tint(2);
            if (bowl == k || over) Surface(bowl==k?TideHud.Plate.Selected:TideHud.Plate.Hover,x-49,47,98,188,.86f);
            if (fill < 0)
            {
                Stamp(13, x, 132, 2.15f);
                for (int j = 0; j < 3; j++)
                    Stamp(6, x + (j - 1) * 16, 152 + 23 * (((Glass.Quiet?0:Clock) * .8f + j * .4f) % 1), .45f, .87f);
                Label(L("云海", "Cloud sea"), x, 205, 99, .91f, tone, .5f);
            }
            else Measure(x,fill,cap,k==1||k==0&&r==5,tone);
            if (click && over)
            {
                if (bowl == -1) bowl = k;
                else if (bowl == k) bowl = -1;
                else
                {
                    for (int j = 0; j < SkyPlay.Valves.Length; j++)
                        if (SkyPlay.Valves[j] == (bowl, k)) action = j;
                }
            }
        }
        Label(bowl < 0 ? L("先点气源，再点接收处。", "Click a source, then its destination.") :
            L("再点另一只碗，或点原处取消。", "Choose a bowl, or click again to cancel."), 401, 78, 244, .85f, bowl < 0 ? Fog : Parchment);
        Label(L("一倒到底，直到空或满。", "Pour until empty or full."), 401, 101, 244, .84f, Fog);
        Label(r == 4 ? L("五口碗留四口。多余的可倒回云海。", "Leave four in the five. Return excess to cloud.") :
            L("前两碗各四口，小碗要空。", "Four in each large bowl; small empty."), 401, 125, 243, .82f, Fog);
        string target = r == 4 ? L("到柜台左边放气", "Release on the left") : L("到柜台右边放气", "Release on the right");
        bool near = lane == (r == 4 ? -1 : 1);
        if (Button(target, 401, 161, 243, 35, click, near ? Wake : Parchment, measured, measured)) action = 6;
        return action;
    }

    static Point KnotAt(int k) => SkyPlay.Stars[k] + new Point(33, 48);
    static int DrawNight(SkyCrew h, bool click)
    {
        int r = h.Mission, action = -1;
        var state = h.Board;
        var edges = SkyPlay.Edges(r);
        for (int i = 0; i < edges.Length; i++)
        {
            var (u, v) = edges[i];
            bool sewn = (state.B & 1 << i) != 0;
            Stitch(u, v, sewn, state.A, Rust);
            if (r == 7 && !(u >= 7 && v == 3)) Stitch(SkyPlay.Twin(u), SkyPlay.Twin(v), sewn, state.A, IsletPost.Tint(3));
        }
        for (int k = 0; k < (r == 6 ? 8 : 9); k++)
        {
            var pos = KnotAt(k);
            bool over = Over(pos.X - 17, pos.Y - 17, 34, 34);
            bool lead = state.A == k, twin = r == 7 && SkyPlay.Twin(state.A) == k;
            bool goal = k == (r == 6 ? 6 : 3);
            if (over || goal) Bezel(pos.X-16,pos.Y-16,32,32,over?Newsprint:Wake);
            Stamp(lead ? 19 : twin ? 11 : goal ? 18 : 10, pos.X, pos.Y, lead || twin ? 1.07f : .81f);
            if (click && over) action = k;
        }
        Label(L("从信燕出发，点相连的星。", "Click a star linked to the swallow."), 401, 78, 244, .85f, Fog);
        Label(L("每条虚线只缝一次。", "Use each dotted path once."), 401, 103, 244, .85f, Fog);
        Wrap(r == 6 ? L("先绕一圈也可以。最后在右上角的小屋收针。", "You may loop around first. Finish at the upper-right house.") :
            L("紫星也会镜像走一步。两边同时缝好，在中央小屋会合。", "The violet star mirrors you. Stitch both wings and meet at the house in the middle."), 401, 127, 244, .81f, Fog, 20);
        int used = System.Numerics.BitOperations.PopCount((uint)state.B);
        for(int j=0;j<edges.Length;j++)
            Inlay(410+j*24,188,j<used?342:358,j<used?Parchment:WireEdge,1.24f);
        return action;
    }
    static void Stitch(int a, int b, bool sewn, int bird, Color colour)
    {
        Point p = KnotAt(a), q = KnotAt(b);
        if (!sewn) Dashes(p, q, bird == a || bird == b ? Parchment : Fog * .64f);
        else
        {
            Thread(p.X,p.Y,q.X,q.Y,colour,5.5f);
        }
    }
}
