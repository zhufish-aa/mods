using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
namespace Aftertides;

internal sealed record WakeSpec(string Key,int Power,int Interval,int Mana,int Duration,int Repeat,string Zh,string En)
{
    internal string Hint => Atlas.L(Zh,En);
    internal string SwimArt {get;}="Armory/"+Key+"Swim";
}

// Three crafts per node. The fourth square reads the unmodified, guaranteed boss prize.
internal static partial class WakeBook
{
    internal static string Hint(int boss,int school)
    {
        if((uint)boss>=20||(uint)school>=4)return "";
        int slot=boss*4+school;
        string main=Arts[slot]?.Hint??Atlas.Rewards[boss].Tip;
        return HasRefrain(slot)?main+"\n"+Variation(slot):main;
    }
    internal static int Cost(int boss)=>(boss%5) switch {0=>1,1 or 2=>2,3=>3,_=>4};
    internal static int Ore(int boss)=>Cost(boss)+2;
    internal static int Mat(int chapter)=>chapter switch {
        0=>ModContent.ItemType<SoundingSilk>(),1=>ModContent.ItemType<LanternGlass>(),
        2=>ModContent.ItemType<OrbitAmber>(),_=>ModContent.ItemType<SeabedInk>()
    };
    internal static DamageClass Class(int school)=>school switch {
        0=>DamageClass.Melee,1=>DamageClass.Ranged,2=>DamageClass.Magic,_=>DamageClass.Summon
    };
    internal static void Craft(Recipe recipe,int boss,bool charm=false)
    {
        int chapter=boss/5;
        int station=chapter switch {0=>TileID.Anvils,1=>TileID.MythrilAnvil,_=>TileID.LunarCraftingStation};
        recipe.AddIngredient(Mat(chapter),charm?2:Cost(boss))
            .AddIngredient(Atlas.Material(chapter),charm?5:Ore(boss)).AddTile(station)
            .AddCondition(Language.GetText("Mods.Aftertides.WakeConditions."+Atlas.Data[boss].Key),
                 ()=>Voyage.Cleared(boss)).DisableDecraft().Register();
    }
    internal static bool Valid(int slot)=>(uint)slot<80&&Arts[slot]!=null;
}

