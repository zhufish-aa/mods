using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using static System.MathF;
using static Aftertides.VFXEasing;

namespace Aftertides;

// A conducting gesture borrows ONE existing minion's ordinary attack time. This is not an
// extra projectile, buff, item use, target override, synthetic hit or player movement hook.
// The lowest surviving identity is elected only when a new native staff gesture occurs.
internal sealed partial class Lead
{
    internal int Age {get; private set;}
    internal int Route {get; private set;}
    internal int Note {get; private set;}
    internal bool Claimed=>Age>0;
    internal bool Hot=>Note>0;
    internal float Breadth {get; private set;}
    internal Vector2 From {get; private set;}
    internal Vector2 To {get; private set;}
    internal int Cue=>signal;
    internal int Target=>mark;
    internal int Serial=>serial;
    internal static bool Plays(int s)=>s is not (7 or 27 or 39 or 15 or 31 or 47 or 55 or 63 or 67 or 79)&&(uint)s<80&&(s&3)==3;
    internal static int Staff(Item item)=>item?.ModItem switch{
        WakeArt a when (a.Slot&3)==3=>a.Slot,
        Gift g when g.Index is 3 or 7 or 11 or 15 or 19 =>g.Index*4+3,
        _=>-1
    };

    int slot,serial,mark,signal,side,duration,lastAlt;
    bool jumped,pressed,local;
    Vector2 berth,here,origin,aim,pick,drift,stand,lastBody;
    Vector2 tip,spur,root;
    Vector2[] marks;
    int marksUsed,feature,kind;
    bool crouch,grounded,departed;
    int heading;
    float sole;
    Projectile q;
    Player captain;
    // The trail and hit flash belong to this particular entity and are never network authority.
    readonly Vector2[] wake=new Vector2[25];
    int trail,dryAge,impactAge=100;
    Vector2 strike,impactDir;
    int sounderPhrase;
    bool critical;
    static readonly Vector2 Y=Vector2.UnitY;
    Vector2 X=>Vector2.UnitX*side;
    static float U(int value,int lo,int hi)=>Unit((value-lo)/(float)(hi-lo));
    static float S(float t){t=Unit(t);return t*t*(3-2*t);}
    static float Glide(float t)=>.37f*Unit(t)+.63f*S(t);
    static Vector2 Mix(Vector2 a,Vector2 b,float t)=>Vector2.Lerp(a,b,Unit(t));
    static Vector2 Bound(Vector2 d,float r)=>d.LengthSquared()>r*r?d.SafeNormalize(Vector2.Zero)*r:d;
    static Vector2 Normal(Vector2 d)=>new(-d.Y,d.X);
    static int SignOr(float v,int fallback)=>v>.001f?1:v<-.001f?-1:fallback;
    static bool Finite(Vector2 pt)=>float.IsFinite(pt.X)&&float.IsFinite(pt.Y);
    static bool Near(Vector2 a,Vector2 b,float r)=>Finite(a)&&Finite(b)&&Vector2.DistanceSquared(a,b)<=r*r;
    static bool Available(NPC t,Player p)=>t!=null&&t.CanBeChasedBy()&&Near(p.Center,t.Center,905)
        &&Collision.CanHitLine(p.Center,1,1,t.position,t.width,t.height);
    NPC Choice(bool allowRepeat){
        if(captain.HasMinionAttackTargetNPC&&(uint)captain.MinionAttackTargetNPC<Main.maxNPCs){
            var t=Main.npc[captain.MinionAttackTargetNPC];
            if(Available(t,captain))return t;
        }
        // Some controller layouts deselect an already marked NPC on the second tap. Only an
        // actual tap on THIS NPC counts; an empty cursor remains a vanilla cancellation.
        if(allowRepeat&&(uint)mark<Main.maxNPCs){
            var t=Main.npc[mark];
            if(Available(t,captain)&&t.Hitbox.Contains(Main.MouseWorld.ToPoint()))return t;
        }
        return null;
    }
    bool First(){
        foreach(var other in Main.ActiveProjectiles){
            if(other.whoAmI==q.whoAmI||other.owner!=q.owner||other.type!=q.type||other.ai[0]!=q.ai[0])continue;
            if(other.identity<q.identity||other.identity==q.identity&&other.whoAmI<q.whoAmI)return false;
            if(other.ModProjectile is WakeFriend {ConductBeat:>0} or Chorus {ConductBeat:>0})return false;
        }
        return true;
    }
    void Send(){if(local)q.netUpdate=true;}
    void Decide(int route,int moment,Vector2 point){
        Route=route;signal=moment;pick=point;Send();
    }
    void Begin(NPC enemy){
        Age=0;serial=(serial+1)&65535;
        mark=enemy.whoAmI;
        stand=captain.MountedCenter;origin=q.Center;aim=enemy.Center;drift=Bound(enemy.velocity,17);
        side=SignOr(aim.X-stand.X,captain.direction<0?-1:1);
        sole=Min(39,Max(0,enemy.height*.5f-12));
        Route=signal=Note=trail=lastTint=0;impactAge=100;
        pick=aim;here=From=To=berth=origin;
        duration=Length(slot);kind=enemy.type;
        ResetGesture();
        if(glimpsed!=null)Array.Clear(glimpsed);
        q.localNPCHitCooldown=-1;
        if(q.ModProjectile is Chorus)q.ai[2]=0;
        jumped=captain.controlJump;
        Send();
    }
    void End(){
        Note=Age=trail=signal=Route=0;
        q.velocity=Bound(q.velocity,.8f);
        if(q.ModProjectile is Chorus)q.localNPCHitCooldown=12;
        else q.ai[2]=0; // ordinary attack restarts with its real wind-up and no ghost stroke
        Array.Clear(q.localNPCImmunity);
        Send();
    }
    internal bool Step(Projectile projectile,Player p,int s){
        q=projectile;captain=p;slot=s;local=q.owner==Main.myPlayer;
        bool gesture=false;
        if(local){
            int alt=p.altFunctionUse==2&&Staff(p.HeldItem)==slot?p.itemAnimation:0;
            gesture=alt>0&&alt>lastAlt;
            lastAlt=alt;
        }
        if(!Claimed){
            if(!gesture||!First()||Choice(false) is not NPC t)return false;
            Begin(t);
        }else if(Age>=duration||!Near(p.Center,aim,1530)||!Near(p.Center,q.Center,1640)){
            End();return false;
        }
        ++Age;
        if(q.ModProjectile is Chorus)q.ai[1]=(q.ai[1]+1)%216000;
        else q.ai[2]=(q.ai[2]+1)%216000;
        pressed=local&&p.controlJump&&!jumped;
        jumped=p.controlJump;
        int old=Note;Note=0;impactAge++;
        lastBody=q.Center;
        From=To=here=lastBody;
        switch(slot){
            case 3:Porter();break;
            case 7:Reed();break;
            case 11:Kite();break;
            case 15:Moth(gesture);break;
            case 19:Kiln();break;
            case 23:Jack();break;
            case 27:Gear();break;
            case 31:Pod(gesture);break;
            case 35:Sun();break;
            case 39:Whale();break;
            case 43:Lens();break;
            case 47:Shrine();break;
            case 51:Print();break;
            case 55:Pipe();break;
            case 59:Quill();break;
            case 63:Lotus();break;
            case 67:Tern();break;
            case 71:Beacon();break;
            case 75:Twin(gesture);break;
            case 79:Heart(gesture);break;
            default:End();return false;
        }
        if(!Near(captain.Center,here,1660)||!Near(here,lastBody,510)||Hot&&(!Near(From,here,875)||!Near(To,here,875))){
            End();return false;
        }
        GlanceBack();
        q.velocity=here-lastBody;
        q.Center=here;
        if(Hot){
            dryAge=0;
            if(Note!=old){
                // One contact per real note; never clear during an ongoing sweep.
                Array.Clear(q.localNPCImmunity);
                trail=0;
                Push(From);
            }
            Push(To);
        }else if(trail>1&&++dryAge>=8)trail=0;
        return true;
    }
    void Push(Vector2 v){
        if(trail>0){
            float d=Vector2.DistanceSquared(wake[0],v);
            if(d<.025f)return;
            if(d>181*181)trail=0;
        }
        int end=Math.Min(wake.Length-1,trail);
        Array.Copy(wake,0,wake,1,end);
        wake[0]=v;trail=end+1;
    }
    void MoveHit(Vector2 p,int note,float width){
        here=To=p;Note=note;Breadth=width;
    }
    internal static bool Lip(Vector2 v,float diameter,Vector2 low,Vector2 high)
        =>diameter>0&&Vector2.DistanceSquared(v,Vector2.Clamp(v,low,high))<=.25f*diameter*diameter;
    internal bool Touch(Rectangle box){
        if(!Hot)return false;
        var pos=new Vector2(box.X,box.Y);
        float along=0;
        // A swept thread has round tips, even in a very large target.  A
        // line-boundary intersection alone can be false with both tips inside.
        // Test at half-width, never extend the sweep or cross an obstruction.
        bool intersects=Lip(From,Breadth,pos,pos+box.Size())||
            Lip(To,Breadth,pos,pos+box.Size())||
            (Vector2.DistanceSquared(From,To)>.025f&&Collision.CheckAABBvLineCollision(pos,box.Size(),From,To,Breadth,ref along));
        return intersects&&Collision.CanHitLine(here,1,1,pos,box.Width,box.Height)
            &&Collision.CanHitLine(captain.Center,1,1,pos,box.Width,box.Height);
    }
    internal void Impact(NPC n,NPC.HitInfo hit){
        var line=To-From;
        var site=From+line*Unit(Vector2.Dot(n.Center-From,line)/Max(.01f,line.LengthSquared()));
        strike=Vector2.Clamp(site,n.position,n.position+n.Size);
        impactDir=line.SafeNormalize(X);
        if(slot==27)sounderPhrase=Note==1?1:Route==1?2:3;
        critical=hit.Crit;impactAge=0;
        if(local&&slot==31&&Note==1&&feature==0&&n.active){
            feature=1;mark=n.whoAmI;kind=n.type;spur=n.Center;Send();
        }
    }
    internal float Weight=>slot switch{
        11=>1.44f,
        15=>1.14f,
        19=>1.03f,
        31=>Note==1?.86f:feature!=0?2.25f:1.3f,
        43=>1.23f,
        47=>1.03f,
        51=>Note==2&&Route==1?1.53f:1.03f,
        55=>.93f,
        59=>Note==2&&Route==1?1.41f:1.07f,
        63=>1.71f,
        67=>1.26f,
        71=>1.34f,
        75=>Note==2&&Route==1?1.36f:1.03f,
        79=>Note==1?2.1f:Route==1?2.15f:2.6f, // manual dash costs about 2 volleys; verify by contact, not estimates
        _=>1
    };
}
