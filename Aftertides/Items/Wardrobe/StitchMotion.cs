using System;
using Microsoft.Xna.Framework;

namespace Aftertides;

// One state machine per wearer. No world state is read here: scripted probes
// can replay complete paths, including reversed gravity and off-beat hits.
// Positions, velocities and hit vectors are in world pixels; deadlines use
// player updates, not projectile updates or renderer frames.
public sealed class StitchMotion
{
    public int Set { get; private set; } = -1;
    public int Active { get; private set; }
    public int Rest { get; private set; }
    public int Pips { get; private set; }
    public bool Opened { get; private set; }

    internal Vector2 Pin => anchor;
    internal Vector2 Fork => second;
    internal int Age => age;
    internal int SideMask => mask;
    internal int Bearing => direction;
    internal bool HavePin => Pips > 0 && Group is 7 or 9 or 12 or 15 or 16 or 19;
    int Group => Set / 4;
    int age, quiet, mask, direction, still;
    bool proposal, hasPrevious;
    Vector2 anchor, second, previous;

    // A loadout switch cancels the visible window. UndertideStitch carries its
    // unused duration and rest forward, so swapping cannot farm a mana pulse.
    public void Begin(int set, int lockout = 0)
    {
        Set = (uint)set < 80 ? set : -1;
        Rest = Set < 0 ? 0 : Math.Clamp(lockout, 0, 900);
        Active = 0;
        Opened = false;
        hasPrevious = false;
        Forget();
    }

    void Forget()
    {
        age = quiet = Pips = mask = direction = still = 0;
        proposal = false;
        anchor = second = Vector2.Zero;
    }

    void Bloom()
    {
        Forget();
        Active = Wardrobe.Timing[Group].span;
        Opened = true;
    }

    void First(Vector2 at)
    {
        Pips = 1; age = quiet = 0;
        anchor = at;
    }

    static int Sector(Vector2 d)
    {
        if (d.LengthSquared() < 1) return 0;
        return Math.Abs(d.X) >= Math.Abs(d.Y)
            ? d.X < 0 ? 1 : 2
            : d.Y < 0 ? 4 : 8;
    }

    void NewSector(int bit, int need)
    {
        if ((mask & bit) != 0 || bit == 0) return;
        if (mask == 0) age = 0;
        mask |= bit;
        if (++Pips >= need) proposal = true;
    }

    public void Hurt()
    {
        if (Set >= 0 && Group == 17 && !proposal) Forget();
    }

    public void Strike(Vector2 at, Vector2 target, float gravity, bool kill)
    {
        if (Set < 0 || Active > 0 || Rest > 0 || proposal) return;
        // Projectiles can report a hit before the first equipment pass on a
        // late join. Seed the baseline here too, and reject a teleported point.
        if (hasPrevious && Vector2.DistanceSquared(at, previous) > 96*96) Forget();
        if (!hasPrevious) { previous = at; hasPrevious = true; }
        Vector2 d = target - at;
        switch (Group) {
            case 3: // Cracks must be joined with distinct stitches.
                if (Pips > 0 && quiet < 15) return;
                if (Pips == 0) First(at);
                else if (++Pips == 3) proposal = true;
                quiet = 0;
                break;
            case 4:
                if (Pips == 0) First(at);
                else if (Pips == 1 && quiet != 0) Pips = 2;
                quiet = 0;
                break;
            case 6: NewSector(Sector(d), 2); break;
            case 7:
            case 12:
                if (Pips == 0) First(at);
                break;
            case 8:
                if (Pips == 2) proposal = true;
                break;
            case 10: NewSector(d.LengthSquared() <= 192*192 ? 1 : 2, 2); break;
            case 11: NewSector(d.X < 0 ? 1 : d.X > 0 ? 2 : 0, 2); break;
            case 13:
                if (Pips == 0) First(at);
                else if (age is >= 45 and <= 75) proposal = true;
                break;
            case 14: NewSector(Sector(d), 3); break;
            case 15:
                if (Pips == 0 && d.Y * gravity < 0) First(at);
                break;
            case 17:
                if (kill) proposal = true;
                else if (Pips == 0) First(at);
                quiet = 0;
                break;
            case 18: NewSector(d.Y < 0 ? 1 : d.Y > 0 ? 2 : 0, 2); break;
            case 19:
                if (Pips == 0) First(at);
                else if (Vector2.DistanceSquared(at, anchor) >= 128*128) {
                    if (Pips == 1) { second = at; Pips = 2; }
                    else if (Vector2.DistanceSquared(at, second) >= 128*128) proposal = true;
                }
                break;
        }
    }

