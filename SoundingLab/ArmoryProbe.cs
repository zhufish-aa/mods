using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;
using Terraria.DataStructures;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

public sealed partial class Probe
{
    readonly HashSet<int> newTypes=new();
    readonly List<string> failedKinds=new();
    void ArmoryTrials(int id,NPC n)
    {
        int old=T.myPlayer,full=n.lifeMax,left=n.life,defense=n.defense;
        Vector2 place=n.Center;
        var item=actor.inventory[1];
        try{
            T.myPlayer=0;
            actor.Center=new Vector2(T.spawnTileX*16,90*16);actor.velocity=Vector2.Zero;
            actor.selectedItem=1;actor.maxMinions=1;
            T.screenPosition=actor.Center-new Vector2(474,392);
            // Preserve the real hurtbox, but give the test target a large health buffer.
            n.life=n.lifeMax=1500000;n.velocity=Vector2.Zero;
            var book=ProgramType("WakeBook");int holes=0,refrainCount=0;
            for(int school=0;school<4;school++){
                int type=(int)Call(book,"For",id,school);
                Check(type>0&&newTypes.Add(type),"distinct school entry "+id+":"+school);
                if(type==Id("Tool",id)){holes++;continue;}
                int slot=id*4+school;
                var g=actor.inventory[1]=new Item(type);
                Check(g.ModItem is WakeArt&&((WakeArt)g.ModItem).Slot==slot,"school identity "+slot);
                var recipes=T.recipe.Take(Recipe.numRecipes).Where(r=>r.createItem.type==type).ToList();
                Check(recipes.Count>0&&recipes.Any(r=>r.requiredItem.Any(x=>x.type==Id("Material",id/5))&&r.requiredItem.Any(x=>x.type==(int)Call(book,"Mat",id/5))),"source route "+type);
                Check(!g.Name.StartsWith("Mods."),"missing name "+type);
                bool can=g.ModItem.AltFunctionUse(actor);
                Check(can==(bool)Call(book,"HasRefrain",slot),"alternate binding "+slot);
                if(can)refrainCount++;
                for(int variation=0;variation<=(can?1:0);variation++){
                    actor.altFunctionUse=2*variation;
                    actor.statMana=actor.statManaMax2=400;
                    n.Center=actor.Center+(school==0||variation==1&&slot is 18 or 30 or 62?new Vector2(98,-4):new Vector2(260,-24));n.velocity=Vector2.Zero;n.life=n.lifeMax;
                    Array.Fill(n.oldPos,n.position);
                    T.mouseX=(int)(n.Center.X-T.screenPosition.X);T.mouseY=(int)(n.Center.Y-T.screenPosition.Y);
                    foreach(var p in T.ActiveProjectiles)p.active=false;
                    actor.slotsMinions=actor.numMinions=0;
                    var source=new EntitySource_ItemUse_WithAmmo(actor,g,0);
                    var v=(n.Center-actor.Center).SafeNormalize(Vector2.UnitX)*g.shootSpeed;
                    ScoreHook.Reset(n);int peak=0,used=0,seen=0;
                    bool captured=false;
                    for(int k=0;k<360;k++){
                        AdvanceClock(10000+slot*800+variation*400+k);
                        ScoreHook.tick=k;
                        actor.slotsMinions=0;actor.numMinions=0;Array.Clear(actor.ownedProjectileCounts);
                        if(k==0||k%g.useTime==0&&school!=3){
                            used++;g.ModItem.Shoot(actor,source,actor.Center,v,g.shoot,g.damage,g.knockBack);
                        }
                        if(n.immune[0]>0)n.immune[0]--;
                        int count=0;
                        for(int q=0;q<T.maxProjectiles;q++){
                            var p=T.projectile[q];if(!p.active||p.ModProjectile is not WakeFigure)continue;
                            if(k==0&&school!=3)Check((((int)p.ai[1])&4096)==4096*variation,"wire format "+slot);
                            count++;p.Update(q);
                            Check(float.IsFinite(p.Center.X+p.Center.Y+p.velocity.X+p.velocity.Y),"nonfinite shot "+slot);
                            if(p.active)seen++;
                        }
                        peak=Math.Max(peak,count);
                        if(device!=null&&maps.ContainsKey("Armory/Ciphers")&&count>0&&(k==8||k==46||k==117||(!captured&&ScoreHook.hits>0))){
                            DrawNewTrial(n,slot,k,variation);if(ScoreHook.hits>0)captured=true;
                        }
                    }
                    Write($"{(variation==0?"School":"Refrain")} {id+1:00}/{school} {g.ModItem.Name} alt={variation} uses={used} real hits={ScoreHook.hits} rawDPS={ScoreHook.damage/6} peak={peak} alive={seen} defense={defense}");
                    if(ScoreHook.hits<=0||n.life>=n.lifeMax||peak>30||seen<10)failedKinds.Add($"{id+1:00}/{school} {g.ModItem.Name} alt={variation}");
                    if(g.buffType>0)actor.ClearBuff(g.buffType);
                }
                actor.altFunctionUse=0;
            }
            Check(refrainCount==1,"one variant per boss "+id);
            Check(holes==1,"guaranteed gift "+id);
        }finally{
            n.Center=place;n.lifeMax=full;n.life=left;n.defense=defense;ScoreHook.opponent=null;
            foreach(var p in T.ActiveProjectiles)p.active=false;
            T.myPlayer=old;actor.selectedItem=0;actor.inventory[1]=item;
        }
    }
    void DrawNewTrial(NPC n,int slot,int tick,int variant)
    {
        Color col=Color.White;
        device.SetRenderTarget(target);
        device.Clear(new Color(17,33,55));
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
        TideWindow.Paint(batch,W,H,T.screenPosition,slot/4,1,3.8f+tick/60f,1,0);
        n.ModNPC.FindFrame(FrameHeight(n.ModNPC.Name));n.ModNPC.PreDraw(batch,T.screenPosition,col);
        foreach(var p in T.ActiveProjectiles)if(p.ModProjectile is WakeFigure figure)figure.PreDraw(ref col);
        Save($"{(variant==0?"Art":"Refrain")}_{slot:00}_{tick:000}");
    }
}
