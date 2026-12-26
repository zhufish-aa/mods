using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

public sealed partial class WakeTrace
{
    EffectInstance surge, releaseFlash;
    internal static bool IsSurge(int slot) => slot is 4 or 50 or 53 or 58 or 76;
    Vector2[] BladeTrack => Slot == 76 ? MoonbreakEdge :
        reprise ? WhirlEdge : beat == 2 ? FlourishEdge : JadeEdge;
    const float RiflePort = 62;

    void SurgePose(int t, out Vector2 axis, out float length)
    {
        if (Slot is 4 or 76) {
            axis = Ray(angle + turn * BladeTrack[t].X);
            length = Slot == 4 ? 78 : 104;
            return;
        }
        float recoil = Slot == 53 ? .21f : .14f;
        float offset = Sin(PI * Sat(t / 10f)) * recoil;
        axis = Ray(angle - (D.X < 0 ? -offset : offset));
        length = Slot == 53 ? RiflePort : 60;
    }

    void Cut(int t)
    {
        var track = BladeTrack;
        Vector2 last = track[System.Math.Max(t - 1, 0)], now = track[t];
        Vector2 Tip(Vector2 p) => Origin + Ray(angle + turn * p.X) * p.Y;
        // Fill the travel between successive blade positions, including a fast spin.
        if (t >= 1 && t <= (Slot == 76 ? 20 : reprise ? 16 : 13)) {
            int count = (int)Ceiling(Abs(now.X - last.X) * Max(now.Y, last.Y) / 14) + 1;
            for (int i = 0; i <= count; i++) {
                var edge = L(last, now, (float)i / count);
                Vector2 hilt = Origin + Ray(angle + turn * edge.X) * 13;
                Thread(hilt, Tip(edge), 18);
            }
        }
        Pin(Tip(now), .78f, angle + turn * now.X);
        bool heavy = Slot == 76;
        int release = heavy ? 13 : 7;
        if (t < release || (!heavy && (reprise || beat != 2))) return;

        // The swing stays attached to the hand. Latch the launch point
        // once, so moving the player cannot steer a released attack.
        if (t == release) {
            Projectile.Center = Origin;
            if (Projectile.owner == Main.myPlayer) Projectile.netUpdate = true;
        }
        int age = t - release;
        var start = Projectile.Center;
        float flip = heavy ? (D.X < 0 ? -1 : 1) : turn;
        if (releaseFlash == null && EffectManager.CanRun) {
            releaseFlash = EffectManager.Play(heavy ? "Surge/Rumble" : "Surge/Gale", start,
                EffectRenderLayer.FrontProjectiles, 6, FluxSeed(12), age);
        }
        releaseFlash?.SetPosition(start).SetRotation(angle).SetScale(new Vector3(1, flip, 1));
        var outgoing = heavy ? WaveEdge : GaleEdge;
        if (age >= outgoing.Length) return;
        var front = outgoing[age];
        Vector2 World(Vector2 v) => start + D * v.X + N * (flip * v.Y);
        for (int i = 0; i < front.Length; i++) {
            if (i > 0 && (!heavy || i != front.Length / 2))
                Thread(World(front[i - 1]), World(front[i]), heavy ? 29 : 21);
            if (age > 0) Thread(World(outgoing[age - 1][i]), World(front[i]), 16);
        }
    }

    Vector2 SlugPosition(int t)
    {
        var sample = RailTravel[t];
        if (reprise) return L(At(RiflePort), Focus, sample.Y);
        return L(At(RiflePort), At(Max(reach, RiflePort + 18)), sample.X) + D * (81 * Ease((t - 20) / 14f));
    }

    Vector2 SurgePoint(Vector2 local) =>
        Focus + new Vector2(D.X < 0 ? -local.X : local.X, local.Y);

