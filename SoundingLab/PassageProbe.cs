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

// Separate diagnostic-only assembly. Never exported with public Aftertides.
public sealed partial class Probe
{
    const BindingFlags LocalStatic=BindingFlags.NonPublic|BindingFlags.Static|BindingFlags.Public;
    static Type ProgramType(string n)=>typeof(TideLord).Assembly.GetType("Aftertides."+n);
    static object Call(Type t,string n,params object[] a)=>t.GetMethod(n,LocalStatic)!.Invoke(null,a);
    static object C(string method,params object[] args)=>Call(typeof(Crossing),method,args);
    static object GetPass(string key)
    {
        var t=typeof(Crossing);
        return t.GetProperty(key,LocalStatic)?.GetValue(null)??t.GetField(key,LocalStatic)!.GetValue(null);
    }
    static int ActiveStat(string k)=>(int)GetPass(k);
    static object ReadMark(object o,string n)=>o.GetType().GetProperty(n)!.GetValue(o);
    readonly HashSet<int> recorded=new();
    void RecordScene(int i,int k)
    {
        if(device==null||font==null||recorded.Contains(i))return;
        if(i is 4 or 9 or 11 or 17&&ActiveStat("Step")<1)return;
        if(i is 2 or 5){if(k<72)return;}else if(k<88||ActiveStat("Elapsed")<8)return;
        int orig=T.myPlayer,w=T.screenWidth,h=T.screenHeight;
        T.myPlayer=0;T.screenWidth=W;T.screenHeight=H;
        device.SetRenderTarget(target);
        device.Clear(new Color(21,38,58));
        batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
        T.screenPosition=(Vector2)GetPass("Center")-new Vector2(W*.5f,H*.64f);
        TideWindow.Passage(batch,W,H,T.screenPosition,i,k/60f,1);
        C("DrawWaters",batch,T.screenPosition);
        foreach(var n in T.ActiveNPCs)if(n.ModNPC is UndertowShade)
            n.ModNPC.PreDraw(batch,T.screenPosition,Color.White);
        Call(typeof(TideHud),"DrawVoyage",W,H);
        Save($"Sail_{i+1:00}");
        T.myPlayer=orig;T.screenWidth=w;T.screenHeight=h;
        recorded.Add(i);
    }
    void CheckPassageJournal()
    {
        if(device==null||font==null)return;
        int orig=T.myPlayer,w=T.screenWidth,h=T.screenHeight;
        var t=typeof(TideHud);
        void Set(string k,object v)=>t.GetField(k,LocalStatic)!.SetValue(null,v);
        try{
            T.myPlayer=0;T.screenWidth=W;T.screenHeight=H;T.mouseX=T.mouseY=0;T.mouseLeft=false;
            Call(t,"Open");Set("passage",true);Set("worldChart",false);Set("outfitting",false);
            for(int i=0;i<20;i++){
                Set("chapter",i/5);Set("selected",i);Set("tempest",i%2==1);
                device.SetRenderTarget(target);device.Clear(new Color(9,18,34));
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                Call(t,"DrawHud");
                Save($"Logbook_{i+1:00}");
                Set("worldChart",true);
                for(int part=0;part<2;part++){
                    Set("outfitting",part==1);Set("school",i%4);Set("readPart",part==1?i%5:0);
                    device.SetRenderTarget(target);device.Clear(new Color(9,18,34));
                    batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);
                    Call(t,"DrawHud");
                    Save((part==0?"Landfall_":"Patterns_")+(i+1).ToString("00"));
                }
                Set("worldChart",false);Set("outfitting",false);
            }
        }finally{
            Set("open",false);Set("held",false);Set("passage",false);T.myPlayer=orig;T.screenWidth=w;T.screenHeight=h;
        }
    }
    void Crossings()
    {
        var system=ModContent.GetInstance<Crossing>();system.ClearWorld();
        var coast=ModContent.GetInstance<Landfall>();coast.ClearWorld();
        actor.dead=actor.ghost=false;actor.active=true;actor.velocity=Vector2.Zero;
        actor.inventory[0]=new Item(ModContent.ItemType<TideAtlas>());actor.selectedItem=0;
        var start=new Vector2(T.spawnTileX*16,90*16);actor.Center=start;
        actor.statLife=actor.statLifeMax=actor.statLifeMax2=500;
        Check(!(bool)C("Launch",actor,20,false),"no undefined route");
        Check(!(bool)C("Launch",actor,0,true),"no skip to gale");
        Check((bool)C("Launch",actor,0,false),"first launch");
        Check(!(bool)C("Launch",actor,0,false)&&!(bool)Ask("TryCall",actor,0),"other boss or event during crossing");
        using var prefix=new MemoryStream();
        using(var bx=new BinaryWriter(prefix,System.Text.Encoding.UTF8,true))system.NetSend(bx);
        prefix.Position=0;
        using(var reader=new BinaryReader(prefix))system.NetReceive(reader);
        Check(ActiveStat("Elapsed")==-66,"signed start clock");
        C("Withdraw",actor);Check(Crossing.Completed==0&&!(bool)GetPass("Running"),"abandon without reward");
        system.ClearWorld();
        Check((bool)C("Launch",actor,5,false),"launch for timeout");
        actor.dead=true;for(int j=0;j<145;j++)C("Advance");actor.dead=false;
        Check(!(bool)GetPass("Running")&&Crossing.Completed==0,"empty event cleanup");system.ClearWorld();
        int charted=0;
        for(int hard=0;hard<=2;hard++)for(int i=0;i<20;i++){
            bool field=hard==2,storm=hard==1||field&&(i&1)==1;
            actor.Center=start;actor.velocity=Vector2.Zero;
            if(field){
                if(!Landfall.Site(i,out var wharf)){Write($"Landfall {i+1:00} unavailable.");continue;}
                charted++;
                Check(Landfall.SafeLanding(actor,wharf),"safe landing at "+i+" "+wharf+" player="+actor.width+"x"+actor.height);
                Check(!Landfall.Has(i)&&!Landfall.CanFerry(actor,i),"need first visit for "+i);
                actor.Center=wharf;
                Write($"Landfall {i+1:00} {Landfall.Area(i)} {Landfall.Place(i)} x={(int)wharf.X/16} y={(int)(wharf.Y+21)/16}");
            }
            int seals=JipAmount(Heritage.Seal(i));
            for(int j=0;j<101;j++)system.PostUpdateEverything();
            if(field){
                var home=actor.Center;
                actor.Center+=new Vector2(176,0);
                Check(!Crossing.StartFrom(actor,i,storm,true)&&!(bool)GetPass("Running"),"remote start denied "+i);
                actor.Center=home;
            }
            Check(Crossing.StartFrom(actor,i,storm,field),"launch "+i+" hard="+hard);
            Check((bool)GetPass("Offshore")==field,"mode "+i);
            if(field)FieldSnapshot(system,i);
            int keep=(int)C("Total",i),k=0,cleared=0;
            var kinds=new HashSet<string>();
            while((bool)GetPass("Running")&&k++<9000){
                var mark=C("Sample");var kind=ReadMark(mark,"Kind").ToString();kinds.Add(kind);
                Vector2 at=(Vector2)ReadMark(mark,"Spot"),guide=(Vector2)ReadMark(mark,"Guide");
                bool exposed=(bool)ReadMark(mark,"Danger")||(float)ReadMark(mark,"Fraction")>.65f;
                if((kind is "Compass" or "Light" or "Seam")&&exposed)at+=new Vector2(0,-108);
                if(kind=="Dock"&&(float)ReadMark(mark,"Fraction")>=.735f)at.Y-=65;
                if((kind is "Plant" or "Bellows")&&Vector2.Distance(at,guide)<32)at.Y-=85;
                if(kind=="Step"&&(float)ReadMark(mark,"Fraction")<.77f)at.Y-=160;
                if(kind=="Scale"){
                    int lower=ActiveStat("Value")<ActiveStat("Other")?0:1;
                    at=(Vector2)C("ScalePan",lower);
                }
                // This old suite is a mechanic sweep, not a traversal proof. The vane
                // responds to an upward pass and needs a released latch between presses.
                // The separate BranchWalk suite covers real input and movement.
                actor.velocity=Vector2.Zero;
                if(kind=="Vane"){
                    if(ActiveStat("Marker")>=0){at.Y+=73;}
                    else {at.Y+=7;actor.velocity.Y=-2.8f;}
                }
                actor.Center=at;
                if(hard==0)RecordScene(i,k);
                foreach(var n in T.ActiveNPCs)if(n.ModNPC is UndertowShade){
                    n.ModNPC.AI();n.ModNPC.FindFrame(64);
                    Check(n.lifeMax>0&&float.IsFinite(n.Center.X+n.Center.Y),"sentry stats");
                    if(n.ai[1]>=69){
                        n.playerInteraction[0]=true;n.lastInteraction=0;n.life=0;n.checkDead();cleared++;
                    }
                }
                C("Advance");
            }
            int rank=(int)C("Stars",i),lost=ActiveStat("Errors");
            Write($"Crossing {i+1:00} gale={hard} ticks={k} missed={lost} medal={rank} sentries={cleared} tasks={string.Join("/",kinds)}");
            Check(k<9000&&(int)C("Total",i)==keep+1&&rank>0,"crossing "+i);
            Check(rank==(hard==0?2:3),"port medal "+i);
            Check(Landfall.Has(i)==field,"field-only passport "+i);
            if(field)Check(JipAmount(Heritage.Seal(i))==seals+(storm?2:1),"field payment "+i);
            else Check(JipAmount(Heritage.Seal(i))==seals,"local passage wrote seals "+i);
            int type=(int)Call(ProgramType("Soundings"),"Spool",i/5);
            Check(T.item.Any(v=>v.active&&v.type==type&&v.stack>=4)||actor.HasItem(type),"passage material "+i);
        }
        var tag=new TagCompound();system.SaveWorldData(tag);system.ClearWorld();system.LoadWorldData(tag);
        Check(Crossing.Completed==20&&Crossing.Gold==20,"20 route records");
        using var saved=new MemoryStream();
        using(var bx=new BinaryWriter(saved,System.Text.Encoding.UTF8,true))system.NetSend(bx);
        system.ClearWorld();saved.Position=0;
        using(var reader=new BinaryReader(saved))system.NetReceive(reader);
        Check(Crossing.Completed==20&&Crossing.Gold==20,"route net records");
        ChartRoundtrip(coast,charted);
        CheckPassageJournal();
        Write("20 fair + 20 gale scripted route solutions, interlock, empty crew, abandon, save, net and medal PASS. Position solver; not a human playthrough.");
    }
    void IsletChecks()
    {
        var ship=ModContent.GetInstance<IsletPost>();
        var hand=actor.GetModPlayer<PostHand>();
        bool wasDay=T.dayTime;int tests=0;
        void Wait(int steps){for(int i=0;i<steps;i++)hand.PostUpdate();}
        try{
            for(int j=0;j<4;j++){
                var origin=IsletPost.Origin(j);
                if(origin==default){Write("No natural station in this world: "+j);continue;}
                bool Bell(int k)=>IsletPost.Visit(actor,origin.X+1+k*3,origin.Y+5);
                actor.Center=new Vector2((origin.X+4.5f)*16,(origin.Y+5)*16);
                for(int d=0;d<2;d++){
                    int tune=2*j+d;T.dayTime=d==0;
                    Wait(16);
                    Check(Bell(1),"post interaction "+tune);Check(!Bell(1),"post click debounce");
                    Wait(IsletPost.PreviewTicks(tune)+5);
                    var notes=IsletPost.Phrase(tune);
                    if(d==0){
                        Check(Bell((notes[0]-'0'+1)%3),"wrong bell feedback");
                        Wait(10);Check(!IsletPost.Has(tune),"wrong bell gains nothing");
                    }
                    foreach(var note in notes){
                        Check(Bell(note-'0'),"reply "+tune+" "+note);Wait(12);
                    }
                    Check(IsletPost.Has(tune),"postmark "+tune);tests++;
                    PostalCanvas(origin,j,d);
                    Write($"Postal {j} x={origin.X} y={origin.Y} {(d==0?"sun":"moon")} phrase {notes} OK.");
                }
            }
        }finally{T.dayTime=wasDay;}
        var data=new TagCompound();ship.SaveWorldData(data);ship.ClearWorld();ship.LoadWorldData(data);
        Check(IsletPost.Stamps==tests,"postmark persistent");
        using var buffer=new MemoryStream();
        using(var b=new BinaryWriter(buffer,System.Text.Encoding.UTF8,true))ship.NetSend(b);
        ship.ClearWorld();buffer.Position=0;using(var reader=new BinaryReader(buffer))ship.NetReceive(reader);
        Check(IsletPost.Stamps==tests,"postmark network");
        Write($"Natural sky post challenges solved: {tests}/8; save and net successful.");
    }
}
