// Player arenas are often open platforms above the shore. Exercise the
// actual swept movement and projectile collisions against stacked ledges.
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
    void Scaffold(int levels)
    {
        for(int x=anchor-78;x<=anchor+78;x++)
        for(int y=pier-32;y<pier+21;y++) {
            var tile=T.tile[x,y];
            tile.ClearEverything();
            if (levels==0) {
                if (y>=pier)tile.ResetToType(TileID.Stone);
            }
            else if(y<=pier && (pier-y)%9==0 && (pier-y)/9<levels) {
                tile.ResetToType(TileID.Platforms);
                tile.TileFrameX=18; tile.TileFrameY=0;
            }
        }
    }

    void Scaffolds()
    {
        T.autoSave=false;
        if(Environment.GetEnvironmentVariable("HARBOUR_RESPONSE")=="1"){Responses(false);return;}
        if(Environment.GetEnvironmentVariable("HARBOUR_RUN")=="1"){LongPier();Skirmish(false);return;}
        if(Environment.GetEnvironmentVariable("HARBOUR_TACTICS")=="1"){Tactics();return;}
        Flat();
        if (Environment.GetEnvironmentVariable("HARBOUR_SPRINT")=="1"){Flights();return;}
        bool success=true;
        foreach(int levels in new[]{0,1,3}) {
            Scaffold(levels);
            foreach(int id in new[]{14,13,15}) {
                var n=Duel(id,true);
                PrepareTarget();
                sailor.armor[3]=new Item(ItemID.CobaltShield);
                var initial=sailor.Bottom.Y;
                var lanes=new HashSet<int>();
                var sills=new HashSet<int>();
                float deep=0;
                for(int t=0;t<Duration(id);t++) {
                    Keys(0,false);
                    if(sailor.statLife<170)sailor.statLife=500;
                    AdvanceCast(true);
                    Bounds();
                    Check(n.active&&!sailor.dead&&Math.Abs(sailor.Bottom.Y-initial)<1,$"test pier {levels} w{id} t={t} at {sailor.Bottom.Y-initial} shield={sailor.noKnockback} velocity={sailor.velocity}");
                    foreach(var q in T.ActiveProjectiles) {
                        if(q.ModProjectile is not StrikeLane lane || lane.CanDamage()==false)continue;
                        // Cut and lightning are not floor hazards.
                        if(q.width==20 || q.height==24)continue;
                        lanes.Add((int)q.Center.X);
                        sills.Add((int)(q.Bottom.Y-initial));
                    }
                    if(id!=13&&n.ai[0]>=(id==15?2:3))deep=Math.Max(deep,n.Bottom.Y-initial);
                }
                Log($"Pier {levels}, w{id}: {n.ai[0]} moves, {hurt.Count} hits, sunk {deep:F1}, {lanes.Count} strikes heights=[{string.Join(",",sills)}].");
                // At least one pair of mines flanking a direct hit, and
                // every unobstructed flare in the descending captain combo.
                success&=n.ai[0]>=2.5f && (id==15 || lanes.Count>=(id==14?8:2) && sills.SetEquals(new[]{0}));
                if(id!=13)success&=deep<=1;
                marks.Clear();hurt.Clear();
            }
        }
        ClearActors();
        Check(success,"stacked-platform volleys");
        Trapdoor();
    }

    // Commit the flankers to an upper deck. Move one level lower after
    // the arm goes up, using Terraria's down input, not a position setter.
    void Trapdoor()
    {
        Scaffold(2);
        var captain=Duel(14,true);
        PrepareTarget();
        sailor.armor[3]=new Item(ItemID.CobaltShield);
        sailor.position.Y-=144;
        captain.position.Y-=144;
        int locked=0,formed=0;
        for(int tick=0;tick<451;tick++) {
            Keys(0,false);
            sailor.controlDown=tick>=345 && tick<=355;
            if(sailor.statLife<170)sailor.statLife=500;
            AdvanceCast(true);Bounds();
            if(tick==345 || tick==381){
                using var stream=new MemoryStream();
                captain.ModNPC.SendExtraAI(new BinaryWriter(stream));
                stream.Position=0;
                int row=new BinaryReader(stream).ReadUInt16();
                Check(row==pier-10 && (locked==0 || row==locked),"marked row stays put "+row);
                locked=row;
                stream.Position=0;
                captain.ModNPC.ReceiveExtraAI(new BinaryReader(stream));
                Check(stream.Position==stream.Length,"captain wire record");
            }
            foreach(var q in T.ActiveProjectiles)
                if(q.ModProjectile is StrikeLane && q.width==34){
                    formed++;
                    Check(Math.Abs(q.Bottom.Y-(pier-9)*16)<.5f,"retargeted fire");
                }
        }
        Log($"Drop-through to {sailor.Bottom.Y/16} from {pier-9}, {formed} upper-flame frames.");
        Check(formed>0 && Math.Abs(sailor.Bottom.Y-pier*16)<1,"drop a layer");
        marks.Clear();hurt.Clear();ClearActors();
    }

    void Flights()
    {
        Scaffold(0);
        foreach(int id in new[]{14,13,15})
        foreach(bool flying in new[]{false,true}) {
            var n=Duel(id,true);
            PrepareTarget();
            sailor.armor[3]=new Item(ItemID.CobaltShield);
            sailor.armor[4]=new Item(ItemID.LightningBoots);
            if(flying)sailor.armor[5]=new Item(ItemID.LeafWings);
            float high=0,away=0,velocity=0;
            var target=sailor.Bottom;
            int duration=Duration(id)*2;
            for(int t=0;t<duration;t++){
                int period=(t+69)%276;
                Keys(period<138?-1:1,flying&&t%149>=23&&t%149<79);
                if(sailor.statLife<170)sailor.statLife=500;
                AdvanceCast(true);Bounds();
                high=Math.Max(high,target.Y-sailor.Bottom.Y);
                away=Math.Max(away,Math.Abs(sailor.Bottom.X-target.X));
                velocity=Math.Max(velocity,Math.Abs(sailor.velocity.X));
                Check(n.active&&!sailor.dead&&sailor.Bottom.Y<=target.Y+2,"receiver lost "+id+" at "+t);
            }
            Log($"Sprint w{id} wings={flying} speed={velocity:F1} away={away:F0} height={high:F0} moves={n.ai[0]} hits={hurt.Count}.");
            Check(velocity>4 && away>180 && (!flying || high>108),"mobility");
            Check(n.ai[0]>=4,"pursuit stalled");
            ClearActors();marks.Clear();hurt.Clear();
        }
    }
}
