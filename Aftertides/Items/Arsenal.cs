using System;
using Terraria;
using Terraria.ModLoader;
using Terraria.ID;
using Terraria.Audio;
using Terraria.GameContent;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;
namespace Aftertides;

public abstract class Gift:CargoItem
{
    public override string Texture=>"Aftertides/Assets/Gear/"+Details.Key;
    public override void SetStaticDefaults()
    {
        Item.ResearchUnlockCount=1;
        if(Details.Group=="Summon"){
            ItemID.Sets.GamepadWholeScreenUseRange[Type]=true;
            ItemID.Sets.LockOnIgnoresCollision[Type]=true;
        }
    }
    public override void SetDefaults()
    {
        var s=Details;bool swing=s.Group=="Melee",pact=s.Group=="Summon";
        Item.width=46;Item.height=46;Item.maxStack=1;
        Item.value=Item.sellPrice(gold:2+Index);Item.rare=Rarity;
        Item.useTime=Item.useAnimation=s.Interval;Item.useStyle=swing||pact?ItemUseStyleID.Swing:ItemUseStyleID.Shoot;
        Item.useTurn=swing;Item.autoReuse=!pact;Item.noMelee=!swing||Index==0;
        Item.noUseGraphic=Index==0;
        Item.damage=s.Power;Item.mana=s.Mana;Item.DamageType=s.Class;Item.knockBack=swing?5:2;
        Item.UseSound=Soundboard.Call(Index);
        Item.shootSpeed=s.Speed;
        Item.shoot=pact?ModContent.ProjectileType<Chorus>():ModContent.ProjectileType<Spark>();
        if(Index is 5 or 6 or 8 or 9 or 13 or 16 or 17){
            Item.noMelee=true;Item.UseSound=null;
            Item.shoot=ModContent.ProjectileType<WakeTrace>();
        }
        if(pact)Item.buffType=Bond.For(Index);
        if(Index is 3 or 7 or 11){
            Item.shoot=ModContent.ProjectileType<WakeFriend>();
            Item.UseSound=null;
        }
    }
    public override void OnHitNPC(Player p,NPC n,NPC.HitInfo hit,int damageDone)
        =>WakeImpacts.Add(Vector2.Clamp(p.Center,n.position,n.position+n.Size),n.Center-p.Center,TideCut.Slot(Index),hit.Crit,0,n.whoAmI);
    public override bool Shoot(Player owner,EntitySource_ItemUse_WithAmmo src,Vector2 at,Vector2 velocity,int type,int damage,float knockback)
    {
        if(owner.whoAmI!=Main.myPlayer)return false;
        if(Index is 5 or 6 or 8 or 9 or 13 or 16 or 17){
            int slot=Index switch {5=>22,6=>25,8=>32,9=>38,13=>54,16=>64,_=>70};
            int phase=owner.GetModPlayer<WakeMusician>().Strike(slot)%3;
            float distance=Vector2.Distance(Main.MouseWorld,owner.MountedCenter);
            int code=(int)Math.Clamp(float.IsFinite(distance)?distance:200,24,740)+1024*phase;
            Projectile.NewProjectile(src,owner.MountedCenter,velocity.SafeNormalize(new Vector2(owner.direction,0)),
                type,damage,knockback,owner.whoAmI,slot,code);
            return false;
        }
        if(Item.buffType>0) {
            owner.AddBuff(Item.buffType,4);
            Vector2 delta=Main.MouseWorld-owner.Center;
            if(delta.LengthSquared()>500*500)delta=delta.SafeNormalize(Vector2.UnitY)*500;
            int id=Projectile.NewProjectile(src,owner.Center+delta,Vector2.Zero,type,damage,knockback,
                owner.whoAmI,Index is 3 or 7 or 11?Index*4+3:Index);
            if(id>=0&&id<Main.maxProjectiles)Main.projectile[id].originalDamage=Item.damage;
            return false;
        }
        void Cast(Vector2 origin,Vector2 v,float power=1f,int mode=0,float param=0)
          =>Projectile.NewProjectile(src,origin,v,type,Math.Max(1,(int)(damage*power)),knockback,owner.whoAmI,Index,mode,param);
        Vector2 normal=velocity.SafeNormalize(Vector2.UnitX).RotatedBy(PI/2);
        var player=owner.GetModPlayer<Navigator>();
        switch(Index) {
            case 1: for(int j=-1;j<=1;j+=2)Cast(at+normal*j*7,velocity.RotatedBy(j*.49f),.76f,0,j);break;
            case 2: for(int j=-1;j<=1;j++)Cast(at+normal*j*23,velocity.RotatedBy(-j*.093f),j==0?.92f:.66f,0,j);break;
            case 18:for(int j=-1;j<=1;j+=2)Cast(at+normal*(j*6),velocity,.8f,0,j);break;
            case 10:
                if((++player.Chords&1)==0)Cast(at,velocity*1.1f,1.32f,0,-1);
                else for(int j=-1;j<=1;j++)Cast(at,velocity.RotatedBy(.101f*j),.66f,0,j+2);break;
            default:Cast(at,velocity);break;
        }
        return false;
    }
}

