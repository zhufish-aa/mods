using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

public sealed partial class WhaleArrow
{
    Crest.Track crestBow, crestPoint, crestShaft, crestGuide;
    bool crestDrawn;
    ulong crestNext;

    public override void OnKill(int timeLeft)
    {
        crestBow.Clear();
        crestPoint.Clear();
        crestShaft.Clear();
        crestGuide.Clear();
    }

    // Even the second and third draws are animated by the middle voice.
    // Read each lane's first tangent from the same path as the collision.
    // This also handles a shallow spread on short shots and leftward aim.
    float DrawPitch(int t, float angle, float face)
    {
        float Departure(int lane) {
            Vector2 d = Sample(Open, lane) - Sample(Open - .43f, lane);
            return MathHelper.WrapAngle(d.SafeNormalize(Axis).ToRotation() - angle);
        }
        float Blend(int frame, float length) {
            float f = Clamp01((t - frame) / length);
            return f * f * (3 - 2 * f);
        }
        float pitch = Departure(0);
        if (!Home && t > 3) {
            pitch = MathHelper.Lerp(pitch, Departure(-1), Blend(3, 3));
            pitch = MathHelper.Lerp(pitch, Departure(1), Blend(7, 3));
        }
        return MathHelper.Lerp(pitch, face * .26f, Blend(Home ? 19 : 12, 6));
    }

    void CrestArrow()
    {
        if (!Crest.Enabled) return;
        int t = Age - 1;
        var player = Bearer;
        float angle = Axis.ToRotation(), face = Axis.X < 0 ? -1 : 1;
        bool drawing = (Home || Voice == 0) && WakeGrip.Matches(player.HeldItem, 81)
            && player.itemAnimation > 0 && Age <= (Home ? 37 : 21);
        if (drawing) {
            float load = Home ? Clamp01(t / 17f) : Clamp01(t * .5f);
            float kick = Home ? Clamp01(1 - Abs(t - 20f) / 4) :
                Clamp01(1 - Abs(t - 4f) / 2) + Clamp01(1 - Abs(t - 8f) / 2) + Clamp01(1 - Abs(t - 12f) / 2);
            float release = Clamp01((Age - (Home ? 22 : 13)) / 6f);
            float pitch = DrawPitch(t, angle, face);
            var stance = new Vector3(angle + pitch * .81f - face * (.05f + kick * .16f),
                face * (.17f * load - kick * .2f) * (1 - release), 1.7f * kick);
            var grip = player.GetModPlayer<WakeGrip>();
            grip.Sample(81, Age, Axis, 30, stance);
            var hold = grip.CrestHand();
            // Use the same shoulder and composite hand as the actual draw
            // layer. On render failure leave a static nocked bow in hand.
            if (crestBow.Pose(P, Home ? "Backdraw" : "Trebled", t, hold, angle + pitch,
                    1, face, depth: 6))
                grip.Sample(81, Age, Axis, 30, stance, true);
            if (Age == 1) Crest.Sound(Home ? "Tension" : "Nock", Start, .34f);
        } else crestBow.Clear();

        if (Home && Age <= 30) {
            // A compact golden glint at the far turn, and a second glint
            // following the last return point. Only Finish follows the hand.
            crestDrawn = crestGuide.Pose(P, "Mooring", t, Beak, angle);
            if (Age >= 11 && Vector2.DistanceSquared(Finish, Start) > 28 * 28 && Age % 4 == 0)
                Crest.Emit(P, "Stitch", Finish, angle, .64f, .75f);
        } else crestGuide.Clear();
        if (Age < Open) {
            crestDrawn |= crestBow.Live || Voice != 0 && !Home;
            return;
        }
        bool back = Home && Age > 30;
        if (Age == Open) {
            Crest.Sound(Home ? "Lance" : Voice == 0 ? "Thrum" : "Fletch", Start, Voice == 0 || Home ? .44f : .31f);
        }
        if (Age == 31 && Home) {
            Crest.Sound("Reverse", Beak, .46f);
            Crest.Emit(P, "Stitch", Beak, angle + PI);
        }
        int end = Math.Min(Age, Land);
        int clock = end - (back ? 31 : Open);
        Vector2 head = Sample(end);
        Vector2 d = (head - Sample(end - .43f)).SafeNormalize(back ? -Axis : Axis);
        // Clamp history at the fluke-turn. A return may now be tilted by
        // the player, so it may not reuse the last outgoing sample.
        Vector2 tail = Sample(Max(back ? 30 : Open - 1, end - (Home ? 2.9f : 3.65f)));
        float fade = 1 - Clamp01((Age - Land) / 7f);
        float size = Home ? 1.25f : Voice == 0 ? 1.08f : .95f;
        if (Age > Land) {
            crestPoint.Clear();
            if (Age == Land + 1) Crest.Emit(P, "Flecks", head, d.ToRotation(), size);
        } else {
            // On release the point emerges from behind the bent stave.
            crestDrawn = crestPoint.Pose(P, back ? "Gilt" : "Shuttle", clock, head,
                d.ToRotation(), size, size, Clamp01((clock + 1) * .55f), 6);
        }
        if (fade > 0) {
            float life = Age > Land ? fade : 1;
            crestDrawn |= crestShaft.Span(P, back ? "Comet" : "Undertint", clock + Age - end,
                Vector2.Lerp(head, tail, life), head, size * life, fade);
        } else crestShaft.Clear();
    }

