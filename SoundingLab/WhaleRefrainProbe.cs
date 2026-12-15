using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe
{
    // This is an instrument bench, NOT a simulated victory. We park the
    // real head in a harmless Reach, then run real projectile updates against
    // that NPC and its linked body. No game saves and no external clients.
    void WhaleRefrainChecks(Vector2 centre,Action<NPC,string,int> draw)
    {
        Check(T.dedServ && T.netMode==NetmodeID.Server && actor.whoAmI==0 &&
            !T.player.Take(T.maxPlayers).Skip(1).Any(p=>p?.active==true) &&
            !T.projectile.Take(T.maxProjectiles).Any(p=>p.active),"isolated instrument bench");
        var oldPack=actor.inventory.ToArray();
        var oldBuff=(int[])actor.buffType.Clone();var oldTime=(int[])actor.buffTime.Clone();
        var oldCounts=(int[])actor.ownedProjectileCounts.Clone();
        int me=T.myPlayer,hand=actor.selectedItem,alt=actor.altFunctionUse,focus=actor.MinionAttackTargetNPC;
        int mx=T.mouseX,my=T.mouseY,max=actor.maxMinions,num=actor.numMinions,mana=actor.statMana,cap=actor.statManaMax2;
        var slots=actor.slotsMinions;
        Vector2 start=actor.Center,speed=actor.velocity,screen=T.screenPosition;
        int[] ids={ModContent.ItemType<WhalebinderBlade>(),ModContent.ItemType<WhalebinderBow>(),
            ModContent.ItemType<WhalebinderBook>(),ModContent.ItemType<WhalebinderHarp>(),ModContent.ItemType<WhalebinderCompanion>()};
        DamageClass[] classes={DamageClass.Melee,DamageClass.Ranged,DamageClass.Magic,DamageClass.Summon};
        var rows=new List<string>{"difficulty\tschool\tmode\ttick\tshots\tfirstHit\tsharedHP\tsharedDelta\theadHits\tactive\tready\tactorX\tactorY"};
        int clock=34000;
        NPC head=null;
        bool Mine(Projectile q)=>q.active && q.ModProjectile is WhaleInk or WhaleSinger or LittleKnot;
        int Count<TShot>() where TShot:ModProjectile=>T.projectile.Count(p=>p.active && p.ModProjectile is TShot);
        void Clean()
        {
            foreach(Projectile q in T.ActiveProjectiles)if(Mine(q))q.Kill();
            actor.ClearBuff(ModContent.BuffType<WhaleSingerBond>());
            actor.ClearBuff(ModContent.BuffType<LittleKnotBond>());
            Array.Clear(actor.ownedProjectileCounts);
            actor.slotsMinions=0;actor.numMinions=0;
        }
        void Aim(Vector2 aim)
        {
            T.screenPosition=actor.Center-new Vector2(640,360);
            T.mouseX=(int)(aim.X-T.screenPosition.X);T.mouseY=(int)(aim.Y-T.screenPosition.Y);
        }
        int packets=0;
        var sent=new HashSet<(Type,int)>();
        void SampleWire(Projectile p)
        {
            var item=p.ModProjectile;
            if(item is LittleKnot || !sent.Add((item.GetType(),(int)p.ai[1])))return;
            using var stream=new MemoryStream();
            using(var w=new BinaryWriter(stream,System.Text.Encoding.UTF8,true))item.SendExtraAI(w);
            var pos=p.Center;var mode=p.ai[1];var harm=item.CanDamage();
            stream.Position=0;
            using(var r=new BinaryReader(stream,System.Text.Encoding.UTF8,true))item.ReceiveExtraAI(r);
            Check(stream.Position==stream.Length && stream.Length is >=16 and <=32 && p.Center==pos &&
                p.ai[1]==mode && item.CanDamage()==harm,"instrument packet "+item.Name);
            packets++;
        }
        void Step()
        {
            AdvanceClock(++clock);
            ClearLedger();
            foreach(var n in T.ActiveNPCs)
                if(n.ModNPC is Whalebinder or WhalebinderSpine)
                {if(n.immune[0]>0)n.immune[0]--;}
            for(int i=0;i<T.maxProjectiles;i++)
            {
                var q=T.projectile[i];
                if(!Mine(q))continue;
                q.Update(i);
                if(!q.active)continue;
                Check(float.IsFinite(q.Center.X+q.Center.Y+q.velocity.X+q.velocity.Y) &&
                    q.owner==actor.whoAmI && !q.hostile,"finite owned player motion");
                SampleWire(q);
            }
        }
        void ClearLedger()
        {
            actor.slotsMinions=0;actor.numMinions=0;Array.Clear(actor.ownedProjectileCounts);
        }
        try
        {
            actor.Center=centre;actor.velocity=Vector2.Zero;actor.direction=1;
            actor.statMana=actor.statManaMax2=400;actor.selectedItem=1;actor.maxMinions=2;
            T.myPlayer=255;
            Check(WhalebinderWorld.Request(actor),"summon stationary refight");
            head=T.npc.Single(n=>n.active && n.ModNPC is Whalebinder);
            var worm=(Whalebinder)head.ModNPC;
            for(int j=0;j<108;j++){AdvanceClock(++clock);head.UpdateNPC(head.whoAmI);}
            Check(worm.ActionName=="Reach" && !head.dontTakeDamage && !worm.IsHarmful(0),"park in ordinary counter");
            actor.MinionAttackTargetNPC=head.whoAmI;
            T.myPlayer=0;
            // Detached player with a different index: only used for read-only
            // ownership queries. No pretend second network socket or world.
            var other=new Player{whoAmI=1,active=true,dead=false,altFunctionUse=2};
            for(int school=0;school<ids.Length;school++)
            {
                Clean();
                var g=actor.inventory[1]=new Item(ids[school]);
                var recipe=T.recipe.Take(Recipe.numRecipes).Where(r=>!r.Disabled && r.createItem.type==g.type).ToArray();
                Check(recipe.Any(r=>r.requiredTile.Contains(TileID.MythrilAnvil) &&
                    r.requiredItem.Any(i=>i.type==ModContent.ItemType<WhalebinderScale>() && i.stack==(school==4?4:8))) &&
                    !g.Name.StartsWith("Mods.") && Language.Exists("Mods.Aftertides.Items."+g.ModItem.Name+".Tooltip"),
                    "instrument recipes and names "+school);
                actor.Center=head.Center-new Vector2(school==0?108:282,0);
                actor.velocity=Vector2.Zero;other.Center=actor.Center;
                if(school==4)
                {
                    int hp=head.life;
                    Check(g.ModItem.UseItem(actor)==true && actor.HasBuff(g.buffType),"bell held");
                    var buff=ModContent.GetInstance<LittleKnotBond>();
                    int idx=actor.FindBuffIndex(g.buffType);
                    var frames=new HashSet<int>();
                    for(int t=0;t<188;t++)
                    {
                        buff.Update(actor,ref idx);Step();
                        var pet=T.projectile.Single(q=>q.active && q.ModProjectile is LittleKnot);
                        Check(pet.ModProjectile.CanDamage()==false && !pet.minion && pet.minionSlots==0 &&
                            pet.damage==0 && head.life==hp,"cosmetic only");
                        frames.Add(pet.frame);
                        if(t==24||t==181)draw(head,t==24?"WornBell":"WornPerch",clock);
                        if(t==181)Check(pet.Distance(actor.Center)<46,"settled by the shoulder");
                    }
                    actor.ClearBuff(g.buffType);
                    for(int t=0;t<9;t++)Step();
                    Check(frames.Count==12 && Count<LittleKnot>()==0,"companion frames and dismissal");
                    Write($"WHALE-BELL difficulty={T.GameMode} poses={frames.Count} shoulder=True slots=0 harmful=False released=True");
                    break;
                }
                Check(g.DamageType==classes[school] && g.ModItem.AltFunctionUse(actor),"right-hand school "+school);
                if(school==1)Check(g.useAmmo==AmmoID.Arrow,"arrow conversion");
                var src=new EntitySource_ItemUse_WithAmmo(actor,g,school==1?ItemID.WoodenArrow:0);
                int peak=0,used=0,last=head.life,primary=0,secondary=0,first=-1;
                int reply=school switch{0=>35,1=>43,2=>47,_=>68};
                actor.altFunctionUse=2;
                if(school!=1)Check(!g.ModItem.CanUseItem(actor),"no unearned answer "+school);
                actor.altFunctionUse=0;
                ScoreHook.Reset(head);
                int initial=head.life;
                Vector2 handStart=actor.Center;
                for(int t=0;t<reply+82;t++)
                {
                    int k=t-reply;
                    ScoreHook.tick=t;
                    bool play=t==0 || school==2 && t==23 || k==0;
                    if(play)
                    {
                        var aim=head.Center;
                        if(school==2 && k<0)aim.Y+=t==0?-48:48;
                        if(school==3 && k<0)aim=actor.Center+new Vector2(42,-41);
                        Aim(aim);
                        actor.altFunctionUse=k==0?2:0;
                        bool valid=g.ModItem.CanUseItem(actor);
                        Check(valid,$"ready {school} frame {t} knots={Count<WhaleClasp>()} marks={Count<WhaleLeaf>()} singers={Count<WhaleSinger>()} hp={head.life}/{initial}");
                        if(k==0 && school!=1)Check(!g.ModItem.CanUseItem(other),"other player cannot spend owner's response "+school);
                        var v=(aim-actor.MountedCenter).SafeNormalize(Vector2.UnitX)*g.shootSpeed;
                        g.ModItem.Shoot(actor,src,actor.MountedCenter,v,g.shoot,g.damage,g.knockBack);
                        used++;
                        if(k==0)
                        {
                            if(school==0)Check(Count<WhaleClasp>()==0 && Count<WhaleEdge>()==1,"cut converts knot");
                            if(school==1)Check(T.projectile.Any(q=>q.active && q.ModProjectile is WhaleArrow a && a.Voice==2),"return flight");
                            if(school==2)Check(Count<WhaleLeaf>()==0 && Count<WhaleTide>()==2,"fold consumes exactly two leaves");
                            if(school==3)Check(Count<WhaleSinger>()==1 &&
                                T.projectile.Any(q=>q.active && q.ModProjectile is WhaleSinger s && s.Answering && !s.Ready),"conduct without duplication");
                        }
                    }
                    if(school==1 && k is >=4 and <28)
                    {
                        actor.velocity=new Vector2(0,-5.6f);actor.Center+=actor.velocity;
                    }
                    else actor.velocity=Vector2.Zero;
                    Step();
                    if(school==1 && k==31)
                    {
                        var arrow=T.projectile.First(q=>q.active && q.ModProjectile is WhaleArrow w && w.Voice==2);
                        var rail=(WhaleArrow)arrow.ModProjectile;
                        Check(Vector2.Distance(rail.Mooring,actor.MountedCenter)<2 &&
                            Vector2.Distance(actor.Center,handStart)>109,"horizontal shift steers return");
                    }
                    if(school==2)Check(Count<WhaleLeaf>()<=2,"bounded bookmarks");
                    int alive=T.projectile.Count(Mine);peak=Math.Max(peak,alive);
                    int loss=last-head.life;
                    if(loss>0 && first==-1)first=t;
                    if(k<0)primary+=loss;else secondary+=loss;
                    last=head.life;
                    Check(head.active && loss>=0 && head.life>0 && alive<=6,"bounded live contacts "+school);
                    string label=(school,t,k) switch{
                        (0,14,_)=>"WornEdge",(0,29,_)=>"WornKnot",(0,_,14)=>"WornCut",
                        (1,15,_)=>"WornShuttle",(1,_,23)=>"WornBow",(1,_,37)=>"WornHome",
                        (2,36,_)=>"WornLeaves",(2,_,22)=>"WornLeaf",(2,_,35)=>"WornFold",
                        (3,19,_)=>"WornCalf",(3,_,12)=>"WornLead",(3,_,32)=>"WornSong",_=>null};
                    if(label!=null)draw(head,label,clock);
                    rows.Add($"{T.GameMode}\t{school}\t{(k<0?"cast":"answer")}\t{t}\t{used}\t{first}\t{head.life}\t{loss}\t{ScoreHook.hits}\t{alive}\t{g.ModItem.CanUseItem(actor)}\t{actor.Center.X:F2}\t{actor.Center.Y:F2}");
                }
                Write($"WHALE-INSTRUMENT d={T.GameMode} school={school} name={g.ModItem.Name} casts={used} primary={primary} answer={secondary} first={first} peak={peak} headHits={ScoreHook.hits} hp={initial}->{head.life}");
                Check(primary>0 && secondary>0 && initial-head.life==primary+secondary,"both actual contacts "+school);
                ScoreHook.Reset(null);
            }
            File.WriteAllLines(Log+"Whalebinder_"+T.GameMode+"-gear.tsv",rows);
            Check(packets>=10,"wire coverage "+packets);
            Write($"WHALE-BENCH PASS difficulty={T.GameMode} rows={rows.Count-1} snapshots={packets} ownership=detached-index realProjectileUpdates=true fixedTarget=true");
        }
        finally
        {
            T.myPlayer=0;Clean();ScoreHook.Reset(null);
            T.myPlayer=255;
            if(head!=null && head.active)
            {
                actor.dead=true;
                for(int k=0;k<80 && head.active;k++)head.UpdateNPC(head.whoAmI);
                actor.dead=false;
            }
            T.myPlayer=me;T.mouseX=mx;T.mouseY=my;T.screenPosition=screen;
            actor.Center=start;actor.velocity=speed;actor.selectedItem=hand;actor.altFunctionUse=alt;
            actor.maxMinions=max;actor.slotsMinions=slots;actor.numMinions=num;actor.MinionAttackTargetNPC=focus;
            actor.statMana=mana;actor.statManaMax2=cap;
            Array.Copy(oldCounts,actor.ownedProjectileCounts,oldCounts.Length);
            Array.Copy(oldPack,actor.inventory,oldPack.Length);
            Array.Copy(oldBuff,actor.buffType,oldBuff.Length);Array.Copy(oldTime,actor.buffTime,oldTime.Length);
        }
    }
}
