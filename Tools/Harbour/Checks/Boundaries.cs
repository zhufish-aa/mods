// Separate from the RGB frames so boxes can be switched off during review.
using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Aftertides;
using static Terraria.ModLoader.ModContent;
using T=Terraria.Main;

namespace HarbourCheck;

public sealed partial class Studio
{
    readonly List<int[][]> marks = new();
    readonly List<int[]> contact = new();
    readonly List<int[]> hurt = new();
    void PrepareTarget()
    {
        ReserveText();
        hurt.Clear();
        sailor.statLife=sailor.statLifeMax=sailor.statLifeMax2=500;
        sailor.immuneTime=sailor.immuneAlpha=0;
        sailor.immune=sailor.immuneNoBlink=false;
        sailor.immuneAlphaDirection=1;
        sailor.velocity=Vector2.Zero;
        Array.Clear(sailor.hurtCooldowns);
    }
    void RecordHurt(int amount,int kind)
    {
        Check(hurt.Count==0||hurt[^1][0]<marks.Count,"immunity");
        Check(sailor.statLife>0&&sailor.immune,$"surviving subject at {marks.Count} {sailor.statLife}/{sailor.statLifeMax2} hit={amount} immune={sailor.immuneTime}");
        hurt.Add(new[]{marks.Count,kind,amount,sailor.immuneTime});
    }
    void AtHit(Rectangle box,int kind) =>
        contact.Add(new[]{kind,(int)(box.X-T.screenPosition.X),(int)(box.Y-T.screenPosition.Y),box.Width,box.Height});
    void Bounds()
    {
        // 0 = player, 1 = harmless body, 2 = armed body, 3 = hostile shot,
        // 4 = player shot, 5 = exposed area (actual test is circle vs AABB).
        AtHit(sailor.Hitbox,0);
        int slot=0;
        foreach(var n in T.ActiveNPCs) {
            if(n.ModNPC is not (SeaWarden or FleetFoe))continue;
            AtHit(n.Hitbox,n.ModNPC.CanHitPlayer(sailor,ref slot)?2:1);
        }
        foreach(var q in T.ActiveProjectiles) {
            if(q.ModProjectile is DeckRound round && round.CanDamage()!=false)AtHit(q.Hitbox,4);
            if(q.ModProjectile is BroadsideShock)AtHit(q.Hitbox,5);
            if(q.ModProjectile is HarbourShot shot && shot.CanHitPlayer(sailor))AtHit(q.Hitbox,3);
            if(q.ModProjectile is StrikeLane lane && lane.CanHitPlayer(sailor))AtHit(q.Hitbox,3);
        }
        marks.Add(contact.ToArray());contact.Clear();
    }
    void SaveBounds(string key)
    {
        File.WriteAllText(FxRoot+key+".boxes",JsonSerializer.Serialize(marks));
        File.WriteAllText(FxRoot+key+".hurt",JsonSerializer.Serialize(hurt));
        if(hurt.Count!=0)Log(key+" life changes "+JsonSerializer.Serialize(hurt));
        marks.Clear();
    }

    // Cover the other facing and the frame an invasion is suspended in
    // the middle of an aim. A second take uses reduced effects.
    void CutShort(bool sparse)
    {
        ClearActors();
        var config=GetInstance<Display>();
        bool old=config.QuietTrails,light=config.LowFlash;
        config.QuietTrails=config.LowFlash=sparse;
        try {
            Set("Season",Key("Watch","Calm"));
            Set("Paused",false);
            sailor.direction=-1;
            sailor.Center=new Vector2(anchor*16+8,pier*16-22);
            T.screenPosition=new Vector2(anchor*16-638,pier*16-390);
            var p=sailor.Center;
            NPC guard=Spawn<VaultClaw>(p+new Vector2(-220,-7));
            bool contactWindow=false;
            Clip(sparse?"w19":"w18",350,f=>{
                if(f==138) {
                    Check(contactWindow,"opposite claw missed on flat ground");
                    ClearActors();
                    Set("Season",Key("Watch","Lights"));
                    Set("Wave",3); Set("Points",(int)Value("Goal")); Set("Remaining",13680);
                    T.dayTime=false;
                    guard=Spawn<ShorelessCaptain>(p+new Vector2(-349,-54));
                }
                if(f==220) Set("Paused",true);
                if(f==242) {
                    Set("Paused",false);
                    guard=Spawn<ShorelessCaptain>(p+new Vector2(-349,-54));
                }
                if(f==338)Set("Paused",true);
                AdvanceCast();
                int slot=0;
                if(f<138 && guard.Hitbox.Intersects(sailor.Hitbox) &&
                    guard.ModNPC.CanHitPlayer(sailor,ref slot)) contactWindow=true;
                bool halted=f>=220 && f<242 || f>=338;
                if(halted) {
                    Check(!guard.active,"cancel animation");
                    foreach(var shot in T.ActiveProjectiles)
                        Check(shot.ModProjectile is not (HarbourShot or StrikeLane),"shot survived suspension");
                }
                View(f,2,()=>{ DrawPier(2);Avatar();DrawActors(f); });
            });
            Log("Opposite charge, windup cancel and live shot cancel. Reduced="+sparse);
        } finally {
            Set("Paused",false);
            config.QuietTrails=old;
            config.LowFlash=light;
        }
    }
}