public abstract class WakeArt : ModItem
{
    public abstract int Slot {get;}
    WakeSpec Spec=>WakeBook.Arts[Slot];
    public override string Texture=>"Aftertides/Assets/"+WakeGrip.Art(Slot);
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount=1;
        ItemID.Sets.GamepadWholeScreenUseRange[Type]=true;
        if(WakeBook.HasRefrain(Slot))ItemID.Sets.ItemsThatAllowRepeatedRightClick[Type]=true;
        if(Slot%4==3) {
            ItemID.Sets.LockOnIgnoresCollision[Type]=true;
            ItemID.Sets.StaffMinionSlotsRequired[Type]=1f;
        }
    }
    public override void SetDefaults()
    {
        int node=Slot/4,school=Slot%4;
        var s=Spec;
        Item.width=40;Item.height=40;Item.maxStack=1;
        Item.value=Item.sellPrice(silver:35+node*33);
        Item.rare=node switch {
             0=>ItemRarityID.Blue,1 or 2=>ItemRarityID.Green,3=>ItemRarityID.Orange,4=>ItemRarityID.LightRed,
             5=>ItemRarityID.Pink,6 or 7=>ItemRarityID.LightPurple,8=>ItemRarityID.Lime,9=>ItemRarityID.Yellow,
             <15=>ItemRarityID.Red,_=>ItemRarityID.Purple
        };
        Item.damage=s.Power;Item.mana=s.Mana;
        Item.DamageType=WakeBook.Class(school);
        Item.knockBack=school==0?4.5f:school==3?1.25f:2.35f;
        Item.useTime=Item.useAnimation=s.Interval;
        Item.useStyle=WakeTrace.Recast(Slot)||((WakeTrace.IsRush(Slot)||WakeTrace.IsSurge(Slot)||WakeTrace.IsImpact(Slot))&&school!=0)?ItemUseStyleID.Shoot:school switch {0 or 3=>ItemUseStyleID.Swing,1=>ItemUseStyleID.Shoot,_=>ItemUseStyleID.HoldUp};
        Item.noMelee=true;Item.useTurn=school==0;Item.autoReuse=school!=3;
        Item.UseSound=Crest.Has(Slot)||Slot==78||SwellSlots.Pet(Slot)||BreakwaterSlots.Has(Slot)||FlareSlots.Has(Slot)||Slot==67||WakeTrace.IsBreaker(Slot)||WakeTrace.IsRush(Slot)||WakeTrace.IsImpact(Slot)?null:new SoundStyle("Aftertides/Sounds/Armory/"+s.Key) {
            Volume=school==3?.43f:.31f,PitchVariance=.047f,MaxInstances=2,SoundLimitBehavior=SoundLimitBehavior.ReplaceOldest
        };
        Item.shootSpeed=12f;
        Item.shoot=school==3 ? ModContent.ProjectileType<WakeFriend>() : ModContent.ProjectileType<WakeTrace>();
        if(school==3)Item.buffType=WakeBook.Pact(Slot);
    }
    // Only the selected, mid-combo icon shows the three inlaid pips, never a recipe or a chest copy.
    public override void PostDrawInInventory(SpriteBatch b,Vector2 position,Rectangle frame,Color drawColor,
        Color itemColor,Vector2 origin,float scale)
    {
        if(Main.gameMenu||!WakeBook.ThirdBeat(Slot)||!ReferenceEquals(Main.LocalPlayer.HeldItem,Item))return;
        int n=Main.LocalPlayer.GetModPlayer<WakeMusician>().Pips(Slot,out float alpha);
        if(n==0)return;
        var theme=Atlas.Data[Slot/4];
        var pixel=Ink.Art("FX/Pixel");
        float k=Main.inventoryScale;
        var centre=position+new Vector2(0,15*k);
        for(int j=0;j<3;j++){
            var at=centre+new Vector2((j-1)*8*k,0);
            float size=j==2&&n==2?6:4.5f;
            Color light=j<n?theme.Pearl:j==2&&n==2?new Color(251,190,89):theme.Depth;
            b.Draw(pixel,at,new Rectangle(0,0,1,1),new Color(10,16,35)*alpha,MathHelper.PiOver4,
                new Vector2(.5f),(size+1.9f)*k,SpriteEffects.None,0);
            b.Draw(pixel,at,new Rectangle(0,0,1,1),light*alpha,MathHelper.PiOver4,
                new Vector2(.5f),size*k,SpriteEffects.None,0);
        }
    }
    public override bool AltFunctionUse(Player player)=>WakeBook.HasRefrain(Slot);
    public override void AddRecipes(){
        WakeBook.Craft(CreateRecipe(),Slot/4);
        Heritage.Refit(CreateRecipe(),Slot/4);
    }
    public override bool Shoot(Player owner,EntitySource_ItemUse_WithAmmo src,Vector2 pos,Vector2 velocity,int type,int damage,float knockback)
    {
        if(owner.whoAmI!=Main.myPlayer)return false;
        Vector2 start=owner.MountedCenter;
        Vector2 aim=velocity.SafeNormalize(new Vector2(owner.direction,0));
        Vector2 delta=Main.MouseWorld-start;
        if(!float.IsFinite(delta.X+delta.Y))delta=aim*200;
        if(Slot%4==3) {
            float r=MathF.Min(delta.Length(),360f);
            Vector2 spawn=start+delta.SafeNormalize(aim)*r;
            if(Collision.SolidCollision(spawn-new Vector2(10),20,20)||
                !Collision.CanHitLine(start,1,1,spawn,1,1))spawn=start;
            owner.AddBuff(Item.buffType,4);
            int p=Projectile.NewProjectile(src,spawn,Vector2.Zero,type,damage,knockback,owner.whoAmI,Slot);
            if((uint)p<Main.maxProjectiles)Main.projectile[p].originalDamage=Item.damage;
            return false;
        }
        // Save the distance, not the cursor. Spectators and late frames must not read their own mouse.
        // The direction supplied by tML remains authoritative, including gamepad lock-on.
        float distance=Math.Clamp(delta.Length(),24f,Slot==20?1000f:Slot%4==2?740f:840f);
        int mode=owner.altFunctionUse==2&&WakeBook.HasRefrain(Slot)?4096:0;
        int phase=owner.GetModPlayer<WakeMusician>().Strike(Slot|mode);
        int code=(int)MathF.Round(distance)+1024*(phase%3)+mode+(phase>=3?8192:0);
        Projectile.NewProjectile(src,start,aim,type,damage,knockback,owner.whoAmI,Slot,code);
        return false;
    }
}

