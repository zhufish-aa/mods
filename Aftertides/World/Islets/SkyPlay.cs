using System;
using Microsoft.Xna.Framework;

namespace Aftertides;

// Deterministic, tick-independent rules. The server keeps the slate and its
// history. The same ray tracer and wind tables are used to draw the player's
// instruments; nothing is awarded for sending a client-computed board.
internal struct SkySlate
{
    internal int A, B, C;
    internal SkySlate(int a, int b, int c = 0) { A = a; B = b; C = c; }
    internal int Bowl(int n) => n == 0 ? A : n == 1 ? B : C;
    internal void Fill(int i, int amount)
    {
        if (i == 0) A += amount;
        else if (i == 1) B += amount;
        else C += amount;
    }
}

internal enum SkyMove : byte
{
    None, Start, Advance, Back, Reset, Won, Cancel, Wear, Reef, Thread, Berth,
    Fixed, Empty, Full, Count, Walk, NoLink, Used, Tangled, Denied, Fresh
}

internal static class SkyPlay
{
    // A companion from the previous chapter actually lends a hand. The first
    // ending belongs to this world; later retellings can't rewrite its history.
    internal static SkySlate Initial(int route, int aid) => route switch
    {
        0 or 1 => new(0, 2, 3),
        2 or 3 => new((route == 2 ? 43 : 51) ^ 63 ^ (1 << Lock(aid)), 0),
        4 => aid == 0 ? new(-1, 5) : new(-1, 0, 3),
        5 => aid == 0 ? new(3, 5) : new(5, 0, 3),
        _ => new(aid + 1, 1 << aid)
    };

    internal static int Lane(float horizontalOffset) => horizontalOffset < -22 ? -1 : horizontalOffset > 22 ? 1 : 0;

    // The skiff and its suspended basket move at different rates. In the
    // second journey it is the basket, not the mast, that must meet the nests.
    static readonly int[,] Currents = {
        { 0, 0,-1, 0, 1, 0,-1, 0 },
        { 0,-1, 0, 1, 0,-1, 0, 0 }
    };
    static readonly int[,] Rocks = {
        { 0,17,8,17,2,1,17,8 },
        { 0,17,17,2,1,2,17,17 }
    };
    internal static int Wind(int r, int x) => Currents[r, x];
    internal static bool Rock(int r, int x, int y) => (Rocks[r, x] & (1 << y)) != 0;
    internal static int Flag(int r, int x) => x switch
    {
        2 => r == 0 ? 1 : 2, 5 => r == 0 ? 3 : 4, 7 when r == 1 => 3, _ => -1
    };
    internal static SkyMove Sail(int route, int lane, ref SkySlate state)
    {
        int x = state.A + 1;
        if ((uint)x > 7 || (uint)(lane + 1) > 2) return SkyMove.None;
        int y = state.B + lane + Wind(route, x), cargo = state.B + 1;
        if ((uint)y >= 5 || Rock(route, x, y) ||
            route == 1 && (y > 3 || cargo > 4 || Rock(1, x, cargo))) return SkyMove.Reef;
        int flag = Flag(route, x);
        if (flag >= 0 && flag != (route == 0 ? y : cargo)) return SkyMove.Thread;
        if (x == 7 && y != 1) return SkyMove.Berth;
        // The solo skiff has no suspended basket. After riding in the
        // bottom row its phantom basket would be 5, outside the 0..4 wire
        // range. Do not let a valid move generate a rejected snapshot.
        state = new(x, y, route == 1 ? cargo : 0);
        return x == 7 ? SkyMove.Won : SkyMove.Advance;
    }

    // The bronze mirrors route a live ray. Backslash swaps x/y; slash
    // exchanges the axes and reverses both. A ray in a loop is not a win.
    static readonly Point[,] Mirrors = {
        { new(1,3), new(1,1), new(4,1), new(4,3), new(3,3), new(3,0) },
        { new(1,1), new(1,0), new(5,0), new(5,3), new(2,3), new(2,1) }
    };
    internal static int Lock(int aid) => aid == 0 ? 0 : 5;
    internal static Point Mirror(int route, int n) => Mirrors[route - 2, n];
    internal static int Outlet(int route, int source) => route == 2 ? 0 : source == 0 ? 3 : 1;
    internal static bool Trace(int route, int mask, int source, Span<Point> path, out int length, out int lit)
    {
        int x = -1, y = route == 2 || source == 1 ? 3 : 1, dx = 1, dy = 0;
        length = 0; lit = 0;
        path[length++] = new Point(x, y);
        // Only six mirrors and four possible incoming directions per mirror.
        for (int bend = 0; bend < 25; bend++)
        {
            int m;
            do
            {
                x += dx; y += dy;
                if ((uint)x > 6 || (uint)y > 4)
                {
                    path[length++] = new Point(x, y);
                    return x == 7 && y == Outlet(route, source) && (route == 3 || lit == 3);
                }
                if (x == 2 && y == 1) lit |= 1;
                if (x == 4 && y == 2) lit |= 2;
                for (m = 0; m < 6; m++)
                {
                    Point p = Mirror(route, m);
                    if (p.X == x && p.Y == y) break;
                }
            }
            while (m == 6);
            path[length++] = new Point(x, y);
            int sign = (mask & (1 << m)) == 0 ? 1 : -1;
            (dx, dy) = (dy * sign, dx * sign);
        }
        return false;
    }

