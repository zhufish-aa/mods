using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using static System.MathF;

namespace Aftertides;

public sealed partial class WakeTrace
{
    internal static bool IsRush(int slot) => slot is 13 or 28 or 40 or 46 or 77;

    const float LauncherTip = 90;
    bool PointBlank => Slot == 77 && reach <= LauncherTip;

    // The networked cadence selects a complete stroke. Direction, arm and
    // torso are sampled at the same age as the collision and the visible steel.
    int CutIndex => reprise ? 3 : beat;
    Vector3 CutBody(int t)
    {
        Vector3 v = (CutIndex switch {
            0 => UnsheatheBody, 1 => BackcutBody, 2 => SunderingBody, _ => PyreCutBody
        })[t];
        return new Vector3(angle + Facing * v.X, Facing * v.Y, v.Z);
    }

    void RushPose(int t, out Vector2 axis, out float radius)
    {
        if (Slot is 28 or 40) {
            Vector2 pose = (Slot == 28 ? TomahawkPose : CutIndex switch {
                0 => UnsheathePose, 1 => BackcutPose, 2 => SunderingPose, _ => PyreCutPose
            })[t];
            axis = Ray(angle + Facing * pose.X);
            radius = pose.Y;
            return;
        }
        float kick = Slot == 77 ? .315f : Slot == 46 && reprise ? .44f : 0;
        axis = Ray(angle - Facing * kick * Ease(t / 3f) * (1 - Ease((t - 3) / 10f)));
        radius = Slot == 77 ? LauncherTip : Slot == 46 ? 74 : 17;
    }

    void RushLayer(ref EffectInstance fx, string name, JetBar[][] bars, int duration,
        int age, Vector2 pivot, float aim, Vector2 scale, Vector2 travel = default)
    {
        if ((uint)age >= duration) return;
        if (bars != null) JetTrace(bars,age,pivot,aim,scale,travel);
        if (!EffectManager.CanRun) return;
        fx ??= EffectManager.Play("Rush/" + name,pivot,EffectRenderLayer.FrontProjectiles,6,FluxSeed(),age);
        float alpha = Projectile.owner == Main.myPlayer ? 1 : .71f;
        if (Glass.Quiet) alpha *= .85f;
        fx.SetPosition(pivot).SetRotation(aim).SetScale(new Vector3(scale,1))
            .SetColor(new Color(255,255,255,(int)(255 * alpha * Opacity)));
    }

