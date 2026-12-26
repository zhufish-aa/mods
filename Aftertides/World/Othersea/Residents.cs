using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.Wildlife;
using static Aftertides.Wildlife.Species;
using static System.MathF;

namespace Aftertides;

// Residents share the four replicated fields and the tile collision policy
// of the original foragers. Lock is a launch vector, never a live player ID.
public abstract partial class Forager
{
    bool NativeContact=>State==Phase.Strike&&Kind switch{
        Mantis=>Age>=3,
        Boar=>Age>=4,
        Hart=>!Othersea.Bright(NPC.Center),
        Lamprey=>Age<24,
        Roller or Lynx or Kite or Prowler=>true,
        _=>false
    };
    bool Shooter=>Kind is Crab or Jelly or Drake or Weaver or Bowman or Gunner or Squid;
    public override bool ModifyCollisionData(Rectangle victimHitbox,ref int immunityCooldownSlot,
        ref MultipliableFloat damageMultiplier,ref Rectangle npcHitbox){
        // The extended sickles reach beyond the body only on the thrust.
        // Keep terrain collision and the target for incoming attacks unchanged.
        if(Kind==Mantis&&NativeContact){
            if(NPC.spriteDirection<0)npcHitbox.X-=16;
            npcHitbox.Width+=16;
        }
        return true;
    }
    void NativeAI(Player player,Vector2 delta,bool lit){
        switch(State){
            case Phase.Stalk: Approach(player,delta,lit);break;
            case Phase.Windup: PrepareMove(player,delta,lit);break;
            case Phase.Strike: CommitMove(player,lit);break;
            case Phase.Recover:
                NPC.velocity.X*=.87f;
                if(Flying)NPC.velocity.Y=Age<15&&!NPC.collideY?-2.4f:NPC.velocity.Y*.86f;
                if(Age>=Data.Rest)Begin(Phase.Stalk);
                break;
        }
        NPC.rotation=Flying&&Kind is not (Jelly or Squid)?
            Math.Clamp(NPC.velocity.Y*.032f,-.48f,.6f)*NPC.spriteDirection:0;
    }
    void Approach(Player p,Vector2 d,bool lit){
        var n=NPC;
        Face(d.X);
        float side=d.X>0?-1:1;
        float wave=Sin(Age*.063f+n.whoAmI);
        bool ready=Age>=24;
        if(Flying){
            var anchor=Kind switch{
                Jelly=>new Vector2(wave*30,-148),
                Squid=>new Vector2(side*162,-135+wave*28),
                Kite=>new Vector2(side*226,-128+wave*33),
                Koi=>new Vector2(side*(lit?88:180),-75+wave*33),
                _=>new Vector2(side*157,-39+wave*16)
            };
            FloatTo(p.Center+anchor,Kind==Jelly?6.5f:8.5f,.13f);
            ready&=Kind switch{
                Jelly=>Abs(d.X)<64&&d.Y>50&&d.Y<315,
                Koi=>lit&&d.LengthSquared()<260*260,
                Kite=>d.Y>35&&d.LengthSquared()<360*360,
                _=>d.LengthSquared()<345*345
            };
        }else{
            float range=Kind switch{
                Mantis=>103, Lynx=>212, Boar=>310, Roller=>288, Hart=>255, Prowler=>236,
                Mole or Marten=>300, Bowman=>486, _=>362
            };
            float pace=Kind switch{
                Mantis=>3.8f, Lynx or Hart or Prowler=>3.2f, Crab=>1.5f, _=>2.5f
            };
            bool close=Abs(d.X)<=range&&Abs(d.Y)<(Shooter||Scout(Kind)?180:Kind is Boar or Roller or Mantis?38:105);
            ready&=Landed&&close;
            if(Landed){
                float vx=close?0:n.direction*pace;
                if(Shooter&&Abs(d.X)<112&&Age<22)vx=-n.direction*pace;
                if(Scout(Kind))vx=lit&&close?0:!lit&&Abs(d.X)<100?-1.8f*n.direction:1.7f*n.direction;
                if(!close&&(n.collideX||d.Y< -46&&Age%28==0))n.velocity.Y=-7.8f;
                n.velocity.X=MathHelper.Lerp(n.velocity.X,vx,.32f);
            }
        }
        if(!ready||Scout(Kind)&&!lit||!Collision.CanHitLine(n.Center,1,1,p.Center,1,1))return;
        Begin(Phase.Windup);
    }
    void PrepareMove(Player p,Vector2 delta,bool lit){
        NPC.velocity.X*=.69f;
        if(Flying)NPC.velocity.Y*=.69f;
        if(Scout(Kind)&&!lit){Begin(Phase.Stalk);return;}
        if(Age<=Data.Charge-12){
            Face(delta.X);
            int side=NPC.spriteDirection;
            Lock=Kind switch{
                Boar=>new Vector2(13*side,0),
                Roller=>new Vector2(10.8f*side,0),
                Mantis=>new Vector2(Math.Clamp(delta.X/8,-12,12),0),
                Lynx=>new Vector2(Math.Clamp(delta.X/28,-9,9),-5.4f),
                Prowler=>new Vector2(Math.Clamp(delta.X/18,-14,14),-6.6f),
                Hart=>new Vector2(10.4f*side,-3.15f),
                Lamprey=>delta.SafeNormalize(Vector2.UnitX*side)*10.8f,
                Kite=>delta.SafeNormalize(Vector2.UnitY)*14,
                _=>Shooter?AimShot(delta-Muzzle):Vector2.Zero
            };
        }
        if(lit&&Kind==Hart&&Age>=16){
            NPC.velocity=new Vector2(-NPC.spriteDirection*3.8f,-4.2f);
            Begin(Phase.Recover);return;
        }
        if(Age<Data.Charge)return;
        if(!Collision.CanHitLine(NPC.Center,1,1,p.Center,1,1)){Begin(Phase.Recover);return;}
        Begin(Phase.Strike);
        if(Scout(Kind)){
            if(Kind==Marten)NPC.velocity=new Vector2(-NPC.spriteDirection*4.5f,-4.3f);
            if(Kind==Koi)NPC.velocity=new Vector2(-NPC.spriteDirection*5,-2);
        }else if(Shooter){
            Fire(p,lit);
            if(Kind==Gunner)NPC.velocity=new Vector2(-3.5f*NPC.spriteDirection,-2.2f);
            if(Kind==Squid)NPC.velocity=-Lock*.34f;
        }else{
            NPC.velocity=Lock;
            if(Kind==Mantis)NPC.velocity.X=0;
            if(Kind==Boar)NPC.velocity.X*=.32f;
            if(Kind==Lynx&&lit)NPC.velocity=new Vector2(Lock.X*1.52f,-7.6f);
            if(Kind==Prowler&&lit)NPC.velocity.X*=.55f;
        }
    }
    void CommitMove(Player p,bool lit){
        var n=NPC;
        bool end=Age>=Data.Strike;
        if(Shooter){
            if(!lit&&(Kind==Drake&&Age is 8 or 16||Kind==Bowman&&Age==12||Kind==Squid&&Age==10))
                Fire(p,false);
            n.velocity.X*=.9f;
            if(Flying)n.velocity.Y*=.88f;
        }else if(Scout(Kind)){
            if(Kind==Koi)n.velocity*=.94f;
            if(Landed)n.velocity.X*=.8f;
            end|=!lit;
        }else{
            end|=n.collideX;
            switch(Kind){
                case Boar:
                    n.velocity.X=MathHelper.Lerp(n.velocity.X,Lock.X,.21f);
                    end|=lit&&Age>=11;break;
                case Roller:
                    // Roll back once after striking a wall. The second impact
                    // uncurls it. A bright shell loses its grip immediately.
                    if(n.collideX&&!lit&&Lock.Y==0&&Age<Data.Strike-4){
                        Lock=new Vector2(-Lock.X,1);Face(Lock.X);end=false;
                    }
                    n.velocity.X=Lock.X;
                    end|=lit&&Age>=13;break;
                case Mantis:
                    n.velocity.X=Age<3?0:Lock.X;
                    if(lit&&Age>5)end=true;
                    break;
                case Lynx: case Hart:
                    end|=Age>3&&Landed||Kind==Hart&&lit;break;
                case Prowler:
                    if(Age==12)n.velocity.Y=11.2f;
                    end|=Age>12&&Landed;break;
                case Kite:
                    if(Age>=19)n.velocity.Y=MathHelper.Lerp(n.velocity.Y,-6,.23f);
                    end|=n.collideY||lit&&Age>=12;break;
                case Lamprey:
                    // The head closes once. Its retreat cannot bite again.
                    if(Age>=24)n.velocity=-Lock*.45f;
                    end|=n.collideY||lit&&Age>=8;break;
            }
        }
        if(!end)return;
        n.velocity.X*=Flying?-.16f:.22f;
        if(Flying)n.velocity.Y=-2.5f;
        Begin(Phase.Recover);
    }
    int NativeFrame(int walk){
        if(State==Phase.Windup)return 4+Math.Min(3,Age*4/Data.Charge);
        if(State==Phase.Strike)return Kind switch{
            Mantis=>Age<3?8:Age<9?9:10,
            Roller=>8+Age/2%3,
            Boar=>Age<6?8:Age>Data.Strike-7?10:8+Age/4%2,
            Lynx or Hart or Marten or Prowler=>Age<5?8:Kind==Marten&&Landed?11:NPC.velocity.Y>1||Landed?10:9,
            Kite=>Age<6?8:Age<18?9:10,
            Mole=>8+Age/5%3,
            Drake=>Age>=24?10:Age>=8&&Othersea.Bright(NPC.Center)?11:8+Age%8/3,
            Bowman=>Age==11&&!Othersea.Bright(NPC.Center)?7:Age>=12&&Othersea.Bright(NPC.Center)?11:8+Age%12/4,
            _=>8+Math.Min(2,Age*3/Data.Strike)
        };
        if(State==Phase.Recover){
            if(Kind==Hart&&!Landed)return NPC.velocity.Y<0?8:10;
            if(Kind==Roller&&Age<6)return Age<3?6:5;
            if(Kind==Lynx&&!Landed&&Age<8)return 10;
            if(Age<12)return 11;
            if(!Flying){
                if(Abs(NPC.velocity.X)>.6f)return walk;
                if(Kind==Hart)return 11;
                if(Kind==Mole)return Age<28?5:0;
                return Age<Data.Rest-12?0:4;
            }
        }
        if(!Flying&&Abs(NPC.velocity.X)<.25f)return Kind==Hart?11:0;
        return walk;
    }
}
public sealed class HazelBoar:Forager { internal override Species Kind=>Boar; }
public sealed class OrchidBlade:Forager { internal override Species Kind=>Mantis; }
public sealed class DuneRoller:Forager { internal override Species Kind=>Roller; }
public sealed class SnowLynx:Forager { internal override Species Kind=>Lynx; }
public sealed class ReefPorter:Forager { internal override Species Kind=>Crab; }
public sealed class GeodeMole:Forager { internal override Species Kind=>Mole; }
public sealed class MycelBell:Forager { internal override Species Kind=>Jelly; }
public sealed class CoalDrake:Forager { internal override Species Kind=>Drake; }
public sealed class PrismHart:Forager { internal override Species Kind=>Hart; }
public sealed class GloomLamprey:Forager { internal override Species Kind=>Lamprey; }
public sealed class VeinSpinner:Forager { internal override Species Kind=>Weaver; }
public sealed class VaultBow:Forager { internal override Species Kind=>Bowman; }
public sealed class StormFalcon:Forager { internal override Species Kind=>Kite; }
public sealed class KeyMarten:Forager { internal override Species Kind=>Marten; }
public sealed class SunProwler:Forager { internal override Species Kind=>Prowler; }
public sealed class DeckGunner:Forager { internal override Species Kind=>Gunner; }
public sealed class TrenchSquid:Forager { internal override Species Kind=>Squid; }
public sealed class PostKoi:Forager { internal override Species Kind=>Koi; }
