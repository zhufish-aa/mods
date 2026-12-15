using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
namespace Aftertides;

public abstract partial class TideLord
{
    partial void HighChandelier(HighTime m)
    {
        int q=MasquePrism.Gate(m.Id,m.Phase,m.Act);
        if(q>=0&&m.Age==m.Q(q))KindleWindow(m.Flow);
    }
    partial void MasqueChandelier(MasqueTime m)
    {
        int q=MasquePrism.Gate(m.Id,m.Phase,m.Act);
        if(q>=0&&m.Age==m.Q(q))KindleWindow(m.Flow);
    }
    void KindleWindow(int side)
    {
        if(!Authority||escaping!=0||!NPC.active||NPC.life<=0)return;
        int first=(Index<<7)|(Phase<<5);
        if(!MasquePrism.Read(first,Tick,out var cue))return;
        var eye=P+X(Math.Clamp(V.X*36,-237,237),Math.Clamp(V.Y*7,-48,48));
        eye+=Index switch{8=>X(83*side,-149),13=>X(0,-131),_=>X(-63*side,-116)};
        int type=ModContent.ProjectileType<MasqueRays>();
        int room=0;
        for(int slot=0;slot<Main.maxProjectiles&&room<=cue.Rays;slot++)
            if(!Main.projectile[slot].active)room++;
        if(room<=cue.Rays)return;
        // The jewel appears over the roots of its rays; the boss mark
        // remains available to the next physically committed charge.
        for(int arm=cue.Rays;arm>=0;arm--){
            float weight=arm==0?1.14f:Index==8?1.03f:Index==13?1.05f:1.075f;
            int damage=Math.Max(8,(int)(D.Contact*.46f*weight*(Main.masterMode?.57f:Expert?.69f:1f)));
            Projectile.NewProjectile(NPC.GetSource_FromAI(),eye,Vector2.Zero,type,damage,1f,
                Main.myPlayer,NPC.whoAmI,first|arm,Tick);
        }
    }
}

// Every spoke is a real, separately phased hostile projectile. No guessed
// view rectangle, client input or future player position affects a shot.
public sealed class MasqueRays : CantataNote
{
    MasquePrism score;
    TideLord keeper;
    int age=-1,waiting,heard;
    Vector2[] spines;
    int Host=>(int)Projectile.ai[0];

