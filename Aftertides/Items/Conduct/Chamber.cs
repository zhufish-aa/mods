using System;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// 5 Chorus familiars. The engine still moves them and Spark owns its own
// trajectory. A barrage is released in audible steps, not spawned then hidden.
public sealed partial class Chorus
{
    int barTick,barWarm,barTarget=-1,barWake,barLast=100,barGate,barAccent,barEcho;
    NPC tucked;
    int tuckedType=-1;
    // An autonomous phrase lasts only through this intake/volley. If the
    // owner deliberately names another target, or line of sight closes, do
    // not defer it. A recycled NPC slot cannot borrow a predecessor's breath.
    NPC PhraseTarget(Vector2 at,Player owner){
        int request=owner.MinionAttackTargetNPC;
        if(owner.HasMinionAttackTargetNPC&&request!=barTarget&&(uint)request<Main.maxNPCs){
            // A retired escort can remain the native selected index. Only an
            // eligible, currently visible order may interrupt the short phrase.
            var next=Main.npc[request];
            if(next.CanBeChasedBy()&&Vector2.DistanceSquared(at,next.Center)<880*880&&
                Collision.CanHitLine(at,1,1,next.position,next.width,next.height))return next;
        }
        if((barWarm>0||barWake>0)&&(uint)barTarget<Main.maxNPCs){
            var group=Main.npc[barTarget];
            if(ReferenceEquals(tucked,group)&&group.type==tuckedType&&group.CanBeChasedBy()&&
                Vector2.DistanceSquared(at,group.Center)<880*880&&
                Collision.CanHitLine(at,1,1,group.position,group.width,group.height))
                return group;
        }
        return Spark.Nearest(at,880,owner,true);
    }
    Vector2[] dash;
    int dashCount,attackAge=100;
    Vector2 opening;
    Vector2 nozzle,aperture,emission,exitDir;
    float hinge,shrink,tilt;
    int Chair=>Math.Max(0,Projectile.minionPos);
    float Arm=>(Chair&1)==0?1:-1;
    float Hum=>Projectile.ai[1]+Chair*6.31f;
    int Period=>Id switch{3=>47,7=>59,11=>48,15=>36,_=>32};
    int Intake=>Id switch{3=>10,7=>15,11=>12,15=>10,_=>9};
    int Number=>Id switch{3=>2,7=>1,11=>3,15=>4,_=>5};
    int At=>Id*4+3;
    // Local presentation timing. Read-only for observers; never use it as a network clock.
    public (int Target,int IntakeAge,int Remaining,int Tick,int Duration) OrdinaryPhrase
        =>(barTarget,barWarm,barWake,barTick,Period);
    void RestChamber(){
        barTarget=-1;tucked=null;tuckedType=-1;barWarm=barWake=dashCount=barEcho=0;barLast=attackAge=100;
    }
    // Duration is independent of release count. Overlaps are naturally interrupted
    // by a real command; unfinished notes may not resume on the next target.
    static float P(float t,float a,float b)=>Unit((t-a)/(b-a));
    Vector2 Where(NPC n,Player p){
        int row=Chair>>1;
        float across=(row%4)*37;
        float t=Hum*.069f;
        var elbow=p.MountedCenter;
        float lift=Sin(t*.57f+row);
        if(n==null){
            var distance=49+18*(Chair%4);
            return elbow+new Vector2(-p.direction*distance+13*Cos(t),-47-29*(Chair/4)+16*lift);
        }
        var c=n.Center;
        switch(Id){
            case 3:
                // The paired needles close near their shared sight. The moth
                // inches away from the mark, opening its second wing last.
                return c+new Vector2(Arm*(109+across+31*shrink+14*lift),-54-32*Cos(t)-row%2*27);
            case 7:
                return c+new Vector2(Arm*(48+1.14f*across+24*Sin(t)), -105-18*lift-18*shrink-row%2*30);
            case 11:
                return c+new Vector2(Arm*(136+across+17*Cos(t*.72f)),11+31*Sin(t)-21*shrink-row*18);
            case 15:{
                // The old 215/-132 orbit cropped flowers placed near the top
                // of the encounter. Bend towards the player (not the viewport).
                float bank=Math.Clamp((elbow.Y-c.Y)*.38f,-86,97);
                return c+new Vector2(Arm*(105+across+23*Sin(t*.72f)),
                    bank+23*Cos(t*.67f)-29+row%2*54+shrink*16);
            }
            default:{
                float beat=t*.61f+2.41f*Chair;
                var toward=(elbow-c).SafeNormalize(new Vector2(Arm,0));
                return c+toward.RotatedBy(beat)*(126+across+19*lift-23*shrink);
            }
        }
    }
    void PlayChamber(Player p,int tick){
        if(tick>=216000)Projectile.ai[1]=tick=0;
        var body=Projectile.Center;
        if(Vector2.DistanceSquared(body,p.Center)>1850f*1850f){
            Projectile.Center=p.Center;Projectile.velocity=Vector2.Zero;Projectile.ai[2]=0;RestChamber();
            if(Projectile.owner==Main.myPlayer)Projectile.netUpdate=true;
            return;
        }
        int interval=Period;
        // Give consecutive minions different downbeats. minionPos may change
        // on dismissal, so a new beat is only armed after a full intake.
        int offset=(Chair*(Id==15?11:7))%interval;
        int tickNow=(tick+offset)%interval;
        if((barTick+1)%interval!=tickNow||barGate!=offset)barWarm=barWake=0;
        barTick=tickNow;barGate=offset;
        barLast=Math.Min(100,barLast+1);attackAge=Math.Min(100,attackAge+1);
        if(barEcho>0)barEcho--;
        var n=PhraseTarget(body,p);
        int id=n?.whoAmI??-1;
        if(id!=barTarget||!ReferenceEquals(tucked,n)||(n?.type??-1)!=tuckedType){
            barWarm=barWake=0;barTarget=id;tucked=n;tuckedType=n?.type??-1;
        }
        if(n==null||tickNow>0&&tickNow<interval-Intake)barWarm=0;
        else if(tickNow!=0)barWarm++;
        if(tickNow==0){
            barWake=barWarm>=Intake&&id>=0?Number:0;
            barWarm=0;
        }
        shrink=EaseInCubic(P(barWarm,0,Intake));
        float release=EaseOutExpo(P(barLast,-1,7))*(1-EaseInOutQuint(P(barLast,3,12)));
        float oscillation=Sin(Hum*(Id==3?.47f:.19f));
        hinge=Id switch{
            3=>.41f+.29f*oscillation-.35f*shrink+.56f*release,
            7=>.6f-.47f*shrink+.23f*release+.11f*oscillation,
            11=>.26f+.38f*shrink+.17f*oscillation-.14f*release,
            15=>.61f-.5f*shrink+.37f*release+.09f*oscillation,
            _=>.33f+.28f*Sin(Hum*.29f)+.41f*release-.21f*shrink
        };
        ref var v=ref Projectile.velocity;
        if(Id==19&&Projectile.ai[2]>0){
            Projectile.ai[2]--;
            v*=.962f;
        }else{
            var delta=Where(n,p)-body;
            float response=Id switch{3=>.23f,7=>.14f,11=>.16f,15=>.21f,_=>.18f};
            v=Vector2.Lerp(v,delta.SafeNormalize(Vector2.Zero)*Min(delta.Length()*.108f,20f),response);
        }
        tilt=Math.Clamp(v.X*.014f,-.36f,.36f)+Arm*.19f*hinge;
        var aim=n==null?new Vector2(p.direction,0):
            (n.Center+n.velocity*(Id==7?8:5)-body).SafeNormalize(new Vector2(-Arm,0));
        aperture=aim;
        nozzle=body+aim*(11+Id*.39f-4*shrink);
        bool ram=Id==19&&tickNow==0&&(tick+offset)%(3*interval)==0&&barWake>0;
        if(ram){
            barWake=0;barLast=barAccent=0;barEcho=19;
            emission=opening=nozzle;exitDir=aim;attackAge=0;
            if(Main.myPlayer==Projectile.owner){v=aim*28;Projectile.ai[2]=12;Projectile.netUpdate=true;}
        }else if(barWake>0&&n!=null){
            int j=Number-barWake,spacing=Id==3?3:Id==11?3:Id==15?2:1;
            if(tickNow==j*spacing){
                // Each individual Spark leaves its moving socket, not the
                // old body centre. Preserve the projectile's own damage profile.
                float turn=(j-(Number-1)*.5f)*(Id==3?.12f:Id==15?.77f:.25f)*Arm;
                var direction=aim.RotatedBy(turn);
                var joint=nozzle+new Vector2(-aim.Y,aim.X)*(Id==7?0:7*Sin(2.12f*j+.76f)*Arm);
                if(!Collision.CanHitLine(body,1,1,joint,1,1))joint=body;
                if(j==0){opening=joint;attackAge=0;}
                emission=joint;barLast=0;barAccent=j;exitDir=direction;barWake--;
                if(Main.myPlayer==Projectile.owner){
                    if(j==0&&Chair==0)SoundEngine.PlaySound(SoundID.Item20 with{Volume=.17f,Pitch=Id*.018f-.17f},joint);
                    float mult=Number==1?1f:Number==2?.85f:.68f;
                    int idx=Projectile.NewProjectile(Projectile.GetSource_FromThis(),joint,direction*(Id==3?11:14),
                        ModContent.ProjectileType<Spark>(),Math.Max(1,(int)(Projectile.damage*mult)),2,p.whoAmI,Id);
                    if((uint)idx<Main.maxProjectiles)Main.projectile[idx].originalDamage=Projectile.originalDamage;
                }
            }
        }
        if(Id==19&&Projectile.ai[2]>0){
            dash??=new Vector2[13];
            int npaths=Math.Min(dashCount,dash.Length-1);
            if(npaths!=0&&Vector2.DistanceSquared(dash[0],body)>86*86)npaths=0;
            if(npaths!=0)Array.Copy(dash,0,dash,1,npaths);
            dash[0]=body;dashCount=npaths+1;
        }else if(barEcho<=0)dashCount=0;
    }
}
