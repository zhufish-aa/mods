using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace Aftertides;

// Physical, single-hit ammunition. Remove shots on the first
// solid tile, on entering a shelter, or when a boss takes over the encounter.
public abstract class WildShot : ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Othersea/"+Name;
    public override void SetDefaults(){
        Projectile.width=Projectile.height=this switch{DeckShot=>16,SporePod or ReefPearl or SilkPod=>14,_=>12};
        Projectile.hostile=Projectile.tileCollide=Projectile.ignoreWater=true;
        Projectile.penetrate=1;Projectile.aiStyle=-1;Projectile.timeLeft=100;
    }
    internal bool FromSurge=>Projectile.ai[2]==1;
    public override bool CanHitPlayer(Player p)=>Othersea.Active&&!Atlas.Busy()&&
        (FromSurge?Moonfall.Running:!Wildlife.Refuge(p.Center)&&!Wildlife.Refuge(Projectile.Center))&&
        Collision.CanHitLine(Projectile.Center,1,1,p.Center,1,1);
    public override bool? CanHitNPC(NPC npc)=>false;
    public override void AI(){
        if(!Othersea.Active||Atlas.Busy()||(FromSurge?!Moonfall.Running:Wildlife.Refuge(Projectile.Center))){Projectile.Kill();return;}
        if(this is SporePod){
            Projectile.velocity.Y+=SporePod.Gravity;
            Projectile.rotation+=.09f;
        }else{
            Projectile.velocity.Y+=GravityFor(Projectile.ModProjectile);
            Projectile.rotation=this switch{
                ReefPearl or DeckShot or SilkPod=>Projectile.rotation+.12f,
                SquidInk=>Projectile.velocity.ToRotation()-MathHelper.PiOver2,
                _=>Projectile.velocity.ToRotation()
            };
        }
    }
    internal static float GravityFor(ModProjectile shot)=>shot switch{
        ReefPearl=>.22f, DeckShot=>.24f, SquidInk=>.12f, SporePod=>SporePod.Gravity,_=>0
    };
    public override bool PreDraw(ref Color lightColor){
        var art=Ink.Art("Othersea/"+Name);
        Main.spriteBatch.Draw(art,Projectile.Center-Main.screenPosition,null,Color.White,Projectile.rotation,
            art.Size()*.5f,1,SpriteEffects.None,0);
        return false;
    }
}
public sealed class SporePod : WildShot { internal const float Gravity=.245f; }
public sealed class KilnShard : WildShot { }
public sealed class ReefPearl : WildShot { }
public sealed class LavaSeed : WildShot { }
public sealed class SilkPod : WildShot { }
public sealed class CryptBolt : WildShot { }
public sealed class DeckShot : WildShot { }
public sealed class SquidInk : WildShot { }
