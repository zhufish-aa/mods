using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;

namespace SoundingLab;

public sealed partial class Probe
{
    // The planner is deliberately ignorant of generation paths and world
    // seeds. Its only input is the measured clearance at a candidate stance.
    // A result is a list of control goals, never a proof of traversal.
    internal sealed class ReefPath
    {
        public const byte Pass = 1, Ground = 2, Vine = 4;
        public enum Action : byte { Walk, Take, Climb, Leave, Hop }
        public readonly record struct Goal(Action Input, int U, int Y)
        {
            public Vector2 Bottom => new(U * 8, (Y + 1) * 16);
            public override string ToString() => $"{Input}@{U * .5f},{Y}";
        }

        readonly Rectangle area;
        readonly int stride;
        readonly byte[] samples;
        readonly Func<int, int, byte> posture;
        readonly record struct Back(int Cost, int Parent, Action Move);
        public int Visited { get; private set; }
        public Vector2 Closest { get; private set; }

        // U is a half-tile x coordinate, y is the tile containing the feet.
        // In particular the centre of a tile is u = 2 * tile.X + 1.
        public ReefPath(Rectangle extent, Func<int, int, byte> posture)
        {
            area = extent;
            this.posture = posture;
            stride = checked(extent.Width * 2);
            samples = new byte[checked(stride * extent.Height)];
            Array.Fill(samples, byte.MaxValue);
        }
        bool Has(int u, int y, byte bit)
        {
            int x = u - area.Left * 2, row = y - area.Top;
            if ((uint)x >= stride || (uint)row >= area.Height)
                return false;
            ref byte f = ref samples[row * stride + x];
            if (f == byte.MaxValue)
                f = posture(u, y);
            return (f & bit) != 0;
        }
        bool Stand(int u, int y) => Has(u, y, Ground);
        bool Clear(int u, int y) => Has(u, y, Pass);
        bool Hold(int u, int y) => (u & 1) != 0 && Has(u, y, Vine);
        int Key(int u, int y, bool rope) => (((y - area.Top) * stride + u - area.Left * 2) << 1) | (rope ? 1 : 0);
        int U(int key) => (key >> 1) % stride + area.Left * 2;
        int Y(int key) => (key >> 1) / stride + area.Top;
        bool Row(int a, int b, int y)
        {
            if (a > b) (a, b) = (b, a);
            for (int x = a; x <= b; x++)
                if (!Clear(x, y))
                    return false;
            return true;
        }

        public List<Goal> Plan(Point from, Point to, bool allowHops = false)
        {
            // Prefer conservative, short-reach orders in both directions
            // before considering a launch across a wider gap.
            return PlanCore(from, to, false, allowHops)
                ?? (allowHops ? PlanCore(from, to, true, true) : null);
        }

