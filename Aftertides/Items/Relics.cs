using System;
using Terraria;
using Terraria.Audio;
using Terraria.ModLoader;
using Terraria.ID;
using Terraria.GameContent;
using Terraria.GameContent.ItemDropRules;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
namespace Aftertides;

public abstract class CargoItem : ModItem
{
    public abstract int Index {get;}
    protected int Rarity=>Index switch {0=>ItemRarityID.Blue,1 or 2=>ItemRarityID.Green,3=>ItemRarityID.Orange,4=>ItemRarityID.LightRed,5=>ItemRarityID.Pink,6 or 7=>ItemRarityID.LightPurple,8=>ItemRarityID.Lime,9=>ItemRarityID.Yellow,<15=>ItemRarityID.Red,_=>ItemRarityID.Purple};
    internal Cargo Details=>Atlas.Rewards[Index];
}
public abstract class Token:CargoItem
{
    public override string Texture=>"Aftertides/Assets/Gear/"+Details.RelicKey;
    public override void SetDefaults(){
        Item.width=30;Item.height=30;Item.maxStack=1;Item.value=Item.sellPrice(gold:Index+1);
        Item.accessory=true;Item.rare=Rarity;Item.defense=Index switch {0=>2,3=>4,8 or 14=>Index==8?7:0,17=>14,_=>0};
    }
    public override void UpdateAccessory(Player p,bool hideVisual)
    {
        switch(Index){
            case 0:p.waterWalk=true;p.moveSpeed+=.1f;break;
            case 1:p.statManaMax2+=30;p.GetModPlayer<Navigator>().Wick=true;break;
            case 2:p.jumpSpeedBoost+=1.6f;p.noFallDmg=true;if(p.velocity.Y!=0)p.moveSpeed+=.18f;break;
            case 3:if(p.statLife*2<p.statLifeMax2){p.statDefense+=5;p.lifeRegen+=3;}break;
            case 4:p.gills=true;p.lavaMax+=300;p.GetDamage(DamageClass.Melee)+=.09f;break;
            case 5:p.moveSpeed+=.16f;p.iceSkate=true;if(Math.Abs(p.velocity.X)>4f)p.GetDamage(DamageClass.Generic)+=.1f;break;
            case 6:p.GetDamage(DamageClass.Ranged)+=.12f;p.GetCritChance(DamageClass.Ranged)+=7;p.findTreasure=true;break;
            case 7:p.maxMinions++;p.GetDamage(DamageClass.Summon)+=.09f;if(p.velocity.LengthSquared()<.5f)p.lifeRegen+=4;break;
            case 8:p.GetAttackSpeed(DamageClass.Melee)+=.12f;p.buffImmune[BuffID.OnFire]=true;break;
            case 9:p.GetModPlayer<Navigator>().Flight+=.40f;if(p.velocity.Y!=0)p.GetDamage(DamageClass.Generic)+=.10f;p.noFallDmg=true;break;
            case 10:p.GetCritChance(DamageClass.Generic)+=10;p.detectCreature=true;if(!Main.dedServ&&!hideVisual)Lighting.AddLight(p.Center,.6f,.53f,.78f);break;
            case 11:p.maxMinions+=2;p.GetModPlayer<Navigator>().Embers=true;break;
            case 12:p.GetAttackSpeed(DamageClass.Generic)+=.14f;p.moveSpeed+=.22f;p.GetModPlayer<Navigator>().Sink=true;break;
            case 13:p.GetDamage(DamageClass.Magic)+=.16f;p.manaCost-=.16f;p.statManaMax2+=60;break;
            case 14:p.statLifeMax2+=70;p.endurance+=.06f;p.noKnockback=true;break;
            case 15:p.maxMinions+=2;p.GetDamage(DamageClass.Summon)+=.18f;p.lifeRegen+=4;break;
            case 16:p.GetCritChance(DamageClass.Generic)+=13;p.moveSpeed+=.18f;p.accWatch=3;p.accCompass=1;p.accDepthMeter=1;break;
            case 17:p.longInvince=true;if(p.statLife*2<p.statLifeMax2)p.endurance+=.08f;break;
            case 18:p.GetDamage(DamageClass.Generic)+=Main.dayTime?.24f:.12f;if(!Main.dayTime){p.statDefense+=8;p.lifeRegen+=6;}break;
            case 19:p.GetDamage(DamageClass.Generic)+=.20f;p.statLifeMax2+=80;p.GetModPlayer<Navigator>().Flight+=.5f;p.gills=true;break;
        }
    }
}

