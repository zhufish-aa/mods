using System;
using System.IO;
using Microsoft.Xna.Framework;
using static System.MathF;

namespace Aftertides;

// One voice, one challenge. A phrase has no hitbox, cannot hurt a player and never
// enters the projectile list. All times are in game updates, not the audio clock.
internal enum Fret : byte
{
    Off, Catch, Land, Gate, Bend, Write, Mirror, Reprise, Sing, Won, Missed
}

internal struct Counterphrase
{
    internal Fret Part;
    internal int Player, Age, Beat, Side, Gravity, Movement;
    internal bool Master;
    internal Vector2 Origin, Axis;
    // Host-only motion samples. These are not input supplied by a new client packet.
    internal Vector2 Last, Sample;
    internal float QuietX;
    internal int QuietTicks;

    internal readonly bool Playing => Part != Fret.Off;
    internal readonly bool Finished => Part is Fret.Won or Fret.Missed;
    internal readonly bool Fork(int id) => id == 7 && Part == Fret.Gate;
    internal readonly int Count(int id) => 2 + (Master ? 1 : 0) + (id == 19 && Movement == 3 ? 1 : 0);

    // The call falls in a particular passage of each existing attack, not a common
    // timer added to the whole roster. The first clock is repeated on phase changes.
    internal static bool Entry(int id, int phase, int tick) => id switch
    {
        0  => tick % 462 == 61,     // the first marked landing
        1  => tick % 560 is 69 or 396,    // counterweight, then the lantern ellipse
        2  => tick % 536 is 59 or 333,    // take flight at the first and third dives
        4  => tick % 648 == 231,    // the breath replaces the geysers
        >=5 and <=9 => TideLord.HighDoor(id,tick,phase),
        >=10 and <=12 => TideLord.CanticleDoor(id,tick,phase),
        >=13 and <=15 => TideLord.MasqueDoor(id,tick,phase),
        16 => tick % 864 is 72 or 354,    // the needle, then a complete ellipse
        17 => tick % 829 == 114,    // the lantern sweeps away from the player
        18 => tick % 800 is 65 or 319,    // the equinox changes the axis of approach
        _ => false
    };

    internal readonly int Limit(int id) => Part switch
    {
        Fret.Catch => id switch { 0 => 99, 1 => 111, 2 => 115, _ => 122 },
        Fret.Land => 85,
        Fret.Gate => id switch { 5 => 112, 6 => 128, 7 => 109, 8 => 114, _ => 112 },
        Fret.Bend => 101,
        Fret.Write => 79,
        Fret.Mirror or Fret.Reprise => id == 12 ? 108 : 85,
        Fret.Sing => Downbeat(id) + 19,
        Fret.Won => 47,
        Fret.Missed => 21,
        _ => 0
    };

    // Engrave the direction before the player moves. Keep the whole score visible;
    // an audio mute, missed cue or changed music pack must never hide the answer.
    internal readonly int Downbeat(int id)
    {
        return (id, Beat) switch
        {
            (15, 0) => 48, (15, 1) => 92, (15, _) => 145,
            (16, 0) => 53, (16, 1) => 96, (16, _) => 139,
            (17, 0) => 50, (17, 1) => 105, (17, _) => 151,
            (18, 0) => 54, (18, 1) => 94, (18, _) => 146,
            (_, 0) => 51, (_, 1) => 97, (_, 2) => 140, _ => 185
        };
    }
    internal readonly Vector2 Note(int id, int step)
    {
        Vector2 outwards = new(Side, 0), up = new(0, -Gravity);
        Vector2 open = (outwards + up) * .70710678f, close = (up - outwards) * .70710678f;
        return id switch
        {
            15 => step switch { 0 => outwards, 1 => up, _ => -outwards },           // unfold
            16 => step switch { 0 => up, 1 => outwards, _ => -up },                 // quarter turns
            17 => step switch { 0 => outwards, 1 => Vector2.Zero, _ => -outwards }, // keep X quiet
            18 => step switch { 0 => open, 1 => -open, _ => close },                // opposed fish
            _ => (Movement, step) switch
            {
                (0, 0) => outwards, (0, 1) => -outwards, (0, _) => up,
                (1, 0) => close, (1, 1) => outwards, (1, _) => -close,
                (2, 0) => up, (2, 1) => Vector2.Zero, (2, _) => outwards,
                (_, 0) => -outwards, (_, 1) => open, (_, 2) => outwards, _ => close
            }
        };
    }

