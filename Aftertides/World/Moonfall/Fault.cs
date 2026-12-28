using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public sealed partial class MoonClaw
{
    // Rake both sides of the coast. Each jet stays attached to its original
    // ledge. A missed probe (open pit, roof, protected wall) leaves a gap.
    void CrackShelf(){
        if(!Authority)return;
        for(int side=-1;side<=1;side+=2)for(int k=0;k<10;k++){
            float x=NPC.Center.X+side*(156+k*104);
            int tx=(int)x/16,mid=(int)NPC.Bottom.Y/16;
            if(!WorldGen.InWorld(tx,mid,32))continue;
            for(int y=mid-14;y<=mid+19;y++){
                if(!WorldGen.SolidTile(tx,y))continue;
                var foot=new Vector2(x,y*16);
                int h=0,limit=(Broken?252:176)-(k%3)*12;
                for(;h<limit;h+=4)
                    if(Collision.SolidCollision(foot-new Vector2(19,h+4),38,4))break;
                if(h<76)continue;
                // The odd columns stay dormant while the even ones strike.
                int delay=35+(k%2)*23+2*(k/2);
                Projectile.NewProjectile(NPC.GetSource_FromAI(),foot,Vector2.Zero,
                    ModContent.ProjectileType<MoonSpine>(),NPC.defDamage/2,0,Main.myPlayer,
                    -delay,h,side*(k+1));
                break;
            }
        }
    }
    void HighFan(){
        var at=NPC.Center-new Vector2(0,24);
        Pulse("Shatter","Shiver",at,-Vector2.UnitY,1.08f);
        if(!Authority)return;
        // Send the low row across the screen. The higher row discourages
        // hovering above the shell, but the two open lanes never home in.
        for(int side=-1;side<=1;side+=2)for(int k=0;k<8;k++){
            if(k==2)continue;
            float a=.13f+.186f*k;
            var v=new Vector2(side*Cos(a),-Sin(a))*17.5f;
            Projectile.NewProjectile(NPC.GetSource_FromAI(),at,v,ModContent.ProjectileType<MoonShard>(),
                NPC.defDamage/2,0,Main.myPlayer,.021f);
        }
    }
    void LockDown(Player p,int face){
        if(Abs(p.Center.X-NPC.Center.X)>900||Abs(p.velocity.X)>7&&Abs(p.Center.X-NPC.Center.X)>420)
            Prepare(p,face);
        else Begin(Move.Anchor,113,NPC.Center,face);
    }
    void Anchor(Player p,int face){
        if(Age==1)DeckSound.Play("Charge",NPC.Center,.54f);
        if(Age==27){
            for(int sign=-1;sign<=1;sign+=2)
                Foredeck.Play("Tiller",Hand(sign).Tip,-Vector2.UnitY,.74f);
            DeckSound.Play("Keel",NPC.Center,.87f);
            CrackShelf();
        }
        if(Broken&&Age==37)Pulse("Nacre","Latch",NPC.Center-new Vector2(0,24),-Vector2.UnitY,.84f);
        if(Broken&&Age==44)Rain();
        if(Broken&&Age==79)DeckSound.Play("Fall",NPC.Center,.57f);
        if(Broken&&Age==55)HighFan();
        if(Age==62||Age==85)DeckSound.Play("Salt",NPC.Center,.59f);
        if(Age>=length)Prepare(p,face);
    }
}

public sealed class MoonSpine:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Moonfall/Shard";
    int Age=>(int)Projectile.ai[0];
    float Height=>Projectile.ai[1];
    Vector2 Root=>Projectile.Center;
    bool emitted;
    public override void SetDefaults(){
        Projectile.width=Projectile.height=8;Projectile.hostile=true;Projectile.penetrate=-1;
        Projectile.ignoreWater=Projectile.netImportant=true;Projectile.tileCollide=false;
        Projectile.timeLeft=110;Projectile.aiStyle=-1;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanHitNPC(NPC npc)=>false;
    public override bool? CanDamage()=>Age is >=0 and <12&&Moonfall.Duel?null:false;
    public override bool? Colliding(Rectangle projectileHitbox,Rectangle targetHitbox){
        if(CanDamage()==false)return false;
        // Follow the 84-unit Prism mesh through its first two growing
        // frames. The point is narrower than the opaque fractured base.
        var h=Height*Min(1,.81f+Age*.095f);
        float w=Height/84;
        for(int i=0;i<4;i++){
            float width=(12-i*i*.72f)*w,centre=Root.X+(i*1.5f-1)*w;
            var section=new Rectangle((int)(centre-width),(int)(Root.Y-h*(i+1)*.25f),
                (int)(2*width),(int)Ceiling(h*.25f));
            if(section.Intersects(targetHitbox))return true;
        }
        return false;
    }
    public override void AI(){
        if(!Moonfall.Duel||Age>=24){Projectile.Kill();return;}
        Projectile.ai[0]++;
        if(Age==-16)Foredeck.Play("Nacre",Root-new Vector2(0,5),-Vector2.UnitY,.61f);
        if(Age==0)emitted=Foredeck.Play("Prism",Root,Vector2.UnitX,Height/84);
    }
    public override bool PreDraw(ref Color lightColor){
        if(Age<-35||Age>=17||Age>=0&&emitted)return false;
        var b=Main.spriteBatch;
        var at=Root-Main.screenPosition;
        var gem=Ink.Art("Moonfall/Shard");
        float t=Math.Clamp((35+Age)/35f,0,1);
        float opacity=Age<=11?1:(17-Age)/6f;
        var tint=new Color(68,224,250);
        Ink.Haze(b,at-new Vector2(0,4),tint,.48f*t*opacity,Height*.24f);
        // Three splinters push up from the break before the eruption. Also
        // retain a physical core when the client has no Effekseer renderer.
        for(int i=-1;i<=1;i++){
            float z=1-.39f*Abs(i);
            float size=Age<0?(3+12*t*t)*z:Height*Min(1,.81f+.095f*Age)*z;
            var pos=at+new Vector2(i*Height*.081f,0);
            b.Draw(gem,pos,null,Color.White*opacity,-MathHelper.PiOver2+i*.22f,
                new Vector2(2,6),new Vector2(size/29f,Height*(Age<0?.0058f:.011f)),SpriteEffects.None,0);
        }
        return false;
    }
}
