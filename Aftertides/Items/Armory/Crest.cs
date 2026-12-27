// Presentation only. Slot numbers are zero-based. All positions below come
// from the existing projectile, never a second simulation or the local mouse.
using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.CameraModifiers;
using Aftertides.Effects;
using static System.MathF;

namespace Aftertides;

internal static class Crest
{
    internal static bool Cast(int slot) => slot is 1 or 10 or 17;
    internal static bool Pet(int slot) => slot is 3 or 11 or 19 or 23 or 35 or 43 or 51 or 59 or 71 or 75;
    internal static bool Has(int slot) => Cast(slot) || Pet(slot) || slot is 81 or 83;
    internal static bool Enabled => EffectManager.CanRun;

    // Short sounds have their own voice cap. A flock may not evict the
    // player's stronger release or stack twelve identical impacts.
    internal static void Sound(string file, Vector2 at, float gain)
    {
        if (Main.dedServ) return;
        SoundEngine.PlaySound(new SoundStyle("Aftertides/Sounds/Crest/" + file) {
            Volume = gain, PitchVariance = .042f, MaxInstances = 2,
            SoundLimitBehavior = SoundLimitBehavior.ReplaceOldest
        }, at);
    }

    static int Seed(Projectile p) => unchecked(31 + p.identity * 1531 + p.owner * 2971);
    internal static float Ink(Projectile p) => p.owner == Main.myPlayer ? 1 : .68f;
    static Color Tint(float opacity) => new(255, 255, 255, (int)(255 * Math.Clamp(opacity, 0, 1)));

    // Discrete events have a world-space lifetime. Stopping, turning or
    // retargeting the source does not drag its spray or cinders along.
    internal static bool Emit(Projectile p, string name, Vector2 at, float angle = 0, float size = 1,
        float opacity = 1, int depth = 7, int start = 0)
    {
        if (!Enabled) return false;
        return EffectManager.Play("Crest/" + name, at, EffectRenderLayer.FrontProjectiles, depth,
                Seed(p) ^ (int)Main.GameUpdateCount, start)
            .SetRotation(angle).SetScale(size).SetColor(Tint(Ink(p) * opacity)).IsAlive();
    }

    // Non-looping articulated models are clocked by AI. On animation wrap,
    // a new verse or a late-join correction, seek to the observed sample.
    internal struct Track
    {
        EffectInstance fx;
        int last;
        string project;
        internal bool Live => fx?.IsAlive() == true;
        internal void Clear()
        {
            fx?.Stop();
            fx = null;
            project = null;
        }
        internal bool Pose(Projectile p, string name, int clock, Vector2 at, float angle = 0,
            float x = 1, float y = 1, float opacity = 1, int depth = 4, float speed = 1)
        {
            if (!Enabled) return false;
            if (project != name || clock != last + 1 || !Live) {
                Clear();
                project = name;
                fx = EffectManager.Play("Crest/" + name, at, EffectRenderLayer.FrontProjectiles,
                    depth, Seed(p), Math.Max(0, (int)(clock * speed)));
                if (speed != 1) fx.SetSpeed(speed);
            }
            last = clock;
            fx.SetPosition(at).SetRotation(angle).SetScale(new Vector3(x, y, 1))
                .SetColor(Tint(Ink(p) * opacity));
            return Live;
        }
        internal bool Span(Projectile p, string name, int clock, Vector2 a, Vector2 b, float width = 1,
            float opacity = 1, int depth = 3)
        {
            Vector2 d = b - a;
            if (d.LengthSquared() < 1) { Clear(); return false; }
            return Pose(p, name, clock, a, d.ToRotation(), d.Length() / 100, width, opacity, depth);
        }
    }

