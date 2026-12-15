using System;
using Microsoft.Xna.Framework;
using Terraria;
using static System.MathF;
using static Aftertides.VFXEasing;
using static Aftertides.BreakwaterDyes;

namespace Aftertides;

// No world batch switching here. The original keeper cells are drawn normally;
// only these accents are handed off to the shared underprint / emission passes.
internal static class KeeperWake
{
    internal static void Paint(NPC npc,Vector2 camera,int kind,KeeperMotion move,int tick,bool biting,
        Vector2 departure,Vector2 launch,int age,KeeperPins pins)
    {
        Vector2 p=npc.Center-camera;
        if(!TideFX.InRange(p,620))return;
        int coat=kind==2&&move.Start==163?4:kind;
        Spectrum s=Coat(coat);
        int key=0x44ad0000+(npc.whoAmI<<6)+(coat<<3)+(move.Sweep?4:0);
        float clock=(npc.ai[1]%1800)*.037f;
        Vector2 d=npc.velocity.SafeNormalize(Vector2.UnitX*npc.spriteDirection);
        Vector2 wake=p-d*16+new Vector2(0,5);
        float breath=.5f+.5f*Sin(clock*2.4f);
        Inked(Sigil.SmokePuff,wake,47+5*breath,27+7*breath,Angle(d)+.12f,s,
            biting?.43f:.25f,clock*.33f,.09f);
        if(kind==3){
            // The light is mounted on the raised lure, not on the hitbox centre.
            Vector2 eye=p+new Vector2(pins.Lure.X*npc.spriteDirection,pins.Lure.Y).RotatedBy(npc.rotation);
            Inked(Sigil.SoftGlow,eye,17+breath*8,14+breath*6,-.22f,Lure,.6f+.13f*breath,clock);
        }
        if(Crossing.Storm)Windward(npc,p,coat,move,tick,biting,clock,pins);
        if(!move.Active)return;
        if(tick<move.Start){
            Warn(npc,camera,move,tick,coat,s,p,key,clock);
            return;
        }
        int since=tick-move.Start;
        if(since==age&&age<18)
            Release(departure-camera,launch.SafeNormalize(d),coat,move.Sweep,s,age,key);
        if(biting){
            Edge(p,d,coat,move.Sweep,s,clock,since);
            Tail(npc,camera,coat,s,clock,since,0);
        }else if(tick-move.End<6){
            Tail(npc,camera,coat,s,clock,since,tick-move.End+1);
        }
    }

    // A pale wind-torn crest distinguishes the existing gale variant before
    // it attacks. The gold stays on the anatomy, not floating above the name.
    static void Windward(NPC npc,Vector2 p,int coat,KeeperMotion move,int tick,bool biting,float clock,KeeperPins pins)
    {
        float e=move.Active&&tick<move.Start?EaseInCubic(1-(move.Start-tick-1)/(float)move.Charge):0;
        float lean=Sin(clock*2.23f),gain=biting?.51f:.73f+.16f*e,face=npc.spriteDirection;
        Vector2 Pin(Vector2 organ)=>p+new Vector2(organ.X*face,organ.Y).RotatedBy(npc.rotation);
        Vector2 a1=Pin(pins.First),a2=Pin(pins.Second);
        Vector2 crest=(a1+a2)*.5f;
        // A four cell contact stroke sweeps the wings beneath the lamp.
        // Turn the overlaid gold quills with their feather mass.
        float sweep=coat==1?(pins.First.Y+pins.Second.Y)*.032f:0;
        float a=npc.rotation+face*(.19f*lean-.24f*e+sweep);
        Inked(Sigil.SmokePuff,crest,30,20,a,Gilt,.43f,clock,.06f);
        switch(coat){
            case 0: // salt caught on the high claw
                Joint(BranchLaw.Clasp,e,false,Sigil.Foam,a1,17,23,a-.36f*face,Brine,gain,clock,.06f,false,face<0);
                Joint(BranchLaw.Flint,e,true,Sigil.Fissure,a2,10,19,a+.43f*face,Hook,gain,-clock);
                break;
            case 1: // pair of outer gilded pinions
                Joint(BranchLaw.Pinion,e,true,Sigil.Feather,a2,16,29,a,Gilt,gain,-clock,.08f,false,face>0);
                Joint(BranchLaw.Pinion,e,true,Sigil.Feather,a1,13,24,a,Hook,gain,clock,.06f,false,face<0);
                break;
            case 2:
            case 4: // a folded, two-toned crown on the bell
                Joint(BranchLaw.Petal,e,true,Sigil.Petal,a2,14,18,a-.17f*face,Brine,gain,-clock,.08f,false,face>0);
                Joint(BranchLaw.Bell,e,true,Sigil.Crest,a1,17,21,a+.35f*face,Gilt,gain,clock,.1f,false,face<0);
                break;
            default: // torn dorsal fin, not a second, misleading lure
                Joint(BranchLaw.Fin,e,true,Sigil.Foam,a1,20,24,a-.4f*face,Gilt,gain,clock,.09f,false,face>0);
                Joint(BranchLaw.Fin,e,true,Sigil.Feather,a2,12,20,a-.23f*face,Brine,gain,-clock,.06f,false,face>0);
                break;
        }
    }

