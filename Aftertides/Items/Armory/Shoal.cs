using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;

namespace Aftertides;

internal static class ShoalSlots
{
    internal static bool Has(int slot) => slot is 6 or 9 or 57 or 63 or 79;
    internal static bool Pet(int slot) => slot is 63 or 79;
    internal static int Attack(int reward) => reward switch {1=>6, 2=>9, 14=>57, _=>-1};

    // The caster still owns the mana cost, base damage and use speed.
    // A second note only reopens immunity at a visible second attack.
    static WakeSpec Gift(int index,int duration,int repeat=-1)
    {
        var item=Atlas.Rewards[index];
        return new(item.Key,item.Power,item.Interval,item.Mana,duration,repeat,"","");
    }
    static readonly WakeSpec stars=Gift(1,26,12), yew=Gift(2,27),
        rifle=Gift(14,15), swift=Gift(15,36,18), calf=Gift(19,48);
    internal static WakeSpec Score(int slot) => slot switch {
        6=>stars,9=>yew,57=>rifle,63=>swift,79=>calf,_=>null
    };
}

public abstract partial class WakeFigure
{
    void ShoalContact(Vector2 at,float angle)
    {
        if(Main.GameUpdateCount<nextStrike)return;
        nextStrike=Main.GameUpdateCount+3;
        bool second=Slot==6 && Verse==1;
        var (name,gain,size)=Slot switch {
            6=>("AstralBurst",second?.56f:.36f,second?1.18f:.68f),
            9=>("Barb",.49f,1.03f),
            57=>("HotChip",.56f,.97f),
            63=>("Dew",.24f,.77f),
            _=>("Brine",.35f,1f)
        };
        ImpactAudio(name,at,gain);
        bool reduced=Glass.Quiet||Glass.Flash<.7f;
        if(!Main.dedServ && !reduced && Projectile.owner==Main.myPlayer && (second||Slot==57))
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(at,Ray(angle),
                second?1.82f:1.06f,6f,5,760,"Aftertides.Shoal"));
        if(!EffectManager.CanRun)return;
        EffectManager.Play("Shoal/"+name,at,EffectRenderLayer.FrontProjectiles,9,
            Projectile.identity*47+Frame).SetScale(size*(reduced?.64f:1)).SetRotation(angle);
    }
}

public sealed partial class WakeTrace
{
    void ShoalAttack(Player player)
    {
        int t=Frame-1;
        var (name,keys)=Slot switch {
            6=>("Twinfall",TwinfallKeys), 9=>("Longspur",LongspurKeys), _=>("Redline",RedlineKeys)
        };
        var hand=player.MountedCenter;
        var mirror=new Vector2(1,Facing);
        if(t<keys.Length){
            var k=keys[t];
            if(Slot!=6)ArmoryLayer(ref jet,"Shoal/"+name,hand,angle,mirror,t);
            // The bending bow and moving string occupy the same mesh space as
            // the nocked arrow. Keep the item sprite as a renderer fallback.
            if(t<Spec.Interval && player.itemAnimation>0 && WakeGrip.Matches(player.HeldItem,Slot))
                player.GetModPlayer<WakeGrip>().Sample(Slot,Frame,Ray(angle+Facing*k.Angle),
                    k.Radius-14,new Vector3(angle+Facing*k.Arm,k.Lean*Facing,k.Dip),
                    Slot==9 && jet?.IsAlive()==true);
        }
        if(Slot==6){
            if(t==0)ImpactAudio("Polarize",hand,.33f);
            if(t is 5 or 12)ImpactAudio(t==5?"Leader":"Backstroke",hand+Ray(angle+Facing*keys[t].Angle)*keys[t].Radius,t==5?.41f:.61f);
            // The pilot is ballistic. The blast tracks the staff until
            // the valve closes, then its remaining vapour is left behind.
            if(t is 5 or 19){
                Projectile.Center=hand;
                if(Projectile.owner==Main.myPlayer)Projectile.netUpdate=true;
            }
            if(t<12)ArmoryLayer(ref jet,"Shoal/"+name,t<5?hand:Projectile.Center,angle,mirror,t);
            var nozzle=t<19?hand:Projectile.Center;
            if(t>=7)ArmoryLayer(ref jetAux,"Shoal/Starwake",nozzle,angle,mirror,t-7);
            if(t<12)JetTrace(TwinfallPath,t,Projectile.Center,angle,mirror,Vector2.Zero);
            else JetTrace(StarwakePath,t-7,nozzle,angle,mirror,Vector2.Zero);
            return;
        }
        bool bow=Slot==9;
        if(t==0)ImpactAudio(bow?"Yewdraw":"Ratchet",hand,.35f);
        if(!bow && t==8)ImpactAudio("Brassfall",hand,.24f);
        int age=t-(bow?5:2);
        if(age<0)return;
        // Pin the flight to the launch position once. Recoiling or walking
        // cannot move an arrow or bullet already in flight.
        if(age==0){
            Projectile.Center=hand;
            if(Projectile.owner==Main.myPlayer)Projectile.netUpdate=true;
            ImpactAudio(bow?"Fletching":"Carbine",hand+D*(bow?34:88),bow?.54f:.66f);
        }
        var path=bow?PinionPath:SlugPath;
        if(age>=path.Length)return;
        JetTrace(path,age,Projectile.Center,angle,mirror,Vector2.Zero);
        ArmoryLayer(ref jetAux,bow?"Shoal/Pinion":"Shoal/Slug",Projectile.Center,angle,mirror,age);
    }
}