    internal static void Touch(Projectile p, ref ulong next, int slot, Vector2 point, float angle,
        bool accent = false)
    {
        if (!Enabled || Main.GameUpdateCount < next) return;
        next = Main.GameUpdateCount + 3;
        string project = slot switch {
            1 => "Dewbreak", 10 => "Aircut", 17 => "Meltstrike", 81 => "Keen",
            3 => "Chime", 11 => "Chaff", 19 => "Coalburst", 23 => "Hoarfrost",
            35 => "Honeycomb", 43 => "Prismchip", 51 => "Ticktock", 59 => "Rouge",
            71 => "Flint", 75 => "Bubbles", 83 => "Soundwave",
            _ => throw new ArgumentOutOfRangeException(nameof(slot))
        };
        bool small = Pet(slot) || slot == 83;
        float size = (Glass.Quiet || Glass.Flash < .7f ? .78f : 1) * (accent ? 1.16f : 1);
        float strength = p.ModProjectile switch {
            WakeFriend friend => friend.CrestPresence,
            WhaleSinger singer => singer.CrestPresence,
            _ => 1
        };
        if (!small || Main.player[p.owner].GetModPlayer<WakeGrip>().CrestVoice(slot, p.identity, true))
            Sound(project, point, (small ? .31f : .48f) * (accent ? 1.12f : 1) * (.6f + .4f * strength));
        Emit(p, project, point, angle, size, (small && !accent ? .85f : 1) * Sqrt(strength), 9);
        if (!Main.dedServ && p.owner == Main.myPlayer && !Glass.Quiet && Glass.Flash > .7f &&
            (slot == 17 || accent && !small))
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(point, angle.ToRotationVector2(),
                slot == 17 ? 1.31f : .93f, 5.2f, 5, 650, "Aftertides.Crest"));
    }
}

public abstract partial class WakeFigure
{
    ulong crestNext;
    void CrestContact(Vector2 point, float tilt)
    {
        if (this is WakeTrace trace) tilt = trace.CrestDirection(tilt);
        Crest.Touch(Projectile, ref crestNext, Slot, point, tilt,
            this is WakeTrace { CrestAccent: true } || Slot == 59 && Verse == 1);
    }
}

public sealed partial class WakeTrace
{
    Crest.Track crestMain, crestJet, crestTip;
    bool crestDrawn;
    Vector2 crestLast, crestMotion;
    internal bool CrestAccent => reprise;
    internal float CrestDirection(float tilt) => Slot switch {
        10 when !reprise => (crestMotion.LengthSquared() > 2 ? crestMotion : N * (Verse == 0 ? 1 : -1)).ToRotation(),
        1 when reprise => Frame < 16 ? PI / 2 : -PI / 2,
        _ => tilt
    };

    void CrestEnd()
    {
        crestMain.Clear();
        crestJet.Clear();
        crestTip.Clear();
    }

