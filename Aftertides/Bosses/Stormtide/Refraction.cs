using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
namespace Aftertides;

internal sealed partial class SoundingGlass
{
    int FocusBeat=>Act==Eclipse && !Reprieve && Time>=86?86:0;
    int LidTime=>Time-FocusBeat;
    void Refraction()
    {
        // Look first, blink and displace the pupil. A long sideways flight
        // changes which shore the eye opens on, never an active sweep.
        bool second=FocusBeat!=0;
        int t=LidTime;
        if(t<16) {
            Look();
            GlideAt(X(-Face*285,second?-125:-203),46,.23f);
        } else if(t<56)Brake(.83f);
        else GlideAt(X(-Face*382,-178),37);
        Prime(Gate(FocusBeat,FocusBeat+16,FocusBeat+47,FocusBeat+54));
        if(t==5)StormStage.Play("Stormtide/Lacuna",Pupil,.83f);
        if(t==16) {
            int dir=Running?RunTo:Face;
            int up=second?-1:1;
            // Reflections are suspended in air. In the final movement the
            // lower eye fires through the old upper fan after it has shut.
            var centre=Estimate(38,468,.54f)+X(-dir*(second?194:139),-up*(second?138:269));
            // The mirrored eye must remain visible to a grounded player.
            if(second) {
                centre.Y=Min(centre.Y,P.Y+138);
                float floor=StormMath.FloorAt(P.X,P.Y,0,358);
                if(float.IsFinite(floor))centre.Y=Min(centre.Y,floor+63);
            }
            Commit(centre);
            Aim=UnitVector(centre-Pupil);
            if(Host)GlassFan.Cast(Lord,Pupil,Mark,up,dir,Act==Eclipse);
            StormStage.Hit("Stormtide/Prism","Stormtide/Glisten",Pupil,Aim,1.6f,.7f);
        }
        if(t==52)Speed-=Aim*11;
        if(t==61 && !Reprieve) {
            int n=Act==Eclipse?8:6;
            var a=UnitVector(Mark-Pupil);
            for(int k=-n;k<=n;k++) {
                if(Abs(k)<2)continue;
                StormRound.Fire(Lord,StormAmmo.Pearl,Pupil,a.RotatedBy(k*.23f)*(8.7f+Mode),8,76);
            }
            StormStage.Hit("Stormtide/Fissure","Stormtide/Slit",Pupil,a,1.24f,1.5f);
        }
        if(t>=107)Open(1.34f);
        if(t>=138)Begin(Mirror);
    }
}

public sealed class GlassFan : ConcertHazard
{
    // All facets share a single socket, warning, sweep and release. The
    // annulus immediately around the socket remains a refuge throughout.
    const int Hold=36, Sweep=47;
    const float Reach=1130, Hub=103;
    Vector2 source;
    int hand;
    bool Across=>Math.Abs(Kind)==3;
    int Rank=>Across?0:Math.Abs(Kind);
    int Sign=>Math.Sign(Kind);
    float Aperture=>Ease((Frame+Hold)/17f)*(1-Ease((Frame-Sweep)/13f));
    float Angle(int i)
    {
        float u=Ease(Frame/(Sweep-1f));
        if(Across)return (Sign>0?0:PI)+Sign*hand*(u-.5f)*.54f;
        return Sign*PI/2 + i*(Rank==1?.63f:.57f)-Sign*hand*(Rank==1?.84f:1.12f)*(u-.46f);
    }
    protected override bool Live=>Frame>=0 && Frame<Sweep;
    EffectInstance lens;
    readonly EffectInstance[] lights=new EffectInstance[5];
    internal static void Cast(TideLord owner,Vector2 pupil,Vector2 at,int sign,int hand,bool lunar,bool across=false)
    {
        var p=Spawn<GlassFan>(owner,at,Vector2.Zero,sign*(across?3:lunar?2:1),1.25f,Hold,Sweep+14,across?16:lunar?18:22);
        if(p==null)return;
        p.source=pupil;p.hand=hand;
    }
    protected override void Pack(BinaryWriter w){w.Write(source.X);w.Write(source.Y);w.Write((sbyte)hand);}
    protected override void Unpack(BinaryReader r){source=new(r.ReadSingle(),r.ReadSingle());hand=r.ReadSByte();}
    protected override void Step()
    {
        float open=Aperture;
        int age=Frame+Hold;
        Here=Vector2.Lerp(source,Origin,Ease(age/13f));
        if(Frame==0)StormStage.Hit("Stormtide/Clap","Stormtide/Pneuma",Here,Unit(Angle(0)),1.75f,3.15f);
        if(Frame==Sweep)StormStage.Play("Stormtide/Shutter",Here,.74f);
        if(!StormStage.Presents)return;
        float width=(Across?.7f:1)*(.56f+.48f*open);
        Show(ref lens,"DeepIris",age,32,Here,0,width,Max(.012f,open),Color.White,Projectile.identity,EffectRenderLayer.BehindNPCs);
        if(Frame<0)return;
        float collapse=1-Ease((Frame-Sweep+1)/8f);
        for(int i=-Rank;i<=Rank;i++) {
            ref var fx=ref lights[i+Rank];
            if(collapse<=0) { fx?.Stop();fx=null;continue; }
            float a=Angle(i);
            Show(ref fx,"Facet",Frame,24,Origin+Unit(a)*Hub,a,(Reach-Hub)/512,
                Radius/22*collapse,i==0?Color.White:new Color(213,191,255),Projectile.identity+i);
        }
    }
    internal override bool Hits(Vector2 point,Vector2 half)
    {
        for(int i=-Rank;i<=Rank;i++) {
            var d=Unit(Angle(i));
            if(StormMath.Test(point,half,Origin+d*Hub,Origin+d*Reach,Radius))return true;
        }
        return false;
    }
    protected override void Render(SpriteBatch b,Vector2 cam)
    {
        var at=Origin-cam;
        if(lens?.IsAlive()!=true) {
            var p=new StormPen(b,cam,10,1,1,Color.White);
            p.Part(WellIrisArt.Iris,Here,scale:3.4f,stretch:new(1,Aperture));
        }
        for(int i=-Rank;i<=Rank;i++) {
            var d=Unit(Angle(i));
            var edge=at+d*Hub;
            if(Frame<0) {
                float q=Ease((Frame+Hold-5)/29f);
                Tell(b,edge,d,Reach-Hub,SoundingGlass.Lilac,q,26);
                StormCue.DrawIn(b,edge,d,36,SoundingGlass.Ice,q);
            } else if(Live && lights[i+Rank]?.IsAlive()!=true)
                Solid(b,edge,at+d*Reach,Radius,new Color(55,24,113),SoundingGlass.Lilac);
        }
    }
    internal override void Protect(Vector2 camera)
    {
        if(!Live)return;
        for(int i=-Rank;i<=Rank;i++) {
            var d=Unit(Angle(i));
            CuePocket.Guard(Origin+d*Hub-camera,Origin+d*Reach-camera,Radius+6,.85f);
        }
    }
    protected override void Finish()
    {
        lens?.Stop();
        foreach(var light in lights)light?.Stop();
    }
}
