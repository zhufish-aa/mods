using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.EstuaryMap;

namespace Aftertides;

public sealed class RibCantor : EstuaryHunter
{
    internal override int Band=>2;
    internal override Fauna Kind=>Fauna.Cantor;
    internal override int Phase=>State;
    internal Vector2 Jaw=>NPC.Center+new Vector2(Face*29,-10);
    internal bool Replies=>Focus.X>0;
    public override void SetDefaults()=>Hunt(42,32,148,400,23,44,8,18);
    void Sing(int voice)
    {
        if(!Host||!Clear(Origin,14,14))return;
        int raw=NPC.defDamage;
        // Hostile projectile damage is doubled by vanilla even on normal.
        int amount=Math.Max(1,(int)Round(raw*(Main.masterMode?.365f:Main.expertMode?.44f:.5f)));
        int slot=Projectile.NewProjectile(NPC.GetSource_FromAI(),Origin,Vector2.Zero,ModContent.ProjectileType<RibEcho>(),
            amount,0,Main.myPlayer,0,Axis.ToRotation(),voice);
        if((uint)slot<Main.maxProjectiles)Main.projectile[slot].netUpdate=true;
    }
    internal override void HuntStep(Player p)
    {
        var c=NPC.Center;Vector2 to=p.Center-c;
        switch(State)
        {
            case 0:
                Turn(to.X);NPC.rotation*=.81f;
                if(Host && Age>33 && to.LengthSquared()<413*413 &&
                    Clear(Jaw,14,14) && See(Jaw,p.Center) && See(c,Jaw))
                {
                    Origin=Jaw;Axis=(p.Center-Origin).SafeNormalize(Vector2.UnitX*Face);
                    NPC.velocity=Vector2.Zero;
                    Point(new Vector2(DeepReef.Upwelling?1:0,0));
                    Span=53;Change(1);return;
                }
                Vector2 chase=to.SafeNormalize(Vector2.Zero);
                float speed=to.LengthSquared()>290*290?1.61f:to.LengthSquared()<112*112?-.72f:.35f;
                var step=chase*speed+new Vector2(Sin(Age*.032f)*.82f,Cos(Age*.054f)*1.06f);
                Move(step);
                if(NPC.velocity==Vector2.Zero)
                {
                    Move(new Vector2(0,StepSide(Age)*1.37f));
                    if(NPC.velocity==Vector2.Zero)Move(new Vector2(Face*.91f,0));
                }
                Turn(to.X);break;
            case 1:
                NPC.velocity=Vector2.Zero;
                if(Age<Span-21 && See(Origin,p.Center))
                {
                    Turn(to.X);Origin=Jaw;
                    Axis=(p.Center-Origin).SafeNormalize(Axis);
                    if(Host && (Age%9==0||Age==Span-22))NPC.netUpdate=true;
                }
                if(!Clear(Origin,14,14)||!See(c,Origin)){Settle(46);return;}
                if(Host&&Age>=Span)
                {
                    Sing(1);Span=Replies?30:16;Change(2);
                }
                break;
            case 2:
                NPC.velocity=Vector2.Zero;
                if(Age==16 && Replies)Sing(-1);
                if(Age>=Span)Settle(57);
                break;
            case 3:
                Move(new Vector2(-Face*.55f*(1-VFXEasing.EaseOutExpo(Age/28f)),.39f*Cos(Age*.09f)));
                Turn(to.X);
                if(Age>=Span)Change(0);
                break;
        }
    }
    static int StepSide(int time)=>time%89<42?1:-1;
}

public sealed class RibEcho : ModProjectile
{
    public override string Texture=>"Aftertides/Assets/Estuary/RibEcho";
    internal const int Song=78;
    internal int Age=>(int)Projectile.ai[0];
    internal Vector2 Axis=>Projectile.ai[1].ToRotationVector2();
    internal int Voice=>Projectile.ai[2]<0?-1:1;
    public override void SetStaticDefaults()
    {
        Main.projFrames[Type]=4;
        ProjectileID.Sets.TrailCacheLength[Type]=12;
        ProjectileID.Sets.TrailingMode[Type]=1;
    }
    public override void SetDefaults()
    {
        Projectile.width=14;Projectile.height=14;Projectile.timeLeft=Song+1;
        Projectile.tileCollide=true;Projectile.hostile=true;Projectile.penetrate=1;
        Projectile.ignoreWater=true;Projectile.aiStyle=-1;
    }
    // Shared parametric path. Preview uses exactly these integer steps. The
    // second phrase bends the other way, not a clone with a different tint.
    internal static Vector2 At(Vector2 axis,int voice,int tick)
    {
        float t=Math.Clamp(tick,0,Song);
        float advance=6.63f*t-8.5f*VFXEasing.EaseOutExpo(t/16);
        float swing=voice*Sin(.163f*t)*(14+5*Sin(t*.079f))*VFXEasing.EaseOutExpo(t/26);
        return axis*advance+new Vector2(-axis.Y,axis.X)*swing;
    }
    internal static bool Shielded(Vector2 p)=>EstuaryLife.Protected(p,2);
    public override bool CanHitPlayer(Player p) => EstuaryLife.SafeTime&&AliveHere(p,2)&&
        !Shielded(Projectile.Center) && See(Projectile.Center,p.Center);
    public override bool? CanHitNPC(NPC target)=>false;
    public override void AI()
    {
        var p=Projectile;
        if(Age>=Song||!EstuaryLife.SafeTime||DeepReef.ZoneAt(p.Center)!=2){p.Kill();return;}
        Vector2 step=At(Axis,Voice,Age+1)-At(Axis,Voice,Age);
        if(Shielded(p.Center)||Shielded(p.Center+step))
        {
            p.localAI[1]=1;p.Kill();return;
        }
        Projectile.ai[0]++;p.velocity=step;
        p.rotation=step.ToRotation()+MathHelper.Pi;
        p.frame=Age/4%4;
        if(!Main.dedServ)Lighting.AddLight(p.Center,.43f,.08f,.36f);
    }
    public override void OnHitPlayer(Player target,Player.HurtInfo info)
    {
        // The confirmed hit has priority over OnKill. Both share the same
        // owner, so a single penetrating note cannot leave two white cores.
        if(info.Damage>0&&!info.Cancelled)
            EstuaryLight.Wound(target,Projectile.Center,-Projectile.velocity,Fauna.Note,4096+Projectile.whoAmI);
    }
    public override void OnKill(int timeLeft)
    {
        bool eaten=Projectile.localAI[1]>0;
        EstuaryLight.Hit(Projectile.Center,-Axis,eaten?Fauna.Polyp:Fauna.Note,4096+Projectile.whoAmI,eaten?.98f:.7f);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if(Atlas.Busy())return false;
        Vector2 cam=Main.screenPosition;
        EstuaryLight.Echo(this,cam);
        float birth=VFXEasing.EaseOutExpo(Age/10f);
        // Keep the physical shell readable until its final damaging tick.
        // Its energy is already dissolving; OnKill owns the remainder.
        float leave=1-.37f*VFXEasing.EaseInOutQuint((Age-(Song-9))/9f);
        EstuaryBody.DrawCel(Main.spriteBatch,Name,4,Projectile.frame,Projectile.Center-cam,
            Color.Lerp(lightColor,Color.White,.85f)*leave,-1,Projectile.rotation,.36f+.61f*birth);
        return false;
    }
}
