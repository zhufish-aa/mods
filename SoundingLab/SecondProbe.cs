using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Aftertides;
using T = Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe
{
    // Synthetic historical worlds, tested via the actual persistence and server summon path.
    void DetourChecks()
    {
        var v=ModContent.GetInstance<Voyage>();
        var c=ModContent.GetInstance<Crossing>();
        var p=ModContent.GetInstance<IsletPost>();
        var v0=new TagCompound();v.SaveWorldData(v0);
        var c0=new TagCompound();c.SaveWorldData(c0);
        var p0=new TagCompound();p.SaveWorldData(p0);
        bool planter=NPC.downedPlantBoss,mech=NPC.downedMechBossAny;
        var led=(Array)book.GetField("Data",LocalStatic)!.GetValue(null);
        string Key(int j){
            object row=led.GetValue(j)!;
            return (string)row.GetType().GetProperty("Key")!.GetValue(row);
        }
        int count=0;
        void World(int target,int a,int badges,int post,bool should,bool hasEntry=true,bool both=false)
        {
            int entry=target-3;
            var marks=Enumerable.Range(0,entry).Select(Key).ToList();
            if(hasEntry)marks.Add(Key(entry));
            if(a==0||both)marks.Add(Key(target-2));
            if(a==1||both)marks.Add(Key(target-1));
            v.LoadWorldData(new TagCompound{["charted"]=marks});
            var rows=new List<TagCompound>();
            void Medal(int n,int rank)=>rows.Add(new TagCompound{["key"]=Key(n),["medal"]=rank,["count"]=1});
            if((badges&1)!=0)Medal(entry,1);
            if((badges&2)!=0)Medal(target-2,2);
            if((badges&4)!=0)Medal(target-1,3);
            if((badges&8)!=0)Medal(0,3);
            if((badges&16)!=0)Medal(5,3);
            if((badges&32)!=0)Medal(10,3);
            c.LoadWorldData(new TagCompound{["passages.v1"]=rows});
            p.LoadWorldData(new TagCompound{["letters"]=post});
            string desc=$"relay gate {target+1} side={a} history={badges} stamps={post} prior={hasEntry} both={both}";
            Check((Why(target)=="")==should,desc+" got "+Why(target));
            Check((bool)Ask("TookCut",target)==(should&&!both),desc+" cut");
            if(should)
            {
                Check((int)Ask("Next")==target,desc+" atlas suggested "+Ask("Next"));
                Check((bool)Ask("TryCall",actor,target),desc+" server summon");
                var n=T.npc.FirstOrDefault(n=>n.active&&n.ModNPC is TideLord l&&l.Index==target);
                Check(n!=null,desc+" spawn");
                n.active=false;
                if(!both)Check(!Voyage.Cleared(target-1-a)&&Why(target-1-a)=="",desc+" skipped guardian available with no false completion");
                v.LoadWorldData(new TagCompound{["charted"]=marks.Append(Key(target)).ToList()});
                Check((int)Ask("Next")==target+1,desc+" resume before finale");
            }
            else Check(!(bool)Ask("TryCall",actor,target),desc+" server denied");
            count++;
        }
        try
        {
            foreach(var n in T.ActiveNPCs)if(n.ModNPC is TideLord)n.active=false;
            foreach(var shot in T.ActiveProjectiles)shot.active=false;
            actor.active=true;actor.dead=actor.ghost=false;actor.statLife=actor.statLifeMax2=500;
            NPC.downedPlantBoss=NPC.downedMechBossAny=true;
            for(int branch=0;branch<2;branch++)
            {
                int silver=branch==0?2:4;
                World(8,branch,silver|1,0,true);
                World(8,branch,silver,0,false);
                World(8,branch,1|(6^silver),0,false);
                World(8,branch,silver|1,0,false,false);
                World(13,branch,0,0b11000011,true);
                World(13,branch,0,0b01010101,false);
                World(13,branch,0,0b11010101,false);
                World(13,branch,0,0b11111111,false,false);
                World(18,branch,57,0,true);
                World(18,branch,56,0,false);
                World(18,branch,25,0,false);
                World(18,branch,57,0,false,false);
            }
            foreach(int target in new[]{8,13,18}){
                World(target,0,0,0,true,true,true);
                World(target,0,0,0,false);
            }
            NPC.downedPlantBoss=false;

            World(8,0,1,0,false);
            c.LoadWorldData(new TagCompound{["passages.v1"]=new List<TagCompound>{
                new TagCompound{["key"]=Key(5),["medal"]=1},new TagCompound{["key"]=Key(6),["medal"]=2}}});
            Check((bool)Ask("TookCut",8)&&Why(8)!=""&&!(bool)Ask("TryCall",actor,8),"vanilla progression cannot be bypassed");
            Write($"Second courses: {count} route histories (both branches, forged awards, old world), plus Plantera guard; valid alternatives spawn and skipped guardians remain unmarked.");
        }
        finally{NPC.downedPlantBoss=planter;NPC.downedMechBossAny=mech;v.LoadWorldData(v0);c.LoadWorldData(c0);p.LoadWorldData(p0);}
    }
}
