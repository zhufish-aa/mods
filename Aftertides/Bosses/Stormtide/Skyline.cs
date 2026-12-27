using System;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides.Effects;
using static System.MathF;
using A=Aftertides.SkywhaleArt;
namespace Aftertides;

internal sealed partial class Cloudpass
{
    Vector2 Rib(float fore,float down)=>C+Local(fore,down).RotatedBy(Face*Tilt);
    Vector2 Brow=>Rib(73,-3);
    Vector2 Shoulder=>Rib(-8,9);
    Vector2 Vent=>Rib(21,-37);
    Vector2 Foundation=>Rib(-6,-35-1.8f*Sin(Gait));
    float CityAngle=>(.56f*Tilt+heel)*Face;
    Vector2 Window=>Foundation+Local(50.4f,-17.1f).RotatedBy(CityAngle);
    Vector2 Neck=>Rib(2,10);
    Vector2 Mouth=>Neck+Local(99,-2).RotatedBy((Tilt+jaw*.47f)*Face);
    Vector2 Root=>Rib(-61,4);
    Vector2 Stock=>Root+Local(-110*Cos(bend),110*Sin(bend));
    Vector2 Blade=>Stock+Local(-31*Cos(rudder),31*Sin(rudder));
    int vented=-1,ventedPhase=-1,ventedStamp;
    // The live reserve may exceed wingTimeMax (rocket boot time). Measure
    // this pass per player and discard it immediately on a change of gear.
    // No additional flight is granted to a mount, pet or infinite-flight set.
    readonly Flight[] lift=new Flight[Main.maxPlayers];
    struct Flight
    {
        internal int Stamp,Phase,Pass,Wings,Boots,Max;
        internal float Peak;
    }
    void Remember()
    {
        foreach(var p in Main.ActivePlayers) {
            int index=p.whoAmI;
            if((uint)index>=lift.Length || p.dead || p.ghost || p.mount.Active)continue;
            ref var h=ref lift[index];
            if(h.Stamp!=Stamp || h.Phase!=Phase || h.Pass!=Turn ||
               p.wingsLogic!=h.Wings || p.rocketBoots!=h.Boots || p.wingTimeMax!=h.Max) {
                h=new Flight {Stamp=Stamp,Phase=Phase,Pass=Turn,Wings=p.wingsLogic,Boots=p.rocketBoots,Max=p.wingTimeMax};
            }
            h.Peak=Max(h.Peak,p.wingTime);
        }
    }
    protected override void Advance()
    {
        Gait=(Gait+.093f+.0037f*Speed.Length())%Tau;
        int blast=salvo==0?Fire:48;
        turn=bank==0 || Age<=0?0:Gate(0,9,11,20);
        roll+=(.37f*turn+.07f*Sin(Gait)-roll)*.22f;
        float open=Act switch {
            Blow=>.543f*Gate(blast-39,blast-14,blast+2,blast+13),
            Passage=>.13f*Gate(Sail-36,Sail-21,Sail-11,Sail+2),
            _=>0
        };
        jaw+=.47f*(open-jaw);
        float oar=.19f+.18f*Cos(Gait-.34f)+roll;
        float spine=-Tilt+.2f*Sin(Gait-.64f);
        float steer=.23f*Sin(Gait-1.55f);
        if(Age>0 && !Returning) {
            if(Act==Passage) {
                Remember();
                int aft=Sail+(span==0?38:span);
                float stroke=Gate(Sail-30,Sail-12,Sail-5,Sail+9);
                float fold=Gate(Sail-6,Sail+6,aft-8,aft+9);
                float whip=rider==0?Gate(aft-7,aft+14,aft+17,aft+29):0;
                oar+=.72f*stroke-.44f*fold;
                spine+=-.43f*stroke+.28f*fold+.42f*whip;
                steer+=-.53f*whip+.35f*fold;
                if(rider!=0) {
                    float brake=Gate(gust,gust+9,aft+21,aft+42);
                    oar+=1.06f*brake;
                    spine-=.33f*brake;
                    steer+=.4f*brake;
                    if(Time>=gust && Time-gust<=24 &&
                        (vented!=Turn || ventedPhase!=Phase || ventedStamp!=Stamp)) {
                        vented=Turn;ventedPhase=Phase;ventedStamp=Stamp;
                        var p=Main.player[rider-1];
                        if(p.active && !p.dead) {
                            // Only return spent flight. A grounded spectator
                            // never gets launched or a permanent equipment buff.
                            var cap=lift[rider-1].Peak;
                            if(!p.mount.Active && p.wingTimeMax>0 && p.wingsLogic>0 && p.wingTime<cap)
                                p.wingTime=Min(cap,p.wingTime+42);
                            StormStage.Hit("Stormtide/Thermal","Stormtide/Shutter",p.Bottom,-Vector2.UnitY,1.18f,1.46f);
                        }
                    }
                }
            } else if(Act==Sound) {
                float load=Gate(Beat-44,Beat-20,Beat+7,Beat+25);
                float drive=Ease(Beat-11,Beat);
                spine+=( -.97f+1.68f*drive-spine)*load;
                steer+=( -.41f+.47f*Ease(Beat-9,Beat)-steer)*load;
                oar-=.69f*load;
            } else if(Act==Blow) {
                float brace=Gate(blast-34,blast-16,blast+5,blast+19);
                oar+=.88f*brace;
                spine-=.39f*brace;
            } else if(Act==Squall) {
                oar+=.49f*Gate(Rain-28,Rain-9,Rain+55,Rain+72);
            }
        }
        heel+=(-Tilt*.19f+.037f*Sin(Gait-.29f)-heel)*.14f;
        bend+=(spine-bend)*(Act==Sound?.85f:.32f);
        rudder+=(bend+steer-rudder)*(Act==Sound?.78f:.29f);
        fin+=(oar-fin)*.27f;
        // Save a wingbeat over a low platform. The articulated wrist
        // folds back alongside the rib instead of passing through planks.
        if(Act==Passage && turn<.08f) {
            float level=StormMath.FloorAt(Shoulder.X+Speed.X-Face*68,Shoulder.Y+Speed.Y,3,141);
            if(float.IsFinite(level)) {
                float slack=Unit((level-Shoulder.Y-Speed.Y-16)/99);
                fin=Min(fin,Tilt+Asin(slack)-.134f);
            }
        }
        UpdateWake(blast);
        // Solve from the visible fluke after the last change of angle.
        // Velocity is integrated by Terraria after this call.
        if(Act==Sound && Time==Beat && !Returning) Speed=Mark-Blade;
    }
    EffectInstance slipstream,brine,glint;
    protected override void Release()
    {
        slipstream?.Stop();brine?.Stop();glint?.Stop();
        slipstream=brine=glint=null;
    }
    void UpdateWake(int fire)
    {
        if(Age<=0 || Returning || !EffectManager.CanRun)return;
        int t=Time-Sail;
        if(Act==Passage && t>=-13 && (t<0 || t<span) && rider==0) {
            if(slipstream?.IsAlive()!=true || (t+13)%21==0) {
                slipstream?.Stop();
                slipstream=StormStage.Emit("Stormtide/Thermal",Window,EffectRenderLayer.FrontProjectiles,6,Body.whoAmI);
            }
            slipstream?.SetPosition(Window+Speed).SetRotation(-PI*.5f);
        } else if(slipstream!=null) { slipstream.Stop();slipstream=null; }
        if(Act==Passage && t>=0 && t<span) {
            float pressure=.67f+.45f*Gate(Sail-1,Sail+5,Sail+span-9,Sail+span);
            if(brine?.IsAlive()!=true || t%22==0) {
                brine?.Stop();
                brine=StormStage.Emit("Stormtide/Swell",Brow,EffectRenderLayer.FrontProjectiles,6,Body.whoAmI);
            }
            brine?.SetPosition(Brow+Speed+Local(17,0)).SetRotation(Tilt*Face)
                 .SetScale(new Vector3(Face*pressure,pressure,1));
        } else if(brine!=null) { brine.Stop();brine=null; }
        if(Act==Blow && Time>=fire-23 && Time<fire) {
            if(glint?.IsAlive()!=true)
                glint=StormStage.Emit("Stormtide/Intake",Mouth,EffectRenderLayer.FrontProjectiles,7,Body.whoAmI);
            glint?.SetPosition(Mouth+Speed).SetRotation(UnitVector(Mark-Mouth).ToRotation());
        } else if(glint!=null) { glint.Stop();glint=null; }
    }
    internal override bool Limb(int part,out Vector2 a,out Vector2 b,out float r)
    {
        if(part==1) {
            a=Brow-Speed;b=Brow+Local(11,1);r=29;
            return Act==Passage;
        }
        var span=Local(Sin(rudder),Cos(rudder))*24;
        a=Blade-span;
        b=Blade+span;
        r=18;
        return Act==Sound;
    }
    internal override void Protect(Vector2 camera)
    {
        base.Protect(camera);
        if(Age<=0 || Returning)return;
        if(Act==Passage && wind>.25f) CuePocket.Eye(Window-camera,37,.81f);
        if(Act==Sound && Time>=Beat-31 && Time<=Beat+3) CuePocket.Eye(Mark-camera,47,.79f);
        if(Act==Blow && jaw>.24f) CuePocket.Eye(Mouth-camera,36,.8f);
    }

