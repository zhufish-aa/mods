using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    static int[] Phases(int id) => ReadNum("PHASE",-1) is int p && p>=0 ? new[]{p} : id<11?new[]{0,1}:new[]{0,1,2};
    partial void Checks(string mode)
    {
        if(mode=="flight" && ReadNum("PILOT",0)==2) Navigation();
        else if(mode=="flight" && ReadNum("PILOT",0)!=0) Seams();
        else if(mode=="flight") AirRoutes();
        else if(mode=="drill" || mode=="stress") {
            foreach(int id in Actors)
            foreach(int phase in Phases(id))
            foreach(int direction in new[]{1,-1})
            foreach(int style in (mode=="drill"?new[]{0,1,2,3}:new[]{4,5,6,7,8}))
                Pressure(id,phase,direction,style);
        } else Validate(mode);
    }
    partial void Validate(string mode);
    void Pressure(int id,int phase,int face,int style)
    {
        var n=FightAt(id,face,phase);
        if (style>=4 && id<=5) {
            sailor.armor[3]=new Item(ItemID.HermesBoots);
            if(id>=4)sailor.armor[4]=new Item(ItemID.CobaltShield);
        }
        int ticks=ReadNum("LENGTH",840), sample=ReadNum("INTERVAL",0);
        using var field=ReadNum("FIELD",0)>0?new Airspace(root+"/build/airspace",id,phase,face,style):null;
        int peak=0,success=0,charge=0,rest=0,previous=0,last=-1;
        float high=0,far=0,fast=0,range=0;
        var idles=new List<int>(); var count=new Dictionary<int,int>();
        var start=sailor.Center;
        var report=new List<string>();
        for(int t=0;t<ticks;t++) {
            int step=t%146;
            int run=style switch {
                1 or 4=>-face,5=>face,
                3 or 6=>(step<73?1:-1)*face,
                7=>t%193<96?-face:face,
                8=>step<56?face:step<130?-face:0,
                _=>0
            };
            bool jump=style switch{
                2 or 3=>t%65<13,6=>t%81<37,7=>t%117<63,8=>t%99<21,_=>false
            };
            Keys(run,jump);
            if(sailor.statLife<Math.Min(190,sailor.statLifeMax2-1))sailor.statLife=sailor.statLifeMax2;
            int prior=hurt.Count;
            AdvanceCast(true);
            Bounds();
            Check(n.active && !sailor.dead && float.IsFinite(n.Center.X+n.Center.Y),
                $"Run {id} phase {phase} face {face} input {style} at {t} ended prematurely {sailor.statLife}");
            int move=State(n,"MoveIndex"), turn=State(n,"Count");
            if(turn!=last && move!=0) {
                count[move]=1+count.GetValueOrDefault(move);
                last=turn;
            }
            int hostile=0;
            if(t>=73)field?.Start(t);
            foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is StormHazard h) {
                bool armed=h.CanDamage()!=false;
                if(t>=73)field?.Measure(q,h,sailor,armed);
                if(!armed)continue;
                hostile++;
                if(h is StormRound)charge++;
            }
            if(t>=73)field?.Save(move);
            if(t>145) {
                float gap=Vector2.Distance(sailor.Center,n.Center); range=Math.Max(range,gap);
                if(sample>0 && t%sample==0) Log($"Trace {id} {phase} {face} {style} {t} {move} {State(n,"Frame")} {n.Center.X-sailor.Center.X:F0} {n.Center.Y-sailor.Center.Y:F0} {n.velocity.X:F1} {sailor.velocity.X:F1}");
                peak=Math.Max(peak,hostile);
                fast=Math.Max(fast,Math.Abs(sailor.velocity.X));
                far=Math.Max(far,Math.Abs(sailor.Center.X-start.X));
                high=Math.Max(high,start.Y-sailor.Center.Y);
                if (hostile>0) success++; else rest++;
            }
            if(hurt.Count>prior){
                idles.Add(t-previous);
                previous=t;
                report.Add($"{t}/{move}/{hurt[^1][1]}/{hurt[^1][2]}");
            }
        }
        Check(charge>0,"No ordinary shot opportunities");
        Check(count.Count>=2,$"Only one follow-up {style}");
        string choices=string.Join("+",count.Select(p=>p.Key+"x"+p.Value));
        Log($"Run {id} phase {phase} face {face} input {style} defense {sailor.statDefense} vx {fast:F1} y {high:F0} travel {far:F0} dist {range:F0} active {success}/{success+rest} peak {peak} actions {choices} hits {hurt.Count} dmg {hurt.Sum(x=>x[2])} times {string.Join(",",report)}");
    }
}
