using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.WhaleCable;
using static Aftertides.VFXEasing;
using static Aftertides.WhalePaint;

namespace Aftertides;

public sealed class WhaleSingerBond : ModBuff
{
    public override string Texture=>WhaleStudio.Art+"SingerBond";
    public override void SetStaticDefaults(){Main.buffNoTimeDisplay[Type]=true;Main.buffNoSave[Type]=true;}
    public override void Update(Player p,ref int idx)
    {
        foreach(var q in Main.ActiveProjectiles)
            if(q.owner==p.whoAmI && q.ModProjectile is WhaleSinger){p.buffTime[idx]=18000;return;}
        p.DelBuff(idx);idx--;
    }
}

public sealed class WhaleSinger : ModProjectile
{
    public override string Texture=>WhaleStudio.Art+"SingerBond";
    Projectile P=>Projectile;
    Vector2 start,mark;
    int cooldown;
    int Age=>(int)P.ai[0];
    int Mode=>(int)P.ai[1];
    int Seat=>(int)P.ai[2];
    float Side=>Seat%2==0?1:-1;
    int Launch=>(Mode==2?19:14)+Seat%5*3;
    int Rise=>Launch+13;
    int Turn=>Rise+7;
    int Land=>Turn+14;
    bool Live=>Mode!=0 && Age>=Launch && Age<=Land;
    public bool Ready=>cooldown==0;
    public bool Answering=>Mode==2;
    public override void SetStaticDefaults()
    {
        Main.projPet[Type]=true;
        ProjectileID.Sets.MinionSacrificable[Type]=true;
        ProjectileID.Sets.CultistIsResistantTo[Type]=true;
        ProjectileID.Sets.DrawScreenCheckFluff[Type]=1160;
        // The harp's right click is the conductor. It honours an existing
        // MinionAttackTargetNPC but must not steal the command as vanilla focus.
    }
    public override void SetDefaults()
    {
        P.width=42;P.height=34;P.friendly=true;
        P.minion=true;P.minionSlots=1;P.DamageType=DamageClass.Summon;
        P.ignoreWater=true;P.tileCollide=false;P.penetrate=-1;P.timeLeft=18000;
        P.netImportant=true;P.usesLocalNPCImmunity=true;P.localNPCHitCooldown=-1;
    }
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(start.X);w.Write(start.Y);w.Write(mark.X);w.Write(mark.Y);
        w.Write((byte)Math.Clamp(cooldown,0,255));
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        var a=new Vector2(r.ReadSingle(),r.ReadSingle());
        var b=new Vector2(r.ReadSingle(),r.ReadSingle());
        int lag=r.ReadByte();
        if(!PrimitiveTrail.Finite(a)||!PrimitiveTrail.Finite(b)||lag>100||
            Vector2.DistanceSquared(a,b)>2620*2620){P.ai[1]=0;return;}
        start=a;mark=b;cooldown=lag;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool MinionContactDamage()=>Live;
    public override bool? CanDamage()=>Live?null:false;
    public override bool? CanHitNPC(NPC target)
    {
        if(!Live || (uint)P.owner>=Main.maxPlayers)return false;
        return Collision.CanHitLine(Main.player[P.owner].Center,1,1,target.position,target.width,target.height)?null:false;
    }
    public override bool? Colliding(Rectangle proj,Rectangle box)
    {
        if(!Live)return false;
        for(int k=0;k<=9;k++)
            if(Whalebinder.Touch(box,Swim(Age-k/9f),Mode==2?27:22))return true;
        return false;
    }
    public override void OnHitNPC(NPC target,NPC.HitInfo hit,int damageDone)=>
        WhaleMarks.Add(Vector2.Clamp(P.Center,target.position,target.position+target.Size),
            Towards(P.velocity,Vector2.UnitX),WhaleMarks.Cause.Chip,P.identity*97+target.whoAmI);
    public override void ModifyHitNPC(NPC target,ref NPC.HitModifiers mods)
    {
        if(Mode==2)mods.SourceDamage*=Age<Turn?1.36f:1.57f;
    }
    internal void Conduct(Vector2 goal,int seat)
    {
        if(P.owner!=Main.myPlayer || !Ready)return;
        Begin(goal,seat,true);
        cooldown=91;
    }
    void Begin(Vector2 goal,int seat,bool manual)
    {
        start=P.Center;mark=goal;
        P.ai[0]=0;P.ai[1]=manual?2:1;P.ai[2]=Math.Clamp(seat,0,39);
        P.netUpdate=true;
        Array.Clear(P.localNPCImmunity);
    }
    Vector2 Swim(float tick)
    {
        Vector2 along=Towards(mark-start,new Vector2(Side,0));
        var across=Across(along)*Side;
        float pitch=Math.Clamp(Vector2.Distance(mark,start)*.24f,20,106);
        var perch=start-along*31+across*18;
        if(tick<Launch)
        {
            float pull=Unit(tick/(Launch-1));
            return Vector2.Lerp(start,perch,pull*pull*(3-2*pull));
        }
        if(tick<=Rise)
        {
            float t=Unit((tick-Launch+1)/14);
            t=t-.29f*Sin(Tau*t)/Tau;
            return Vector2.Lerp(perch,mark,t)+across*(pitch*Sin(PI*t));
        }
        if(tick<Turn)
        {
            float u=Unit((tick-Rise)/7);
            return mark+along*(92*Sin(PI*.5f*u))-across*(26*Sin(PI*u));
        }
        float f=Unit((tick-Turn+1)/15);
        f=f-.30f*Sin(Tau*f)/Tau;
        return mark+along*(92-239*f)+across*(42*Sin(Tau*f)*Sin(PI*(f-.38f)));
    }
    public override void AI()
    {
        if((uint)P.owner>=Main.maxPlayers){P.Kill();return;}
        var owner=Main.player[P.owner];
        bool lead=P.owner==Main.myPlayer;
        if(!owner.active || owner.dead || lead&&!owner.HasBuff(ModContent.BuffType<WhaleSingerBond>()))
        {P.Kill();return;}
        P.timeLeft=4;
        if(cooldown>0)cooldown--;
        if(!float.IsFinite(P.ai[0]+P.ai[1]+P.ai[2])||Age<0||Mode is <0 or >2 || Seat is <0 or >39)
        {P.Kill();return;}
        if(Vector2.DistanceSquared(P.Center,owner.Center)>1720*1720)
        {
            P.Center=owner.Center;P.velocity=Vector2.Zero;P.ai[1]=0;P.ai[0]=0;
            if(lead)P.netUpdate=true;
        }
        if(Age>=75 && Mode!=0)
        {
            P.ai[1]=0;P.ai[0]=0;
        }
        if(Mode==0 && lead && Age%9==0)
        {
            var target=Spark.Nearest(owner.Center,745,owner,true);
            if(target!=null)
                Begin(target.Center+Vector2.Clamp(target.velocity*9,new(-75,-58),new(75,58)),Math.Max(0,P.minionPos),false);
        }
        P.ai[0]=Age>=216000?1:Age+1;
        if(Mode!=0 && Age<=Land)
        {
            if(Age==Turn)Array.Clear(P.localNPCImmunity);
            var next=Swim(Age);
            P.velocity=next-P.Center;P.Center=next;
        }
        else
        {
            int seat=Math.Max(0,P.minionPos);
            float f=Main.GameUpdateCount*.045f+seat*1.76f;
            var moor=owner.Center+new Vector2(-owner.direction*(58+seat%4*43+24*Sin(f)),
                owner.gravDir*(-56-seat/4*34+18*Cos(f*.76f)));
            var gap=moor-P.Center;
            var aim=Towards(gap,Vector2.UnitX)*Min(23,gap.Length()*.21f);
            P.velocity=Vector2.Lerp(Vector2.Clamp(P.velocity,new(-21),new(21)),aim,.34f);
            P.Center+=P.velocity;
        }
        if(!Main.dedServ && Live)Lighting.AddLight(P.Center,.10f,.27f,.25f);
    }
    public override bool PreDraw(ref Color lightColor){Paint(Main.spriteBatch,Main.screenPosition);return false;}
    // Rendering only. Eight whales converging on a single knot must not
    // paint eight identical spouts and sixteen white attack cores on it.
    // Keep all actual bodies and all paths. Select a single on-beat crest
    // by arrival, not by draw order. No owner RNG, network or AI writes.
    void Chorus(out int singing,out float near,out bool crest,out bool lift)
    {
        singing=1;near=0;crest=lift=true;
        foreach(var q in Main.ActiveProjectiles)
        {
            if(q.type!=P.type || q.whoAmI==P.whoAmI || q.ModProjectile is not WhaleSinger s)continue;
            float d=Vector2.DistanceSquared(q.Center,P.Center);
            if(d<128*128)
            {
                float u=1-d/(128f*128);
                near+=u*u;
            }
            if(Mode==0 || s.Mode!=Mode || q.owner!=P.owner || Abs(Age-s.Age)>12 ||
               Vector2.DistanceSquared(mark,s.mark)>68*68)continue;
            singing++;
            int earlier=(s.Rise-s.Age)-(Rise-Age);
            bool first=earlier<0 || (earlier==0 && (s.Seat<Seat || s.Seat==Seat && q.identity<P.identity));
            if(!first)continue;
            crest=false;
            if(Vector2.DistanceSquared(start,s.start)<79*79)lift=false;
        }
    }
    // Leave room around this viewer, the end which actually bites next,
    // and the live breakable clasp. The effect is continuous at the edge.
    static float Reserve(Vector2 point,Vector2 viewer,WhaleCable rope)
    {
        float d=Vector2.DistanceSquared(point,viewer);
        if(rope!=null)
        {
            d=Min(d,Vector2.DistanceSquared(point,rope.Reverse?rope.Tip:rope.Head));
            if(rope.Tie>0)d=Min(d,Vector2.DistanceSquared(point,rope.Pin[rope.Tie])*1.6f);
        }
        return .54f+.46f*EaseInOutQuint(Sqrt(d)/164);
    }
    public void Paint(SpriteBatch b,Vector2 camera)
    {
        int key=unchecked(P.identity*457+P.owner*709+0x65331);
        float time=Main.GameUpdateCount/60f;
        var at=P.Center-camera;
        var dir=Live?Towards(P.velocity,Vector2.UnitX):
            Mode!=0 && Age<Launch?Towards(mark-P.Center,Vector2.UnitX):
            Towards(new Vector2(Math.Abs(P.velocity.X)>1?Math.Sign(P.velocity.X):Main.player[P.owner].direction,
                Math.Clamp(P.velocity.Y*.039f,-.36f,.36f)),Vector2.UnitX);
        float phase=time*6.35f+P.minionPos*.74f;
        Chorus(out int choir,out float overlap,out bool crest,out bool lift);
        bool gathered=choir>1;
        bool gilt=Mode==2 && crest;
        var viewer=(uint)Main.myPlayer<Main.maxPlayers?Main.LocalPlayer.Center:Main.player[P.owner].Center;
        WhaleCable serpent=null;
        bool targetInReach=false;
        foreach(var n in Main.ActiveNPCs)
        {
            if(n.ModNPC is Whalebinder s && s.Rope.Ready){serpent=s.Rope;break;}
            if(n.CanBeChasedBy(P) && Vector2.DistanceSquared(n.Center,mark)<745*745)targetInReach=true;
        }
        float group=(choir-1f)/(choir+1f);
        float breath=1-.66f*overlap/(overlap+1.5f);
        float contrast=MathHelper.Lerp(1,Reserve(P.Center,viewer,serpent),Min(1,group*3+overlap*2));
        // During the encounter keep the gold knot exclusive to the snake.
        if(serpent==null && targetInReach && Mode!=0 && Age<=Land+8)
        {
            float response=gathered?Reserve(mark,viewer,null):1;
            float ribbon=(1-(crest?.34f:.74f)*group)*breath;
            float plume=(1-.38f*group)*response;
            Vector2? room=gathered?viewer-camera:null;
            Span<Vector2> wire=stackalloc Vector2[29];
            if(Age<Launch)
            {
                float pull=EaseInCubic(Age/(float)Launch);
                for(int i=0;i<wire.Length;i++)
                    wire[i]=Swim(Launch-1+14*i/(float)(wire.Length-1))-camera;
                WhaleThread.Stream(wire,(13-5*pull)*(1-.18f*group),time,
                    (Mode==2?.53f:.32f)*(.56f+.44f*pull)*(1-.66f*group),0,gilt,true,room);
                if(Seat==0 && gilt)WhaleThread.Knot(mark-camera,58-29*pull,time,.87f*response);
            }
            else
            {
                float fade=EaseInCubic((Age-Land)/8f);
                for(int i=0;i<wire.Length;i++)wire[i]=Swim(Min(Age,Land)-i*.39f)-camera;
                WhaleThread.Stream(wire,(Mode==2?32:24)*(1-(crest?.18f:.42f)*group),time,
                    .72f*(1-fade)*ribbon,fade,gilt,false,room);
                if(lift)WhaleThread.Burst(key,Age-Launch,Swim(Launch-1)-camera,
                    Towards(mark-start,Vector2.UnitX),56-13*group,false,(1-.32f*group)*contrast);
                if(crest)
                {
                    WhaleThread.Burst(key+31,Age-Rise,mark-camera,-Vector2.UnitY,
                        (Mode==2?102:63)*(1-.23f*group),gilt,plume);
                    if(Age>=Rise && Age<Rise+15 && !Glass.Quiet)
                    {
                        float f=(Age-Rise)/15f;
                        TideFX.Stamp(Sigil.WhaleSpout,mark-camera-new Vector2(0,34*EaseOutExpo(f)),new(62,97),
                            .18f*Side,gilt?Gold:WhalePaint.Wake,.84f*plume*(1-EaseInCubic(f)),time*.38f,EaseInCubic(f));
                    }
                }
                if(Live && (crest || overlap<.8f))WhaleThread.Flecks(key,Age,at,dir);
            }
        }
        if(serpent!=null && Live && crest && !Glass.Quiet)
            WhaleThread.Flecks(key,Age,at,dir);
        float reach=(Live?69:58)*(1-(crest?.055f:.16f)*group);
        if(Glass.Quiet)reach*=.87f;
        float intensity=(Live?.97f:.76f)*breath*contrast*(1-(crest?.08f:.31f)*group);
        WhaleThread.Creature(at,dir,reach+3*Sin(phase),phase,intensity,serpent==null && gilt && Live);
    }
}
