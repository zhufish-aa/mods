using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Audio;
using static System.MathF;

namespace Aftertides;

public abstract partial class TideLord
{
    LowCall invitation;
    internal LowCall Call=>invitation!=null&&invitation.Projectile.active&&
        ReferenceEquals(invitation.Projectile.ModProjectile,invitation)&&invitation.Belongs(this)
        ?invitation:null;

    // A client only reconstructs a hand-off. It never proposes an answer, a
    // projectile, a player, a position or a change to an incoming attack.
    internal bool Attend(LowCall incoming)
    {
        if(!Authority&&(Call==null||incoming.Born>invitation.Born))invitation=incoming;
        return ReferenceEquals(invitation,incoming);
    }
    void Invite(Vector2 where)
    {
        if(!Authority||!NPC.HasValidTarget||Index is not (0 or 1 or 2 or 4))return;
        int packed=Index|(Phase<<3)|(NPC.target<<5);
        int slot=Projectile.NewProjectile(NPC.GetSource_FromAI(),where,Vector2.Zero,
            ModContent.ProjectileType<LowCall>(),0,0,Main.myPlayer,NPC.whoAmI,packed,Tick);
        if((uint)slot>=Main.maxProjectiles||Main.projectile[slot].ModProjectile is not LowCall score)return;
        invitation=score;
        score.Seat(P);
    }
}

// Harmless, server-owned recital. One fixed player receives the invitation;
// the result belongs to the party. It can alter only the unannounced phrase.
// ai[]: host slot, packed boss/stage/soloist, host clock at the invitation.
public sealed class LowCall:ModProjectile
{
    public override string Texture=>"Aftertides/Assets/FX/Seed";
    internal int Id=>(int)Projectile.ai[1]&7;
    internal int Phase=>((int)Projectile.ai[1]>>3)&3;
    int Soloist=>(int)Projectile.ai[1]>>5;
    internal int Born=>(int)Projectile.ai[2];
    int Owner=>(int)Projectile.ai[0];
    internal Vector2 Home=>Projectile.Center;
    internal int Age{get;private set;}
    internal int Answer{get;private set;}
    internal Vector2 Spot{get;private set;}
    int when=-1,streak,heard;
    Vector2 previous;
    internal int Since=>when<0?-1:Age-when;
    internal int Rest{
        get{
            if(Id==4&&Answer!=0)return Born+116;
            if(Id!=1||Answer==0)return -1;
            int first=((Born/560+Phase)&1)==0?-1:1;
            return Born+90+(first==Answer?0:Phase==0?30:28);
        }
    }
    int Limit=>Id switch{0=>82,1=>163,2=>224,4=>180,_=>-1};

    public override void SetStaticDefaults()=>ProjectileID.Sets.DrawScreenCheckFluff[Type]=1600;
    public override void SetDefaults()
    {
        Projectile.width=Projectile.height=10;
        Projectile.hostile=Projectile.friendly=Projectile.tileCollide=false;
        Projectile.netImportant=Projectile.ignoreWater=true;
        Projectile.aiStyle=-1;Projectile.penetrate=-1;Projectile.timeLeft=360;
    }
    public override bool ShouldUpdatePosition()=>false;
    public override bool? CanDamage()=>false;
    internal void Seat(Vector2 start)=>previous=start;

    internal bool Belongs(TideLord lord)
    {
        if(Limit<0||lord.Index!=Id||lord.NPC.whoAmI!=Owner||!lord.NPC.active||lord.NPC.life<=0)return false;
        var host=lord.SprayCue;
        int age=host.tick-Born;
        return !host.away&&host.phase==Phase&&Born>0&&age>=0&&age<=Limit;
    }
    TideLord Host()
    {
        if((uint)Owner>=Main.maxNPCs||Main.npc[Owner]?.ModNPC is not TideLord lord)return null;
        return Belongs(lord)&&lord.Attend(this)?lord:null;
    }
    public override void SendExtraAI(BinaryWriter w)
    {
        w.Write((sbyte)Answer);w.Write((short)when);
        w.Write(Spot.X);w.Write(Spot.Y);
    }
    public override void ReceiveExtraAI(BinaryReader r)
    {
        int side=r.ReadSByte(),at=r.ReadInt16();
        Vector2 hit=new(r.ReadSingle(),r.ReadSingle());
        if(Main.netMode!=NetmodeID.MultiplayerClient||Answer!=0||
            Abs(side)!=1||at<0||at>Limit||!float.IsFinite(hit.X+hit.Y))return;
        Answer=side;when=at;Spot=hit;
    }
    public override void AI()
    {
        bool server=Main.netMode!=NetmodeID.MultiplayerClient;
        var lord=Host();
        if(lord==null||(uint)Soloist>=Main.maxPlayers){
            if(server)Projectile.Kill();
            return;
        }
        Age=lord.SprayCue.tick-Born;
        if(server&&Answer==0){
            var player=Main.player[Soloist];
            if(player is not {active:true}||player.dead||player.ghost){
                Projectile.Kill();
                return;
            }
            Vector2 step=player.Center-previous;
            previous=player.Center;
            if(step.LengthSquared()>96*96||!float.IsFinite(step.X+step.Y)){streak=0;return;}
            Listen(lord,player,step);
        }
        if(!Main.dedServ&&Since>=0)Sound(lord);
    }
    void Accept(int bank,Vector2 here)
    {
        Answer=bank;when=Age;Spot=here;
        Projectile.netUpdate=true;
    }

