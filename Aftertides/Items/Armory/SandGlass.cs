using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.GameContent;
using Terraria.GameInput;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public sealed partial class SandGlass
{
    public override void SetDefaults()
    {
        base.SetDefaults();
        Item.noMelee = Item.noUseGraphic = true;
        Item.UseSound = null;
        Item.shoot = ModContent.ProjectileType<BelatedStroke>();
        Item.width = 48; Item.height = 48;
    }

    public override bool AltFunctionUse(Player player) => true;
    public override bool CanUseItem(Player player)
    {
        if (player.altFunctionUse != 2) return true;
        foreach (Projectile shot in Main.ActiveProjectiles)
            if (shot.owner == player.whoAmI && shot.ModProjectile is BelatedStroke stroke && stroke.ReservesRight)
                return false;
        return true;
    }

    public override bool Shoot(Player owner, EntitySource_ItemUse_WithAmmo src, Vector2 position, Vector2 velocity,
        int type, int damage, float knockback)
    {
        if (owner.whoAmI != Main.myPlayer) return false;
        Vector2 aim = (Main.MouseWorld-owner.MountedCenter)
            .SafeNormalize(velocity.SafeNormalize(new Vector2(owner.direction,0)));
        float rate = Math.Max(.1f,owner.GetWeaponAttackSpeed(Item));
        int duration = Math.Clamp(owner.itemAnimationMax > 0 ? owner.itemAnimationMax :
            (int)MathF.Round(Item.useAnimation/rate),9,90);
        bool charge = owner.altFunctionUse == 2;
        Projectile.NewProjectile(src,owner.MountedCenter,aim,type,damage,knockback,owner.whoAmI,
            charge ? 1 : 0,0,charge ? 0 : duration);
        return false;
    }
}

internal static class SecondMotion
{
    internal const float MaxReach=256f, NowReach=83f, PastReach=100f;
    internal const int FullCharge=48, FullLife=24, ShortLife=16;
    internal static float U(float a)=>Clamp(a,0,1);
    static float Clamp(float a,float b,float c)=>Math.Clamp(a,b,c);
    internal static float Smooth(float x){x=U(x);return x*x*(3-2*x);}
    internal static float Mix(float a,float b,float x)=>a+(b-a)*x;
    internal static float LeftAngle(float f,bool past=false)
    {
        float start=past?1.39f:1.18f, end=past?-1.23f:-1.22f;
        if(!past&&f<4) return Mix(.74f,start,Smooth(f/4));
        if(past&&f<12) return start;
        float t=(f-(past?12:4))/5;
        return t<=1 ? Mix(start,end,Smooth(t)) : Mix(end,-.54f,Smooth((f-(past?17:9))/(past?4:12)));
    }
    internal static float HeldAngle(float f,int mode)
    {
        if(mode==0)return LeftAngle(f);
        if(mode==1)return Mix(.10f,2.40f,Smooth(f/43))+.018f*Sin(f*.19f);
        if(mode==2)return Mix(1.38f,-1.08f,Smooth((f-2)/6))+.55f*Smooth((f-9)/7);
        if(f<=4)return Mix(2.40f,1.22f,Smooth(f/4));
        return Mix(1.22f,-1.14f,Smooth((f-4)/5))+.70f*Smooth((f-12)/12);
    }
    internal static Vector2 Rail(float f,bool gold,float s)
    {
        float u=U(gold ? (f-1)/9f : (f-4)/6f);
        float ease=gold?Pow(u,1.18f):1-Pow(1-u,1.65f);
        float x=MaxReach*(gold?1-.50f*ease:.50f*ease);
        float y=gold?-28f*(1-u)-9f*Sin(u*PI):24f*(1-u)+14f*Sin(u*PI);
        float extent=(gold?19:24)*(.40f+.60f*Sin(PI*(.16f+.74f*u)));
        return new(x+(gold?-1:1)*(10*(1-s*s)+s*(gold?8:5))*(1-u)+s*1.9f,y+s*extent);
    }
    internal static Vector2 Seam(float s)=>new(128f+17*s+4*Sin(s*7.2f),s*41f-2*Sin(s*5f));
    internal static Vector2 Tap(float f,float s)
    {
        float u=Smooth((f-2)/6);
        return new(18+103*u+12*(1-s*s)+s*4,20*(1-2*u)+s*(10+10*Sin(u*PI)));
    }
}

