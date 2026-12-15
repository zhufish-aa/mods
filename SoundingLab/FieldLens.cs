using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.DataStructures;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Aftertides;
using T=Terraria.Main;
using TA=Terraria.GameContent.TextureAssets;

namespace SoundingLab;

// Diagnostic assembly, never shipped. Called from the physical trek BEFORE
// taking the next step. No cloned arena, chart, substitute actor or forced pose.
// This is an off-screen FNA pass on the generated world, NOT a client screen grab.
// Native scenery/players stay in the installed game's ContentManager only.
public sealed partial class Probe
{
    readonly bool fieldRequested=Environment.GetEnvironmentVariable("AFTERTIDES_FIELD")=="1";
    readonly HashSet<(int site,int stage)> fieldDone=new();
    readonly Dictionary<string,Texture2D> fieldNative=new();
    readonly HashSet<string> fieldMiss=new();
    readonly StudyLight fieldKey=new();
    Terraria.GameContent.Drawing.TileDrawing fieldGeometry;
    readonly string[] fieldClocks={"ox","oy","z","flight","identity","tick","lit","seal","oldGrade",
        "pop","loss","stung","nearAt","timer","announced","surge"};
    sealed class FieldTally
    {
        public int Walls,Blocks,Wet,NativeWalls,NativeTiles,Unframed,Derived,Merged,Missing,Slices,Actor,Shades,Guests,Shots,Held;
        public int Palms,Crowns,Piles,Vines,Vacancies;
    }
    partial void CaptureField(int site,int tick,string moment,Player player)
    {
        if(!fieldRequested)return;
        Check((uint)site<20&&T.worldName=="DriftglassTrail"&&T.netMode==NetmodeID.Server&&T.dedServ&&
            player==actor&&player==T.player[player.whoAmI]&&player.active&&!player.dead,
            "Field lens requires the active walker in the named isolated fixture");
        Check(device!=null&&font!=null&&content!=null,"Field lens requires qa-image and qa-font");
        int step=moment switch{"arrival"=>-1,"complete"=>-2,"revisit"=>-3,"approach"=>-4,
            "live"=>ActiveStat("Step"),_=>throw new ArgumentException(moment)};
        if(fieldDone.Contains((site,step)))return;
        if(!Landfall.Site(site,out var place))return;
        Vector2 delta=place-player.Center;
        string kind=moment;
        if(step==-4&&(Math.Abs(delta.X)>W*.39f||Math.Abs(delta.Y)>H*.32f||Landfall.At(site,player.Center)))return;
        if(step>=0)
        {
            Check((bool)GetPass("Running")&&ActiveStat("Route")==site,"site changed during capture");
            if(ActiveStat("Elapsed")<0)return;
            object mark=C("Sample");
            kind=ReadMark(mark,"Kind").ToString();
            float f=(float)ReadMark(mark,"Fraction"), radius=(float)ReadMark(mark,"Radius");
            Vector2 point=(Vector2)ReadMark(mark,"Spot");
            int value=ActiveStat("Value"), elapsed=ActiveStat("Elapsed"), stock=ActiveStat("Stock");
            bool near=Vector2.DistanceSquared(player.Center,point)<=(radius+12)*(radius+12);
            bool beat=kind switch{
                "Crab"=>value>=9,
                "Dock"=>f>=.80f,
                "Plant" or "Register" or "Wick" or "Reflection" or "Letter" or "Heart" or "Lantern"=>value>=7,
                "Vane"=>stock!=0&&ActiveStat("Marker")>=0,
                "Seal"=>elapsed>=20&&(near||Vector2.Distance(player.Center,(Vector2)ReadMark(mark,"Guide"))<=radius+7),
                "Guard"=>elapsed>=60&&T.npc.Any(n=>n.active&&n.ModNPC is UndertowShade),
                "Key" or "Step" or "Shadow" or "Echo" or "Gear"=>f>=.76f,
                "Scale"=>Math.Max(value,ActiveStat("Other"))>=135&&Math.Min(value,ActiveStat("Other"))>=20,
                "Petals"=>near||stock!=0,
                "Bellows" or "Compass" or "Light" or "Seam"=>value>15,
                _=>near||elapsed>=48
            };
            if(!beat)return;
        }
        fieldDone.Add((site,step));
        string name=$"Field_{site+1:00}_"+(step<0?moment:$"live_{step+1:00}_{kind}")+$"_{tick:000000}";
        FieldFrame(name,site,step,place,player);
    }
    // Separate native walks are required: quiet mode changes the live particle
    // budget at emission. Never replay a single burst into an already populated
    // client queue and call it a second setting. Use independent file labels.
    readonly string surfView=Environment.GetEnvironmentVariable("AFTERTIDES_SURF_VIEW");
    string ViewTag => string.IsNullOrEmpty(surfView)?"":surfView+"_";
    void ObservedFrame(string name,int step,Vector2 pin,Player player)
    {
        if(string.IsNullOrEmpty(surfView)||surfView is "pearl" or "pearlui" or "air" or "margin"){FieldFrame(name,-1,step,pin,player);return;}
        Check(ReefFixtureReady() && surfMode is "1" or "2" && surfView is "normal" or "low" or "quiet" &&
            Environment.GetEnvironmentVariable("AFTERTIDES_TREK")=="reefrise" && T.dedServ &&
            T.netMode==NetmodeID.Server && player==actor && player==T.player[0] && !player.dead,
            "isolated optical profiles require a fresh guided ascent");
        var display=ModContent.GetInstance<global::Aftertides.Display>();
        Check(display!=null,"display profile present");
        bool beforeLow=display.LowFlash, beforeQuiet=display.QuietTrails;
        int carry=-1,gain=-1;
        bool quiet=false;
        try
        {
            display.LowFlash=surfView=="low";
            display.QuietTrails=surfView=="quiet";
            var optics=ProgramType("Glass");
            gain=(int)MathF.Round(100*(float)optics.GetProperty("Flash",LocalStatic)!.GetValue(null)!);
            quiet=(bool)optics.GetProperty("Quiet",LocalStatic)!.GetValue(null)!;
            Check(gain==(surfView=="low"?43:100)&&quiet==(surfView=="quiet"),"profile actually selected");
            FieldFrame(name,-1,step,pin,player);
            carry=(int)ProgramType("CustomParticleSystem").GetProperty("Alive",LocalStatic)!.GetValue(null)!;
        }
        finally { display.LowFlash=beforeLow; display.QuietTrails=beforeQuiet; }
        Check(ReefFixtureReady()&&T.dedServ&&T.netMode==NetmodeID.Server&&
            display.LowFlash==beforeLow&&display.QuietTrails==beforeQuiet,"read-only optical pass restore");
        Write($"OPTICAL {name} view={surfView} gain={gain} quiet={quiet} alive={carry} restored=true");
    }

