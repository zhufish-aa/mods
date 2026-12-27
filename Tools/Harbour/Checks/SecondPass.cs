using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;

public sealed partial class Studio
{
    // Keep the same actors through both exchanges. The camera starts
    // shortly before the second opening attack. Nothing is repositioned
    // and immunity, life, projectiles and the NPC clock carry across.
    static int Opponent(int clip) => clip switch {28 or 29=>14,30=>13,31=>15,32=>17,_=>throw new ArgumentException()};
    static int LeadIn(int id) => id switch {14=>54,13=>42,15=>40,_=>21};
    static int ResponseLength(int clip) => clip switch {28=>385,29=>362,30=>456,31=>334,_=>383};
    static bool Rising(int clip) => clip is 29 or 30 or 32;

    NPC StartPass(int id)
    {
        marks.Clear();hurt.Clear();
        var n=Duel(id,true);
        PrepareTarget();
        var opening=Controls(id);
        int end=id is 14 or 17?4:3,tick=0;
        while(n.ai[0]<end && tick<640) {
            opening.Input(tick++);
            AdvanceCast(true);Bounds();
        }
        Check(n.active && tick<640,"opening incomplete "+id);
        return n;
    }

    static int SwitchAt(int key) => key switch {28=>144,29=>205,30=>291,31=>129,_=>96};
    static (Route early,Route late) CounterRoute(int key) => key switch {
        28=>(new(74,134,121,73,12),new(55,180,161,14,10)),
        29=>(new(79,166,49,43,27),new(70,136,33,18,21)),
        30=>(new(58,140,11,1,18),new(58,140,11,1,18)),
        31=>(new(96,186,55,73,13),new(96,186,55,73,13)),
        32=>(new(72,196,30,45,30),new(88,114,70,57,21)),
        _=>throw new ArgumentException()
    };
    void Responses(bool film)
    {
        T.autoSave=false;
        if(film)SetPier();else Flat();
        onFoot=true;
        bool valid=true;
        for(int key=28;key<=32;key++) {
            if(!Take("w"+key))continue;
            int id=Opponent(key);
            if(id==17)NaturalPool();
            int setting=id==14?2:id==17?0:1;
            int first=id is 14 or 17?4:3;
            var n=StartPass(id);
            var (early,late)=CounterRoute(key);
            int lead=LeadIn(id),total=ResponseLength(key);
            for(int t=0;t<lead;t++){
                Steer(key,early,late,t);
                AdvanceCast(true);Bounds();
            }
            int course=0,air=0,bolts=0,water=0,start=sailor.statLife;
            var samples=new List<int>();
            if(key==31)T.screenPosition-=Vector2.UnitX*79;
            Check(!sailor.immune,"opening immunity carried to w"+key);
            marks.Clear();hurt.Clear();
            void RunFrame(int tick)
            {
                Steer(key,early,late,tick+lead);
                AdvanceCast(true);
                Check(n.active && !sailor.dead,"despawn at "+tick);
                if(sailor.wet)water++;
                if((int)n.ai[0]==first+1 && course==0)course=ReadCourse(n);
                foreach(var q in T.ActiveProjectiles) {
                    if(q.ModProjectile is not StrikeLane || q.ai[2]!=1)continue;
                    string tag=typeof(StrikeLane).GetProperty("Kind",All).GetValue(q.ModProjectile).ToString();
                    if(tag=="AirMine")air++;
                    if(tag=="Sounder")bolts++;
                }
                if(tick%24==0)samples.Add((int)(n.Center.X-T.screenPosition.X));
                if(!film)Bounds();
                else if(id==17)View(tick,0,()=>Room(pool.Value,false,tick),false);
                else View(tick,setting,()=>{DrawPier(setting);Avatar();DrawActors(tick);});
            }
            if(film)Clip("w"+key,total,RunFrame,true);
            else for(int t=0;t<total;t++)RunFrame(t);
            Log($"Exchange w{key} c={course} beats={n.ai[0]} sky={air} bells={bolts} wet={water} life {start}→{sailor.statLife} x {string.Join(",",samples)}");
            valid&=course==(Rising(key)?2:1) && n.ai[0]>=first*2;
            valid&=(id!=13 || air>=5) && (id!=15 || bolts==5);
            valid&=key==32 ? water>315 : start==500 && sailor.statLife==500;
            marks.Clear();hurt.Clear();ClearActors();
        }
        onFoot=false;
        Check(valid,"second pass coverage");
        if(Take("w33") || Take("w34"))Skirmish(film);
    }
    static void Steer(int key,Route early, Route late,int tick)
    {
        // Short sidesteps before committing to a run, or continuous jumps
        // across the field from the start. Keep every decision open-loop.
        // In the flooded channel add a fin stroke as the eel breaches.
        if(key==32 && tick>=96 && tick<191) {
            new Route(100,118,65,90,18).Input(tick);
            return;
        }
        if(tick>=SwitchAt(key)){late.Input(tick);return;}
        var route=early;
        if(!Rising(key)) {
            var small=new Route(route.Step,104,route.Phase%104,route.Start,route.Span%10+1);
            small.Input(tick);
        } else route.Input(tick);
    }
}
