using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;

namespace Aftertides;

public abstract partial class WakeFigure
{
    // Contacts are sampled in the same local basis and tick as the Effekseer mesh.
    // A dedicated server only evaluates these bars, never a particle or texture.
    protected readonly record struct JetBar(Vector2 A, Vector2 B, float Width);

    protected void JetTrace(JetBar[][] path, int age, Vector2 pivot, float rotation, Vector2 scale, Vector2 travel)
    {
        if ((uint)age >= path.Length) return;
        Vector2 x = Ray(rotation), y = Side(x);
        Vector2 World(Vector2 v) => pivot + x * (v.X * scale.X) + y * (v.Y * scale.Y);
        foreach (var bar in path[age]) {
            Vector2 a = World(bar.A) - travel, b = World(bar.B);
            Thread(a, b, bar.Width);
            Pin(b, .68f, (b - a).ToRotation());
        }
    }
}

public sealed partial class WakeTrace
{
    EffectInstance jet, jetAux;
    internal static bool IsJet(int slot) => slot is 24 or 45 or 61 or 65 or 69;
    const float BowPort = 62, GravityPort = 55, CannonPort = 74, KnifePort = 46;
    float Facing => D.X < 0 ? -1 : 1;

    void JetPose(int t, out Vector2 axis, out float radius)
    {
        if (Slot == 24) {
            var v = (reprise ? UppercutPose : beat == 2 ? OverloadPose : JabPose)[t];
            axis = Ray(angle + (reprise ? Facing : turn) * v.X);
            radius = v.Y;
            return;
        }
        if (Slot == 45) {
            float draw = -1.13f * (1 - Ease(t / 3f)) + .44f * Ease((t-3) / 4f);
            axis = Ray(angle + Facing * draw);
            radius = KnifePort;
            return;
        }
        float kick = Slot == 69 && !reprise ? 0 : Slot == 61 ? .26f : .14f;
        axis = Ray(angle - Facing * kick * Sin(PI * Sat(t / 10f)));
        radius = Slot == 61 ? GravityPort : Slot == 65 ? BowPort : CannonPort;
    }

    void JetPlay(ref EffectInstance instance, string project, int age, Vector2 pivot,
        float rotation, Vector2 scale)
    {
        if (!EffectManager.CanRun) return;
        instance ??= EffectManager.Play("Jet/" + project, pivot,
            EffectRenderLayer.FrontProjectiles, 6, FluxSeed(), age);
        instance.SetPosition(pivot).SetRotation(rotation).SetScale(new Vector3(scale, 1));
        float weight = Projectile.owner == Main.myPlayer ? 1 : .73f;
        instance.SetColor(new Color(255,255,255,(int)(255 * weight * Opacity)));
    }

    Vector2 GravityPoint(int t)
    {
        var p = GravityPose[t];
        return L(At(GravityPort), Focus, p.X) + Vector2.UnitY * p.Y;
    }

    void JetAttack()
    {
        int t = Frame - 1;
        Vector2 pivot = Origin, scale = Vector2.One, travel = Vector2.Zero;
        float rotation = angle;
        JetBar[][] path;
        string project;
        switch (Slot) {
            case 24:
                scale.Y = reprise ? Facing : turn;
                (project, path) = reprise ? ("Uppercut", UppercutPath)
                    : beat == 2 ? ("Overload", OverloadPath) : ("Jab", JabPath);
                break;
            case 45:
                // Advance the whole throw on long shots. Scaling to 840 px
                // would stretch the little steel blades to triple their length.
                float extra = Max(0, reach - KnifePort - 324);
                float Advance(int frame) => extra * Ease((frame-3) / (beat == 2 ? 11f : 8f));
                pivot = At(KnifePort + Advance(t));
                travel = D * (Advance(t) - Advance(t-1));
                scale.X = System.Math.Clamp((reach - KnifePort) / 240, .48f, 1.35f);
                if (t == 4) Thread(At(11), At(KnifePort), 15);
                scale.Y = beat == 2 ? Facing : turn;
                (project, path) = beat == 2 ? ("Downpour", DownpourPath) : ("Scissors", ScissorsPath);
                break;
            case 61:
                if (t < GravityPose.Length) {
                    var a = t == 0 ? At(GravityPort) : GravityPoint(t-1);
                    Vector2 b = GravityPoint(t);
                    Thread(a, b, 27);
                    Pin(b, .83f, (b-a).ToRotation());
                    var tangent = D * (reach-GravityPort) + Vector2.UnitY * (232 * (2*GravityPose[t].X-1));
                    JetPlay(ref jetAux, "Gravity", t, b, tangent.ToRotation(), scale);
                    return;
                }
                t -= GravityPose.Length;
                pivot = Focus;
                rotation = 0;
                scale.X = Facing;
                (project, path) = ("Collapse", CollapsePath);
                break;
            case 65 when !reprise:
                pivot = At(BowPort);
                (project, path) = beat == 2 ? ("Shear", ShearPath) : ("Squall", SquallPath);
                break;
            case 69 when !reprise:
                pivot = At(CannonPort);
                scale.X = System.Math.Clamp((reach + 178 - CannonPort) / 512, .58f, 1.65f);
                (project, path) = ("Sunjet", SunjetPath);
                break;
            default:
                // The flash stays on the moving muzzle. The target does not.
                if (t < 10) {
                    JetPose(t, out var aim, out float radius);
                    var hand = Main.player[Projectile.owner].MountedCenter + aim * radius;
                    JetPlay(ref jetAux, Slot == 65 ? "Nock" : "Primer", t, hand, aim.ToRotation(), scale);
                }
                pivot = Focus;
                rotation = 0;
                scale.X = Facing;
                (project, path) = Slot == 65 ? ("Twister", TwisterPath) : ("Daybreak", DaybreakPath);
                break;
        }
        JetTrace(path, t, pivot, rotation, scale, travel);
        if (t < path.Length) JetPlay(ref jet, project, t, pivot, rotation, scale);
    }

    bool JetContact(Vector2 point, float tilt)
    {
        if (jet?.IsAlive()!=true && jetAux?.IsAlive()!=true) return false;
        if (Frame - lastContact < 3) return true;
        lastContact = Frame;
        string hit = Slot switch {
            24 => "Spark", 45 => "Bloodsilk", 61 => "UmbraDust", 65 => "JetDust", _ => "Slag"
        };
        return EffectManager.Play("Jet/" + hit, point, EffectRenderLayer.FrontProjectiles,
            9, FluxSeed(Frame)).SetRotation(tilt).IsAlive();
    }
}
