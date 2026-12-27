// Compact familiars. School and Lead remain the only owners of combat state.
// Every visual lane observes its own live Rill, including the tip-first fibres.
using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

public sealed partial class WakeFriend
{
    Crest.Track crestBody, crestNear, crestFar, crestThird, crestTail;
    int crestAge, crestNote, crestClock, crestReflect, crestTarget = -2;
    float crestFacing, crestBank;
    bool crestDirected, crestCharge;
    ulong crestOrderHit;
    internal float CrestPresence { get; private set; } = 1;

    void CrestRelease()
    {
        crestBody.Clear();
        CrestClearLanes();
    }
    void CrestClearLanes()
    {
        crestNear.Clear();
        crestFar.Clear();
        crestThird.Clear();
        crestTail.Clear();
    }

    string CrestActor => Slot switch {
        3 => "Bellcrab", 11 => "Paperkite", 19 => "Ventling", 23 => "Snowfoot",
        35 => "Amberwing", 43 => "Glidefin", 51 => "Secondpaw", 59 => "Rosebird",
        71 => "Owlglass", 75 => "Twinfin", _ => null
    };

    string CrestCue => Slot switch {
        3 => "Knell", 11 => "Fold", 19 => "Simmer", 23 => "Stamp",
        35 => "Roll", 43 => "Lens", 51 => "Haste", 59 => "Plume",
        71 => "Shutter", 75 => "Dart", _ => null
    };

    void CrestSummon(Player owner, bool ordered)
    {
        if (owner.itemAnimation <= 0 || !WakeGrip.Matches(owner.HeldItem,Slot)) return;
        int t = Math.Max(0,owner.itemAnimationMax - owner.itemAnimation);
        int face = owner.direction;
        float lift = Ease(t / 5f), snap = Ease((t - 5) / 4f);
        float coast = Ease((t - 11) / 15f);
        float pulse = Sin(PI * Window(t, 5, 17));
        float rest = Sin(PI * Window(t, 11, 26));
        float aim, arm, lean, drop;
        // The working ends have different mass and balance. A lantern
        // stays level, a folded fan opens to the side, the watch hangs
        // from its chain and the bell reverses after the clapper lands.
        switch (Slot) {
            case 3:
                float ring = Sin(Max(0, t - 8) * .85f) * Exp(-Max(0, t - 9) * .19f);
                aim = -.69f - .58f * lift + 1.09f * snap - .47f * coast + .22f * ring;
                arm = -.47f - .53f * lift + .87f * snap;
                lean = .18f * pulse - .05f; drop = 1.88f * pulse;
                break;
            case 11:
                float fan = Ease((t - 3) / 6f) - Ease((t - 10) / 9f);
                aim = -.08f - .28f * lift + 1.02f * fan + .17f * coast;
                arm = -.14f + .33f * fan - .26f * rest;
                lean = -.08f * lift + .28f * fan; drop = -1.1f + 2 * fan;
                break;
            case 19:
                float press = Ease((t - 6) / 6f) - Ease((t - 14) / 12f);
                aim = -.57f - .46f * lift + 1.26f * press + .58f * coast;
                arm = -.3f - .36f * lift + .68f * press;
                lean = .27f * press - .03f; drop = 3.4f * press;
                break;
            case 23:
                float stamp = Ease((t - 4) / 4f) - Ease((t - 8) / 11f);
                aim = -.56f - .73f * lift + 1.52f * stamp + .84f * coast;
                arm = -.43f - .38f * lift + 1.03f * stamp;
                lean = .21f * stamp - .08f; drop = -1.8f + 5.1f * stamp;
                break;
            case 35:
                aim = -.24f - .78f * Ease(t / 7f) + .75f * coast;
                arm = -.12f - .57f * lift + .41f * coast;
                lean = -.18f * pulse + .1f * rest; drop = -2.1f * pulse;
                break;
            case 43:
                aim = -.76f + .82f * lift - 1.11f * rest;
                arm = -.38f + .48f * lift - .97f * rest;
                lean = .16f * pulse - .07f; drop = 2.1f * pulse - 1.6f * rest;
                break;
            case 51:
                aim = 1.28f - .64f * Sin(t * .37f) * (1 - coast);
                arm = -.32f - .55f * lift + .32f * coast;
                lean = -.07f + .14f * pulse; drop = -1.7f * lift;
                break;
            case 59:
                aim = .42f - .71f * lift + .49f * snap + .26f * rest;
                arm = -.09f - .3f * lift + .42f * pulse;
                lean = .21f * pulse - .11f; drop = -2.45f * lift + 2.1f * pulse;
                break;
            case 71:
                aim = -.07f - .19f * pulse + .07f * coast;
                arm = -.1f - .58f * Ease(t / 9f) + .5f * coast;
                lean = -.07f + .09f * pulse; drop = -.42f - 2.4f * pulse;
                break;
            default:
                aim = -.72f + .91f * pulse - .32f * rest;
                arm = -.25f + .42f * pulse - .56f * rest;
                lean = .19f * pulse - .15f * rest; drop = 1.95f * pulse - 1.6f * rest;
                break;
        }
        float length = Slot switch { 11 => 54, 51 => 38, 59 => 48, 71 => 46, _ => 52 };
        if (ordered) {
            aim = Slot switch { 51 => 1.38f - .46f * pulse, 71 => -.1f, 59 => .13f,
                11 => -.1f - .31f * pulse, _ => -.49f - .25f * pulse };
            arm = -.22f - .22f * pulse;
            lean = .13f * pulse; drop = 1.14f * pulse;
        }
        owner.GetModPlayer<WakeGrip>().Sample(Slot,t + 1, new Vector2(face * Cos(aim), Sin(aim)),
            length - 14,new Vector3(Atan2(Sin(arm),face * Cos(arm)), face * lean, drop));
    }

