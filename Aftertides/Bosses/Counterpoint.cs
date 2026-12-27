using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using static System.MathF;

namespace Aftertides;

public abstract partial class TideLord
{
    private Counterphrase choir;
    private Player choirSoloist;
    private int lastSolo = -1;
    internal int ChoirStarts { get; private set; }
    internal int ChoirWins { get; private set; }
    internal int ChoirStage => (int)choir.Part;
    internal int ChoirAge => choir.Age;
    internal Counterphrase Phrase => choir;

    public override void SendExtraAI(BinaryWriter w){
        if (HasStorm) { Storm.Send(w); w.Write(Homeground); return; }
        choir.WriteTo(w);if(Index==19)WriteMirane(w);if(Index==18)WriteSyzygy(w);if(Index==17)WriteOssuary(w);if(Index==16)WriteMeridian(w);if(Index==15)WriteNoctiluca(w);if(Index==14)WriteRubyCourt(w);w.Write(curtainSide);if(Index is >=5 and <=9)WriteHighScore(w);if(Index is >=10 and <=12)WriteCanticle(w);if(Index==13)WriteMasque(w);w.Write(Homeground);}
    public override void ReceiveExtraAI(BinaryReader r)
    {
        if (HasStorm) {
            if (Authority) return;
            Storm.Receive(r);
            contact = dash = Tick > 0 && Storm.Touch;
            NPC.spriteDirection = Storm.Face;
            NPC.rotation = Storm.Lean * Storm.Face;
            Homeground = r.ReadBoolean();
            return;
        }
        Counterphrase incoming = Counterphrase.ReadFrom(r);
        if(Index==19)ReadMirane(r);if(Index==18)ReadSyzygy(r);if(Index==17)ReadOssuary(r);if(Index==16)ReadMeridian(r);if(Index==15)ReadNoctiluca(r);if(Index==14)ReadRubyCourt(r);NoteSide(r.ReadSByte());
        if(Index is >=5 and <=9)ReadHighScore(r);if(Index is >=10 and <=12)ReadCanticle(r);if(Index==13)ReadMasque(r);
        bool home = r.ReadBoolean();
        if (Authority) return;
        Homeground = home;
        bool change = incoming.Part != choir.Part || incoming.Player != choir.Player || incoming.Beat != choir.Beat;
        choir = Index is not (3 or 14 or 15 or 16 or 17 or 18 or 19) && (uint)incoming.Player < Main.maxPlayers ? incoming : default;
        if (change && choir.Playing && !Main.dedServ) CounterpointInk.Cue(Index, choir);
    }

    // Called in both wind-down branches (retreat and phase change). No delayed
    // payouts or old coordinates can survive a canceled, warped or abandoned phrase.
    private void ChoirReset()
    {
        if (!choir.Playing) return;
        choir = default;
        choirSoloist = null;
        if (Authority) NPC.netUpdate = true;
    }

    private bool Available(Player p) =>
        p != null && p.active && !p.dead && !p.ghost && p.statLife > 0 &&
        Vector2.DistanceSquared(p.Center, C) <= 1920f * 1920f;

    private Player ChooseVoice()
    {
        // Rotate the solo amongst nearby live players instead of resetting the
        // challenge every time Terraria selects a closer target.
        if (lastSolo < 0 && Available(Target)) return Target;
        for (int n = 1; n <= Main.maxPlayers; ++n)
        {
            Player p = Main.player[(lastSolo + n) % Main.maxPlayers];
            if (Available(p)) return p;
        }
        return null;
    }

    private static bool AirAt(Vector2 p)
    {
        if (!float.IsFinite(p.X + p.Y) || p.X < 40 || p.Y < 48 ||
            p.X > Main.maxTilesX * 16 - 40 || p.Y > Main.maxTilesY * 16 - 48) return false;
        Vector2 tl = p - new Vector2(9, 18);
        return !Collision.SolidCollision(tl, 18, 36) && !Collision.LavaCollision(tl, 18, 36);
    }

    private bool Possible()
    {
        if (choir.Part == Fret.Catch)
        {
            // A moving pickup can dip behind a lip, but it must have an approach.
            for (int t = 20; t < choir.Limit(Index); t += 17)
                if (AirAt(choir.FloatAt(Index, t))) return true;
            return false;
        }
        if (choir.Part == Fret.Land) return AirAt(choir.Landing(Index));
        if (choir.Part is not (Fret.Gate or Fret.Bend)) return true;
        choir.Gate(Index, choir.Side, 43, out Vector2 gate, out Vector2 n, out _);
        return AirAt(gate) && AirAt(gate + n * 17);
    }