    readonly HashSet<string> reefMoments = new();
    partial void CaptureReef(int tick, string moment, Player player)
    {
        if(!fieldRequested || reefMoments.Contains(moment)) return;
        if(moment=="back" && surfView=="margin")Check(marginLegs.Count==8 && marginRenders==8,"missing guided atlas hover on the return");
        Check(ReefFixtureReady() &&
            player==actor && player==T.player[player.whoAmI] && player.active && !player.dead &&
            moment.Length>0 && moment.Length<40 && moment.All(c=>char.IsAsciiLetterOrDigit(c)||c=='_'),
            "Only an isolated physical reef trek can request this frame");
        Check(device!=null && font!=null && content!=null,"Reef lens requires qa-image and qa-font");
        var sea = new DeepMap();
        Vector2 pin = sea.Guide(player,out var guide) ? guide : player.Center;
        byte[] before = JipBytes(sea.System.NetSend);
        string name=$"Downsea_{ViewTag}{T.worldName}_{moment}_{tick:000000}";
        ObservedFrame(name,moment=="approach"?-4:-5,pin,player);
        Check(before.SequenceEqual(JipBytes(sea.System.NetSend)),"reef draw changed survey");
        reefMoments.Add(moment);
    }

    // Per-tick samples originate only in a guarded, unpaused real movement
    // run. A second mode records the complete intervals; default records
    // adjacent release frames and measured lead-ins rather than isolated art.
    readonly string surfMode=Environment.GetEnvironmentVariable("AFTERTIDES_SURF_ALL")=="1" ? "2" :
        Environment.GetEnvironmentVariable("AFTERTIDES_SURF");
    readonly HashSet<int> pearlSeen=new();
    int pearlChecks,pearlInside,pearlOutside,pearlHeld,pearlBounds;
    object pearlBeat, pearlFrame;
    float pearlOpacity;
    int beatFrames, beatTransition, carried, lastShown, lastIntent;
    int CaptionCode(object cue)=>(int)cue.GetType().GetProperty("Code",BindingFlags.Public|BindingFlags.NonPublic|BindingFlags.Instance)!.GetValue(cue)!;
    void CheckCaption(int tick,Player p,object raw,int id,Vector2 d,Vector2 target)
    {
        const BindingFlags rows=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        var survey=ProgramType("DeepReef");
        var beat=survey.GetNestedType("CaptionBeat",BindingFlags.NonPublic)!;
        object Next(object clock,object cue,float dx,ulong t)=>beat.GetMethod("Step",rows)!.Invoke(clock,new object[]{cue,dx,false,t})!;
        float Alpha(object clock)=>(float)beat.GetProperty("Alpha",rows)!.GetValue(clock)!;
        if(pearlBeat==null)
        {
            // Isolated display clocks. No player/world state substitutions.
            // Both sides must hand control over on the true release tick.
            foreach(int sign in new int[]{-1,1})
            foreach(int delay in new int[]{0,1,2,3,4,5,6,16})
            {
                object clock=Activator.CreateInstance(beat,true)!;
                var side=Call(survey,"PearlAim",new Vector2(sign*32,-10));
                var dive=Call(survey,"PearlAim",new Vector2(sign*28,-8.125f));
                var free=Call(survey,"PearlAim",new Vector2(sign*28,-8f));
                for(int i=0;i<30;i++)
                {
                    var request=Next(clock,side,sign*32,(ulong)(100+i));
                    float a=Alpha(clock);
                    object same=Next(clock,side,sign*32,(ulong)(100+i));
                    Check(CaptionCode(request)==CaptionCode(same)&&Alpha(clock)==a,"two draws use one clock");
                }
                for(int i=0;i<delay;i++)
                {
                    object display=Next(clock,dive,sign*28,(ulong)(130+i));
                    Check(CaptionCode(display)==(i>=5?26:sign<0?24:25)&&Alpha(clock)>.99f,"correct short diagonal handoff");
                }
                object ready=Next(clock,free,sign*28,(ulong)(130+delay));
                Check(CaptionCode(ready)==7&&Alpha(clock)>.99f,"no release lag");
                object closed=Next(clock,side,sign*32,(ulong)(131+delay));
                Check(CaptionCode(closed)==(sign<0?24:25)&&Alpha(clock)>.99f,"no false release retention");
                Next(clock,dive,sign*28,(ulong)(132+delay));
                object crossed=Next(clock,dive,-sign*4,(ulong)(133+delay));
                Check(CaptionCode(crossed)==26,"never carry an incorrect direction through centre");
                for(int n=1;n<=300;n++)Next(clock,dive,0,(ulong)(133+delay+n));
                Check(Alpha(clock)<.01f,"retire stale prompt");
            }
            pearlBeat=Activator.CreateInstance(beat,true)!;
            Write("PEARL-BEAT-CONTROLS cases=16 sameFrame=true idleTicks=300 dryRun=true");
        }
        object shown=Next(pearlBeat,raw,d.X,T.GameUpdateCount);
        int visible=CaptionCode(shown);
        float opacity=Alpha(pearlBeat);
        Check(visible==id || (id is 26 or 27 && (visible==24 && d.X < -4 || visible==25 && d.X>4)),"only a still-valid swimming direction may carry over");
        Check((visible is 6 or 7)==(id is 6 or 7) && (id is not (6 or 7) || id==visible),"hold and release agree every tick");
        if(beatFrames>=18)Check(opacity>=.99f,"no repeated reset while in the water");
        bool first=beatFrames==10;
        beatFrames++;
        if(id!=visible)carried++;
        bool change=visible!=lastShown || id!=lastIntent;
        if(!first && !change)return;
        lastShown=visible;lastIntent=id;
        Write($"PEARL-BEAT t={tick} raw={id} shown={visible} alpha={opacity:F4} d={d}");
        if(beatFrames==1 || beatTransition>=16)return;
        beatTransition++;
        byte[] before=JipBytes(ModContent.GetInstance<DeepReef>().NetSend);
        try
        {
            pearlFrame=shown;pearlOpacity=opacity;
            FieldFrame($"Downsea_pearlui_{T.worldName}_beat{visible}_{tick:000000}",-1,-5,target,p);
        }
        finally {pearlFrame=null;pearlOpacity=0;}
        Check(before.SequenceEqual(JipBytes(ModContent.GetInstance<DeepReef>().NetSend)),"display diagnostics changed survey");
    }
    bool recordedAir;
    int airScale;
    void AirStudy(int tick,Player player)
    {
        if(recordedAir || !T.hardMode || !DeepReef.Present || !player.wet)return;
        var mark=DeepReef.Vent;
        var target=new Vector2(mark.X*16+8,mark.Y*16+8);
        if(Vector2.DistanceSquared(target,player.Center)>110*110)return;
        if(CaptionCode(Call(ProgramType("DeepReef"),"Prompt",player))!=7)return;
        Check(ReefFixtureReady() && Environment.GetEnvironmentVariable("AFTERTIDES_TREK")=="reefrise","air controls need isolated reef");
        int stock=player.breath,capacity=player.breathMax;
        var owners=T.player;
        var previous=T.spriteBatch;
        float scale=T.UIScale;
        byte[] before=JipBytes(ModContent.GetInstance<DeepReef>().NetSend);
        foreach(int fraction in new[]{80,90,100,150})
        {
            airScale=fraction;
            FieldFrame($"Downsea_air_{T.worldName}_scale{fraction:000}_{tick:000000}",-1,-6,target,player);
            Check(T.player==owners && T.player[player.whoAmI]==player && stock==player.breath && capacity==player.breathMax &&
                T.spriteBatch==previous && T.UIScale==scale && before.SequenceEqual(JipBytes(ModContent.GetInstance<DeepReef>().NetSend)),
                "breath overlay must not change the live actor, view or survey");
        }
        airScale=0;
        recordedAir=true;
        Write($"AIR-CONTROL-PASS t={tick} scales=80/90/100/150 serverBreath={stock} mockMeterOnly=175/200 nativeDraw=true realActorUntouched=true");
    }

