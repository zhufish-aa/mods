using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

internal enum Shot { Dart, Gold, Ball, Mine, Buoy, Arc }
public sealed class AbyssCast:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Whalesong/Spark";
    // For a ray, ai[0] is minus the span in pixels, ai[2] the angle.
    Shot Kind=>Projectile.ai[0]<0?Shot.Arc:(Shot)(int)Projectile.ai[0];
    int Age=>(int)Projectile.ai[1];
    bool rendered;
    public override void SetStaticDefaults()=>ProjectileID.Sets.DrawScreenCheckFluff[Type]=1620;
    public override void SetDefaults(){
        Projectile.width=Projectile.height=14;
        Projectile.ignoreWater=Projectile.hostile=true;Projectile.penetrate=-1;
        Projectile.tileCollide=false;Projectile.aiStyle=-1;Projectile.timeLeft=220;
    }
    // The cast uses a stationary origin and explicitly stored span. Velocity
    // of a real projectile is never abused to move the camera or the player.
    internal static void Fire(Entity source,Vector2 at,Vector2 velocity,Shot kind,int delay=0){
        if(!Whalesong.Host)return;
        int damage=source is NPC n?n.defDamage/2:((Projectile)source).damage;
        int id=Projectile.NewProjectile(source.GetSource_FromAI(),at,kind==Shot.Arc?Vector2.Zero:velocity,
            ModContent.ProjectileType<AbyssCast>(),damage,0,Main.myPlayer,kind==Shot.Arc?-velocity.Length():(int)kind,-delay,kind==Shot.Arc?velocity.ToRotation():0);
        if(id>=Main.maxProjectiles)return;
        if(kind==Shot.Arc){
            var proj=Main.projectile[id];
            proj.netImportant=proj.netUpdate=true;
        }
    }
    Vector2 Axis=>Projectile.ai[2].ToRotationVector2();
    Vector2 Reach=>Axis*(-Projectile.ai[0]);
    public override bool ShouldUpdatePosition()=>Kind!=Shot.Arc;
    public override bool? CanHitNPC(NPC npc)=>false;
    public override bool? CanDamage()=>Whalesong.Active&&(Kind switch{
        Shot.Arc=>Age is >=1 and <=11,
        Shot.Mine or Shot.Buoy=>false,
        _=>Age>1
    })?null:false;
    public override bool? Colliding(Rectangle box,Rectangle target){
        if(CanDamage()==false)return false;
        if(Kind!=Shot.Arc)return box.Intersects(target);
        float d=0;
        return Collision.CheckAABBvLineCollision(target.TopLeft(),target.Size(),Projectile.Center,
            Projectile.Center+Reach,22,ref d);
    }
    public override void OnHitPlayer(Player p,Player.HurtInfo hit){
        if(hit.Damage>0&&p.whoAmI==Main.myPlayer)
            Foredeck.Play("Dent",p.Center,Kind==Shot.Arc?Axis:Projectile.velocity,.55f);
    }
    public override void AI(){
        var q=Projectile;
        if(!Whalesong.Active){q.Kill();return;}
        q.ai[1]++;
        switch(Kind){
            case Shot.Arc:
                if(Age==0)rendered=LanternMoray.Flash("Voltaic",q.Center,Reach,1);
                if(Age>=19)q.Kill();
                break;
            case Shot.Mine:
            case Shot.Buoy:
                bool buoy=Kind==Shot.Buoy;
                if(Age>0)q.velocity*=.966f;
                if(Age==(buoy?36:61)){
                    if(buoy){
                        for(int i=-1;i<=1;i+=2)Fire(q,q.Center,new Vector2(i*3,-15),Shot.Dart);
                    }else for(int i=0;i<7;i++)Fire(q,q.Center,(i*Tau/7+q.rotation).ToRotationVector2()*9.6f,Shot.Gold);
                    LanternMoray.Flash("Hatch",q.Center,-Vector2.UnitY,buoy?.75f:1);
                    DeckSound.Play("Spall",q.Center,.48f);
                    q.Kill();
                }else q.rotation+=.021f;
                break;
            case Shot.Ball:
                if(Age==46){
                    LanternMoray.Flash("Hatch",q.Center,q.velocity,.84f);
                    for(int i=-2;i<=2;i++)Fire(q,q.Center,q.velocity.RotatedBy(i*.6f)*.83f,Shot.Gold);
                    DeckSound.Play("Case",q.Center,.55f);q.Kill();
                }
                break;
            default:
                if(Age>125)q.Kill();
                break;
        }
    }
    public override bool PreDraw(ref Color c){
        var b=Main.spriteBatch;
        var p=Projectile.Center-Main.screenPosition;
        var amber=new Color(255,167,47);var blue=new Color(83,208,255);
        if(Kind==Shot.Arc){
            if(Age<0){
                // Sparks approach from the distant end. An open dark
                // corridor makes the direction visible even with no flash.
                float power=Math.Clamp(1+Age/33f,0,1);
                int count=Math.Max(1,(int)(Reach.Length()/78));
                for(int i=0;i<count;i++){
                    var point=p+Reach*((i+(1-power)*.8f)/count);
                    Glass.Stroke(b,point,point+Axis*(13+power*13),blue,.34f+power*.54f,6);
                    Ink.Cross(b,point,Color.White,8+power*9,.37f+.51f*power,Axis.ToRotation());
                }
                Ink.Haze(b,p,blue,.84f,28+power*42);
            }else if(!rendered&&Age<13){
                Glass.Stroke(b,p,p+Reach,blue,.95f,34);
                Ink.Line(b,p,p+Reach,12,new Color(100,182,255));Ink.Line(b,p,p+Reach,4,Color.White);
            }
            return false;
        }
        bool egg=Kind is Shot.Mine or Shot.Buoy;
        float charge=egg?Clamp01(Age/(Kind==Shot.Buoy?36f:61f)):0;
        if(egg){
            Ink.Haze(b,p,amber,.47f+charge*.4f,32+charge*18);
            b.Draw(Ink.Art("Whalesong/Lantern"),p,null,Color.White,Sin(Age*.12f)*.21f,
                new Vector2(12,20),.65f+charge*.22f,SpriteEffects.None,0);
            if(charge>.58f)Ink.Cross(b,p,Color.White,charge*31,charge*.89f,0);
        }else{
            var v=Projectile.velocity;
            var tint=Kind==Shot.Dart?blue:amber;
            float size=Kind==Shot.Ball?1.28f:.93f;
            Glass.Stroke(b,p,p-v*2.8f,tint,.87f,10*size);
            Ink.Haze(b,p,tint,.59f*Glass.Flash,21*size);
            var map=Ink.Art(Kind==Shot.Dart?"Moonfall/Shard":"Whalesong/Spark");
            b.Draw(map,p,null,Color.White,v.ToRotation()-(Kind==Shot.Dart?0:1.57f),
                map.Size()*.5f,new Vector2(size*16/map.Width,size*14/map.Height),SpriteEffects.None,0);
        }
        return false;
    }
    static float Clamp01(float f)=>Math.Clamp(f,0,1);
}