    private void OpenChoir()
    {
        Player solo = ChooseVoice();
        if (solo == null) return;
        int side = Index switch
        {
            5 => 1, // the frost sweep runs to the right
            6 or 8 or 14 or 16 or 18 => ((ChoirStarts + Phase) & 1) == 0 ? 1 : -1,
            _ => Abs(solo.velocity.X) >= 1.25f ? (solo.velocity.X > 0 ? 1 : -1) : solo.Center.X >= C.X ? 1 : -1
        };
        choir = new Counterphrase
        {
            Part = (Index / 5) switch { 0 => Fret.Catch, 1 => Fret.Gate, 2 => Fret.Write, _ => Fret.Sing },
            Player = solo.whoAmI, Master = Main.masterMode, Movement = Phase, Side = side,
            Gravity = solo.gravDir < 0 ? -1 : 1, Origin = solo.Center, Last = solo.Center, Age = 1
        };
        if (!Possible())
        {
            // A blocked loom gap must not be "corrected" into a live beam.
            choir.Side *= -1;
            if (!Possible()) { choir = default; return; }
        }
        choirSoloist = solo;
        lastSolo = solo.whoAmI;
        ++ChoirStarts;
        ChoirChanged();
    }

    private void ChoirChanged()
    {
        NPC.netUpdate = true;
        if (!Main.dedServ) CounterpointInk.Cue(Index, choir);
    }

    private void ContinueChoir(Fret next, Vector2 p)
    {
        choir.Age = 1; choir.Part = next; choir.QuietTicks = 0;
        choir.Origin = p;
        if ((next is Fret.Land or Fret.Bend) && !Possible())
        {
            choir.Side *= -1;
            // A solid ceiling is not a skill check. If neither route is open,
            // pay for the first step rather than directing anyone through a wall.
            if (!Possible()) { ReturnChoir(p); return; }
        }
        ChoirChanged();
    }

    private void ReturnChoir(Vector2 p)
    {
        if (!Authority || !choir.Playing || choir.Finished) return;
        ++ChoirWins;
        ContinueChoir(Fret.Won, p);
        if (!NPC.active || NPC.life <= 1 || NPC.dontTakeDamage || NPC.immortal) return;
        // This is one server strike for the whole party, NOT one per client. It
        // must not award a kill on its own, delete an Echo or grant a duet stamp.
        int amount = Math.Min(NPC.life - 1, Math.Max(1, (int)(NPC.lifeMax * (choir.Master ? .012f : .008f))));
        var hit = new NPC.HitInfo { Damage = amount, SourceDamage = amount, HitDirection = C.X >= p.X ? 1 : -1 };
        NPC.StrikeNPC(hit, noPlayerInteraction: true);
        if (Main.netMode == NetmodeID.Server) NetMessage.SendStrikeNPC(NPC, hit);
    }

    private void ChoirStep()
    {
        if (Index is 3 or 19 || !(Main.expertMode || Main.masterMode))
        {
            ChoirReset();
            return;
        }
        if (!Authority)
        {
            // Interpolate only the presentation clock, never the result.
            if (choir.Playing && choir.Age < choir.Limit(Index)) ++choir.Age;
            if (choir.Part == Fret.Sing && choir.Age == choir.Downbeat(Index) && !Main.dedServ)
                CounterpointInk.Tap(choir);
            return;
        }
        if (choir.Playing && (choir.Movement != Phase || choir.Master != Main.masterMode)) ChoirReset();
        if (!choir.Playing)
        {
            if (Counterphrase.Entry(Index, Phase, Tick)) OpenChoir();
            return;
        }
        if ((uint)choir.Player >= Main.maxPlayers || Main.player[choir.Player] != choirSoloist ||
            !Available(choirSoloist) || (choirSoloist.gravDir < 0 ? -1 : 1) != choir.Gravity)
        {
            ChoirReset();
            return;
        }
        Vector2 p = choirSoloist.Center;
        if (++choir.Age > choir.Limit(Index))
        {
            if (choir.Finished) ChoirReset();
            else ContinueChoir(Fret.Missed, p);
            return;
        }
        if (choir.Finished) return;
        // Portals and mirrors may move the player across the entire arena in
        // a single tick. They should not produce a swept catch or a sung note.
        if (Vector2.DistanceSquared(choir.Last, p) > 96 * 96)
        {
            ContinueChoir(Fret.Missed, p);
            return;
        }
        switch (choir.Part)
        {
            case Fret.Catch:
            {
                var at = choir.FloatAt(Index, choir.Age);
                var before = choir.FloatAt(Index, choir.Age - 1);
                if (Caught(choir.Last - before, p - at))
                {
                    if (choir.Master)
                    {
                        choir.Axis = choir.Origin;
                        ContinueChoir(Fret.Land, p);
                    }
                    else ReturnChoir(p);
                }
                break;
            }
            case Fret.Land:
            {
                var at = choir.Landing(Index);
                if (Caught(choir.Last - at, p - at)) ReturnChoir(p);
                break;
            }
            case Fret.Gate:
            case Fret.Bend:
            {
                bool left = choir.Fork(Index) && choir.Crossed(Index, -1, p);
                if (left || choir.Crossed(Index, 1, p))
                {
                    if (choir.Master && choir.Part == Fret.Gate)
                    {
                        if (Index == 7) choir.Side = left ? -1 : 1;
                        ContinueChoir(Fret.Bend, p);
                    }
                    else ReturnChoir(p);
                }
                break;
            }
            case Fret.Write: WriteChoir(p); break;
            case Fret.Mirror:
            case Fret.Reprise: ReflectChoir(p); break;
            case Fret.Sing: SingChoir(p); break;
        }
        choir.Last = p;
    }

