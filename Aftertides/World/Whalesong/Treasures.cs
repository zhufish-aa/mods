using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Terraria.ModLoader.ModContent;

namespace Aftertides;

public sealed class WhaleHorn : ModItem
{
    public override string Texture=>"Aftertides/Assets/Whalesong/Horn";
    public override void SetDefaults(){
        Item.width=48;Item.height=22;Item.rare=ItemRarityID.Red;
        Item.useTime=Item.useAnimation=39;Item.useStyle=ItemUseStyleID.HoldUp;
    }
    public override void AddRecipes()=>CreateRecipe().AddIngredient(ItemID.Bone,15)
        .AddIngredient(ItemID.SoulofFlight,3).AddTile(TileID.MythrilAnvil).Register();
    public override bool CanUseItem(Player player)=>Whalesong.CanCall(player);
    public override bool? UseItem(Player player){
        if(!Main.dedServ&&player.whoAmI==Main.myPlayer)Whalesong.Request(player);
        return true;
    }
}
public sealed class RibHeart : ModItem
{
    public override string Texture=>"Aftertides/Assets/Whalesong/Heart";
    public override void SetDefaults(){
        Item.width=26;Item.height=36;Item.rare=ItemRarityID.Red;
        Item.value=Item.sellPrice(gold:6);Item.accessory=true;
    }
    public override void UpdateAccessory(Player p,bool hideVisual){
        p.statLifeMax2+=60;p.gills=true;
        if(p.wet||Whalesong.Active&&Whalesong.Lit(p.Center))p.GetDamage(DamageClass.Generic)+=.12f;
    }
}
public sealed class LanternRoe : ModItem
{
    public override string Texture=>"Aftertides/Assets/Whalesong/Lantern";
    public override void SetDefaults(){
        Item.DefaultToVanitypet(ProjectileType<LanternFry>(),BuffType<FryLight>());
        Item.rare=ItemRarityID.Red;Item.value=Item.sellPrice(gold:3);
    }
    public override bool Shoot(Player p,Terraria.DataStructures.EntitySource_ItemUse_WithAmmo source,
        Vector2 at,Vector2 velocity,int type,int damage,float knockback){
        p.AddBuff(Item.buffType,2);return false;
    }
}
public sealed class FryKeeper : ModPlayer
{
    internal bool shining;
    public override void ResetEffects()=>shining=false;
}
public sealed class FryLight : ModBuff
{
    public override string Texture=>"Aftertides/Assets/Whalesong/Fry";
    public override void SetStaticDefaults()=>Main.buffNoTimeDisplay[Type]=Main.lightPet[Type]=true;
    public override void Update(Player player,ref int buffIndex)=>
        player.BuffHandle_SpawnPetIfNeededAndSetTime(buffIndex,ref player.GetModPlayer<FryKeeper>().shining,
            ProjectileType<LanternFry>(),18000);
}
public sealed class LanternFry : ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Whalesong/Fry";
    public override void SetStaticDefaults()=>Main.projPet[Type]=ProjectileID.Sets.LightPet[Type]=true;
    public override void SetDefaults(){
        Projectile.width=30;Projectile.height=22;Projectile.ignoreWater=true;
        Projectile.tileCollide=false;Projectile.aiStyle=-1;Projectile.penetrate=-1;Projectile.timeLeft=60;
    }
    public override bool? CanDamage()=>false;
    public override Color? GetAlpha(Color c)=>Color.White;
    public override void AI(){
        var q=Projectile;
        if((uint)q.owner>=Main.maxPlayers){q.Kill();return;}
        var p=Main.player[q.owner];
        if(!p.active||p.dead||!p.GetModPlayer<FryKeeper>().shining)return;
        q.timeLeft=2;
        float sway=MathF.Sin(++q.localAI[0]*.106f);
        var goal=p.Center+new Vector2(54*p.direction,(-54+sway*10)*p.gravDir)+p.velocity*5;
        if((goal-q.Center).LengthSquared()>1150*1150){q.Center=goal;q.netUpdate=true;}
        q.velocity=Vector2.Lerp(q.velocity,(goal-q.Center)*.116f,.165f);
        q.rotation=sway*.12f-Math.Clamp(q.velocity.Y*.024f,-.36f,.36f)*q.spriteDirection;
        q.spriteDirection=(q.velocity.X>1||q.velocity.X>=-1&&p.direction>0)?-1:1;
        Lighting.AddLight(q.Center,new Vector3(1.19f,.89f,.56f)*(1+sway*.08f));
    }
}
