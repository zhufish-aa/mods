using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using static System.MathF;
namespace Aftertides;

// One authoritative volunteer for the whole phrase. All points are real
// positions (the organ stores the interpolated plane crossing). There is
// no success bit to trust: success follows from these samples alone.
internal readonly record struct DanceCard(int Bar,int Phase,int Slot,int Side,
    Vector2 Origin,Vector2 First,Vector2 Second,int At,int Then)
{
    internal bool Here(MasqueTime m)=>Side!=0&&m.Act==1&&Bar==m.Base&&Phase==m.Phase;
    internal Vector2 Aperture=>Origin+new Vector2(Side*86,-77);
    internal int Marks=>(At<0?0:1)|(Then<0?0:2);
    internal bool Won(int id)=>id switch {
        13=>At>=0,
        14=>Marks==3&&Arched(First-Origin,Second-Origin),
        15=>Marks==3,
        _=>false
    };
    internal static bool Arched(Vector2 b,Vector2 c)
    {
        if(Abs(c.X)<64||Abs(b.X-c.X*.5f)>Abs(c.X)*.5f+32)return false;
        // Signed height above the chord, independent of travel direction.
        return Math.Sign(c.X)*(b.X*c.Y-b.Y*c.X)>=23*c.Length();
    }
    internal static MasquePitch Drop(Vector2 origin,bool high)
        =>new(origin+new Vector2(high?48:-48,174),new(0,-407),
            high?Stitch.TwinHigh:Stitch.TwinLow,54);
    internal static int Lag(MasqueTime m,bool high)=>high?m.Q(4)+3:0;
    static bool World(Vector2 p)=>PrimitiveTrail.Finite(p)&&p.X>=0&&p.Y>=0&&p.X<=Main.maxTilesX*16&&p.Y<=Main.maxTilesY*16;
    bool Plausible(MasqueTime m,bool high)
    {
        int t=(high?Then:At)-m.Climax-Lag(m,high);
        if(t is <1 or >54)return false;
        var p=Drop(Origin,high).At(t);
        float d=Vector2.DistanceSquared(p,high?Second:First);
        return d is >=1155 and <=4097;
    }
    internal bool Legal(MasqueTime m)
    {
        if(!Here(m)||Slot<0||Slot>=Main.maxPlayers||Side is not (-1 or 1)||
           !World(Origin)||!World(First)||!World(Second)||At< -1||Then< -1||
           At>=m.Seal||Then>=m.Seal||At>m.Age||Then>m.Age||
           At<0&&First!=Origin||Then<0&&Second!=Origin)return false;
        return m.Id switch{
            13=>Then<0&&(At<0||At>=5&&Abs(First.X-Aperture.X)<=44&&Abs(First.Y-Aperture.Y)<.1f),
            14=>(At<0||At==m.Q(6))&&(Then<0||At>=0&&Then==m.Q(12))&&
                Vector2.DistanceSquared(First,Origin)<=1200*1200&&Vector2.DistanceSquared(First,Second)<=1200*1200,
            15=>(At<0||Plausible(m,false))&&(Then<0||Plausible(m,true)),
            _=>false
        };
    }
    internal bool Extends(DanceCard old)=>Bar==old.Bar&&Phase==old.Phase&&Side==old.Side&&Slot==old.Slot&&Origin==old.Origin&&
        (old.At<0||old.At==At&&old.First==First)&&(old.Then<0||old.Then==Then&&old.Second==Second);
}