public abstract class WakePact : ModBuff
{
    public abstract int Slot {get;}
    public override string Texture=>Crest.Pet(Slot)||SwellSlots.Pet(Slot)||Slot==55?"Aftertides/Assets/"+WakeGrip.Art(Slot)+"Pact":"Aftertides/Assets/Armory/"+WakeBook.Arts[Slot].Key+"Pact";
    public override void SetStaticDefaults(){ Main.buffNoTimeDisplay[Type]=true;Main.buffNoSave[Type]=true; }
    public override void Update(Player player,ref int buffIndex)
    {
        foreach(var p in Main.ActiveProjectiles)
            if(p.owner==player.whoAmI&&p.ModProjectile is WakeFriend&&(int)p.ai[0]==Slot) {
                player.buffTime[buffIndex]=18000;return;
            }
        player.DelBuff(buffIndex);buffIndex--;
    }
}

public abstract class WakeCharm : ModItem
{
    public abstract int School {get;}
    public override string Texture=>"Aftertides/Assets/Armory/"+GetType().Name;
    public override void SetStaticDefaults()=>Item.ResearchUnlockCount=1;
    public override void SetDefaults()
    {
        Item.width=30;Item.height=30;Item.maxStack=1;Item.accessory=true;
        Item.value=Item.sellPrice(gold:1);Item.rare=ItemRarityID.Orange;
    }
    public override void AddRecipes()=>WakeBook.Craft(CreateRecipe(),3,true);
    public override void UpdateAccessory(Player p,bool hideVisual)
    {
        p.GetModPlayer<WakeMusician>().Badges|=1<<School;
        switch(School) {
            case 0:p.GetAttackSpeed(DamageClass.Melee)+=.05f;break;
            case 1:p.GetCritChance(DamageClass.Ranged)+=4f;break;
            case 2:p.statManaMax2+=20;break;
            case 3:p.maxMinions++;break;
        }
    }
}

public sealed class WakeMusician:ModPlayer
{
    int previous=-1,beat,grace;
    internal int Badges;
    public override void ResetEffects()=>Badges=0;
    public override void PreUpdate(){ if(grace>0)--grace; }
    public override void UpdateDead(){grace=0;previous=-1;}
    internal int Strike(int slot)
    {
        // Six phases preserve left/right alternation over the seam between two three-beat phrases.
        beat=grace>0&&previous==slot?(beat+1)%6:0;
        previous=slot;grace=90;
        return beat;
    }
    internal int Pips(int slot,out float alpha)
    {
        alpha=0;
        if(grace<=0||previous!=slot)return 0;
        int n=1+beat%3;
        alpha=Math.Clamp((grace-(n==3?67:0))/16f,0,1);
        return alpha>0?n:0;
    }
    void Accent(DamageClass kind,NPC target,ref NPC.HitModifiers mods)
    {
        if(Badges==0)return;
        float dist=Vector2.DistanceSquared(target.Center,Player.Center);
        // Hybrid attacks can benefit once, not once per inherited damage class.
        float extra=0;
        if((Badges&1)!=0&&dist<=144*144&&kind.CountsAsClass(DamageClass.Melee))extra=.12f;
        if((Badges&2)!=0&&dist>=320*320&&kind.CountsAsClass(DamageClass.Ranged))extra=.12f;
        if((Badges&4)!=0&&Player.statMana*5<=Player.statManaMax2*2&&kind.CountsAsClass(DamageClass.Magic))extra=.15f;
        if((Badges&8)!=0&&Player.HasMinionAttackTargetNPC&&Player.MinionAttackTargetNPC==target.whoAmI&&kind.CountsAsClass(DamageClass.Summon))
            extra=MathF.Max(extra,.08f);
        if(extra>0)mods.FinalDamage*=1+extra;
    }
    public override void ModifyHitNPCWithProj(Projectile proj,NPC target,ref NPC.HitModifiers modifiers)
        =>Accent(proj.DamageType,target,ref modifiers);
    public override void ModifyHitNPCWithItem(Item item,NPC target,ref NPC.HitModifiers modifiers)
        =>Accent(item.DamageType,target,ref modifiers);
}