// One replicated entity owns one attack. Replica pose/particles consume the same
// release tick, world anchors and facing as the owner's damage shapes.
public sealed class BelatedStroke : ModProjectile
{
    const int Now=0, Wind=1, Tap=2, Full=3;
    const byte Present=1, Echo=2, Traverse=4, Intersection=8, Short=16;
    readonly byte[] seen=new byte[Main.maxNPCs];
    Vector2 memory, grip, abortedOmen, direction=Vector2.UnitX, normal=Vector2.UnitY;
    bool fixedMemory, soundLatch;
    float oldFrame, frame, travel, bladeAngle, abortOpacity, lateralSign=1;
    byte activePhase;
    int localAge, latchAge;
    public override string Texture=>"Aftertides/Assets/FX/Seed";
    internal int Phase=>(int)Projectile.ai[0];
    internal float Frame=>frame;
    internal byte DamagePhase=>activePhase;
    internal float Reach=>travel;
    internal Vector2 PastAnchor=>memory;
    internal Vector2 PresentGrip=>grip;
    internal bool ReservesRight=>Phase!=Now;
    const string AudioRoot="Aftertides/Assets/SandGlass/Audio/";
    internal static readonly SoundStyle Tick=new(AudioRoot+"Catch"){Volume=.56f,MaxInstances=2};
    internal static readonly SoundStyle SlashCue=new(AudioRoot+"Stroke"){Volume=.55f,MaxInstances=3,PitchVariance=.06f};
    internal static readonly SoundStyle Recall=new(AudioRoot+"Recall"){Volume=.45f,MaxInstances=3,PitchVariance=.045f};
    internal static readonly SoundStyle Fold=new(AudioRoot+"Fold"){Volume=.70f,MaxInstances=2};
    internal static readonly SoundStyle TouchCue=new(AudioRoot+"Touch"){Volume=.46f,MaxInstances=4,PitchVariance=.12f};

    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.DrawScreenCheckFluff[Type]=420;
        if(Main.dedServ)return;
        Ink.Art("SandGlass/SecondLight");
        Ink.Art("SandGlass/Needle");
        Ink.Art("SandGlass/Ballast");
        // Frame -1 fills the existing model cache without submitting any geometry.
        foreach(string file in Mod.GetFileNames())
            if(file.StartsWith("Assets/Ossuary/SG_",StringComparison.Ordinal)&&file.EndsWith(".mesh",StringComparison.Ordinal))
                TideFX.Prism(Path.GetFileNameWithoutExtension(file),-1,default,default,default);
    }
    public override void SetDefaults()
    {
        Projectile.width=18; Projectile.height=18; Projectile.timeLeft=3;
        Projectile.friendly=true; Projectile.DamageType=DamageClass.Melee;
        Projectile.ignoreWater=true; Projectile.tileCollide=false; Projectile.penetrate=-1;
        Projectile.usesLocalNPCImmunity=true; Projectile.localNPCHitCooldown=-1;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override void SendExtraAI(BinaryWriter writer)
    {
        writer.Write(fixedMemory);
        if(fixedMemory){writer.Write(memory.X);writer.Write(memory.Y);}
        writer.Write((sbyte)(lateralSign<0?-1:1));
        if(Phase==Tap){writer.Write(abortedOmen.X);writer.Write(abortedOmen.Y);writer.Write(abortOpacity);}
    }
    public override void ReceiveExtraAI(BinaryReader reader)
    {
        bool yes=reader.ReadBoolean();
        if(yes)
        {
            Vector2 at=new(reader.ReadSingle(),reader.ReadSingle());
            if(PrimitiveTrail.Finite(at)&&Vector2.DistanceSquared(at,Projectile.Center)<2048*2048)
            {fixedMemory=true;memory=at;}
        }
        lateralSign=reader.ReadSByte()<0?-1:1;
        if(Phase==Tap){
            Vector2 q=new(reader.ReadSingle(),reader.ReadSingle());float strength=reader.ReadSingle();
            if(PrimitiveTrail.Finite(q)&&Vector2.DistanceSquared(q,Projectile.Center)<300*300&&float.IsFinite(strength)){
                abortedOmen=q;abortOpacity=Math.Clamp(strength,0,1);
            }
        }
    }

    internal static float Clip(Vector2 at,Vector2 axis)
    {
        // March a small silhouette-sized corridor, not a point through one-tile corners.
        for(float x=8;x<=SecondMotion.MaxReach;x+=4)
        {
            Vector2 q=at+axis*x;
            if(!WorldGen.InWorld((int)q.X/16,(int)q.Y/16,3)
                ||Collision.SolidCollision(q-new Vector2(6,9),12,18)
                ||!Collision.CanHitLine(at,1,1,q,1,1))
                return Math.Max(10,x-9);
        }
        return SecondMotion.MaxReach;
    }

    static void Hear(SoundStyle cue,Vector2 where)
    {
        if(!Main.dedServ) SoundEngine.PlaySound(cue,where);
    }
    static bool Blocked(Player p)=>!p.active||p.dead||p.ghost||p.noItems||p.CCed||p.frozen||p.stoned||
        p.HeldItem.ModItem is not SandGlass;
    static bool Crossing(float before,float at,float n)=>before<n&&at>=n;
    static bool Window(float before,float at,float a,float b)=>at>a&&before<b;
    static Vector2 Ortho(Vector2 v)=>new(-v.Y,v.X);
    float Bend=>lateralSign;
    Vector2 World(Vector2 start, Vector2 q,float x=1,float y=1)=>start+direction*(q.X*x)+normal*(q.Y*y);
    float Sideway=>.53f+.47f*(travel/SecondMotion.MaxReach);
    float TapScale=>travel/117f;
    float RightScale=>travel/SecondMotion.MaxReach;

    public override void AI()
    {
        Projectile p=Projectile;
        if((uint)p.owner>=Main.maxPlayers||Phase<Now||Phase>Full){p.Kill();return;}
        Player user=Main.player[p.owner];
        int mode=Phase;
        bool owner=p.owner==Main.myPlayer;
        activePhase=0;
        if(Blocked(user)||(owner&&mode==Wind&&(Main.gameMenu||user.mouseInterface)))
        {p.Kill();return;}
        p.timeLeft=3;
        localAge++;
        if(mode==Wind)
        {
            p.Center=user.MountedCenter;
            if(owner) p.velocity=(Main.MouseWorld-p.Center).SafeNormalize(
                p.velocity.SafeNormalize(new Vector2(user.direction,0)));
            direction=p.velocity.SafeNormalize(new Vector2(user.direction,0));
            travel=Clip(p.Center,direction);
            if(owner) p.ai[2]=travel;
        }
        else
        {
            direction=p.velocity.SafeNormalize(new Vector2(user.direction,0));
            travel=mode==Now?SecondMotion.NowReach:Math.Clamp(p.ai[2],10,SecondMotion.MaxReach);
        }
        int side=Abs(direction.X)>.055f?(direction.X<0?-1:1):user.direction;
        if(mode==Wind||mode==Now || localAge==1&&Main.netMode==NetmodeID.SinglePlayer)
            lateralSign=side*user.gravDir<0?-1:1;
        normal=Ortho(direction)*Bend;

        if(mode==Wind)
        {
            float before=p.ai[1];
            if(owner&&!PlayerInput.Triggers.Current.MouseRight&&!user.controlUseTile)
            {
                bool charged=before>=SecondMotion.FullCharge;
                abortedOmen=World(p.Center,new Vector2(travel,0));
                abortOpacity=SecondMotion.Smooth(before/28);
                p.ai[2]=charged?travel:Math.Min(travel,SecondMotion.Mix(47,117,SecondMotion.U(before/48)));
                p.ai[0]=charged?Full:Tap;
                p.ai[1]=0;
                p.netUpdate=true;
                mode=Phase;
                travel=p.ai[2];
            }
            else
            {
                p.ai[1]=Math.Min(SecondMotion.FullCharge,before+1);
                if(!soundLatch&&p.ai[1]==SecondMotion.FullCharge){soundLatch=true;latchAge=localAge;Hear(Tick,p.Center);}
                if(owner&&(localAge%6==0||before<p.ai[1]&&p.ai[1]==SecondMotion.FullCharge))p.netUpdate=true;
            }
        }
        if(mode==Now)
        {
            float duration=Math.Clamp(p.ai[2],9,90);
            oldFrame=21*p.ai[1]/duration;
            p.ai[1]++;
            frame=21*p.ai[1]/duration;
        }
        else if(mode==Wind) oldFrame=frame=p.ai[1];
        else
        {
            oldFrame=p.ai[1];
            frame=++p.ai[1];
        }
        if(frame>(mode==Now?21:mode==Tap?SecondMotion.ShortLife:mode==Full?SecondMotion.FullLife:SecondMotion.FullCharge))
        {p.Kill();return;}

        if(mode!=Now)
        {
            // Prevent a new use during the reserve/release, without freezing walking.
            user.itemAnimation=user.itemTime=2;
        }
        bool primaryPose=!(mode==Now&&frame>17&&user.itemAnimationMax-user.itemAnimation<6);
        bladeAngle=direction.ToRotation()+SecondMotion.HeldAngle(frame,mode)*Bend;
        float arm=Atan2(Sin(bladeAngle)*user.gravDir,Cos(bladeAngle))-MathHelper.PiOver2;
        if(primaryPose)
        {
            user.ChangeDir(side);
            user.SetCompositeArmFront(true,Player.CompositeArmStretchAmount.Full,arm);
        }
        grip=user.GetFrontHandPosition(Player.CompositeArmStretchAmount.Full,arm);
        if(user.gravDir<0)grip.Y=2*user.MountedCenter.Y-grip.Y;
        grip.Y+=user.gfxOffY;
        if(mode==Now)
        {
            if(!fixedMemory&&frame>=4)
            {
                memory=grip;fixedMemory=true;
                if(owner)p.netUpdate=true;
            }
            if(Crossing(oldFrame,frame,5))Hear(SlashCue,grip);
            if(Crossing(oldFrame,frame,13))Hear(Recall,memory);
            if(Window(oldFrame,frame,4,9))activePhase=Present;
            else if(Window(oldFrame,frame,12,17))activePhase=Echo;
        }
        if(mode==Tap)
        {
            if(Crossing(oldFrame,frame,3))Hear(SlashCue with {Volume=.48f},p.Center);
            if(Window(oldFrame,frame,2,8))activePhase=Short;
        }
        if(mode==Full)
        {
            if(Crossing(oldFrame,frame,1))Hear(Recall,World(p.Center,new Vector2(travel,0)));
            if(Crossing(oldFrame,frame,5))Hear(SlashCue,p.Center);
            if(Crossing(oldFrame,frame,11))Hear(Fold,World(p.Center,new Vector2(travel*.5f,0)));
            activePhase=frame switch{>=1 and <=10=>Traverse,>=11 and <=12=>Intersection,_=>0};
        }
        // Terraria's local immunity is reset only for this projectile; the per-cast
        // bitset below owns one hit per lobe, including concurrent wings on full charge.
        if(activePhase!=0) Array.Clear(p.localNPCImmunity);
    }

    public override bool? CanDamage()=>activePhase!=0?null:false;
    Vector2 HitAnchor=>activePhase==Present?grip:activePhase==Echo?memory:Projectile.Center;
    public override bool? CanHitNPC(NPC target)=>
        activePhase==0||((uint)target.whoAmI>=seen.Length)||(seen[target.whoAmI]&activePhase)!=0||
        !Collision.CanHitLine(HitAnchor,1,1,target.position,target.width,target.height)?false:null;

    internal float DamageFactor=>activePhase switch
    {
        Present=>.70f,Echo=>.30f,Traverse=>1.10f,Intersection=>2.20f,
        Short=>SecondMotion.Mix(.41f,.79f,SecondMotion.U((travel-47)/70)),_=>0
    };
    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers modifiers)
    {
        modifiers.SourceDamage*=DamageFactor;
        if(activePhase==Echo)modifiers.Knockback*=.23f;
        else if(activePhase==Intersection)modifiers.Knockback*=1.24f;
        else if(activePhase==Traverse)modifiers.Knockback*=.30f;
    }

    bool Touch(Rectangle hit,Vector2 a,Vector2 b,float width)
    {
        float distance=0;
        return Collision.CheckAABBvLineCollision(hit.TopLeft(),hit.Size(),a,b,width,ref distance);
    }
    bool Fan(Rectangle hit,bool late)
    {
        Vector2 center=late?memory:grip;
        float r=late?SecondMotion.PastReach:SecondMotion.NowReach;
        float start=late?12:4;
        float a=Math.Max(oldFrame,start),b=Math.Min(frame,start+5);
        int slices=Math.Max(1,(int)Ceiling((b-a)*5));
        for(int i=0;i<=slices;i++)
        {
            float angle=SecondMotion.LeftAngle(SecondMotion.Mix(a,b,(float)i/slices),late);
            Vector2 v=direction*Cos(angle)+normal*Sin(angle);
            if(Touch(hit,center+v*12,center+v*r,late?6:9))return true;
        }
        return false;
    }
    bool Wing(Rectangle hit,bool gold,bool shortCast)
    {
        float start=shortCast?2:gold?1:4;
        if(frame<=start)return false;
        float from=Math.Max(oldFrame,start),end=frame;
        Vector2 center=Projectile.Center;
        Vector2 At(float t,float s)=>shortCast?
            World(center,SecondMotion.Tap(t,s),TapScale,Sideway):
            World(center,SecondMotion.Rail(t,gold,s),RightScale,Sideway);
        for(int w=0;w<=4;w++)
        {
            float s=w*.5f-1;
            Vector2 a=At(from,s),b=At(end,s);
            if(Touch(hit,a,b,shortCast?7:8))return true;
            if(w>0&&Touch(hit,At(end,s-.5f),b,shortCast?7:8))return true;
        }
        return false;
    }
    public override bool? Colliding(Rectangle projHitbox,Rectangle targetHitbox)
    {
        Rectangle hit=targetHitbox;
        switch(activePhase)
        {
            case Present:return Fan(hit,false);
            case Echo:return fixedMemory&&Fan(hit,true);
            case Traverse:return Wing(hit,true,false)||Wing(hit,false,false);
            case Short:return Wing(hit,false,true);
            case Intersection:
                Vector2 prev=World(Projectile.Center,SecondMotion.Seam(-1),RightScale,Sideway);
                for(int j=1;j<=10;j++)
                {
                    Vector2 q=World(Projectile.Center,SecondMotion.Seam(j*.2f-1),RightScale,Sideway);
                    if(Touch(hit,prev,q,13))return true;
                    prev=q;
                }
                return false;
            default:return false;
        }
    }

    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)
    {
        if((uint)target.whoAmI<seen.Length)seen[target.whoAmI]|=activePhase;
        if(Projectile.owner!=Main.myPlayer||activePhase==0)return;
        Vector2 where=Vector2.Clamp(HitAnchor,target.position,target.position+target.Size);
        if(Vector2.DistanceSquared(where,target.Center)>16*16) where=Vector2.Lerp(where,target.Center,.20f);
        Projectile.NewProjectile(Projectile.GetSource_FromThis(),where,direction.X==0&&direction.Y==0?Vector2.Zero:
            direction*.001f,ModContent.ProjectileType<BelatedContact>(),0,0,Projectile.owner,
            activePhase == Intersection ? 2 : activePhase == Echo ? 1 : 0);
    }

    void Mesh(string name,int f,Vector2 root,Vector2 x,float sx,float sy,float strength=1)
    {
        TideFX.Prism("SG_"+name,f,root-Main.screenPosition,x,new(sx,sy),strength);
    }

    void Hand(Player user,Color light)
    {
        int mode=Phase;
        if(mode==Now&&frame>=19&&user.itemAnimationMax-user.itemAnimation<6)return;
        var blade=Ink.Art("SandGlass/Needle");
        var ballast=Ink.Art("SandGlass/Ballast");
        const float nativeTilt=-.820f;
        bool flip=Bend<0;
        float angle=bladeAngle+(flip?nativeTilt:-nativeTilt);
        float size=1.18f*user.GetAdjustedItemScale(user.HeldItem);
        Vector2 pivot=flip?new(17,16):new(17,64);
        var effect=flip?SpriteEffects.FlipVertically:SpriteEffects.None;
        Vector2 q=grip-Main.screenPosition;
        Color metal=Color.Lerp(light,new Color(238,249,240),.49f);
        Main.spriteBatch.Draw(blade,q,null,metal,angle,pivot,size,effect,0);
        float sample=Math.Max(0,frame-2.3f);
        float lag=SecondMotion.HeldAngle(sample,mode)-SecondMotion.HeldAngle(frame,mode);
        lag=lag*.70f+.16f*Sin(frame*(mode==Wind?.20f:.58f));
        if(mode==Wind&&frame>=48)lag=.18f*Sin(localAge*.19f);
        Vector2 latch=q+new Vector2(7.5f,4f*Bend).RotatedBy(bladeAngle)*size;
        Main.spriteBatch.Draw(ballast,latch,null,metal,bladeAngle+lag*Bend,new Vector2(3.5f,2.0f),
            size*1.02f,effect,0);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if(Main.dedServ||localAge==0||(uint)Projectile.owner>=Main.maxPlayers)return false;
        Player user=Main.player[Projectile.owner];
        if(!user.active||user.dead||user.invis)return false;
        int f=Math.Max(0,(int)Floor(frame)-1);
        bool low=Glass.Quiet;
        float glow=Glass.Flash;
        Vector2 a=Projectile.Center;
        if(Phase==Now)
        {
            Mesh("Present",f,grip,direction,1,Bend);
            if(fixedMemory){
                Mesh("Past",f,memory,direction,1,Bend);
                if(!low)Mesh("PastGrain",f,memory,direction,1,Bend,.75f*glow);
            }
        }
        else if(Phase==Wind)
        {
            int sinceLatch=Math.Max(0,localAge-latchAge);
            // The first 16 updates after the latch let the glint fade once.
            int shown=frame<48?f:sinceLatch<16?47+sinceLatch:64+(sinceLatch-16)%24;
            Mesh("Wind",shown,a,Vector2.UnitX,1,user.gravDir,low?.57f:1);
            Mesh("Grip",shown,grip,direction,1,Bend,glow*(low?.74f:1));
            if(travel>19)
            {
                float scale=Math.Min(travel/88,1);
                Mesh("Omen",shown,World(a,new Vector2(travel,0)),direction,scale,Bend*scale,low?.72f:1);
                if(!low)Mesh("Align",shown,a,direction,RightScale,Bend*Sideway,.86f);
            }
        }
        else if(Phase==Tap)
        {
            Mesh("Tap",f,a,direction,TapScale,Bend*Sideway);
            if(abortOpacity>0) Mesh("Abort",f,abortedOmen,direction,1,Bend,abortOpacity);
        }
        else if(Phase==Full)
        {
            Mesh("Cross",f,a,direction,RightScale,Bend*Sideway);
            float scale=Math.Min(travel/88,1);
            if(travel>19)Mesh("Future",f,World(a,new Vector2(travel,0)),direction,scale,Bend*scale);
            Mesh("After",f,grip,direction,1,Bend,low?.54f:1);
            Mesh("White",f,a,direction,RightScale,Bend*Sideway,glow);
            if(!low)Mesh("Rewind",f,a,direction,RightScale,Bend*Sideway,glow);
        }
        Hand(user,lightColor);
        return false;
    }
}

public sealed class BelatedContact : ModProjectile
{
    public override string Texture=>"Aftertides/Assets/FX/Seed";
    public override void SetDefaults(){Projectile.width=Projectile.height=3;Projectile.tileCollide=false;
        Projectile.ignoreWater=true;Projectile.friendly=false;Projectile.hostile=false;Projectile.timeLeft=11;}
    public override bool ShouldUpdatePosition()=>false;
    public override void AI()
    {
        if(Projectile.localAI[0]++==0&&!Main.dedServ)
            SoundEngine.PlaySound(BelatedStroke.TouchCue with {Pitch=Projectile.ai[0]*-.12f},Projectile.Center);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        int f=Math.Max(0,(int)Projectile.localAI[0]-1);
        string kind=Projectile.ai[0] switch{1=>"TapGold",2=>"TapWhite",_=>"TapBlue"};
        TideFX.Prism("SG_"+kind,f,Projectile.Center-Main.screenPosition,
            Projectile.velocity.SafeNormalize(Vector2.UnitX),Vector2.One,MathHelper.Lerp(.58f,1,Glass.Flash));
        return false;
    }
}