public abstract partial class TideLord
{
    internal DanceCard SoloCard {get;private set;}
    internal int MasqueAsks {get;private set;}
    internal int MasqueWins {get;private set;}
    Player invited;
    Vector2 sampled;
    int bellBook=-1,ringing;
    void ListenMasque(MasqueTime m)
    {
        if(m.Act!=1)return;
        if(Authority){
            if(m.Age==0){
                int side=Abs(V.X)>1.25f?Math.Sign(V.X):m.Flow;
                invited=Target;sampled=P;
                SoloCard=new(m.Base,m.Phase,NPC.target,side,P,P,P,-1,-1);
                MasqueAsks++;NPC.netUpdate=true;
            }
            else if(m.Age<m.Seal&&SoloCard.Here(m)&&!SoloCard.Won(Index))StampMasque(m);
        }
        if(!Main.dedServ&&SoloCard.Here(m))ChamberTone(m,SoloCard);
    }
    // Countertide can consume the fifth graze and remove its physical
    // pearl between Player.PostUpdate and NPC.AI. Retain only the same
    // live, departing sample for this actor and this single update. A
    // nearby pearl erased before its skim is not a free answer.
    int recallTick=-1;
    DanceCard recall;
    static bool Departed(Player player,Projectile h)
    {
        var d=h.Center-player.Center;
        return !player.immune&&d.LengthSquared() is >=1156 and <=4096&&
            Vector2.Dot(d,h.velocity-player.velocity)>0&&!player.Hitbox.Intersects(h.Hitbox);
    }
    internal void RecallDew(Player player,Projectile h)
    {
        if(!Authority||Index!=15||Tick<=0||Phase is <0 or >2||
           player==null||player!=invited||!player.active||player.dead||player.ghost||
           h is not {active:true,ModProjectile:Echo e})return;
        int bit=e.GlassBead(NPC.whoAmI);
        if(bit==0||!Departed(player,h)||Vector2.DistanceSquared(sampled,player.Center)>96*96)return;
        var m=MasqueTime.At(Index,Phase,Tick);
        var card=SoloCard;
        if(!card.Here(m)||m.Age<=m.Climax||m.Age>=m.Seal||
            (uint)card.Slot>=Main.maxPlayers||card.Slot!=player.whoAmI||Main.player[card.Slot]!=player||(card.Marks&bit)!=0)return;
        if(recallTick==Tick&&recall.Extends(card))card=recall;
        card=bit==1?card with{At=m.Age,First=player.Center}:card with{Then=m.Age,Second=player.Center};
        if(!card.Legal(m))return;
        recallTick=Tick;
        recall=card;
    }
    void StampMasque(MasqueTime m)
    {
        var card=SoloCard;
        var slot=card.Slot;
        if(invited==null||(uint)slot>=Main.maxPlayers||Main.player[slot]!=invited||
           !invited.active||invited.dead||invited.ghost){invited=null;return;}
        Vector2 p=invited.Center,before=sampled;
        if(!PrimitiveTrail.Finite(p)||Vector2.DistanceSquared(p,before)>96*96){
            invited=null;return;
        }
        sampled=p;
        int age=m.Age;
        if(Index==13){
            Vector2 port=card.Aperture;
            if(age<5||before.Y<=port.Y||p.Y>port.Y||invited.velocity.Y>=0)return;
            float u=(before.Y-port.Y)/(before.Y-p.Y);
            float x=MathHelper.Lerp(before.X,p.X,u);
            if(Abs(x-port.X)>44)return;
            card=card with{At=age,First=new Vector2(x,port.Y)};
        }else if(Index==14){
            if(age==m.Q(6))card=card with{At=age,First=p};
            else if(age==m.Q(12))card=card with{Then=age,Second=p};
            else return;
        }else{
            if(age<=m.Climax||invited.immune)return;
            if(recallTick==Tick&&recall.Extends(card)&&recall.Legal(m))card=recall;
            // The retreat test mirrors a real Countertide graze. It grants
            // neither charge nor invulnerability. A cleared bead is gone.
            foreach(var h in Main.ActiveProjectiles){
                if(h.ModProjectile is not Echo e)continue;
                int bit=e.GlassBead(NPC.whoAmI);
                if(bit==0||(card.Marks&bit)!=0)continue;
                if(!Departed(invited,h))continue;
                card=bit==1?card with{At=age,First=p}:card with{Then=age,Second=p};
            }
            if(card.Marks==SoloCard.Marks)return;
        }
        if(!card.Legal(m)){invited=null;return;}
        SoloCard=card;
        if(card.Won(Index))MasqueWins++;
        NPC.netUpdate=true;
    }
    void ChamberTone(MasqueTime m,DanceCard a)
    {
        int bar=m.Base*3+m.Phase;
        if(bellBook!=bar){bellBook=bar;ringing=0;}
        // D/A, E/A/C and B/F#/A quote the stage score with the existing
        // pearl voices. Muting or joining late never repeats old pickups.
        for(int i=0;i<3;i++){
            int at=i==0?2:i==1?a.At:a.Then;
            if(at<0||m.Age<at||m.Age>=at+5||(ringing&(1<<i))!=0)continue;
            ringing|=1<<i;
            int note=Index switch {
                13=>i==0?62:69,
                14=>i==0?64:i==1?69:a.Won(Index)?72:64,
                _=>i==0?59:a.Won(Index)?69:66
            };
            bool low=note<66;
            var cue=new SoundStyle(low?"Aftertides/Sounds/Mote1":"Aftertides/Sounds/Mote3"){
                Pitch=(note-(low?62:69))/12f,PitchVariance=0,Volume=i==0?.145f:.21f,MaxInstances=3
            };
            SoundEngine.PlaySound(cue,i==0?a.Origin:i==1?a.First:a.Second);
        }
    }
    void WriteMasque(BinaryWriter w)
    {
        var card=SoloCard;
        bool current=Tick>=2&&card.Here(MasqueTime.At(Index,Phase,Tick-1));
        w.Write((byte)(current?1:0));
        if(!current)return;
        w.Write(card.Bar);w.Write((byte)card.Phase);w.Write((byte)card.Slot);w.Write((sbyte)card.Side);
        w.Write(card.Origin.X);w.Write(card.Origin.Y);w.Write(card.First.X);w.Write(card.First.Y);
        w.Write(card.Second.X);w.Write(card.Second.Y);w.Write((short)card.At);w.Write((short)card.Then);
    }
    void ReadMasque(BinaryReader r)
    {
        DanceCard card;
        try{
            byte format=r.ReadByte();
            if(format==0){
                if(!Authority&&(Tick<2||!SoloCard.Here(MasqueTime.At(Index,Phase,Tick-1))))SoloCard=default;
                return;
            }
            if(format!=1)return;
            card=new(r.ReadInt32(),r.ReadByte(),r.ReadByte(),r.ReadSByte(),
                new(r.ReadSingle(),r.ReadSingle()),new(r.ReadSingle(),r.ReadSingle()),
                new(r.ReadSingle(),r.ReadSingle()),r.ReadInt16(),r.ReadInt16());
        }catch(EndOfStreamException){return;}
        if(Authority||Tick<2||Phase is <0 or >2)return;
        var m=MasqueTime.At(Index,Phase,Tick-1);
        if(card.Legal(m)&&(!SoloCard.Here(m)||card.Extends(SoloCard)))SoloCard=card;
    }
}
