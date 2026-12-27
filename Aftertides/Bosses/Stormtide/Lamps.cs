using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Aftertides.Effects;
using static System.MathF;

namespace Aftertides;

// The small lamp is a killable actor for the entire telegraph, right up
// to the last lit tick. Removing it never fires a parting shot.
public sealed class ReedLamp : StormEscort
{
    public override string Texture=>"Aftertides/Assets/Stormtide/Reedlight";
    int LightAt => 31;
    int DropAt => 78;
    int Side => Math.Sign(Port);
    float Range() => Math.Clamp(bottom-Point.Y,60,460);
    float bottom;
    float Pressure => Math.Clamp((Frame-LightAt)/(float)(DropAt-LightAt),0,1);
    protected override void Setup()
    {
        NPC.width=30; NPC.height=34; NPC.lifeMax=32; NPC.defense=0;
        NPC.HitSound=SoundID.NPCHit25; NPC.DeathSound=SoundID.NPCDeath19;
        NPC.Opacity=0;
    }
    public override void ApplyDifficultyAndPlayerScaling(int n,float balance,float bossAdjustment)
        => NPC.lifeMax=(int)(NPC.lifeMax*(Main.masterMode?.36f:.55f)*balance);
    protected override void Pack(System.IO.BinaryWriter w) => w.Write(bottom);
    protected override void Read(System.IO.BinaryReader r) => bottom=r.ReadSingle();
    protected override void Act(TideLord lord)
    {
        if (Frame<=0) { NPC.Opacity=0; NPC.velocity=Vector2.Zero; return; }
        float f=Math.Clamp(Frame/(float)LightAt,0,1);
        float q=f*f*(3-2*f);
        Vector2 goal=Vector2.Lerp(Origin,Point,q)+new Vector2(0,-27*Sin(PI*q));
        float sink=Math.Clamp((Frame-DropAt)/24f,0,1);
        goal+=new Vector2(Side*18*sink,36*sink*sink);
        NPC.velocity=goal-Here;
        Expose(Frame is >=6 && Frame<DropAt);
        NPC.Opacity=Math.Clamp(Frame/6f,0,1)*(1-sink);
        if (Frame==LightAt) {
            // Lock the terminal point when the danger lane first appears.
            float y=StormMath.FloorAt(Point.X,Point.Y+66,0,380);
            bottom=float.IsFinite(y)?y:Point.Y+294;
            if (Host) NPC.netUpdate=true;
            StormStage.Play("Stormtide/Tinkle",Point,.43f);
        }
        if (Frame>=LightAt && Frame<DropAt && !Main.dedServ)
            Lighting.AddLight(Here,new Vector3(.44f,.28f,.07f)*(.35f+Pressure));
        if (Frame==DropAt)
            StormRay.Cast(lord,Beam.Dewfall,Point,Vector2.UnitY*Range(),13,0,9,.96f);
        if (Frame>=DropAt+24) Dismiss();
    }
    protected override void Torn(TideLord owner)
    {
        if (owner.Storm is ReedMother mother) mother.BreakLamp(Port,Here);
    }
    private protected override void Paint(StormPen pen,TideLord lord)
    {
        var at=Here-pen.Camera;
        if (Frame>=LightAt && Frame<DropAt) {
            StormCue.Descend(pen.Batch,at+Vector2.UnitY*13,at+Vector2.UnitY*Range(),13,ReedMother.Honey,Pressure);
            StormCue.Pool(pen.Batch,at+Vector2.UnitY*Range(),17,ReedMother.Honey,Pressure);
        }
        float flash=Frame>=DropAt?0:Pressure;
        float lift=1+.06f*Sin(Frame*.24f)-.15f*flash;
        pen.Part(ReedlightArt.Lantern,Here,NPC.velocity.X*.012f,1,stretch:new Vector2(lift,1/lift));
        pen.Shine(Here,ReedMother.Honey,.19f+.61f*flash,19+flash*7);
    }
}
