using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Aftertides;
using static Terraria.ModLoader.ModContent;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    static void Fire(int id,Vector2 direction)
    {
        Item item=sailor.inventory[0]=new Item(id);
        sailor.selectedItem=0;
        sailor.SetItemAnimation(item.useAnimation);
        var src=new EntitySource_ItemUse_WithAmmo(sailor,item,0);
        item.ModItem.Shoot(sailor,src,sailor.MountedCenter,direction*item.shootSpeed,item.shoot,item.damage,item.knockBack);
    }
    static float Radius(Player p) => (float)Call("HarbourPlayer","Reach",p);
    static void Doses()
    {
        var p=sailor;
        p.ClearBuff(BuffType<TuningFork>());
        Check(Radius(p)==64,"clean graze");
        p.AddBuff(BuffType<WiderTide>(),900);Check(Radius(p)==80,"potion radius");
        p.AddBuff(BuffType<TuningFork>(),900);
        Check(MathF.Abs(Radius(p)-92.8f)<.01f,"duet and draught radius");
        p.AddBuff(BuffType<FollowingWind>(),900);
        p.wingTimeMax=100;p.wet=false;
        p.velocity=new(2,-4);p.maxRunSpeed=4;
        Hands.PostUpdateEquips(); Hands.PostUpdateRunSpeeds();
        Check(p.wingTimeMax==120&&MathF.Abs(p.maxRunSpeed-4.8f)<.001f,"tailwind");
        p.wet=true;p.maxRunSpeed=4;
        int slot=0;
        GetInstance<StillLung>().Update(p,ref slot);
        Hands.PostUpdateEquips();Hands.PostUpdateRunSpeeds();
        Check(p.accFlipper&&p.ignoreWater&&p.gills&&p.nightVision&&MathF.Abs(p.maxRunSpeed-5.6f)<.001f,"dive");
        p.wet=false;
        p.AddBuff(BuffType<TowerShelter>(),900);
        Hands.OnHurt(new Player.HurtInfo {Damage=30});
        Check(p.HasBuff<ShelterBurst>(),"ward proc");
        p.AddBuff(BuffType<FirstRefrain>(),900);
        var foe=Spawn<ShardDoll>(p.Center+new Vector2(180,0));
        NPC.HitModifiers Hit(){
            var mods=foe.GetIncomingStrikeModifiers(DamageClass.Ranged,1);
            Hands.ModifyHitNPC(foe,ref mods);
            return mods;
        }
        Check(Hit().FinalDamage.Multiplicative>1.149f && Hit().FinalDamage.Multiplicative==1,"one first hit");
        for(int t=0;t<149;t++)Tick();
        Check(Hit().FinalDamage.Multiplicative==1,"no opening on continuous hits");
        for(int t=0;t<150;t++)Tick();
        Check(Hit().FinalDamage.Multiplicative>1.149f,"re-engage");
        p.velocity=Vector2.Zero;
        ClearActors();
        Log("Draught stats, stacked graze, dive, ward and 149/150 frame reset passed.");
    }

    static void Rigging()
    {
        var p=sailor;
        p.Center=AtSurface;
        p.mount.SetMount(MountType<CrabRide>(),p);
        Check(p.mount.Active&&p.HasBuff<CrabRider>(),"mounted crab");
        var edge=p.Right.ToTileCoordinates(); edge.X++;
        p.position.X=edge.X*16-p.width;
        T.tile[edge.X,edge.Y].ResetToType(TileID.Stone);
        p.controlRight=p.controlUp=true;p.controlLeft=p.controlDown=false;
        p.grappling[0]=-1;
        p.gravDir=1;
        Hands.PreUpdateMovement();
        Check(p.velocity.Y < -4,"climb");
        p.controlUp=false;p.velocity.Y=4;
        Hands.PreUpdateMovement();
        Check(p.velocity.Y==0,"cling");
        p.controlRight=false;p.velocity.Y=3;
        Hands.PreUpdateMovement();
        Check(p.velocity.Y==3,"release");
        p.mount.Dismount(p);
        p.mount.SetMount(MountType<BoatRide>(),p);
        Check(p.mount.Active&&p.HasBuff<BoatRider>(),"mounted boat");
        p.controlJump=true;p.velocity.Y=6;
        Hands.PreUpdateMovement();
        Check(MathF.Abs(p.velocity.Y-1.4f)<.01f,"glide");
        p.controlDown=true;p.velocity.Y=6;
        Hands.PreUpdateMovement();
        Check(p.velocity.Y==6,"descent");
        p.mount.Dismount(p);
        p.controlDown=p.controlJump=false;
        p.velocity=Vector2.Zero;
        T.tile[edge.X,edge.Y].ClearEverything();
        var wing=new Item(ItemType<SailingWing>());
        Check(wing.wingSlot>0 && ArmorIDs.Wing.Sets.Stats[wing.wingSlot].FlyTime>100,"wing equip");
        var jar=new Item(ItemType<GlowJar>());
        p.AddBuff(jar.buffType,18000);
        int slot=p.FindBuffIndex(jar.buffType);
        Check(slot>=0&&T.lightPet[jar.buffType],"pet buff");
        GetInstance<JarLight>().Update(p,ref slot);
        var glow=T.projectile.First(pr=>pr.active && pr.ModProjectile is GlowJelly);
        glow.ModProjectile.AI();
        Check(glow.timeLeft==2&&glow.ModProjectile.CanDamage()==false,"harmless pet");
        Log("Crab climb, grip and release, boat glide and dive, wings and light pet passed.");
        ClearActors();
    }

    static void Salvos()
    {
        sailor.Center=AtSurface;
        int xx=(int)(sailor.Center.X/16), yy=(int)(sailor.Center.Y/16);
        for(int i=xx-14;i<=xx+14;i++)
        for(int j=yy-9;j<=yy+9;j++)
            T.tile[i,j].ClearEverything();
        int[] ids={ItemType<LetterPistol>(),ItemType<RainHarpoon>(),ItemType<LegionCannon>()};
        foreach(int id in ids){
            foreach(int facing in new[]{1,-1}) {
                ClearActors();
                Fire(id,new Vector2(facing,0));
                var hold=T.projectile.First(q=>q.active&&q.ModProjectile is ShoulderGun);
                Check(hold.ModProjectile.CanDamage()==false,"gun cannot deal contact damage");
                int warm=-1;
                for(int i=0;i<=sailor.itemAnimationMax;i++){
                    Tick();
                    hold.ModProjectile.AI();
                    var shot=T.projectile.FirstOrDefault(q=>q.active&&q.ModProjectile is DeckRound);
                    if(shot!=null&&warm==-1){
                        warm=i;
                        float ahead=(shot.Center.X-sailor.MountedCenter.X)*facing;
                        Check(ahead>17&&ahead<80,"muzzle "+ahead);
                        Check(shot.velocity.X*facing>0,"backwards shot");
                    }
                }
                var round=T.projectile.Single(q=>q.active && q.ModProjectile is DeckRound);
                Check(!hold.active && warm>0,"release time");
                var foe=Spawn<ShardDoll>(round.Center+new Vector2(facing*11,0));
                if(id==ids[0]){
                    Check(!round.ModProjectile.OnTileCollide(round.velocity),"flare stays");
                    round.ModProjectile.AI();Check(!round.friendly&&round.velocity==Vector2.Zero,"flare safe");
                } else if(id==ids[1]){
                    int damage=round.damage;
                    round.ModProjectile.OnHitNPC(foe,default,damage);
                    Check(round.damage<damage && round.penetrate==4,"piercing falloff");
                } else {
                    round.ModProjectile.OnHitNPC(foe,default,round.damage);
                    var shock=T.projectile.Single(q=>q.active&&q.ModProjectile is BroadsideShock);
                    Check(shock.ModProjectile.CanHitNPC(foe)==false,"no double damage");
                    var nearby=Spawn<ShardDoll>(round.Center+new Vector2(facing*48,2));
                    Check(shock.ModProjectile.Colliding(shock.Hitbox,nearby.Hitbox)==true&&shock.ModProjectile.CanHitNPC(nearby)!=false,"blast on neighbour");
                    var tile=(round.Center+new Vector2(facing*24,0)).ToTileCoordinates();
                    for(int j=-1;j<=1;j++)T.tile[tile.X,tile.Y+j].ResetToType(TileID.Stone);
                    Check(shock.ModProjectile.CanHitNPC(nearby)==false,"blast blocked by wall");
                    for(int j=-1;j<=1;j++)T.tile[tile.X,tile.Y+j].ClearEverything();
                }
                Log("Release "+sailor.HeldItem.Name+" facing "+facing+" tick "+warm);
            }
            ClearActors();
            Fire(id,Vector2.UnitX);
            var weapon=T.projectile.Single(q=>q.active&&q.ModProjectile is ShoulderGun);
            sailor.noItems=true;weapon.ModProjectile.AI();sailor.noItems=false;
            Check(!weapon.active&&!T.projectile.Any(pr=>pr.active && pr.ModProjectile is DeckRound),"interrupted cast");
        }
        var wall=sailor.MountedCenter.ToTileCoordinates();
        for(int j=-1;j<=1;j++)T.tile[wall.X+1,wall.Y+j].ResetToType(TileID.Stone);
        var tip=(Vector2)Call("ShoulderGun","SafeMuzzle",sailor,sailor.MountedCenter+new Vector2(60,-3));
        Check(tip.X<(wall.X+1)*16,"muzzle not through wall");
        Log("Weapon directions, cancellation, penetration, direct hit, radius and line of sight passed.");
    }
    partial void UseGear()
    {
        int previous=T.myPlayer;
        try {
            T.myPlayer=0;
            Doses();
            Rigging();
            Salvos();
        } finally { T.myPlayer=previous; }
    }
}