    void Aft(StormPen p)
    {
        float squeeze=1-.94f*turn;
        float rear=1-.41f*turn;
        var root=C+(Root-C)*X(squeeze,1);
        var stock=root+(Stock-Root)*X(squeeze,1);
        if(turn>.9f)return;
        float opacity=1-Smooth(Ratio(.45f,.91f,turn));
        float flare=Act==Sound ? Gate(Beat-37,Beat-20,Beat+6,Beat+22):0;
        if(Act==Passage && span>0 && rider==0)
            flare=Gate(Sail+span,Sail+span+14,Sail+span+23,Sail+span+35);
        float angle=(-rudder+.055f)*Face;
        var shape=flare<.51f?A.Plane:A.Tail;
        p.Part(shape,stock,angle,.98f*rear,stretch:X(1-.52f*turn,
            flare<.51f?1+.78f*flare:.42f+.57f*flare),opacity:opacity);
        p.Bone(A.Spine,root,stock,tint:new Color(212,228,242),thickness:rear,opacity:opacity);
    }

    void Aspect(StormPen p)
    {
        var front=turn>.82f;
        var profile=turn<.165f;
        var bank=turn<.48f;
        float cityTilt=CityAngle*(1-turn);
        var foundation=new Vector2(C.X+(Foundation.X-C.X)*(1-turn),Foundation.Y-turn*7);
        p.Part(A.Port,foundation,cityTilt,1.18f,stretch:X(1-.33f*turn,1));
        var socket=Shoulder+Local(13,-1);
        float angle=(Tilt-fin+.39f*Sin(Gait+.36f))*Face;
        var tint=new Color(118,149,183);
        var shoulder=C+X(0,12);
        var far=Mix(socket,shoulder+Local(48,0),turn);
        p.Part(A.Wing,far,angle*(1-turn)+Face*turn*.4f,.94f,face:turn>.58f?-Face:Face,
            tint:tint,stretch:X(1-.48f*Sin(PI*turn),1));
        if(profile) {
            if(jaw>.012f) {
                float size=Unit(jaw/.53f);
                p.Part(A.Baleen,Neck,Face*(Tilt+.466f*jaw-.039f),stretch:X(1.033f,.09f+1.09f*size));
            }
            p.Part(A.Jaw,Neck,Face*(Tilt+jaw));
            p.Part(A.Head,C,Tilt*Face);
        } else {
            var part=front?A.Breast:bank?A.Bank:A.Turn;
            p.Part(part,C,(1-turn)*Tilt*Face,1,front?-1:Face);
        }
        float wave=Sin(Gait)*.021f;
        p.Part(A.Wing,Mix(Shoulder,shoulder+Local(-48,0),turn),
            (Tilt*(1-turn)-fin-.14f*turn+wave)*Face,1.02f);
        if(profile) {
            var lens=Rib(40.7f,4.6f);
            StormCue.Incandesce(p.Batch,lens-p.Camera,Lantern,.26f+.43f*Charge,12);
            StormCue.Incandesce(p.Batch,Window-p.Camera,Lantern,.31f+.57f*wind,14+8*wind);
        }
    }

