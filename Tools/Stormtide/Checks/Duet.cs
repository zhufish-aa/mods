using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;
namespace HarbourCheck;

// Dedicated server AI with two player slots. Compare the first real
// well, lantern, barb or muzzle with an isolated run frame by frame.
// This tests authority and retargeting, not client prediction or latency.
public sealed partial class Studio
{
    void Duet(int id,int p,int side)
    {
        Check(T.netMode==NetmodeID.Server,"need server authority");
        var original=T.player[1];
        var solo=new List<Vector2>();
        try {
            // 0 unchanged. 1 a closer player joins after lock-on.
            // 2 the target disconnects. 3 the other player seals the well.
            for(int setup=0;setup<(id==11?4:3);setup++) {
                var n=FightAt(id,side,p);
                var mate=T.player[1]=new Player{whoAmI=1,active=false,dead=false,name="Spring",gravDir=1};
                var replica=new NPC();
                int start=id switch {11=>9,12=>ReleaseFrame(n)-22,
                    13=>RayValue<int>(n,"CastAt")-24,_=>Chair<int>(n,"ReadAt")};
                int end=id switch {11=>88-p*3-(T.masterMode?4:T.expertMode?2:0),
                    12=>ReleaseFrame(n)+14,13=>RayValue<int>(n,"CastAt")+15,_=>Chair<int>(n,"ShotAt")+1};
                int seen=0;
                bool changed=false,over=false;
                for(int tick=0;tick<576;tick++) {
                    int current=State(n,"Frame");
                    if(State(n,"MoveIndex")==1 && current==start && setup>0) {
                        Check(n.target==0,"unexpected initial target");
                        mate.active=true;
                        mate.Center=n.Center+new Vector2(side*28,13);
                        if(setup==2)sailor.active=false;
                        if(setup==3)mate.Bottom=Pool(n);
                    }
                    if(setup==1 && mate.active)
                        mate.Center=n.Center+new Vector2(side*6,6);
                    Keys(0,false);
                    sailor.statLife=sailor.statLifeMax2;
                    AdvanceCast(sailor.active); Bounds();
                    Check(n.active && n.HasValidTarget,"lost remaining player");
                    int move=State(n,"MoveIndex"),frame=State(n,"Frame");
                    if(move==0)continue;
                    if(move!=1){
                        Check(frame==0 && State(n,"Count")==2,"skipped next windup");
                        if(setup is 1 or 2)Check(n.target==1,"did not acquire second player");
                        SendNpc(n,replica);
                        over=true;
                        break;
                    }
                    if(frame<start)continue;
                    Check(n.target==(setup==2 && frame>start?1:0),"changed target during a move");
                    if(setup==2 && frame>start)changed=true;
                    if(frame>end)continue;
                    var point=id switch {
                        11=>Pool(n),
                        12=>(Vector2)TypeOf("AshBearer").GetProperty("Lantern",All).GetValue(Fight(n)),
                        13=>RayValue<Vector2>(n,"Dart"),_=>Chair<Vector2>(n,"Seam")
                    };
                    if(setup==0)solo.Add(point);
                    else Check(Vector2.Distance(solo[seen],point)<.075f,
                        $"lock moved id {id} p{p} s{side} setup {setup} f{frame} {point} vs {solo[seen]}");
                    seen++;
                    if(frame==start+1||frame==end)SendNpc(n,replica);
                    if(setup==3 && frame==end)Check(Covered(n)==2,"second player's seal ignored");
                }
                Check(over && seen==end-start+1 && (setup!=2||changed),"target exchange incomplete");
                mate.active=false;
            }
            Log($"Duet {id} p{p} side {side} stable for {solo.Count} samples, new target and fresh windup verified");
        } finally { T.player[1]=original; }
    }
}
