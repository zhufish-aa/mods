// Optional armature: no assignment to an entity or identity. All inputs flow back into
// RepertoirePilot.Control and its normal player/item path before the projectile update.
using System;
using System.IO;
using System.Text;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

internal sealed partial class Repertoire
{
    readonly string lane=Environment.GetEnvironmentVariable("AFTERTIDES_CHOIR_LANE")??"";
    readonly StringBuilder phrasing=new();
    int firstR=-1,retap=-1;
    Vector2 orderPoint,orderHand,orderWick;
    int shoreIndex=-1,shoreFrame=-2;
    Vector2 lastShore,shoreAim,shoreSpeed;
    bool guardVisible(Vector2 xy,out NPC guard){
        guard=null;
        float nearest=float.PositiveInfinity;
        foreach(var n in T.ActiveNPCs){
            if(n==target||!n.CanBeChasedBy())continue;
            var gap=n.Center-actor.Center;
            if(!OnScreen(gap)||!Collision.CanHitLine(actor.Center,1,1,n.position,n.width,n.height))continue;
            float value=Vector2.DistanceSquared(xy,gap);
            if(value>=nearest||gap.LengthSquared()>892*892)continue;
            guard=n;nearest=value;
        }
        return guard!=null;
    }
    bool Audition=>summon&&lane.Length>0;
    void ConductIntent(Vector2 xy,bool visible,ref bool left,ref bool right,ref int move,ref bool raise,ref bool down,ref Vector2 aim){
        if(!Audition||mode!=2)return;
        Ensure(lane is "rest" or "turn" or "counter" or "late" or "hold" or "duet" or "solo" or "cross" or "stay" or "bend" or "ebb" or "sail" or "dock" or "gliss" or "ebbway" or "shore" or "carry" or "scoop" or "nacre" or "shell" or "cove" or "mirror" or "oyster" or "wharf" or "potter" or "kiln" or "curl" or "smoke" or "clay" or "slip" or "forge" or "lowpot" or "lowkiln" or "lowcurl" or "lowtap" or "lowslow" or "bankpot" or "bankkiln" or "bankcurl","unknown choir lane");
        bool split=lane is "duet" or "bend";
        bool duet=split||lane=="solo";
        bool visit=lane is "ebb" or "sail";
        bool tide=lane is "shore" or "carry" or "scoop" or "nacre" or "shell" or "cove";
        bool secondStep=lane is "nacre" or "shell" or "cove";
        if(Probe.InGrotto){
            CaveKeys(xy,visible,ref left,ref right,ref move,ref raise,ref aim);
            return;
        }
        bool hearth=lane is "potter" or "kiln" or "curl" or "smoke" or "clay" or "slip" or "forge" or "lowpot" or "lowkiln" or "lowcurl" or "lowtap" or "lowslow" or "bankpot" or "bankkiln" or "bankcurl";
        bool foot=lane is "dock" or "gliss" or "ebbway";
        if(firstR<0){
            if(hearth){
                Ensure(slot==19,"kiln input on another staff");
                // Settle a stride before placing the hearth. The only readings used
                // by this pilot are run time, own travel and the visible opponent.
                if(frame>=254){
                    float speed=actor.velocity.X;
                    move=Math.Abs(speed)>.26f?-Math.Sign(speed):0;
                }
                if(frame>=280){move=0;raise=false;}
                if(right&&frame<311){
                    left=right=false;lastMark=-600;commandTries--;return;
                }
            }
            if(tide&&slot==7&&frame>32&&frame<126){
                move=-1;raise=frame is >=82 and <=89;
            }
            if(foot){
                if(slot==7&&frame>32&&frame<126){move=-1;raise=frame is >=82 and <=85;}
                if(slot==23&&frame>118&&frame<164)raise=frame is >=142 and <144;
            }
            if(visit){
                // Wait to see the next phrase of the same encounter. The cadence is
                // counted in ordinary ticks: no AI reads or forced enemy alignment.
                int moment=slot switch{
                    3=>116,11=>159,19=>291,23=>150,39=>346,43=>240,59=>364,67=>292,
                    _=>throw new InvalidOperationException("no alternate measure")
                };
                if(slot==23&&frame is >=142 and <144)raise=true;
                if(slot==23&&frame>=144)raise=false;
                if(right&&frame<moment){
                    left=right=false;lastMark=-600;commandTries--;return;
                }
            }
            if(lane=="turn"){
                // Come to the bank first: a catch is voluntary and costs the earlier strafe.
                if(slot==7&&frame>45&&frame<126){move=-1;raise=frame is >=82 and <=85;}
                // Tap before the mark and coast back onto the same platform; no floor override.
                if(slot==23&&frame>118&&frame<164)raise=frame is >=142 and <144;
            }
            if(slot==47&&(lane=="cross"||lane=="stay")&&frame>=152){
                if(visible)move=Math.Abs(xy.X)>36?Math.Sign(xy.X):actor.direction;
                if(right&&frame<326&&Math.Abs(xy.X)>42){
                    left=right=false;lastMark=-600;commandTries--;return;
                }
            }
            // R2/R3 duet & solo wait for the same real, chaseable second body.
            // Never spawn a dummy, change allegiance, set an NPC index or edit the boss clock.
            if(duet&&right&&!guardVisible(xy,out _)){
                left=right=false;lastMark=-600;commandTries--;return;
            }
            if(right){
                firstR=frame;orderPoint=target.Center;orderHand=actor.MountedCenter;
                // Only the first frame's publicly visible motion. No target lookup after that
                // for the baseline throw, and no reference to internal lead state.
                var v=target.velocity*16;
                if(v.LengthSquared()>155*155)v=v.SafeNormalize(Vector2.Zero)*155;
                orderWick=orderPoint+v+Vector2.UnitY*Math.Clamp(target.height*.5f-12,0,39);
            }
        }
        if(firstR<0)return;
        int dt=frame-firstR;
        bool turn=lane=="turn",late=lane=="late",other=lane=="counter";
        if(dt>0&&right){right=false;commandTries--;}
        if(dt<95){
            int sign=orderPoint.X>actor.Center.X?1:-1;
            var from=orderPoint-actor.Center;
            // Hold the ordinary summoning button inactive until the gesture's decision is over.
            left=false;
            if(hearth){
                // The far trial lays a hearth below the near edge of the platform.
                // The near trial plants it above the platform but short of the
                // approach so a runner can carry the flame across to the opponent.
                bool near=lane is "forge" or "slip";
                bool low=lane.StartsWith("low",StringComparison.Ordinal);
                bool bank=lane.StartsWith("bank",StringComparison.Ordinal);
                // Two ledges at ordinary tile distances. Both are within reach.
                // Offset from the player's hand, never the measured NPC or its AI.
                var mouth=low?new Vector2(-128,146):bank?new Vector2(-267,16):
                          near?new Vector2(-14,-46):new Vector2(-130,101);
                if(dt is >0 and <=14)
                    aim=orderHand-actor.Center+mouth;
                if(dt<45){
                    raise=false;
                    float drift=orderHand.X-actor.MountedCenter.X;
                    if((lane is "curl" or "smoke" or "lowcurl" or "bankcurl" or "lowslow")&&shoreFrame<0&&drift>=9)shoreFrame=dt;
                    move=lane switch{
                        "potter" or "slip" or "lowpot" or "bankpot"=>0,
                        "kiln" or "forge" or "lowkiln" or "bankkiln"=>-1,
                        "clay"=>dt<=4?-1:1, "lowtap"=>dt<=2?-1:1,
                        "curl" or "lowcurl" or "bankcurl"=>shoreFrame<0?-1:1,
                        "lowslow"=>shoreFrame<0||dt<shoreFrame+1?-1:1,
                        _=>shoreFrame<0||dt<shoreFrame+5?-1:1
                    };
                }
                return;
            }
            if(tide){
                bool carry=lane is "carry" or "shell",scoop=lane is "scoop" or "cove";
                switch(slot){
                    case 7:
                        if(dt<36){move=carry?1:scoop?0:-1;raise=secondStep&&dt is >=11 and <=19;}
                        break;
                    case 19:
                        // Aim in the path of the incoming antlers, not at a future position.
                        if(dt is >0 and <=14)aim=orderHand-actor.Center+new Vector2(-190,174);
                        if(dt<45){move=carry?-1:scoop?dt<(secondStep?4:5)?1:-1:0;raise=false;}
                        break;
                    default: throw new InvalidOperationException("no ferry test");
                }
                return;
            }
            if(foot){
                bool gliss=lane=="gliss",away=lane=="ebbway";
                switch(slot){
                    case 3:
                        if(dt<38)raise=gliss?dt is >=18 and <22:away?dt is >=34 and <37:true;
                        break;
                    case 7:
                        if(dt<36){move=gliss?1:away?0:-1;raise=false;}
                        break;
                    case 19:
                        if(dt is >0 and <=14)aim=orderHand-actor.Center+new Vector2(-164,184);
                        if(dt<45){move=gliss?1:away?dt<7?1:-1:0;raise=false;}
                        break;
                    case 23:
                        if(dt<27){move=dt<21||!gliss&&!away?1:dt<23?-1:away?1:0;raise=false;}
                        break;
                    case 27:
                        if(dt<56)move=dt==25?(gliss?1:away?0:-1):0;
                        break;
                    case 51:
                        if(dt<48){move=0;raise=dt>=2&&(away||gliss&&dt<4);}
                        break;
                    default: throw new InvalidOperationException("no shore footwork");
                }
                return;
            }
            if(visit){
                var lift=lane=="sail";
                // Ebb keeps position and cursor. Sail follows a chosen direction; it
                // is allowed to read only the initial visible position, never a future foe.
                switch(slot){
                    case 3:
                        if(dt<38)raise=secondStep&&dt is >=18 and <22;
                        break;
                    case 11:
                        if(dt>0&&dt<21)aim=from+(lift?new Vector2(-220,0):Vector2.Zero);
                        break;
                    case 19:
                        if(dt is >0 and <=14)aim=orderHand-actor.Center+new Vector2(106,114);
                        if(dt<46){move=lift?-1:0;raise=false;}
                        break;
                    case 23:
                        if(dt<27){move=lift&&dt>=21?-1:1;raise=false;}
                        break;
                    case 39:
                        if(dt<34)move=lift?1:0;
                        break;
                    case 43:
                        if(dt>0&&dt<26)aim=from+(lift?new Vector2(-201,-110):Vector2.Zero);
                        break;
                    case 59:
                        if(dt>0&&dt<38)aim=from+(lift?new Vector2(450,28):Vector2.Zero);
                        break;
                    case 67:
                        if(dt<35){move=lift?1:0;raise=secondStep&&dt<24;}
                        break;
                }
                return;
            }
            switch(slot){
                case 3:
                    if(dt<38)raise=lane=="hold"||turn&&dt is >=18 and <25||
                        late&&dt>=34||other&&dt is >=3 and <=9;
                    break;
                case 7:
                    if(dt<35)move=turn?-1:other?-sign:0;
                    break;
                case 11:
                case 43:
                case 59:
                case 71:
                    // Compare the original point with intentional lateral/floor/vertical shifts.
                    if(dt>0&&dt<41){
                        var lean=slot switch{
                            11=>new Vector2(0,-201),
                            43=>new Vector2(-133,122),
                            59=>new Vector2(-230,-199),
                            _=>new Vector2(-151,103)
                        };
                        aim=from+(turn?lean:other?new Vector2(251,slot==59?182:0):Vector2.Zero);
                    }
                    break;
                case 15:
                case 31:
                case 75:
                    // Counter deliberately marks open sky. Turn marks another eligible actor
                    // only when visible; no alternative actor => same-foe negative control.
                    // Wait until the two bodies are more likely to have separated before retargeting the pod.
                    if(slot==31&&duet&&dt<38)break;
                    if(slot==75&&split&&dt>=19&&retap<0&&guardVisible(xy,out var passing)){
                        // Sample the on-screen displacement once. The deliberate bend uses
                        // nothing about the guard after that click (including its heading).
                        shoreSpeed=shoreIndex==passing.whoAmI&&shoreFrame==frame-1?
                            passing.Center-lastShore:passing.velocity;
                        shoreIndex=passing.whoAmI;shoreFrame=frame;lastShore=passing.Center;
                    }
                    if((turn||other||late||duet)&&dt>=(late?46:32)&&dt<58&&(visible||split)&&readyTick&&
                        actor.releaseUseItem&&retap<0){
                        aim=xy;int who=-1;
                        if(split){
                            if(!guardVisible(xy,out var guard))break;
                            who=guard.whoAmI;aim=guard.Center-actor.Center;
                        }else if(turn){
                            float best=float.MaxValue;
                            foreach(var n in T.ActiveNPCs){
                                if(n==target||!n.CanBeChasedBy()||!OnScreen(n.Center-actor.Center)||
                                    !Collision.CanHitLine(actor.Center,1,1,n.position,n.width,n.height))continue;
                                float d=Vector2.DistanceSquared(target.Center,n.Center);
                                if(d>560*560||d>best)continue;
                                best=d;who=n.whoAmI;aim=n.Center-actor.Center;
                            }
                        }
                        if(other)aim=new Vector2(-sign*(T.screenWidth/2-27),-T.screenHeight/2+29);
                        if(slot==75&&split){
                            shoreAim=aim+actor.Center;
                            if(shoreSpeed.LengthSquared()>100)shoreSpeed=shoreSpeed.SafeNormalize(Vector2.Zero)*10;
                        }
                        right=true;retap=frame;commandTries++;
                        phrasing.AppendLine($"T\t{frame}\t{who}\t{Bit(other)}");
                    }
                    if(slot==75&&split&&retap>=0&&frame>retap&&dt<=47)
                        aim=shoreAim-actor.Center+(lane=="bend"?shoreSpeed*22:Vector2.Zero);
                    break;
                case 19:
                    if(dt is >0 and <=14&&(turn||other))
                        aim=orderHand-actor.Center+new Vector2(-164,184);
                    // Reverse after gathering speed; the old input fought deceleration in
                    // the air and barely moved the rider (less than half a tile).
                    if(dt<46){move=turn?1:other?dt<7?1:-1:0;raise=false;}
                    break;
                case 51:
                    if(dt<46){move=other?dt<14?1:-1:0;raise=turn&&dt is >=2 and <=3;}
                    break;
                case 23:
                    if(dt<27){raise=other;move=turn?1:other?-1:0;}
                    break;
                case 27:
                case 35:
                    if(dt<36)move=turn?-1:other?1:0;
                    break;
                case 47:
                    if(dt<36)move=lane is "cross" or "stay"?(orderPoint.X>orderHand.X?1:-1):turn?1:other?-1:0;
                    if(dt is >=34 and <=43){
                        if(lane=="cross"&&visible)aim=xy;
                        else if(lane=="stay")aim=orderWick-actor.Center;
                    }
                    break;
                case 55:
                    if(dt<54)move=turn?(dt<17?-1:dt<35?1:0):other?(dt<17?1:dt<35?0:-1):0;
                    break;
                case 63:
                    // Same bridge as 15V. Move the cursor, not the player's feet.
                    if(dt>0&&dt<45)aim=from+new Vector2(0,dt<=(turn?23:other?41:-1)?103:0);
                    break;
                case 67:
                    if(dt<35){raise=turn;move=other?-sign:0;}
                    break;
                case 39:
                    if(dt<34)move=turn?1:other?-1:late&&dt>23?1:0;
                    break;
                case 79:
                    // Same lock (or a native cancellation if the original enemy has left).
                    // Do not fake a valid cancellation by assigning an NPC index.
                    if((turn||other||late||duet)&&dt>=(turn||duet?33:other?47:54)&&dt<60&&
                        visible&&readyTick&&actor.releaseUseItem&&retap<0){
                        aim=xy;int asked=-1;
                        if(lane=="duet"){
                            if(!guardVisible(xy,out var rival))break;
                            asked=rival.whoAmI;aim=rival.Center-actor.Center;
                        }
                        right=true;retap=frame;commandTries++;
                        phrasing.AppendLine($"T\t{frame}\t{asked}\t0");
                    }
                    break;
            }
        }
    }
    readonly record struct Signal(int Beat,int Branch,int Note,int Cue,int Serial,int Mark,Vector2 From,Vector2 To,float Width);
    static Signal Song(Projectile p)=>p.ModProjectile switch {
        WakeFriend f=>new(f.ConductBeat,f.ConductRoute,f.ConductNote,f.ConductSignal,f.ConductSerial,
            f.ConductMark,f.ConductFrom,f.ConductTo,f.ConductWidth),
        Chorus g=>new(g.ConductBeat,g.ConductRoute,g.ConductNote,g.ConductSignal,g.ConductSerial,
            g.ConductMark,g.ConductFrom,g.ConductTo,g.ConductWidth),
        _=>default
    };
    void ConductHit(Projectile p,NPC n,int amount){
        if(!Audition||frame<0||p.owner!=actor.whoAmI||!Know(p,out var b)||amount<=0)return;
        var s=Song(p);
        ObserveOther(p,n,b,s,amount);
        if(s.Beat>0)phrasing.AppendLine($"H\t{frame}\t{b.BirthID}\t{p.identity}\t{s.Serial}\t{s.Beat}\t{s.Branch}\t{s.Note}\t{n.whoAmI}\t{n.type}\t{Bit(n==target)}\t{amount}");
    }
    void ConductFrame(){
        if(!Audition)return;
        int total=0,awake=0;
        ObserveCave();
        foreach(var p in T.ActiveProjectiles){
            if(p.owner!=actor.whoAmI||!p.minion||!SameSlot(p)||!Know(p,out var b))continue;
            total++;var s=Song(p);
            ObserveCompanion(p,b,s);
            if(s.Beat<=0)continue;
            awake++;
            if(Probe.InGrotto)CastOnWall(p,s);
            // Observation after one player's ordinary update, not authorization to infer a hit.
            // X columns: frame, physical identity, beat, NPC id/type, position, extents,
            // swept overlap, sight from mover and hand, immunity, ordinary flags, vertical speed.
            // Never bypass damage, immunity, collision, target choice or local timing.
            if((Probe.InGrotto||slot is 7 or 15 or 19 or 23 or 31 or 35 or 47 or 75 or 79 || lane is "ebb" or "sail" or "dock" or "gliss" or "ebbway" or "shore" or "carry" or "scoop") && target is {active:true}){
                void Observe(NPC item){
                var pos=item.position;var ix=item.whoAmI;
                bool near=p.ModProjectile.Colliding(p.Hitbox,item.Hitbox)==true;
                bool seen=Collision.CanHitLine(p.Center,1,1,pos,item.width,item.height);
                bool sight=Collision.CanHitLine(actor.Center,1,1,pos,item.width,item.height);
                phrasing.AppendLine($"X\t{frame}\t{p.identity}\t{s.Beat}\t{ix}\t{item.type}\t{D(item.Center.X-start.X)}\t{D(item.Center.Y-start.Y)}\t{item.width}\t{item.height}\t{Bit(near)}\t{Bit(seen)}\t{Bit(sight)}\t{p.localNPCImmunity[ix]}\t{item.immune[actor.whoAmI]}\t{Bit(p.ownerHitCheck)}\t{Bit(p.friendly)}\t{Bit(item.dontTakeDamage)}\t{D(actor.velocity.Y)}");
                }
                Observe(target);
                if((uint)s.Mark<T.maxNPCs&&s.Mark!=target.whoAmI&&T.npc[s.Mark].active)Observe(T.npc[s.Mark]);
                int chosen=actor.MinionAttackTargetNPC;
                if(slot==31&&(uint)chosen<T.maxNPCs&&chosen!=s.Mark&&chosen!=target.whoAmI&&T.npc[chosen].active)
                    Observe(T.npc[chosen]);
            }
            phrasing.AppendLine($"C\t{frame}\t{b.BirthID}\t{p.identity}\t{s.Serial}\t{s.Beat}\t{s.Branch}\t{s.Note}\t{s.Cue}\t{s.Mark}\t{D(p.Center.X-start.X)}\t{D(p.Center.Y-start.Y)}\t{D(s.From.X-start.X)}\t{D(s.From.Y-start.Y)}\t{D(s.To.X-start.X)}\t{D(s.To.Y-start.Y)}\t{D(s.Width)}\t{Bit(actor.controlJump)}\t{D(actor.MountedCenter.X-start.X)}\t{D(actor.MountedCenter.Y-start.Y)}");
        }
        if(awake>0||request||previousRight||actor.altFunctionUse==2)
            phrasing.AppendLine($"A\t{frame}\t{total}\t{awake}\t{Bit(request)}\t{Bit(Locked)}\t{actor.altFunctionUse}\t{actor.itemAnimation}\t{actor.MinionAttackTargetNPC}\t{target.whoAmI}");
    }
    void ConductWrite(string dir){
        if(!Audition)return;
        SealScore(dir);
        SaveCave(dir);
        using var stream=new FileStream(Path.Combine(dir,"choir-"+stamp+".tsv"),FileMode.CreateNew,FileAccess.Write,FileShare.None);
        using var output=new StreamWriter(stream,new UTF8Encoding(false));
        output.WriteLine($"S\t{stamp}\t{key}\t{slot}\t{mode}\t{lane}\t{firstR}\t{retap}\t{typeof(TideLord).Module.ModuleVersionId}\t{typeof(Repertoire).Module.ModuleVersionId}");
        output.Write(phrasing.ToString());
        output.WriteLine($"Z\t{stamp}\t{input.Count}\t{commandTries}\t{confirmedLocks}");
    }
}
