// QA-only ledger for the parts the primary boss's health bar hides.
// Read after the normal update; no setters, AI hooks, targeting or damage changes.
using System;
using System.IO;
using System.Text;
using Terraria;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;
internal sealed partial class Repertoire
{
    readonly bool observeScore=Environment.GetEnvironmentVariable("AFTERTIDES_CHOIR_WATCH")=="1";
    StringBuilder movement;
    int onstage,impactRows,otherRows;
    bool Recording=>Audition&&observeScore;
    StringBuilder Page=>movement??=new StringBuilder(1024*72);
    void ObserveCompanion(Projectile p,Birth b,Signal s){
        if(!Recording)return;
        int goal=-1,hold=-1,pending=-1,measure=-1,period=-1;
        if(p.ModProjectile is Chorus song)
            (goal,hold,pending,measure,period)=song.OrdinaryPhrase;
        else if(p.ModProjectile is WakeFriend){
            goal=(int)p.ai[1]-1;
            measure=(int)p.ai[2];
        }else return;
        if(s.Beat>0)goal=s.Mark;
        var n=(uint)goal<T.maxNPCs&&T.npc[goal].active?T.npc[goal]:null;
        var point=n?.Center??start;
        int reticle=actor.HasMinionAttackTargetNPC?actor.MinionAttackTargetNPC:-1;
        // F: observed frame and actor life identity; targeting NPC, active type or -1;
        // recorded body and target positions in world tenths of a pixel; owner mark,
        // conducting age and ordinary timing only. No readback is reused as game input.
        Page.AppendLine($"F\t{frame}\t{b.BirthID}\t{p.identity}\t{p.minionPos}\t{goal}\t{n?.type??-1}\t{target.whoAmI}\t{D(p.Center.X-start.X)}\t{D(p.Center.Y-start.Y)}\t{D(point.X-start.X)}\t{D(point.Y-start.Y)}\t{reticle}\t{s.Beat}\t{hold}\t{pending}\t{measure}\t{period}\t{(int)p.ai[2]}");
        onstage++;
    }
    void ObserveOther(Projectile p,NPC n,Birth b,Signal s,int amount){
        if(!Recording)return;
        // N: all ordinary and conducting contacts, also for older shots whose
        // conductor may already have begun or finished another gesture.
        bool main=ReferenceEquals(n,target);
        Page.AppendLine($"N\t{frame}\t{b.BirthID}\t{p.identity}\t{b.CastID}\t{n.whoAmI}\t{n.type}\t{Bit(main)}\t{amount}\t{s.Beat}\t{s.Note}\t{D(n.Center.X-start.X)}\t{D(n.Center.Y-start.Y)}");
        impactRows++;
        if(!main)otherRows++;
    }
    void SealScore(string directory){
        if(!Recording)return;
        Ensure(impactRows-otherRows==contacts,"missing selected-summon contact in ledger");
        using var stream=new FileStream(Path.Combine(directory,"score-"+stamp+".tsv"),FileMode.CreateNew,FileAccess.Write,FileShare.None);
        using var output=new StreamWriter(stream,new UTF8Encoding(false));
        output.WriteLine($"S\t{stamp}\t{slot}\t{mode}\t{lane}\t{typeof(TideLord).Module.ModuleVersionId}\t{typeof(Repertoire).Module.ModuleVersionId}");
        output.Write(movement?.ToString());
        output.WriteLine($"Z\t{stamp}\t{input.Count}\t{onstage}\t{impactRows}\t{otherRows}");
    }
}
