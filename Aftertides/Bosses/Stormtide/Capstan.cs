using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using System;
using static System.MathF;
using static Aftertides.NautarchArt;

namespace Aftertides;
internal sealed partial class Windlass
{
    Vector2 Rig(float x,float y)=>C+Local(x,y).RotatedBy(Tilt*Face);
    Vector2 Axle=>Rig(-30,0);
    Vector2 Prow=>Rig(78,34);
    Vector2 Trunnion=>Rig(17,19);
    Vector2 Keel=>Rig(-16,39);
    Vector2 Jet=>Rig(-124,4);
    Vector2 Gun=>Local(Cos(helm),Sin(helm));
    Vector2 Muzzle=>Trunnion+Gun*TubeLength;
    float TubeLength {
        get {
            float pull=Act==Haul && Time>Catch?25*Ease(Catch,Catch+27):0;
            if(Act==Ram)pull=30;
            return 77+16*Charge-1.44f*recoil-pull;
        }
    }
    Vector2 Eye=>Rig(58,-1);
    // The last link is on the eye behind the flukes, not on the
    // spear point. Reserve enough height for the shackle over the pier.
    Vector2 Socket => hook-Aim*Min(42,Max(0,Vector2.Dot(hook-Muzzle,Aim)));
    Vector2 Cable(float t)
    {
        // A broad run of slack becomes tight immediately before the
        // winch engages. The brass links, not a drawn beam, carry the cue.
        float taut=Ease(Catch,ReleaseAt-5);
        var end=Socket;
        float slack=Min(27,Max(4,(end.Y-Muzzle.Y)*.18f));
        float sag=Min(slack,Vector2.Distance(Muzzle,end)*.08f)*(1-.981f*taut);
        return Mix(Muzzle,end,t)+X(0,4*t*(1-t)*sag);
    }
    protected override void Advance()
    {
        Gait=(Gait+.118f)%Tau;
        screw=(screw+.061f+.019f*Abs(Speed.X)+.095f*Charge)%Tau;
    }
    void ChainArt(StormPen pen)
    {
        if(Act!=Haul || Time<Launch || Returning || Time>ReleaseAt+transit && Time>=ReleaseAt)return;
        float loose=cut==0?0:Rise(cut,cut+15);
        if(loose>=1)return;
        float separation=(Muzzle-Socket).Length();
        float scale=1-loose*.52f;
        if(separation>=12) {
            int links=Math.Clamp((int)MathF.Round(separation/12f),1,131);
            var tint=Color.Lerp(new Color(189,200,230),Color.White,Charge);
            for(int i=0;i<links;i++) {
                float a=i/(float)links,b=(i+1f)/links;
                bool front=a>.72f;
                if(loose>0 && (front?a<.72f+.28f*loose:a>.72f-.72f*loose)) continue;
                var first=Cable(a);
                var d=Cable(b)-first;
                var p=first+d*.5f;
                if(cut>0)p.Y+=44*loose*loose*Sin(a*PI);
                if(Taut && Abs(a-.72f)<.021f)continue;
                pen.Part(Link,p,d.ToRotation(),scale,tint:tint,stretch:X(1,i%2==0?1:.57f),opacity:1-loose);
            }
        }
        var head=hook-Aim*42;
        pen.Bone(Bolt,head,hook,tint:Color.White,opacity:1-loose);
    }
    protected override void Paint(StormPen b)
    {
        float bank=Tilt*Face;
        float fold=Act==Field?Gate(Drop-28,Drop-7,Drop+15*Mines,Drop+15*Mines+19):0;
        float fast=Unit(Abs(Speed.X)/17);
        float flap=.093f*Sin(Gait)-.46f*fold-.18f*fast;
        Color far=new(141,157,199);
        b.Part(NautarchArt.Plane,Rig(-6,-19),bank+Face*(.71f+flap),.97f,tint:far);
        b.Part(Drive,Rig(-68,6),bank+.048f*Face*Sin(Gait));
        b.Part(Rotor,Jet,bank+Face*screw*.83f,.84f,
            stretch:X(.63f+.064f*Sin(4*screw),.97f));
        b.Part(Cab,Axle,bank);
        b.Part(Rotor,Axle,Face*screw,.56f);
        b.Part(NautarchArt.Plane,Rig(-39,12),bank+Face*flap,.84f);
        if(Act==Field && Time<Drop+(Mines-1)*15 && Time>Drop-18)
            b.Part(Bomb,Keel-X(0,8-7*Sin(Gait)),Time*.08f,.83f);
        ChainArt(b);
        // The breech recoils around the actual pivot. No second barrel
        // remains painted on the parent when the weapon traverses.
        b.Bone(Bore,Trunnion,Muzzle,thickness:Act==Battery?1.07f:1);
        if(Age>0&&!Returning) {
            if(Act==Haul && Time<Launch) {
                var end=Muzzle+Gun*(11+15*Charge);
                b.Bone(Bolt,end-Gun*39,end);
                if(Time>Clamp) {
                    StormCue.Pool(b.Batch,Mark-b.Camera+X(0,6),26,GlassBlue,Charge);
                    StormCue.DrawIn(b.Batch,end-b.Camera,Gun,16,Brass,Charge);
                }
            }
            if(Act==Battery && Charge>.03f)
                StormCue.DrawIn(b.Batch,Muzzle-b.Camera,Gun,22,Brass,Charge);
            if(Act==Ram && Charge>.04f) {
                StormCue.Incandesce(b.Batch,Prow-b.Camera,GlassBlue,Charge,28);
                StormCue.DrawIn(b.Batch,Jet-b.Camera,Local(-1,0),24,Brass,Charge);
            }
        }
        b.Shine(Eye,cut>0?Brass:GlassBlue,.37f+Charge*.48f,23);
        if(fast>.11f)b.Shine(Jet,GlassBlue,fast*.65f,32);
    }
    internal override void Protect(Vector2 camera)
    {
        base.Protect(camera);
        if(Taut)CuePocket.Eye(Coupler-camera,31,.94f);
    }
}

public sealed class ClutchBlock : StormEscort
{
    public override string Texture=>"Aftertides/Assets/Stormtide/Nautarch";
    protected override void Setup()
    {
        NPC.width=43; NPC.height=39; NPC.lifeMax=77; NPC.defense=4;
        NPC.HitSound=SoundID.NPCHit4;
    }
    public override void ApplyDifficultyAndPlayerScaling(int n,float balance,float bossAdjustment)
        =>NPC.lifeMax=(int)((Main.masterMode?.35f:.53f)*balance*NPC.lifeMax);
    protected override void Act(TideLord lord)
    {
        if(lord.Storm is not Windlass helm || !helm.Taut) {
            NPC.velocity=Vector2.Zero;
            Expose(false);
            if(Host) Dismiss();
            return;
        }
        Expose(true);
        NPC.velocity=helm.Coupler-Here;
    }
    protected override void Torn(TideLord lord)
    {
        if(lord.Storm is Windlass helm)helm.Sever(Here);
    }
    private protected override void Paint(StormPen pen,TideLord lord)
    {
        if(lord.Storm is not Windlass helm || !helm.Taut)return;
        float heat=.68f+.26f*Cos(Frame*.31f);
        var at=helm.Coupler;
        pen.Part(Bomb,at,0,1.19f);
        pen.Shine(at,new Color(255,87,31),heat*.56f,34);
        StormCue.Incandesce(pen.Batch,at-pen.Camera,new Color(243,31,26),heat*.85f,13);
    }
}