    // I: salt bell, reed lamp, loose pennant, falling shuttle, ember.
    // Position at an arbitrary age is shared by collision, drawing and the dotted lead.
    internal readonly Vector2 FloatAt(int id, int age)
    {
        float t = Math.Clamp(age / (float)Limit(id), 0f, 1f);
        float s = Side, g = Gravity;
        return Origin + (id switch
        {
            0 => new Vector2(s * (86 + 28 * t), -g * (20 + 79 * Sin(PI * t))),
            1 => new Vector2(s * (89 + 26 * Cos(Tau * t)), -g * (13 + 156 * (1 - t) * (1 - t))),
            2 => new Vector2(s * (194 - 154 * t), -g * (65 + 38 * Sin(Tau * t + .5f))),
            _ => new Vector2(s * (76 + 78 * t), -g * (16 + 110 * Abs(Sin(PI * (t * 1.42f + .14f))) * (1 - .45f * t)))
        });
    }

    internal readonly Vector2 Landing(int id)
    {
        float s = Side, g = Gravity;
        // Horizontal distance is measured from the catch; the height is measured
        // from takeoff. Catching a coal at the apex must not require a second jump.
        return new Vector2(Origin.X, Axis.Y) + (id switch
        {
            0 => new Vector2(s * 93, -g * 80),    // keep moving above the ripples
            1 => new Vector2(-s * 97, -g * 42),   // carry the light back across
            2 => new Vector2(-s * 115, -g * 18),  // ride the tailwind
            _ => new Vector2(s * 91, -g * 88)     // lift the coal
        });
    }

    // II: each gate is a finite segment with a specified positive normal. Moving
    // gates never collect a stationary player. Forked roots accept either branch.
    internal readonly void Gate(int id, int branch, int age, out Vector2 centre, out Vector2 normal, out float half)
    {
        float s = Side, g = Gravity, t = Math.Clamp(age / (float)Limit(id), 0f, 1f);
        bool bend = Part == Fret.Bend;
        Vector2 d;
        switch (id)
        {
            case 5:
                d = bend ? new Vector2(.8f * s, -.6f * g) : new Vector2(s, 0);
                centre = Origin + d * (bend ? 124 : 115 + 53 * t);
                half = bend ? 69 : 93;
                break;
            case 6:
                float wheel = (.19f + .93f * t) * (bend ? -1 : 1);
                // The second tooth climbs on the opposite flank, never below the floor.
                d = new Vector2(s * Cos(wheel) * (bend ? -1 : 1), -g * Abs(Sin(wheel)));
                centre = Origin + d * 143;
                half = 81;
                break;
            case 7:
                d = bend ? new Vector2(-s * .8f, -g * .6f) : new Vector2(branch * .8f, -g * .6f);
                centre = Origin + d * (bend ? 147 : 153);
                half = 74;
                break;
            case 8:
                float sun = (bend ? 1.12f : .35f) + (bend ? -.69f : .71f) * t;
                d = new Vector2(s * Cos(sun) * (bend ? -1 : 1), -g * Sin(sun));
                centre = Origin + new Vector2(s * (bend ? -112 : 113), -g * (bend ? 71 : 82));
                half = 84;
                break;
            default:
                d = bend ? new Vector2(s, 0) : new Vector2(0, -g);
                centre = Origin + (bend ? new Vector2(146 * s, -g * 19) : new Vector2(s * 48 * Sin(PI * t), -g * (108 + 53 * t)));
                half = bend ? 78 : 128;
                break;
        }
        normal = d;
    }

