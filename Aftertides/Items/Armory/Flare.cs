using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using static System.MathF;

namespace Aftertides;

internal static class FlareSlots
{
    internal static bool Gift(int slot) => slot is 15 or 25 or 70;
    internal static bool Has(int slot) => Gift(slot) || slot is 55 or 72;
    internal static bool Pet(int slot) => slot is 15 or 55;
}

public abstract partial class WakeFigure
{
    static readonly WakeSpec lion = GiftScore(3,36), cannon = GiftScore(6,21), solar = GiftScore(17,25);
    protected bool AnimatedPet => SwellSlots.Pet(Slot) || ShoalSlots.Pet(Slot) || TempestSlots.Companion(Slot) || FlareSlots.Pet(Slot);

    // The impact lives in world coordinates after a real strike. Nothing in
    // the caster or the minion update queues a future hit on a fixed target.
    void FlareContact(Vector2 at, float angle)
    {
        if(Main.GameUpdateCount<nextStrike)return;
        nextStrike=Main.GameUpdateCount+(Slot==72?2u:3u);
        bool final=Slot==70 && Frame>=14;
        var (clip,gain,size)=Slot switch {
            15=>("Jadebreak",.34f,1f),
            25=>("Wildfire",.72f,1.13f),
            55=>("Ampere",.28f,.91f),
            70=>("Sunburst",final?.58f:.37f,final?1f:.65f),
            _=>("Nick",Verse==0?.52f:.41f,Verse==0?1f:.75f)
        };
        ImpactAudio(clip,at,gain);
        if(Main.dedServ && !EffectManager.CanRun)return;
        if(!Main.dedServ && Projectile.owner==Main.myPlayer && !Glass.Quiet && Glass.Flash>.7f &&
            (Slot==25 || Slot==72 && Verse==0 || final))
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(at,Ray(angle),
                Slot==25?2.14f:1.34f,6f,6,780,"Aftertides.Flare"));
        if(EffectManager.CanRun)
            EffectManager.Play("Flare/"+clip,at,EffectRenderLayer.FrontProjectiles,9,
                Projectile.identity*37+Frame).SetRotation(angle)
                .SetScale(size*(Glass.Quiet||Glass.Flash<.7f?.69f:1));
    }
}

public sealed partial class WakeTrace
{
    void FlareAttack(Player player)
    {
        int t=Frame-1;
        var scale=new Vector2(1,Facing);
        var (name,pose,stroke)=Slot switch {
            25=>("Howitzer",HowitzerKeys,HowitzerPath),
            70=>("Prayer",PrayerKeys,PrayerPath),
            _ when reprise=>("Moonfall",MoonfallKeys,MoonfallPath),
            _=>("Drawtide",DrawtideKeys,DrawtidePath)
        };
        // Only motion up to release can follow the player. Moving away
        // from a crest in flight cannot drag the old crest or its contacts.
        if(t<pose.Length){
            var k=pose[t];
            if(player.itemAnimation>0 && t<Spec.Interval && WakeGrip.Matches(player.HeldItem,Slot))
                player.GetModPlayer<WakeGrip>().Sample(Slot,Frame,Ray(angle+Facing*k.Angle),
                    k.Radius-14,new Vector3(angle+Facing*k.Arm,k.Lean*Facing,k.Dip));
            var hand=Slot==25 && t>3?Projectile.Center:player.MountedCenter;
            JetTrace(stroke,t,hand,angle,scale,Vector2.Zero);
            ArmoryLayer(ref jet,"Flare/"+name,hand,angle,scale,t);
        }
        if(Slot==70){
            if(t==0)ImpactAudio("Canticle",Origin,.38f);
            if(t is 5 or 9 or 13){
                if(t>5)System.Array.Clear(Projectile.localNPCImmunity);
                ImpactAudio(t==13?"Dayfire":"Sunray",Focus,t==13?.58f:.37f);
            }
            // Gravity holds the shafts upright even when casting straight up.
            var mirror=new Vector2(Facing,1);
            JetTrace(HeliosPath,t,Focus,0,mirror,Vector2.Zero);
            ArmoryLayer(ref jetAux,"Flare/Helios",Focus,0,mirror,t);
            return;
        }
        bool gun=Slot==25;
        if(t==0)ImpactAudio(gun?"Breechlock":reprise?"Lever":"Silkdraw",Origin,.42f);
        if(!gun && t==(reprise?8:5))ImpactAudio(reprise?"Downstroke":"Shear",At(84),.64f);
        if(!gun && !reprise && t==13)ImpactAudio("Foambreak",Projectile.Center+D*280,.46f);
        int age=t-(gun?3:7);
        if(age<0)return;
        if(age==0 && (gun||!reprise)){
            Projectile.Center=player.MountedCenter;
            if(Projectile.owner==Main.myPlayer)Projectile.netUpdate=true;
            if(gun)ImpactAudio("Muzzle",At(94),.71f);
        }
        var (part,path)=gun?("Warhead",WarheadPath):reprise?("Verdict",VerdictPath):("Rift",RiftPath);
        if(age>=path.Length)return;
        var pivot=Projectile.Center+(reprise?D*reach:Vector2.Zero);
        JetTrace(path,age,pivot,angle,scale,Vector2.Zero);
        ArmoryLayer(ref jetAux,"Flare/"+part,pivot,angle,scale,age);
    }
}
