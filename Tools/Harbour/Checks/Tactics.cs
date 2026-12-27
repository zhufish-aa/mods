// Multiple passes, unedited NPCs and real player inputs. Health is
// restored between contacts in this endurance test only, so we exercise
// every handoff. The separate film tests never top up a player's life.
using System;
using System.IO;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;

public sealed partial class Studio
{
    static string ReadMove(NPC n,string prop="Pattern") =>
        typeof(SeaWarden).GetProperty(prop,All).GetValue(n.ModNPC).ToString();

    static int ReadCourse(NPC n)
    {
        using var wire=new MemoryStream();
        n.ModNPC.SendExtraAI(new BinaryWriter(wire));
        int length=n.ModNPC is EstuaryMoray ? 1:3;
        Check(wire.Length==length,"course payload");
        wire.Position=length-1;
        int course=wire.ReadByte();
        wire.Position=0;
        n.ModNPC.ReceiveExtraAI(new BinaryReader(wire));
        Check(wire.Position==length,"read course and marked row");
        Check(course<12 && (course&3)<=2,"course flags");
        return course&3;
    }

    void Tactics()
    {
        T.autoSave=false;
        Flat();
        bool valid=true;
        foreach(int id in new[]{14,13,15,17}) {
            int legs=id is 14 or 17 ? 4:3;
            var branches=new HashSet<int>();
            for(int trial=0;trial<4;trial++) {
                bool high=trial%2==1;
                bool half=trial>=2;
                if(id==17 && half && !pool.HasValue)NaturalPool();
                var n=Duel(id,half);
                PrepareTarget();
                sailor.armor[4]=new Item(ItemID.CobaltShield);
                if(high) {
                    sailor.armor[5]=new Item(ItemID.LightningBoots);
                    if(!pool.HasValue)sailor.armor[6]=new Item(ItemID.LeafWings);
                }
                int last=-1,committed=-1,tick=0,first=0,air=0,bells=0;
                var log=new List<string>();
                int firstBells=0;
                while(tick<1760 && n.ai[0]<legs*3) {
                    int beat=(int)n.ai[0];
                    bool shift=beat<2*legs?high:!high;
                    if(sailor.statLife<164)sailor.statLife=500;
                    int direct=shift?((tick+59)%280<140?-1:1):0;
                    Keys(direct,shift && tick%143>9 && tick%143<54);
                    AdvanceCast(true);
                    Bounds();
                    Check(n.active&&!sailor.dead,"tactics receiver lost "+id+"/"+trial+"/"+tick);
                    beat=(int)n.ai[0];
                    if(n.ai[1]==1 && beat!=last) {
                        int c=ReadCourse(n);
                        var move=ReadMove(n);
                        log.Add(tick+"-"+move+"."+c);
                        if(beat==legs+1)first=c;
                        if(beat%legs==1)committed=c;
                        if(beat<legs || beat%legs==0)Check(c==0,"premature tactic");
                        else {
                            branches.Add(c);
                            Check(c!=0 && committed==c,"changed tactic inside exchange");
                            if(id==14 && beat%legs==1)Check(move==(c==1?"Cleave":"Dive"),"wrong captain follow-up");
                            if(id==13 && beat%legs==1)Check(move==(c==1?"Drop":"Siege"),"wrong cruiser follow-up");
                            if(id==15 && beat%legs==1)Check(move==(c==1?"Plummet":"Chime"),"wrong bell follow-up");
                            if(id==17 && beat%legs==1)Check(move==(c==1?"Jet":"Breach"),"wrong eel follow-up");
                        }
                        last=beat;
                    }
                    foreach(var q in T.ActiveProjectiles) {
                        if(q.ModProjectile is not StrikeLane || q.ai[2]!=1)continue;
                        string type=typeof(StrikeLane).GetProperty("Kind",All).GetValue(q.ModProjectile).ToString();
                        if(type=="AirMine")air++;
                        if(type=="Sounder"){bells++;if(beat<legs)firstBells++;}
                    }
                    tick++;
                }
                Log($"Tactics w{id}/{trial} first={first} in {tick}t; aerial mines={air} bolts={bells} hits={hurt.Count}; {string.Join(" ",log)}");
                if(n.ai[0]<legs*3)Log($"Stuck {n.ai[0]}/{n.ai[1]} at {n.Center}, player {sailor.Center}, goal {new Vector2(n.ai[2],n.ai[3])}");
                valid&=n.ai[0]>=legs*3;
                if(id==15)valid&=firstBells==(half?4:3) && bells>=firstBells+8;
                if(id==13 && high)valid&=air>0;
                if(!pool.HasValue)valid&=first==(high?2:1);
                ClearActors();marks.Clear();hurt.Clear();
            }
            valid&=branches.SetEquals(new[]{1,2});
        }
        Check(valid,"three complete exchanges per test");
    }
}