public sealed partial class Spark:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/FX/Seed";
    int Id=>(int)Projectile.ai[0];
    int Mode=>Id==4?0:(int)Projectile.ai[1];
    float Arg=>Projectile.ai[2];
    int T;
    Vector2 initial;
    bool split,landed,contacted;
    public override void SetStaticDefaults(){
        ProjectileID.Sets.TrailCacheLength[Type]=11;
        ProjectileID.Sets.TrailingMode[Type]=0;
    }
    public override void SetDefaults(){
        Projectile.width=18;Projectile.height=18;Projectile.friendly=true;Projectile.ignoreWater=true;
        Projectile.penetrate=1;Projectile.timeLeft=116;Projectile.tileCollide=true;
        Projectile.usesLocalNPCImmunity=true;Projectile.localNPCHitCooldown=15;
    }
    public override void OnSpawn(IEntitySource src)
    {
        if((uint)Id>=20||Id==12){Projectile.active=false;return;}
        initial=Projectile.velocity;Projectile.DamageType=Atlas.Rewards[Id].Class;
        if(Mode==0)switch(Id){
            case 0:Projectile.penetrate=-1;Projectile.localNPCHitCooldown=22;Projectile.tileCollide=false;break;
            case 4:
                Projectile.penetrate=-1;Projectile.localNPCHitCooldown=-1;
                Projectile.tileCollide=false;Projectile.ownerHitCheck=true;
                break;
            case 6:Projectile.penetrate=5;Projectile.timeLeft=140;break;
            case 8:Projectile.penetrate=3;Projectile.tileCollide=false;break;
            case 10:Projectile.penetrate=Arg<0?5:2;break;
            case 17:Projectile.penetrate=6;Projectile.extraUpdates=1;Projectile.timeLeft=88;break;
            case 18:Projectile.penetrate=3;break;
        }
        if(Mode==1)Projectile.timeLeft=53;
    }
    public override bool ShouldUpdatePosition()=>Id!=4&&!(Id==0&&Mode==0&&T<=5);
    public override bool? CanDamage()=>Id switch{
        4 when Arg is <3 or >10=>false,
        0 when Mode==0&&T<=5=>false,
        _=>null
    };
    public override void SendExtraAI(System.IO.BinaryWriter w){
        if(Id==0&&Mode==0){w.Write((byte)Math.Clamp(T,0,255));w.Write(initial.X);w.Write(initial.Y);}
    }
    public override void ReceiveExtraAI(System.IO.BinaryReader r){
        if(Id==0&&Mode==0){
            T=r.ReadByte();var transmitted=new Vector2(r.ReadSingle(),r.ReadSingle());
            if(PrimitiveTrail.Finite(transmitted)&&transmitted.LengthSquared()<=100f*100f)initial=transmitted;
        }
    }
    public static NPC Nearest(Vector2 at,float r,Player owner,bool focus=false,bool walls=false)
    {
        if(focus&&owner.HasMinionAttackTargetNPC){
            NPC n=Main.npc[owner.MinionAttackTargetNPC];
            if(n.CanBeChasedBy()&&Vector2.DistanceSquared(at,n.Center)<r*r &&
                (walls||Collision.CanHitLine(at,1,1,n.position,n.width,n.height)))return n;
        }
        float min=r*r; NPC found=null;
        foreach(var n in Main.ActiveNPCs){
            if(!n.CanBeChasedBy())continue;
            float dist=Vector2.DistanceSquared(at,n.Center);
            if(dist>=min||(!walls&&!Collision.CanHitLine(at,1,1,n.position,n.width,n.height)))continue;
            min=dist;found=n;
        }
        return found;
    }
    void Home(float turn,float distance=665)
    {
        var n=Nearest(Projectile.Center,distance,Main.player[Projectile.owner],true);
        if(n!=null)Projectile.velocity=Projectile.velocity.ToRotation().AngleTowards((n.Center-Projectile.Center).ToRotation(),turn).ToRotationVector2()*Projectile.velocity.Length();
    }
    public override void AI()
    {
        if((uint)Id>=20||(uint)Projectile.owner>=Main.maxPlayers){Projectile.Kill();return;}
        T++;ref Vector2 v=ref Projectile.velocity;
        if(Id==4){FangSwing(Main.player[Projectile.owner]);return;}
        Projectile.rotation=v.ToRotation();
        if(Mode==1){
            if(Id==14){v=v.RotatedBy(.107f);v*=.984f;}
            if(Id==17)v.Y+=.53f;
            if(Id==7||Id==15||Id==19)Home(.074f);
            if(Id==9&&T>=8&&T<=28) Home(.135f,370f);
        }else switch(Id){
            case 0:
                var bearer=Main.player[Projectile.owner];
                if(!bearer.active||bearer.dead){Projectile.Kill();return;}
                if(T<=5){
                    var axis=initial.SafeNormalize(Vector2.UnitX*bearer.direction);
                    float coil=VFXEasing.EaseInCubic(T*.2f);
                    Projectile.Center=bearer.MountedCenter+axis*(20-13*coil)-Vector2.UnitY*(4+11*coil);
                    Projectile.rotation=axis.ToRotation()-1.21f*coil;
                    break;
                }
                if(T==6)v=initial;
                Projectile.rotation=initial.ToRotation()-1.21f+(T-5)*.32f;
                if(T>=14&&T<33)Home(.054f,375f);
                if(T>=34){
                    Player p=Main.player[Projectile.owner];
                    if(Vector2.DistanceSquared(Projectile.Center,p.Center)<28*28){landed=true;Projectile.Kill();return;}
                    v=Vector2.Lerp(v,(p.Center-Projectile.Center).SafeNormalize(Vector2.UnitY)*17,.235f);
                }
                break;
            case 1:if(T>=9)Home(.112f);break;
            case 2: if(T==18)v=initial.RotatedBy(Arg*.105f);break;
            case 5:
                if(T>4&&T<12)v*=.73f;
                if(T==12){v=initial*1.43f;Home(.31f);}break;
            case 6:Projectile.rotation=T*.27f;break;
            case 8:case 13:case 18:
                var perp=initial.SafeNormalize(Vector2.UnitX).RotatedBy(PI*.5f);
                v=initial+perp*(Arg*Cos(T*(Id==18?.314f:.206f))*(Id==13?2.65f:6.8f));break;
            case 10: if(Arg<0&&T>=13&&T<34)Home(.055f);break;
            case 11:case 15:case 16:case 19:if(T>5)Home(Id==16?.107f:.078f);break;
            case 14:Projectile.rotation=T*.166f;break;
        }
        if(!Main.dedServ&&T%3==0){
            var c=Atlas.Data[Id].Pearl;
            Lighting.AddLight(Projectile.Center,c.ToVector3()*.38f);
        }
    }
    public override bool OnTileCollide(Vector2 oldVelocity)
    {
        if(Mode==0&&Id==6&&Projectile.ai[2]<4){
            if(oldVelocity.X!=Projectile.velocity.X)Projectile.velocity.X=-oldVelocity.X;
            if(oldVelocity.Y!=Projectile.velocity.Y)Projectile.velocity.Y=-oldVelocity.Y;
            Projectile.ai[2]++;Projectile.netUpdate=true;
            WakeImpacts.Add(Projectile.Center,oldVelocity,TideCut.Slot(Id),false,2);
            return false;
        }
        return true;
    }
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)
    {
        contacted=true;
        var box=target.Hitbox;
        var p=Vector2.Clamp(Projectile.Center,new Vector2(box.Left,box.Top),new Vector2(box.Right,box.Bottom));
        WakeImpacts.Add(p,Projectile.velocity,TideCut.Slot(Id),hit.Crit,Mode,target.whoAmI);
        if(Id==4)target.AddBuff(BuffID.OnFire,240);
        if(Id==5)target.AddBuff(BuffID.Frostburn,184);
        if(Id==11)target.AddBuff(BuffID.OnFire3,148);
        if(Id==16)target.AddBuff(BuffID.Ichor,110);
        if(Id==17)Split();
    }
    void Split()
    {
        if(split||Mode!=0||Projectile.owner!=Main.myPlayer||Id is not(7 or 9 or 14 or 17))return;
        split=true;
        int count=Id switch {7=>4,9=>8,14=>6,_=>5};
        for(int j=0;j<count;j++){
            float angle=Tau*j/count+Projectile.rotation;
            var pos=Projectile.Center;var v=angle.ToRotationVector2()*(Id==14?12f:8f);
            if(Id==17){pos+=new Vector2((j-2)*50,-230-10*Abs(j-2));v=new Vector2((2-j)*2.2f,12);}
            Projectile.NewProjectile(Projectile.GetSource_FromThis(),pos,v,Type,Math.Max(1,(int)(Projectile.damage*(Id==9?.32f:.43f))),2,Projectile.owner,Id,1);
        }
    }
    public override void OnKill(int left){
        if(Id==4){EndFang();return;}
        Split();
        if(Id==0&&Mode==0){if(landed)WakeImpacts.Add(Projectile.Center,Projectile.velocity,0,false,1);return;}
        if((uint)Id<20&&!contacted)WakeImpacts.Add(Projectile.Center,Projectile.velocity,TideCut.Slot(Id),false,2);
    }
    public override bool PreDraw(ref Color color)
    {
        if((uint)Id>=20)return false;
        if(Id==4){DrawFang(color);return false;}
        if(Id==0&&Mode==0)BellHornStroke.Paint(Projectile,T,initial);else TideCut.Paint(Projectile,T,initial,Id,Arg,Mode);return false;
    }
}
