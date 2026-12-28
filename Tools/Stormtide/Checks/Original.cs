// Runs inside a throwaway tModLoader server. No alternate movement,
// hit, projectile or player simulation, and no assets from another game.
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.ID;
using Terraria.DataStructures;
using Terraria.ModLoader;
using Aftertides;
using T=Terraria.Main;

namespace HarbourCheck;
public sealed partial class Studio
{
    static int ReadNum(string key,int fallback) => int.TryParse(Environment.GetEnvironmentVariable("STORM_"+key),out int number) ? number : fallback;
    static object Fight(NPC n) => typeof(TideLord).GetProperty("Storm",All).GetValue(n.ModNPC);
    static int State(NPC n,string name) {
        var score=Fight(n);
        return (int)TypeOf("StormFight").GetProperty(name,All).GetValue(score);
    }
    static int[] Actors => (Environment.GetEnvironmentVariable("STORM_LIST")??"1")
        .Split(' ',StringSplitOptions.RemoveEmptyEntries).Select(x=>int.Parse(x)).ToArray();
    static Vector2 Relative(Vector2 location) => location-T.screenPosition;

    NPC FightAt(int serial,int direction,int stage)
    {
        ClearActors();
        T.myPlayer=0;
        sailor=T.player[0]=new Player{whoAmI=0,active=true,name="Stone",dead=false,gravDir=1};
        int i=serial-1;
        bool early=i<5;
        sailor.Bottom=new Vector2(anchor*16+8,pier*16);
        sailor.gravDir=1; sailor.velocity=Vector2.Zero;
        sailor.direction=direction; sailor.dead=false;
        sailor.ConsumedLifeCrystals=i==0?3:i<3?6:i<5?12:15;
        sailor.ConsumedLifeFruit=i>=8?20:0;
        sailor.statLifeMax=500;
        Outfit(serial);
        sailor.grappling[0]=-1;
        T.screenPosition=new Vector2(anchor*16-W/2+direction*(early?63:0),pier*16-H*413/540);
        Vector2 summon=sailor.Center+new Vector2(direction*(early?280:425),early?-165:-235);
        int type=(int)Call("Atlas","Enemy",i);
        var slot=NPC.NewNPC(new EntitySource_Misc("Projected"),(int)summon.X,(int)summon.Y,type,1,Target:0);
        Check((uint)slot<T.maxNPCs,"slot");
        var n=T.npc[slot];
        Check(n.ModNPC is TideLord && (bool)typeof(TideLord).GetProperty("HasStorm",All).GetValue(n.ModNPC),"expected a new fight");
        if (stage>0) n.life=(int)(n.lifeMax*(stage==2?.21f:.43f));
        PrepareTarget(); marks.Clear(); hurt.Clear();
        sailor.releaseJump=true;
        return n;
    }

