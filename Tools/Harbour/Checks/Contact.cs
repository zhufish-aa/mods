// Exercise the actual Terraria contact path, including immunity and the
// CombinedHooks gate. No synthetic hit is dispatched to ModNPC.
using System;
using System.Reflection;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;

public sealed partial class Studio
{
    static readonly MethodInfo Immunity=typeof(Player).GetMethod("UpdateImmunity",All);
    static readonly MethodInfo CheckTouch=typeof(Player).GetMethod("Update_NPCCollision",All);
    // The server has no DynamicSpriteFont. Reserve the (disposable) floating
    // damage text slots for this pass. No game or combat hook is replaced.
    static void ReserveText()
    {
        for(int i=0;i<T.combatText.Length;i++)
            (T.combatText[i]??=new CombatText()).active=true;
    }
    static int Touch()
    {
        int life=sailor.statLife;
        try { CheckTouch.Invoke(sailor,null); }
        catch(TargetInvocationException e){throw e.InnerException??e;}
        return life-sailor.statLife;
    }

    static void ShotReceipts(Vector2 at)
    {
        const int who=1;
        var other=T.player[who];
        try {
            T.netMode=NetmodeID.Server;
            T.myPlayer=255;
            sailor.immune=false;sailor.Center=at;
            var observer=T.player[who]=new Player{whoAmI=who,active=true,statLife=200,name="Lookout"};
            observer.Center=at+Vector2.UnitX*250;
            (Projectile shot,int token) Launch(int offset=0) {
                var q=Projectile.NewProjectileDirect(sailor.GetSource_Misc("Server"),at-Vector2.UnitX*offset,
                    Vector2.UnitX*9,Terraria.ModLoader.ModContent.ProjectileType<HarbourShot>(),18,0,255,2,0,2);
                var buffer=new MemoryStream();
                q.ModProjectile.SendExtraAI(new BinaryWriter(buffer));
                buffer.Position=0;
                int token=new BinaryReader(buffer).ReadUInt16();
                Check(q.identity==q.whoAmI && q.owner==255 && token>0,"server shot identity");
                q.ModProjectile.AI();
                return(q,token);
            }
            void Ack(Projectile q,int receipt,int player=0) =>
                ParcelRequest(player,q.identity,receipt,action:"Impact");
            var (round,stamp)=Launch(120);
            Ack(round,stamp);
            Check(round.active,"remote shot");
            round.Center=at;
            round.ModProjectile.AI();
            Ack(round,stamp,who);
            Ack(round,stamp+1);
            ParcelRequest(0,round.identity,stamp,5,"Impact");
            Check(round.active,"token or another player");
            round.Center=at+Vector2.UnitX*80;
            for(int i=0;i<12;i++)Tick();
            Ack(round,stamp);
            Check(!round.active,"delayed valid impact");
            Ack(round,stamp);
            var (otherShot,otherStamp)=Launch();
            Ack(otherShot,stamp);
            Check(otherShot.active && stamp!=otherStamp,"stale re-use");
            for(int i=0;i<26;i++)Tick();
            Ack(otherShot,otherStamp);
            Check(otherShot.active,"expired crossing");
            Log("Server round identity, player lane, delays, stale token and expiry passed.");
        } finally { T.player[who]=other; }
    }

    static void TestContact()
    {
        int who=T.myPlayer,mode=T.netMode;
        try {
            Active(); T.myPlayer=0;
            var floor=AtSurface.ToTileCoordinates();
            for(int x=floor.X-40;x<=floor.X+40;x++)
            for(int y=floor.Y-16;y<=floor.Y+3;y++){
                T.tile[x,y].ClearEverything();
                if(y>=floor.Y)T.tile[x,y].ResetToType(TileID.Stone);
            }
            Set("Season",Key("Watch","Calm"));
            sailor.Bottom=floor.ToWorldCoordinates(8,0);
            sailor.statLife=sailor.statLifeMax=sailor.statLifeMax2=500;
            var at=sailor.Center;
            var n=Spawn<VaultClaw>(at+new Vector2(48,-1));
            n.direction=n.spriteDirection=-1;
            n.ai[2]=-1;
            n.ai[1]=90;
            int slot=0;
            Check(n.Hitbox.Intersects(sailor.Hitbox)&&!n.ModNPC.CanHitPlayer(sailor,ref slot),"contact telegraph");
            Check(Touch()==0,"warning frame hurts");
            n.ModNPC.AI();
            n.position+=n.velocity;
            Check(n.ModNPC.CanHitPlayer(sailor,ref slot),"active claw");
            sailor.immune=true;
            Check(Touch()==0,"immune overlap");
            sailor.immune=false;
            n.Center=at+new Vector2(59,-1);
            Check(Touch()==0,"narrow miss");
            n.Center=at+new Vector2(43,-1);
            int damage=Touch();
            Check(damage>0&&sailor.immune,"actual bite");
            Check(Touch()==0,"double contact on same tick");
            n.ai[1]=109;
            sailor.immune=false;
            Check(!n.ModNPC.CanHitPlayer(sailor,ref slot)&&Touch()==0,"unguarded recovery");
            Log($"Player.Update_NPCCollision: warning, immunity, miss, bite (-{damage}), duplicate and recovery passed.");
            ClearActors();
            ReserveText();
            T.netMode=NetmodeID.SinglePlayer;
            sailor.immuneTime=sailor.immuneAlpha=0;sailor.immune=false;
            Array.Clear(sailor.hurtCooldowns);
            sailor.Center=at;
            sailor.velocity=Vector2.Zero;
            var shot=Projectile.NewProjectileDirect(sailor.GetSource_Misc("Contact"), at-new Vector2(38,0),
                new Vector2(9.8f,0),Terraria.ModLoader.ModContent.ProjectileType<HarbourShot>(),18,0,T.myPlayer,2,0,2);
            int old=sailor.statLife;
            int loss=0;
            for(int i=0;i<6 && shot.active;i++) {
                Immunity.Invoke(sailor,null);
                int prev=sailor.statLife;
                shot.Update(shot.whoAmI);
                Log($"Shell step {i}: x={shot.Center.X-at.X:F1} overlap={shot.Hitbox.Intersects(sailor.Hitbox)}, hurt={prev-sailor.statLife} immune={sailor.immune} life={shot.timeLeft}.");
                if(sailor.statLife<prev)loss++;
            }
            Log($"Projectile.Update: {loss} hits, {old-sailor.statLife} damage. Active={shot.active}, penetrate={shot.penetrate}.");
            Check(loss==1 && sailor.statLife<old && !shot.active,"one hostile round ends at impact");
            ShotReceipts(at);
        } finally {
            T.myPlayer=who;T.netMode=mode;
            ClearActors();
        }
    }
}
