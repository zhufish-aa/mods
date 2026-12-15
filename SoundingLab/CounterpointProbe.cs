// Optional SoundingLab partial for the ISOLATED dedicated test world only.
// Copy into the lab, not Aftertides. Call TestCounterpoint(n) in Probe.Test(int i)
// immediately after the initial live summon, before the regular phase sweep.
// This tests the real host, hit and wire paths with synthetic movement, NOT human play.
using System;
using System.IO;
using System.Reflection;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Aftertides;
using T = Terraria.Main;

namespace SoundingLab;
public sealed partial class Probe
{
    void TestCounterpoint(NPC n)
    {
        if (!T.dedServ || T.netMode != NetmodeID.Server || !T.worldName.StartsWith("Driftglass", StringComparison.Ordinal))
            throw new InvalidOperationException("Isolated server only.");
        var lord = (TideLord)n.ModNPC;
        int id = lord.Index;
        var type = typeof(TideLord);
        const BindingFlags ins = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
        const BindingFlags cls = BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public;
        var shape = type.Assembly.GetType("Aftertides.Counterphrase")!;
        var step = type.GetMethod("ChoirStep", ins)!.CreateDelegate<Action>(lord);
        var reset = type.GetMethod("ChoirReset", ins)!.CreateDelegate<Action>(lord);
        object Snapshot() => type.GetProperty("Phrase", ins)!.GetValue(lord)!;
        int Count(string name) => (int)type.GetProperty(name, ins)!.GetValue(lord)!;
        object Field(object obj, string name) => shape.GetField(name, ins)!.GetValue(obj)!;
        object AskNote(object obj, string name, params object[] args) => shape.GetMethod(name, ins)!.Invoke(obj, args)!;
        void CheckWire(object state)
        {
            using var packet = new MemoryStream();
            using (var w = new BinaryWriter(packet, System.Text.Encoding.UTF8, true)) lord.SendExtraAI(w);
            Check(packet.Length == (Count("ChoirStage") == 0 ? 1 : 20), "counterpoint packet size");
            packet.Position = 0;
            using var r = new BinaryReader(packet, System.Text.Encoding.UTF8, true);
            var copy = shape.GetMethod("ReadFrom", cls)!.Invoke(null, new object[]{ r })!;
            Check(packet.Position == packet.Length, "trailing phrase bytes");
            foreach (var k in new[]{ "Part", "Player", "Age", "Beat", "Master", "Side", "Gravity", "Movement", "Origin", "Axis" })
                if (Count("ChoirStage") != 0 || k == "Part") Check(Field(state,k).Equals(Field(copy,k)), "phrase packet "+k);
            packet.Position = 0;
            lord.ReceiveExtraAI(r);
            Check(packet.Position == packet.Length, "authority did not consume extra AI");
        }
        int hp=n.life, targetBefore=n.target, lifeBefore=actor.statLife;
        float t0=n.ai[0], t1=n.ai[1], g=actor.gravDir;
        bool noDamage=n.dontTakeDamage, sync=n.netUpdate;
        var at=n.Center; var start=actor.Center; var moving=actor.velocity;
        int wins=Count("ChoirWins"), starts=Count("ChoirStarts");
        var paper = new Vector2(T.spawnTileX*16, 110*16);
        int passes=0, frames=0;
        void Play(int phase, int mode)
        {
            reset();
            n.life=mode==3 ? 1 : hp;
            n.ai[1]=phase;
            n.target=actor.whoAmI;
            n.Center=paper+new Vector2(-302,-137);
            n.dontTakeDamage=false;
            actor.Center=paper;actor.velocity=Vector2.Zero;actor.statLife=500;actor.gravDir=1;
            int old=Count("ChoirWins");
            int before=Count("ChoirStarts");
            int cycle=1;
            for (;cycle<=870 && Count("ChoirStage")==0; cycle++) { n.ai[0]=cycle; step(); }
            if (!T.expertMode && !T.masterMode)
            {
                Check(Count("ChoirStarts")==before && Count("ChoirStage")==0 && n.life==hp,"classic should be silent");
                CheckWire(Snapshot());
                return;
            }
            Check(Count("ChoirStarts")==before+1,"counterpoint failed to issue "+id+"."+phase);
            int part=-1, transitions=0, lastBeat=-1;
            for (int k=0;k<350;k++)
            {
                int stage=Count("ChoirStage");
                var q=Snapshot();
                int age=(int)Field(q,"Age"), beat=(int)Field(q,"Beat");
                string name=Field(q,"Part").ToString();
                if (stage!=part || beat!=lastBeat)
                {
                    part=stage;lastBeat=beat;
                    ++transitions;CheckWire(q);
                }
                if (name=="Won"||name=="Missed"||name=="Off") break;
                if (mode == 1 && k == 15 && device!=null && maps.ContainsKey("Counterpoint/Inlays") &&
                    (id==0 || id==7 || id==12 || id==18 || id==19 && phase==3))
                {
                    var screen=actor.Center-new Vector2(W/2,H/2);
                    device.SetRenderTarget(target); device.Clear(new Color(12,28,43));
                    batch.Begin(Microsoft.Xna.Framework.Graphics.SpriteSortMode.Deferred,
                        Microsoft.Xna.Framework.Graphics.BlendState.AlphaBlend,
                        Microsoft.Xna.Framework.Graphics.SamplerState.PointClamp,null,null);
                    TideWindow.Paint(batch,W,H,screen,id,phase,k/60f,1,0);
                    lord.PreDraw(batch,screen,Color.White);
                    type.Assembly.GetType("Aftertides.CounterpointInk")!.GetMethod("Paint",cls)!
                        .Invoke(null,new object[]{batch,screen,W,H});
                    if(font!=null)ShowDial(n);
                    Save($"Counterpoint_{id+1:00}_{phase}_{T.GameMode}");
                }
                Vector2 goal=actor.Center;
                if (mode==2) goal.X+=160;
                if (mode is 1 or 3)
                    switch (name)
                    {
                        case "Catch":goal=(Vector2)AskNote(q,"FloatAt",id,age+1);break;
                        case "Land":goal=(Vector2)AskNote(q,"Landing",id);break;
                        case "Gate":case "Bend":
                        {
                            var args=new object[]{id,1,age+1,null,null,null};
                            AskNote(q,"Gate",args);
                            goal=(Vector2)args[3]+(Vector2)args[4]*60;
                            break;
                        }
                        case "Write":goal.X+=7;break;
                        case "Mirror":case "Reprise":
                            if(id==12&&name=="Mirror")goal=(Vector2)Field(q,"Axis");
                            else goal+=(Vector2)AskNote(q,"Answer",id)*9;
                            break;
                        case "Sing":
                            if(age+1>=(int)AskNote(q,"Downbeat",id)-12)
                                goal+=(Vector2)AskNote(q,"Note",id,beat)*9;
                            break;
                    }
                var delta=goal-actor.Center;
                float max=mode==2?200:id<5?4f:6.5f;
                actor.velocity=delta.Length()>max?Vector2.Normalize(delta)*max:delta;
                actor.Center+=actor.velocity;
                n.ai[0]=cycle+k;step();++frames;
            }
            bool shouldWin=mode==1||mode==3;
            Check(Field(Snapshot(),"Part").ToString()==(shouldWin?"Won":"Missed"),$"verdict {id}.{phase} mode={mode}");
            Check(Count("ChoirWins")==old+(shouldWin?1:0),"duplicate or missing host verdict");
            int reward=Math.Min(hp-1,Math.Max(1,(int)(n.lifeMax*(T.masterMode?.012f:.008f))));
            int expected=mode==3 ? 1 : shouldWin ? hp-reward : hp;
            Check(n.life==expected,$"strike {id}.{phase}: actual={n.life} expected={expected}");
            if(shouldWin)
            {
                int minStages = id>=15? (T.masterMode?4:3) : (T.masterMode?3:2);
                Check(transitions>=minStages, $"incomplete response {id}.{phase}, {transitions} / {minStages}");
                ++passes;
            }
            for(int k=0;k<52;k++){n.ai[0]++;step();}
            Check(n.life==expected && Count("ChoirStage")==0,"duplicate payout or missing release");
            CheckWire(Snapshot());
        }
        try
        {
            Play(0,0);
            if(T.expertMode||T.masterMode)
            {
                Play(0,2);
                Play(0,1);
                if(id==19)for(int m=1;m<=3;m++) Play(m,1);
                Play(0,3);
            }
            Write($"COUNTERPOINT {id+1:00} difficulty={T.GameMode} successful synthetic paths={passes} sampled ticks={frames} wire+idle+warp+cap PASS");
        }
        finally
        {
            reset();
            type.GetField("lastSolo",ins)!.SetValue(lord,-1);
            type.GetField("<ChoirStarts>k__BackingField",ins)!.SetValue(lord,starts);
            type.GetField("<ChoirWins>k__BackingField",ins)!.SetValue(lord,wins);
            n.ai[0]=t0;n.ai[1]=t1;n.Center=at;n.target=targetBefore;n.life=hp;
            n.dontTakeDamage=noDamage;n.netUpdate=sync;
            actor.Center=start;actor.velocity=moving;actor.gravDir=g;actor.statLife=lifeBefore;
        }
    }
}