    public void Tick(Vector2 at, Vector2 speed, float gravity, bool free, bool answered)
    {
        Opened = false;
        if (Set < 0) return;

        bool jumpCut = hasPrevious && Vector2.DistanceSquared(at, previous) > 96*96;
        previous = at;
        hasPrevious = true;

        if (Active > 0) {
            if (--Active == 0) Rest = Wardrobe.Timing[Group].rest;
            return;
        }
        if (Rest > 0 && --Rest > 0) return;
        if (proposal || (Group == 19 && answered)) { Bloom(); return; }
        if (jumpCut) Forget(); // A recall or teleport does not traverse a path.
        if (!free && Group is 0 or 1 or 2 or 5 or 7 or 8 or 9 or 12 or 15 or 16) {
            Forget(); return;
        }

        if (Pips > 0) {
            age = Math.Min(age + 1, 3600);
            quiet = Math.Min(quiet + 1, 3600);
        }
        float vx = speed.X, vy = speed.Y * gravity;
        switch (Group) {
            case 0: // Start on ascent, hear the second bell only on landing.
                if (Pips == 0 && vy < -.5f) First(at);
                if (Pips != 0 && vy > .1f) Pips = 2;
                if (Pips == 2 && Math.Abs(vy) <= .01f) {
                    if (age >= 15) Bloom(); else Forget();
                }
                break;
            case 1: Lamplight(at, speed); break;
            case 2:
                if (Math.Abs(vy) <= .01f) { Forget(); break; }
                if (Math.Abs(vx) >= 1) {
                    int side = Math.Sign(vx);
                    if (Pips != 0 && direction != side) Bloom();
                    else { direction = side; Pips = 1; }
                }
                break;
            case 3: if (age > 180) Forget(); break;
            case 4:
                if (Pips == 1 && age > 120) Forget();
                else if (Pips == 2 && (quiet >= 30 || age >= 180)) Bloom();
                break;
            case 5: Trail(at, vx); break;
            case 6: if (age > 240) Forget(); break;
            case 7:
                if (age > 180) Forget();
                else if (Pips != 0 && Math.Abs(at.X - anchor.X) >= 112) Bloom();
                break;
            case 8:
                if (vy < -.5f) First(at);
                if (Pips == 1 && vy > .1f) { Pips = 2; age = 0; }
                if (age > 90) Forget();
                break;
            case 9: Sound(at, gravity); break;
            case 10:
            case 11: if (age > 300) Forget(); break;
            case 12:
                if (age == 120) {
                    if (Vector2.DistanceSquared(at, anchor) >= 128*128) Bloom();
                    else Forget();
                }
                break;
            case 13: if (age > 75) Forget(); break;
            case 14:
            case 18:
            case 19: if (age > 360) Forget(); break;
            case 15:
                if (age > 240) Forget();
                else if (Pips != 0 && (anchor.Y - at.Y) * gravity >= 160) Bloom();
                break;
            case 16: Compass(at); break;
            case 17:
                if (age == 300) {
                    if (quiet <= 60) Bloom(); else Forget();
                }
                break;
        }
    }

    // A pause need not be suicidal in a moving fight. A player can shelter
    // the wick in brief rests, or carry it through two well-separated turns.
    // Two keyboard taps on the same pixel are never a swinging lantern.
    void Lamplight(Vector2 at, Vector2 speed)
    {
        if (Pips == 2) {
            if (Math.Abs(speed.X) >= 1f) Bloom();
            return;
        }
        if (age > 180) Forget();
        if (speed.LengthSquared() < .015f) {
            if (Pips == 0) First(at);
            if (++still >= 30) Pips = 2;
            return;
        }
        if (Math.Abs(speed.X) < 1f) return;
        int next = Math.Sign(speed.X);
        if (direction == 0 || next == direction) { direction = next; return; }
        direction = next;
        if (mask == 1 && Math.Abs(anchor.X - at.X) >= 64) { Bloom(); return; }
        if (Pips == 0) First(at);
        mask = 1;
        anchor = at;
    }

    void Trail(Vector2 at, float vx)
    {
        if (Math.Abs(vx) < .1f) return;
        int side = Math.Sign(vx);
        if (direction != side) {
            First(at); direction = side;
        }
        float length = (at.X - anchor.X) * side;
        if (length >= 224f) Bloom();
        else if (length >= 112f) Pips = 2;
    }

    void Sound(Vector2 at, float gravity)
    {
        if (Pips == 0 || (Pips == 1 && (at.Y - anchor.Y) * gravity < 0f)) First(at);
        float depth = (at.Y - anchor.Y) * gravity;
        if (Pips == 1 && depth >= 128) {
            Pips = 2; age = 0; anchor = at;
        }
        else if (Pips == 2) {
            if (age > 180) Forget();
            else if (depth > 0f) anchor = at;
            else if (depth <= -64f) Bloom();
        }
    }

    void Compass(Vector2 at)
    {
        if (age > 360) Forget();
        if (Pips == 0) { First(at); return; }
        float x = Math.Abs(at.X - anchor.X), y = Math.Abs(at.Y - anchor.Y);
        if (Pips == 1 && Math.Max(x, y) >= 128) {
            direction = x >= y ? 1 : 2;
            Pips = 2;
            anchor = at;
        }
        else if (Pips == 2 && (direction == 1 ? y : x) >= 128) Bloom();
    }
}
