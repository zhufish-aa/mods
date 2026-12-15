using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.ModLoader;
using static Aftertides.WhalePaint;
using static Aftertides.WhaleCable;
using static Aftertides.VFXEasing;
using static System.MathF;

namespace Aftertides;

// Motion lives in AI, not in PreDraw. Combat, tell, archive and late joins
// share the same world-space curve. Width in Hit is the *full* strand width.
public abstract class WhaleInk : ModProjectile
{
    protected Projectile P=>Projectile;
    protected Player Bearer=>Main.player[P.owner];
    protected Vector2 Start,Axis,Finish;
    protected Vector2 Normal=>Across(Axis);
    public int Age=>(int)P.ai[0];
    public int Voice=>(int)P.ai[1];
    protected float Span=>P.ai[2];
    protected int Key=>unchecked(P.identity*1879^P.owner*47^0x5327A);
    protected virtual DamageClass School=>DamageClass.Magic;
    protected abstract int Duration {get;}
    protected abstract bool Live {get;}
    protected abstract void Move();
    protected abstract bool Cross(Rectangle box);
    public abstract void Paint(SpriteBatch batch,Vector2 camera);
    public override void SetStaticDefaults()=>ProjectileID.Sets.DrawScreenCheckFluff[Type]=1580;
    public override void SetDefaults()
    {
        P.width=P.height=16;P.tileCollide=false;P.ignoreWater=true;P.penetrate=-1;
        P.friendly=true;P.hostile=false;P.DamageType=School;
        P.usesLocalNPCImmunity=true;P.localNPCHitCooldown=-1;
        P.timeLeft=166;P.netImportant=true;
    }
    public override void OnSpawn(IEntitySource source)
    {
        Start=P.Center;
        Axis=Towards(P.velocity,Vector2.UnitX);
        Finish=Start+Axis*Span;
    }
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(Start.X);w.Write(Start.Y);w.Write(Axis.X);w.Write(Axis.Y);w.Write(Finish.X);w.Write(Finish.Y);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        Vector2 Read()=>new(r.ReadSingle(),r.ReadSingle());
        var start=Read();var axis=Read();var end=Read();
        if(!PrimitiveTrail.Finite(start)||!PrimitiveTrail.Finite(axis)||!PrimitiveTrail.Finite(end)||
            Vector2.DistanceSquared(start,end)>1530*1530 || axis.LengthSquared() is <.9f or >1.1f)
        {P.friendly=false;P.timeLeft=1;return;}
        Start=start;Axis=axis;Finish=end;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override void AI()
    {
        if((uint)P.owner>=Main.maxPlayers || !Bearer.active || Bearer.dead || ++P.ai[0]>Duration ||
            !float.IsFinite(P.ai[0]+P.ai[1]+Span) || Age<1 || Span is <0 or >1410 || Voice is <-1 or >2)
        {P.Kill();return;}
        Move();
        if(!PrimitiveTrail.Finite(P.Center)){P.Kill();return;}
        if(!Main.dedServ && Live)Lighting.AddLight(P.Center,.065f,.21f,.225f);
    }
    public override bool? CanDamage()=>P.friendly && Age>0 && Live?null:false;
    public override bool? CanHitNPC(NPC target)=>!Live || !Collision.CanHitLine(
        Sightline,1,1,target.position,target.width,target.height)?false:null;
    protected virtual Vector2 Sightline=>Start;
    public override bool? Colliding(Rectangle proj,Rectangle box)=>Age>0 && Live && Cross(box);
    protected static bool Hit(Rectangle box,Vector2 a,Vector2 b,float width)
    {
        if(Whalebinder.Touch(box,a,width*.5f) || Whalebinder.Touch(box,b,width*.5f))return true;
        if(Vector2.DistanceSquared(a,b)<.005f)return false;
        float time=0;
        return Collision.CheckAABBvLineCollision(new(box.X,box.Y),new(box.Width,box.Height),a,b,width,ref time);
    }
    protected static float Smooth(float t)
    {
        t=Unit(t);
        return t-.47f*Sin(Tau*t)/Tau;
    }
    protected static void Sound(SoundStyle cue,Vector2 p,float pitch=0)
    {
        if(!Main.dedServ)SoundEngine.PlaySound(cue with {Pitch=pitch},p);
    }
    protected void Pulse(Vector2 where,Vector2 direction,int first,bool gold=false)
    {
        if(Age!=first)return;
        WhaleMarks.Add(where,direction,gold?WhaleMarks.Cause.Snap:WhaleMarks.Cause.Chip,Key+first);
    }
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)
    {
        var point=Vector2.Clamp(P.Center,target.position,target.position+target.Size);
        WhaleMarks.Add(point,Axis,WhaleMarks.Cause.Chip,Key+target.whoAmI);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if(Age>0)Paint(Main.spriteBatch,Main.screenPosition);
        return false;
    }
}