    // A dash is not a laser. Two asymmetric currents fold onto the measured
    // centreline, with a dimmer wash beneath. Both lips actually end at the
    // computed bounds, including the tighter steering arc of the angler.
    static void Canal(ReadOnlySpan<Vector2> axis,Spectrum s,float amount,float pull,float clock,bool turn,int coat,float phase)
    {
        float width=(turn?32:42)-9*pull;
        var soft=new Spectrum(s.Edge,s.Body,Color.Lerp(s.Body,s.Core,.55f));
        TideFX.Trail(axis,width,soft,amount*(.26f+.17f*pull),clock*.63f,.17f*(1-pull));
        Span<Vector2> near=stackalloc Vector2[64],far=stackalloc Vector2[64];
        int n=axis.Length==2?21:axis.Length;
        for(int j=0;j<n;j++){
            float t=j/(float)(n-1);
            Vector2 center=axis.Length==2?Vector2.Lerp(axis[0],axis[1],t):axis[j];
            Vector2 along=axis.Length==2?axis[1]-axis[0]:axis[Math.Min(j+1,n-1)]-axis[Math.Max(0,j-1)];
            float edge=Sin(PI*t);
            float lift=(turn?7:10)*(1-.53f*pull)*edge;
            Vector2 side=Normal(along.SafeNormalize(Vector2.UnitY));
            // These are shoulders, never a substitute for the measured
            // axis. The live centre remains legible under low-flash mode.
            float dent=1-Unit(5*Abs(t-phase*.96f));
            var (outer,inner)=coat switch {
                0=>(1.37f-.73f*dent,1.26f-.68f*dent),
                1=>(.91f+.41f*Sin(10*t-phase*12),.81f-.39f*Cos(13*t-phase*11.7f)),
                2=>(1+.37f*Sin(PI*t*3)*Cos(phase*8.2f),.9f-.33f*Sin(PI*t*3)*Sin(phase*8.2f)),
                4=>(.68f+.51f*Abs(Sin(10*t+.39f*phase)),.74f+.65f*Abs(Sin(13.3f*t-.31f*phase))),
                _ when turn=>(1.45f-.56f*dent,.59f+.32f*Sin(5*t-phase*5.1f)),
                _=>(.74f+.61f*dent,.89f+.29f*Sin(14*t-clock*2.61f))
            };
            near[j]=center+side*lift*outer;
            far[n-1-j]=center-side*lift*inner;
        }
        TideFX.Trail(near[..n],13+2*pull,s,amount*(.34f+.34f*pull),clock*.88f,.13f);
        TideFX.Trail(far[..n],15-4*pull,turn?Lure:s,amount*(.39f+.26f*pull),-clock*1.19f,.11f);
    }

