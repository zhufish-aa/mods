using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

internal static class WhaleStudio
{
    internal const string Art="Aftertides/Assets/WhaleRefrain/";
    static SoundStyle Sound(string name,float gain,int max=2)=>new("Aftertides/Sounds/WhaleRefrain/"+name){
        Volume=gain,MaxInstances=max,PitchVariance=0,SoundLimitBehavior=SoundLimitBehavior.ReplaceOldest
    };
    internal static readonly SoundStyle Cut=Sound("Cut",.33f),Splice=Sound("Splice",.36f),
        Nock=Sound("Nock",.28f),Home=Sound("Home",.25f),
        Leaf=Sound("Leaf",.30f),Fold=Sound("Fold",.33f),
        Name=Sound("Name",.31f),Lead=Sound("Lead",.33f),Bell=Sound("Bell",.18f,1);

    internal static bool Clear(Vector2 a,Vector2 b)=>PrimitiveTrail.Finite(a) && PrimitiveTrail.Finite(b) &&
        Collision.CanHitLine(a,1,1,b,1,1);
    internal static bool Near(Player p,Vector2 q,float cap)=>
        Vector2.DistanceSquared(p.MountedCenter,q)<cap*cap && Clear(p.MountedCenter,q);
    internal static void Recipe(Recipe r,int n)=>
        r.AddIngredient<WhalebinderScale>(n).AddTile(TileID.MythrilAnvil).DisableDecraft().Register();

    // Only a locally controlled cast reads the pointer. Each child carries
    // its own launch point, heading, side and range even for late observers.
    internal static Vector2 Limit(Player p,Vector2 axis,float reach)
    {
        var pos=p.MountedCenter;
        float distance=Vector2.Distance(Main.MouseWorld,pos);
        return pos+axis*Math.Clamp(float.IsFinite(distance)?distance:220,32,reach);
    }
    internal static int Cast<T>(Player p,IEntitySource src,Vector2 from,Vector2 to,int power,float kb,int side=0)
        where T : ModProjectile
    {
        var delta=to-from;
        Vector2 axis=WhaleCable.Towards(delta,new Vector2(p.direction==0?1:p.direction,0));
        if(!PrimitiveTrail.Finite(delta) || !PrimitiveTrail.Finite(axis))return Main.maxProjectiles;
        return Projectile.NewProjectile(src,from,axis,ModContent.ProjectileType<T>(),power,kb,p.whoAmI,
            0,side,Math.Clamp(delta.Length(),0,1410));
    }
}

public abstract class WhaleRefrainItem : ModItem
{
    protected static bool Reply(Player p)=>p.altFunctionUse==2;
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount=1;
        ItemID.Sets.GamepadWholeScreenUseRange[Type]=true;
        ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type]=true;
    }
    public override bool AltFunctionUse(Player p)=>true;
    public override void AddRecipes()=>WhaleStudio.Recipe(CreateRecipe(),8);
    protected void Spec<T>(DamageClass type,int damage,int time,int mana,float knock,int style,SoundStyle? sound)
        where T : ModProjectile
    {
        Item.DamageType=type;Item.damage=damage;
        Item.width=42;Item.height=44;Item.maxStack=1;Item.rare=ItemRarityID.Red;
        Item.value=Item.sellPrice(gold:8);Item.mana=mana;Item.knockBack=knock;
        Item.useStyle=style;Item.useTime=Item.useAnimation=time;
        Item.shootSpeed=14;Item.shoot=ModContent.ProjectileType<T>();
        Item.noMelee=true;Item.autoReuse=true;Item.UseSound=sound;
    }
    protected static Vector2 Ray(Player p,Vector2 v)=>WhaleCable.Towards(v,new Vector2(p.direction==0?1:p.direction,0));
}

public sealed class WhalebinderBlade : WhaleRefrainItem
{
    public override string Texture=>WhaleStudio.Art+"Blade";
    public override void SetDefaults()
    {
        Spec<WhaleEdge>(DamageClass.Melee,1004,34,0,5.3f,ItemUseStyleID.Swing,null);
        Item.noUseGraphic=true;Item.useTurn=false;
    }
    public override bool CanUseItem(Player p)=>!Reply(p) || WhaleClasp.Last(p)!=null;
    public override bool Shoot(Player p,EntitySource_ItemUse_WithAmmo src,Vector2 pos,Vector2 v,int type,int damage,float kb)
    {
        if(p.whoAmI!=Main.myPlayer)return false;
        var at=p.MountedCenter;
        if(!Reply(p))
            WhaleStudio.Cast<WhaleEdge>(p,src,at,at+Ray(p,v)*170,damage,kb);
        else if(WhaleClasp.Last(p) is Projectile knot)
        {
            int shot=WhaleStudio.Cast<WhaleEdge>(p,src,knot.Center,at,damage,kb,1);
            if((uint)shot<Main.maxProjectiles)knot.Kill();
        }
        return false;
    }
}

