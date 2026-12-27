using System;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using static System.MathF;
using static Aftertides.KilnMothArt;

namespace Aftertides;

// A damaging lunge and a returned lion share the same NPC, with continuous
// positions. Breaking its breastpiece cannot leave a hostile copy behind.
public sealed class KilnGuardian : StormEscort
{
    public override string Texture=>"Aftertides/Assets/Stormtide/KilnMoth";
    const int Land=26, Lock=51;
    internal const int Launch=71;
    int Face=>sign==0?-Port:sign;
    Vector2 exit,old,from;
    int sign,trip,deflected;
    bool high;
    protected override void Setup()
    {
        NPC.width=52;NPC.height=45;NPC.defense=0;NPC.lifeMax=45;
        NPC.HitSound=SoundID.NPCHit4;
        NPC.Opacity=0;
    }
    public override void ApplyDifficultyAndPlayerScaling(int n,float balance,float bossAdjustment)
        => NPC.lifeMax=(int)(NPC.lifeMax*(Main.masterMode?.39f:.56f)*balance);
    internal void Order(bool rising)
    {
        old=from=Here;
        high=rising;
        sign=-Port;
        NPC.netUpdate=true;
    }
    static float U(float v)=>Math.Clamp(v,0,1);
    static float S(float v) {float t=U(v);return t*t*(3-2*t);}
    protected override bool Deflect(TideLord lord)
    {
        if(Frame<Land || Frame>=Launch || deflected>0)return false;
        // An ordinary hit exhausting the exposed armour changes the order.
        // The lion then cannot be farmed for drops or intercepted a second time.
        deflected=Frame;
        NPC.life=1;
        Expose(false);
        from=Here;
        sign=lord.NPC.Center.X<Here.X?-1:1;
        if (lord.Storm is KilnMistress mother) mother.Defy(Port);
        NPC.velocity=Vector2.Zero;
        StormStage.Hit("Stormtide/Craze","Stormtide/Crock",Here,Vector2.UnitY*-1,.69f,1.65f,.67f);
        if(Host)NPC.netUpdate=true;
        return true;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write((sbyte)sign);w.Write((byte)trip);w.Write((byte)deflected);w.Write(high);
        w.Write(exit.X);w.Write(exit.Y);w.Write(old.X);w.Write(old.Y);w.Write(from.X);w.Write(from.Y);
    }
    protected override void Read(BinaryReader r)
    {
        sign=r.ReadSByte();trip=r.ReadByte();deflected=r.ReadByte();high=r.ReadBoolean();
        exit=new(r.ReadSingle(),r.ReadSingle());old=new(r.ReadSingle(),r.ReadSingle());from=new(r.ReadSingle(),r.ReadSingle());
        if(deflected>0) Expose(false);
    }
    void To(Vector2 destination)=>NPC.velocity=destination-Here;
    protected override void Act(TideLord lord)
    {
        NPC.Opacity=U(Frame/9f);
        if(deflected>0) {
            int t=Frame-deflected;
            float f=U((t-4)/19f);
            var destination=lord.NPC.Center+new Vector2(Port*6,-6);
            float k=f*(1.40f-.40f*f);
            To(Vector2.Lerp(from,destination,k)+new Vector2(0,-f*(1-f)*122));
            if(t==4)StormStage.Play("Stormtide/Surge",Here,.7f);
            if(t>=23) {
                if (lord.Storm is KilnMistress mother)mother.Stumble(Port);
                Dismiss();
            }
            return;
        }
        Expose(Frame>=Land && Frame<Launch);
        var prey=Main.player[lord.NPC.target];
        if (Frame<=Land) {
            float f=U(Frame/(float)Land);
            To(Vector2.Lerp(Origin,Point,f)+new Vector2(0,-f*(1-f)*194));
            if(Frame==Land) {
                StormStage.Hit("Stormtide/Stonejaw","Stormtide/Plinth",Point+new Vector2(0,21),Vector2.UnitX,.63f,1.1f,.59f);
                if(Host)NPC.netUpdate=true;
            }
            return;
        }
        if(Frame<=Lock) {
            sign=prey.Center.X<Here.X?-1:1;
            if(Frame==Lock) {
                // Finish the head turn, show the paw and release the player.
                // Both the low and high pass travel through this exact gate.
                var lead=prey.Center+new Vector2(Math.Clamp(prey.velocity.X*35,-215,215),0);
                sign=lead.X<Here.X?-1:1;
                float range=Math.Clamp(Abs(lead.X-Point.X)+102,218,530);
                float y=Math.Clamp(prey.Center.Y-Point.Y,-221,110);
                exit=Point+new Vector2(range*sign,y);
                trip=(int)Math.Clamp(range/(Main.expertMode?16.5f:15f),16,32);
                if(Host)NPC.netUpdate=true;
            }
        }
        int time=Frame-Launch;
        if(time<0) {
            To(Point);
            return;
        }
        if(time==0) {
            StormLimb.Reach(lord,NPC.whoAmI,trip+1,1.12f);
            StormStage.Hit("Stormtide/Enamel","Stormtide/Surge",Here+new Vector2(-Face*20,16),
                new Vector2(Face,high?-.37f:-.09f),.85f,1.35f,.86f);
        }
        if(time<=trip) {
            float u=U((time+1)/(float)Math.Max(trip,1));
            old=Here;
            float h=high?83:10;
            To(Vector2.Lerp(Point,exit,u)+new Vector2(0,-h*4*u*(1-u)));
            if (time==trip)StormStage.Hit("Stormtide/Stonejaw","Stormtide/Plinth",
                Here+new Vector2(0,21),Vector2.UnitX,.66f,1,.56f);
        } else {
            NPC.velocity*=.59f;
            NPC.Opacity=1-U((time-trip-5)/11f);
            if (time==trip+8) StormStage.Fx("Stormtide/Craze",Here,-PI*.5f,.51f);
            if (time>=trip+16) Dismiss();
        }
    }
    internal bool Maw(out Vector2 a,out Vector2 b,out float r)
    {
        r=16;
        a=old+new Vector2(7*Face,-2);
        b=Here+new Vector2(18*Face,-1);
        return deflected==0 && Frame>=Launch && Frame<=Launch+trip;
    }
    private protected override void Paint(StormPen pen,TideLord lord)
    {
        float wind=S((Frame-Land-4)/19f)-S((Frame-Launch+6)/7f);
        float bow=S((Frame-Lock)/13f)-S((Frame-Launch+3)/6f);
        float floor=Max(0,1-Abs(Frame-Land-3)/6f);
        float leaping=S((Frame-Launch+3)/8f)-S((Frame-Launch-trip+3)/7f);
        if(deflected>0) {wind=bow=0;leaping=1;}
        if(Frame<Land) leaping=1-S((Frame-Land+10)/10f);
        float turn=Face*Math.Clamp(NPC.velocity.Y*.021f,-.49f,.43f);
        var place=Here+new Vector2(-Face*bow*5,1+4*floor+4*bow);
        float angle=turn+Face*(.12f*bow-.27f*wind);
        Vector2 At(float x,float y)=>place+new Vector2(x*Face,y).RotatedBy(angle);
        var shade=new Color(158,158,204);
        // While the front paw draws back both haunches stay planted.
        var back=Here+new Vector2(-16*Face,-.2f);
        var seated=1.0f-Math.Clamp(leaping+floor,0,1);
        Vector2 HeelAt(int slip)=>Vector2.Lerp(At(-16+slip,-2),back+new Vector2(slip*Face,0),seated);
        pen.Part(Heel,HeelAt(5),angle-.27f*leaping*Face,.94f,Face,shade);
        pen.Part(Paw,At(15,-3),angle-.22f*leaping*Face,.93f,Face,shade);
        pen.Part(Lion,place,angle,.89f,Face,stretch:new Vector2(1+leaping*.1f,1-floor*.11f-.10f*bow));
        pen.Part(Heel,HeelAt(-4),angle*(1-seated*.76f)+.54f*leaping*Face+.13f*bow*Face,1.09f,Face);
        pen.Part(Mane,At(10,-10-wind*3),angle+Face*(-.11f*wind+.23f*bow),.98f,Face);
        pen.Part(Paw,At(4,-3),angle-Face*(1.12f*wind+.75f*leaping),1.07f,Face);
        if(deflected>0 || Frame>=Land && Frame<Launch) {
            var chest=At(12,-4);
            var hue=deflected>0?KilnMistress.Ivory:KilnMistress.Heart;
            StormCue.Incandesce(pen.Batch,chest-pen.Camera,hue,.44f+.56f*wind,15);
        }
    }
}