    internal readonly bool Crossed(int id, int branch, Vector2 p)
    {
        Gate(id, branch, Age, out Vector2 gate, out Vector2 n, out float half);
        Gate(id, branch, Age - 1, out Vector2 before, out Vector2 n0, out _);
        float a = Vector2.Dot(Last - before, n0), b = Vector2.Dot(p - gate, n);
        if (a >= 0 || b < 0 || Vector2.Dot(p - Last, n) < .18f) return false;
        Vector2 cut = Vector2.Lerp(Last - before, p - gate, -a / (b - a));
        return Abs(cut.X * n.Y - cut.Y * n.X) <= half;
    }

    internal static bool Along(Vector2 motion, Vector2 dir, float need)
    {
        // A diagonal fish needs both axes. The broad cardinal cone below alone
        // would let a straight horizontal run satisfy either diagonal note.
        if (Abs(dir.X) > .5f && Abs(dir.Y) > .5f && (motion.X * dir.X < 6 || motion.Y * dir.Y < 6)) return false;
        float v = Vector2.Dot(motion, dir);
        return v >= need && v * v >= .37f * motion.LengthSquared();
    }

    internal bool Rest(Vector2 p)
    {
        // A rest is lateral silence, not immobility. The player may dodge vertically.
        if (QuietTicks == 0 || Abs(p.X - QuietX) > 11)
        {
            QuietTicks = 1;
            QuietX = p.X;
        }
        else ++QuietTicks;
        return QuietTicks >= 14;
    }

    internal readonly Vector2 Turn(Vector2 v) => new(-v.Y * Side * Gravity, v.X * Side * Gravity);
    internal readonly Vector2 Answer(int id) => (id, Part) switch
    {
        (10, Fret.Reprise) => Turn(-Axis),
        (11, Fret.Reprise) => Axis,
        (12, Fret.Mirror) => Vector2.Normalize(Axis - Origin),
        (12, Fret.Reprise) => Axis,
        (13, Fret.Mirror) => Vector2.Zero,
        (14, Fret.Mirror) => Turn(Axis),
        (14, Fret.Reprise) => -Axis,
        _ => -Axis
    };

    internal readonly void WriteTo(BinaryWriter w)
    {
        w.Write((byte)Part);
        if (!Playing) return;
        w.Write((byte)Player);
        w.Write((byte)Age);
        w.Write((byte)((Master ? 1 : 0) | (Side < 0 ? 2 : 0) | (Gravity < 0 ? 4 : 0) | (Movement << 3) | (Beat << 5)));
        w.Write(Origin.X); w.Write(Origin.Y); w.Write(Axis.X); w.Write(Axis.Y);
    }

    internal static Counterphrase ReadFrom(BinaryReader r)
    {
        Counterphrase state = new() { Part = (Fret)r.ReadByte() };
        if (!state.Playing) return state;
        state.Player = r.ReadByte(); state.Age = r.ReadByte();
        int bits = r.ReadByte();
        state.Master = (bits & 1) != 0;
        state.Side = (bits & 2) == 0 ? 1 : -1;
        state.Gravity = (bits & 4) == 0 ? 1 : -1;
        state.Movement = bits >> 3 & 3;
        state.Beat = bits >> 5;
        state.Origin = new Vector2(r.ReadSingle(), r.ReadSingle());
        state.Axis = new Vector2(r.ReadSingle(), r.ReadSingle());
        if ((uint)state.Part > (uint)Fret.Missed || state.Beat > 3 ||
            !float.IsFinite(state.Origin.X + state.Origin.Y + state.Axis.X + state.Axis.Y)) return default;
        return state;
    }
}