        List<Goal> PlanCore(Point from, Point to, bool allowHops, bool shortDrop)
        {
            Visited = 0;
            Closest = new Vector2(from.X + .5f, from.Y);
            int startU = from.X * 2 + 1, goalU = to.X * 2 + 1;
            if (!Stand(startU, from.Y) || !Stand(goalU, to.Y))
                return null;
            int start = Key(startU, from.Y, false), finish = Key(goalU, to.Y, false);
            var todo = new PriorityQueue<int, (int Cost, int Id)>();
            var best = new Dictionary<int, Back> { [start] = new(0, start, Action.Walk) };
            int near = int.MaxValue;
            todo.Enqueue(start, (0, start));
            while (todo.TryDequeue(out int code, out var value))
            {
                if (value.Cost != best[code].Cost)
                    continue;
                Visited++;
                if (code == finish)
                    return Compress(finish, start, best);
                int u = U(code), y = Y(code);
                int error = Math.Abs(goalU - u) + Math.Abs(to.Y - y) * 2;
                if (error < near)
                {
                    near = error;
                    Closest = new Vector2(u * .5f, y);
                }

                void Add(int nextU, int nextY, bool grip, int extra, Action kind)
                {
                    int k = Key(nextU, nextY, grip), cost = value.Cost + extra;
                    if (best.TryGetValue(k, out Back prior) && prior.Cost <= cost)
                        return;
                    best[k] = new(cost, code, kind);
                    todo.Enqueue(k, (cost, k));
                }
                bool rope = (code & 1) != 0;
                if (rope)
                {
                    if (Hold(u, y - 1))
                        Add(u, y - 1, true, 3, Action.Climb);
                    if (Hold(u, y + 1))
                        Add(u, y + 1, true, 3, Action.Climb);
                }
                else
                {
                    for (int side = -1; side <= 1; side += 2)
                    {
                        int step = u + side;
                        for (int dy = -1; dy <= 1; dy++)
                            if (Stand(step, y + dy) && Row(u, step, Math.Min(y, y + dy)))
                                Add(step, y + dy, false, 2 + Math.Abs(dy), Action.Walk);
                        // Earlier ledge surveys may require a standing gap jump.
                        // Prefer a take-off and touchdown with at least 8 pixels
                        // of margin, not a two-pixel collision at the very lip.
                        if (!allowHops || (Stand(step, y) && Stand(step + side, y) && Stand(step + 2 * side, y)))
                            continue;
                        for (int du = 2; du <= 10; du++)
                            for (int dy = -2; dy <= 1; dy++)
                            {
                                int v = u + side * du, height = Math.Min(y, y + dy) - 1;
                                if (du > 7 && (dy < -1 || !Row(u, v, height - 2))) continue;
                                if (!Stand(v, y + dy) || !Row(u, v, height) || !Row(u, v, height - 1)) continue;
                                int launch = Stand(u - 1, y) && Stand(u + 1, y) ? 0 : 14;
                                int landing = Stand(v - 1, y + dy) && Stand(v + 1, y + dy) ? 0 : 14;
                                Add(v, y + dy, false, 42 + du + 3 * Math.Abs(dy) + launch + landing, Action.Hop);
                            }
                    }
                }

                // A grip and a footing are separate states, including at a
                // rope's bottom. Favour the stable centre of a ledge rather
                // than the last two pixels of collision overlap at its edge.
                int maxDrop = shortDrop ? 2 : 1;
                for (int du = allowHops ? -10 : -6; du <= (allowHops ? 10 : 6); du++)
                    for (int dy = rope ? -maxDrop : -1; dy <= (rope ? 1 : maxDrop); dy++)
                    {
                        int v = u + du, row = y + dy;
                        if (rope ? !Stand(v, row) : !Hold(v, row))
                            continue;
                        if (!Row(u, v, Math.Min(y, row)))
                            continue;
                        int floorU = rope ? v : u, floorY = rope ? row : y;
                        int stable = Stand(floorU - 1, floorY) && Stand(floorU + 1, floorY) ? 0 : 8;
                        int reach = Math.Abs(du);
                        if (reach > 6 && !Row(u, v, Math.Min(y, row) - 2))
                            continue;
                        int cost = 22 + (reach == 0 ? 0 : Math.Abs(reach - 4) * 3) + Math.Abs(dy) * 6 + stable;
                        // A vine starting just below a lip catches the body
                        // two foot-cells down. Only model the fall-and-grip
                        // and reverse jump if the shaft and headroom are
                        // clear, the vine continues below, and the landing
                        // has real margin. Never bridge a longer gap this way.
                        if (Math.Abs(dy) == 2)
                        {
                            int vineU = rope ? u : v;
                            if (reach > 5 || stable != 0 || !Clear(vineU, floorY + 1) ||
                                !Hold(vineU, floorY + 3) || !Row(u, v, floorY - 1))
                                continue;
                            cost += 78;
                        }
                        Add(v, row, !rope, cost, rope ? Action.Leave : Action.Take);
                    }
            }
            return null;
        }

        List<Goal> Compress(int finish, int start, Dictionary<int, Back> history)
        {
            var raw = new List<(Goal Step, int Sign)>();
            for (int at = finish; at != start;)
            {
                var edge = history[at];
                int direction = edge.Move == Action.Climb ? Math.Sign(Y(at) - Y(edge.Parent)) :
                    Math.Sign(U(at) - U(edge.Parent));
                raw.Add((new Goal(edge.Move, U(at), Y(at)), direction));
                at = edge.Parent;
            }
            var result = new List<Goal>();
            for (int i = raw.Count - 1; i >= 0; i--)
            {
                var p = raw[i];
                if (i > 0 && p.Step.Input is Action.Walk or Action.Climb &&
                    raw[i - 1].Step.Input == p.Step.Input && p.Sign == raw[i - 1].Sign)
                    continue;
                Goal control = p.Step;
                if (control.Input == Action.Climb && p.Sign < 0 && i > 0 &&
                    raw[i - 1].Step.Input == Action.Leave && raw[i - 1].Step.Y == control.Y - 2 &&
                    !Hold(control.U, control.Y - 1) && Hold(control.U, control.Y + 2))
                {
                    // A short drop uses the topmost tile at torso level in
                    // the connectivity mask. The pulley actually samples
                    // above the player's head. Stop two foot-cells lower so
                    // the jump begins on the real end of the climbing vine.
                    control = new Goal(Action.Climb, control.U, control.Y + 2);
                }
                result.Add(control);
            }
            return result;
        }
    }
}