    internal static SkyMove Reflect(int route, int aid, int action, ref SkySlate state)
    {
        if ((uint)action >= 6) return SkyMove.None;
        if (action == Lock(aid)) return SkyMove.Fixed;
        state.A ^= route == 3 && (action == 1 || action == 4) ? 18 : 1 << action;
        Span<Point> ray = stackalloc Point[28];
        bool on = Trace(route, state.A, 0, ray, out _, out _);
        if (on && (route == 2 || Trace(route, state.A, 1, ray, out _, out _))) return SkyMove.Won;
        return SkyMove.Advance;
    }

    // The upside-down bowls on the whale's back are the ones in letters 5/6.
    // One route is open to the sky. The second conserves every bubble.
    internal static readonly (int From, int To)[] Valves =
        { (0,1), (0,2), (1,0), (1,2), (2,0), (2,1) };
    internal static int Capacity(int n) => n == 0 ? 8 : n == 1 ? 5 : 3;
    internal static bool Measured(int route, SkySlate s) => s.B == 4 && (route == 4 || s.A == 4);
    internal static SkyMove Pour(int route, int action, int lane, ref SkySlate s)
    {
        if (action == 6)
        {
            if (!Measured(route, s)) return SkyMove.Count;
            return lane == (route == 4 ? -1 : 1) ? SkyMove.Won : SkyMove.Walk;
        }
        if ((uint)action >= Valves.Length) return SkyMove.None;
        (int from, int to) = Valves[action];
        int left = s.Bowl(from), filled = s.Bowl(to);
        if (left == 0) return SkyMove.Empty;
        if (filled == Capacity(to)) return SkyMove.Full;
        int take = Math.Min(left == -1 ? 8 : left, filled == -1 ? 8 : Capacity(to) - filled);
        if (left != -1) s.Fill(from, -take);
        if (filled != -1) s.Fill(to, take);
        return SkyMove.Advance;
    }

    // Hand-drawn knot graphs, not a predetermined sequence. The last flight
    // uses a second bird: each pair of reflected edges consumes one length of
    // thread, including the shared central seam (8,3) exactly once.
    internal static readonly Point[] Stars = {
        new(26,29),new(99,76),new(52,149),new(168,107),
        new(237,76),new(284,149),new(310,29),new(168,24),new(168,163)
    };
    static readonly (int A, int B)[] Single = {
        (0,1),(0,2),(1,3),(2,3),(3,4),(3,5),(4,6),(5,6),(0,7),(7,6)
    };
    static readonly (int A,int B)[] Double = {
        (0,1),(0,2),(1,3),(2,3),(0,7),(7,1),(1,2),(2,8),(8,3)
    };
    internal static (int A, int B)[] Edges(int route) => route == 6 ? Single : Double;
    internal static int Twin(int star) => star < 7 ? 6 - star : star;
    static bool Match(int a, int b, int c, int d) => a == c && b == d || a == d && b == c;
    internal static SkyMove Sew(int route, int star, ref SkySlate s)
    {
        if ((uint)star >= (route == 6 ? 8 : 9)) return SkyMove.None;
        var edges = Edges(route);
        for (int i = 0; i < edges.Length; i++)
        {
            var (a, b) = edges[i];
            if (!Match(s.A, star, a, b) && (route == 6 || !Match(s.A, star, Twin(a), Twin(b)))) continue;
            if ((s.B & 1 << i) != 0) return SkyMove.Used;
            s.B |= 1 << i;
            s.A = star;
            if (s.B == (1 << edges.Length) - 1) return SkyMove.Won;
            for (int j = 0; j < edges.Length; j++)
            {
                if ((s.B & 1 << j) != 0) continue;
                var (m, n) = edges[j];
                if (m == star || n == star || route == 7 && (m == Twin(star) || n == Twin(star)))
                    return SkyMove.Advance;
            }
            return SkyMove.Tangled;
        }
        return SkyMove.NoLink;
    }

    internal static SkyMove Run(int route, int aid, int action, int lane, ref SkySlate s) => route switch
    {
        0 or 1 when action == 0 => Sail(route, lane, ref s),
        2 or 3 => Reflect(route, aid, action, ref s),
        4 or 5 => Pour(route, action, lane, ref s),
        6 or 7 => Sew(route, action, ref s),
        _ => SkyMove.None
    };
}