    public override string Texture=>"Aftertides/Assets/VFX/CoronaComb";
    public override string Voice=>score.Id switch{
        8=>score.Core?"Daystar":"SolarComb",13=>score.Core?"Rosette":"VoxCaelestis",
        15=>score.Core?"LotusOpal":"WhiteSepal",_=>"Veiled"};
    public override bool Live=>age>=0&&score.Burns(age)&&Held;
    public override bool Warning=>age>=0&&score.Warns(age)&&Held;
    bool Held {
        get {
            if(keeper is null||keeper.NPC==null||!keeper.NPC.active||keeper.NPC.life<=0||
                keeper.NPC.whoAmI!=Host||keeper.NPC.ModNPC!=keeper||keeper.Index!=score.Id)return false;
            var frame=keeper.SprayCue;
            return !frame.away&&frame.phase==score.Stage&&frame.tick>=score.Stamp;
        }
    }
    public override bool? CanDamage()=>Live?null:false;
    public override bool ShouldUpdatePosition()=>false;
    public override void SetStaticDefaults()=>ProjectileID.Sets.DrawScreenCheckFluff[Type]=3150;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=16;
        Projectile.hostile=true;
        Projectile.friendly=false;
        Projectile.ignoreWater=true;
        Projectile.tileCollide=false;
        Projectile.aiStyle=-1;
        Projectile.penetrate=-1;
        Projectile.netImportant=true;
        Projectile.timeLeft=288;
    }
    void AwaitOwner()
    {
        age=-1;
        // A joining client may receive a projectile a few frames before
        // the associated actor update. Never allow an unbound impact.
        if(Main.netMode!=NetmodeID.MultiplayerClient||++waiting>45)Projectile.Kill();
    }
    public override void AI()
    {
        int who=Host;
        if((uint)who>=Main.maxNPCs||who!=Projectile.ai[0]||
            Main.netMode==NetmodeID.Server&&Projectile.owner!=Main.maxPlayers||
            !float.IsFinite(Projectile.Center.X+Projectile.Center.Y)||
            Projectile.velocity!=Vector2.Zero||
            !MasquePrism.Read(Projectile.ai[1],Projectile.ai[2],out var prism)||
            keeper!=null&&prism!=score){Projectile.Kill();return;}
        if(Main.npc[who] is not {active:true,life:>0} npc){
            if(keeper!=null)Projectile.Kill();else AwaitOwner();
            return;
        }
        if(npc.ModNPC is not TideLord actor||actor.Index!=prism.Id||
            npc.IsABestiaryIconDummy||keeper!=null&&keeper!=actor){Projectile.Kill();return;}
        var cue=actor.SprayCue;
        if(cue.away||cue.phase>prism.Stage){Projectile.Kill();return;}
        if(cue.phase!=prism.Stage||cue.tick<prism.Stamp){AwaitOwner();return;}
        age=cue.tick-prism.Stamp;
        if(age>=prism.Gone){Projectile.Kill();return;}
        score=prism;keeper=actor;
        if(!score.Core){
            spines??=new Vector2[MasquePrism.Steps+1];
            score.Beam(Projectile.Center,age,spines);
        }else if(!Main.dedServ){
            // Sound belongs to the shared jewel, not to every glint along it.
            for(int j=0;j<3;j++){
                if(age!=score.Q(8+2*j)||(heard&(1<<j))!=0)continue;
                heard|=1<<j;
                var sound=j==0?Soundboard.Call(score.Id):Soundboard.Touch(score.Id==8?1:score.Id==13?2:3);
                sound.PitchVariance=0;
                sound.Pitch=score.Id switch{8=>-.29f+j*.22f,13=>j==0?-.41f:j==1?-.08f:.17f,_=>.29f-.24f*j};
                sound.Volume=j==0?.68f:.43f;
                SoundEngine.PlaySound(sound,Projectile.Center);
            }
        }
        if(!Main.dedServ&&age>=score.Wind){
            float a=score.Core?(score.Burns(age)?1.08f:.6f):.32f;
            var light=new Vector3(a,a*.69f,a*(score.Id==8?.26f:.5f));
            if(score.Core)Lighting.AddLight(Projectile.Center,light);
            else if(score.Burns(age))for(int j=4;j<22;j+=5)Lighting.AddLight(spines[j],light);
        }
    }
    public override bool? Colliding(Rectangle hitbox,Rectangle target)
    {
        if(!Live)return false;
        float width=score.Width(age),pad=width*.5f;
        var ul=target.TopLeft();
        if(score.Core){
            var p=Projectile.Center;
            var close=Vector2.Clamp(p,ul,ul+target.Size());
            return Vector2.DistanceSquared(close,p)<=pad*pad;
        }
        float left=target.Left-pad,right=target.Right+pad,top=target.Top-pad,bottom=target.Bottom+pad;
        var size=target.Size();
        float along=0;
        var a=spines[0];
        for(int j=1;j<spines.Length;j++){
            var b=spines[j];
            if(!(a.X<left&&b.X<left||a.X>right&&b.X>right||a.Y<top&&b.Y<top||a.Y>bottom&&b.Y>bottom)&&
                Collision.CheckAABBvLineCollision(ul,size,a,b,width,ref along))return true;
            a=b;
        }
        return false;
    }
    internal override void Protect(Vector2 camera)
    {
        if(!Live&&!Warning)return;
        float shell=score.Width(age)*.5f+11;
        if(score.Core){CuePocket.Eye(Projectile.Center-camera,shell,Live?.97f:.68f);return;}
        for(int i=1;i<spines.Length;i++)CuePocket.Guard(spines[i-1]-camera,spines[i]-camera,shell,Live?.95f:.7f);
    }
    public override void OnHitPlayer(Player target,Player.HurtInfo info)
    {
        if(!Live||!SurgeFragments.Watches(target.whoAmI))return;
        var launch=target.Center-Projectile.Center;
        if(launch.LengthSquared()<.01f)launch=-Vector2.UnitY;
        SurgeFragments.Spawn(target.Center,Vector2.Normalize(launch)*8,score.Id,SurgeFragments.Hit,Host);
    }
    public override bool PreDraw(ref Color lightColor)
    {
        if(age>=0&&Held&&age>=score.Wind&&age<score.Gone)
            Surge.Heliophore(Projectile,score,age,spines,Main.screenPosition);
        return false;
    }
}