    static float Clamp01(float x) => Math.Clamp(x, 0, 1);

    public override void OnHitNPC(NPC target, NPC.HitInfo hit, int damageDone)
    {
        // Project onto the swept sub-steps used in Cross, in case we moved
        // through a narrow enemy and the current centre is already past it.
        Vector2 best = P.Center, direction = Axis;
        float range = float.MaxValue;
        for (int i = 0; i < 5; ++i) {
            var a = Sample(Age - (i + 1) * .2f);
            var d = Sample(Age - i * .2f) - a;
            var here = a + d * Clamp01(Vector2.Dot(target.Center - a, d) / Max(.001f, d.LengthSquared()));
            float dist = Vector2.DistanceSquared(here, target.Center);
            if (dist >= range) continue;
            range = dist;
            best = here;
            direction = d;
        }
        Crest.Touch(P, ref crestNext, 81, Vector2.Clamp(best, target.position, target.position + target.Size),
            direction.ToRotation(), Home && Age > 30);
    }
}

public sealed partial class WhaleSinger
{
    Crest.Track crestBody, crestWake, crestAim;
    ulong crestNext;
    int crestAge;
    float crestFace = 1, crestPitch;
    internal float CrestPresence { get; private set; } = 1;
    public override void OnKill(int timeLeft)
    {
        crestBody.Clear();
        crestWake.Clear();
        crestAim.Clear();
    }

    void CrestBreach(NPC target)
    {
        if (!Crest.Enabled) return;
        // A fast swim can end on the far side of a small target. Recover
        // the first touching substep from the same sweep as Colliding.
        float tick = Age;
        var box = target.Hitbox;
        for (int k = 9; k > 0; --k) {
            float t = Age - k / 9f;
            if (!Whalebinder.Touch(box, Swim(t), Mode == 2 ? 27 : 22)) continue;
            tick = t;
            break;
        }
        Vector2 point = Swim(tick);
        Vector2 tangent = point - Swim(tick - .1f);
        var site = Vector2.Clamp(point, target.position, target.position + target.Size);
        Crest.Touch(P, ref crestNext, 83, site,
            (tangent.LengthSquared() > .001f ? tangent : P.velocity).ToRotation(), Mode == 2);
    }

    void CrestSong(Player player)
    {
        if (!Crest.Enabled) return;
        var mix = player.GetModPlayer<WakeGrip>();
        CrestPresence = mix.CrestWeight(83);
        bool first = crestAge++ == 0;
        bool command = Mode == 2 && Seat == 0;
        if (first || command && Age == 1)
            Crest.Sound(first ? "Pearl" : "Call", player.MountedCenter, .41f);
        if (WakeGrip.Matches(player.HeldItem, 83) && player.itemAnimation > 0 &&
            (crestAge <= 27 || command && Age <= 27)) {
            int age = command ? Age : crestAge;
            float f = Sin(PI * Math.Clamp((age - 1) / 24f, 0, 1));
            int face = player.direction;
            float arm = (face < 0 ? PI : 0) - face * (.28f + .48f * f);
            float harp = (face < 0 ? PI : 0) - face * (.84f + .29f * f);
            player.GetModPlayer<WakeGrip>().Sample(83, age, harp.ToRotationVector2(), 35,
                new Vector3(arm, face * .17f * f, -2.6f * f));
        }
        var v = P.velocity;
        if (Abs(v.X) > (Live ? 1 : 2)) crestFace = Sign(v.X);
        else if (Mode != 0 && Age < Launch) crestFace = mark.X < P.Center.X ? -1 : 1;
        float goal = Math.Clamp(Atan2(v.Y, Abs(v.X) + 3), -.88f, .88f) * crestFace;
        crestPitch = MathHelper.Lerp(crestPitch, goal, Live ? .72f : .34f);
        float speed = Math.Clamp(v.Length() / 21, 0, 1);
        float tilt = Mode == 0 ? 0 : Sin(PI * Math.Clamp((Age - Turn + 4) / 7f, 0, 1));
        float size = (Mode == 2 && Live ? 1.1f : 1) * (1 + .10f * speed);
        crestBody.Pose(P, "Bluecalf", (crestAge - 1) % 24, P.Center, crestPitch,
            crestFace * size * (1 - .35f * tilt), 1 - .06f * speed + .13f * tilt, 1, 6);
        if (command && Age < Rise)
            crestAim.Pose(P, "Echo", Age - 1, mark, (mark - start).ToRotation());
        else crestAim.Clear();

        if (!Live) { crestWake.Clear(); return; }
        int elapsed = Age - (Age >= Turn ? Turn : Launch);
        var trail = Swim(Max(Age >= Turn ? Turn : Launch - 1, Age - 3.25f));
        if (speed > .2f)
            crestWake.Span(P, Mode == 2 ? "Sunwash" : "Skim", elapsed, trail, P.Center,
                crestFace * (.83f + .32f * speed), .85f * Sqrt(CrestPresence));
        else crestWake.Clear();
        if (Age == Launch || Age == Rise) {
            Chorus(out _, out _, out bool firstCrest, out bool lift);
            if (Age == Launch && lift && mix.CrestVoice(83, P.identity, false)) Crest.Sound("Swim", P.Center, .3f);
            if (Age == Rise && firstCrest && Mode == 2) {
                Crest.Sound("Spout", mark, .36f);
                Crest.Emit(P, "Blowhole", mark, depth: 3);
            }
        }
    }
}