    internal static bool Caught(Vector2 a, Vector2 b)
    {
        // Distance of the nearest point on the relative-motion segment. A fast
        // dash can intersect the engraving even if both endpoints lie outside.
        Vector2 delta = b - a;
        float t = Math.Clamp(-Vector2.Dot(a, delta) / Max(.001f, delta.LengthSquared()), 0f, 1f);
        return (a + delta * t).LengthSquared() <= 33 * 33;
    }

    private void WriteChoir(Vector2 p)
    {
        // Let even a flying player see the writing beat before it turns around.
        if (choir.Age < 15) return;
        Vector2 path = p - choir.Origin;
        if (Index is 11 or 13) path.Y = 0;
        // The ray keeps the original footprint. The others quantize the path
        // to a cardinal direction so the echo can be read while dodging.
        float length = Index == 12 ? 117 : 78;
        if (path.LengthSquared() < length * length) return;
        var axis = Abs(path.X) >= Abs(path.Y) ? new Vector2(Math.Sign(path.X), 0) : new Vector2(0, Math.Sign(path.Y));
        if (Index == 12)
        {
            choir.Axis = choir.Origin;
            ContinueChoir(Fret.Mirror, p);
            return;
        }
        choir.Axis = axis;
        if (Index == 14 && !AirAt(p + choir.Turn(axis) * 70)) choir.Side *= -1;
        ContinueChoir(Fret.Mirror, p);
    }

    private void ReflectChoir(Vector2 p)
    {
        Vector2 answer = choir.Answer(Index);
        bool played;
        if (Index == 12 && choir.Part == Fret.Mirror)
            played = Caught(choir.Last - choir.Axis, p - choir.Axis);
        else if (answer == Vector2.Zero) played = choir.Rest(p);
        else played = Counterphrase.Along(p - choir.Origin, answer, 71);
        if (!played) return;
        if (choir.Master && choir.Part == Fret.Mirror)
        {
            if (Index == 12)
                choir.Axis = (choir.Origin - choir.Axis).SafeNormalize(Vector2.UnitX);
            if (Index == 10 && !AirAt(p + choir.Turn(-choir.Axis) * 71)) choir.Side *= -1;
            ContinueChoir(Fret.Reprise, p);
        }
        else ReturnChoir(p);
    }

    private void SingChoir(Vector2 p)
    {
        int dt = choir.Age - choir.Downbeat(Index);
        if (dt < -15) return;
        if (dt == -15) choir.Sample = p;
        if (dt == 0 && !Main.dedServ) CounterpointInk.Tap(choir);
        Vector2 note = choir.Note(Index, choir.Beat);
        if (note == Vector2.Zero)
        {
            if (!choir.Rest(p) || dt < 0) return;
        }
        else if (dt < 0 || !Counterphrase.Along(p - choir.Sample, note, 33)) return;

        if (choir.Beat + 1 >= choir.Count(Index)) ReturnChoir(p);
        else
        {
            ++choir.Beat;
            choir.QuietTicks = 0;
            ChoirChanged();
        }
    }
}