    static void Warn(NPC npc,Vector2 camera,KeeperMotion move,int tick,int coat,Spectrum s,Vector2 p,int key,float clock)
    {
        Span<Vector2> path=stackalloc Vector2[64];
        var target=Main.player[npc.target];
        int count=move.Predict(npc.Center,npc.velocity,npc.whoAmI,target.Center,target.velocity,tick,camera,path);
        if(count<2)return;
        path=path[..count];
        Vector2 root=path[0],tip=path[^1];
        Vector2 d=(path[1]-root).SafeNormalize(Vector2.UnitY);
        Vector2 arm=(root-p).LengthSquared()>256?(root-p).SafeNormalize(d):d;
        Vector2 side=Normal(arm),last=(tip-path[^2]).SafeNormalize(d);
        int left=move.Start-tick;
        float t=1-(left-1)/(float)move.Charge;
        float e=EaseInCubic(t),read=EaseOutExpo(t),a=Angle(arm);
        // Keep the projected corridor readable on low-flash. The flash itself and
        // the ornamental accents obey the full comfort setting.
        float visible=(.62f+.38f*Glass.Flash)*read;
        Canal(path,s,visible,e,clock,move.Sweep,coat,t);
        Joint(BranchLaw.Spur,e,false,Sigil.SharpSpark,tip-last*6,27+8*e,17+4*e,Angle(last),s,.65f*read,-clock);
        if(move.Sweep){
            // Translucent winding approach to the point that actually becomes
            // dangerous. It must not look like a continuation of the red bite.
            Joint(BranchLaw.Fin,e,false,Sigil.Crest,root,45+12*e,28+17*e,Angle(d)-.74f,Fin,.71f*read,clock,.1f,true);
            Joint(BranchLaw.Fin,e,false,Sigil.SlashArc,root-d*5,54-13*e,36+17*e,Angle(d)+1.96f,Lure,.54f*read,-clock,.12f,true);
        }
        float pull=30-11*e;
        float glow=(.45f+.40f*e)*read;
        Vector2 focus=p+arm*(22-6*e);
        Inked(Sigil.SoftGlow,focus,40-12*e,31+4*e,a,s,.45f*glow,clock);
        switch(coat){
            case 0: // shell left and right, the open jaws fold together
                Joint(BranchLaw.Clasp,e,false,Sigil.SlashArc,p-side*pull,49-17*e,27+18*e,a-1.1f+e*.69f,Crab,glow,-clock,.14f,true);
                Joint(BranchLaw.Clasp,e,false,Sigil.Crest,p+side*(pull-4),38+8*e,31,a+.93f-e*.61f,Hook,glow,clock,.13f);
                break;
            case 1: // feathers slide towards the lamp with different roll angles
                Joint(BranchLaw.Pinion,e,true,Sigil.Feather,p-side*pull-arm*6,30,47-13*e,a+.33f+.36f*e,Wing,glow,clock);
                Joint(BranchLaw.Pinion,e,true,Sigil.Feather,p+side*pull-arm*5,33,41-8*e,a-.37f-.39f*e+PI,Wing,glow,-clock,.08f,false,true);
                Joint(BranchLaw.Pinion,e,true,Sigil.SlashArc,p-arm*14,27+12*e,68-27*e,a+PI,Wing,.68f*glow,clock,.12f,true);
                break;
            case 2: // engraved inverted bell, warm gold fringe
                Joint(BranchLaw.Bell,e,true,Sigil.RuneCircle,p+arm*(pull+3),25+3*e,73-19*e,a-.1f+.21f*e,Bell,glow,clock,.07f,true);
                Joint(BranchLaw.Petal,e,true,Sigil.Petal,p+side*(pull-8),24,30-9*e,a+1.63f,Hook,.80f*glow,-clock);
                break;
            case 4: // fractured return, not a new copy of the outbound effect
                Joint(BranchLaw.Flint,e,true,Sigil.Fissure,p+arm*(pull-4),28+4*e,58-18*e,a-.44f+.35f*e,Hook,glow,clock,.08f);
                Joint(BranchLaw.Flint,e,true,Sigil.Shard,focus-side*13,21,40-13*e,a+.51f,Hook,glow,-clock,.09f);
                Joint(BranchLaw.Flint,e,true,Sigil.Shard,focus+side*15,15,28-6*e,a+1.17f,Bell,.75f*glow,clock);
                break;
            default:
                float sweep=move.Sweep?-1:1;
                Joint(move.Sweep?BranchLaw.Fin:BranchLaw.Jaw,e,true,Sigil.SlashArc,p+arm*11,55,69-20*e,a+sweep*(.44f-.73f*e),Fin,glow,clock,.09f,true);
                Joint(BranchLaw.Fin,e,true,Sigil.Foam,p-side*pull+arm*3,29,38,a+.53f+sweep*.45f*e,Fin,glow,-clock);
                Joint(BranchLaw.Spur,e,false,Sigil.SharpSpark,focus+arm*(8-6*e),32,18,a,Lure,glow,-clock);
                break;
        }
        if(left<=2){
            TideFX.Flash(focus,30,coat==3?Lure:s,2-left,.44f);
            CustomParticleSystem.Ambient(key,focus,-arm*1.3f,Cut(coat),s,4,2.2f,10,6,.018f);
        }
    }