    void CrestCast(Player owner)
    {
        if (!Crest.Enabled || !Projectile.active) return;
        int t = Frame - 1;
        var p = Projectile;
        float hand = D.X < 0 ? -1 : 1;
        bool held = t < Spec.Interval && owner.itemAnimation > 0 && WakeGrip.Matches(owner.HeldItem, Slot);
        void Grip(float bearing, float length, float arm, float lean, float drop, bool thrown = false)
        {
            if (held) owner.GetModPlayer<WakeGrip>().Sample(Slot, Frame, Ray(angle + hand * bearing), length - 14,
                new Vector3(angle + hand * arm, hand * lean, drop), thrown);
        }
        var point = FirstTip;
        crestMotion = t == 0 || t == Spec.Repeat ? point - Origin : point - crestLast;
        crestLast = point;
        switch (Slot) {
            case 1: {
                if (t == 0) Crest.Sound(reprise ? "Toss" : "Skip", Origin, .42f);
                if (reprise) {
                    // Lift a little water off the casting hand, then drive
                    // it down on the same beat as the falling stone.
                    float up = Ease((t + 1) / 4f), push = Ease((t - 8) / 6f), rest = Ease((t - 14) / 8f);
                    float arm = -.32f - .97f * up + 1.79f * push - .7f * rest;
                    float reach = Atan2(Sin(arm), hand * Cos(arm));
                    if (held) {
                        var grip = owner.GetModPlayer<WakeGrip>();
                        grip.Sample(Slot, Frame, Ray(reach), 21, new Vector3(reach,
                            hand * (-.09f * up + .33f * push - .23f * rest),
                            -2.35f * up + 5.5f * push - 2.9f * rest), true);
                        if (t < 11) crestJet.Pose(p, "Palm", t, grip.CrestHand(), 0, hand, 1, depth: 8);
                        else crestJet.Clear();
                    } else crestJet.Clear();
                    crestDrawn = crestMain.Pose(p, "Plummet", t, Focus, 0, hand, 1);
                    if (Frame == 15) Crest.Sound("Upwell", Focus, .5f);
                    break;
                }
                float toss = Ease(t / 3f) - Ease((t - 6) / 16f);
                Grip(-.39f + .62f * toss, 35, -.66f + .91f * toss, .27f * toss, -1 + 3 * toss, true);
                // The stone is pitched into the local tangent. Each splash
                // remains level even on a diagonal cast. Three diminishing hops.
                if (Frame <= 24) {
                    float pitch = Atan2(crestMotion.Y * hand, Abs(crestMotion.X) + 1);
                    crestDrawn = crestMain.Pose(p, "Skipstone", t, point, pitch * .75f, hand, 1);
                } else crestMain.Clear();
                if (Frame is 8 or 16 or 24) {
                    var seat = L(Origin, Focus, Frame / 24f);
                    crestDrawn |= Crest.Emit(p, Frame == 24 ? "Surf" : "Ripple", seat, 0, 1);
                    Crest.Sound(Frame == 24 ? "Shore" : "Drip", seat, Frame == 24 ? .36f : .26f);
                }
                break;
            }
            case 10: {
                int beatTime = reprise ? t : t - Spec.Repeat * Verse;
                float stroke = Ease(beatTime / 3f) - Ease((beatTime - 4) / 9f);
                float sign = reprise ? 0 : Verse == 0 ? 1 : -1;
                float tip = -.21f * sign + .39f * sign * stroke;
                Grip(tip, 69, tip - .07f, .18f * stroke, 1.7f * stroke);
                if (beatTime == 0) {
                    Crest.Sound(reprise ? "Jetstream" : Verse == 0 ? "Slant" : "Upcut", Origin, .42f);
                    Crest.Emit(p, "Vane", At(69 * Cos(tip), 69 * hand * Sin(tip)), angle, .83f);
                }
                if (!reprise) {
                    crestDrawn = crestMain.Pose(p, "Crosswind", t, Focus, angle);
                    break;
                }
                // Two independent lengths. The sweep stops at tip while the
                // pressure front attacks at a, which approaches tip earlier.
                float e = Ease(Frame / 11f);
                Vector2 tipAt = There(98 * e);
                Vector2 start = At(Min(63, reach * .5f));
                var front = L(Origin, tipAt, Sat(1.4f * e));
                crestDrawn = crestJet.Span(p, "Jetstream", t, start, tipAt, hand);
                // The volume begins inside the shaft. Its pressure becomes
                // visible only once the front reaches the staff's exit.
                float escape = Vector2.Dot(front - start, D);
                float formed = Ease((escape + 21) / 60);
                crestDrawn |= crestTip.Pose(p, "Windward", t, front, angle, 1, hand, formed);
                break;
            }
            case 17: {
                float recoil = (1 - Ease((t - 2) / 8f)) * Ease(t / 2f);
                float reset = Sin(PI * Window(t, 5, 17));
                Grip(-.21f * recoil + .027f * reset, 58 - 8 * recoil, -.13f * recoil, -.26f * recoil, 2.2f * recoil);
                if (t == 0) {
                    Crest.Sound("Breech", Origin, .48f);
                    Crest.Emit(p, "Kindling", At(58), angle);
                }
                int flight = (int)FlightTicks;
                if (Frame <= flight) {
                    float travel = Vector2.Dot(point - At(58), D);
                    crestDrawn = crestMain.Pose(p, "Pumice", t, point, angle, 1, hand, travel < -7 ? 0 : 1);
                    if (travel > 9) crestJet.Span(p, "Ashtrail", t, point - D * Min(102, travel), point, hand);
                } else {
                    crestMain.Clear();
                    crestJet.Clear();
                }
                if (Frame >= flight) {
                    if (Frame == flight) Crest.Sound("Furnace", Focus, .44f);
                    // The fan opens in world up, over the actual time left
                    // after FlightTicks. Never rotate it into the aim vector.
                    crestDrawn = crestTip.Pose(p, "Fumarole", Frame - flight, Focus,
                        speed: 48.001f / (Spec.Duration - flight));
                }
                break;
            }
        }
    }
}
