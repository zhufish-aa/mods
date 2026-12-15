using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.Audio;
using Terraria.ModLoader;
using static System.MathF;

namespace Aftertides;

public abstract partial class TideLord
{
    // One soloist per phrase, sampled by the authority. A slot cannot be
    // adopted by a different player after a disconnect, portal or death.
    int cantorPart=-1,cantorStage=-1,cantorAnswer,cantorAt=-1,cantorSince=-1;
    int cantorSide,cantorGravity=1,cantorHold;
    bool cantorLost;
    Vector2 cantorPrint,cantorLast,cantorStill,cantorAnswerAt,cantorFrom;
    Player cantorSolo;
    int cantorStampMask;
    Vector2 firstPrint,secondPrint,thirdPrint,fourthPrint;
    int heardPart=-1,heardStage=-1;
    internal static bool CanticleDoor(int id,int tick,int phase)
        =>tick>0&&CanticleTime.Read(id,phase,tick).Ask;
    internal static bool CanticleBeat(int id,int tick,int phase)
        =>tick>0&&CanticleTime.Read(id,phase,tick).Major;
    internal bool CanticleAnswered=>cantorAnswer!=0&&cantorStage==Phase;
    internal int CanticleRest {
        get{
            if(!CanticleAnswered||cantorPart<0)return -1;
            var m=CanticleTime.Read(Index,Phase,Tick-1);
            if(m.Part!=cantorPart)return -1;
            if(Index==12&&m.Act==1)return m.Base+1+m.Replay;
            if(Index==11&&m.Act==3)return m.Base+1+m.Q(16);
            return -1;
        }
    }
    public (int invite,int age,int answer,int since,float sx,float sy) CanticleReply()
    {
        int t=Tick-1;
        if(t<1||cantorAt<0||cantorStage!=Phase||escaping!=0)return(-1,-1,0,-1,0,0);
        var m=CanticleTime.Read(Index,Phase,t);
        if(m.Part!=cantorPart||!m.Duet||m.Open||m.Age<cantorAt)return(-1,-1,0,-1,0,0);
        return(m.Act,m.Age-cantorAt,cantorAnswer,cantorSince<0?-1:m.Age-cantorSince,cantorPrint.X,cantorPrint.Y);
    }
    void WriteCanticle(BinaryWriter w)
    {
        w.Write(cantorPart);w.Write((sbyte)cantorStage);w.Write((sbyte)cantorGravity);
        w.Write((short)cantorAt);w.Write((short)cantorSince);w.Write((sbyte)cantorAnswer);
        w.Write((byte)Math.Clamp(cantorHold,0,32));w.Write(cantorLost);
        w.Write(cantorPrint.X);w.Write(cantorPrint.Y);w.Write(cantorAnswerAt.X);w.Write(cantorAnswerAt.Y);
        w.Write(cantorFrom.X);w.Write(cantorFrom.Y);
        if(Index==12){
            w.Write((byte)cantorStampMask);
            for(int i=0;i<4;i++)if((cantorStampMask&(1<<i))!=0){var p=PriorPrint(i);w.Write(p.X);w.Write(p.Y);}
        }
    }
    void ReadCanticle(BinaryReader r)
    {
        int part=r.ReadInt32(),stage=r.ReadSByte(),gravity=r.ReadSByte();
        int at=r.ReadInt16(),since=r.ReadInt16(),answer=r.ReadSByte(),hold=r.ReadByte();
        bool lost=r.ReadBoolean();
        Vector2 pos=new(r.ReadSingle(),r.ReadSingle()),tap=new(r.ReadSingle(),r.ReadSingle()),
            origin=new(r.ReadSingle(),r.ReadSingle());
        int mask=Index==12?r.ReadByte()&15:0;
        Span<Vector2> sample=stackalloc Vector2[4];sample.Clear();
        for(int i=0;i<4;i++)if((mask&(1<<i))!=0){
            sample[i]=new(r.ReadSingle(),r.ReadSingle());
            if(!float.IsFinite(sample[i].X+sample[i].Y))mask&=~(1<<i);
        }
        if(Authority||stage is <-1 or >2||gravity is not(-1 or 1)||answer is <-1 or >1||
            !float.IsFinite(pos.X+pos.Y+tap.X+tap.Y+origin.X+origin.Y))return;
        cantorStampMask=mask;
        firstPrint=sample[0];secondPrint=sample[1];thirdPrint=sample[2];fourthPrint=sample[3];
        cantorPart=part;cantorStage=stage;cantorGravity=gravity;
        cantorAt=at;cantorSince=since;cantorAnswer=answer;cantorHold=hold;cantorLost=lost;
        cantorPrint=pos;cantorAnswerAt=tap;cantorFrom=origin;
    }
    void StartCanticle(CanticleTime m)
    {
        cantorPart=m.Part;cantorStage=Phase;
        cantorAt=cantorSince=-1;cantorAnswer=cantorHold=cantorSide=cantorStampMask=0;
        cantorPrint=cantorAnswerAt=cantorFrom=Vector2.Zero;
        cantorLost=false;cantorSolo=null;
        if(Authority)NPC.netUpdate=true;
    }
    void StartSolo(CanticleTime m)
    {
        cantorSolo=Target;cantorGravity=Target.gravDir<0?-1:1;
        cantorAt=m.Age;cantorLast=cantorStill=P;
        cantorPrint=Index==11?P+X(Math.Clamp(V.X*8,-61,61),-45*cantorGravity):P;
        NPC.netUpdate=true;
    }
    void SingBack(CanticleTime m)
    {
        if(!Authority||!m.Duet||cantorAnswer!=0||cantorLost)return;
        if(m.Age==(Index==12?m.Freeze:m.Q(2))){StartSolo(m);return;}
        if(cantorAt<0||m.Age>=m.ReplyEnd)return;
        var p=cantorSolo;
        if(p==null||(uint)p.whoAmI>=Main.maxPlayers||Main.player[p.whoAmI]!=p||!Available(p)||
            (p.gravDir<0?-1:1)!=cantorGravity||Vector2.DistanceSquared(p.Center,cantorLast)>96*96)
        {
            cantorLost=true;NPC.netUpdate=true;return;
        }
        Vector2 delta=p.Center-cantorPrint,before=cantorLast-cantorPrint;
        int answered=0;
        if(Index==10){
            int side=delta.X<0?-1:1;
            if(side!=cantorSide) cantorHold=0;
            cantorSide=side;
            if(Abs(delta.X) is >=58 and <=148&&Abs(delta.Y)<69){
                if(++cantorHold>=2)answered=side;
            }else cantorHold=0;
        }else if(Index==11){
            // A swept crossing from below, not an overlap with a collectible.
            if(before.Y*cantorGravity>0&&delta.Y*cantorGravity<=0){
                float u=before.Y/(before.Y-delta.Y);
                if(Abs(before.X+(delta.X-before.X)*u)<=72)answered=m.Flow;
            }
        }else{
            // A swept teleport cannot stop a clock, nor can constant flight.
            if(delta.LengthSquared()>75*75||Vector2.DistanceSquared(p.Center,cantorStill)>13*13){
                cantorStill=p.Center;cantorHold=0;
            }else if(++cantorHold>=8)answered=m.Flow;
            if(cantorHold==4)NPC.netUpdate=true;
        }
        cantorLast=p.Center;
        if(answered==0)return;
        cantorAnswer=answered;cantorSince=m.Age;cantorAnswerAt=p.Center;NPC.netUpdate=true;
    }
    static readonly SoundStyle canticleReplyTone=new("Aftertides/Sounds/Mote1"){
        Volume=.37f,PitchVariance=0,MaxInstances=2,SoundLimitBehavior=SoundLimitBehavior.ReplaceOldest
    };
    void SoundCanticle(CanticleTime m)
    {
        if(Main.dedServ)return;
        if(m.Major&&!(CanticleAnswered&&(Index==12&&m.Act==1&&m.Age==m.Replay||Index==11&&m.Act==3&&m.Age==m.Q(16)))){
            note=1;
            float shift=Index switch{10=>m.Age==m.Climax?.073f:-.26f,11=>m.Age==m.Climax?-.104f:.33f,_=>m.Age==m.Climax?.20f:-.26f};
            SoundEngine.PlaySound(Soundboard.Call(Index) with{
                Pitch=shift,PitchVariance=0,Volume=m.Age==m.Climax?.41f:.28f},C);
        }
        if(!CanticleAnswered||m.Part!=cantorPart||m.Age-cantorSince is <0 or >9||
            heardPart==m.Part&&heardStage==Phase)return;
        heardPart=m.Part;heardStage=Phase;
        // D4 source: C#5/G4/Bb4 in the three orchestrations.
        float tune=(Index==10?11:Index==11?5:8)/12f;
        SoundEngine.PlaySound(canticleReplyTone with {Pitch=tune},cantorAnswerAt);
    }
    partial void Canticle()
    {
        var m=CanticleTime.Read(Index,Phase,Tick);
        bool broad=Index is 10 or 11;
        SetPiece(m.Age,m.Climax,m.Hold,broad?m.Length:m.Rest,m.Length,m.Act);
        if(cantorPart!=m.Part||cantorStage!=Phase)StartCanticle(m);
        SingBack(m);
        SoundCanticle(m);
        // The close-in beat is still available to melee. Only the outer
        // procession plays across that bar line; its strokes have their own
        // clock. No catch-up shots are spawned when a client seeks a beat.
        if(broad&&Authority&&Tick>0){
            var book=new CanticleField(m,Expert,cantorAnswer);
            if(book.Cue){
                Span<CanticleMark> marks=stackalloc CanticleMark[40];
                int n=book.Write(marks,CanticleLead(9));
                for(int j=0;j<n;j++)CommitStroke(marks[j]);
            }
        }
        if(m.Open){
            // Close within practical melee reach without touching the player.
            int hand=m.Act%2==0?m.Flow:-m.Flow;
            Move(P+X(138*hand,Index==10?-134:-88),14.3f,.14f);
            return;
        }
        if(Index==10)CisternPhrase(m);
        else if(Index==11)RequiemPhrase(m);
        else RayPhrase(m);
    }
    Vector2 CanticleLead(float ticks)
        =>P+X(Math.Clamp(V.X*ticks,-143,143),Math.Clamp(V.Y*ticks,-72,72));
    void WriteStroke(CanticleTime m,CanticleKind kind,int go,int span,int direction,int row,int lane,int count,
        Vector2 anchor,Vector2 arm=default,int advance=25)
    {
        if(!Authority)return;
        int life=Math.Min(span,m.Rest-go-1),lead=Math.Min(go-m.Age,advance);
        // An odd number of moving samples loses one of the outgoing
        // readings on the return path. Retire a tick sooner, not later.
        if(kind is CanticleKind.Sand or CanticleKind.Quill)life&=~1;
        var shape=new CanticleMark(kind,Phase,direction,row,lane,count,Tick+go-m.Age,lead,life,anchor,arm);
        CommitStroke(shape);
    }
    void CommitStroke(CanticleMark shape)
    {
        if(!shape.Safe)return;
        int damage=Math.Max(8,(int)(D.Contact*.46f*(Main.masterMode?.57f:Expert?.69f:1f)));
        Vector2 origin=shape.Ribbon?shape.RibbonAt(-1,0):shape.Position(0);
        int slot=Projectile.NewProjectile(NPC.GetSource_FromAI(),origin,Vector2.Zero,
            ModContent.ProjectileType<CanticleSeed>(),damage,1f,Main.myPlayer,NPC.whoAmI);
        if((uint)slot<Main.maxProjectiles&&Main.projectile[slot].ModProjectile is CanticleSeed seed)
            seed.Bind(shape,Tick);
    }
}

