using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;

namespace Aftertides;

internal static class SwellSlots
{
    internal static bool Has(int slot) => Gift(slot) || Pet(slot);
    internal static bool Gift(int slot) => slot is 48 or 73;
    internal static bool Pet(int slot) => slot is 7 or 27 or 39;
}

public abstract partial class WakeFigure
{
    static readonly WakeSpec hour = GiftScore(12,25), rail = GiftScore(18,18);
    void SwellContact(Vector2 at, float angle)
    {
        if (Main.GameUpdateCount < nextStrike) return;
        nextStrike = Main.GameUpdateCount + 3;
        bool heavy = this is BelatedStroke blade && blade.Heavy;
        var (effect,gain,scale) = Slot switch {
            48 => ("Tinsel",heavy?.76f:.49f,heavy?1.36f:.85f),
            73 => ("Ionspall",.45f,.93f),
            7 => ("Cinderpop",.28f,.76f),
            27 => ("Clangor",.32f,.86f),
            _ => ("Splume",.30f,.87f)
        };
        ImpactAudio(effect,at,gain);
        bool reduced = Glass.Quiet || Glass.Flash<.7f;
        if (!Main.dedServ && !reduced && Main.myPlayer==Projectile.owner && Slot==48)
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(at,Ray(angle),
                heavy?2.58f:.94f,6f,heavy?8:4,800,"Aftertides.Swell"));
        if (!Main.dedServ && !reduced) {
            // Tint nearby tiles at real contact, even when the target moves.
            Vector3 tint=Slot switch {
                73 => new(.19f,.52f,1f),
                39 => new(.08f,.82f,.68f),
                7 => new(1f,.61f,.11f),
                27 => new(1f,.36f,.09f),
                _ => new(1f,.79f,.52f)
            };
            Lighting.AddLight(at,tint*(gain*Glass.Flash));
        }
        if (!EffectManager.CanRun) return;
        // The crown levels out across the impact plane. Inheriting the
        // tilt of the incoming jet would also rotate the falling droplets.
        if (Slot==39) angle=0;
        EffectManager.Play("Swell/"+effect,at,EffectRenderLayer.FrontProjectiles,9,
            Projectile.identity*37+Frame).SetRotation(angle).SetScale(scale*(reduced?.68f:1));
    }
}

public sealed partial class WakeTrace
{
    void ShootRail(Player owner)
    {
        int t=Frame-1;
        var hand=owner.MountedCenter;
        var mirror=new Vector2(1,Facing);
        if(t<ArcboltKeys.Length){
            var pose=ArcboltKeys[t];
            if(owner.itemAnimation>0 && WakeGrip.Matches(owner.HeldItem,Slot))
                owner.GetModPlayer<WakeGrip>().Sample(Slot,Frame,Ray(angle+Facing*pose.Angle),
                    pose.Radius-14,new Vector3(angle+Facing*pose.Arm,pose.Lean*Facing,pose.Dip));
            ArmoryLayer(ref jet,"Swell/Arcbolt",hand,angle,mirror,t);
        }
        if(t==0)ImpactAudio("Magnetize",hand,.31f);
        if(t==2){
            Projectile.Center=hand;
            if(Projectile.owner==Main.myPlayer)Projectile.netUpdate=true;
            ImpactAudio("Coilgun",hand+D*94,.57f);
        }
        if(t==6)ImpactAudio("Blowoff",hand,.25f);
        if(t<2)return;
        ArmoryLayer(ref jetAux,"Swell/Railshot",Projectile.Center,angle,mirror,t-2);
        JetTrace(RailshotPath,t-2,Projectile.Center,angle,mirror,Vector2.Zero);
    }
}
