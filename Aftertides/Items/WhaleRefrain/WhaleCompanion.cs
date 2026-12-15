using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.VFXEasing;
using static System.MathF;

namespace Aftertides;

public sealed class WhalebinderCompanion : ModItem
{
    public override string Texture=>WhaleStudio.Art+"Companion";
    public override void SetStaticDefaults()=>Item.ResearchUnlockCount=1;
    public override void SetDefaults()
    {
        Item.DefaultToVanitypet(ModContent.ProjectileType<LittleKnot>(),ModContent.BuffType<LittleKnotBond>());
        Item.width=36;Item.height=38;Item.rare=ItemRarityID.Red;Item.value=Item.sellPrice(gold:2);
        Item.UseSound=WhaleStudio.Bell;
    }
    public override bool? UseItem(Player p)
    {
        if(p.whoAmI==Main.myPlayer)p.AddBuff(Item.buffType,3600);
        return true;
    }
    public override bool Shoot(Player p,EntitySource_ItemUse_WithAmmo src,Vector2 pos,Vector2 v,int type,int damage,float kb)=>false;
    public override void AddRecipes()=>WhaleStudio.Recipe(CreateRecipe(),4);
}

public sealed class LittleKnotBond : ModBuff
{
    public override string Texture=>WhaleStudio.Art+"BellBond";
    public override void SetStaticDefaults(){Main.vanityPet[Type]=true;Main.buffNoTimeDisplay[Type]=true;}
    public override void Update(Player p,ref int idx)
    {
        p.buffTime[idx]=18000;
        if(p.whoAmI!=Main.myPlayer || !p.active || p.dead)return;
        int type=ModContent.ProjectileType<LittleKnot>();
        if(p.ownedProjectileCounts[type]>0)return;
        foreach(var q in Main.ActiveProjectiles)if(q.type==type && q.owner==p.whoAmI)return;
        Projectile.NewProjectile(p.GetSource_Buff(idx),p.Center,Vector2.Zero,type,0,0,p.whoAmI);
    }
}

// The bell, fan and lower tail have different phases on the authored
// 12-frame sheet. A real release, not a proximity timer, triggers a bow.
public sealed class LittleKnot : ModProjectile
{
    public override string Texture=>WhaleStudio.Art+"LittleKnot";
    public override void SetStaticDefaults(){Main.projPet[Type]=true;Main.projFrames[Type]=12;}
    public override void SetDefaults()
    {
        Projectile.width=32;Projectile.height=30;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;
        Projectile.friendly=true;Projectile.penetrate=-1;Projectile.timeLeft=6;
        Projectile.netImportant=true;
    }
    public override bool? CanDamage()=>false;
    public override bool? CanCutTiles()=>false;
    int refrain,last,rest,seat;
    bool bow;
    public override void AI()
    {
        var q=Projectile;
        if((uint)q.owner>=Main.maxPlayers){q.Kill();return;}
        var p=Main.player[q.owner];
        if(!p.active || p.dead || !p.HasBuff(ModContent.BuffType<LittleKnotBond>()))return;
        q.timeLeft=3;
        if(++q.ai[0]>216000)q.ai[0]=0;
        float time=q.ai[0]/60f;
        bool quiet=p.velocity.LengthSquared()<.22f && !p.mount.Active && !p.sleeping.isSleeping;
        rest=quiet?Math.Min(rest+1,300):0;
        if(refrain>0)refrain--;
        int heard=0;
        if(NPC.AnyNPCs(ModContent.NPCType<Whalebinder>()))
        {
            foreach(var n in Main.ActiveNPCs)
                if(n.ModNPC is Whalebinder boss && Vector2.DistanceSquared(n.Center,p.Center)<1800*1800)
                {
                    heard=boss.EscapeCount+boss.CutCount;
                    if(heard>last && boss.ActionTick<14 && boss.ActionName is "Freed" or "Broken")
                    {refrain=59;seat=p.direction;}
                    break;
                }
        }
        last=heard;bow=refrain>0;
        float count=1-refrain/59f;
        float perch=bow?0:EaseInOutQuint((rest-89)/46f);
        float wave=Sin(time*4.2f);
        var follow=new Vector2(-p.direction*(67+16*Sin(time*2.41f)),(-47+11*wave)*p.gravDir);
        var shoulder=new Vector2(-p.direction*31,-16*p.gravDir+p.gfxOffY);
        var off=Vector2.Lerp(follow,shoulder,perch);
        if(bow)
        {
            float phase=Tau*(count-.31f*Sin(Tau*count)/Tau);
            off=new Vector2(-seat*(62*Cos(phase)+13*Sin(2*phase)),(-52-35*Sin(phase))*p.gravDir);
        }
        var to=p.Center+off;
        var d=to-q.Center;
        if(d.LengthSquared()>1500*1500)
        {
            q.Center=to;q.velocity=Vector2.Zero;
            if(q.owner==Main.myPlayer)q.netUpdate=true;
        }
        else
        {
            var want=WhaleCable.Towards(d,Vector2.Zero)*Min(24,d.Length()*(bow?.29f:.17f));
            q.velocity=Vector2.Lerp(q.velocity,want,bow?.41f:.22f+.17f*perch);
        }
        q.spriteDirection=perch>.51f||Abs(q.velocity.X)<1.7f?p.direction:Math.Sign(q.velocity.X);
        q.rotation=Math.Clamp(q.velocity.Y*q.spriteDirection*.022f,-.44f,.44f)+
            (bow?seat*Tau*EaseInOutQuint(count):.045f*wave);
        q.frameCounter++;
        if(q.frameCounter>=(bow?3:perch>.7f?8:5)){q.frameCounter=0;q.frame=(q.frame+1)%12;}
        q.scale=.86f-.15f*perch+(bow?.11f*Sin(PI*count):0);
    }
    public override bool PreDraw(ref Color color){Paint(Main.spriteBatch,Main.screenPosition);return false;}
    public void Paint(SpriteBatch batch,Vector2 camera)
    {
        var q=Projectile;
        var at=q.Center-camera;
        float t=q.ai[0]/60f;
        var art=Ink.Art("WhaleRefrain/LittleKnot");
        var flip=q.spriteDirection<0?SpriteEffects.FlipHorizontally:SpriteEffects.None;
        var src=new Rectangle(0,64*q.frame,64,64);
        batch.Draw(art,at,src,Color.White,q.rotation,new Vector2(32),q.scale,flip,0);
        if(!bow || Glass.Quiet)return;
        var bell=at+Vector2.Transform(new Vector2(-19*q.spriteDirection,8)*q.scale,Matrix.CreateRotationZ(q.rotation));
        TideFX.Stamp(Sigil.SharpSpark,bell,new(15,8),q.rotation,WhalePaint.Gold,
            .43f+.22f*Cos(t*13),t*.37f);
    }
}
