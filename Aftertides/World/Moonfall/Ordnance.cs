using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

// The two stationary casts use their own local mesh axes. Travel and hit
// times are in game ticks. An absent renderer must never hide damage.
public abstract class LunarCast:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Moonfall/Shard";
    protected bool rendered;
    public override void SetStaticDefaults()=>ProjectileID.Sets.DrawScreenCheckFluff[Type]=1300;
    public override void SetDefaults(){
        Projectile.width=Projectile.height=12;
        Projectile.hostile=Projectile.netImportant=Projectile.ignoreWater=true;
        Projectile.tileCollide=false;Projectile.penetrate=-1;
        Projectile.aiStyle=-1;Projectile.timeLeft=130;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanHitNPC(NPC npc)=>false;
    protected abstract bool Live{get;}
    protected abstract Vector2 Extent{get;}
    protected abstract float Width{get;}
    public override bool? CanDamage()=>Moonfall.Duel&&Live?null:false;
    public override bool? Colliding(Rectangle box,Rectangle victim){
        if(CanDamage()==false)return false;
        float d=0;
        return Collision.CheckAABBvLineCollision(victim.TopLeft(),victim.Size(),Projectile.Center,
            Projectile.Center+Extent,Width,ref d);
    }
    protected void Fallback(Vector2 root,float opacity){
        if(rendered||opacity<=0)return;
        var b=Main.spriteBatch;
        var v=Extent;
        var edge=new Color(49,188,230);
        Glass.Stroke(b,root,root+v,edge,opacity*.84f,Width*1.32f);
        Glass.Stroke(b,root,root+v,Color.White,opacity,Width*.56f);
    }
}
public sealed class ClawJet:LunarCast
{
    float Reach=>Projectile.ai[0];
    int Frame=>(int)Projectile.ai[1]-1;
    protected override bool Live=>Frame is >=1 and <=16;
    protected override Vector2 Extent=>new(Reach*Min(1,(Frame+1)*.20f),0);
    protected override float Width=>28;
    public override void AI(){
        Projectile.ai[1]++;
        if(!Moonfall.Duel||Frame>=24){Projectile.Kill();return;}
        if(Frame==0)rendered=MoonClaw.Fracture("Riptide",Projectile.Center,Math.Sign(Reach),Abs(Reach)/1000);
        if(Frame==5)Foredeck.Play("Spindrift",Projectile.Center+Extent,new Vector2(-Math.Sign(Reach),-.12f),.83f);
    }
    public override bool PreDraw(ref Color lightColor){
        Fallback(Projectile.Center-Main.screenPosition,Math.Clamp((22-Frame)/6f,0,1));
        return false;
    }
}

public sealed class MoonShaft:LunarCast
{
    int Frame=>(int)Projectile.ai[0];
    protected override bool Live=>Frame is >=2 and <=11;
    protected override Vector2 Extent=>new(0,-Projectile.ai[1]);
    protected override float Width=>46;
    public override void AI(){
        Projectile.ai[0]++;
        if(!Moonfall.Duel||Frame>=21){Projectile.Kill();return;}
        if(Frame==-16)Foredeck.Play("Nacre",Projectile.Center-Vector2.UnitY*9,-Vector2.UnitY,.78f);
        if(Frame==0)rendered=MoonClaw.Fracture("Skylight",Projectile.Center,1,Projectile.ai[1]/800);
        if(Frame==2){
            DeckSound.Play("Reef",Projectile.Center,.38f);
            Foredeck.Play("Tiller",Projectile.Center,-Vector2.UnitY,.78f);
        }
    }
    public override bool PreDraw(ref Color lightColor){
        var at=Projectile.Center-Main.screenPosition;
        if(Frame<0){
            if(Frame<-29)return false;
            // A pool of moving light on the actual footing. Two slivers
            // falling into it denote the exact width of the coming strike.
            var c=new Color(116,222,255);
            var b=Main.spriteBatch;
            float t=(29+Frame)/29f;
            var halo=Ink.Art("FX/Halo");
            b.Draw(halo,at-new Vector2(0,3),null,Ink.Add(c,t*.91f),0,halo.Size()*.5f,
                new Vector2(114,21)/halo.Size(),SpriteEffects.None,0);
            for(int s=-1;s<=1;s+=2){
                var tip=at+new Vector2(s*23,-9-Min(Projectile.ai[1]-26,290)*(1-t*t));
                var shard=Ink.Art("Moonfall/Shard");
                b.Draw(shard,tip,null,Color.White*(.17f+.83f*t),MathHelper.PiOver2,
                    new Vector2(24,6),new Vector2(.54f+.4f*t,.65f),SpriteEffects.None,0);
            }
        }else Fallback(at,Math.Clamp((17-Frame)/6f,0,1));
        return false;
    }
}

