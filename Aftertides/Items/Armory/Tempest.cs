using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Graphics.CameraModifiers;
using static System.MathF;

namespace Aftertides;

// Gift items have no crafted WakeBook entry. The existing reward still owns
// the item's class, mana, base damage, use time, name and drop key.
internal static class TempestSlots
{
    internal static bool Companion(int slot) => slot is 31 or 47;
    internal static bool Has(int slot) => slot is 22 or 31 or 32 or 38 or 47;
    static WakeSpec Gift(int id,int life,int repeat=-1)
    {
        var s=Atlas.Rewards[id];
        return new(s.Key,s.Power,s.Interval,s.Mana,life,repeat,"","");
    }
    static readonly WakeSpec ice=Gift(5,28), viper=Gift(7,36), sword=Gift(8,39),
        wind=Gift(9,28,14), wraith=Gift(11,42,23);
    internal static WakeSpec Score(int slot) => slot switch {
        22=>ice, 31=>viper, 32=>sword, 38=>wind, 47=>wraith, _=>null
    };
}

public abstract partial class WakeFigure
{
    private protected void ArmoryLayer(ref EffectInstance fx,string name,Vector2 pivot,
        float angle,Vector2 scale,int tick,float opacity=1)
    {
        if (!EffectManager.CanRun) return;
        fx ??= EffectManager.Play(name,pivot,EffectRenderLayer.FrontProjectiles,6,
            Projectile.identity*31+Slot,tick);
        float alpha=(Projectile.owner==Main.myPlayer?1:.68f)*opacity*(Glass.Quiet?.80f:1);
        fx.SetPosition(pivot).SetRotation(angle).SetScale(new Vector3(scale,1))
            .SetColor(new Color(255,255,255,(int)(alpha*255)));
    }

    void TempestContact(Vector2 contact,float angle)
    {
        if(Main.GameUpdateCount<nextStrike)return;
        nextStrike=Main.GameUpdateCount+3;
        string effect=Slot switch {32=>"Scoria",47=>"Riposte",31=>"Venom",38=>"Gust",_=>"Splinterice"};
        bool heavy=Slot==32 && this is WakeTrace strike && strike.FinalStroke;
        ImpactAudio(effect,contact,heavy?.78f:Slot==32?.58f:Slot==22?.36f:.44f);
        if(!Main.dedServ && Slot==32 && Projectile.owner==Main.myPlayer && Glass.Flash>.7f && !Glass.Quiet)
            Main.instance.CameraModifiers.Add(new PunchCameraModifier(contact,Ray(angle),
                heavy?2.45f:.92f,6f,heavy?8:5,760,"Aftertides.Tempest"));
        if(!EffectManager.CanRun)return;
        EffectManager.Play("Tempest/"+effect,contact,EffectRenderLayer.FrontProjectiles,9,
            Projectile.identity*53+Frame).SetRotation(angle)
            .SetScale(Glass.Quiet||Glass.Flash<.7f?.67f:heavy?1.28f:Slot==22?.82f:1);
    }
}

public sealed partial class WakeTrace
{
    // The steel stays in the hand. Capture the wave's launch point once,
    // including on a headless server. Reuse the stroke's local immunity so
    // a monster intersecting the hilt and the wave is only hit once.
    void ReleaseBlade(int tick)
    {
        int elapsed=tick-(beat==2?12:8);
        if(elapsed<0)return;
        if(elapsed==0){
            Projectile.Center=Origin;
            if(Projectile.owner==Main.myPlayer)Projectile.netUpdate=true;
        }
        var (name,path)=beat switch {
            0=>("Sunrise",SunrisePath),1=>("Brand",BrandPath),_=>("Landslide",LandslidePath)
        };
        if(elapsed>=path.Length)return;
        var scale=new Vector2(1,Facing);
        JetTrace(path,elapsed,Projectile.Center,angle,scale,Vector2.Zero);
        ArmoryLayer(ref jetAux,"Tempest/"+name,Projectile.Center,angle,scale,elapsed);
    }