    // Clapper and lantern are physical destinations shared by camera and
    // judgement. Neither player collision nor the background is moved.
    internal Vector2 Handle(int side)
    {
        if(Id==0)return new ReturnChime(Age,Home).End(side);
        float pendulum=(Age+side*8)*PI/(Phase==0?45.38f:40.60f);
        return Home+new Vector2(side*(113+9*Sin(pendulum)),-26+7*Cos(pendulum*2));
    }
    void Listen(TideLord lord,Player player,Vector2 step)
    {
        Vector2 at=player.Center;
        int side=at.X<Home.X?-1:1;
        switch(Id){
            // f108..123. Close BEFORE the backwash's forecast at f124.
            // Alternating banks, not a second threat deleted mid-flight.
            case 0:
                if(Age>41)return;
                if(Abs(step.Y)>.7f)streak=6;
                else if(streak>0)streak--;
                if(streak==0||player.immune)return;
                var chime=new ReturnChime(Age,Home);
                if(chime.Within(side,at))Accept(side,chime.End(side));
                break;
            // A hand-off needs a real approach; merely hovering in place above
            // one of the lights does not collect a distant mirror image.
            case 1:
                if(Age is <7 or >47)return;
                if(Abs(step.X)>.65f)streak=5;
                else if(streak>0)streak--;
                var wick=Handle(side);
                if(streak>0&&Abs(at.X-wick.X)<32&&Abs(at.Y-wick.Y)<61)
                    Accept(side,wick);
                break;
            // Cross in counter-motion. A dash along the bird's wake or a
            // contact hidden by immunity is not a successful passage.
            case 2:
                if(Age is <32 or >64)return;
                var bird=lord.NPC;
                var axis=bird.velocity.SafeNormalize(Vector2.UnitX);
                var delta=at-bird.Center;
                float along=Vector2.Dot(delta,axis);
                float cross=axis.X*delta.Y-axis.Y*delta.X;
                float room=lord.Keel+Abs(axis.X)*player.height*.5f+Abs(axis.Y)*player.width*.5f+5;
                bool opposing=!player.immune&&step.X*Math.Sign(axis.X)<-.67f;
                bool clear=Abs(cross)>=room&&Abs(cross)<room+104;
                if(opposing&&clear&&along is >-45 and <134)streak++;
                else streak=0;
                if(streak>=3&&along is <=9 and >-45)
                    Accept(cross>0?1:-1,at);
                break;
            case 4:
                // The actual seal must have been approached and occupied by
                // the invited player at lock. Only the moving keel can break
                // it. An approach, a shader crossing, or immunity cannot win.
                if(Age<=36){
                    if(Age>=6&&Abs(at.X-Home.X)<41&&Abs(at.Y-Home.Y)<50)streak++;
                    else streak=0;
                    return;
                }
                if(Age is <81 or >90||streak<2||!lord.SprayCue.rush||player.immune)return;
                float depth=lord.Keel;
                if(Vector2.DistanceSquared(lord.NPC.Center,Home)<=(depth+13)*(depth+13)&&
                    Vector2.DistanceSquared(at,Home)>(depth+39)*(depth+39)){
                    int bank=new FurnaceRun(Born,Phase,Home).Hand;
                    Accept(bank,Home);
                }
                break;
        }
    }

    // Recital pitches use the existing struck glass (A4 and D4). The reply
    // starts on the player's action, not an assumed audio mixer cursor. Its
    // later intervals follow the phase's written subdivisions (60 Hz, nearest
    // tick); corrections and late joins never replay earlier notes.
    internal int AnswerBeat(int part)
    {
        int bpm=Id switch{0=>Phase==0?144:154,1=>Phase==0?119:133,
            2=>Phase==0?153:171,_=>Phase==0?160:176};
        int units=(Id,part) switch{
            (_,0)=>0,(0,1)=>3,(1,1)=>2,(1,2)=>6,(2,1)=>4,(2,2)=>8,
            (4,1)=>8,_=>100
        };
        return (int)Round(900f*units/bpm);
    }
    void Sound(TideLord lord)
    {
        for(int j=0;j<3;j++){
            if((heard&(1<<j))!=0)continue;
            int lateness=Since-AnswerBeat(j);
            if(lateness<0)continue;
            heard|=1<<j;
            if(lateness>3)continue;
            int pitch=Id switch{
                0=>j==0?(Answer<0?62:69):(Answer<0?69:74),
                1=>j==0?71:j==1?(Answer<0?74:78):71,
                2=>j==0?64:j==1?69:71,
                _=>j==0?63:50
            };
            bool low=pitch<=65;
            var note=new SoundStyle(low?"Aftertides/Sounds/Mote1":"Aftertides/Sounds/Mote3"){
                Pitch=(pitch-(low?62:69))/12f,PitchVariance=0,Volume=j==0?.28f:.205f,
                MaxInstances=2,SoundLimitBehavior=SoundLimitBehavior.ReplaceOldest
            };
            SoundEngine.PlaySound(note,j==0?Spot:Vector2.Lerp(Spot,lord.NPC.Center,.38f*j));
        }
    }
    public override bool PreDraw(ref Color lightColor)
    {
        var lord=Host();
        if(lord!=null&&Age==lord.SprayCue.tick-Born)
            Surge.LowRecital(this,lord,Main.screenPosition);
        return false;
    }
}