// A pitched chunk of moonstone rebounds once. Its second contact bursts
// into a low outward fan. The landing is determined by the actual terrain.
public sealed class SkipMine:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Moonfall/Shard";
    bool Bounced=>Projectile.ai[0]>0;
    public override void SetDefaults(){
        Projectile.width=Projectile.height=28;Projectile.hostile=Projectile.tileCollide=true;
        Projectile.ignoreWater=true;Projectile.penetrate=-1;Projectile.timeLeft=160;Projectile.aiStyle=-1;
    }
    public override bool? CanHitNPC(NPC npc)=>false;
    public override void AI(){
        if(!Moonfall.Duel){Projectile.Kill();return;}
        Projectile.velocity.Y=Min(19,Projectile.velocity.Y+.43f);
        Projectile.rotation+=Projectile.velocity.X*.014f;
    }
    public override bool OnTileCollide(Vector2 old){
        bool floor=old.Y>0&&Projectile.velocity.Y!=old.Y;
        if(!floor)return true;
        if(!Bounced){
            Projectile.ai[0]=1;
            Projectile.velocity=new Vector2(old.X*.68f,-8.8f);
            Projectile.netUpdate=true;
            Foredeck.Play("Tiller",Projectile.Bottom,-Vector2.UnitY,.71f);
            DeckSound.Play("Tack",Projectile.Bottom,.5f);
            return false;
        }
        if(Main.netMode!=NetmodeID.MultiplayerClient){
            for(int i=-1;i<=1;i++)
                Projectile.NewProjectile(Projectile.GetSource_FromAI(),Projectile.Center,
                    new Vector2(i*7.1f+old.X*.34f,-10+3*Abs(i)),ModContent.ProjectileType<MoonShard>(),
                    Projectile.damage,0,Main.myPlayer,.42f);
        }
        return true;
    }
    public override void OnKill(int timeLeft){
        if(!Moonfall.Duel)return;
        Foredeck.Play("Shatter",Projectile.Center,-Vector2.UnitY,.92f);
        DeckSound.Play("Spall",Projectile.Center,.53f);
    }
    public override bool PreDraw(ref Color lightColor){
        var b=Main.spriteBatch;
        var at=Projectile.Center-Main.screenPosition;
        var c=Bounced?new Color(255,172,62):new Color(73,195,249);
        var glass=Ink.Art("Moonfall/Shard");
        Ink.Haze(b,at,c,.57f,38);
        // Three distinct facets with a hot fracture after the bounce.
        for(int j=-1;j<=1;j++){
            float a=Projectile.rotation+j*.65f;
            var offset=new Vector2(0,j*6).RotatedBy(Projectile.rotation);
            b.Draw(glass,at+offset,null,Color.White,a,new Vector2(15,6),
                new Vector2(1.25f-.28f*Abs(j),1.24f),SpriteEffects.None,0);
        }
        if(Bounced)Ink.Cross(b,at,c,21,.91f,Projectile.rotation*.33f);
        return false;
    }
}