public sealed partial class Navigator:ModPlayer
{
    internal bool Wick,Embers,Sink;
    internal float Flight;
    internal int Cinders,Chords;
    public override void ResetEffects(){
        Wick=Embers=Sink=Gleaming=false;Flight=0;
        if(Cinders>0)--Cinders;
    }
    public override void PostUpdateEquips()
    {
        if(Flight>0)Player.wingTimeMax+=(int)(Player.wingTimeMax*Flight);
        if(Sink)Player.maxFallSpeed*=1.24f;
    }
    public override void OnHurt(Player.HurtInfo info)
    {
        if(Main.myPlayer!=Player.whoAmI)return;
        if(Wick){
            int amount=Math.Min(20,Player.statManaMax2-Player.statMana);
            if(amount>0){ Player.statMana+=amount; Player.ManaEffect(amount); }
        }
        if(Embers&&Cinders<=0) {
            Cinders=240;
            for(int i=0;i<13;i++)
                Projectile.NewProjectile(Player.GetSource_Misc("AftertidesHalo"),Player.Center,(i*MathHelper.TwoPi/13).ToRotationVector2()*11f,
                    ModContent.ProjectileType<Spark>(),128,3,Player.whoAmI,11,1);
            SoundEngine.PlaySound(SoundID.Item74,Player.Center);
        }
    }
}
public abstract class UndertowCache:CargoItem
{
    public override string Texture=>"Aftertides/Assets/Gear/Bag"+Index;
    public override void SetStaticDefaults(){
        ItemID.Sets.BossBag[Type]=true;ItemID.Sets.PreHardmodeLikeBossBag[Type]=Index<5;
        Item.ResearchUnlockCount=3;
    }
    public override void SetDefaults(){
        Item.width=32;Item.height=32;Item.maxStack=Item.CommonMaxStack;Item.consumable=true;
        Item.expert=true;Item.rare=ItemRarityID.Expert;
    }
    public override bool CanRightClick()=>true;
    public override void ModifyItemLoot(ItemLoot loot) {
        loot.Add(ItemDropRule.Common(Atlas.Tool(Index)));
        loot.Add(ItemDropRule.Common(Atlas.Trinket(Index)));
        loot.Add(ItemDropRule.Common(Atlas.Material(Index/5),1,12+Index%5,17+Index%5));
        loot.Add(ItemDropRule.Common(Heritage.Seal(Index),1,4,4));
        loot.Add(ItemDropRule.Common(Atlas.Familiar(Index)));
        loot.Add(ItemDropRule.CoinsBasedOnNPCValue(Atlas.Enemy(Index)));
    }
}
public abstract class Souvenir:CargoItem
{
    public override string Texture=>"Aftertides/Assets/Boss/"+Atlas.Data[Index].Key+"_Head_Boss";
    public override void SetDefaults(){
        Item.DefaultToVanitypet(ModContent.ProjectileType<Drifter>(),Atlas.Friend(Index));
        Item.width=32;Item.height=32;Item.rare=Rarity;Item.value=Item.sellPrice(gold:1);
    }
    public override bool? UseItem(Player p){
        if(p.whoAmI==Main.myPlayer)p.AddBuff(Item.buffType,3600);
        return true;
    }
    public override bool Shoot(Player p,Terraria.DataStructures.EntitySource_ItemUse_WithAmmo src,Vector2 pos,Vector2 v,int type,int dmg,float kb)=>false;
}
public abstract class Kindred:ModBuff
{
    public abstract int Index{get;}
    public override string Texture=>"Aftertides/Assets/Boss/"+Atlas.Data[Index].Key+"_Head_Boss";
    public override void SetStaticDefaults(){Main.vanityPet[Type]=true;Main.buffNoTimeDisplay[Type]=true;}
    public override void Update(Player p,ref int buffIndex) {
        p.buffTime[buffIndex]=18000;
        if(p.whoAmI!=Main.myPlayer||p.dead)return;
        int type=ModContent.ProjectileType<Drifter>();
        if(p.ownedProjectileCounts[type]>0)return;
        Projectile.NewProjectile(p.GetSource_Buff(buffIndex),p.Center,Vector2.Zero,type,0,0,p.whoAmI,Index);
    }
}
public sealed class Drifter:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/FX/Seed";
    public override void SetStaticDefaults(){Main.projPet[Type]=true;}
    public override void SetDefaults(){
        Projectile.width=30;Projectile.height=30;Projectile.friendly=true;Projectile.penetrate=-1;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.timeLeft=6;
    }
    public override bool? CanDamage()=>false;
    public override void AI(){
        if((uint)Projectile.owner>=Main.maxPlayers||(uint)Projectile.ai[0]>=20){Projectile.Kill();return;}
        Player p=Main.player[Projectile.owner];int i=(int)Projectile.ai[0];
        if(!p.active||p.dead)return;
        if(p.HasBuff(Atlas.Friend(i)))Projectile.timeLeft=3;
        float a=++Projectile.localAI[0]*.042f;
        var destination=p.Center+new Vector2(-p.direction*(71+7*MathF.Sin(a)),-46+13*MathF.Cos(a*1.6f));
        if((Projectile.Center-destination).LengthSquared()>1550f*1550f)Projectile.Center=destination;
        Projectile.velocity=Vector2.Lerp(Projectile.velocity,(destination-Projectile.Center)*.122f,.133f);
        if(!Main.dedServ)Lighting.AddLight(Projectile.Center,Atlas.Data[i].Pearl.ToVector3()*.3f);
    }
    public override bool PreDraw(ref Color color) {
        int i=(int)Projectile.ai[0];if((uint)i>=20)return false;
        var tex=Ink.Art("Boss/"+Atlas.Data[i].Key);
        int row=(int)(Projectile.localAI[0]/4)%(i==18?20:16);
        var src=new Rectangle(0,row*tex.Width,tex.Width,tex.Width);
        var p=Projectile.Center-Main.screenPosition;
        Ink.Haze(Main.spriteBatch,p,Atlas.Data[i].Crest,.28f,46);
        Main.EntitySpriteDraw(tex,p,src,Color.White,Projectile.velocity.X*.012f,src.Size()*.5f,62f/tex.Width,
            Projectile.velocity.X>1f?SpriteEffects.FlipHorizontally:SpriteEffects.None);
        return false;
    }
}