    void CrestFriend(Player owner, NPC target, bool ordered)
    {
        if (!Crest.Enabled) return;
        var p = Projectile;
        var mix = owner.GetModPlayer<WakeGrip>();
        CrestPresence = mix.CrestWeight(Slot);
        int age = crestAge++, id = ordered ? ConductMark : target?.whoAmI ?? -1;
        if (age == 0) Crest.Sound(CrestCue + "Pact", Actor, .32f);
        bool active = ordered || target != null && rallied;
        int note = ordered ? ConductNote : active && (Slot == 71 ? visiblePier : chiming) ? 1 + Verse : 0;
        if (crestDirected != ordered || crestTarget != id || note != crestNote || !ordered && Frame == 1) {
            CrestClearLanes();
            crestClock = 0;
            crestCharge = false;
            crestReflect = 0;
            crestTarget = id;
            crestNote = note;
            crestDirected = ordered;
        }
        CrestSummon(owner, ordered);
        int tick = ordered ? ConductBeat : Frame;
        int duration = Spec.Duration;
        float side = crestFacing == 0 ? owner.direction : crestFacing;
        Vector2 motion = p.velocity;
        if (!active) side = Abs(motion.X) > 4 ? Sign(motion.X) : owner.direction;
        else if (!ordered) {
            side = Slot switch {
                3 => Hand * (Frame < 24 ? 1 : -1),
                11 => Hand,
                19 => Abs(motion.X) > 2 ? Sign(motion.X) : side,
                23 => Hand * (((int)(p.ai[2] - 1) / duration & 1) == 0 ? -1 : 1),
                35 => Hand * (Verse == 0 ? -1 : 1),
                43 => Hand * (Verse == 0 ? -1 : 1),
                51 or 59 => Hand,
                71 => -Hand,
                75 => Hand * (Verse == 0 ? -1 : 1),
                _ => side
            };
        } else if (Slot is 59 or 71 && note > 0) {
            if (Abs(ConductTo.X - Actor.X) > 2) side = Sign(ConductTo.X - Actor.X);
        } else if (Abs(motion.X) > 2 && !(Slot == 59 && tick is >= 35 and <= 38)) {
            side = Sign(motion.X);
        }
        bool turn = crestFacing != 0 && crestFacing != side;
        crestFacing = side;
        float speed = Sat(motion.Length() / 24);
        float pitch = active && !ordered ? angle : motion.X * .011f;
        if ((ordered || Slot == 11 && note > 0) && speed > .19f)
            pitch = Atan2(motion.Y, Abs(motion.X) + 3) * side;
        if (Slot == 71) pitch = ordered ? 0 : angle;
        crestBank = MathHelper.Lerp(crestBank, Math.Clamp(pitch, -.94f, .94f), .59f);
        Vector2 size = active && !ordered && schoolLive ? schoolPose : Vector2.One;
        if (turn) size.X *= .8f;
        if (ordered && note > 0) size *= new Vector2(1.12f + .07f * speed, 1.08f);
        int clock = active ? (tick - 1) % duration : age % 24;
        // During a command both colours move together. The split pose
        // belongs only to the ordinary two-part hunting pattern.
        bool pair = Slot == 75 && ordered;
        if (pair) clock = age % 24;
        string body = active && !pair ? CrestActor : CrestIdle;
        if (Slot == 59 && ordered) {
            // The two right-click actions last longer than a normal pair.
            // Keep facing the target when drawing back for the second blow.
            bool drop = tick is >= 13 and <= 28;
            bool thrust = tick is >= 35 and <= 53;
            body = drop || thrust ? CrestActor : CrestIdle;
            clock = drop ? tick - 13 : thrust ? tick - 18 : age % 24;
        }
        crestBody.Pose(p, body, clock, Actor, crestBank, side * size.X, size.Y, depth: 6);

        if (note <= 0) {
            // A short pressure remnant only on the centreline. The side
            // checks still account for off-centre contacts, never extra shots.
            if (Slot == 59 && !ordered && active && lightOn && schoolLive &&
                schoolBeat - schoolRest is >= 1 and <= 4) {
                int close = schoolBeat - schoolRest;
                CrestFibre(ref crestNear, 0, Verse == 0 ? "Bendback" : "Furl", close - 1, 1, close);
            }
            return;
        }
        int release = Slot == 59 && ordered && note == 1 ? 5 : 0;
        if (crestClock == release && mix.CrestVoice(Slot, p.identity, false))
            Crest.Sound(Slot == 59 && note == 2 ? "Drivepin" : CrestCue, Actor,
                (ordered ? .38f : Seat == 0 ? .29f : .19f) * (.6f + .4f * CrestPresence));
        if (ordered) CrestOrder(crestClock, note);
        else CrestHunt(crestClock);
        ++crestClock;
    }

