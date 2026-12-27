using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
namespace Aftertides;

// A minion is its own actor; its trails and its attacks share one projectile and one slot.
// There are no secondary projectiles multiplying with player count. ai[1] stores focus NPC + 1;
// only the owner chooses or changes it. ai[2] is the animation clock, reset on a new target.
public sealed partial class WakeFriend : WakeFigure
{
    float angle;
    bool flip;
    public override void SetStaticDefaults()
    {
        Main.projPet[Type]=true;
        ProjectileID.Sets.MinionTargettingFeature[Type]=true;
        ProjectileID.Sets.MinionSacrificable[Type]=true;
        ProjectileID.Sets.CultistIsResistantTo[Type]=true;
        ProjectileID.Sets.DrawScreenCheckFluff[Type]=680;
    }
    public override void SetDefaults()
    {
        Projectile.width=30;Projectile.height=30;Projectile.penetrate=-1;
        Projectile.minion=true;Projectile.minionSlots=1;Projectile.netImportant=true;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.friendly=true;
        Projectile.DamageType=DamageClass.Summon;Projectile.timeLeft=18000;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=-1;
    }
    public override bool MinionContactDamage()=>concert?.Claimed==true?concert.Hot:HasInk;
    void Follow(Vector2 destination,float speed,float response=.33f)
    {
        var delta=destination-Projectile.Center;
        var move=delta.SafeNormalize(Vector2.Zero)*Min(speed,delta.Length()*.49f);
        Projectile.velocity=Vector2.Lerp(Projectile.velocity,move,response);
        Projectile.Center+=Projectile.velocity;
        angle=Math.Clamp(Projectile.velocity.X*.015f,-.33f,.33f);
    }
    public override void AI()
    {
        if(!ValidFigure||Slot%4!=3||(uint)Projectile.owner>=Main.maxPlayers){Projectile.Kill();return;}
        var p=Main.player[Projectile.owner];
        if(!p.active||p.dead){Projectile.Kill();return;}
        if(Projectile.owner==Main.myPlayer&&!p.HasBuff(Slot is 15 or 31 or 47 or 63 or 79?Bond.For(Slot/4):WakeBook.Pact(Slot))){Projectile.Kill();return;}
        // The owning player sends cancellation; a spectator need not have received the buff yet.
        Projectile.timeLeft=4;
        if(Vector2.DistanceSquared(p.Center,Projectile.Center)>1700*1700){
            Projectile.Center=p.Center;Projectile.velocity=Vector2.Zero;
            if(Projectile.owner==Main.myPlayer)Projectile.netUpdate=true;
        }
        rainLive=watchLive=schoolLive=false;
        if(ConductStep(p)){CutChorus();if(Crest.Pet(Slot))CrestFriend(p,null,true);return;}
        int tick=(int)Projectile.ai[2];
        if(tick>=216000||tick<0)tick=0;
        int id=(int)Projectile.ai[1]-1;
        NPC target=(uint)id<Main.maxNPCs?Main.npc[id]:null;
        if(target!=null&&(!target.CanBeChasedBy()||Vector2.DistanceSquared(target.Center,p.Center)>1010*1010))target=null;
        if(Projectile.owner==Main.myPlayer&&(tick%12==0||(id>=0&&target==null))){
            // Keep a legal target through the attack cycle. Two enemies exchanging the lead
            // should not continually reset wind-up, especially for the leaping snow hare.
            bool retarget=p.HasMinionAttackTargetNPC&&p.MinionAttackTargetNPC!=id;
            var next=target!=null&&!retarget&&Collision.CanHitLine(p.Center,1,1,target.position,target.width,target.height)
                ?target:Spark.Nearest(p.Center,900,p,true);
            int selected=next?.whoAmI??-1;
            if(id!=selected){
                Projectile.ai[1]=selected+1;Projectile.netUpdate=true;
                Array.Clear(Projectile.localNPCImmunity);
                int seat=Math.Max(0,Projectile.minionPos);
                // Wait in the rest measure till each first full attack can actually wind up.
                // The first partial cycle of an animated companion is spent
                // hovering. Starting in a dive could deal damage on acquisition.
                tick=Slot switch{7 or 15 or 27 or 31 or 39 or 47 or 55 or 63 or 79=>Spec.Duration-seat*5%19,71=>seat==0?0:40-((seat*7)%19),_=>seat==0?0:Spec.Duration-(seat*7%Math.Min(23,Spec.Duration-1))};
            }
            target=next;
        }
        Projectile.ai[2]=tick+1;
        int frame=tick%Spec.Duration+1;
        float sine=tick*.048f+Projectile.minionPos*2.4f;
        if(target==null || AnimatedPet && tick<Spec.Duration){
            CutChorus();
            var idle=p.Center+new Vector2(-p.direction*(49+27*(Projectile.minionPos%4)+22*Cos(sine)),
                -50-31*(Projectile.minionPos/4)+23*Sin(sine*.72f));
            Follow(idle,18,.21f);
            Prepare(frame,Projectile.Center,Vector2.UnitX);
            if(Slot==67)Falcon(p,null,tick);
            if(AnimatedPet)Hunt(p,null,tick);
            flip=p.direction<0;
            if(Crest.Pet(Slot))CrestFriend(p,null,false);
            Finish();
            return;
        }
        Prepare(frame,Projectile.Center,(target.Center-Projectile.Center));
        Focus=target.Center;

        if(Slot==67){Falcon(p,target,tick);Finish();return;}
        if(AnimatedPet){Hunt(p,target,tick);Finish();return;}
        if(Slot==39)CarryRain(target,frame);
        else if(Slot==71)WatchPier(target,frame);
        else RunSchool(target,tick,frame);
        flip=Abs(Projectile.velocity.X)>4?Projectile.velocity.X<0:Projectile.Center.X>Focus.X;
        if(Slot==27&&schoolLive&&rallied)flip=Hand>0;
        if(Slot==51&&schoolLive&&Frame>=23&&Frame<=38)flip=!flip;
        if(Crest.Pet(Slot))CrestFriend(p,target,false);
        Finish();
    }
    protected override void DrawBody(SpriteBatch batch,float alpha)
    {
        if(Slot==67 || AnimatedPet){
            var fallback=Ink.Art(Slot==67?"Armory/LongitudeTernPact":WakeGrip.Art(Slot)+"Pact");
            batch.Draw(fallback,Projectile.Center-Main.screenPosition,null,Color.White*alpha,0,
                fallback.Size()*.5f,SwellSlots.Pet(Slot)||FlareSlots.Pet(Slot)||ShoalSlots.Pet(Slot)?.78f:1.6f,flightSide<0?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
            return;
        }
        var art=Ink.Art(Spec.SwimArt);
        int frame=((int)(Projectile.ai[2]/5)+Math.Max(0,Projectile.minionPos))%6;
        if(Slot==27&&schoolLive)frame=WingCel(frame);
        var row=new Rectangle(1,48*frame+1,46,46);
        var p=Projectile.Center-Main.screenPosition;
        float size=.99f+.019f*Node;
        if(!schoolLive&&!Glass.Quiet){
            float chiming=Sin(Projectile.ai[2]*.082f)*.5f+.5f;
            var behind=p+new Vector2(flip?10:-10,2+5*chiming);
            TideFX.Stamp(Sigil.SmokePuff,p,new Vector2(39,34)*size,angle,TideCut.Tone(Slot),.32f*alpha,chiming,.13f);
            TideFX.Stamp(Sigil.Feather,behind,new Vector2(22,17)*size,(flip?2.2f:.45f)+angle+chiming*.20f,TideCut.Foil(Slot),(.34f+.14f*chiming)*alpha,chiming,.18f);
        }
        var pose=schoolLive?schoolPose:Vector2.One;
        batch.Draw(art,p,row,Color.White*(alpha*CuePocket.Body(p)),angle,new Vector2(23),pose*size,flip?SpriteEffects.FlipHorizontally:SpriteEffects.None,0);
    }
}