    void LiveFrame(int serial,NPC n,int tick)
    {
        var random=T.rand;
        try {
            T.dedServ=false;
            float time=63+tick/60f;
            T.GlobalTimeWrappedHourly=time;
            g.SetRenderTarget(target);g.Clear(new Color(13,23,44));
            batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,Matrix.Identity);
            TideWindow.Paint(batch,W,H,T.screenPosition,serial-1,(int)n.ai[1],time,1,0);
            DrawPier(2);
            batch.End();
            g.SetRenderTarget(null);
            target.GetData(pixels);
            Layer(()=>{
                foreach(var actor in T.ActiveNPCs)
                    if (actor.ModNPC is TideLord or StormEscort)
                        actor.ModNPC.PreDraw(batch,T.screenPosition,Color.White);
            });
            Stack(false);
        } finally { T.dedServ=true; T.rand=random; }
    }

    static string studioArmour="Skywhale";
    static void Outfit(int id)
    {
        if(id==1) {
            studioArmour="Skywhale";
            sailor.armor[0]=new Item(ItemID.IronHelmet);
            sailor.armor[1]=new Item(ItemID.IronChainmail);
            sailor.armor[2]=new Item(ItemID.IronGreaves);
            return;
        }
        var world=ModLoader.GetMod("Aftertides");
        string prior=id switch{
            2 or 3=>"Bellback",4=>"Reedlight",5=>"KilnMoth",6=>"Caldera",7 or 8=>"Rimehart",
            9=>"Nautarch",10=>"SunScarab",11=>"Skywhale",12 or 13=>"WellIris",_=>"Chronoray"
        };
        studioArmour=prior;
        int k=0;
        foreach(string part in new[]{"Helm","Coat","Boots"})
            sailor.armor[k++]=new Item(world.Find<ModItem>("Atelier"+prior+"Guard"+part).Type);
        sailor.armor[3]=new Item(id<5 ? ItemID.HermesBoots : ItemID.LightningBoots);
        if(id>=5)sailor.armor[4]=new Item(ItemID.CobaltShield);
        if(id>=6)sailor.armor[5]=new Item(id<9 ? ItemID.AngelWings : id<11 ? ItemID.FishronWings : ItemID.WingsSolar);
        // Tabi retain the dash without Black Belt's random dodge.
        if(id>=9)sailor.armor[6]=new Item(ItemID.Tabi);
    }

    void Playback(int serial,bool render=true)
    {
        onFoot=true;
        // Optional repeatable damage rolls for comparing a rehearsal
        // with a production build. This never runs in a player's world.
        int seed=ReadNum("ROLL",-1);
        if(seed>=0) T.rand=new Terraria.Utilities.UnifiedRandom(seed);
        int direction=ReadNum("SIDE",1);
        int stage=ReadNum("PHASE",0);
        int switchOn=ReadNum("SHIFT",-1);
        int finale=ReadNum("FINALE",-1);
        int duration=ReadNum("LENGTH",578);
        string key="w"+(ReadNum("OFFSET",0)+serial);
        var n=FightAt(serial,direction,stage);
        int steps=ReadNum("STEPS",0);
        string practice=TrialKeys;
        bool fast=steps is 20 or 22 or 23;
        bool wings=steps==23 && ReadNum("PROGRESSION",0)>0,split=false;
        int takeoff=(int)sailor.Bottom.Y;
        if(wings)Check(serial is 9 or 10 && sailor.armor[5].type==ItemID.FishronWings &&
            sailor.armor[6].type==ItemID.Tabi,"wrong finite-flight loadout");
        if(fast && ReadNum("PROGRESSION",0)==0)
            AirKit(steps==23?ReadNum("KIT",1):steps==22?Kit(ReadNum("CHOICE",0)):ReadNum("CHOICE",0),duration);
        using var log=new StreamWriter(FxRoot+key+".csv");
        log.WriteLine("tick,phase,count,move,frame,actorX,actorY,vx,vy,face,playerX,playerY,health,shots");
        var view=T.screenPosition;
        var locked=view;
        int camera=ReadNum("CAMERA",1);
        void Step(int tick) {
            // Motion studies are fixed. For long takes only pan when
            // an actor leaves the middle of the frame. Do this BEFORE
            // Player.Update, AI, sound and the native attachment events.
            if (camera>0) {
                float aX=n.Center.X, pX=sailor.Center.X;
                bool whale=serial is 10 or 13;
                int right=whale?(n.spriteDirection<0?261:149):168;
                int left=whale?(n.spriteDirection>0?261:149):168;
                float min=Math.Max(pX-W+258,aX-W+right),max=Math.Min(pX-258,aX-left);
                float aim=min<max?Math.Clamp(view.X,min,max):(aX+pX-W)*.5f;
                aim=Math.Clamp(aim,pX-W+156,pX-156);
                view.X+=Math.Clamp(.20f*(aim-view.X),-24,24);
                view.X=Math.Clamp(view.X,pX-W+118,pX-118);
                // For a fast flight comparison the camera follows the player
                // with the same framing on both versions, regardless of
                // whether the enemy succeeds in reaching the screen.
                if(fast)view.X=pX-W*.5f+Math.Clamp(sailor.velocity.X*3.8f,-78,78);
                float roof=Math.Min(sailor.Center.Y-127,n.Center.Y-124);
                float targetY=Math.Max(sailor.Center.Y-H+86,Math.Min(locked.Y,roof));
                view.Y+=Math.Clamp((targetY-view.Y)*.169f,-16,16);
                if(fast)view.Y=Math.Min(locked.Y,sailor.Center.Y-H*.58f);
                T.screenPosition=new Vector2(MathF.Round(view.X),MathF.Round(view.Y));
            }
            if (tick==switchOn) n.life=(int)(n.lifeMax*(stage==1?.21f:.43f));
            if (tick==finale && serial is >=11 and <=14)n.life=(int)(n.lifeMax*.21f);
            int walk=0; bool jump=false;
            switch (ReadNum("STEPS",0)){
                case 1: walk=tick%150<75 ? -1:1; jump=tick%69<14; break;
                case 2: jump=tick%65<13; break;
                case 3: walk=(tick<175?1:tick<302?-1:0); jump=tick%74<16; break;
                case 4: walk= -direction; break;
                case 5:
                    walk=(tick<167?-1:tick<245?1:0)*direction;
                    jump=tick>=321 && tick<334;break;
                case 6:
                    walk=(tick%181<28?1:tick%181 is >=73 and <123?-1:0)*direction;
                    jump=tick%123 is >=44 and <59;
                    break;
                case 10:
                    // Approach the nearest embedded feather, wait for the
                    // bird to commit and run the other way. Independent of
                    // boss AI; this is the same visual cue the player sees.
                    int move=State(n,"MoveIndex"), age=State(n,"Frame");
                    if(move==2 || move==3 && age<29) {
                        float nearest=float.PositiveInfinity;
                        foreach(var proj in T.ActiveProjectiles) if(proj.ModProjectile is GroundQuill pin) {
                            var point=(Vector2)typeof(GroundQuill).GetProperty("Point",All).GetValue(pin);
                            float dx=point.X-sailor.Center.X;
                            if(Math.Abs(dx)<Math.Abs(nearest))nearest=dx;
                        }
                        if(float.IsFinite(nearest)&&Math.Abs(nearest)>13) walk=Math.Sign(nearest);
                    } else if (move==3 && age is >=29 and <72) walk=-direction;
                    if (move==4) jump=age is >=48 and <62;
                    break;
                case 24:
                    int input=ReadNum("CHOICE",1);
                    CueJump(n,direction,input,ReadNum("WHEN",input==2?0:-16),ReadNum("JUMP",input==2?68:23),ref walk,ref jump);
                    break;
                case 23:
                    HoldKeys(direction,tick,practice,ReadNum("BLOCK",34),ReadNum("WHEN",136),ref walk,ref jump);
                    break;
                case 22:
                    Practice(direction,tick,ReadNum("CHOICE",0),ReadNum("OFFSET_AIR",0),takeoff,ref walk,ref jump);
                    break;
                case 21:
                    int route=ReadNum("CHOICE",1);
                    Skim(n,direction,route,ReadNum("WHEN",route==2?-12:-10),ReadNum("JUMP",route==2?41:11),ReadNum("WAIT",12),ref walk,ref jump);
                    break;
                case 19:
                    SaintSteps(n,ReadNum("CHOICE",1),ReadNum("WHEN",1),ref walk,ref jump);
                    break;
                case 20:
                    FreeFlight(direction,tick,ReadNum("CHOICE",0),ReadNum("OFFSET_AIR",0),takeoff,ref walk,ref jump);
                    break;
                case 18:
                    Obscure(n,ReadNum("CHOICE",1),ReadNum("WHEN",12),ref walk,ref jump);
                    break;
                case 17:
                    Lift(n,ReadNum("CHOICE",1),ReadNum("WHEN",-2),ref walk,ref jump);
                    break;
                case 16:
                    ShadeRun(n,ReadNum("CHOICE",1),ReadNum("WHEN",35),ref walk,ref jump);
                    break;
                case 15:
                    SeedSteps(n,ReadNum("CHOICE",1),ReadNum("WHEN",43),ref walk,ref jump);
                    break;
                case 14:
                    Rope(n,ReadNum("BREAK",0),ref walk,ref jump);
                    break;
                case 13:
                    Snow(n,ref walk,ref jump,ReadNum("CHOICE",48));
                    break;
                case 12:
                    Shelter(n,ref walk,ref jump,tick,ReadNum("CHOICE",0));
                    break;
                case 11:
                    walk=direction*(tick%157<41?1:tick%157>=84&&tick%157<136?-1:0);
                    jump=tick%77<14;
                    break;
                case 9:
                    // Input recordings in player ticks. No read from boss state.
                    walk=tick switch {
                        >=277 and <328 => -1, >=359 and <394 => 1,
                        >=407 and <430 => 1, >=457 and <492 => 1,
                        >=594 and <631 => 1, >=683 and <704 => 1, >=747 and <789 => -1, >=801 and <824 => 1, _=>0
                    };
                    jump=tick is >=115 and <129 or >=198 and <213 or >=556 and <570 or >=670 and <684 or >=756 and <771 or >=805 and <816;
                    walk*=direction;
                    break;
            }
            Keys(walk,jump);
            AdvanceCast(true);
            if(wings)Check(HighPass(n,serial,State(n,"MoveIndex"),ref split),
                $"missing air attack, actor {serial} tick {tick}");
            if(serial==7 && ReadNum("HARPOON",0)>0)FireLine(n,tick);
            else if(serial==12 && ReadNum("BAT",0)>0)Bat(ReadNum("BAT",0),ReadNum("DELAY",2));
            else Shatter(serial,ReadNum("BREAK",0),ReadNum("WHEN",41));
            Check(n.active && !sailor.dead && float.IsFinite(n.velocity.LengthSquared()),"lost actors at "+tick);
            var a=Relative(n.Center); var b=Relative(sailor.Center);
            int shots=0;
            foreach(var q in T.ActiveProjectiles) if(q.ModProjectile is StormHazard) shots++;
            log.WriteLine(FormattableString.Invariant($"{tick},{n.ai[1]},{State(n,"Count")},{State(n,"MoveIndex")},{State(n,"Frame")},{a.X:F2},{a.Y:F2},{n.velocity.X:F2},{n.velocity.Y:F2},{n.spriteDirection},{b.X:F2},{b.Y:F2},{sailor.statLife},{shots}"));
            if(render) LiveFrame(serial,n,tick);
        }
        if(!render) {
            // Exercise the production DLL without asking it to expose
            // particle events or initializing a graphics device.
            for(int tick=0;tick<duration;tick++) {
                Step(tick);
                Bounds();
            }
            SaveBounds(key);
            Log($"Tracked {serial} {duration} ticks HP {sailor.statLife}, {hurt.Count} injuries.");
            return;
        }
        Clip(key,duration,Step,true);
        File.WriteAllText(FxRoot+key+".npc","actor, projectile, player");
        Log($"Recorded {serial} HP {sailor.statLife}, {hurt.Count} injuries.");
    }
    void RunStorm(string mode)
    {
        T.autoSave=false;
        T.GameMode=Math.Clamp(ReadNum("DIFFICULTY",T.GameMode),0,2);
        Log($"Test mode {T.GameMode}, Expert {T.expertMode}, Master {T.masterMode}");
        if(mode=="cards"){ Portraits();return; }
        if(mode=="track") {
            Causeway();
            Directory.CreateDirectory(FxRoot);
            foreach(int serial in Actors) Playback(serial,false);
            return;
        }
        if(mode=="film") {
            Init();
            Causeway();
            Directory.CreateDirectory(FxRoot);
            T.drawToScreen=true; T.mapEnabled=false;
            TimeLogger.Initialize();
            Lighting.Initialize();
            T.tileColor=new Color(223,218,198);
            displayPlatform=false;
            foreach(int serial in Actors) Playback(serial);
            return;
        }
        Causeway();
        Checks(mode);
    }
    partial void Checks(string mode);
}