    string CrestIdle => Slot switch {
        3 => "Tinker", 11 => "Flutter", 19 => "Smoulder", 23 => "Sniff",
        35 => "Drone", 43 => "Driftfin", 51 => "Loiter", 59 => "Strut",
        71 => "Hoot", 75 => "Shoalmates", _ => null
    };

    bool CrestRill(int lane) => schoolLive && school[lane].Touched == Frame && school[lane].Count > 0;

    // Sweep is a short, bowed segment. Its root and tip travel independently.
    // The index at half length measures the camber sign in local coordinates.
    void CrestFibre(ref Crest.Track fx, int lane, string name, int t, float width, int close = 0)
    {
        if (!schoolLive || school[lane].Touched != Frame - close || school[lane].Count <= 0) {
            fx.Clear();
            return;
        }
        var r = school[lane];
        Vector2 a = r.Spine[r.Count - 1], b = r.Head;
        float bow = Vector2.Dot(r.Spine[r.Count / 2] - a, Side((b-a).SafeNormalize(Vector2.UnitX)));
        if (close > 0) {
            if (Vector2.DistanceSquared(a, elbow) > 48 * 48) { fx.Clear(); return; }
            b += elbow - a;
            a = elbow;
        }
        if (Slot == 59) {
            // Set the socket just below the beak. Keep the other end
            // pinned to the actual live tip through turns and target swaps.
            a -= Vector2.UnitY * 3;
            bow = Hand;
        }
        width *= Sqrt(CrestPresence);
        fx.Span(Projectile, name, t, a, b, bow < 0 ? -width : width, CrestPresence);
    }
    void CrestWake(string name, int clock, int samples, float width = 1)
    {
        var r = school[0];
        if (r.Count < 2) { crestTail.Clear(); return; }
        var a = r.Spine[Math.Min(samples,r.Count - 1)];
        var b = r.Head;
        float stretch = Sat(Vector2.Distance(a,b) / 28);
        crestTail.Span(Projectile, name, clock, a, b, width * (.28f + .72f * stretch), stretch);
    }
    void CrestHunt(int t)
    {
        var p = Projectile;
        if (Slot == 71) {
            crestNear.Span(p, "Lamplight", t, wick, lensTip);
            if (metWall && !crestCharge) {
                crestCharge = true;
                Crest.Emit(p, "Glassdust", lensTip, (wick - lensTip).ToRotation(), .74f);
            }
            return;
        }
        if (Slot == 43) {
            CrestFibre(ref crestNear, 0, "Incident", t, 1);
            CrestFibre(ref crestFar, 1, "Reflected", t, 1);
            if (CrestRill(1)) {
                if (crestReflect < 8)
                    crestThird.Pose(p, "Hinge", crestReflect++, hammer, school[1].Tangent.ToRotation(),
                        opacity: CrestPresence);
                else crestThird.Clear();
            } else crestThird.Clear();
            return;
        }
        if (Slot == 59) {
            CrestFibre(ref crestNear, 0, Verse == 0 ? "Eyelet" : "Pennon", t, 1);
            return;
        }
        if (Slot == 23) {
            if (Frame == 25) {
                float bank = Hand * ((((int)p.ai[2] - 1) / Spec.Duration & 1) == 0 ? 1 : -1);
                Crest.Emit(p, "Snowdust", imprint, depth: 5);
                crestNear.Pose(p, "Froststamp", 0, imprint, 0, bank, 1);
            } else if (crestNear.Live) {
                float bank = Hand * ((((int)p.ai[2] - 1) / Spec.Duration & 1) == 0 ? 1 : -1);
                crestNear.Pose(p, "Froststamp", Frame - 25, imprint, 0, bank, 1);
            }
            return;
        }
        if (!CrestRill(0)) { CrestClearLanes(); return; }
        var r = school[0];
        switch (Slot) {
            case 3:
                if (Frame == 24) Crest.Sound("Returnbell", Actor, .22f);
                CrestWake("Kickup", t, 3);
                break;
            case 11:
                CrestWake("Paperwake", t, 4);
                break;
            case 19:
                // The last five samples are still hot in Roll. Keep the
                // glowing fragments in world space for exactly that interval.
                crestNear.Pose(p, "Livecoal", t, r.Head, r.Tangent.ToRotation());
                if (schoolBeat >= 7 && r.Count > 1)
                    Crest.Emit(p, "Clinker", r.Head, r.Tangent.ToRotation(),
                        Math.Clamp(Vector2.Distance(r.Head, r.Spine[1]) / 14, .6f, 1.14f), .87f, 3);
                break;
            case 35:
                crestNear.Pose(p, "Sunstone", t, r.Head, 0, Hand * (Verse == 0 ? -1 : 1));
                CrestWake("Amberwake", t, 3);
                break;
            case 51:
                CrestWake(Verse == 0 ? "Fleet" : "Rewind", t, 4);
                if (Verse == 0 && t is 3 or 7 or 11)
                    Crest.Emit(p, "Footfall", Actor + new Vector2(0, 10), angle, depth: 2);
                break;
            case 75:
                crestNear.Pose(p, Verse == 0 ? "Brightfin" : "Darkfin", t, r.Head,
                    r.Tangent.ToRotation(), 1, r.Tangent.X < 0 ? -1 : 1, depth: 6);
                CrestWake(Verse == 0 ? "Daycurrent" : "Nightcurrent", t, 3);
                break;
        }
    }

