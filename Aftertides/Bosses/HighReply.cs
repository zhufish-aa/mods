using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using static Aftertides.VFXEasing;
using static System.MathF;
namespace Aftertides;

// A single target owns one optional duet; side and origin are not changed by
// TargetClosest during it. No packet from a client declares an answer.
internal readonly record struct HighReply(int Base,int Phase,int Player,int Side,Vector2 Origin,
    int Stage,int Progress,int Answer,int WonAt,Vector2 Foot)
{
    internal bool In(HighTime m)=>Side!=0&&Base==m.Base&&Phase==m.Phase;
    internal static Vector2 Shadow(HighTime m,int side)
        =>new Vector2(side*(12+123*EaseInOutQuint((m.Age-6f)/Math.Max(1,m.AnswerBy-16))),
            -9*Sin(PI*Unit(m.Age/(float)m.AnswerBy)));
    internal Vector2 Where(HighTime m)=>Origin+(m.Id switch{
        5=>new Vector2(0,Stage==0?-50:3),
        6=>new Vector2(Stage==0?Side*67:0,0),
        7=>new Vector2(Stage*74,1),
        8=>Shadow(m,Side),
        _=>new Vector2((Stage==0?52:129)*Side,-1)
    });
    internal bool Won=>Answer!=0;
}

public abstract partial class TideLord
{
    internal HighReply StepReply {get;private set;}
    internal int HighAsks {get;private set;}
    internal int HighWins {get;private set;}
    int highSounds=-1,highHeard=-1,highVerse=-1;
    Vector2 highLast;
    Player highSolo;

    // The only source of gameplay answers is this server branch.
    void HighListen(HighTime m)
    {
        if(Authority){
            if(m.Age==0){
                int side=Abs(V.X)>1.15f?Math.Sign(V.X):m.Flow;
                StepReply=new(m.Base,m.Phase,NPC.target,side,P,0,0,0,-1,P);
                highSolo=Target;highLast=P;
                if(m.Act==1)HighAsks++;
                NPC.netUpdate=true;
            }
            if(m.Act==1&&m.Age>0&&m.Age<m.AnswerBy&&StepReply.In(m)&&!StepReply.Won)
                ReadDuet(m);
        }
        if(m.Act==1&&!Main.dedServ&&StepReply.In(m))
            HighChime(m,StepReply);
    }
    void ReadDuet(HighTime m)
    {
        var cue=StepReply;
        int slot=cue.Player;
        if((uint)slot>=Main.maxPlayers||highSolo==null||Main.player[slot]!=highSolo||
            !highSolo.active||highSolo.dead||highSolo.ghost){highSolo=null;return;}
        var at=highSolo.Center;
        if(!PrimitiveTrail.Finite(at)||Vector2.DistanceSquared(at,highLast)>96*96){
            highSolo=null;return;
        }
        highLast=at;
        var d=at-cue.Origin;
        float x=d.X*cue.Side;
        int stage=cue.Stage,count=cue.Progress,win=0;
        switch(Index){
            case 5:
                if(Abs(d.X)>185){stage=count=0;break;}
                if(d.Y<=-46&&highSolo.velocity.Y<0)stage=1;
                if(stage!=0&&d.Y is >=-21 and <=29&&highSolo.velocity.Y>=0)
                    win=cue.Side;
                break;
            case 6:
                if(Abs(d.Y)>86){stage=count=0;break;}
                if(x>=57)stage=1;
                if(stage!=0&&x<=17&&x>=-68)win=cue.Side;
                break;
            case 7:{
                int side=Math.Sign(d.X);
                if(Abs(d.Y)<=46&&Abs(Abs(d.X)-74)<29&&Abs(highSolo.velocity.X)<2.2f){
                    count=stage==side?count+1:1;
                    stage=side;
                    if(count>=12)win=side;
                }else stage=count=0;
                break;
            }
            case 8:
                if(m.Age>=10&&x>=43&&Vector2.DistanceSquared(at,cue.Where(m))<=43*43)
                    count++;
                else count=0;
                if(count>=15)win=cue.Side;
                break;
            case 9:
                if(Abs(d.Y)>72){stage=0;break;}
                if(stage==0&&x is >=35 and <=78)stage=1;
                else if(stage==1&&x is >=110 and <=154)win=cue.Side;
                break;
        }
        if(count==cue.Progress&&win==0&&stage==cue.Stage)return;
        StepReply=cue with{Stage=stage,Progress=count,Answer=win,
            WonAt=win!=0?m.Age:-1,Foot=win!=0?at:cue.Origin};
        if(win!=0)HighWins++;
        // Quantise changes of the two held gestures; the cadence itself
        // remains authoritative even if no snapshot was needed this update.
        if(win!=0||cue.Stage!=stage||count==0||count%4==0)NPC.netUpdate=true;
    }