    protected override void Paint(StormPen p)
    {
        Aft(p);
        Aspect(p);
        if(Age<=0 || Returning || turn>.06f)return;
        var c=p.Camera;
        if(Act==Passage && wind>.03f) {
            float pressure=rider>0?.17f:wind;
            var house=Window-c;
            StormCue.Glow(p.Batch,house,0,63,48,Lantern,.42f*wind*Glass.Flash);
            // Falling away at the highest point, moving with the passenger.
            int grit=slipstream?.IsAlive()==true?1:Glass.Quiet?3:5;
            for(int i=0;i<grit;i++) {
                float u=Age*.061f+.163f*i;
                u-=Floor(u);
                float x=(i%3-1)*(15+12*u)+2*Sin(i+6*u);
                var pos=house+X(x,-5-115*u);
                StormCue.Spark(p.Batch,pos,-Vector2.UnitY,3+5*Sin(u*PI),2.4f,Lantern,pressure*.9f*Sin(u*PI));
            }
            StormCue.Incandesce(p.Batch,Brow-c+Local(18,1),Foam,Charge*.68f,34);
        }
        if(Act==Sound && Time>=Beat-31 && Time<Beat) {
            if(shore)StormCue.Settle(p.Batch,Mark-c+X(0,32),52,Sky,Rise(Beat-31,Beat));
            StormCue.Glow(p.Batch,Blade-c,(-PI*.5f-rudder)*Face,83,46,Foam,.74f*Glass.Flash*Charge);
        }
        if(Act==Blow && Charge>0) {
            if(glint?.IsAlive()!=true)StormCue.DrawIn(p.Batch,Mouth-c,Aim,53,Foam,Charge);
            if(shore)StormCue.Pool(p.Batch,Mark-c,33,Sky,Charge);
        }
        if(Act==Squall && Charge>0)StormCue.DrawIn(p.Batch,Vent-c,-Vector2.UnitY,38,Foam,Charge);
    }
}
