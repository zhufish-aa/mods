using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.GameInput;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

public sealed class ScoreHook:GlobalNPC {
    public static NPC opponent;
    public static int hits,damage,tick;
    public static List<(Vector2 at,float turn,int time,int type,bool strong)> notes=new();
    public static void Reset(NPC opponent){
        ScoreHook.opponent=opponent;hits=damage=tick=0;notes.Clear();
    }
    public override void OnHitByProjectile(NPC n,Projectile p,NPC.HitInfo hit,int amount){
        if(n!=opponent||(!p.friendly&&p.ModProjectile is not (Spark or Chorus)))return;
        hits++;damage+=amount;
        if((p.ai[1]==0||p.ModProjectile is Spark&&p.ai[0]==4)&&(notes.Count==0||tick-notes[^1].time>=11))
            notes.Add((p.Center,p.velocity.ToRotation(),tick,(int)p.ai[0],hit.Crit));
    }
}
public sealed partial class Probe {
    void Trial(int id,NPC n,Item g){
        int who=T.myPlayer,prior=n.life;
        Vector2 where=n.Center;
        try{
            T.myPlayer=0;
            actor.Center=new Vector2(T.spawnTileX*16,90*16);
            actor.velocity=Vector2.Zero;
            actor.inventory[1]=g;
            actor.selectedItem=1; actor.maxMinions=1;actor.slotsMinions=0;
            T.screenPosition=actor.Center-new Vector2(376,435);
            T.mouseX=416;T.mouseY=390;
            n.life=n.lifeMax;n.Center=actor.Center+new Vector2(id==0?214:327,-74);
            n.velocity=Vector2.Zero;Array.Fill(n.oldPos,n.position);
            foreach(var p in T.ActiveProjectiles)p.active=false;
            ScoreHook.Reset(n);
            var source=new EntitySource_ItemUse_WithAmmo(actor,g,0);
            bool fang=g.ModItem is LavaFang;
            int interval=fang?76:g.useTime;
            if(fang){
                actor.altFunctionUse=2;
                Check(g.ModItem.CanUseItem(actor)&&g.noMelee,"no melee hitbox during charge");
                T.mouseX=536;T.mouseY=435;
                n.Center=actor.Center+new Vector2(160,0);
            }
            var v=(n.Center-actor.Center).SafeNormalize(Vector2.UnitX)*g.shootSpeed;
            int used=0,live=0;
            for(int k=0;k<360;k++){
                ScoreHook.tick=k;
                actor.slotsMinions=0;actor.numMinions=0;
                Array.Clear(actor.ownedProjectileCounts);
                if(fang)PlayerInput.Triggers.Current.MouseRight=k%interval<48;
                if(k==0||k%interval==0&&g.buffType==0){
                    used++;g.ModItem.Shoot(actor,source,actor.Center,v,g.shoot,g.damage,g.knockBack);
                }
                if(n.immune[0]>0)n.immune[0]--;
                int alive=0;
                for(int q=0;q<T.maxProjectiles;q++){
                    var p=T.projectile[q];
                    if(!p.active||p.ModProjectile is not (Spark or Chorus))continue;
                    alive++;p.Update(q);
                    Check(float.IsFinite(p.Center.X+p.Center.Y),"non-finite path for gift "+id);
                }
                live=Math.Max(live,alive);
                if(fang&&k%interval==47)Check(ScoreHook.hits==used-1,"no contacts during charge");
                if(n.life<n.lifeMax/4)n.life=n.lifeMax;
                if(device!=null&&sweep&&k<168){
                    n.ModNPC.FindFrame(FrameHeight(n.ModNPC.Name));
                    DrawCasts(id,k,n);
                }
            }
            if(fang)Check(ScoreHook.hits==used&&live==1,"one hit per released slash");
            if(sweep)File.WriteAllText(Log+$"Cast_{id:00}.events",string.Join(",",g.buffType>0?new[]{0}:Enumerable.Range(0,1+167/interval).Select(a=>a*interval))+"\n"+string.Join(",",ScoreHook.notes.Where(x=>x.time<168).Select(x=>x.time)));
            Write($"Trial {id+1:00} casts={used} real hits={ScoreHook.hits} baseDPS={ScoreHook.damage/6} peak={live}, motifs={ScoreHook.notes.Count}");
            Check(ScoreHook.hits>0 && live<120 && ScoreHook.notes.Count>0,"trial failed for gift "+id);
        }finally{
            if(g.ModItem is LavaFang){
                PlayerInput.Triggers.Current.MouseRight=false;
                actor.altFunctionUse=actor.itemTime=actor.itemAnimation=0;
                g.ModItem.CanUseItem(actor);
            }
            T.myPlayer=who;actor.selectedItem=0;n.Center=where;n.life=prior;
            ScoreHook.opponent=null;
            foreach(var p in T.ActiveProjectiles)p.active=false;
        }
    }
}
