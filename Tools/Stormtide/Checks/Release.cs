// tModLoader runs in a disposable server profile. Round trips use fresh
// ModNPC/ModProjectile instances, not the source object. This is an extra-AI
// framing and reconciliation test, not a replacement for two remote clients.
using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    static void CheckShipment()
    {
        DeliveryContent();
        var mod=ModLoader.GetMod("Aftertides");
        var paths=mod.GetFileNames().ToHashSet(StringComparer.Ordinal);
        var assets=Environment.GetEnvironmentVariable("HARBOUR_ART");
        string path="Effekseer/Stormtide.efkpack";
        var data=mod.GetFileBytes("Assets/"+path);
        Check(data.SequenceEqual(File.ReadAllBytes(Path.Combine(assets,path))),"outdated effect archive");
        using var pack=new ZipArchive(new MemoryStream(data),ZipArchiveMode.Read);
        var effects=new HashSet<string>();
        foreach(var part in pack.Entries.Where(p=>p.Name.EndsWith(".efkefc"))) {
            using var io=part.Open();
            using var reader=new BinaryReader(io);
            Check(new string(reader.ReadChars(4))=="EFKE","project "+part.FullName);
            effects.Add(Path.GetFileNameWithoutExtension(part.Name));
        }
        int pieces=0,sounds=0;
        foreach(var file in Directory.EnumerateFiles(Path.Combine(assets,"Stormtide"),"*.png")) {
            string name=Path.GetFileNameWithoutExtension(file);
            foreach(var item in new[]{"Stormtide/"+name,"Boss/"+name,"Boss/"+name+"_Head_Boss"})
                Check(paths.Contains("Assets/"+item+".png")||paths.Contains("Assets/"+item+".rawimg"),"missing texture "+item);
            pieces++;
        }
        foreach(var file in Directory.EnumerateFiles(Path.Combine(assets,"../Sounds/Stormtide"),"*.wav")) {
            var sound="Sounds/Stormtide/"+Path.GetFileName(file);
            Check(paths.Contains(sound)&&mod.GetFileBytes(sound).SequenceEqual(File.ReadAllBytes(file)),"missing or changed sound "+sound);
            ++sounds;
        }
        foreach(int id in Actors) {
            var sample=new NPC();
            sample.SetDefaults((int)Call("Atlas","Enemy",id-1));
            var selected=(string[])TypeOf("StormFight").GetProperty("Materials",All).GetValue(Fight(sample));
            foreach(var effect in selected)Check(effects.Contains(effect),$"{id}: missing {effect}");
        }
        Check(pieces>=Actors.Length&&sounds>0,"empty cast");
        Log($"Stormtide shipment {pieces} rigs and portraits, {sounds} sounds, {effects.Count} native effects");
    }
    static int SendTo(Action<BinaryWriter> from,Action<BinaryReader> receive,Action<BinaryWriter> again)
    {
        static byte[] Bytes(Action<BinaryWriter> send) {
            using var buf=new MemoryStream();
            using var w=new BinaryWriter(buf);
            send(w); w.Flush();
            return buf.ToArray();
        }
        byte[] packet=Bytes(from);
        using var buffer=new MemoryStream(packet);
        using var reader=new BinaryReader(buffer);
        int before=T.netMode;
        try {
            T.netMode=NetmodeID.MultiplayerClient;
            receive(reader);
            Check(buffer.Position==packet.Length,"extra AI left trailing bytes");
            Check(Bytes(again).SequenceEqual(packet),"extra AI changed during late join");
        } finally { T.netMode=before; }
        return packet.Length;
    }
    static int SendNpc(NPC source,NPC replica)
    {
        if (replica.type!=source.type) replica.SetDefaults(source.type);
        replica.active=true; replica.whoAmI=source.whoAmI;
        replica.target=source.target; replica.life=source.life; replica.lifeMax=source.lifeMax;
        replica.velocity=source.velocity; replica.Center=source.Center;
        source.ai.CopyTo(replica.ai,0);
        int len=SendTo(source.ModNPC.SendExtraAI,replica.ModNPC.ReceiveExtraAI,replica.ModNPC.SendExtraAI);
        if (source.ModNPC is TideLord) {
            int slotA=-1,slotB=-1;
            Check(source.ModNPC.CanHitPlayer(sailor,ref slotA)==replica.ModNPC.CanHitPlayer(sailor,ref slotB),"body hit changed");
            foreach(string name in new[]{"Count","MoveIndex","Frame","Stamp","ResumeMove","Form"})
                Check(State(source,name)==State(replica,name),"join mismatch "+name);
        }
        return len;
    }
    static int SendShot(Projectile source,Projectile replica)
    {
        if(replica.type!=source.type)replica.SetDefaults(source.type);
        replica.active=true; replica.whoAmI=source.whoAmI; replica.owner=source.owner;
        replica.damage=source.damage; replica.velocity=source.velocity;
        replica.position=source.position; replica.rotation=source.rotation;
        source.ai.CopyTo(replica.ai,0);
        var a=source.ModProjectile; var b=replica.ModProjectile;
        int len=SendTo(a.SendExtraAI,b.ReceiveExtraAI,b.SendExtraAI);
        Check(source.position==replica.position,"first packet shifted its position");
        Check(a.CanDamage()==b.CanDamage(),"authority changed in transit");
        foreach(var box in new[]{sailor.Hitbox,source.Hitbox}) {
            Check(a.Colliding(source.Hitbox,box)==b.Colliding(replica.Hitbox,box),$"hit changed for {a.Name} {source.ai[2]} {source.Center} / {replica.Center}");
        }
        return len;
    }
    void Link(int id,int phase)
    {
        var boss=FightAt(id,-1,phase);
        var other=new NPC();
        var npcs=new Dictionary<int,NPC>();
        var shots=new Dictionary<int,Projectile>();
        var types=new HashSet<string>();
        int actors=0,armed=0,max=0,newOnes=0,wait=0;
        int duration=ReadNum("LENGTH",940);
        for(int t=0;t<duration;t++) {
            Keys(t%162<81?1:-1,t%86<16);
            sailor.statLife=sailor.statLifeMax2;
            AdvanceCast(true);
            Bounds();
            Check(boss.active,"unexpected retreat");
            bool send=t%11==0||boss.netUpdate;
            boss.netUpdate=false;
            if(send) {
                if(t%77==0) other=new NPC();
                max=Math.Max(max,SendNpc(boss,other));
                actors++;
            }
            foreach(var unit in T.ActiveNPCs) {
                if(unit.ModNPC is not StormEscort)continue;
                if(t%11!=0 && unit.ai[1]!=1) continue;
                if(!npcs.TryGetValue(unit.whoAmI,out var copy))npcs[unit.whoAmI]=copy=new NPC();
                max=Math.Max(max,SendNpc(unit,copy));
                types.Add(unit.ModNPC.Name);
                actors++;
            }
            foreach(var proj in T.ActiveProjectiles) {
                if (proj.ModProjectile is not StormHazard h)continue;
                if (proj.ai[2]<0) {
                    Check(h.CanDamage()==false && !h.CanHitPlayer(sailor),"warning dealt damage");
                    ++wait;
                }
                if(t%9!=0 && proj.ai[2]>1 && !proj.netUpdate)continue;
                proj.netUpdate=false;
                if(!shots.TryGetValue(proj.whoAmI,out var copy) || proj.ai[2]==0) {
                    shots[proj.whoAmI]=copy=new Projectile();
                    newOnes++;
                }
                max=Math.Max(max,SendShot(proj,copy));
                types.Add(h.Name);
                armed++;
            }
        }
        Check(actors>10 && armed>1 && newOnes>0 && max<1024,"empty packet exercise");
        Log($"Actor {id} stage {phase}, {actors} actor packets, {armed} projectile packets, {newOnes} fresh, {wait} warning ticks, peak {max} B, {string.Join(" ",types)}");
    }

    static void NoThreat(NPC n,string at)
    {
        int slot=-1;
        Check(!n.ModNPC.CanHitPlayer(sailor,ref slot),"body on "+at);
        foreach(var q in T.ActiveProjectiles)
            Check(q.ModProjectile is not StormHazard,"projectile on "+at);
        foreach(var child in T.ActiveNPCs)
            Check(child.ModNPC is not StormEscort,"escort on "+at);
    }
    void ClearWindows(int id)
    {
        foreach(int choice in new[]{0,1,2}) {
            var n=FightAt(id,1,0);
            var ghost=new Projectile();
            bool armed=false;
            for(int t=0;t<840 && !armed;t++) {
                Keys(0,false);
                sailor.statLife=sailor.statLifeMax2;
                AdvanceCast(true); Bounds();
                if(n.ai[0]<=0)NoThreat(n,"introduction");
                foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is StormHazard active && active.CanDamage()!=false) {
                    SendShot(q,ghost); armed=true;
                    break;
                }
            }
            Check(armed && ghost.ModProjectile.CanDamage()!=false,"no active hazard");
            int stamp=State(n,"Stamp");
            switch(choice) {
                case 0:
                    n.life=n.lifeMax*42/100;
                    AdvanceCast(true); Bounds();
                    Check(n.ai[1]==1 && n.ai[0]<0,"stage did not advance");
                    NoThreat(n,"intermission");
                    break;
                case 1:
                    sailor.dead=true;
                    n.ModNPC.AI();
                    NoThreat(n,"no target");
                    sailor.dead=false;
                    n.ModNPC.AI();
                    Check(n.ai[0]<0 && State(n,"Stamp")!=stamp,"stale restart");
                    break;
                default:
                    n.life=0;
                    Check(n.ModNPC.CheckDead(),"death veto");
                    NoThreat(n,"defeat");
                    n.active=false;
                    var fresh=FightAt(id,-1,0);
                    fresh.ModNPC.AI();
                    Check(n.whoAmI==fresh.whoAmI && stamp!=State(fresh,"Stamp"),"NPC slot not exercised");
                    break;
            }
            Check(ghost.ModProjectile.CanDamage()==false,"orphaned shot still armed");
        }
        Log($"Actor {id} intermission, target lost, restart, death and same-slot reuse clean");
    }
    partial void Audit(string mode)
    {
        Check(mode is "network" or "release","test mode "+mode);
        if(mode=="release")CheckShipment();
        foreach(int id in Actors) {
            foreach(int p in Phases(id)) {
                Link(id,p);
                if(id>=11)foreach(int side in new[]{-1,1})Duet(id,p,side);
            }
            ClearWindows(id);
            if(id>=11) {Signature(id);Stances(id);}
        }
    }
}
