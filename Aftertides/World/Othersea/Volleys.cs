using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Wildlife.Species;
using static System.MathF;

namespace Aftertides;

public abstract partial class Forager
{
    // Measured on the release cels at 1x. Local X is mirrored once with
    // the animal, and the eight-pixel tail offset is included for the drake.
    Vector2 Muzzle{
        get{
            Vector2 socket=Kind switch{
                Crab=>new Vector2(23,-16), Drake=>new Vector2(21,-22),
                Weaver=>new Vector2(11,-11), Bowman=>new Vector2(30,-13),
                Gunner=>new Vector2(29,-28), Squid=>new Vector2(0,11),
                _=>new Vector2(0,9)
            };
            socket.X*=NPC.spriteDirection;
            return socket;
        }
    }
    int Ammo=>Kind switch{
        Crab=>ModContent.ProjectileType<ReefPearl>(), Drake=>ModContent.ProjectileType<LavaSeed>(),
        Weaver=>ModContent.ProjectileType<SilkPod>(), Bowman=>ModContent.ProjectileType<CryptBolt>(),
        Gunner=>ModContent.ProjectileType<DeckShot>(), Squid=>ModContent.ProjectileType<SquidInk>(),
        _=>ModContent.ProjectileType<SporePod>()
    };
    Vector2 AimShot(Vector2 d){
        float ticks=Kind switch{
            Crab=>38, Gunner=>44, Squid=>30, Jelly=>25,
            _=>Max(1,d.Length()/(Kind==Bowman?11.5f:Kind==Drake?8.5f:7.3f))
        };
        float gravity=WildShot.GravityFor(ProjectileLoader.GetProjectile(Ammo));
        // Gravity is applied before the first step.
        return d/ticks-new Vector2(0,gravity*(ticks+1)*.5f);
    }
    void Fire(Player target,bool lit){
        if(Main.netMode==NetmodeID.MultiplayerClient||!target.active||target.dead||
            RefugeForShot(target))return;
        var start=NPC.Center+Muzzle;
        if(Collision.SolidCollision(start-new Vector2(8),16,16)||
            !Collision.CanHitLine(NPC.Center,1,1,start,1,1)||
            !Collision.CanHitLine(start,1,1,target.Center,1,1))return;
        void Send(Vector2 velocity)=>Projectile.NewProjectile(NPC.GetSource_FromAI(),start,velocity,
            Ammo,NPC.defDamage/2,0,Main.myPlayer);
        switch(Kind){
            case Jelly:
                // The two side spores leave a safe lane beneath a lit bell.
                Send(Lock-new Vector2(2.7f,0));Send(Lock+new Vector2(2.7f,0));
                if(!lit)Send(Lock);
                break;
            case Weaver:
                if(!lit){Send(Lock.RotatedBy(.18f));Send(Lock.RotatedBy(-.18f));}
                Send(Lock);
                break;
            case Drake:
                Send(Lock.RotatedBy(Age==0?0:Age==8?.18f:-.18f));break;
            case Squid:
                if(Age==0)Send(Lock);
                else {Send(Lock-new Vector2(1.8f,0));Send(Lock+new Vector2(1.8f,0));}
                break;
            case Crab: case Gunner:
                // Lamplight spoils the horizontal lead but leaves gravity intact.
                Send(lit?new Vector2(Lock.X*.58f,Lock.Y):Lock);break;
            default: Send(Lock);break;
        }
    }
    static bool RefugeForShot(Player target)=>Wildlife.Refuge(target.Center)||Atlas.Busy();
}
