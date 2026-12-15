using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

internal enum Backwash : byte { Keeper, Common, Rare, Dart, Ball, Boulder, Jet, Thorn, Lava }

internal readonly record struct Bruise(Backwash Source,int Coat,int Owner,Vector2 At,Vector2 Out,
    float Size,bool Fatal,uint Born)
{
    internal bool Victim=>Owner<0;
    internal int Life=>Fatal?25:Source is Backwash.Rare or Backwash.Boulder or Backwash.Lava?20:16;
}

// Impact information can survive the final NPC or projectile update. This small
// client-side ring contains no Entity references and has no network component.
public sealed class Breakwater:ModSystem
{
    static readonly Bruise[] pool=new Bruise[32];
    static int cursor;

    static void Record(Bruise hit)
    {
        if(Main.dedServ||Main.gameMenu||!PrimitiveTrail.Finite(hit.Out)||!PrimitiveTrail.Finite(hit.At)||
           !TideFX.InRange(hit.At-Main.screenPosition,120)||Atlas.Busy())return;
        for(int i=0;i<pool.Length;i++){
            ref var old=ref pool[i];
            if(old.Size<=0||old.Owner!=hit.Owner)continue;
            uint gap=unchecked(hit.Born-old.Born);
            if(gap>=old.Life)continue;
            // Projectile swarms and PvE piercing chains can strike one flank
            // many times per tick. Never stack their flashes over the body.
            if(gap<5&&(!hit.Fatal||old.Fatal))return;
            if(hit.Fatal&&old.Fatal)return;
            if(hit.Fatal||gap<8)old=default;
        }
        pool[cursor]=hit;
        cursor=(cursor+1)%pool.Length;
    }

    internal static void Chip(NPC npc,int coat,NPC.HitInfo hit)
    {
        bool fatal=npc.life<=0;
        Vector2 outward=hit.HitDirection==0?-Vector2.UnitY:
            new Vector2(-Math.Sign(hit.HitDirection),-.23f).SafeNormalize(-Vector2.UnitY);
        Vector2 p=fatal?npc.Center:npc.Center+outward*(npc.width*.43f);
        Record(new(Backwash.Keeper,coat,npc.whoAmI,p,outward,
            fatal?1.16f:hit.Crit?.81f:.61f,fatal,Main.GameUpdateCount));
    }

    internal static void Hurt(Player player,Backwash kind,Vector2 from,Player.HurtInfo hit,int coat=-1)
    {
        // HurtInfo carries a source, not a pixel-perfect intersection. Keep
        // feedback at the actual player's nearest flank instead of screen centre.
        Vector2 fallback=hit.HitDirection==0?-Vector2.UnitY:new Vector2(-Math.Sign(hit.HitDirection),0);
        Vector2 n=(from-player.Center).SafeNormalize(fallback);
        float extent=.5f/Max(Abs(n.X)/Max(1,player.width),Abs(n.Y)/Max(1,player.height));
        float size=.79f+.24f*Min(1f,hit.Damage/(float)Max(1,player.statLifeMax2)*4);
        Record(new(kind,coat,-1,player.Center+n*extent,n,size,false,Main.GameUpdateCount));
    }

    public override void PostDrawTiles()
    {
        if(Main.gameMenu||Main.dedServ)return;
        bool? allow=null;
        bool started=false;
        for(int i=0;i<pool.Length;i++){
            ref Bruise b=ref pool[i];
            if(b.Size<=0)continue;
            if(!started){
                if(Atlas.Busy()){Clear();return;}
                started=true;
            }
            uint age=unchecked(Main.GameUpdateCount-b.Born);
            if(age>=b.Life||b.Source!=Backwash.Keeper&&!(allow??=EncounterOptics.ClearWater())){
                b=default;continue;
            }
            var p=b.At-Main.screenPosition;
            if(TideFX.InRange(p,130))ImpactInk.Show(b,p,(int)age,0x44ae0000+(i<<3));
        }
    }

    static void Clear(){Array.Clear(pool);cursor=0;}
    public override void OnWorldUnload()=>Clear();
    public override void Unload()=>Clear();
}

// Only a confirmed local wound may reach the optional native branch. This hook
// does not intercept damage, guess about an attacker from velocity, or override
// vanilla / equipment / boss hit effects.
public sealed class NearshoreEar:ModPlayer
{
    public override void OnHurt(Player.HurtInfo hit)
    {
        if(Main.dedServ||Main.gameMenu||Player.whoAmI!=Main.myPlayer||Player!=Main.LocalPlayer||
           !Player.active||hit.PvP||hit.Cancelled||hit.Damage<=0)return;
        var src=hit.DamageSource;
        if(src==null||src.SourceItem!=null&&!src.SourceItem.IsAir)return;

        int id=src.SourceNPCIndex;
        if((uint)id<Main.maxNPCs){
            NPC n=Main.npc[id];
            if(n==null||!n.active||n.friendly||n.townNPC||n.damage<=0||src.SourcePlayerIndex>=0)return;
            if(n.ModNPC is UndertowShade keeper){
                int slot=hit.CooldownCounter;
                if(keeper.CanHitPlayer(Player,ref slot))
                    Breakwater.Hurt(Player,Backwash.Keeper,n.Center,hit,keeper.Coat);
                return;
            }
            if(n.ModNPC!=null||(uint)n.type>=NPCID.Count||n.boss||!EncounterOptics.ClearWater())return;
            Breakwater.Hurt(Player,n.rarity>0?Backwash.Rare:Backwash.Common,n.Center,hit);
            return;
        }

        if(!EncounterOptics.ClearWater())return;
        int which=src.SourceProjectileLocalIndex;
        if((uint)which<Main.maxProjectiles){
            var shot=Main.projectile[which];
            if(shot!=null&&shot.active&&shot.type==src.SourceProjectileType&&
               TrapTrace.Recognize(shot,out var type))
                Breakwater.Hurt(Player,type,TrapTrace.Incoming(shot),hit);
            return;
        }
        if(src.SourcePlayerIndex>=0||src.SourceProjectileType>0||which!=-1||id!=-1)return;
        // Player.Update sets lavaWet *after* Hurt. The collision at the actual
        // tick is authoritative, not a possibly stale flag or burning debuff.
        if(src.SourceOtherIndex==2&&Collision.LavaCollision(Player.position,Player.width,Player.height)){
            Breakwater.Hurt(Player,Backwash.Lava,Player.Bottom+Vector2.UnitY,hit);
        }else if(src.SourceOtherIndex==3){
            int height=Player.height-(Player.mount.Active&&Player.mount.Cart?16:0);
            var tile=Collision.HurtTiles(Player.position,Player.width,height,Player);
            if((uint)tile.type>=TileID.Count||TileID.Sets.TouchDamageImmediate[tile.type]<=0)return;
            Breakwater.Hurt(Player,Backwash.Thorn,new Vector2(tile.x*16+8,tile.y*16+8),hit);
        }
    }
}