    void TempestAttack(Player player)
    {
        int t=Frame-1;
        if(Slot==32)ReleaseBlade(t);
        var (name,bars,keys,wind)=Slot switch {
            32 when beat==0 => ("Dragcut",DragcutPath,DragcutKeys,"Scrape"),
            32 when beat==1 => ("Stoke",StokePath,StokeKeys,"Bellows"),
            32 => ("Caldera",CalderaPath,CalderaKeys,"Hearth"),
            22 => ("Serac",SeracPath,SeracKeys,"Freeze"),
            _ => ("Maelstrom",MaelstromPath,MaelstromKeys,"Updraft")
        };
        if(t>=bars.Length)return;
        var pose=keys[t];
        if(player.itemAnimation>0 && t<Spec.Interval && WakeGrip.Matches(player.HeldItem,Slot))
            player.GetModPlayer<WakeGrip>().Sample(Slot,Frame,Ray(angle+Facing*pose.Angle),
                pose.Radius-14,new Vector3(angle+Facing*pose.Arm,pose.Lean*Facing,pose.Dip));
        if(t==0)ImpactAudio(wind,Origin,Slot==32?.54f:.42f);
        if(Slot==32){
            if(t==(beat==2?9:5))ImpactAudio(beat==1?"Firejet":"Broadside",At(88),beat==2?.64f:.47f);
            if(beat==2 && t==12)ImpactAudio("Rupture",At(146),.62f);
        }
        if(Slot==22 && t is 5 or 11 or 17){
            // Window boundaries sit between two spears. A pass through a crowd
            // can only hit each NPC once per lance, including the piercing tip.
            if(t!=5)System.Array.Clear(Projectile.localNPCImmunity);
            ImpactAudio(t==17?"Crystal":"Needle",At(86),t==17?.47f:.33f);
        }
        var pivot=Origin;
        var scale=new Vector2(1,Facing);
        float aim=angle;
        if(Slot==38){
            // Wind rises vertically even when the caster looks straight up.
            // The feed from the rod follows the hand but the vortex stays put.
            if(t<16)ArmoryLayer(ref jetAux,"Tempest/Zephyr",player.MountedCenter,angle,scale,t);
            pivot=Focus;
            scale=new Vector2(Facing,1);
            aim=0;
            if(t==5)ImpactAudio("Vortex",pivot,.48f);
        }
        JetTrace(bars,t,pivot,aim,scale,Vector2.Zero);
        ArmoryLayer(ref jet,"Tempest/"+name,pivot,aim,scale,t,Opacity);
    }
}

