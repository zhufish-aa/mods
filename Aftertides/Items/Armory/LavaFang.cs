using System;
using Aftertides.Effects;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameInput;
using Terraria.ID;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

public sealed class LavaFang : Gift
{
    public override int Index=>4;
    public override bool AltFunctionUse(Player player)=>true;

    public override bool CanUseItem(Player player)
    {
        bool charge=player.altFunctionUse==2;
        Item.noMelee=Item.noUseGraphic=charge;
        Item.UseSound=charge?null:Soundboard.Call(Index);
        return true;
    }

    public override bool Shoot(Player owner,EntitySource_ItemUse_WithAmmo src,Vector2 at,Vector2 velocity,int type,int damage,float knockback)
    {
        if(owner.altFunctionUse==2&&owner.whoAmI==Main.myPlayer)
            Projectile.NewProjectile(src,owner.MountedCenter,velocity.SafeNormalize(Vector2.UnitX*owner.direction),
                type,damage,knockback,owner.whoAmI,Index);
        return false;
    }

    public override bool? CanMeleeAttackCollideWithNPC(Rectangle meleeAttackHitbox,Player player,NPC target)
    {
        var hand=player.GetModPlayer<BladeHand>();
        if(Item.noMelee||!hand.Live(0))return false;
        var blade=GaleSmith.Blades[0];
        var tip=hand.Grip(player)+hand.Facing(player)*(hand.Size*Vector2.Distance(blade.Socket,blade.Tip));
        float at=0;
        return Collision.CheckAABBvLineCollision(target.position,target.Size,player.MountedCenter,tip,16,ref at);
    }

    public override void OnHitNPC(Player p,NPC n,NPC.HitInfo hit,int damageDone)
    {
        base.OnHitNPC(p,n,hit,damageDone);
        n.AddBuff(BuffID.OnFire,240);
    }
}

public sealed partial class Spark
{
    // ai[1] holds the charge in ticks. ai[2] starts on release and never winds back.
    const int FullHeat=48;
    EffectInstance backdraft,kindle,slash;

    void EndFang()
    {
        backdraft?.Stop();
        kindle?.Stop();
        slash?.Stop();
    }

    void UpdateFangEffects(Player player)
    {
        var p=Projectile;
        if(Arg<6){
            // The edited charge has one flash followed by a 32-frame loop.
            if(T==1||T>=88&&(T-56)%32==0){
                backdraft?.Stop();kindle?.Stop();
                int start=T<56?T:56;
                backdraft=EffectManager.Play("Fang/Backdraft",p.Center,EffectRenderLayer.FrontProjectiles,-2,p.identity,start);
                kindle=EffectManager.Play("Fang/Kindle",p.Center,EffectRenderLayer.FrontProjectiles,-1,p.identity,start);
            }
            var scale=new Vector3(1,player.gravDir,1);
            backdraft?.SetPosition(p.Center).SetScale(scale).SetColor(new Color(255,255,255,(int)(255*(1-Arg/6)*(Glass.Quiet?.54f:1))));
            if(Arg<4){
                var focus=Vector2.Lerp(FangGrip(player),FangTip(player),.16f);
                float burst=Unit(1-Abs(T-FullHeat)/6f);
                float glow=(Glass.Quiet?.82f:1)*(1-.65f*burst*(1-Glass.Flash));
                kindle?.SetPosition(focus).SetScale(scale).SetColor(new Color(255,255,255,(int)(255*glow*(1-Arg/4))));
            }else kindle?.Stop();
        }else{backdraft?.Stop();kindle?.Stop();}
        if(Arg<1)return;
        slash??=EffectManager.Play("Fang/LavaFang",p.Center,EffectRenderLayer.FrontProjectiles,0,p.identity,(int)Arg-1)
            .AttachToProjectile(p);
        slash.SetRotation(p.velocity.ToRotation()).SetScale(new Vector3(FangScale,1));
    }
    float Heat=>Unit(Projectile.ai[1]/FullHeat);
    Vector2 FangScale=>new(.48f+.52f*Heat,
        (.62f+.38f*Heat)*Projectile.spriteDirection*Main.player[Projectile.owner].gravDir);
    float FangReach=>MathHelper.SmoothStep(72,200,Unit((Arg-2)/8))*FangScale.X;