    void RushAttack(Player owner)
    {
        int t = Frame - 1;
        Vector2 scale = new(1,Facing);
        RushPose(t,out Vector2 axis,out float radius);
        Vector2 port = owner.MountedCenter + axis * radius;
        switch (Slot) {
            case 40: {
                var (name, bars, wind) = CutIndex switch {
                    0 => ("Unsheathe", UnsheathePath, "Iaido"),
                    1 => ("Backcut", BackcutPath, "Lift"),
                    2 => ("Sundering", SunderingPath, "Overhead"),
                    _ => ("PyreCut", PyreCutPath, "Iaido")
                };
                if (t == 0) ImpactAudio(wind,Origin,CutIndex == 2 ? .61f : .48f);
                if (reprise && t == 8) ImpactAudio("Kindle",At(113),.47f);
                RushLayer(ref jet,name,bars,bars.Length,t,Origin,angle,scale);
                break;
            }
            case 28: {
                if (t == 3 || t == 13) ImpactAudio("Whirl",t == 3 ? port : anchor + D*264,.51f);
                if (t == 24) ImpactAudio("Catch",port,.35f);
                // Keep the outbound flight fixed. Steer back to the current hand on return.
                var pivot = t < 4 ? Origin : Vector2.Lerp(anchor,owner.MountedCenter,Ease((t - 13) / 11f));
                RushLayer(ref jet,"Tomahawk",TomahawkPath,TomahawkPath.Length,t,pivot,angle,scale);
                break;
            }
            case 46: {
                if (t == 0) ImpactAudio("Ionize",port,.45f);
                if (t == (reprise ? 6 : 2)) ImpactAudio("Thunder",reprise ? Focus : port,reprise ? .62f : .46f);
                // A sustained channel follows the emitter. A ground strike stays on the marked spot.
                if (reprise)
                    RushLayer(ref jet,"Fulmination",FulminationPath,FulminationPath.Length,t,Focus,0,new(Facing,1));
                else {
                    // For a target inside the staff, the visible spark jumps back from
                    // the crystal. Its collision uses the very same signed transform.
                    float delta = reach - radius;
                    float span = delta < 0 ? Min(-22,delta) : Max(22,delta);
                    float spread = Facing * Min(1,.42f + Abs(delta) / 175);
                    RushLayer(ref jet,"Discharge",DischargePath,DischargePath.Length,t,port,angle,new(span/302,spread));
                }
                RushLayer(ref jetAux,"Capacitor",null,10,t,port,axis.ToRotation(),scale);
                break;
            }
            case 77: {
                if (t == 0) ImpactAudio("Ignition",port,.55f);
                // A target between the hand and muzzle gets the burst directly.
                // Never send a projectile backwards through the launcher.
                int fuse = PointBlank ? 1 : 16;
                if (t == fuse) ImpactAudio("Detonation",Focus,.62f);
                if (!PointBlank && t < RocketStep.Length) {
                    float distance = reach - radius;
                    var step = D * (distance * (RocketStep[t] - RocketStep[System.Math.Max(0,t-1)]));
                    var bars = reprise ? BatteryPath : BoosterPath;
                    RushLayer(ref jet,reprise ? "Battery" : "Booster",bars,bars.Length,t,
                        At(radius+distance*RocketStep[t]),angle,scale,step);
                }
                RushLayer(ref jetAux,"Exhaust",null,11,t,At(radius),angle,scale);
                RushLayer(ref spent,"Detonation",DetonationPath,DetonationPath.Length,t-fuse,Focus,0,new(Facing,1));
                break;
            }
            case 13: {
                if (t == 0) ImpactAudio("Tension",port,.33f);
                if (t == 4) ImpactAudio(beat == 2 ? "Volley" : "Loose",port,beat == 2 ? .61f : .51f);
                var bars = beat == 2 ? WhiteoutPath : HailshotPath;
                RushLayer(ref jet,beat == 2 ? "Whiteout" : "Hailshot",bars,bars.Length,t,At(radius),angle,scale);
                RushLayer(ref jetAux,"Bowstring",null,21,t,port,angle,scale);
                break;
            }
        }
    }

    bool RushContact(Vector2 point, float tilt)
    {
        bool explosion = Slot == 77 && (PointBlank || Verse == 1);
        if (Frame - lastContact < 3 && !(explosion && !PointBlank && lastContact <= 16)) return true;
        lastContact = Frame;
        string name = Slot switch {
            40 => "Bloodsteel", 28 => "Splinter", 46 => "ArcBurn", 77 => "Spall", _ => "Rimebreak"
        };
        bool finisher = Slot == 40 && CutIndex == 2;
        bool heavy = Slot == 40 && (reprise || finisher) || Slot == 28 && Verse == 1 ||
            Slot == 46 && reprise || explosion || Slot == 13 && beat == 2;
        ImpactAudio(finisher ? "Sunder" : name,point,heavy ? .68f : Slot == 77 ? .33f : .51f);
        if (!Main.dedServ && heavy && Projectile.owner == Main.myPlayer && Glass.Flash > .7f && !Glass.Quiet)
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(point,Ray(tilt),
                finisher ? 2.1f : explosion ? 1.86f : 1.38f,6f,7,850,"Aftertides.Rush"));
        if (!EffectManager.CanRun) return false;
        return EffectManager.Play("Rush/" + name,point,EffectRenderLayer.FrontProjectiles,9,FluxSeed(Frame))
            .SetRotation(tilt).SetScale(Glass.Flash < .7f ? .74f : finisher ? 1.26f : 1).IsAlive();
    }
}