    void HighChime(HighTime m,HighReply a)
    {
        int key=m.Base*3+m.Phase;
        if(highVerse!=key){highVerse=key;highSounds=highHeard=-1;}
        int age=a.Won?m.Age-a.WonAt:-1;
        // The return quotes the first interval of this movement, quietly,
        // without modifying or restarting any music slot.
        int n=m.Age==2?0:age is >=0 and <5?1:age is >=9 and <14?2:-1;
        if(n<0||n==0&&highSounds==key||n>0&&highHeard>=n)return;
        if(n==0)highSounds=key;else highHeard=n;
        int midi=(Index,n==2) switch {
            (5,false)=>61,(5,true)=>66,(6,false)=>64,(6,true)=>71,
            (7,false)=>66,(7,true)=>71,(8,false)=>69,(8,true)=>74,
            (9,false)=>55,_=>60
        };
        bool bass=midi<=65;
        var note=new SoundStyle(bass?"Aftertides/Sounds/Mote1":"Aftertides/Sounds/Mote3"){
            Pitch=(midi-(bass?62:69))/12f,PitchVariance=0,Volume=n==0?.165f:.235f,MaxInstances=3
        };
        SoundEngine.PlaySound(note,n==0?a.Origin:a.Foot);
    }

    // Append only to the five corresponding NPC records. No additional
    // messages, no client->server call and no dynamic length from a peer.
    void WriteHighScore(BinaryWriter w)
    {
        var a=StepReply;
        bool present=Tick>0&&a.In(HighTime.Read(Index,Phase,Tick-1));
        w.Write((byte)(present?1:0));
        if(!present)return;
        w.Write(a.Base);w.Write((byte)a.Phase);w.Write((byte)a.Player);w.Write((sbyte)a.Side);
        w.Write(a.Origin.X);w.Write(a.Origin.Y);
        w.Write((sbyte)a.Stage);w.Write((byte)a.Progress);w.Write((sbyte)a.Answer);
        w.Write((short)a.WonAt);w.Write(a.Foot.X);w.Write(a.Foot.Y);
    }
    void ReadHighScore(BinaryReader r)
    {
        HighReply a;
        try{
            byte format=r.ReadByte();
            if(format==0){
                if(!Authority&&(Tick<=1||!StepReply.In(HighTime.Read(Index,Phase,Tick-1))))StepReply=default;
                return;
            }
            if(format!=1)return;
            a=new HighReply(r.ReadInt32(),r.ReadByte(),r.ReadByte(),r.ReadSByte(),
                new(r.ReadSingle(),r.ReadSingle()),r.ReadSByte(),r.ReadByte(),r.ReadSByte(),
                r.ReadInt16(),new(r.ReadSingle(),r.ReadSingle()));
        }catch(EndOfStreamException){return;}
        if(Authority||Tick<=0||Phase is <0 or >1)return;
        var m=HighTime.Read(Index,Phase,Tick-1);
        if(!a.In(m)||a.Player>=Main.maxPlayers||Abs(a.Side)!=1||Abs(a.Answer)>1||
           !PrimitiveTrail.Finite(a.Origin)||!PrimitiveTrail.Finite(a.Foot)||
           a.Origin.X<0||a.Origin.X>Main.maxTilesX*16||a.Origin.Y<0||a.Origin.Y>Main.maxTilesY*16||
           a.Foot.X<0||a.Foot.X>Main.maxTilesX*16||a.Foot.Y<0||a.Foot.Y>Main.maxTilesY*16||
           Vector2.DistanceSquared(a.Origin,a.Foot)>220*220||a.Stage is <-1 or >1||a.Progress>15||
           a.Won!=(a.WonAt>=0)||a.WonAt< -1||a.WonAt>m.Age||a.WonAt>=m.AnswerBy||
           (m.Act!=1&&(a.Won||a.Stage!=0||a.Progress!=0))||
           (Index!=7&&(a.Stage<0||a.Won&&a.Answer!=a.Side))||
           (Index is not (7 or 8)&&a.Progress!=0))return;
        // An unclaimed spot is its own origin. Claimed spots must lie
        // inside the same gesture that the server used for adjudication.
        if(!a.Won&&a.Origin!=a.Foot)return;
        int until=a.Won?a.WonAt:m.Age;
        if(a.Stage!=0&&until==0||a.Won&&until<2)return;
        if(Index==7&&(a.Progress>12||a.Progress>until||(a.Stage==0)!=(a.Progress==0)||
           a.Won!=(a.Progress==12)||a.Won&&a.Answer!=a.Stage))return;
        if(Index==8&&(a.Stage!=0||a.Progress>Math.Max(0,until-9)||a.Won!=(a.Progress==15)))return;
        if(a.Won){
            Vector2 d=a.Foot-a.Origin;
            float dx=d.X*a.Answer;
            bool plausible=Index switch {
                5=>a.Stage==1&&Abs(d.X)<=185&&d.Y is >=-21 and <=29,
                6=>a.Stage==1&&dx is >=-68 and <=17&&Abs(d.Y)<=86,
                7=>a.Progress==12&&Abs(dx-74)<29&&Abs(d.Y)<=46,
                8=>a.Progress==15&&dx>=43&&Vector2.DistanceSquared(a.Foot,a.Where(m with {Age=a.WonAt}))<=43*43,
                9=>a.Stage==1&&dx is >=110 and <=154&&Abs(d.Y)<=72,
                _=>false
            };
            if(!plausible)return;
        }
        if(StepReply.In(m)&&(StepReply.Won||a.Origin!=StepReply.Origin||
           a.Player!=StepReply.Player||a.Side!=StepReply.Side))return;
        StepReply=a;
    }
}
