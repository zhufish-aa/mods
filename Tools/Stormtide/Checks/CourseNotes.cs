using System;
using System.Collections.Generic;
using System.Linq;
using Terraria;
using Terraria.ID;
using Aftertides;
using Microsoft.Xna.Framework;
namespace HarbourCheck;

// A reproducible evasion test. Every candidate is a short string of
// directional inputs, e.g. 'r' run right, 'L' fly left, '.' release.
// A rerun always starts at summon, never from a state or a later room.
// No movement write, immunity reset, stat boost, heal or in-fight reload.
// Kept outside the shipping mod. It only runs with STORM_PILOT=2.
public sealed partial class Studio
{
    static string TrialKeys=>Environment.GetEnvironmentVariable("STORM_KEYS")??"";
    int testArena;
    // Prove the air-specific patterns with the gear worn in progression,
    // not the post-Moon loadout. Reject a sequence that simply keeps the
    // harder move from happening. This never feeds steering input.
    static bool HighPass(NPC n,int id,int act,ref bool split)
    {
        int frame=State(n,"Frame");
        if(id==9 && act==1 && !split) {
            foreach(var shot in Terraria.Main.ActiveProjectiles)
                if(shot.ModProjectile is StormRound && shot.ai[2]==-6)split=true;
        }
        if(id==9 && act==2 && !split)return false;
        if(id==9 && act==3 && frame==36)
            return (bool)TypeOf("HighNoon").GetField("aloft",All).GetValue(Fight(n));
        if(id==10 && act==4 && frame==40)
            return (bool)TypeOf("Cloudpass").GetField("skyRain",All).GetValue(Fight(n));
        return true;
    }
    static void HoldKeys(int side,int t,string route,int block,int delay,ref int move,ref bool jump)
    {
        int frame=t-delay;
        if(frame<0||frame>=route.Length*block)return;
        char key=route[frame/block];
        int sub=frame%block;
        bool dash=key is 'q' or 'p' or 'Q' or 'P';
        int axis=key is 'r' or 'R' or 'p' or 'P' or 'd' or 'D' or 'f'?1:
                 key is 'l' or 'L' or 'q' or 'Q' or 'a' or 'A' or 's'?-1:0;
        move=dash && sub is 2 or 3?0:axis*side;
        jump=char.IsUpper(key)||key is 'f' or 's';
        sailor.controlDown=key is 'f' or 's';
        sailor.controlUp=key is 'A' or 'D' or 'U';
    }
    (int frame,bool finished,string log) Sail(int id,int face,int phase,string route,int block,int delay,int gear,Witness witness=null)
    {
        var n=FightAt(id,face,phase);
        bool finite=ReadNum("PROGRESSION",0)>0,split=false;
        if(finite)Check(id is 9 or 10 && sailor.armor[5].type==ItemID.FishronWings &&
            sailor.armor[6].type==ItemID.Tabi,"wrong progression loadout");
        else AirKit(gear,1700);
        var origin=sailor.Bottom;
        int prev=0,wrap=0,mask=0;
        var where=new List<string>();
        int t=0;
        for(;t<Math.Min(1550,route.Length*block+delay);t++) {
            int move=0;bool jump=false;
            HoldKeys(face,t,route,block,delay,ref move,ref jump);
            Keys(move,jump);
            AdvanceCast(true);Bounds();
            witness?.Compare(t,n,marks[^1]);
            int act=State(n,"MoveIndex");
            if(act!=prev) {
                where.Add($"{act}.{t}");
                if(act==1 && mask==30)wrap=t;
                mask|=1<<act;
                prev=act;
            }
            if(hurt.Count>0 || Touched(n) || !n.active || sailor.dead ||
               (finite && !HighPass(n,id,act,ref split)) ||
               (testArena!=0 && !InFlightArena(origin)) ||
               Vector2.Distance(sailor.Center,n.Center)>1620 || !float.IsFinite(n.Center.X+n.Center.Y))
                return (t,false,string.Join(',',where));
            if(wrap>0 && t-wrap>=38) {
                witness?.Finish(t+1);
                return(t,true,string.Join(',',where));
            }
        }
        return (t,false,string.Join(',',where));
    }
    void Navigation()
    {
        testArena=ReadNum("ARENA",0);
        FlightTerrain(testArena);
        int span=ReadNum("BLOCK",34),pause=ReadNum("WHEN",136);
        int gear=ReadNum("KIT",1);
        int attempts=ReadNum("BUDGET",520),face=ReadNum("SIDE",1);
        const string options="LRlrfspqQPADEU.";
        foreach(int id in Actors)foreach(int phase in Phases(id)) {
            string preset=TrialKeys;
            bool playback=ReadNum("REPLAY",0)!=0;
            if(playback) {
                int slip=ReadNum("SLIP",0);
                foreach(int dir in ReadNum("BOTH",0)>0?new[]{face,-face}:new[]{face})
                for(int lag=-slip;lag<=slip;lag++) {
                    var reference=Environment.GetEnvironmentVariable("STORM_MATCH");
                    var audit=lag==0 && dir==face && !string.IsNullOrWhiteSpace(reference)
                        ? new Witness(reference,id):null;
                    var answer=Sail(id,dir,phase,preset,span,pause+lag,gear,audit);
                    Log($"Rerun {id} p{phase} side{dir} {lag} {answer.finished} {answer.frame} moves {answer.log}");
                    if(lag==0)Check(answer.finished,"route changed");
                }
                continue;
            }
            int reserve=Math.Clamp(ReadNum("RESERVE",0),0,6);
            var rng=new Random(34+ReadNum("SEED",0)+id*211+phase*31);
            int best=0,tries=0;
            bool Search(string keys,int depth) {
                if(++tries>attempts)return false;
                var trial=Sail(id,face,phase,keys,span,pause,gear);
                if(reserve>0 && (trial.finished || trial.frame>=keys.Length*span+pause)) {
                    // Extra tolerance is a separate run, never extra
                    // invulnerability. Search for a route that survives
                    // a human starting the whole input record early/late.
                    for(int slip=1;slip<=reserve;slip++) {
                        bool blocked=false;
                        foreach(int lag in new[]{-slip,slip}) {
                            var other=Sail(id,face,phase,keys,span,pause+lag,gear);
                            if(!other.finished && other.frame<keys.Length*span+pause+lag) {
                                trial=(other.frame-lag,false,other.log);blocked=true;break;
                            }
                            if(!other.finished && trial.finished)trial=(other.frame-lag,false,other.log);
                        }
                        if(blocked)break;
                    }
                }
                if(trial.frame>best) {
                    best=trial.frame;
                    Log($"Run {id} p{phase} {strict(trial.finished)} {tries} t{best} keys {keys} moves {trial.log}");
                }
                if(trial.finished) {
                    Log($"Clean {id} p{phase} {gear} {span} {pause} {keys} {trial.frame} moves {trial.log}");
                    return true;
                }
                if(depth>=42 || trial.frame<keys.Length*span+pause)return false;
                var choices=options.OrderBy(c=>rng.Next()).ToArray();
                int now=tries;
                foreach(char c in choices) {
                    if(tries>=attempts)return false;
                    if(Search(keys+c,depth+1))return true;
                    // If the player is boxed in at the following bank,
                    // change an earlier input before trying another release.
                    if(tries-now>55 && depth>=6 && best<(depth+4)*span+pause)break;
                }
                return false;
            }
            static string strict(bool success)=>success?"clear":"probe";
            bool worked=Search(preset,preset.Length);
            Log($"End {id} p{phase} reached {best} tries {tries} clean {worked}");
        }
    }
}