    // A dedicated server does not decrement its client air gauge. Only during
    // the vanilla meter draw, expose the SAME pose with an explicit UI-only
    // 175/200 breath reading. Never change the live actor or run game logic
    // on that copy. The next draw uses the original player array again.
    void AirOverlay(Player owner,object cue,bool measure)
    {
        Check(airScale>0 && T.player[T.myPlayer]==owner && owner.breathMax==200 && owner.wet,"air in-water actor contract");
        var source=T.player;
        var shadow=(Player[])source.Clone();
        var meter=(Player)typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(owner,null)!;
        meter.breath=175;shadow[T.myPlayer]=meter;
        var previous=T.spriteBatch;
        var ui=T.InGameUI;
        var active=Terraria.UI.UserInterface.ActiveInstance;
        var texture=TA.Bubble;
        var scale=typeof(T).GetField("_uiScaleUsed",LocalStatic)!;
        var prior=scale.GetValue(null);
        var draw=typeof(T).GetMethod("DrawInterface_Resources_Breath",LocalStatic)!;
        float factor=airScale*.01f;
        var transform=Matrix.CreateScale(factor,factor,1);
        try
        {
            T.InGameUI=new Terraria.UI.UserInterface();
            T.spriteBatch=batch;
            TA.Bubble=Native("Bubble");
            scale.SetValue(null,factor);
            Check(!T.ingameOptionsWindow&&!T.InGameUI.IsVisible&&T.UIScale==factor&&TA.Bubble?.Value!=null,
                "installed bubble and default user interface required");
            Vector2 feet=Vector2.Transform(owner.Bottom-T.screenPosition,T.GameViewMatrix.TransformationMatrix)/factor;
            void Draw(bool air,bool plaque)
            {
                batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null,null,transform);
                try
                {
                    if(air)
                    {
                        T.player=shadow;
                        try {draw.Invoke(null,null);}
                        finally {T.player=source;}
                    }
                    if(plaque)
                        Call(ProgramType("DeepReef"),"PaintDiscovery",batch,feet,cue,1f);
                }
                finally {batch.End();}
            }
            if(!measure){Draw(true,true);return;}
            Color[] Mask(bool air)
            {
                var data=new Color[W*H];
                device.SetRenderTarget(target);
                try {device.Clear(Color.Transparent);Draw(air,!air);}
                finally {device.SetRenderTarget(null);}
                target.GetData(data);
                return data;
            }
            var bubbles=Mask(true);
            var label=Mask(false);
            int native=0,items=0,overlap=0,first=H,last=-1;
            int oldBottom=(int)MathF.Round(((int)feet.Y-101)*factor);
            for(int k=0;k<bubbles.Length;k++)
            {
                bool a=bubbles[k].A>=16,b=label[k].A>=16;
                if(a){native++;first=Math.Min(first,k/W);}
                if(b){items++;last=Math.Max(last,k/W);}
                if(a&&b)overlap++;
            }
            int gap=first-last-1;
            Write($"AIR-CONTROL scale={airScale} breath=175/200 nativePixels={native} plaquePixels={items} previousBottom={oldBottom} " +
                $"plaqueEnd={last} firstBubble={first} separation={gap} overlap={overlap} zoom={T.GameViewMatrix.Zoom} actorBreath={owner.breath}");
            Check(native>120 && items>320 && overlap==0 && gap>=5,"native breath must stay visible");
        }
        finally
        {
            TA.Bubble=texture;T.player=source;T.spriteBatch=previous;
            T.InGameUI=ui;Terraria.UI.UserInterface.ActiveInstance=active;
            scale.SetValue(null,prior);
        }
    }
    bool surfaced;
    void ObservePearl(int tick,Player player)
    {
        if(surfaced || !T.hardMode || !DeepReef.Present)return;
        var vent=DeepReef.Vent;
        Vector2 target=new(vent.X*16+8,vent.Y*16+8), d=player.Center-target;
        if(Math.Abs(d.X)>=17*16 || Math.Abs(d.Y)>=13*16)return;
        Check(ReefFixtureReady() && Environment.GetEnvironmentVariable("AFTERTIDES_TREK")=="reefrise",
            "pearl cues require isolated gate controls");
        const BindingFlags read=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        int Code(object cue)=>(int)cue.GetType().GetProperty("Code",read)!.GetValue(cue)!;
        var survey=ProgramType("DeepReef");
        if(pearlBounds==0)
        {
            // Numerical controls with no player movement or world mutation.
            // Do not reuse the constants from the mod being checked.
            foreach(float x in new float[]{-48,-31.1f,-31,-30,0,30,31,31.1f,48})
            foreach(float y in new float[]{-80,-8.1f,-8,-7,0,82,83,83.1f,99})
            {
                int aim=Code(Call(survey,"PearlAim",new Vector2(x,y)));
                int expected=x < -31?24:x>31?25:y < -8?26:y>83?27:7;
                Check(aim==expected,"pearl gate at "+x+","+y+" expected "+expected+" observed "+aim);
                pearlBounds++;
            }
        }
        var rider=player.GetModPlayer<WhaleRider>();
        int hold=(int)typeof(WhaleRider).GetField("Held",read)!.GetValue(rider)!;
        bool rising=(bool)typeof(WhaleRider).GetField("Rising",read)!.GetValue(rider)!;
        if(DeepReef.Upwelling)
        {
            Check(pearlBounds==81 && pearlInside>0 && pearlOutside>0 && pearlHeld>=16 &&
                pearlSeen.Contains(6)&&pearlSeen.Contains(7)&&pearlSeen.Contains(8),"field progression through the pearl");
            Write($"PEARL-READ-PASS t={tick} pure={pearlBounds} physical={pearlChecks} ready={pearlInside} guide={pearlOutside} hold={pearlHeld} unique={pearlSeen.Count}");
            if(surfView=="pearlui")
            {
                Check(beatFrames==pearlChecks&&beatTransition>0,"pearl display coverage");
                Write($"PEARL-BEAT-PASS t={tick} frames={beatFrames} carried={carried} pictures={beatTransition} matchedActions=true");
            }
            surfaced=true;
            return;
        }
        object cue=Call(survey,"Prompt",player);
        int id=Code(cue);
        bool aligned=Math.Abs(d.X)<=31 && d.Y>=-8 && d.Y<=83;
        bool available=player.wet && !player.pulley && !player.honeyWet && !player.lavaWet;
        int wanted=rising||hold>0 ? 6:!available?8:aligned?7:d.X < -31?24:d.X>31?25:d.Y < -8?26:27;
        Check(id==wanted,$"field cue t={tick} d={d} available={available} hold={hold} visual={id} wanted={wanted}");
        pearlChecks++;
        if(id==7)pearlInside++;
        if(id is >=24 and <=27)pearlOutside++;
        if(id==6)pearlHeld++;
        if(surfView=="pearlui")CheckCaption(tick,player,cue,id,d,target);
        if(!pearlSeen.Add(id))return;
        string line=(string)cue.GetType().GetProperty("Text",read)!.GetValue(cue)!;
        Write($"PEARL-READ t={tick} id={id} d={d} available={available} hold={hold} rising={rising} caption={line}");
        if(surfView=="pearlui")return;
        byte[] before=JipBytes(ModContent.GetInstance<DeepReef>().NetSend);
        FieldFrame($"Downsea_pearl_{T.worldName}_cue{id}_{tick:000000}",-1,-5,target,player);
        Check(before.SequenceEqual(JipBytes(ModContent.GetInstance<DeepReef>().NetSend)),"pearl observer changed the survey");
    }

    int surfCount;
    int inCurrent; bool recordedLift;
    int[] surfTail=new int[3];
    int priorSound=-1;
    partial void CaptureReefMotion(int tick,Player player)
    {
        if(!fieldRequested || surfMode is not ("1" or "2") || surfCount>=520)return;
        Check(T.GameUpdateCount==(uint)tick && player==actor && player==T.player[player.whoAmI] &&
            T.netMode==NetmodeID.Server && T.dedServ,"unmodified native clock and player required");
        if(surfView=="margin"){ReadMarginOnWalk(tick,player);return;}
        if(surfView=="air"){AirStudy(tick,player);return;}
        if(surfView is "pearl" or "pearlui"){ObservePearl(tick,player);return;}
        var m=player.GetModPlayer<WhaleRider>();
        const BindingFlags read=BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic;
        int Value(string id)=>(int)typeof(WhaleRider).GetField(id,read)!.GetValue(m)!;
        bool Flag(string id)=>(bool)typeof(WhaleRider).GetField(id,read)!.GetValue(m)!;
        int age=Value("FlashAge"),tone=Value("Tone"),held=Value("Held"),attend=Value("Attending"),
            tr=Value("Transit"),drift=Value("Drift"),notes=Value("Notes");
        bool liveWind=Flag("Wind");
        var at=(Vector2)typeof(WhaleRider).GetField("Echo",read)!.GetValue(m)!;
        if(at!=Vector2.Zero && age<=1 && tick-priorSound>2 && tone>=0&&tone<3){surfTail[tone]=tick+32;priorSound=tick;}
        bool lifting=!recordedLift && DeepReef.Chorus && Flag("Driven") && player.controlJump && !player.pulley && !player.wet &&
            (bool)Call(ProgramType("DeepReef"),"Current",(int)(player.Center.X/16),(int)(player.Center.Y/16));
        if(lifting)inCurrent++;
        else
        {
            if(inCurrent>=3)recordedLift=true;
            inCurrent=0;
        }
        int segment=drift>0 || surfTail[0]>=tick ? 0 :
            held>0 || surfTail[1]>=tick ? 1 : lifting ? 3 : attend>0 || tr>0 || surfTail[2]>=tick ? 2 : -1;
        if(segment<0)return;
        // Keep both sides of the actual Vent contact and wind unfurl even
        // in the low-volume survey. Sampling is entirely observational.
        bool beforeSurfacing=Flag("Rising") && player.Center.Y<=DeepReef.Vent.Y*16+8-99;
        bool beforeGlide=liveWind && player.velocity.Y>1.45f && age<=40;
        if(surfMode=="1" && !(beforeSurfacing || beforeGlide || inCurrent is 1 or 2 or 3 or 5 or 9 or 12 or 16 or 24 or 31 or 36 || age<5 || drift>0 || age is 7 or 12 or 18 or 28 ||
            held is 1 or 7 or 12 or 14 or 15 or 16 or 17 or 33 or 51 ||
            attend==1 || attend==11 || attend>=21+notes*8 ||
            tr is 1 or 15 or 24 or 30 or 44 or 58 or 59))return;
        Check(ReefFixtureReady(),"motion requires named offline lab fixture");
        var reel=segment switch{0=>"fan",1=>"spring",2=>"chime",_=>"current"};
        var place=segment==0?DeepReef.Mouth:segment==1?DeepReef.Vent:
            segment==3?player.Center.ToTileCoordinates():DeepReef.Rib(Math.Min(2,notes));
        Vector2 point=new(place.X*16+8,place.Y*16+8);
        string name=$"Motion_{ViewTag}{T.worldName}_{reel}_{tick:000000}";
        var system=ModContent.GetInstance<DeepReef>();
        byte[] before=JipBytes(system.NetSend);
        ObservedFrame(name,-5,point,player);
        Check(before.SequenceEqual(JipBytes(system.NetSend)),"motion changed the world survey");
        surfCount++;
        Write($"SURF {name} tick={T.GameUpdateCount} wind={liveWind} drift={drift} held={held} " +
            $"attend={attend} notes={notes} transit={tr} age={age} tone={tone} joy={player.controlJump} " +
            $"upwell={DeepReef.Upwelling} chorus={DeepReef.Chorus} carried={inCurrent} driven={Flag("Driven")} noPoseOverride");
    }

    void ItemFrame(Item held)
    {
        int type=held?.type??0;
        if(type<1)return;
        Check(type<TA.Item.Length,"held item lies outside the installed texture registry "+type);
        if(TA.Item[type]?.IsLoaded!=true)
        {
            var art=type<ItemID.Count?FieldNative("Item_"+type):
                held.ModItem is ModItem present?FieldArt(present.Texture):null;
            Check(art!=null,"actual item texture required "+type);
            TA.Item[type]=Supply(art);
        }
        Check(TA.Item[type].IsLoaded,"held item load did not settle "+type);
    }

    static readonly Point16[][] localFrames =
        typeof(Framing).GetField("selfFrame8WayLookup",LocalStatic)?.GetValue(null) as Point16[][];
    // Older sheets sometimes reserved transparent atlas cells for later
    // inner-corner joins. A rectangle can be in bounds and still render a
    // completely invisible block. Cache only coverage, not native textures.
    readonly Dictionary<Texture2D,bool[,]> fieldPrinted=new();
    bool Printed(Texture2D tex,int u,int v)
    {
        if(u<0||v<0||tex==null||u+16>tex.Width||v+16>tex.Height)return false;
        if(u%18!=0||v%18!=0)return true;
        if(!fieldPrinted.TryGetValue(tex,out var occupied))
        {
            if(tex.Format!=SurfaceFormat.Color || tex.Width>2048 || tex.Height>2048)
            {
                if(fieldMiss.Add("scan/"+tex.Name))Write($"FIELD-COVERAGE skipped={tex.Name} reason={tex.Format} {tex.Width}x{tex.Height}");
                return true;
            }
            var pixels=new Color[tex.Width*tex.Height];
            tex.GetData(pixels);
            occupied=new bool[(tex.Width+2)/18,(tex.Height+2)/18];
            for(int j=0;j<occupied.GetLength(1);j++)
            for(int i=0;i<occupied.GetLength(0);i++)
                for(int n=0;n<256;n++)if(pixels[(j*18+n/16)*tex.Width+i*18+n%16].A!=0)
                {occupied[i,j]=true;break;}
            fieldPrinted.Add(tex,occupied);
        }
        return occupied[u/18,v/18];
    }

    // The server can leave natural terrain unframed until a client loads that
    // section. Derive ONLY the facing of a known simple material. Use the engine's
    // own neighbour table, never run a mutating tile-frame pass on the server.
    bool FieldFacing(int x,int y,Tile tile,ref short u,ref short v,Texture2D tex, FieldTally meter)
    {
        int type=tile.TileType;
        if(tex==null||localFrames==null || type>=TileID.Count || (!T.tileRope[type] && !T.tilePile[type] && !TileID.Sets.IsVine[type] &&
           type is not (TileID.Cobweb or TileID.WoodenBeam) &&
           (T.tileFrameImportant[type] || !T.tileSolid[type] || T.tileSolidTop[type])))return false;
        bool Same(int i,int j){
            var t=T.tile[i,j];
            if(T.tilePile[type])return t.HasTile && T.tilePile[t.TileType];
            if(type==TileID.Cobweb)
                return t.HasTile && (t.TileType==type || !T.tileNoAttach[t.TileType]);
            if(type==TileID.WoodenBeam)
                return t.HasTile && (t.TileType==type || j!=y && T.tileSolid[t.TileType] && !TileID.Sets.Platforms[t.TileType]);
            if(T.tileRope[type])
                return t.HasTile && (T.tileRope[t.TileType] || j!=y && T.tileSolid[t.TileType] && !T.tileSolidTop[t.TileType]);
            return t.HasTile && t.TileType==type;
        }
        int mask=(Same(x,y-1)?1:0)|(Same(x-1,y)?2:0)|(Same(x+1,y)?4:0)|(Same(x,y+1)?8:0);
        if((mask&3)==3 && Same(x-1,y-1))mask|=16;
        if((mask&5)==5 && Same(x+1,y-1))mask|=32;
        if((mask&10)==10 && Same(x-1,y+1))mask|=64;
        if((mask&12)==12 && Same(x+1,y+1))mask|=128;
        if(mask>=localFrames.Length || localFrames[mask] is not {Length:>0} options)return false;
        var at=options[tile.TileFrameNumber%options.Length];
        if(!Printed(tex,at.X,at.Y))
        {
            bool vacancy=at.X>=0 && at.Y>=0 && at.X+16<=tex.Width && at.Y+16<=tex.Height;
            var before=at;
            // Some native rock sheets predate the last two self-frame
            // columns. Choose a legal native neighbour frame with identical
            // cardinal edges, changing as few covered corners as possible.
            int cost=int.MaxValue;
            for(int q=mask&15;q<Math.Min(localFrames.Length,256);q+=16)
            {
                if(localFrames[q] is not {Length:>0} group)continue;
                int score=System.Numerics.BitOperations.PopCount((uint)(q^mask));
                if(score>=cost)continue;
                foreach(var alt in group)if(Printed(tex,alt.X,alt.Y))
                { cost=score; at=alt; break; }
            }
            if(cost==int.MaxValue)return false;
            if(vacancy)
            {
                meter.Vacancies++;
                if(fieldMiss.Add($"printed/{type}/{mask}"))
                    Write($"FIELD-BLANK type={type} at={x},{y} edge={mask&15} mask={mask} uv={before.X},{before.Y} to={at.X},{at.Y}");
            }
            meter.Merged++;
        }
        u=at.X;v=at.Y;return u>=0 && v>=0;
    }
    Texture2D FieldNative(string key)
    {
        if(!fieldNative.TryGetValue(key,out var img))
            fieldNative[key]=img=Native(key)?.Value;
        return img;
    }
    Texture2D FieldArt(string texture)
    {
        const string prefix="Aftertides/Assets/";
        return texture.StartsWith(prefix,StringComparison.Ordinal)&&maps.TryGetValue(texture[prefix.Length..],out var t)?t:null;
    }
    static ulong SiteFingerprint(Rectangle bounds)
    {
        // A second walk over exactly the visible tiles catches accidental
        // framing, placement, paint, liquid or slope changes by a draw hook.
        ulong h=14695981039346656037UL;
        void Add(int n){unchecked{h=(h^(uint)n)*1099511628211UL;}}
        for(int y=bounds.Top;y<bounds.Bottom;y++)
        for(int x=bounds.Left;x<bounds.Right;x++)
        {
            var t=T.tile[x,y];
            Add(t.HasTile?1:0); Add(t.TileType); Add(t.TileFrameX); Add(t.TileFrameY);
            Add(t.WallType);Add(t.WallFrameX);Add(t.WallFrameY);Add(t.LiquidType);Add(t.LiquidAmount);
            Add(t.IsHalfBlock?1:0);Add((int)t.Slope);Add(t.TileColor);Add(t.WallColor);
        }
        return h;
    }
    void FieldTiles(Rectangle clip,FieldTally meter)
    {
        // Every painted cell is addressable in Main.tile. A removed wall
        // really leaves a hole; the mural is never blitted as a single poster.
        bool Crop(Texture2D image,Rectangle frame,Vector2 at,Color dye,string id, SpriteEffects flip=SpriteEffects.None)
        {
            if(image==null||frame.X<0||frame.Y<0||frame.Right>image.Width||frame.Bottom>image.Height)
            {
                meter.Missing++;
                if(fieldMiss.Add(id))Write($"FIELD-OMIT {id} frame={frame} size={image?.Width}x{image?.Height}");
                return false;
            }
            batch.Draw(image,at,frame,dye,0,Vector2.Zero,1,flip,0);return true;
        }
        for(int pass=0;pass<3;pass++)
        for(int y=clip.Top;y<clip.Bottom;y++)
        for(int x=clip.Left;x<clip.Right;x++)
        {
            Tile tile=T.tile[x,y];
            Vector2 at=new Vector2(x*16,y*16)-T.screenPosition;
            if(pass==0)
            {
                if(tile.WallType==0||tile.IsWallInvisible)continue;
                var wall=WallLoader.GetWall(tile.WallType);
                if(wall!=null&&!wall.PreDraw(x,y,batch))
                {
                    meter.Walls++;wall.PostDraw(x,y,batch);continue;
                }
                string name="Wall_"+tile.WallType;
                var tex=wall==null?FieldNative(name):FieldArt(wall.Texture);
                if(Crop(tex,new Rectangle(tile.WallFrameX,tile.WallFrameY,32,32),at-new Vector2(8),
                    tile.IsWallFullbright?Color.White:Lighting.GetColor(x,y),wall?.Name??name))
                {
                    if(wall!=null)meter.Walls++;else meter.NativeWalls++;
                }
                wall?.PostDraw(x,y,batch);
                continue;
            }
            if(pass==1)
            {
                if(tile.LiquidAmount==0||tile.HasUnactuatedTile&&T.tileSolid[tile.TileType]&&!T.tileSolidTop[tile.TileType])continue;
                // The standalone server has no GPU liquid simulation. Crop
                // the installed legacy liquid texture to the sampled fill.
                int style=tile.LiquidType switch{LiquidID.Lava=>1,LiquidID.Honey=>11,LiquidID.Shimmer=>14,_=>T.waterStyle};
                int high=(tile.LiquidAmount+15)/16;
                string name="Liquid_"+style;
                var tex=FieldNative(name);
                int col=T.tile[x,y-1].LiquidAmount>0&&tex?.Width>=34?18:0;
                if(col>0 && high==16)
                {
                    // Body rows deliberately omit the white surface pixels.
                    // The headless engine still only exposes legacy liquid.
                    batch.Draw(tex,new Rectangle((int)at.X,(int)at.Y,16,16),new Rectangle(col,6,16,10),Color.White*.47f);
                    meter.Wet++;
                }
                else if(Crop(tex,new Rectangle(col,16-high,16,high),at+new Vector2(0,16-high),Color.White*.56f,name))meter.Wet++;
                continue;
            }
            if(!tile.HasTile||tile.IsTileInvisible)continue;
            int type=tile.TileType;
            ModTile part=TileLoader.GetTile(type);
            if(part!=null&&!part.PreDraw(x,y,batch)){part.PostDraw(x,y,batch);meter.Blocks++;continue;}
            short u=tile.TileFrameX,v=tile.TileFrameY;
            int width=16,height=16,dy=0,dx=0,anim=0;
            if(part!=null)
            {
                part.SetDrawPositions(x,y,ref width,ref dy,ref height,ref u,ref v);
                anim=part.AnimationFrameHeight*T.tileFrame[type];
                part.AnimateIndividualTile(type,x,y,ref dx,ref anim);
            }
            // Never reframe or rebuild the authority's unframed terrain.
            string asset="Tiles_"+type;
            Texture2D image=part==null?FieldNative(asset):FieldArt(part.Texture);
            if(type==TileID.MinecartTrack && u>=0)
            {
                // Frame Y=-1 means one functional track, NOT missing art.
                // Leave FrameTrack (which edits the track) entirely alone.
                int frame=T.tileFrame[type];
                var color=tile.IsTileFullbright?Color.White:Lighting.GetColor(x,y);
                if(tile.IsActuated)color*=.4f;
                bool Rail(int slot,int shift=0)=>Crop(image,Minecart.GetSourceRect(slot,slot>=36?0:frame),
                    at+new Vector2(0,shift),color,asset);
                if(v>=0)Rail(v);
                if(Rail(u))meter.NativeTiles++;
                if(Minecart.DrawLeftDecoration(u) || v>=0&&Minecart.DrawLeftDecoration(v))Rail(36,16);
                if(Minecart.DrawRightDecoration(u) || v>=0&&Minecart.DrawRightDecoration(v))Rail(37,16);
                if(Minecart.DrawBumper(u))Rail(39,-16);
                if(Minecart.DrawBouncyBumper(u))Rail(38,-16);
                continue;
            }
            // For palms the signed Y field bends the trunk in *pixels*.
            // The atlas row instead belongs to the biome of the root.
            bool palm=type==TileID.PalmTree;
            bool absent=u<0 || v<0 && !palm;
            if(!absent && part==null && image!=null && T.tileSolid[type] && !T.tileSolidTop[type] &&
                !T.tileFrameImportant[type] && !Printed(image,u,v))
            {
                if(fieldMiss.Add("unpainted/"+type))
                    Write($"FIELD-NATIVE-BLANK type={type} at={x},{y} uv={u},{v}");
                absent=true;
            }
            if(absent)
            {
                if(!FieldFacing(x,y,tile,ref u,ref v,image,meter)){
                    if(fieldMiss.Add("unframed/"+type))Write($"FIELD-RAW unframed type={type} at={x},{y} uv={u},{v}");
                    meter.Unframed++;continue;
                }
                meter.Derived++;
            }
            SpriteEffects flip=SpriteEffects.None;
            if(type<TileID.Count && (palm||TileID.Sets.IsVine[type]||T.tilePile[type]))
            {
                // Only request draw geometry; do not run TileFrame or
                // mutate a tile to load it. The actor and view are read-only.
                fieldGeometry??=new Terraria.GameContent.Drawing.TileDrawing(new Terraria.GameContent.TilePaintSystemV2());
                fieldGeometry.GetTileDrawData(x,y,tile,(ushort)type,ref u,ref v,
                    out width,out height,out dy,out _,out dx,out anim,out flip,out _,out _,out _);
                if(palm)
                {
                    meter.Palms++;
                    if(u is 88 or 110 or 132)
                    {
                        // Installed tree tops are separate sheets. Static
                        // view: the live client's crown wind is not sampled.
                        int n=v/22;
                        bool oasis=n>=4;
                        string key=oasis?"Tree_Tops_21":"Tree_Tops_15";
                        int w=oasis?114:80,h=oasis?98:80;
                        var crop=new Rectangle((u-88)/22*(w+2),oasis?(n-4)*98:n*82,w,h);
                        var pos=at+new Vector2(tile.TileFrameY-(oasis?48:32),(oasis?18:16)-h);
                        Color crown=tile.IsTileFullbright?Color.White:Lighting.GetColor(x,y);
                        if(tile.IsActuated)crown*=.4f;
                        if(Crop(FieldNative(key),crop,pos,crown,key)){meter.Crowns++;meter.NativeTiles++;}
                        continue;
                    }
                    at.X+=tile.TileFrameY;
                }
                else if(TileID.Sets.IsVine[type])meter.Vines++;
                else meter.Piles++;
                at.X+=(16-width)/2;
            }
            if(type==TileID.SmallPiles && v==18 && u>=1908)
            {
                // Native small-pile art wraps long logical frame IDs onto
                // the next atlas row, including the high-altitude shelf.
                int row=u/1908;dx-=row*1908;anim+=18*row;dy+=2;
            }
            var src=new Rectangle(u+dx,v+anim,width,height);
            at.Y+=dy;
            if(tile.IsHalfBlock&&height==16){src.Y+=8;src.Height=8;at.Y+=8;}
            Color dye=tile.IsTileFullbright?Color.White:Lighting.GetColor(x,y);
            if(tile.IsActuated)dye*=.4f;
            bool drew=false;
            if(tile.Slope!=SlopeType.Solid&&width==16&&height==16&&!tile.IsHalfBlock)
            {
                // SlopeDownLeft is solid at the LEFT edge, not on the
                // right. Keep the tile rim continuous across sandy hills:
                // draw each edge band from its native lip plus a common heel.
                bool left=tile.Slope is SlopeType.SlopeDownLeft or SlopeType.SlopeUpLeft;
                bool floor=tile.Slope is SlopeType.SlopeDownLeft or SlopeType.SlopeDownRight;
                for(int cut=0;cut<16;cut+=2)
                {
                    int x0=left?cut:14-cut;
                    int h=(floor?14:16)-cut;
                    if(h==0)continue;
                    var strip=new Rectangle(src.X+x0,src.Y+(floor?0:cut),2,h);
                    drew|=Crop(image,strip,at+new Vector2(x0,floor?cut:0),dye,part?.Name??asset);
                }
                int heel=floor?14:0;
                drew|=Crop(image,new Rectangle(src.X,src.Y+heel,16,2),at+new Vector2(0,heel),dye,part?.Name??asset);
                meter.Slices++;
            }
            else drew=Crop(image,src,at,dye,part?.Name??asset,flip);
            if(drew){if(part==null)meter.NativeTiles++;else meter.Blocks++;}
            if(part==null)continue;
            part.PostDraw(x,y,batch);
            if(part is PostalStation)ModContent.GetInstance<PostedVignettes>().PostDraw(x,y,type,batch);
        }
    }
    void FieldActor(FieldTally meter)
    {
        var data=new PlayerDrawSet();var rows=new List<DrawData>();
        data.BoringSetup(actor,rows,new List<int>(),new List<int>(),actor.position,0,actor.fullRotation,actor.fullRotationOrigin);
        // BoringSetup uses lastVisualizedSelectedItem. The visible rope
        // or pick can outlive its slot selection at the end of a swing.
        ItemFrame(data.heldItem);
        meter.Held=data.heldItem?.type??0;
        foreach(int mask in new[]{data.headGlowMask,data.legsGlowMask,data.bodyGlowMask,data.armGlowMask})
            if(mask>=0&&mask<TA.GlowMask.Length)TA.GlowMask[mask]??=Native("Glow_"+mask);
        foreach(var layer in PlayerDrawLayerLoader.GetDrawLayers(data))
            layer.DrawWithTransformationAndChildren(ref data);
        foreach(var entry in rows)
            if(entry.texture!=null){entry.Draw(batch);meter.Actor++;}
        Check(meter.Actor>0,"walker draw layers were empty");
    }
    void FieldFrame(string name,int site,int step,Vector2 anchor,Player player)
    {
        bool live=step>=0;
        var savedScreen=T.screenPosition;
        var oldLight=typeof(Lighting).GetField("_activeEngine",LocalStatic);
        var previousLight=oldLight.GetValue(null);
        var oldTileColor=T.tileColor;
        var oldZoom=T.GameViewMatrix.Zoom;
        int me=T.myPlayer,width=T.screenWidth,height=T.screenHeight,mode=T.netMode;
        bool direct=T.drawToScreen,ded=T.dedServ,inventory=T.playerInventory,full=T.mapFullscreen;
        var savedTargets=device.GetRenderTargets();
        var ui=typeof(TideHud);
        var oldClock=fieldClocks.ToDictionary(n=>ui.GetField(n,LocalStatic),n=>ui.GetField(n,LocalStatic).GetValue(null));
        object Stamp()=> (player.position,player.velocity,player.statLife,player.statMana,player.selectedItem,player.HeldItem.stack,
            player.hair,player.skinVariant,player.bodyFrame,player.legFrame,player.active,player.dead,player.controlJump,
            player.controlUseItem,player.releaseJump,Landfall.Passport,Voyage.Completed,
            ActiveStat("Step"),ActiveStat("Age"),ActiveStat("Value"),ActiveStat("Other"),ActiveStat("Errors"));
        var before=Stamp();
        Vector2 screen=player.Center-new Vector2(W*.5f,H*.5f);
        screen=new Vector2(Math.Clamp((int)screen.X,16,T.maxTilesX*16-W-16),Math.Clamp((int)screen.Y,16,T.maxTilesY*16-H-16));
        var clip=Rectangle.Intersect(new Rectangle((int)screen.X/16-2,(int)screen.Y/16-2,W/16+5,H/16+5),
            new Rectangle(3,3,T.maxTilesX-6,T.maxTilesY-6));
        ulong tiles=SiteFingerprint(clip);
        var k=new FieldTally();
        string sky="none:transparent";
        bool drawing=false;
        void Begin(){batch.Begin(SpriteSortMode.Deferred,BlendState.AlphaBlend,SamplerState.PointClamp,null,null);drawing=true;}
        void End(){drawing=false;batch.End();}
        try
        {
            T.myPlayer=player.whoAmI;T.screenPosition=screen;
            T.screenWidth=W;T.screenHeight=H;T.drawToScreen=true;T.mapFullscreen=T.playerInventory=false;
            // BoringSetup/ActorTextures may touch render-only fields. Use an
            // exact view of this very tick, without replacing Main.player.
            actor=(Player)typeof(object).GetMethod("MemberwiseClone",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(player,null);
            int hair=actor.hair,skin=actor.skinVariant;
            ActorTextures();
            ItemFrame(player.HeldItem);
            if(player.pulley)
            {
                TA.Pulley??=Native("PlayerPulley");
                Check(TA.Pulley?.Value!=null,"installed PlayerPulley required for the rope pose");
            }
            actor.hair=hair;actor.skinVariant=skin;
            oldLight.SetValue(null,fieldKey);
            T.dedServ=false;
            T.tileColor=Lighting.GetColor((int)player.Center.X/16,(int)player.Center.Y/16);
            device.SetRenderTarget(target);device.Clear(Color.Transparent);
            Begin();
            if(live&&ModContent.GetInstance<global::Aftertides.Display>().SeaWindows)
            {
                // Run the shipped sky's depth pass under the same live condition.
                // Inactive sky remains *transparent*: no made-up sky for arrival,
                // no substituted map, and no synthetic silhouettes for obstacles.
                var layer=new TideWindow();
                typeof(TideWindow).GetMethod("Embark",BindingFlags.Instance|BindingFlags.NonPublic)!.Invoke(layer,new object[]{site});
                layer.Activate(anchor);
                int age=ActiveStat("Age");var frame=new GameTime();
                for(int n=0;n<age;n++)layer.Update(frame);
                layer.Draw(batch,0,float.MaxValue);
                sky="TideWindow@"+age;
            }
            FieldTiles(clip,k);
            if(site>=0) C("DrawWaters",batch,T.screenPosition);
            else ProgramType("DeepReef")?.GetMethod("PaintFlows",LocalStatic)?.Invoke(null,new object[]{batch});
            if(name.StartsWith("Kit_",StringComparison.Ordinal))Call(ProgramType("SignalSkiff"),"Paint",player);
            End();
            Call(ProgramType("TidalRenderer"),"Back",device,Matrix.Identity,T.screenPosition);
            Begin();
            foreach(var npc in T.ActiveNPCs)if(npc.ModNPC is UndertowShade shade)
            {
                shade.PreDraw(batch,screen,Color.White);k.Shades++;
            }
            else if(site<0 && npc.ModNPC?.GetType().BaseType?.Name is "EstuaryGuest" or "EstuaryHunter" &&
                Math.Abs(npc.Center.X-player.Center.X)<W*.6f && Math.Abs(npc.Center.Y-player.Center.Y)<H*.7f)
            {
                NPCLoader.PreDraw(npc,batch,screen,Lighting.GetColor(npc.Center.ToTileCoordinates()));k.Guests++;
            }
            foreach(var p in T.ActiveProjectiles)
            {
                if(!p.active||Math.Abs(p.Center.X-player.Center.X)>W*.61f||Math.Abs(p.Center.Y-player.Center.Y)>H*.64f)continue;
                Color white=Color.White;
                if(p.ModProjectile?.Name=="RibEcho")ProjectileLoader.PreDraw(p,ref white);
                else NativeShot(p,ref white);
                k.Shots++;
            }
            End();
            Call(ProgramType("TideFX"),"Flush",device,Matrix.Identity);
            Begin();
            FieldActor(k);
            if(name.StartsWith("Kit_",StringComparison.Ordinal))Call(ProgramType("SignalSkiff"),"Plaque",player);
            if(site<0 && (name.StartsWith("Downsea_") || name.StartsWith("Motion_")))
            {
                var survey=ProgramType("DeepReef");
                var cue=pearlFrame??survey.GetMethod("Prompt",LocalStatic)?.Invoke(null,new object[]{player});
                if(step==-6) {End();AirOverlay(player,cue,false);Begin();}
                else if(cue!=null)
                    survey.GetMethod("PaintDiscovery",LocalStatic)?.Invoke(null,
                        new object[]{batch,player.Bottom-T.screenPosition,cue,pearlFrame==null?1f:pearlOpacity});
            }
            if(live)Call(ui,"DrawVoyage",W,H);
            else if(site>=0&&(int)typeof(Landfall).GetField("Tracked",LocalStatic)!.GetValue(null)==site)
                Call(ui,"SailingCompass",W,H);
            End();device.SetRenderTarget(null);
            using(var f=File.Create(Path.Combine(Log,"FNA",name+".png")))target.SaveAsPng(f,W,H);
            if(step==-6)AirOverlay(player,Call(ProgramType("DeepReef"),"Prompt",player),true);
        }
        catch(Exception e){Write($"FIELD-ERROR {name} at={player.Center/16} port={anchor/16} actorLayers={k.Actor} "+e);throw;}
        finally
        {
            try{if(drawing)End();}
            finally
            {
                actor=player;T.myPlayer=me;T.dedServ=ded;T.netMode=mode;T.drawToScreen=direct;
                T.screenWidth=width;T.screenHeight=height;T.screenPosition=savedScreen;
                T.mapFullscreen=full;T.playerInventory=inventory;T.tileColor=oldTileColor;T.GameViewMatrix.Zoom=oldZoom;
                oldLight.SetValue(null,previousLight);
                foreach(var pair in oldClock)pair.Key.SetValue(null,pair.Value);
                if(savedTargets.Length==0)device.SetRenderTarget(null);else device.SetRenderTargets(savedTargets);
            }
        }
        Check(tiles==SiteFingerprint(clip)&&before.Equals(Stamp()),"field capture changed character, passage or visible terrain "+name);
        if(step!=-4)Check(k.Walls+k.Blocks>0,"physical landmark absent "+name);
        Write($"FIELD-REAL {name}: player={player.Center/16} velocity={player.velocity} target={anchor/16} cam={screen} " +
            $"tiles={k.Blocks} walls={k.Walls} native={k.NativeTiles}+{k.NativeWalls} slopes={k.Slices} wet={k.Wet} " +
            $"derived={k.Derived} corners={k.Merged} unframed={k.Unframed} omitted={k.Missing} actorLayers={k.Actor} shownItem={k.Held} actualItem={player.HeldItem.type} rope={player.pulley} shades={k.Shades} fauna={k.Guests} shots={k.Shots} " +
            $"palms={k.Palms}/{k.Crowns} pile={k.Piles} vine={k.Vines} blankJoins={k.Vacancies} sky={sky} light=fixed liquids=legacy mapHash={tiles:x16} unchanged=yes offscreen=1");
    }
}
