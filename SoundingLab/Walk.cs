using System;
using System.IO;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;

namespace SoundingLab;
public sealed partial class Probe {
    void ClickWaypoint(int route,int launch=0){
        var ui=typeof(TideHud);
        var modes=BindingFlags.Static|BindingFlags.NonPublic;
        object Get(string k)=>ui.GetField(k,modes).GetValue(null);
        int prev=T.myPlayer,w=T.screenWidth,h=T.screenHeight,oldX=T.mouseX,oldY=T.mouseY;
        bool oldPressed=T.mouseLeft,wasPicking=actor.mouseInterface;
        void Draw(int x,int y,bool down){
            float z=(float)Get("z");
            T.mouseX=(int)Get("ox")+(int)(x*z);T.mouseY=(int)Get("oy")+(int)(y*z);T.mouseLeft=down;
            device.SetRenderTarget(target);device.Clear(new Color(13,23,26));
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
            try{ui.GetMethod("DrawHud",modes).Invoke(null,null);}
            finally{batch.End();device.SetRenderTarget(null);}
        }
        void Tap(int x,int y){Draw(x,y,false);Draw(x,y,true);}
        try{
            T.myPlayer=0;T.screenWidth=W;T.screenHeight=H;
            ui.GetMethod("Open",modes).Invoke(null,null);
            Draw(10,10,false);Check((bool)Get("open"),"book open");
            if(launch!=0){
                Check((bool)Get("worldChart")&&(int)Get("selected")==route,"resume compass");
                if(launch<0)Tap(440,522);
                Tap(733,518);
                Check((bool)GetPass("Running")&&(bool)GetPass("Offshore")== (launch>0),"depart UI");
                return;
            }
            Tap(332+route/5*142,43);Tap(110+route%5*170,139);
            Check((int)Get("selected")==route,"ui landfall target");
            Tap(777,509);Check((bool)Get("worldChart"),"navigate to chart");
            Draw(671,230,false);
            Tap(99,520);
            Check(!(bool)Get("open")&&(int)typeof(Landfall).GetField("Tracked",LocalStatic)!.GetValue(null)==route,"route marked");
            Draw(10,10,false);
        }finally{
            T.myPlayer=prev;T.screenWidth=w;T.screenHeight=h;
            T.mouseX=oldX;T.mouseY=oldY;T.mouseLeft=oldPressed;actor.mouseInterface=wasPicking;
        }
    }
    void Walk(){
        string mode=Environment.GetEnvironmentVariable("AFTERTIDES_WALK");
        Check(T.worldName=="DriftglassTrail" && mode is "probe" or "save" or "reload" or "local" or "cross" && 
            Path.GetFullPath(T.ActiveWorldFileData.Path).Equals(Path.GetFullPath(Path.Combine(Lab,"Worlds",T.worldName+".wld")),StringComparison.OrdinalIgnoreCase)&& !T.ActiveWorldFileData.IsCloudSave && 
            Netplay.Clients?.Any(c=>c?.Socket?.IsConnected()==true)!=true, "isolated world only");
        const int site=14;
        T.GameViewMatrix=new Terraria.Graphics.SpriteViewMatrix(device);
        T.screenWidth=W;T.screenHeight=H;
        T.myPlayer=255;
        for(int j=0;j<T.combatText.Length;j++)T.combatText[j]??=new CombatText();
        Terraria.GameContent.FontAssets.CombatText=new[]{Supply(font),Supply(font)};
        actor=T.player[0]=new Player();
        actor.whoAmI=0;actor.active=true;actor.dead=actor.ghost=false;
        actor.name="Walkway";actor.direction=-1;actor.ConsumedLifeCrystals=15;actor.ConsumedLifeFruit=20;
        actor.statLife=actor.statLifeMax=actor.statLifeMax2=500;
        actor.Bottom=new Vector2(T.spawnTileX*16+8,T.spawnTileY*16);
        actor.inventory[0]=new Item(ModContent.ItemType<TideAtlas>());
        actor.armor[3]=new Item(ItemID.LightningBoots);
        actor.armor[4]=new Item(ItemID.WingsSolar);
        actor.armor[5]=new Item(ItemID.EmpressFlightBooster);
        var strand=ModContent.GetInstance<Strand>();
        int Marks()=>(int)Call(typeof(Strand),"Marks",3);
        bool Lantern()=>T.recipe.Take(Recipe.numRecipes).First(r=>r.createItem.type==ModContent.ItemType<RosebalconyLantern>()).Conditions.All(c=>c.IsMet());
        int tick=0;double distance=0;
        var origin=actor.Center;
        bool airborne=false;
        void Update(float tx, float ty,bool land=false){
            AdvanceClock(++tick);
            var pt=actor.Center;
            float dx=tx-pt.X,dy=ty-pt.Y;
            float v=actor.velocity.X,vy=actor.velocity.Y;
            int sign=Math.Sign(dx);
            if(Math.Abs(dx)<5)sign=0;
            else if(Math.Sign(v)==sign&&Math.Abs(v*v)*1.25f>Math.Abs(dx)+4)sign=-sign;
            actor.controlRight=sign>0;actor.controlLeft=sign<0;
            actor.controlJump=!land&&dy < -8 + vy*1.8f;
            if(actor.velocity.Y==0&&actor.controlJump&&!actor.releaseJump)actor.controlJump=false;
            actor.controlDown=actor.controlUp=actor.controlUseItem=false;
            T.myPlayer=255;
            actor.Update(0);
            var delta=Vector2.Distance(actor.Center,pt);
            Check(delta<33 && !actor.dead && actor.active,"no warp or death at "+tick);
            if(actor.wings>0&&actor.velocity.Y!=0)airborne=true;
            distance+=delta;
            strand.PostUpdateWorld();
            if(tick%150==0)Write($"FOOT {tick}: {actor.Center/16} vel={actor.velocity} dy={dy:F1} dx={dx:F1} wingtime={actor.wingTime:F1} marks={Marks()}");
        }
        ModContent.GetInstance<Landfall>().PostUpdateWorld();
        for(int i=0;i<30;i++)Update(origin.X,origin.Y,true);
        Check(Landfall.Site(site,out Vector2 goal),"mapped destination");
        Write($"TRAIL {mode}: {Landfall.Place(site)} spawn={origin/16} port={goal/16} marks={Marks()} recipe={Lantern()} stamped={Landfall.Has(site)} worldProgress={Voyage.Progress}");
        Check(!Landfall.Has(site)&&Voyage.Progress==0,"not credited for a passage for finding the lamp");
        ClickWaypoint(site);
        Write("Atlas -> chapter 3 -> 15 -> map -> track -> compass by click frames.");
        if(mode=="reload"){
            Check(Marks()==7&&Strand.Restored(site)&&Lantern(),"discovery survives world reload");
            string code=File.ReadAllText(Log+"DriftglassTrail.port");
            Check(code==goal.ToString(),"same chart address after world reload");
            Write("RELOAD port and lamp recipe confirmed from disk.");return;
        }

        void Sail(int xx,int yy,bool landing,int until=-1){
            var dest=goal+new Vector2(xx*16,yy*16);
            int steps=0;
            while(steps++<1400){
                Update(dest.X,dest.Y,landing);
                if(until>=0&&Marks()==until)break;
                if(until<0&&Math.Abs(actor.Center.X-dest.X)<19&&Math.Abs(actor.Center.Y-dest.Y)<28)break;
            }
            Write($"LEG {xx},{yy} {steps}t actual={actor.Center/16} marks={Marks()} craft={Lantern()}");
            Check(steps<=1400,"route obstructed at "+actor.Center);
        }
        float topY=Math.Min(goal.Y-31*16,origin.Y-38*16);
        int high=(int)((topY-goal.Y)/16);
        if(mode is "local" or "cross"){
            bool field=mode=="cross";
            Check(Marks()==7&&Lantern(),"existing chart");
            // Both trials share this same on-disk world and loadout. Advance the story
            // only in memory: no changes to actor/terrain or victory flags for the actual event.
            for(int j=0;j<=site;j++)Voyage.Record(j);
            var options=Enumerable.Range(0,4).Select(c=>(int)Call(ProgramType("WakeBook"),"For",site,c)).ToArray();
            int seal=Heritage.Seal(site);
            int CountR()=>T.recipe.Take(Recipe.numRecipes).Count(r=>options.Contains(r.createItem.type)&&r.requiredItem.Any(i=>i.type==seal)&&r.Conditions.All(v=>v.IsMet()));
            Check(CountR()==0&&JipAmount(seal)==0,"no off-map refits");
            Sail((int)Math.Round((origin.X-goal.X)/16),high,false);
            Sail(-9,high,false);Sail(-9,0,true);Sail(0,0,true);
            for(int j=0;j<50;j++)Update(goal.X,goal.Y,true);
            Check(Landfall.At(site,actor.Center),"walked to pier");
            var route=ModContent.GetInstance<Crossing>();
            ClickWaypoint(site,field?1:-1);
            Write($"TRAIL-DEPART {mode}: route={ActiveStat("Route")} entered after {distance/16:F1} tiles via chart, both trials share story fixture after boss 15.");
            int k=0;
            while((bool)GetPass("Running")&&k++<5500){
                var mark=C("Sample");string kind=ReadMark(mark,"Kind").ToString();
                Check(kind=="Step","branch choreography");
                float f=(float)ReadMark(mark,"Fraction");
                Vector2 at=(Vector2)ReadMark(mark,"Spot"),sign=(Vector2)ReadMark(mark,"Guide");
                if(f<.57f)at.Y-=120;
                Update(at.X,at.Y,f>=.57f&&Math.Abs(at.Y-goal.Y)<50);
                if(ActiveStat("Elapsed")+1>=(int)ReadMark(mark,"Ticks")-1)
                    Write($"WALTZ step={ActiveStat("Step")} player={actor.Center} goal={at} distance={Vector2.Distance(at,actor.Center):F1}");
                route.PostUpdateEverything();
            }
            int spool=(int)Call(ProgramType("Soundings"),"Spool",site/5);
            Write($"TRAIL-RETURN {mode} ticks={k} faults={ActiveStat("Errors")} stars={(int)C("Stars",site)} stamps={Landfall.Stamps} silks={JipAmount(spool)} seals={JipAmount(seal)} refits={CountR()}");
            Check(k<5500&&Crossing.Completed==1&&(int)C("Stars",site)>0&&Landfall.Has(site)==field&&JipAmount(spool)>=4,"completed route");
            Check(CountR()==(field?3:0)&&JipAmount(seal)==(field?1:0),"refit and reward difference");
            return;
        }
        Check(Marks()==0&&!Lantern(),"blank chart recipe lock");
        Sail((int)Math.Round((origin.X-goal.X)/16),high,false);
        Sail(25,high,false);
        Sail(25,-9,true,2);
        Check(!Lantern(),"one flag insufficient");
        Sail(25,-27,false);
        Sail(-25,-27,false);
        Sail(-25,-9,true,3);
        Check(!Lantern(),"both flags need return");
        Sail(-25,-25,false);
        Sail(-9,-25,false);
        Sail(-9,0,true);
        Sail(0,0,true,7);
        Check(Landfall.At(site,actor.Center)&&Strand.Restored(site)&&Lantern()&&!Landfall.Has(site)&&airborne,"both lookouts and return open lamp, not ferry");
        Write($"TRAIL-PASS travel={distance/16:F1} tiles time={tick/60f:F2}s flags=0/2/3/7 no terrain edits or teleports; all after spawn via Player.Update. Late-equipment fixture, no random encounters.");
        if(mode=="save"){
            actor.active=false;
            File.WriteAllText(Log+"DriftglassTrail.port",goal.ToString());
            Terraria.IO.WorldFile.SaveWorld(false,false);
            Write("Saved dedicated testing world only.");
        }
    }
}