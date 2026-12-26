using System;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;
using Terraria.Audio;
using Terraria.GameContent;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;
namespace Aftertides;

public abstract class Bond:ModBuff
{
    public abstract int Index{get;}
    public override string Texture=>Index is 3 or 7 or 11 or 15 or 19
        ? "Aftertides/Assets/Armory/Weapons/"+Atlas.Rewards[Index].Key+"Pact"
        : "Aftertides/Assets/Boss/"+Atlas.Data[Index].Key+"_Head_Boss";
    public static int For(int i)=>i switch {
        3=>ModContent.BuffType<CeramicBond>(),7=>ModContent.BuffType<OrchidBond>(),
        11=>ModContent.BuffType<ShrineBond>(),15=>ModContent.BuffType<LotusBond>(),
        19=>ModContent.BuffType<HeartBond>(),_=>0
    };
    public override void SetStaticDefaults(){Main.buffNoSave[Type]=true;Main.buffNoTimeDisplay[Type]=true;}
    public override void Update(Player p,ref int slot){
        foreach(var q in Main.ActiveProjectiles)
            if(q.owner==p.whoAmI&&(Index is 3 or 7 or 11 or 15 or 19
                ? q.ModProjectile is WakeFriend && (int)q.ai[0]==Index*4+3
                : q.ModProjectile is Chorus && (int)q.ai[0]==Index)){
                p.buffTime[slot]=18000;return;
            }
        p.DelBuff(slot);slot--;
    }
}
public sealed class CeramicBond:Bond{public override int Index=>3;}
public sealed class OrchidBond:Bond{public override int Index=>7;}
public sealed class ShrineBond:Bond{public override int Index=>11;}
public sealed class LotusBond:Bond{public override int Index=>15;}
public sealed class HeartBond:Bond{public override int Index=>19;}
public sealed partial class Chorus:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/FX/Seed";
    int Id=>(int)Projectile.ai[0];
    public override void SetStaticDefaults(){
        Main.projPet[Type]=true;
        ProjectileID.Sets.MinionTargettingFeature[Type]=true;
        ProjectileID.Sets.MinionSacrificable[Type]=true;
        ProjectileID.Sets.CultistIsResistantTo[Type]=true;
    }
    public override void SetDefaults(){
        Projectile.width=36;Projectile.height=36;Projectile.friendly=true;Projectile.minion=true;
        Projectile.minionSlots=1f;Projectile.DamageType=DamageClass.Summon;
        Projectile.ignoreWater=true;Projectile.timeLeft=18000;Projectile.tileCollide=false;Projectile.penetrate=-1;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=12;
    }
    public override bool MinionContactDamage()=>concert?.Claimed==true?concert.Hot:Id==19 && Projectile.ai[2]>0;
    public override void AI()
    {
        if((uint)Projectile.owner>=Main.maxPlayers||Bond.For(Id)==0){Projectile.Kill();return;}
        Player p=Main.player[Projectile.owner];
        if(!p.active||p.dead){Projectile.Kill();return;}
        if(p.HasBuff(Bond.For(Id)))Projectile.timeLeft=3; else {Projectile.Kill();return;}
        if(ConductStep(p)){RestChamber();return;}
        int tick=(int)++Projectile.ai[1];
        PlayChamber(p,tick);
    }
    public override bool PreDraw(ref Color color)
    {
        using var aperture=new TideFX.Courtesy(true);
        if((uint)Id>=20)return false;
        if(concert?.Claimed==true){concert.Paint();return false;}
        PaintChamber();
        return false;
    }
}