    // A conductor's first minion switches to Lead's published endpoints.
    // Extra jumps, wall reflection and the stored reverse path change those
    // samples in the game code. No controller input is read by this layer.
    void CrestOrder(int t, int note)
    {
        var p = Projectile;
        var a = ConductFrom;
        var b = ConductTo;
        var axis = (b - a).SafeNormalize(new Vector2(crestFacing, 0));
        if (Slot == 71) {
            crestNear.Span(p, "Lamplight", t, a, b, ConductWidth / 19);
            return;
        }
        if (Slot == 59) {
            if (note == 1) {
                // Show the descending stroke inside the wide hit volume.
                // Keep the real height and keep its axis within one radius
                // of the sample. The end caps never draw an orbiting tail.
                float strength = Sat((t - 3) / 3f) * Sat((18 - t) / 4f);
                if (strength <= 0) { crestNear.Clear(); return; }
                b.X += Math.Clamp(Actor.X + 133 * crestFacing - b.X, -24, 24);
                float length = Math.Clamp((b.Y - a.Y) / 15f, .58f, 1.65f);
                crestNear.Pose(p, "Heartpin", t, b, PI * .5f, length, .87f * strength,
                    strength * Sqrt(CrestPresence));
                return;
            }
            float weight = ConductRoute == 1 ? 1.14f : 1.32f;
            float reach = Math.Clamp((b - a).Length() / 17f, .56f, 1.44f);
            crestNear.Pose(p, "Heartpin", t, b, axis.ToRotation(), reach, weight, Sqrt(CrestPresence));
            return;
        }
        if (Slot == 23 && note == 2 && t == 0) {
            Crest.Emit(p, "Snowdust", a, 0, 1.25f);
        }
        if (Slot == 35)
            crestNear.Pose(p, "Sunstone", t, b, 0, crestFacing * 1.28f, 1.28f, .85f);
        if (Slot == 19 && t % 2 == 0)
            Crest.Emit(p, "Clinker", b, axis.ToRotation(), 1.43f, .82f, 3);
        string wake = Slot switch {
            3 => "Kickup", 11 => "Paperwake", 19 => "Firewake", 23 => "Snowrush",
            35 => "Amberwake", 43 => "Glassrush", 51 => note == 1 ? "Fleet" : "Rewind",
            _ => note == 1 ? "Daycurrent" : "Nightcurrent"
        };
        float span = Min(62, (b - a).Length() * 2.8f);
        crestTail.Span(p, wake, t, b - axis * span, b, Math.Clamp(ConductWidth / 32, 1, 1.78f));
    }

    void CrestCommandContact(NPC n)
    {
        Vector2 d = ConductTo - ConductFrom;
        float u = Sat(Vector2.Dot(n.Center - ConductFrom, d) / Max(.01f, d.LengthSquared()));
        var at = Vector2.Clamp(ConductFrom + d * u, n.position, n.position + n.Size);
        Crest.Touch(Projectile, ref crestOrderHit, Slot, at, d.ToRotation(), true);
    }
}