    void SurgeAttack()
    {
        int t = Frame - 1;
        var pivot = Origin;
        float rotation = angle;
        string project;
        switch (Slot) {
            case 4:
            case 76:
                Cut(t);
                project = Slot == 76 ? "Moonbreak" : reprise ? "Whirl" : beat == 2 ? "Flourish" : "Jade";
                break;
            case 50: {
                project = reprise ? "Shatter" : "Glacier";
                pivot = Focus;
                rotation = 0;
                var teeth = reprise ? ShatterTeeth : GlacierTeeth;
                if (t >= teeth.Length) {
                    Projectile.Kill();
                    return;
                }
                foreach (var v in teeth[t]) {
                    Thread(SurgePoint(v.Base), SurgePoint(v.Tip), v.Width);
                    Pin(SurgePoint(v.Tip), .63f, -PI/2);
                }
                break;
            }
            case 53: {
                project = reprise ? "Rebound" : "Longshot";
                pivot = SlugPosition(t);
                if (reprise) rotation += PI;
                if (reprise && t < 17) {
                    float r = 24 + 101 * Ease(t / 16f);
                    Thread(Focus - D * r, Focus + D * r, 29);
                } else if (t <= 33) {
                    var prior = t == 0 ? At(Min(reach, RiflePort)) : SlugPosition(t - 1);
                    Thread(prior, pivot, 21);
                }
                Pin(pivot, .87f, rotation);
                break;
            }
            default: {
                project = "Meteor";
                pivot = Focus;
                rotation = 0;
                // The falling fire above the target is a cue, not a second projectile.
                if (t < 18) {
                    float r = 24 + 53 * Ease(t / 18f);
                    Thread(Focus - Vector2.UnitX * r, Focus + Vector2.UnitX * r, 36);
                } else if (t <= 33) {
                    float r = 26 + 104 * Ease((t - 18) / 7f);
                    Thread(Focus - Vector2.UnitX * r, Focus + Vector2.UnitX * r, 47);
                    foreach (var v in FlameTips[t - 18])
                        Thread(Focus, SurgePoint(v), 24);
                }
                Pin(Focus, 1, -PI/2);
                break;
            }
        }

        if (!EffectManager.CanRun) return;
        if (surge == null) {
            surge = EffectManager.Play("Surge/" + project, pivot,
                EffectRenderLayer.FrontProjectiles, 6, FluxSeed(), t);
            if (Slot == 53 && !reprise && t < 12) {
                releaseFlash = EffectManager.Play("Surge/Breech", At(RiflePort),
                    EffectRenderLayer.FrontProjectiles, 6, FluxSeed(9), t);
                releaseFlash.SetRotation(angle);
            } else if (Slot is 50 or 58 && t < 12) {
                releaseFlash = EffectManager.Play(Slot == 50 ? "Surge/Frostcast" : "Surge/Firecast",
                    At(60), EffectRenderLayer.FrontProjectiles, 6, FluxSeed(10), t);
            }
        }
        if (Slot is 50 or 58 && t < 12 && releaseFlash != null) {
            SurgePose(t, out var axis, out float length);
            releaseFlash.SetPosition(Main.player[Projectile.owner].MountedCenter + axis * length)
                .SetRotation(axis.ToRotation());
        }
        surge.SetPosition(pivot).SetRotation(rotation);
        if (Slot is 4 or 76) surge.SetScale(new Vector3(1, turn, 1));
        if (Slot is 50 or 58 && D.X < 0) surge.SetScale(new Vector3(-1, 1, 1));
        var tint = new Color(255, 255, 255, (int)((Projectile.owner == Main.myPlayer ? 255 : 185) * Opacity));
        surge.SetColor(tint);
        releaseFlash?.SetColor(tint);
    }

    bool SurgeContact(Vector2 point, float tilt)
    {
        if (surge?.IsAlive() != true) return false;
        if (Frame - lastContact < 3) return true;
        lastContact = Frame;
        string hit = Slot switch {
            4 => "JadeChips", 50 => "FrostChips", 53 => "Percussion",
            58 => "Carbon", _ => "MoonDust"
        };
        if (Slot is 4 or 76) tilt += turn * (Slot == 76 && Verse == 0 ? -1 : 1) * PI / 2;
        return EffectManager.Play("Surge/" + hit, point, EffectRenderLayer.FrontProjectiles,
            9, FluxSeed(Frame)).SetRotation(tilt).IsAlive();
    }
}
