using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using static System.MathF;

namespace Aftertides;

// The last two weapons live outside the original 20 x 4 WakeBook table.
// The item and network IDs, crafting sources and combat classes stay intact.
internal static class BreakwaterSlots
{
    internal static bool Has(int slot) => slot is 0 or 29 or 41 or 80 or 82;
    internal static bool Gift(int slot) => slot is 0 or 41;
    internal static readonly WakeSpec Blade = new("WhalebinderBlade",1004,34,0,37,-1,"","");
    internal static readonly WakeSpec Staff = new("WhalebinderBook",483,23,11,34,-1,"","");
}

public abstract partial class WakeFigure
{
    static readonly WakeSpec glaive = GiftScore(0,24), longbow = GiftScore(10,21);
    void BreakwaterContact(Vector2 at,float tilt)
    {
        if(Main.GameUpdateCount<nextStrike)return;
        nextStrike=Main.GameUpdateCount+3;
        bool end=this is WakeTrace trace && trace.BreakwaterFinish;
        var (clip,gain,size)=Slot switch {
            0=>("Grind",end?.57f:.42f,end?1f:.72f),
            29=>("Splitwood",.51f,.91f),
            41=>("Starcrack",.53f,.91f),
            80=>("Cleave",end?.81f:.56f,end?1.29f:.76f),
            _=>("Foamshock",.46f,.83f)
        };
        // In the final cut the bars run radially along the steel. Send
        // fragments along the direction of travel at the actual contact.
        if(Slot==80 && end)tilt=D.ToRotation();
        if(Slot==82)tilt=-PI*.5f;
        ImpactAudio(clip,at,gain);
        if(!Main.dedServ && Projectile.owner==Main.myPlayer && !Glass.Quiet && Glass.Flash>.7f &&
            (end || Slot==82 && Frame>=11 || Slot==41))
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(at,Ray(tilt),
                Slot==80?2.83f:Slot==41?.72f:1.38f,6f,Slot==80?8:5,860,"Aftertides.Breakwater"));
        if(EffectManager.CanRun)
            EffectManager.Play("Breakwater/"+clip,at,EffectRenderLayer.FrontProjectiles,9,
                Projectile.identity*71+Frame).SetRotation(tilt)
                .SetScale(size*(Glass.Quiet||Glass.Flash<.7f?.67f:1));
    }
}

public sealed partial class WakeTrace
{
    internal bool BreakwaterFinish => beat==2 && (Slot==80 || Slot==0 && Frame>=13);
    float BreakwaterDamage => Slot switch {
        80 => beat switch {0=>.91f,1=>Frame<15?.54f:.65f,_=>1.63f},
        0 => beat switch {0=>1.21f,1=>.74f,_=>Frame<=12?.78f:1.26f},
        82 => Frame<=10?.54f:.91f,
        29 => Frame<=9?1f:.69f,
        _ => 1.22f
    };

    void BreakwaterAttack(Player owner)
    {
        int t=Frame-1;
        var (name,pose,hit)=Slot switch {
            80 when beat==0=>("Lunge",LungeKeys,LungePath),
            80 when beat==1=>("Ripcut",RipcutKeys,RipcutPath),
            80=>("Headsman",HeadsmanKeys,HeadsmanPath),
            0 when beat==0=>("Skate",SkateKeys,SkatePath),
            0 when beat==1=>("Castoff",CastoffKeys,CastoffPath),
            0=>("Scissor",ScissorKeys,ScissorPath),
            29=>("Arbalest",ArbalestKeys,ArbalestPath),
            41=>("Longdraw",LongdrawKeys,LongdrawPath),
            _=>("Estuary",EstuaryKeys,EstuaryPath)
        };
        Vector2 hand=owner.MountedCenter, scale=new(1,Facing);
        if(t<pose.Length && owner.itemAnimation>0 && WakeGrip.Matches(owner.HeldItem,Slot)){
            var k=pose[t];
            owner.GetModPlayer<WakeGrip>().Sample(Slot,Frame,Ray(angle+Facing*k.Angle),
                k.Radius-14,new Vector3(angle+Facing*k.Arm,k.Lean*Facing,k.Dip),
                name=="Castoff" && t is >=6 and <=21);
        }
        // Only reopen immunity for another stroke, never for another strand
        // within that stroke. In particular the blade and its wave share it.
        if((name,t) is ("Ripcut",14) or ("Scissor",12) or ("Castoff",14) or ("Estuary",10) or ("Arbalest",9))
            System.Array.Clear(Projectile.localNPCImmunity);
        if(t<hit.Length){
            JetTrace(hit,t,hand,angle,scale,Vector2.Zero);
            ArmoryLayer(ref jet,"Breakwater/"+name,hand,angle,scale,t);
        }
        switch(name,t){
            case ("Lunge",6):ImpactAudio("IvoryThrust",hand,.58f);break;
            case ("Ripcut",3):ImpactAudio("SteelLift",hand,.51f);break;
            case ("Ripcut",13):ImpactAudio("SteelDrop",hand,.58f);break;
            case ("Headsman",1):ImpactAudio("FurnaceDraw",hand,.46f);break;
            case ("Headsman",14):ImpactAudio("FurnaceSwing",hand,.7f);break;
            case ("Headsman",18):ImpactAudio("SolarRush",hand+D*165,.62f);break;
            case ("Skate",3):case ("Scissor",3):ImpactAudio("ReefSlice",hand,.52f);break;
            case ("Castoff",5):ImpactAudio("Wheelspin",hand,.58f);break;
            case ("Castoff",21):ImpactAudio("HiltClack",hand,.51f);break;
            case ("Scissor",11):ImpactAudio("TwinShear",hand,.58f);break;
            case ("Estuary",0):ImpactAudio("DrawWater",Focus,.44f);break;
            case ("Estuary",9):ImpactAudio("DeepVent",Focus,.68f);break;
            case ("Arbalest",4):ImpactAudio("StockKick",hand,.63f);break;
            case ("Arbalest",8):ImpactAudio("ShedCase",Projectile.Center+D*348,.48f);break;
            case ("Longdraw",0):ImpactAudio("SilkTension",hand,.37f);break;
            case ("Longdraw",5):ImpactAudio("PrismSnap",hand,.59f);break;
        }
        if(name=="Estuary"){
            // World vertical. Aiming down a slope must not tilt the column.
            var mirror=new Vector2(Facing,1);
            JetTrace(GeyserPath,t,Focus,0,mirror,Vector2.Zero);
            ArmoryLayer(ref jetAux,"Breakwater/Geyser",Focus,0,mirror,t);
            return;
        }
        var (part,flight,delay)=name switch {
            "Castoff"=>("Wheelride",WheelridePath,6),
            "Headsman"=>("Sunblade",SunbladePath,18),
            "Arbalest"=>("Flechette",FlechettePath,4),
            "Longdraw"=>("Prism",PrismPath,5),
            _=>(null,null,0)
        };
        int age=t-delay;
        if(flight==null || (uint)age>=flight.Length)return;
        // A moving player can catch the weapon while its outgoing trajectory
        // and all detached projectiles keep the actual release position.
        if(age==0){
            Projectile.Center=hand;
            if(Projectile.owner==Main.myPlayer)Projectile.netUpdate=true;
        }
        var origin=Projectile.Center;
        var pivot=name=="Castoff"?Vector2.Lerp(origin,hand,Ease((age-8)/7f)):origin;
        JetTrace(flight,age,pivot,angle,scale,Vector2.Zero);
        ArmoryLayer(ref jetAux,"Breakwater/"+part,pivot,angle,scale,age);
    }
}
