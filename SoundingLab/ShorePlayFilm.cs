using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;
namespace SoundingLab;

// Separate from the unbroken visitor takes. Real authored world bytes, a
// second local observer and a native keyboard walk. This rig neither equips
// a book nor presses a mod key. It cannot write to a live player's world.
public sealed partial class Probe
{
    void ArchivePlayers(byte[][] games,ShoreBook archive,WildTake reel,Vector2 origin,Action clear,Action<int,int,ushort> block)
    {
        var flags=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        var sites=typeof(ShoreBook).GetField("sites",LocalStatic)!;
        var instrument=typeof(ShoreHand).GetField("Yard",flags)!;
        object Prop(object value,string name)=>value.GetType().GetProperty(name,flags)!.GetValue(value);
        for(int chapter=12;chapter<=13;chapter++){
            var memory=games[chapter-12];
            clear();
            for(int x=-39;x<=39;x++)block(x,2,TileID.Stone);
            archive.ClearWorld();JipRead(memory,archive.NetReceive,"read a real race or melody");
            object row=((Array)sites.GetValue(null))!.GetValue(chapter)!;
            var pin=(Vector2)Prop(row,"A");
            bool race=chapter==12;
            int floor=(int)((origin.Y+21)/16);
            var corridor=new Rectangle((int)(origin.X/16)-39,floor-8,79,23);
            actor=JipPlayer(0,race?"Listener":"Foot pianist",new Vector2(pin.X-181,floor*16-21),false);
            actor.statLife=actor.statLifeMax=actor.statLifeMax2=100;
            Check(!actor.HasItem(ModContent.ItemType<TideAtlas>()),"playing doesn't require a book");
            var hand=actor.GetModPlayer<ShoreHand>();
            float step=0,high=0;int f=0,live=0,peak=0,start=-1,finish=-1,result=0,lead=0;
            string state="Off",score="";
            var notes=new List<string>();var pads=new List<int>();var times=new List<int>();
            var fx=ProgramType("TideFX");
            var b=(Vector2)Prop(row,"B");int jumpAt=-1;
            int entry=184000+(chapter-12)*1200;
            T.time=13000;T.dayTime=true;Call(fx,"Reset");
            reel.Begin("WildPlay",race?"pace13":"song14");
            void Tick(int side=0,bool leap=false){
                int k=entry+f;
                Check(f<912,"unresponsive floor "+state+" "+score);
                AdvanceClock(k);T.time++;
                var from=actor.Center;
                T.screenPosition=from-new Vector2(W/2,H/2);
                actor.controlLeft=side<0;actor.controlRight=side>0;
                actor.controlJump=leap;actor.controlUseItem=false;
                actor.Update(0);
                float distance=Vector2.Distance(from,actor.Center);
                step=Math.Max(distance,step);high=Math.Max(high,(floor*16-21)-actor.Center.Y);
                Check(distance<12&&actor.active&&!actor.dead&&actor.statLife==100,"physical steps only");
                int tone=(int)Call(typeof(ShoreBook),"StepYard",hand);
                object yard=instrument.GetValue(hand);
                state=Prop(yard,"State").ToString();
                if(tone>0){
                    var marker=f+":"+tone;
                    int elapsed=(int)Prop(yard,"Elapsed");
                    if(race){
                        if(state=="Running")start=f;
                        if((bool)Prop(yard,"LastStep")){
                            finish=f;result=elapsed;lead=(int)Prop(yard,"Difference");
                        }
                    }else{
                        int key=(int)Prop(yard,"Key");
                        int pitch=(int)Call(ProgramType("ShoreWalk"),"Tone",(int)(byte)Prop(row,"Mood"),key);
                        Check(key>=0&&key<=4&&tone==1+pitch*2&&actor.velocity.Y==0f,
                            "played note must come from a grounded step on the signed tune");
                        pads.Add(key);score+=key;times.Add(f);
                    }
                    notes.Add(marker);
                }
                if(VisitDraw(chapter,actor.Center,pin,corridor,reel,k,archive,ref peak))live++;
                f++;
            }
            void Walk(float x){
                for(int j=0;j<232;j++){
                    float dx=pin.X+x-actor.Center.X,v=actor.velocity.X;
                    if(Math.Abs(dx)<6&&Math.Abs(v)<.24f&&actor.velocity.Y==0f&&
                       Math.Abs(actor.Bottom.Y-floor*16)<.8f)return;
                    int sign=Math.Sign(dx);
                    int side=Math.Abs(dx)<3.2f?0:dx*v>0&&v*v*1.29f>Math.Abs(dx)+3?-sign:sign;
                    Tick(side);
                }
                throw new Exception($"walk to {x}px; actual {actor.Center-pin} {actor.velocity} {state}");
            }
            void Stay(int ticks){for(int k=0;k<ticks;k++)Tick();}
            try{
                Walk(race?0:-76);Stay(30);
                if(race){
                    Check(state=="Set"&&notes.Count==1,"hold the first flag "+state);
                    Walk((b.X-pin.X)*.5f);Stay(11);
                    Walk(b.X-pin.X);Stay(94);
                    Write($"SHORE PLAY pace {f}t launch={start} finish={finish} elapsed={result} diff={lead}t voices={string.Join(',',notes)}");
                    Check(start>=0&&finish>start&&result==finish-start+1&&notes.Count==3&&Math.Abs(lead)<=30,
                        "start, match both watches and finish without a button");
                }else{
                    Check(state=="Playing"&&score=="0","hold at the left key: "+state+" "+score);
                    Walk(76);Stay(11);Walk(-76);Stay(18);
                    Check(score=="012343210","melody and retrograde "+score);
                    jumpAt=f;
                    for(int k=0;k<13;k++)Tick(1,true);
                    Walk(0);Stay(20);Walk(76);Stay(39);
                    Write($"SHORE PLAY song {f}t keys={score} leap={jumpAt} height={high:0.00}px voices={string.Join(',',notes)}");
                    Check(high>34&&score.StartsWith("0123432102")&&score.EndsWith("234"),
                        "cleared the next pad by jumping: "+score);
                    Check(times.Zip(times.Skip(1),(a,z)=>z-a).Min()>=7,"minimum retrigger length");
                    Check(state=="Playing","instrument sounding when the guest arrives");
                    EnterScene(ModContent.NPCType<Fugue>(),lead=>{
                        Check((int)Call(typeof(ShoreBook),"StepYard",hand)==0&&
                            Prop(instrument.GetValue(hand),"State").ToString()=="Off","leave the keyboard to the boss");
                    });
                    Check((int)Call(typeof(ShoreBook),"StepYard",hand)==0&&
                          Prop(instrument.GetValue(hand),"State").ToString()=="Waiting","wait for a new deliberate step");
                    Write("SHORE VISITOR STAGE PASS: live keyboard -> silent on Fugue -37 -> new hold, no stale chime.");
                }
                Check(live==f&&memory.SequenceEqual(JipBytes(archive.NetSend)),"silent world, visible instrument");
                Write($"SHORE PLAY {chapter+1:00} {f} native ticks, all visible; peak step {step:0.00}px, peak FX {peak}, world bytes stable.");
            }finally{reel.End();actor.active=false;}
        }
    }
}
