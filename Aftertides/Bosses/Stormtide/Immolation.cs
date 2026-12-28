using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
namespace Aftertides;

internal sealed partial class AshBearer
{
    const int ThrowSun=62;
    float Heave=>Gate(0,30,ThrowSun-10,ThrowSun+6);
    float CastDown=>Gate(ThrowSun-9,ThrowSun+3,ThrowSun+11,ThrowSun+36);
    Sleeve LiftFire(int side)
    {
        // Both palms turn upward. On release one fist closes behind the
        // fire while the other carries the weight into the follow-through.
        float reach=CastDown*(side==carrier?1:.54f);
        var high=X(side*69,-91);
        var palm=Mix(Idle(side).Cuff,high,Heave);
        palm=Mix(palm,X(side*54,-27)+Aim*74,reach);
        return new Sleeve(palm,side,-side*Heave*1.17f+side*reach*.47f,reach>.6f);
    }
    void Immolation()
    {
        if(Time<16)Approach(315,-82,41);
        else if(Time<=ThrowSun)Brake(.72f);
        else if(Time==ThrowSun+1)Speed=-Aim*16;
        else if(Time<80)Brake(.88f);
        else GlideAt(X(FarSide*326,-113),41);
        if(Time==4)StormStage.Play("Stormtide/Procession",C,.86f);
        if(Time==20) {
            carrier=Face;
            // The incandescent core starts between the real hands.
            var root=(Fingers(1)+Fingers(-1))*.5f;
            var apex=C+X(0,-164);
            var hit=Estimate(58,689,.49f);
            float floor=StormMath.FloorAt(hit.X,P.Y,0,373);
            if(float.IsFinite(floor))hit.Y=Min(hit.Y,floor-26);
            Commit(hit);
            Aim=UnitVector(Mark-apex);
            if(Host)FallingSun.Cast(Lord,root,apex,Mark,ThrowSun-Time,28,0);
            StormStage.Hit("Stormtide/CastIron","Stormtide/BellowsOpen",root,-Vector2.UnitY,1.17f,1);
        }
        Prime(Heave);
        // Open the heavens in the direction of sustained motion, or
        // straddle a hovering player. The outside sun falls last.
        if(Act==Pyre && !Reprieve && Time==78) {
            int leading=Sailing?RunTo:carrier;
            var centre=Estimate(53,669,.41f);
            float floor=StormMath.FloorAt(P.X,P.Y,0,369);
            if(float.IsFinite(floor))centre.Y=Min(centre.Y,floor-24);
            for(int j=0;j<2;j++) {
                int s=j==0?-leading:leading;
                var target=centre+X(s*(Sailing?241:184),0);
                var root=target+X(s*122,-347);
                FallingSun.Cast(Lord,root,root,target,33+j*19,23,s);
            }
            StormStage.Play("Stormtide/Handful",C,.75f);
        }
        int settle=Act==Pyre && !Reprieve?160:99;
        if(Time>settle)Open(Reprieve?1.72f:1.42f);
        if(Time>=settle+42)Begin(Offering);
    }
}