internal static class WhaleThread
{
    internal static void Stream(Span<Vector2> p,float width,float time,float strength,float dissolve=0,bool gild=false,bool warning=false,Vector2? room=null)
    {
        var c=gild?Gold:WhalePaint.Wake;
        TideFX.Trail(p,width,c,strength,-time*.73f,dissolve,warning,room,108);
        if(Glass.Quiet || strength<.12f)return;
        for(int i=p.Length-1;i>0;i--)
        {
            var axis=Towards(p[i]-p[i-1],Vector2.UnitX);
            p[i]+=Across(axis)*Sin(i*.61f-5.9f*time)*(width*.18f*i/p.Length);
        }
        TideFX.Trail(p,width*.39f,gild?WhalePaint.Wake:Gold,strength*.63f,time*1.03f,dissolve,warning,room,108);
    }
    internal static void Burst(int key,int age,Vector2 p,Vector2 axis,float r,bool gold=false,float strength=1)
    {
        if(age is <0 or >=18)return;
        var hue=gold?Gold:WhalePaint.Wake;
        float u=age/18f,open=EaseOutExpo((age+1)/14f);
        float a=axis.ToRotation(),fade=EaseInCubic(u),level=.80f*strength*(1-EaseInOutQuint(u));
        var q=p+axis*(r*.17f*open);
        TideFX.Stamp(Sigil.SmokePuff,q,new(r*1.36f,r*.94f),a-.24f,hue,.71f*strength*(1-fade),u*.29f,fade);
        TideFX.Branch(BranchLaw.Fin,Sigil.WhaleShed,q,new Vector2(r,r*.78f)*open,
            a+PI-.43f*open,hue,level,-u*.34f,fade,load:1-u);
        if(age<3)
        {
            TideFX.Flash(p,r*.79f,hue,age,.63f*strength);
            TideFX.Spray(key,p,axis*1.7f,Sigil.SharpSpark,hue,Glass.Quiet?2:6,3.6f,17,7,.048f);
            if(!Glass.Quiet)TideFX.Spray(key+173,p,axis*2,Sigil.Foam,hue,5,3.2f,25,11,.095f);
        }
        if(age<1)return;
        float wave=r*(.36f+.71f*open);
        TideFX.Stamp(Sigil.TornRing,q,new(wave*1.42f,wave*.62f),a-.37f+u*.61f,hue,.81f*level,u*.5f,fade,true);
        if(!Glass.Quiet)
            TideFX.Stamp(Sigil.WhaleFluke,p-axis*(r*.12f),new(wave*.81f,wave),a+1.04f-u*.45f,
                gold?WhalePaint.Wake:Gold,.59f*level,-u*.39f,fade);
    }
    internal static void Flecks(int key,int age,Vector2 p,Vector2 dir)
    {
        if(age%4!=0 || Glass.Quiet)return;
        TideFX.Spray(key^age,p-dir*7,-dir*1.84f,Sigil.SharpSpark,WhalePaint.Wake,2,2.1f,15,6,.057f);
    }
    internal static void Knot(Vector2 at,float size,float t,float power,float fade=0)
    {
        float breath=Sin(t*5.1f);
        float r=size*(1+.06f*breath);
        TideFX.Stamp(Sigil.SmokePuff,at,new(1.61f*r,r*1.22f),-.34f,Gold,.83f*power,t*.32f,fade);
        TideFX.Branch(BranchLaw.Clasp,Sigil.WhaleKnot,at,new(r,r*.94f),.16f*breath,
            Gold,power,-t*.48f,fade,load:.5f+.46f*breath);
        TideFX.Stamp(Sigil.SharpSpark,at,new(.52f*r,.24f*r),-.19f+.51f*breath,Gold,.67f*power,t*.75f,fade);
    }
    internal static void Creature(Vector2 point,Vector2 dir,float size,float phase,float strength,bool gold)
    {
        float hand=dir.X>=0?1:-1;
        var u=Towards(dir,new Vector2(hand,0));
        var down=Across(u)*hand;
        float angle=Atan2(u.Y*hand,u.X*hand),turn=angle+hand*.41f*Sin(phase-.83f);
        var wrist=point+(-u*.45f+down*.10f)*size;
        var tail=wrist-Heading(turn)*hand*(size*.19f);
        var tone=gold?Gold:WhalePaint.Wake;
        bool flip=hand<0;
        TideFX.Stamp(Sigil.SmokePuff,point+down*(size*.07f),new(size*1.55f,size*.87f),angle,tone,
            .88f*strength,-phase*.07f);
        TideFX.Stamp(Sigil.WhalePaddle,tail,new(.46f*size,(.41f+.09f*Sin(phase))*size),turn,
            tone,strength,phase*.07f,flipX:flip);
        TideFX.Stamp(Sigil.WhaleCalf,point,new(size,size*(1+.028f*Cos(phase))),angle,tone,strength,phase*.048f,flipX:flip);
        var wing=point+down*size*.17f;
        TideFX.Stamp(Sigil.WhaleSleeve,wing,new(.38f*size,.43f*size),angle+.5f*hand*Sin(phase),
            tone,.86f*strength,-phase*.06f,flipX:flip);
        TideFX.Stamp(Sigil.SharpSpark,point+u*(size*.26f),new(16,8),angle,Gold,.71f*strength,phase*.13f);
    }
}
