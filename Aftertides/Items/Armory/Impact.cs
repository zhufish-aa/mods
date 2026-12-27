using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using static System.MathF;

namespace Aftertides;

public sealed partial class WakeTrace
{
    internal static bool IsImpact(int slot) => slot is 2 or 37 or 60 or 62 or 68;
    const float RifleTip = 81;

    void ImpactPose(int age, out Vector2 axis, out float radius)
    {
        if (Slot is 68 or 60) {
            Vector2 pose = (Slot == 68 ? ForgefallPose :
                beat == 2 ? KnockoutPose : beat == 1 ? HookPose : DrivePose)[age];
            axis = Ray(angle + Facing * pose.X);
            radius = pose.Y;
            return;
        }
        if (Slot == 2) {
            // Grip and emitter use the same lift, snap and recovery.
            float draw = Ease(age / 4f);
            float drive = Ease((age - 4) / 2f);
            float settle = Ease((age - 8) / 9f);
            axis = Ray(angle + Facing * (-.46f * draw + .57f * drive - .11f * settle));
            radius = 68;
            return;
        }
        float kick = Slot == 37 ? .23f : Slot == 62 ? .49f : .32f;
        float recoil = Ease(age / 2.5f) * (1 - Ease((age-3) / 10f));
        axis = Ray(angle - Facing * kick * recoil);
        radius = Slot == 37 ? RifleTip : Slot == 62 ? 81 : 68;
    }

    void ImpactLayer(ref EffectInstance fx, string name, JetBar[][] bars,
        int duration, Vector2 pivot, float aim, Vector2 scale)
    {
        int age = Frame - 1;
        if (age >= duration) return;
        if (bars != null) JetTrace(bars, age, pivot, aim, scale, Vector2.Zero);
        if (!EffectManager.CanRun) return;
        fx ??= EffectManager.Play("Impact/" + name, pivot, EffectRenderLayer.FrontProjectiles, 6, FluxSeed(), age);
        float alpha = Projectile.owner == Main.myPlayer ? 1 : .71f;
        if (Glass.Quiet) alpha *= .85f;
        fx.SetPosition(pivot).SetRotation(aim).SetScale(new Vector3(scale,1))
            .SetColor(new Color(255,255,255,(int)(255 * alpha * Opacity)));
    }

    void ImpactAttack(Player owner)
    {
        int t = Frame - 1;
        Vector2 aimScale = new(1,Facing), groundScale = new(Facing,1);
        ImpactPose(t,out var axis,out float tip);
        Vector2 port = owner.MountedCenter + axis * tip;
        switch (Slot) {
            case 68:
                if (t == 0) ImpactAudio("Haul", Origin, .49f);
                if (t == 8) ImpactAudio("Anvil", port, .55f);
                // Freeze the fracture at touchdown. Recovery follows the hand.
                ImpactLayer(ref jet, "Forgefall", ForgefallPath, ForgefallPath.Length, Origin, angle, aimScale);
                ImpactLayer(ref jetAux, "Fault", FaultPath, FaultPath.Length, anchor, angle, aimScale);
                break;
            case 60:
                if (t == 0) ImpactAudio(beat == 2 ? "Load" : "Rush", Origin, .47f);
                var bars = beat == 2 ? KnockoutPath : beat == 1 ? HookPath : DrivePath;
                var name = beat == 2 ? "Knockout" : beat == 1 ? "Hook" : "Drive";
                ImpactLayer(ref jet, name, bars, bars.Length, Origin, angle, aimScale);
                break;
            case 37:
                if (t == 0) ImpactAudio("Report", port, .59f);
                if (!reprise) {
                    if (t == 0) Thread(At(12),At(RifleTip),16);
                    ImpactLayer(ref jet,"Sabot",SabotPath,SabotPath.Length,At(RifleTip),angle,aimScale);
                } else {
                    float Advance(int h) => RifleTip + (reach - RifleTip) * Ease((h+1)/5f);
                    if (t < 5) Thread(At(t == 0 ? 12 : Advance(t-1)),At(Advance(t)),16);
                    // The slug traverses the actual range in five ticks. All five
                    // fragments use unscaled world units after release.
                    var offset = D * ((173 + RifleTip - reach) * (1 - Ease((t+1)/5f)));
                    ImpactLayer(ref jet,"Breach",BreachPath,BreachPath.Length,Focus+offset,angle,aimScale);
                    ImpactLayer(ref jetAux,"Blast",null,16,At(RifleTip),angle,aimScale);
                    if (t == 4) ImpactAudio("Break",Focus,.45f);
                }
                break;
            case 2:
                if (t == 0) ImpactAudio("Boil",Focus,.51f);
                ImpactLayer(ref jet,"Spring",SpringPath,SpringPath.Length,Focus,0,groundScale);
                ImpactLayer(ref jetAux,"Wellcast",null,9,port,axis.ToRotation(),aimScale);
                break;
            case 62:
                if (t == 0) ImpactAudio("Draw",port,.45f);
                if (reprise ? t is 8 or 15 or 30 : t is 6 or 21 or 36)
                    ImpactAudio("Fall",Focus,reprise ? .47f : .36f);
                var path = reprise ? DecreePath : JudgmentPath;
                ImpactLayer(ref jet,reprise ? "Decree" : "Judgment",path,path.Length,Focus,0,groundScale);
                ImpactLayer(ref jetAux,"Invoke",null,9,port,axis.ToRotation(),aimScale);
                break;
        }
    }

    // Contact cues never run from a predicted hit, even at the peak of a cast.
    bool ImpactContact(Vector2 point,float tilt)
    {
        if (Frame - lastContact < 3) return true;
        lastContact = Frame;
        string file = Slot switch {
            68 => "Crush", 60 => beat == 2 ? "Ruin" : "Smash",
            37 => "ExitWound", 2 => "SplashHit", _ => "Sever"
        };
        bool heavy = Slot == 68 && Verse == 0 || Slot == 60 && beat == 2 || Slot == 62 && reprise && Verse == 2;
        ImpactAudio(file,point,heavy ? .73f : .51f);
        if (!Main.dedServ && heavy && Projectile.owner == Main.myPlayer && Glass.Flash > .7f && !Glass.Quiet)
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(point,Ray(tilt),1.56f,6f,7,850,"Aftertides.Impact"));
        if (!EffectManager.CanRun) return false;
        return EffectManager.Play("Impact/" + file,point,EffectRenderLayer.FrontProjectiles,9,FluxSeed(Frame))
            .SetRotation(tilt).SetScale(Glass.Flash < .7f ? .75f : 1).IsAlive();
    }
}