    static void Edge(Vector2 p,Vector2 d,int coat,bool sweep,Spectrum s,float clock,int age)
    {
        float kick=EaseOutExpo((age+1)*.18f);
        float swell=.84f+.16f*Cos(clock*6);
        Vector2 edge=p+d*(20+2*kick),side=Normal(d);
        float a=Angle(d);
        switch(coat){
            case 0:
                Joint(BranchLaw.Clasp,kick,true,Sigil.Crest,edge+side*6,31*kick,38*swell,a+.65f,Crab,.79f,clock);
                Joint(BranchLaw.Clasp,kick,true,Sigil.SlashArc,edge-side*6,23*kick,43*swell,a-.55f,Hook,.73f,-clock,.12f,true);
                break;
            case 1:
                Joint(BranchLaw.Spur,kick,false,Sigil.SharpSpark,edge,37*kick,17*swell,a,s,.78f,clock);
                Joint(BranchLaw.Pinion,kick,true,Sigil.SlashArc,edge-d*4,21*kick,53*swell,a+.08f,s,.63f,-clock,.12f,true);
                break;
            case 2:
                Joint(BranchLaw.Bell,kick,true,Sigil.SlashArc,edge,25*kick,49*swell,a,Bell,.75f,-clock,.09f,true);
                Joint(BranchLaw.Petal,kick,true,Sigil.Petal,edge+side*10,12,21,a+1.16f,Hook,.66f,clock);
                break;
            case 4:
                Joint(BranchLaw.Flint,kick,true,Sigil.Shard,edge+d*4,17,26*kick,a+.67f,Hook,.89f,clock);
                Joint(BranchLaw.Flint,kick,true,Sigil.Fissure,edge-d*5,14,37*swell,a-.16f,Bell,.65f,-clock);
                break;
            default:
                Joint(BranchLaw.Fin,kick,true,Sigil.Foam,edge+side*(sweep?14:-14),26*kick,34*swell,a+.73f,Fin,.78f,clock);
                Joint(sweep?BranchLaw.Fin:BranchLaw.Jaw,kick,true,Sigil.SlashArc,edge,23*kick,41*swell,a+(sweep?.31f:-.21f),Lure,.78f,-clock,.08f,true);
                break;
        }
    }

    static void Tail(NPC npc,Vector2 camera,int coat,Spectrum s,float clock,int since,int retreat)
    {
        Span<Vector2> path=stackalloc Vector2[8];
        path[0]=npc.Center-camera;
        int n=1,len=Math.Min(Math.Min(npc.oldPos.Length-1,Glass.Quiet?4:7),since+1);
        for(int i=0;i<len;i++){
            Vector2 previous=npc.oldPos[i+1];
            if(previous==Vector2.Zero)break;
            // Entity.Center truncates half-width. With a 37-pixel keeper,
            // Size * 0.5 would introduce a half-pixel kink on every head.
            var q=previous+new Vector2(npc.width/2,npc.height/2)-camera;
            if(Vector2.DistanceSquared(path[n-1],q)>96*96)break;
            path[n++]=q;
        }
        if(n<2)return;
        float erode=EaseInOutQuint(retreat/6f),weight=(1-erode)*Glass.Flash;
        float w=coat switch{0=>38,1=>25,2=>34,4=>22,_=>32};
        // Blend the first arc underneath the outer fin. Cutting the ribbon
        // back to the full width of the lure would leave an air gap from
        // its tiny tucked tail to the leading edge of the wake.
        float clearance=coat switch{0=>13,1=>15,2=>18,4=>13,_=>9};
        float protect=coat switch{1=>32,3=>34,_=>clearance+9};
        Vector2 core=path[0];
        n=TideFX.WakeShoulder(path[..n],clearance,ref w,ref weight);
        if(n<2)return;
        TideFX.Trail(path[..n],w*(1-.68f*erode),s,.76f*weight,-clock*1.47f,erode,false,core,protect);
        if(Glass.Quiet||n<3)return;
        // The secondary edge rides the same physical history, with each
        // material breathing across the wake. Both endpoints stay pinned.
        var glint=coat switch {0=>Hook,2=>Hook,4=>Bell,3=>Lure,_=>Wing};
        for(int i=1;i<n-1;i++){
            float u=i/(float)(n-1);
            var flank=Normal((path[i-1]-path[i+1]).SafeNormalize(Vector2.UnitY));
            float slip=coat switch{
                0=>.17f*(1-2*EaseInOutQuint(u)),
                1=>.22f*Sin(7.2f*u-.34f*since),
                2=>.15f*Sin(PI*u*2)*Cos(.33f*since),
                4=>.13f*Asin(Sin(9.8f*u-.17f*since)),
                _=>.21f*Cos(.37f*since-5.1f*u)
            };
            path[i]+=flank*(w*slip*Sin(PI*u));
        }
        TideFX.Trail(path[..n],.35f*w,glint,.53f*weight,clock*.84f,erode,false,core,protect);
    }