public sealed class WhalebinderBow : WhaleRefrainItem
{
    public override string Texture=>WhaleStudio.Art+"Bow";
    public override void SetDefaults()
    {
        Spec<WhaleArrow>(DamageClass.Ranged,386,21,0,2.6f,ItemUseStyleID.Shoot,WhaleStudio.Nock);
        Item.useAmmo=AmmoID.Arrow;Item.shootSpeed=16;
    }
    public override Vector2? HoldoutOffset()=>new Vector2(-4,0);
    public override float UseTimeMultiplier(Player p)=>Reply(p)?1.80f:1;
    public override float UseAnimationMultiplier(Player p)=>UseTimeMultiplier(p);
    public override bool Shoot(Player p,EntitySource_ItemUse_WithAmmo src,Vector2 pos,Vector2 v,int type,int damage,float kb)
    {
        if(p.whoAmI!=Main.myPlayer)return false;
        var at=p.MountedCenter;var axis=Ray(p,v);
        float dist=Math.Max(110,Vector2.Distance(at,WhaleStudio.Limit(p,axis,690)));
        // One consumed arrow is re-woven; no vanilla arrow is emitted on top.
        if(Reply(p))
            WhaleStudio.Cast<WhaleArrow>(p,src,at,at+axis*(dist+126),damage,kb,2);
        else
            for(int k=-1;k<=1;k++)
                WhaleStudio.Cast<WhaleArrow>(p,src,at,at+axis*dist,damage,kb,k);
        return false;
    }
}

public sealed class WhalebinderBook : WhaleRefrainItem
{
    public override string Texture=>WhaleStudio.Art+"Book";
    public override void SetDefaults()=>Spec<WhaleLeaf>(DamageClass.Magic,483,23,11,2.1f,
        ItemUseStyleID.HoldUp,WhaleStudio.Leaf);
    public override bool CanUseItem(Player p)
    {
        if(Reply(p)&&WhaleLeaf.Pair(p,out _,out _)==0)return false;
        if(p.whoAmI!=Main.myPlayer)return true;
        var axis=Ray(p,Main.MouseWorld-p.MountedCenter);
        return WhaleStudio.Clear(p.MountedCenter,WhaleStudio.Limit(p,axis,625));
    }
    public override bool Shoot(Player p,EntitySource_ItemUse_WithAmmo src,Vector2 pos,Vector2 v,int type,int damage,float kb)
    {
        if(p.whoAmI!=Main.myPlayer)return false;
        var axis=Ray(p,v);
        var point=WhaleStudio.Limit(p,axis,625);
        if(!WhaleStudio.Clear(p.MountedCenter,point))return false;
        int n=WhaleLeaf.Pair(p,out var older,out var newer);
        if(!Reply(p))
        {
            if(n==2)older.Kill();
            WhaleStudio.Cast<WhaleLeaf>(p,src,point,point+axis*110,damage,kb,n==0?0:1-(int)newer.ai[1]);
            return false;
        }
        // A page never copies the other one's stored damage and does not use a
        // remote player's marks. Clicked sheets are retired only on success.
        void Turn(Projectile leaf,int hand)
        {
            if(leaf==null || !WhaleStudio.Clear(leaf.Center,point))return;
            int shot=WhaleStudio.Cast<WhaleTide>(p,src,leaf.Center,point,damage,kb,hand);
            if((uint)shot<Main.maxProjectiles)leaf.Kill();
        }
        if(n==2)Turn(older,0);
        if(n>0)Turn(newer,n-1);
        return false;
    }
}

public sealed class WhalebinderHarp : WhaleRefrainItem
{
    public override string Texture=>WhaleStudio.Art+"Harp";
    public override void SetStaticDefaults()
    {
        base.SetStaticDefaults();
        ItemID.Sets.StaffMinionSlotsRequired[Type]=1;
        ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type]=false;
    }
    public override void SetDefaults()
    {
        Spec<WhaleSinger>(DamageClass.Summon,197,27,10,1.4f,ItemUseStyleID.HoldUp,null);
        Item.autoReuse=false;
        Item.buffType=ModContent.BuffType<WhaleSingerBond>();
    }
    public override bool CanUseItem(Player p)
    {
        // Player.ItemCheck_Inner frees slots *before* ModItem.Shoot. A
        // conducting stroke is not a fresh summon and must never replace a
        // singer (or a different minion) in a full choir. Route just this
        // held item through our non-pet cue for that check. Shoot consumes
        // the cue itself; it never creates a marker or a melee projectile.
        Item.shoot=ModContent.ProjectileType<WhaleSinger>();
        if(!Reply(p))return true;
        foreach(var q in Main.ActiveProjectiles)
            if(q.owner==p.whoAmI && q.ModProjectile is WhaleSinger s && s.Ready)
            {
                Item.shoot=ModContent.ProjectileType<WhaleClasp>();
                return true;
            }
        return false;
    }
    // A different mod can still veto the use after CanUseItem.
    public override void UpdateInventory(Player player)=>Item.shoot=ModContent.ProjectileType<WhaleSinger>();
    public override bool Shoot(Player p,EntitySource_ItemUse_WithAmmo src,Vector2 pos,Vector2 v,int type,int damage,float kb)
    {
        Item.shoot=ModContent.ProjectileType<WhaleSinger>();
        if(p.whoAmI!=Main.myPlayer)return false;
        var at=p.MountedCenter;
        var point=WhaleStudio.Limit(p,Ray(p,v),Reply(p)?715:335);
        if(!WhaleStudio.Clear(at,point))point=at;
        if(Reply(p))
        {
            int seat=0;
            foreach(var q in Main.ActiveProjectiles)
                if(q.owner==p.whoAmI && q.ModProjectile is WhaleSinger singer && singer.Ready)
                    singer.Conduct(point,seat++);
            if(seat>0 && !Main.dedServ)SoundEngine.PlaySound(WhaleStudio.Lead,at);
            return false;
        }
        p.AddBuff(Item.buffType,4);
        int shot=Projectile.NewProjectile(src,point,Vector2.Zero,ModContent.ProjectileType<WhaleSinger>(),damage,kb,p.whoAmI);
        if((uint)shot<Main.maxProjectiles)Main.projectile[shot].originalDamage=Item.damage;
        if(!Main.dedServ)SoundEngine.PlaySound(WhaleStudio.Name,at);
        return false;
    }
}
