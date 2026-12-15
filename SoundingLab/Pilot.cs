using System;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;
public sealed partial class Probe {
    // Locomotion tests. One starting point per route. Never move entities directly once a run starts.
    void PilotRoutes(Vector2 start,Action<Player> collision, bool single=false) {
        T.myPlayer=255;
        var route=ModContent.GetInstance<Crossing>();route.ClearWorld();
        Write("PILOT input-driven passages, all waypoints must be reached through game motion.");
        var challenges=new List<string>();
        bool Sailing()=> (bool)GetPass("Running");
        for(int id=0;id<20;id++){
            if(id!=0)Voyage.Record(id);
            for(int gale=0;gale<2;gale++){
                T.myPlayer=255;
                if(gale>0&&(int)C("Stars",id)==0)continue;
                bool first=id==0&&gale==0;
                if(!first){
                    foreach(var p in T.ActiveProjectiles)p.active=false;
                    foreach(var v in T.ActiveItems)v.active=false;
                }else{
                    Write("First haul: "+string.Join(" / ",T.item.Where(x=>x.active&&x.ModItem!=null).Select(x=>x.Name+" x"+x.stack)));
                }
                if(!first){
                    actor=T.player[0]=new Player();actor.whoAmI=0;actor.active=true;actor.dead=false;actor.ghost=false;
                    actor.name="Navigator";actor.Center=start;actor.direction=1;
                    actor.ConsumedLifeCrystals=id<2?5:id<5?10:15;
                    actor.ConsumedLifeFruit=id<7?0:20;
                    actor.statLife=actor.statLifeMax=actor.statLifeMax2=100+actor.ConsumedLifeCrystals*20+actor.ConsumedLifeFruit*5;
                    actor.inventory[0]=new Item(ModContent.ItemType<TideAtlas>());
                    actor.selectedItem=1;
                    if(id>=9){actor.armor[0]=new Item(ItemID.ShroomiteHeadgear);actor.armor[1]=new Item(ItemID.ShroomiteBreastplate);actor.armor[2]=new Item(ItemID.ShroomiteLeggings);}
                    else if(id>=4){actor.armor[0]=new Item(ItemID.NecroHelmet);actor.armor[1]=new Item(ItemID.NecroBreastplate);actor.armor[2]=new Item(ItemID.NecroGreaves);}
                    actor.armor[3]=new Item(id<4?ItemID.HermesBoots:ItemID.LightningBoots);
                    actor.armor[4]=new Item(id<5?ItemID.CloudinaBottle:id<10?ItemID.FairyWings:ItemID.WingsSolar);

                }
                int type=(int)Call(ProgramType("WakeBook"),"For",id,1);
                if(!first)actor.inventory[1]=new Item(type);
                var prior=(int)C("Total",id);
                for(int t=0;t<185;t++){
                    actor.controlRight=actor.Center.X<start.X-34;actor.controlLeft=actor.Center.X>start.X+34;
                    actor.controlUseItem=actor.controlJump=false;
                    T.myPlayer=255;actor.Update(0);route.PostUpdateEverything();
                }
                Check((bool)C("Launch",actor,id,gale>0),$"launch under control {id} active={actor.active} dead={actor.dead} center={actor.Center} count={actor.inventory[0].Name} lock={ActiveStat("lockout")} busy={Ask("Busy")}");
                int k=0,stage=-1,side=0,miss=0,defeated=0,carry=0,hold=0;
                float drift=0;string what="";
                if(first&&paceFilm)OpenMovie((lensPrefix??"")+"Motion-B");
                while(Sailing()&&k++<9000&&!actor.dead){
                    AdvanceClock(7200+id*20000+gale*10000+k);
                    var mark=C("Sample");var kind=ReadMark(mark,"Kind").ToString();
                    what=kind;
                    int step=ActiveStat("Step"),t=ActiveStat("Elapsed");
                    float f=(float)ReadMark(mark,"Fraction");
                    float radius=(float)ReadMark(mark,"Radius");
                    bool danger=(bool)ReadMark(mark,"Danger");
                    Vector2 goal=(Vector2)ReadMark(mark,"Spot"),sign=(Vector2)ReadMark(mark,"Guide");
                    if(stage!=step){side=0;stage=step;hold=0;}
                    if(kind=="Scale"){
                        if(ActiveStat(side==0?"Value":"Other")>=146)side=1-side;
                        goal=(Vector2)C("ScalePan",side);
                    }
                    if(kind=="Shadow"&&f>.36f){
                        int lane=new[]{1,-1,2,0,-2}[id==19?step-4:step];
                        goal=(Vector2)C("At",(float)lane,22f);
                    }
                    if(kind=="Step"&&f<.59f)goal.X+=goal.X>sign.X?69:-69;
                    if((kind=="Seam"||kind=="Compass"||kind=="Light")&&(danger||f>.625f))goal.Y-=128;
                    if(kind=="Dock"&&f>=(gale==0?.74f:.69f))goal.Y-=114;
                    if((kind=="Bellows"||kind=="Plant")&&Math.Abs(actor.Center.X-sign.X)<68)goal.Y-=90;
                    bool waitForLight=kind=="Lantern"&&(danger||f>.48f);
                    if(kind=="Guard")goal=start+new Vector2(112*MathF.Sin(k*.034f),0);
                    float dx=goal.X-actor.Center.X,dy=actor.Center.Y-goal.Y;
                    float stop=actor.velocity.X*Math.Abs(actor.velocity.X)*1.37f;
                    int direction=Math.Sign(dx);
                    if(Math.Abs(dx)<13)direction=0;
                    else if(Math.Sign(dx)==Math.Sign(stop)&&Math.Abs(stop)>Math.Abs(dx)+4)direction=-direction;
                    if(waitForLight)direction=0;
                    actor.controlLeft=direction<0;actor.controlRight=direction>0;
                    if(actor.velocity.Y==0&&dy>Math.Max(27,radius*.76f)&&hold<=0)hold=dy>91?17:dy>54?10:4;
                    if(hold>0)hold--;
                    actor.controlJump=hold>0||id>=5&&actor.velocity.Y>-.1f&&dy>13;
                    if(id>=5){
                        if(actor.velocity.Y>2&&dy<-36)actor.controlJump=false;
                        if(actor.velocity.Y==0&&actor.controlJump&&!actor.releaseJump)actor.controlJump=false;
                        if(kind=="Guard"){actor.controlJump=k%85<20;}
                    }
                    actor.controlUseItem=false;
                    T.screenPosition=actor.Center-new Vector2(W/2,H/2);
                    var foe=T.npc.Where(n=>n.active&&n.ModNPC is UndertowShade).OrderBy(n=>Vector2.DistanceSquared(n.Center,actor.Center)).FirstOrDefault();
                    if(foe!=null){
                        var lead=foe.Center-actor.Center+foe.velocity*4;
                        T.mouseX=(int)(lead.X+W/2);T.mouseY=(int)(lead.Y+H/2);
                        actor.controlUseItem=k%3!=0;
                    }
                    T.myPlayer=255;actor.Update(0);
                    foreach(var a in T.ActiveNPCs)if(a.ModNPC is UndertowShade)a.UpdateNPC(a.whoAmI);
                    T.myPlayer=0;
                    try{T.netMode=NetmodeID.SinglePlayer;collision(actor);}
                    finally{T.netMode=NetmodeID.Server;}
                    for(int z=0;z<T.maxProjectiles;z++){
                        var q=T.projectile[z];
                        if(!q.active)continue;
                        try{if(q.hostile)T.netMode=NetmodeID.SinglePlayer;q.Update(z);}
                        finally{T.netMode=NetmodeID.Server;}
                    }
                    T.myPlayer=255;
                    if(foe!=null&&!foe.active)defeated++;
                    if(kind=="Guard"&&foe!=null)carry++;
                    drift=Math.Max(drift,Math.Abs(actor.Center.X-start.X));miss=ActiveStat("Errors");
                    route.PostUpdateEverything();
                    if(gale==0&&Sailing()&&(k==332||k==942||k==1600||k==1830||k==2150||first&&paceFilm&&k%2==0||spriteLens&&k%38==0&&(first||id==7||id==9||id==19))&&typeof(TideWindow).GetMethod("Passage",LocalStatic)!=null)
                        ActorTest(null,k,id,true);
                    if(k%1370==0)Write($"PILOT TRACE {id+1}.{gale} k={k} goal={what} step={stage} dx={dx:F0} dy={dy:F0} fill={ActiveStat("Value")} lower={ActiveStat("Other")} combat={carry} enemies={defeated} wing={actor.wingTime} jump={actor.controlJump} canJump={actor.releaseJump}");
                }
                if(first&&paceFilm)FinishMovie();
                if(Sailing())C("Withdraw",actor);
                bool success=prior<(int)C("Total",id);
                if(single){Check(success&&first,"first crossing under game controls");Write($"First route by movement: {k} ticks, {miss} errors"); return;}
                if(!success)challenges.Add($"{id+1}.{gale} ended in {what} at {stage}");
                Write($"PILOT {id+1:00}.{gale} ok={success} star={C("Stars",id)} k={k} missed={miss} end={what} x={drift:F0} combat={carry} enemies={defeated} life={actor.statLife}");
            }
        }
        Write($"PILOT unsolved={challenges.Count} {string.Join(" | ",challenges)}");
        Check(challenges.Count==0,"unfinished route(s)");
    }
}
