using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides;
namespace HarbourCheck;

// Replay human-sized inputs under Terraria's actual movement controller.
// One take starts before the boss enters. No hit or velocity state is ever
// restored between moves. A successful section must be collision-free,
// including if the previous move left the player in a hurt cooldown.
public sealed partial class Studio
{
    static int Kit(int pattern)=> (pattern%6) switch {0=>1,1=>2,2=>3,3=>4,4=>5,_=>6};
    static void Practice(int face,int t,int pattern,int offset,int y,ref int walk,ref bool jump)
    {
        int phase=pattern/6;
        int kit=Kit(pattern);
        int duration=47+((phase*17+kit*23)%106);
        int period=81+((phase*29+11*kit)%96);
        int k=t+offset;
        int step=k%duration;
        int dir=face*((k/duration)%2==0?1:-1);
        int up=(k+phase*19+kit*7)%period;
        bool climb=up<period*(.38f+.04f*(phase%5));
        walk=dir;
        if((phase%4==2 || kit==5) && step is 2 or 3)walk=0;
        float level=y-sailor.Bottom.Y;
        if(kit==4) {
            sailor.controlUp=climb && level<620;
            sailor.controlDown=!climb && level>87;
            jump=t<24 || sailor.controlUp;
        } else {
            bool hovering=kit==3 || phase%4==1;
            sailor.controlUp=kit is 1 or 6 && climb && phase%2==0;
            sailor.controlDown=hovering && up>=period/2 && up<period*.67f && level>90;
            jump=climb && level<660 || sailor.controlDown;
        }
    }
    bool Touched(NPC n)
    {
        int slot=0;
        if(n.ModNPC.CanHitPlayer(sailor,ref slot))return true;
        foreach(var q in Terraria.Main.ActiveProjectiles)
            if(q.ModProjectile is StormHazard h && h.CanDamage()!=false &&
               h.Colliding(q.Hitbox,sailor.Hitbox)==true)return true;
        return false;
    }
    void Seams()
    {
        int start=ReadNum("START",0);
        int stop=ReadNum("STOP",95);
        int direction=ReadNum("SIDE",1);
        foreach(int serial in Actors)foreach(int phase in Phases(serial)) {
            for (int k=start;k<=stop;k++) {
                int kind=k%66;
                int offset=(131*k+53*(k/66))%181;
                var n=FightAt(serial,direction,phase);
                int origin=(int)sailor.Bottom.Y;
                AirKit(Kit(kind),1620);
                int previous=0,began=0,contacts=0,open=-1;
                var series=new List<string>();
                int frame=0;
                for(;frame<1460;frame++) {
                    int walk=0;bool jump=false;
                    Practice(direction,frame,kind,offset,origin,ref walk,ref jump);
                    Keys(walk,jump);
                    if(sailor.statLife<208)sailor.statLife=sailor.statLifeMax2;
                    int old=hurt.Count;
                    AdvanceCast(true);Bounds();
                    Check(n.active && !sailor.dead,"lost pilot");
                    int act=State(n,"MoveIndex");
                    if(act!=previous) {
                        if(previous!=0)series.Add($"{previous}.{began}.{frame-began}.{contacts}");
                        previous=act;began=frame;contacts=0;
                        if(act==1 && series.Count>0)open=frame;
                    }
                    if(hurt.Count!=old || Touched(n))contacts++;
                    if(open>=0 && frame-open>=36)break;
                }
                Check(open>0 && series.Count>=4,"pattern cycle incomplete");
                Log($"Pilot {serial} p{phase} s{direction} {kind} {offset} touches {contacts} hits {hurt.Count} at {frame} moves {string.Join(',',series)}");
            }
        }
    }
}
