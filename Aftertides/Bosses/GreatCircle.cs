using Microsoft.Xna.Framework;
using System;
using System.IO;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.SunMark;
using static Aftertides.VFXEasing;

namespace Aftertides;

// The drawn sheet, player collision and the passage wake all read this
// path. Position is derived from the score rather than velocity integration.
public sealed partial class GreatCircle : CantataNote
{
    int owner,phase,release,call,life,age;
    float turn;
    Vector2 dock,course;
    bool bound;
    int Host=>(int)Projectile.ai[0];
    SunMark Instrument=>(SunMark)(int)Projectile.ai[1];
    int VoiceId=>(int)Projectile.ai[2];
    bool Longbow=>Instrument is SunMark.Northglass or SunMark.Watch or SunMark.Halo or SunMark.Lantern;
    bool Facsimile=>Instrument is SunMark.Sail;
    int Gauge=>Instrument switch{
        SunMark.Northglass=>42,SunMark.Watch=>60,SunMark.Halo=>55,SunMark.Lantern=>42,SunMark.Koi=>57,SunMark.Groundburst=>41,
        SunMark.Shoal=>23,SunMark.Quill=>19,SunMark.Sail=>42,_=>16};
    int Span=>Instrument switch{SunMark.Koi or SunMark.Groundburst=>26,SunMark.Northglass or SunMark.Halo or SunMark.Watch or SunMark.Lantern=>23,_=>13};
    public override string Texture=>"Aftertides/Assets/FX/Seed";
    public override string Voice=>Instrument.ToString();
    public override bool Clearable=>Live&&!Longbow&&!Facsimile&&Instrument is not (SunMark.Koi or SunMark.Groundburst or SunMark.Shelter);
    public override bool Live=>bound&&!Facsimile&&age>=0&&age<life;
    public override bool Warning=>bound&&age>=-call&&age<0;
    public override bool? CanDamage()=>Live?null:false;
    public override bool ShouldUpdatePosition()=>false;
    public override void SetStaticDefaults(){ProjectileID.Sets.DrawScreenCheckFluff[Type]=2500;}
    public override void SetDefaults(){
        Projectile.width=Projectile.height=16;Projectile.timeLeft=640;
        Projectile.friendly=false;Projectile.hostile=true;
        Projectile.aiStyle=-1;Projectile.tileCollide=false;Projectile.ignoreWater=true;
        Projectile.penetrate=-1;Projectile.netImportant=true;
    }
    internal void Prime(int id,int part,int stamp,int wind,int span,Vector2 p,Vector2 v,float curve){
        owner=id;phase=part;release=stamp;call=wind;life=span;
        age=-wind;dock=p;course=v;turn=curve;bound=true;
        Projectile.Resize(Gauge,Gauge);
        Projectile.netUpdate=true;
    }
    public override void SendExtraAI(BinaryWriter w){
        w.Write(bound);if(!bound)return;
        w.Write((byte)owner);w.Write((byte)phase);w.Write(release);
        w.Write((byte)call);w.Write((byte)life);w.WriteVector2(dock);w.WriteVector2(course);
        w.Write(turn);w.Write((short)age);
    }
    public override void ReceiveExtraAI(BinaryReader r){
        if(!r.ReadBoolean())return;
        int id=r.ReadByte(),part=r.ReadByte(),stamp=r.ReadInt32(),wind=r.ReadByte(),span=r.ReadByte();
        var origin=r.ReadVector2();var axis=r.ReadVector2();float rotation=r.ReadSingle();int t=r.ReadInt16();
        if(Main.netMode==NetmodeID.Server||id is <16 or >18||part>2||stamp is <0 or >3600000||
           wind>128||span is <1 or >230||t is < -147 or >284||
           !float.IsFinite(origin.X+origin.Y+axis.X+axis.Y+rotation)||Abs(rotation)>6||
           axis.LengthSquared()>4||VoiceId is < -64 or >64||(int)Instrument>(int)SunMark.Spindrift)return;
        Prime(id,part,stamp,wind,span,origin,axis,rotation);
        age=t;Projectile.netUpdate=false;
    }
    internal static Vector2 Race(int t,int side,float tilt){
        float a=t/94f;
        return new Vector2(side*(1730*a-865),side*tilt*(151*Cos(Tau*a)+56*Sin(Tau*2*a)));
    }
    Vector2 From(Vector2 v)=>new Vector2(-v.Y,v.X);
    Vector2 Figure(int t){
        if(Instrument==SunMark.Koi)return dock+Race(t,VoiceId,turn);
        if(t<=0)return dock;
        var normal=From(course);
        switch(Instrument){
            case SunMark.Bearing:
                return dock+course.RotatedBy(turn*Sin(t*.029f))*(t*(9.11f+.026f*t));
            case SunMark.Quill:
                return dock+course.RotatedBy(turn*Cos(t*.071f))*(t*(10.23f+.033f*t));
            case SunMark.Crosswind:
                return dock+course*(t*12.52f)+normal*(23*turn*Sin(t*.051f));
            case SunMark.Westward:
                return dock+course.RotatedBy(turn*Sin(t*.037f))*(t*12.8f);
            case SunMark.Coal:
                return dock+course*(t*(8.8f+t*.048f))+normal*(turn*Sin(t*.074f));
            case SunMark.Groundburst:
                var foot=dock+course*(t*(15.1f-.025f*t))+new Vector2(0,18);
                return TideLord.ShoreFloor(foot)-new Vector2(0,18);
            case SunMark.Shoal:
                return dock+course*(t*(6.8f+.041f*t))+normal*(turn*Min(t,32)*8*Sin(t*.086f));
            case SunMark.Scale:
                return dock+course.RotatedBy(turn*Sin(t*.052f))*(t*13.05f);
            case SunMark.Sunfire:
                return dock+course.RotatedBy(turn*Sin(t*.038f))*(t*(9.31f+.024f*t));
            case SunMark.Spindrift:
                return dock+course.RotatedBy(turn*.64f*Log(1+t*.073f))*(t*(8.3f+.035f*t));
            default:return dock;
        }
    }
    Vector2 Bow(int t,float u){
        float f=Unit(t/(float)Math.Max(1,life-1));
        if(Facsimile)return dock+course*(u*1776-888);
        float q=Instrument switch{
            SunMark.Watch or SunMark.Lantern=>.5f-.5f*Cos(PI*f),
            SunMark.Halo=>.13f*Sin(PI*f)+.87f*f,
            _=>EaseInOutQuint(f)
        };
        float pre=age<0&&Instrument==SunMark.Northglass?(1-EaseInOutQuint((age+call)/(float)Math.Max(1,call-15)))*-.184f*Sign(turn):0;
        return dock+course.RotatedBy(turn*q+pre)*(u*(Instrument==SunMark.Lantern?1560:2075));
    }
    public override void AI(){
        if(!bound){
            if(Main.netMode!=NetmodeID.MultiplayerClient||Projectile.timeLeft<616)Projectile.Kill();
            return;
        }
        if((uint)Host>=Main.maxNPCs||!Main.npc[Host].active||Main.npc[Host].ModNPC is not TideLord lord||lord.Index!=owner){
            Projectile.Kill();return;
        }
        var n=Main.npc[Host];
        if((int)n.ai[1]!=phase||n.ai[0]<1){
            if(Main.netMode==NetmodeID.MultiplayerClient&&phase>n.ai[1]&&Projectile.timeLeft>600){age=-call-1;return;}
            Projectile.Kill();return;
        }
        age=(int)n.ai[0]-2-release;
        if(age>=life+Span||age< -call-31){Projectile.Kill();return;}
        if(Instrument==SunMark.Watch&&age<life)dock=lord.BeaconPin();
        if(Instrument==SunMark.Shelter)dock=n.Bottom;
        if(Longbow||Facsimile){
            Projectile.Center=Bow(age,.37f);Projectile.velocity=Vector2.Zero;
        }else{
            Projectile.Center=Figure(age);Projectile.velocity=Projectile.Center-Figure(age-1);
        }
        if(!Main.dedServ&&owner==17&&Live&&Longbow){
            var start=Bow(age,0);
            var end=Bow(age,1);
            var step=(end-start).SafeNormalize(course)*52;
            float flash=.41f+.45f*Exp(-age*.28f);
            for(int j=0;j*52<(end-start).Length();j++)
                Lighting.AddLight(start+j*step,new Vector3(1,.55f,.13f)*flash);
        }
        else if(!Main.dedServ&&Live&&((Projectile.identity+age)&3)==0)
            Lighting.AddLight(Projectile.Center,Cold?new Vector3(.08f,.25f,.43f):new Vector3(.41f,.21f,.036f));
    }
    public override bool? Colliding(Rectangle hitbox,Rectangle box){
        if(!Live)return false;
        float z=0;
        if(Instrument==SunMark.Shelter){
            Vector2 at=box.Center.ToVector2()-dock;
            return Abs(at.X)<=CurtainWidth&&Abs(at.Y)<=CurtainHeight&&
                (Abs(at.X)>ShadeWidth||at.Y < -ArchHeight-ArchRise*Sqrt(Max(0,1-at.X*at.X/(ShadeWidth*ShadeWidth))));
        }
        if(Longbow)return Collision.CheckAABBvLineCollision(box.TopLeft(),box.Size(),Bow(age,0),Bow(age,1),Gauge,ref z);
        if(Instrument==SunMark.Koi){
            for(int j=0;j<6;j++){
                if(Collision.CheckAABBvLineCollision(box.TopLeft(),box.Size(),Figure(age-j),Figure(age-j-1),Gauge-j*6,ref z))return true;
            }
        }
        return hitbox.Intersects(box)||Collision.CheckAABBvLineCollision(box.TopLeft(),box.Size(),Figure(age-1),Figure(age),Gauge,ref z);
    }
    public int Contour(Span<Vector2> marks){
        if(!Live&&!Warning||marks.Length<2)return 0;
        if(Longbow||Facsimile){marks[0]=Bow(age,0);marks[1]=Bow(age,1);return 2;}
        marks[0]=Projectile.Center;return 1;
    }
    internal override void Protect(Vector2 camera){
        if(!Live&&!Warning)return;
        if(Longbow||Facsimile)CuePocket.Guard(Bow(age,0)-camera,Bow(age,1)-camera,Gauge+18,Live?.96f:.59f);
        else base.Protect(camera);
    }
    public override bool PreDraw(ref Color lightColor){
        if(bound&&age>=-call)Engrave(Main.screenPosition);
        return false;
    }
}