    static void Release(Vector2 p,Vector2 d,int coat,bool sweep,Spectrum s,int age,int key)
    {
        float a=Angle(d),clock=age*.054f;
        float lift=EaseOutExpo((age+1)/12f);
        float erode=EaseInOutQuint(age/18f);
        float density=(1-erode)*.86f;
        var second=coat switch{0=>Hook,2=>Hook,4=>Bell,3=>Lure,_=>Wing};
        Vector2 side=Normal(d);
        Vector2 bed=p-d*(8*lift);
        Joint(Tissue(coat,sweep),lift,false,Sigil.SmokePuff,bed,34+43*lift,23+25*lift,a+.21f,s,density*.65f,clock*.68f,erode);
        if(age<3){
            TideFX.Flash(p,coat==3?74:61,second,age,.94f);
            var piece=coat switch {0=>Sigil.Foam,1=>Sigil.Feather,2=>Sigil.Petal,4=>Sigil.Shard,_=>Sigil.Crest};
            CustomParticleSystem.Ambient(key+1,p,-d*2.8f,piece,s,8,4.1f,20,11,coat==1?-.024f:.091f);
            if(Crossing.Storm)CustomParticleSystem.Ambient(key+3,p,side*.72f-d*.81f,Sigil.Feather,Gilt,4,4.9f,17,8,-.061f);
            CustomParticleSystem.Ambient(key+2,p,d*.71f,coat is 0 or 4?Sigil.Shard:Sigil.SharpSpark,second,5,4.8f,14,6,.06f);
        }
        if(age<2)return;
        float rise=EaseOutExpo((age-1)/13f);
        float clink=EaseOutExpo((age-1)/20f);
        float direction=sweep||coat==4?-1:1;
        float slant=a+(.26f-.52f*rise)*direction;
        float height=24+rise*(coat==1?80:57);
        Joint(Tissue(coat,sweep),1-rise,true,Sigil.TornRing,bed,16+42*rise,height,slant,s,density,clock,erode,true);
        if(Crossing.Storm)
            Joint(BranchLaw.Pinion,clink,true,Sigil.Crest,bed+side*8,18+28*clink,height*.66f,a+.57f-.74f*rise,Gilt,density*.53f,-clock,erode,true);
        if(coat==4){
            Joint(BranchLaw.Flint,clink,true,Sigil.Fissure,p+side*5,22+25*rise,21+61*clink,a-.52f+.35f*clink,Hook,density,-clock,erode);
        }else{
            var shape=coat switch{0=>Sigil.Crest,1=>Sigil.SlashArc,2=>Sigil.Foam,_=>sweep?Sigil.Crest:Sigil.SlashArc};
            Joint(Tissue(coat,sweep),clink,false,shape,p+side*(11*clink*direction)-d*5,12+39*clink,24+46*clink,
                a+direction*(2.37f+.94f*clink),second,density*.82f,-clock*.81f,erode,true,sweep);
        }
    }
}