public sealed partial class WakeFriend
{
    EffectInstance familiar;
    int lastHunt=-1;
    Vector2 startOffset;
    void Hunt(Player player,NPC target,int tick)
    {
        bool attack=target!=null;
        int t=attack?Frame-1:tick%32;
        int selected=target?.whoAmI??-1;
        var (body,path,action,idle,call)=Slot switch {
            7=>(HoneysparkBody,HoneysparkPath,"Swell/Honeyspark","Swell/Firefly","Kindlewing"),
            27=>(PilejackBody,PilejackPath,"Swell/Pilejack","Swell/Scuttle","Ratchetup"),
            39=>(MedusaBody,MedusaPath,"Swell/Medusa","Swell/Float","Seaglass"),
            63=>(NeedlewingBody,NeedlewingPath,"Shoal/Needlewing","Shoal/Hover","Nectar"),
            79=>(PorpoiseBody,PorpoisePath,"Shoal/Porpoise","Shoal/Sounding","Orcacall"),
            15=>(PounceBody,PouncePath,"Flare/Pounce","Flare/Crouch","Lioncall"),
            55=>(DisruptBody,DisruptPath,"Flare/Disrupt","Flare/Glide","Surgecall"),
            47=>(RevenantBody,RevenantPath,"Tempest/Revenant","Tempest/Vigil","Unsheathe"),
            _=>(SidewinderBody,SidewinderPath,"Tempest/Sidewinder","Tempest/Nest","Whisper")
        };
        if(selected!=lastHunt || t==0 || flightSide==0){
            bool change=selected!=lastHunt;
            if(attack && change)
                flightSide=(target.Center.X<player.Center.X?-1:1)*(Projectile.minionPos%2==0?1:-1);
            if(!attack)flightSide=player.direction;
            startOffset=attack && change ? Projectile.Center-target.Center-body[t]*new Vector2(flightSide,1) : Vector2.Zero;
            lastHunt=selected;
            familiar?.Stop();
            familiar=null;
        }
        var mirror=new Vector2(flightSide,1);
        var pivot=Projectile.Center;
        if(attack){
            pivot=target.Center+startOffset*(1-Ease(t/6f));
            var next=pivot+body[t]*mirror;
            var delta=next-Projectile.Center;
            Projectile.velocity=delta.SafeNormalize(Vector2.Zero)*Min(35,delta.Length());
            Projectile.Center=next;
            foreach(var bar in path[t])Thread(pivot+bar.A*mirror,pivot+bar.B*mirror,bar.Width);
            if(Slot==7 && t==10)ImpactAudio("Pollen",next,.24f);
            if(Slot==27 && t==9)ImpactAudio("Piston",next,.32f);
            if(Slot==39 && t==12)ImpactAudio("Siphon",next,.28f);
            if(Slot==63 && t is 7 or 19)ImpactAudio("Flit",next,.23f);
            if(Slot==79 && t==11)ImpactAudio("Upswell",next,.34f);
            if(Slot==47 && t is 6 or 23)ImpactAudio(t==6?"Wisp":"Plummet",next,.36f);
            if(Slot==15 && t is 8 or 15)ImpactAudio(t==8?"Lioncoil":"Lionfall",next,.26f);
            if(Slot==55 && t is 8 or 22)ImpactAudio("Livewire",next,.23f);
            if(Slot==31 && t is 4 or 10)ImpactAudio(t==4?"Rattle":"Lunge",next,.35f);
        }
        if(player.itemAnimation>0 && WakeGrip.Matches(player.HeldItem,Slot)){
            int age=System.Math.Max(0,player.itemAnimationMax-player.itemAnimation);
            float lift=Slot switch {
                7=>-.35f-1.04f*Sin(PI*Sat(age/19f)),
                27=>-1.13f+1.22f*Ease((age-5)/5f)-.81f*Ease((age-11)/12f),
                39=>-.64f-.96f*Sin(PI*Sat(age/16f))+.39f*Sin(PI*Sat((age-16)/11f)),
                63=>-.28f-.86f*Sin(PI*Sat(age/15f))+.32f*Sin(PI*Sat((age-15)/9f)),
                79=>-.91f+.84f*Cos(PI*Sat(age/12f))+.53f*Ease((age-12)/12f),
                15=>-.49f-.98f*Sin(PI*Sat(age/17f))+.63f*Sin(PI*Sat((age-17)/11f)),
                55=>-.81f+.72f*Cos(PI*Sat(age/10f))+.76f*Ease((age-13)/10f),
                47=>-.31f-1.07f*Sin(PI*Sat(age/18f)),
                _=>-.25f-.73f*Cos(PI*Sat(age/12f))
            };
            float a=player.direction<0?PI-lift:lift;
            player.GetModPlayer<WakeGrip>().Sample(Slot,age+1,Ray(a),60,
                new Vector3(a,.25f*Sin(age*.22f)*player.direction,2));
            if(age==0 && Projectile.minionPos==0)ImpactAudio(call,player.Center,.42f);
        }
        string name=attack?action:idle;
        ArmoryLayer(ref familiar,name,pivot,0,mirror,t,1/(1+.09f*Projectile.minionPos));
    }
}
