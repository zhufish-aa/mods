using System;
using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

public sealed partial class SandGlass
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.noMelee=true;
        Item.UseSound=null;
        Item.shoot=ModContent.ProjectileType<BelatedStroke>();
        Item.width=Item.height=48;
    }

    public override bool AltFunctionUse(Player player)=>true;
    public override bool CanUseItem(Player player)
    {
        foreach (Projectile shot in Main.ActiveProjectiles)
            if(shot.owner==player.whoAmI && shot.ModProjectile is BelatedStroke {ReservesRight:true})
                return false;
        return true;
    }

    public override bool Shoot(Player owner,EntitySource_ItemUse_WithAmmo src,Vector2 pos,
        Vector2 velocity,int type,int damage,float knockback)
    {
        if(owner.whoAmI!=Main.myPlayer)return false;
        bool alt=owner.altFunctionUse==2;
        int move=alt?3:owner.GetModPlayer<WakeMusician>().Strike(48)%3;
        Vector2 d=velocity.SafeNormalize(new Vector2(owner.direction,0));
        Projectile.NewProjectile(src,owner.MountedCenter,d,type,damage,knockback,owner.whoAmI,48,move);
        return false;
    }
}

// ai[1] low bits select lift, lunge, overhead, reserve, tap or full.
// The high bits carry the unobstructed release distance. ai[2] is the
// replicated local clock. Only the owner samples a held right button.
public sealed partial class BelatedStroke : WakeFigure
{
    readonly record struct StrokeKey(float Angle,float Radius,float Arm,float Lean,float Dip);
    const int Wind=3, Tap=4, Full=5, Ready=48, Limit=256;
    EffectInstance blade, wave;
    int seen=-1;
    int Move=>(int)Projectile.ai[1]&7;
    internal bool ReservesRight=>Move>=Wind;
    internal bool Heavy=>Move==2 || Move==Full && Frame>=11;
    internal int Phase=>Move<Wind?0:Move-Wind+1;
    internal byte DamagePhase=>(byte)(Move==Full?(Frame>=11?8:4):Move==Tap?16:1);
    internal float Reach {get; private set;}
    public override void SetStaticDefaults()=>ProjectileID.Sets.DrawScreenCheckFluff[Type]=660;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=18;
        Projectile.friendly=true;
        Projectile.DamageType=DamageClass.Melee;
        Projectile.penetrate=-1;
        Projectile.tileCollide=false;
        Projectile.ignoreWater=true;
        Projectile.timeLeft=3;
        Projectile.usesLocalNPCImmunity=true;
        Projectile.localNPCHitCooldown=-1;
    }

    static int Corridor(Vector2 at,Vector2 aim)
    {
        for(int x=8;x<=Limit;x+=4){
            Vector2 q=at+aim*x;
            if(!WorldGen.InWorld((int)q.X/16,(int)q.Y/16,3) ||
                Collision.SolidCollision(q-new Vector2(6,9),12,18) ||
                !Collision.CanHitLine(at,1,1,q,1,1))return Math.Max(10,x-9);
        }
        return Limit;
    }

    public override void AI()
    {
        var p=Projectile;
        if((uint)p.owner>=Main.maxPlayers || Slot!=48 || Move>Full){p.Kill();return;}
        var user=Main.player[p.owner];
        bool local=p.owner==Main.myPlayer;
        if(!user.active || user.dead || user.ghost || user.noItems || user.CCed || user.frozen ||
           user.stoned || user.HeldItem.ModItem is not SandGlass ||
           Move==Wind && local && (Main.gameMenu||user.mouseInterface)){p.Kill();return;}
        p.timeLeft=3;
        int t=(int)p.ai[2];
        if(Move==Wind){
            p.Center=user.MountedCenter;
            if(local)p.velocity=(Main.MouseWorld-p.Center).SafeNormalize(p.velocity);
            if(local || seen!=Wind)Reach=Corridor(p.Center,p.velocity);
            if(local && !PlayerInput.Triggers.Current.MouseRight && !user.controlUseTile){
                int release=t>=Ready?Full:Tap;
                int length=release==Full?(int)Reach:Math.Min((int)Reach,47+70*t/Ready);
                p.ai[1]=release+8*length;
                t=0;
                p.netUpdate=true;
            }else if(local && t%6==0)p.netUpdate=true;
        }
        int move=Move;
        int life=move switch {2=>25,Tap=>16,Full=>24,Wind=>int.MaxValue,_=>21};
        if(t<0||t>=life){p.Kill();return;}
        if(move!=seen || move==Wind && t>=Ready && (t-Ready)%16==0){
            blade?.Stop();blade=null;
            seen=move;
        }
        if(ReservesRight)user.itemAnimation=user.itemTime=2;
        p.ai[2]=t+1;
        Vector2 hand=user.MountedCenter;
        Prepare(t+1,hand,p.velocity);
        float aim=D.ToRotation();
        int facing=MathF.Abs(D.X)<.055f?user.direction:D.X<0?-1:1;
        float flip=facing*user.gravDir;
        var scale=new Vector2(1,flip);
        bool held=move==Wind && t>=Ready;
        int age=held?(t-Ready)%16:t;
        var (name,keys,path)=move switch {
            0=>("Drawsteel",DrawsteelKeys,DrawsteelPath),
            1=>("Passado",PassadoKeys,PassadoPath),
            2=>("Hammerfall",HammerfallKeys,HammerfallPath),
            Wind when held=>("Poise",PoiseKeys,PoisePath),
            Wind=>("Resolve",ResolveKeys,ResolvePath),
            Tap=>("Snapcut",SnapcutKeys,SnapcutPath),
            _=>("Chronocut",ChronocutKeys,ChronocutPath)
        };
        if(move>=Tap)Reach=Math.Clamp((int)p.ai[1]>>3,10,Limit);
        if(move==Full)scale.X=Reach/Limit;
        if(move==Tap)scale.X=Reach/117f;
        if(age<keys.Length){
            var k=keys[age];
            Vector2 edge=Ray(k.Angle)*scale*k.Radius;
            if(user.itemAnimation>0){
                user.ChangeDir(facing);
                user.GetModPlayer<WakeGrip>().Sample(Slot,Frame,edge.RotatedBy(aim).SafeNormalize(D),
                    MathF.Max(1,edge.Length()-14),new Vector3(aim+flip*k.Arm,k.Lean*facing,k.Dip));
            }
            ArmoryLayer(ref blade,"Swell/"+name,hand,aim,scale,age);
        }
        if(move==Full && t==10)Array.Clear(p.localNPCImmunity);
        JetTrace(path,age,hand,aim,scale,Vector2.Zero);
        if(move==2 && t>=9){
            // This edge leaves the sword. Keep its own anchor after the
            // step without granting the blade and the wave separate hits.
            if(t==9){
                p.Center=hand;
                if(local)p.netUpdate=true;
            }
            ArmoryLayer(ref wave,"Swell/Riftwave",p.Center,aim,scale,t-9);
            JetTrace(RiftwavePath,t-9,p.Center,aim,scale,Vector2.Zero);
        }
        if(t==0)ImpactAudio(move==Wind?"Drawtime":"Hilt",hand,move==Wind?.52f:.24f);
        if(move==Wind && t==Ready)ImpactAudio("Latch",hand,.41f);
        if(move==0 && t==4 || move==Tap && t==4)ImpactAudio("Flour",hand,.46f);
        if(move==1 && t==4)ImpactAudio("Impale",hand,.49f);
        if(move==2 && t==6)ImpactAudio("Felling",hand,.64f);
        if(move==2 && t==10)ImpactAudio("Scald",hand+D*117,.53f);
        if(move==Full && t==1)ImpactAudio("Severance",hand,.62f);
        if(move==Full && t==10)ImpactAudio("Snapback",hand+D*Reach*.5f,.66f);
        Finish();
    }

    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers)
    {
        float factor=Move switch {
            0=>.88f,1=>.89f,2=>1.23f,Full=>Frame>=11?2.20f:1.10f,
            Tap=>.41f+.38f*Sat((Reach-47)/70),_=>0
        };
        modifiers.SourceDamage*=factor;
        if(Move==Full)modifiers.Knockback*=Frame>=11?1.24f:.30f;
    }
    protected override bool DrawCustomVFX(Vector2 camera,float ink,bool quiet)
        =>blade?.IsAlive()==true || wave?.IsAlive()==true;

    public override void OnKill(int timeLeft)
    {
        blade?.Stop();
        wave?.Stop();
    }
}