    static Vector2 FangGrip(Player player)
    {
        var grip=player.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,player.compositeFrontArm.rotation);
        if(player.gravDir<0)grip.Y=2*player.MountedCenter.Y-grip.Y;
        return grip+new Vector2(0,player.gfxOffY);
    }

    Vector2 FangTip(Player player)
    {
        var blade=GaleSmith.Blades[0];
        float length=Vector2.Distance(blade.Socket,blade.Tip)*blade.Scale*player.GetAdjustedItemScale(player.HeldItem);
        return FangGrip(player)+Projectile.rotation.ToRotationVector2()*length;
    }

    void FangSwing(Player player)
    {
        var p=Projectile;
        if(!player.active||player.dead||player.noItems||player.CCed||player.HeldItem.ModItem is not LavaFang||Arg>=22){
            p.Kill();return;
        }
        if(Arg==0){
            if(p.owner==Main.myPlayer){
                var aim=(Main.MouseWorld-player.MountedCenter).SafeNormalize(p.velocity);
                if(!PlayerInput.Triggers.Current.MouseRight){
                    p.ai[2]=1;
                    p.netUpdate=true;
                }else if(T%6==0)p.netUpdate=true;
                p.velocity=aim;
            }
            if(Arg==0&&p.ai[1]<FullHeat){
                p.ai[1]++;
                if(p.ai[1]==FullHeat)Soundboard.Chime(player.Center,5);
            }
        }else p.ai[2]++;
        if(Arg==1&&!Main.dedServ)SoundEngine.PlaySound(Soundboard.Call(4) with {Pitch=-.25f*Heat},player.Center);

        p.timeLeft=3;
        player.itemTime=player.itemAnimation=2;
        if(Arg<=6)p.Center=player.MountedCenter;
        p.spriteDirection=p.velocity.X<0?-1:1;
        player.ChangeDir(p.spriteDirection);
        float wind=MathHelper.SmoothStep(-1.28f,-2.48f,Unit(Heat*2));
        float swing=MathHelper.SmoothStep(wind,1.03f,Unit(Arg/7));
        float angle=swing-.34f*EaseOutBack((Arg-8)/14);
        p.rotation=p.velocity.ToRotation()+angle*p.spriteDirection*player.gravDir;
        player.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,
            Atan2(Sin(p.rotation)*player.gravDir,Cos(p.rotation))-MathHelper.PiOver2);
        // TrailingMode 0 shifts this sample to slot 1 after the damage pass.
        p.oldPos[0]=FangTip(player);
        if(!Main.dedServ)UpdateFangEffects(player);
        if(!Main.dedServ)Lighting.AddLight(p.oldPos[0],GaleSmith.Blades[0].Hue.Body.ToVector3()*(.18f+.4f*Heat));
    }

    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers)
    {
        if(Id==4)modifiers.SourceDamage*=1+2*Heat;
    }

    public override bool? Colliding(Rectangle projHitbox,Rectangle targetHitbox)
    {
        if(Id!=4)return null;
        float distance=0;
        var p=Projectile;
        var scale=FangScale;
        var axis=p.velocity;
        var normal=new Vector2(-axis.Y,axis.X);
        bool Touch(Vector2 a,Vector2 b,float width)=>Collision.CheckAABBvLineCollision(
            targetHitbox.TopLeft(),targetHitbox.Size(),a,b,width,ref distance);
        var player=Main.player[p.owner];
        if(Arg<=7&&Touch(player.MountedCenter,FangTip(player),16))return true;

        // The advancing lip and both torn ends use the same ellipse and frame as the mesh.
        float start=Unit((Arg-7)/9),end=Unit((Arg-1)/6);
        float reach=FangReach,open=MathHelper.SmoothStep(0,1,Unit((Arg-1)/3));
        var prev=p.Center+axis*(reach*Sin(PI*start))-normal*(102*scale.Y*Cos(PI*start));
        for(int i=1;i<=16;i++){
            float s=i/16f,u=MathHelper.Lerp(start,end,s);
            float weight=Pow(Max(0,Sin(PI*s)),.63f)*open;
            var next=p.Center+axis*(reach*Sin(PI*u)-11*scale.X*weight)-normal*(102*scale.Y*Cos(PI*u));
            if(Touch(prev,next,(6+27*weight)*Abs(scale.Y)))return true;
            prev=next;
        }
        return false;
    }

    void DrawFang(Color light)
    {
        if(T==0)return;
        var p=Projectile;
        var player=Main.player[p.owner];
        var blade=GaleSmith.Blades[0];
        var hue=blade.Hue;
        var center=p.Center-Main.screenPosition;
        var grip=FangGrip(player)-Main.screenPosition;
        float size=player.GetAdjustedItemScale(player.HeldItem)*blade.Scale;
        var tip=FangTip(player)-Main.screenPosition;
        bool mirror=p.spriteDirection*player.gravDir<0;
        var socket=mirror?new Vector2(blade.Socket.X,64-blade.Socket.Y):blade.Socket;
        float tilt=(blade.Tip-blade.Socket).ToRotation();
        Main.spriteBatch.Draw(Ink.Art("Armory/GaleSmith"),grip,new Rectangle(0,0,64,64),
            Color.Lerp(light,Color.White,.36f+.64f*Heat),p.rotation+(mirror?tilt:-tilt),
            socket,size,mirror?SpriteEffects.FlipVertically:SpriteEffects.None,0);

        if(Arg<6){
            // First 56 frames include the one-off flash. Only the last 32 loop.
            int frame=T<56?T:56+(T-56)%32;
            float wind=(1-Arg/6)*(Glass.Quiet?.54f:1);
            if(backdraft?.IsAlive()!=true)TideFX.Prism("Backdraft",frame,center,Vector2.UnitX,new(1,player.gravDir),wind);
            if(Arg<4){
                var focus=Vector2.Lerp(grip,tip,.16f);
                float burst=Unit(1-Abs(T-FullHeat)/6f);
                float glow=(Glass.Quiet?.82f:1)*(1-.65f*burst*(1-Glass.Flash));
                if(kindle?.IsAlive()!=true)TideFX.Prism("Kindle",frame,focus,Vector2.UnitX,new(1,player.gravDir),glow*(1-Arg/4));
            }
            if(Arg==0)return;
        }
        if(slash?.IsAlive()!=true)TideFX.Prism("LavaFang",(int)Arg-1,center,p.velocity,FangScale);
        if(Arg<=8){
            int count=Math.Min(5,Math.Min(T,(int)Arg+1));
            Span<Vector2> trail=stackalloc Vector2[count];
            for(int i=0;i<count;i++)trail[i]=p.oldPos[i+1]-Main.screenPosition;
            TideFX.Ribbon(trail,32,hue,.83f*Sin(PI*Arg/8),Arg*.13f,0,Sigil.NoiseRibbon,false);
        }
        if(Glass.Quiet||Arg>10)return;
        var edge=center+p.velocity*FangReach;
        if(Arg>=4)TideFX.Spray(34171+p.identity,edge,p.velocity*(2+Heat*4),blade.Chip,hue,3,4,14,8,.15f);
        TideFX.Flash(tip,28+Heat*22,hue,(int)Arg-3,.58f);
    }
}