public sealed class FallingSun : ConcertHazard
{
    Vector2 apex,land;
    int flight;
    bool Small=>Kind!=0;
    EffectInstance flame,exhaust;
    protected override bool Live=>Frame>=0 && Frame<flight+5;
    internal static void Cast(TideLord owner,Vector2 at,Vector2 high,Vector2 target,int lead,int travel,int side)
    {
        var p=Spawn<FallingSun>(owner,at,Vector2.Zero,side,1.34f,lead,travel+8,side==0?62:42);
        if(p==null)return;
        p.apex=high;p.land=target;p.flight=travel;
    }
    protected override void Pack(BinaryWriter w)
    {
        w.Write(apex.X);w.Write(apex.Y);w.Write(land.X);w.Write(land.Y);w.Write((byte)flight);
    }
    protected override void Unpack(BinaryReader r)
    {
        apex=new(r.ReadSingle(),r.ReadSingle());land=new(r.ReadSingle(),r.ReadSingle());flight=r.ReadByte();
    }
    Vector2 At(int f)
    {
        if(f<0)return Vector2.Lerp(Origin,apex,Ease((f+Warning)/18f));
        float u=Math.Clamp(f/(float)flight,0,1);
        return Vector2.Lerp(apex,land,u*(.28f+.72f*u));
    }
    Vector2 Direction=>(land-apex).SafeNormalize(Vector2.UnitY);
    float Blast=>Radius*(1+.71f*Ease((Frame-flight+1)/3f));
    protected override void Step()
    {
        Here=At(Frame);
        if(Frame==-7 && !Small)StormStage.Play("Stormtide/Ingot",Here,.72f);
        if(Frame==0) StormStage.Hit("Stormtide/Blowback","Stormtide/Belch",Here,Direction,Small?1.2f:1.7f,2.2f);
        if(Frame==flight) {
            flame?.Stop();exhaust?.Stop();
            StormStage.Hit("Stormtide/Wildfire","Stormtide/Scoria",land,Direction,Radius/62,Small?2.3f:4.1f);
            if(Host) {
                // Two mobile fronts peel off the rim. The upper escape
                // route above the impact remains clear even in master.
                int n=(Small?4:7)+(Main.expertMode?1:0);
                for(int side=-1;side<=1;side+=2)for(int j=0;j<n;j++) {
                    float a=-1.04f+j*1.83f/(n-1);
                    var v=new Vector2(side*Cos(a),Sin(a));
                    StormRound.Fire(Captain,j%3==1?StormAmmo.Wick:StormAmmo.Cinder,land+v*Radius*.9f,
                        v*(9+1.12f*(j%3)+(Small?2:0)),j%3==1?8:10,92,1,.056f);
                }
            }
        }
        if(Frame>=flight)return;
        float heat=Frame<0?.35f*Ease((Frame+Warning)/23f)*Ease(-Frame/9f):0;
        float q=Radius/62*Ease((Frame+Warning+1)/21f)*(1+heat);
        // Compress along the throw axis while held, then shear the back
        // of the surface into an exhaust that grows with actual travel.
        float push=Frame<0?0:Ease((Frame+1)/8f);
        float squash=Frame<0?Ease((Frame+8)/8f):1-push;
        var angle=Direction.ToRotation();
        if(push>0) {
            float trail=Min(1.7f,Vector2.Distance(Here,At(Frame-1))/26);
            Show(ref exhaust,"Slipfire",Frame,28,Here,angle,
                q*push*(.45f+trail*.79f),q*push,Color.White,Projectile.identity,
                EffectRenderLayer.BehindNPCs);
        }
        Show(ref flame,"RedSun",Frame+Warning,30,Here,angle,
            q*(1-.17f*squash+.13f*push),q*(1+.11f*squash-.074f*push),Color.White,Projectile.identity);
    }
    internal override bool Hits(Vector2 p,Vector2 h)=>StormMath.Test(p,h,At(Frame-1),Here,Blast);
    internal override void Protect(Vector2 camera)=>CuePocket.Eye(Here-camera,Blast+6,.97f);
    protected override void Render(SpriteBatch b,Vector2 camera)
    {
        var p=Here-camera;
        if(Frame<0) {
            float q=Ease((Frame+Warning)/Warning);
            Tell(b,apex-camera,Direction,Vector2.Distance(apex,land),AshBearer.Orange,q,34);
            StormCue.Pool(b,land-camera+Vector2.UnitY*12,Radius*1.52f,AshBearer.Orange,q);
        }
        if(Frame<flight && flame?.IsAlive()==true)return;
        if(Frame<flight+5) {
            float r=Blast*(Frame>=0?1:Ease((Frame+Warning)/21f));
            StormCue.Glow(b,p,0,r*3.16f,r*3.16f,AshBearer.Red,1,false);
            StormCue.Glow(b,p,0,r*2.35f,r*2.35f,AshBearer.Honey,1);
        }
    }
    protected override void Finish(){flame?.Stop();exhaust?.Stop();}
}
