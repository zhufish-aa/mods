using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using static System.MathF;
namespace Aftertides;
public enum EchoMode {Bolt,Arc,Crest,Wave,Lance,Tell,Beam,Curl,Turn,Hunt,Ember,Orbit,Bud,Reverse,Compass,Scallop,Corona,Fanwing}

public sealed partial class Echo:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/FX/Seed";
    int Age;
    int Owner=>(int)Projectile.ai[0];
    EchoMode Kind=>(EchoMode)(int)Projectile.ai[1];
    float Trait=>Projectile.ai[2];
    Vector2 home, shot;
    int index=-1;
    bool started;
    int Clock => Kind switch {EchoMode.Lance=>(int)Trait,EchoMode.Compass=>47,EchoMode.Beam=>46,EchoMode.Tell or EchoMode.Crest=>(int)Trait,_=>0};
    bool Laser=>Kind is EchoMode.Beam or EchoMode.Compass;
    bool Quiet=>MasqueRest?true:HighRest?true:Kind is EchoMode.Tell or EchoMode.Crest||Age<Clock||
        Kind==EchoMode.Orbit&&Age<36||Kind==EchoMode.Bud&&Age<43||Age<5;
    public override void SetStaticDefaults()
    {
        ProjectileID.Sets.TrailCacheLength[Type]=10;
        ProjectileID.Sets.TrailingMode[Type]=0;
        // A player may be in a 1270 px lane while its emitter is outside the viewport.
        ProjectileID.Sets.DrawScreenCheckFluff[Type]=1350;
    }
    public override void SetDefaults()
    {
        Projectile.width=14;Projectile.height=14;Projectile.hostile=true;Projectile.friendly=false;
        Projectile.tileCollide=false;Projectile.ignoreWater=true;Projectile.timeLeft=220;Projectile.penetrate=-1;
        Projectile.aiStyle=-1;Projectile.netImportant=true;
    }
    public override bool? CanDamage()=>!started||Quiet?false:null;
    internal bool Answerable(int boss)
        => started&&Owner==boss&&!Quiet&&!Laser&&Kind!=EchoMode.Bud&&Projectile.hostile&&Projectile.damage>0;
    public override bool ShouldUpdatePosition()=>false;
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write(started);
        if(!started)return;
        w.Write((short)Age);w.Write((short)Projectile.timeLeft);
        w.Write(home.X);w.Write(home.Y);w.Write(shot.X);w.Write(shot.Y);w.Write((byte)index);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        started=r.ReadBoolean(); if(!started)return;
        Age=r.ReadInt16();Projectile.timeLeft=r.ReadInt16();
        home=new(r.ReadSingle(),r.ReadSingle());shot=new(r.ReadSingle(),r.ReadSingle());index=r.ReadByte();
    }
    float Bearing()
    {
        float a=shot.ToRotation();
        if(Kind==EchoMode.Compass)return a+Trait*MathHelper.SmoothStep(0,1,MathHelper.Clamp((Age-20)/18f,0,1));
        return a+Trait*MathHelper.Clamp((Age-Clock)/40f,0,1);
    }
    public override bool? Colliding(Rectangle hitbox,Rectangle target)
    {
        if(!Laser)return null;
        float p=0;
        return Collision.CheckAABBvLineCollision(target.TopLeft(),target.Size(),Projectile.Center,
            Projectile.Center+Bearing().ToRotationVector2()*1270,12f,ref p);
    }
    public override void AI()
    {
        if((uint)Owner>=Main.maxNPCs||!Main.npc[Owner].active|| Main.npc[Owner].ModNPC is not TideLord boss ||
           started&&boss.Index!=index){ Projectile.Kill();return;}
        var body=Main.npc[Owner];
        if(!started){
            index=boss.Index;home=Projectile.Center;shot=Projectile.velocity;started=true;
            Projectile.timeLeft=Kind switch {
                EchoMode.Tell or EchoMode.Crest=>Clock,
                EchoMode.Beam or EchoMode.Compass=>Clock+(Main.expertMode?36:32),
                EchoMode.Lance=>Clock+140, EchoMode.Orbit=>183,
                EchoMode.Bud=>73, EchoMode.Reverse=>(int)Trait*2+42,
                EchoMode.Wave=>160, EchoMode.Curl=>178, _=>180
            };
            SetOpeningLife();
            SetHighLife();
            SetMasqueLife();
        }
        Age++;
        ref Vector2 v=ref Projectile.velocity;
        bool integrate=true;
        if(StepOpening()||StepHigh()||StepMasque())integrate=false;
        else switch(Kind){
            case EchoMode.Lance:
                if(Age<Clock)integrate=false;
                if(Age==Clock&&SurgeFragments.Observe)SurgeFragments.Spawn(home,v,index,SurgeFragments.Fire,Owner);
                break;
            case EchoMode.Tell:
                integrate=false;Projectile.Center=body.Center;v=boss.CastLine;break;
            case EchoMode.Crest:case EchoMode.Beam:case EchoMode.Compass:
                integrate=false;
                if(Age==Clock&&Laser&&SurgeFragments.Observe)
                    SurgeFragments.Spawn(home,Bearing().ToRotationVector2(),index,SurgeFragments.Fire,Owner);
                break;
            case EchoMode.Arc:v.Y=Min(14,v.Y+Trait);break;
            case EchoMode.Curl:v=v.RotatedBy(Trait);break;
            case EchoMode.Wave:
                integrate=false;
                Projectile.Center=home+shot*Age+shot.SafeNormalize(Vector2.UnitX).RotatedBy(PI/2)*(Trait*Sin(Age*.12f));break;
            case EchoMode.Turn:
                if(Age==37&&body.HasValidTarget) v=Vector2.Lerp(v,(Main.player[body.target].Center-Projectile.Center).SafeNormalize(Vector2.UnitY)*v.Length(),.65f);
                if(Age>37&&Age<62)v*=1.012f;
                break;
            case EchoMode.Hunt:
                if(Age<=(int)Trait&&body.HasValidTarget){
                    var to=Main.player[body.target].Center-Projectile.Center;
                    if(to.LengthSquared()>1024)v=v.ToRotation().AngleTowards(to.ToRotation(),.022f).ToRotationVector2()*v.Length();
                }
                break;
            case EchoMode.Ember:if(Age<54)v*=1.006f;break;
            case EchoMode.Reverse:
                if(Age>=(int)Trait&&Age<(int)Trait+24)integrate=false;
                if(Age==(int)Trait+24)v=-shot;
                break;
            case EchoMode.Orbit:
                if(Age<78){
                    integrate=false;
                    float a=shot.ToRotation()+Age*.047f*Trait;
                    var d=a.ToRotationVector2();
                    Projectile.Center=body.Center+d*(56f+Min(113f,Age*3.4f));
                    v=d.RotatedBy(Trait*.32f)*shot.Length();
                }
                break;
            case EchoMode.Bud:
                v*=.978f;
                if(Age==70) {
                    if(SurgeFragments.Observe)SurgeFragments.Spawn(Projectile.Center,shot,index,SurgeFragments.Break,Owner);
                    if(Main.netMode!=NetmodeID.MultiplayerClient){
                        int n=Math.Clamp((int)Trait,3,10);
                        for(int j=0;j<n;j++){
                            var dir=(shot.ToRotation()+j*Tau/n).ToRotationVector2();
                            Projectile.NewProjectile(Projectile.GetSource_FromAI(),Projectile.Center,dir*(5.4f+index*.095f),Type,
                                Projectile.damage,1,Main.myPlayer,Owner,(int)EchoMode.Curl,(j%2==0?.006f:-.006f));
                        }
                    }
                    Projectile.Kill();return;
                }
                break;
        }
        if(integrate)Projectile.Center+=v;
        if(index==13&&Kind==EchoMode.Beam)SyncPipe();
        Projectile.rotation=v.ToRotation();
        if(!Main.dedServ&&Age%3==0) Lighting.AddLight(Projectile.Center,Atlas.Data[index].Pearl.ToVector3()*((Quiet?.13f:.22f)*(.65f+.35f*Glass.Flash)));
    }
    public override void OnHitPlayer(Player target,Player.HurtInfo info)
    {
        if(SurgeFragments.Watches(target.whoAmI)&&started&&(uint)index<Atlas.Count)
            SurgeFragments.Spawn(target.Center,Laser?Bearing().ToRotationVector2():Projectile.velocity,
                index,SurgeFragments.Hit,Owner);
    }
    // Only the frothing sheath may go behind an actor. The continuous core
    // is submitted by PreDraw at the same bearing and is never occluded.
    internal void Backdrop(Vector2 camera)
    {
        if(!started||(uint)index>=Atlas.Count||!Laser||pipe?.IsAlive()==true)return;
        Surge.LaneBack(Projectile.Center-camera,Bearing().ToRotationVector2(),index,Age,Clock,
            Quiet,MathHelper.Clamp(Projectile.timeLeft/11f,.12f,1),Projectile.identity);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if(!started||(uint)index>=Atlas.Count||pipe?.IsAlive()==true)return false;
        var b=Main.spriteBatch;
        var pos=Projectile.Center-Main.screenPosition;
        float fade=MathHelper.Clamp(Projectile.timeLeft/11f,.12f,1);
        if(Kind==EchoMode.Tell&&Main.npc[Owner].ModNPC is TideLord caster)
            Surge.Keel(b,pos,Projectile.velocity,index,caster.Keel,Age,Clock,caster.ForecastLength);
        else if(Laser)
        {
            var d=Bearing().ToRotationVector2();
            if(Kind==EchoMode.Beam&&MathF.Abs(Trait)>.1f&&Age<Clock)
                Surge.Sweep(b,pos,d,index,Trait*(Main.expertMode?.875f:.775f),Age/(float)Clock);
            Surge.Lane(b,pos,d,index,Kind,Age,Clock,Quiet,fade,Projectile.identity);
        }
        else if(Kind==EchoMode.Crest)
            Surge.Landing(b,pos,index,Age,Clock);
        else if(HighVoice)DrawHigh();
        else if(MasqueVoice)DrawMasque();
        else if(Pitched&&DrawBroadside(pos))return false;
        else if(Pitched&&Age<Clock)
            Surge.OpeningLead(Projectile,index,pos,shot,Age,Clock);
        else if(Kind==EchoMode.Lance&&Age<Clock)
            Surge.Load(b,pos,shot,index,Age,Clock,Projectile.identity);
        else
            Surge.Moving(b,Projectile,index,Kind,Age,Trait,shot,Quiet,fade,home-Main.screenPosition);
        return false;
    }
}
