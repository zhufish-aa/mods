using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Terraria.GameInput;
using Microsoft.Xna.Framework;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;

public sealed partial class Probe {
    void Spar(){
        if(!File.Exists(Lab+@"\qa-live.flag"))return;
        try {
            for(int i=0;i<20;i++) WholeFight(i);
            for(int i=0;i<20;i++)Check(ReefLedger.Wins(i)==2,"damage-only victory "+i);
        }finally{
            T.myPlayer=255;
        }
    }
    void WholeFight(int id){
        var home=new Vector2(T.spawnTileX*16,115*16);
        actor.Center=home;actor.velocity=Vector2.Zero;actor.statLife=500;actor.dead=false;actor.active=true;
        actor.selectedItem=0;
        foreach(var q in T.ActiveProjectiles)q.active=false;
        actor.GetModPlayer<Navigator>().ResetEffects();
        T.myPlayer=255;
        Check((bool)Ask("TryCall",actor,id),"live call "+id);
        NPC foe=T.npc.First(n=>n.active&&n.ModNPC is TideLord);
        var prior=ReefLedger.Wins(id);
        int full=foe.lifeMax;
        int gift=id switch{0=>-1,1 or 2=>0,3 or 4=>1,5=>4,6 or 7=>5,8=>6,9=>8,10=>9,11 or 12=>10,13=>12,14=>13,15=>14,16=>14,17 or 18=>16,_=>18};
        var item=actor.inventory[1]=new Item(gift<0?ItemID.AmethystStaff:Id("Tool",gift)); actor.selectedItem=1;
        var source=new EntitySource_ItemUse_WithAmmo(actor,item,0);
        bool fang=item.ModItem is LavaFang;
        int interval=fang?76:item.useTime;
        var observed=0;int k=0,peak=0,casts=0;
        ScoreHook.Reset(foe);
        for(;k<48000&&foe.active;k++){
            ScoreHook.tick=k;
            actor.slotsMinions=0;actor.numMinions=0;Array.Clear(actor.ownedProjectileCounts);
            actor.immune=true;actor.immuneTime=60;
            Vector2 next=home+new Vector2(269*MathF.Sin(k*.0182f),125*MathF.Cos(k*.0246f));
            actor.velocity=next-actor.Center;actor.Center=next;
            T.myPlayer=255;
            foe.UpdateNPC(foe.whoAmI);
            observed|=1<<(int)foe.ai[1];
            T.myPlayer=0;
            T.screenPosition=actor.Center-new Vector2(640,370);
            if(fang){
                PlayerInput.Triggers.Current.MouseRight=k%interval<48;
                T.mouseX=(int)(foe.Center.X-T.screenPosition.X);
                T.mouseY=(int)(foe.Center.Y-T.screenPosition.Y);
            }
            if(k%interval==0){
                Vector2 d=foe.Center-actor.Center;
                float lead=Math.Min(d.Length()/item.shootSpeed,22f);
                var delta=(d+foe.velocity*lead*.75f);
                T.mouseX=(int)(delta.X+640);T.mouseY=(int)(delta.Y+370);
                int multiplier=id switch{<5=>1,<10=>2,10=>4,_=>3};
                if(fang)actor.altFunctionUse=2;
                if(gift<0)Projectile.NewProjectile(source,actor.Center,delta.SafeNormalize(Vector2.UnitY)*item.shootSpeed,item.shoot,item.damage,item.knockBack,0);
                else item.ModItem.Shoot(actor,source,actor.Center,delta.SafeNormalize(Vector2.UnitY)*item.shootSpeed,item.shoot,item.damage*multiplier,item.knockBack);
                casts++;
            }
            int live=0;
            for(int q=0;q<T.maxProjectiles;q++){
                var p=T.projectile[q];if(!p.active)continue;
                T.myPlayer=p.hostile?255:0;
                p.Update(q); live++;
            }
            peak=Math.Max(peak,live);
            Check(!actor.dead&&float.IsFinite(foe.Center.X+foe.Center.Y),"simulation "+id);
        }
        if(fang){
            PlayerInput.Triggers.Current.MouseRight=false;
            actor.altFunctionUse=actor.itemTime=actor.itemAnimation=0;
        }
        T.myPlayer=255;actor.immune=false;actor.immuneTime=0;
        bool won=ReefLedger.Wins(id)>prior;
        Write($"Continuous {id+1:00}: frames={k} health={full}->{foe.life} hits={ScoreHook.hits} casts={casts} peak={peak} phases={observed} won={won}");
        if(!won){foe.active=false;ScoreHook.Reset(null);return;}
        Check(observed==(id==19?15:id>=10?7:3),"live phases "+id);
        ScoreHook.Reset(null);
    }
}
